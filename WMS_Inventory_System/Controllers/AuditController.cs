using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Newtonsoft.Json;
using System.Drawing;
using WMS.Data;
using WMS_Inventory_System.Data;
using WMS_Inventory_System.Models;

namespace WMS_Inventory_System.Controllers
{
    public class AuditController : Controller
    {
        private readonly WMSDBContext _context;

        public AuditController(WMSDBContext context)
        {
            _context = context;
        }

        //public IActionResult Index()
        //{
        //    var userRole = HttpContext.Session.GetString("UserRole");
        //    var userId = HttpContext.Session.GetInt32("UserId");
        //    var sessionToken = HttpContext.Session.GetString("SessionToken");

        //    if (string.IsNullOrEmpty(userRole) || userId == null || string.IsNullOrEmpty(sessionToken))
        //    {
        //        HttpContext.Session.Clear();
        //        return RedirectToAction("Login", "Login");
        //    }

        //    var user = _context.Users.FirstOrDefault(u => u.UserId == userId);
        //    if (user == null || user.SessionToken != sessionToken)
        //    {
        //        HttpContext.Session.Clear();
        //        return RedirectToAction("Login", "Login");
        //    }

        //    if (userRole == "Audit")
        //    {
        //        return View();
        //    }

        //    HttpContext.Session.Clear();
        //    return RedirectToAction("Login", "Login");
        //}

        public IActionResult Index()
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            var sessionToken = HttpContext.Session.GetString("SessionToken");
            var userRole = HttpContext.Session.GetString("UserRole");

            if (userId == null || string.IsNullOrEmpty(sessionToken))
            {
                return RedirectToAction("Login", "Login");
            }

            var user = _context.Users.FirstOrDefault(u => u.UserId == userId);

            if (user == null || user.SessionToken != sessionToken)
            {
                HttpContext.Session.Clear();
                return RedirectToAction("Login", "Login");
            }

            if (user.Role == "Audit")
            {
                return View();
            }

            // Fallback for unauthorized roles
            return RedirectToAction("Login", "Login");
        }


        [HttpGet]
        public async Task<IActionResult> GetAllSlots(string searchTerm, string statusFilter)
        {
            try
            {
                var rawResults = await _context.SearchLocationResults
                    .FromSqlRaw("EXEC sp_PostAudit_GetAllVariances @SKU = {0}", searchTerm ?? (object)DBNull.Value)
                    .ToListAsync();

                // Filter by status if needed
                IEnumerable<SearchLocationResult> filteredResults = rawResults;
                if (!string.IsNullOrEmpty(statusFilter) && statusFilter == "Verified")
                {
                    filteredResults = filteredResults.Where(r => r.AuditStatus == "Verified");
                }

                var results = filteredResults.Select(r => new {
                    r.Id,
                    Location = r.SlotNo,
                    r.SKU,
                    UPC = r.IUPC,
                    r.LPN,
                    Description = r.IDESCR ?? "-",
                    Quantity = r.Qty,
                    Status = r.AuditStatus
                });

                return Json(results);
            }
            catch (Exception ex)
            {
                var message = ex.InnerException?.Message ?? ex.Message;
                return StatusCode(500, $"Internal server error: {message}");
            }
        }

        [HttpGet]
        public async Task<IActionResult> GetVacantSlots(string searchTerm)
        {
            try
            {
                var rawResults = await _context.SearchLocationResults
                     .FromSqlRaw("EXEC sp_PostAudit_GetAllVacant @BlockSide = {0}", searchTerm ?? (object)DBNull.Value)
                     .ToListAsync();

                var results = rawResults.Select(r => new {
                    r.Id,
                    Location = r.SlotNo,
                    r.SKU,
                    UPC = r.IUPC,
                    r.LPN,
                    Description = r.IDESCR ?? "-",
                    Quantity = r.Qty,
                    Status = r.AuditStatus
                });

                return Json(results);
            }
            catch (Exception ex)
            {
                var message = ex.InnerException?.Message ?? ex.Message;
                return StatusCode(500, $"Internal server error: {message}");
            }
        }

        [HttpGet]
        public async Task<IActionResult> GetSlotDetails(int id)
        {
           try
            {
                var slotDetails = await (from pc in _context.PhysicalCounts
                                         join im in _context.ItemMasterfiles on pc.SKU equals im.SKU into itemGroup
                                         from im in itemGroup.DefaultIfEmpty()
                                         where pc.Id == id
                                         select new
                                         {
                                             pc.Id,
                                             pc.Location,
                                             UPC = im != null ? im.UPC : 0,
                                             pc.SKU,
                                             Description = im != null ? im.Description : "-",
                                             pc.LPN,
                                             ExpiryDate = pc.ExpiryDate.HasValue ? pc.ExpiryDate.Value.ToString("yyyy-MM-dd") : null,
                                             pc.Quantity,
                                             pc.EditedQuantity,
                                             pc.DateTimeAudited,
                                             Status = pc.AuditStatus
                                         }).FirstOrDefaultAsync();

                if (slotDetails == null)
                {
                    return NotFound();
                }

                return Json(slotDetails);
            }
            catch(Exception e)
            {
                Console.WriteLine(e.Message);
                return Ok(new { message = e.Message });
            }
        }

        [HttpGet]
        public async Task<IActionResult> GetItemDetailsByUpc(string upc)
        {
            if (string.IsNullOrWhiteSpace(upc))
            {
                return NotFound();
            }

            // Remove leading zeros
            string trimmedUpc = upc.TrimStart('0');

            // If the result is empty after trimming, treat as not found
            if (string.IsNullOrEmpty(trimmedUpc))
            {
                return NotFound();
            }

            if (long.TryParse(trimmedUpc, out long upcValue))
            {
                var item = await _context.ItemMasterfiles.FirstOrDefaultAsync(i => i.UPC == upcValue);

                if (item != null)
                {
                    return Json(new { description = item.Description, upc = item.UPC, sku = item.SKU });
                }
            }

            return NotFound();
        }

        [HttpPost]
        public async Task<IActionResult> UpdateSlot([FromBody] AuditUpdateViewModel model)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    return BadRequest(ModelState);
                }

                var slot = await _context.PhysicalCounts.FirstOrDefaultAsync(pc => pc.Id == model.Id);

                if (slot == null)
                {
                    return NotFound();
                }

                var userId = HttpContext.Session.GetInt32("UserId");

                if (userId == null)
                {
                    HttpContext.Session.Clear();
                    return RedirectToAction("Login", "Login");
                    //return Unauthorized("User not logged in.");
                }

                slot.SKU = model.SKU;
                slot.UPC = model.UPC;

                if (model.EditedQuantity != slot.Quantity)
                {
                    slot.EditedQuantity = model.Quantity;
                    slot.Quantity = model.EditedQuantity;
                }

                slot.LPN = model.LPN;
                slot.ExpiryDate = model.ExpiryDate;
                slot.DateTimeAudited = DateTime.Now;
                slot.AuditStatus = "Verified";
                slot.AuditedBy = userId;

                await _context.SaveChangesAsync();

                return Ok(new { message = "Slot updated successfully." });
            }
            catch(Exception e)
            {
                return Ok(new { message = e.Message });
            }
        }

        [HttpGet]
        public IActionResult GetProductDetailsBySku(string sku)
        {
            if (decimal.TryParse(sku, out decimal skuValue))
            {
                var product = _context.ItemMasterfiles.FirstOrDefault(item => item.SKU == skuValue);

                if (product != null)
                {
                    return Json(new
                    {
                        upc = product.UPC.ToString(),
                        description = product.Description
                    });
                }
            }
            return Json(new { upc = "", description = "" });
        }


        [HttpPost]
        public async Task<IActionResult> ConfirmSlot(int id)
        {
            var slot = await _context.PhysicalCounts.FindAsync(id);
            if (slot == null) return NotFound();

            var userId = HttpContext.Session.GetInt32("UserId");

            if (userId == null)
            {
                HttpContext.Session.Clear();
                return RedirectToAction("Login", "Login");
                //return Unauthorized("User not logged in.");
            }

            slot.AuditStatus = "Verified";
            slot.AuditedBy = userId;
            slot.DateTimeAudited = DateTime.Now;

            await _context.SaveChangesAsync();
            return Ok();
        }

        [HttpPost]
        public async Task<IActionResult> Vacant(int id)
        {
            var slot = await _context.PhysicalCounts.FindAsync(id);
            if (slot == null) return NotFound();

            var userId = HttpContext.Session.GetInt32("UserId");

            if (userId == null)
            {
                HttpContext.Session.Clear();
                return RedirectToAction("Login", "Login");
                //return Unauthorized("User not logged in.");
            }

            slot.UPC = null;
            slot.SKU = null;
            slot.LPN = null;
            slot.ExpiryDate = null;
            slot.Quantity = 0;
            slot.EditedQuantity = 0;
            slot.AuditStatus = "Vacant";
            slot.AuditedBy = userId;
            slot.DateTimeAudited = DateTime.Now;

            await _context.SaveChangesAsync();
            return Ok();
        }

        [HttpGet]
        public async Task<IActionResult> IsPickingSlot(string location)
        {
            if (string.IsNullOrWhiteSpace(location))
                return Json(false);

            bool exists = await _context.PickingSlots.AnyAsync(p => p.SlotNumber == location);
            return Json(exists);
        }

        [HttpGet]
        public async Task<IActionResult> IsLpnUnique(string lpn, int? excludeId)
        {
            if (string.IsNullOrWhiteSpace(lpn) || lpn == "-")
                return Json(new { isUnique = true });

            // Look for the LPN in the database
            var existingRecord = await _context.PhysicalCounts
                .Where(pc => pc.LPN == lpn && pc.Id != excludeId)
                .Select(pc => new { pc.Location }) // Only fetch the Slot column for performance
                .FirstOrDefaultAsync();

            if (existingRecord != null)
            {
                return Json(new
                {
                    isUnique = false,
                    slot = existingRecord.Location
                });
            }

            return Json(new { isUnique = true });
        }

    }
}