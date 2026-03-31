using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;
using System.Threading.Tasks;
using WMS.Data;
using WMS_Inventory_System.Data.DTO;
using WMS_Inventory_System.Models;

namespace WMS_Inventory_System.Controllers
{
    public class LossPreventionController : Controller
    {
        private readonly WMSDBContext _context;

        public LossPreventionController(WMSDBContext context)
        {
            _context = context;
        }

        //public IActionResult Index()
        //{
        //    var userRole = HttpContext.Session.GetString("UserRole");
        //    var userId = HttpContext.Session.GetInt32("UserId");
        //    var sessionToken = HttpContext.Session.GetString("SessionToken");

        //    // Not logged in or missing session info
        //    if (string.IsNullOrEmpty(userRole) || userId == null || string.IsNullOrEmpty(sessionToken))
        //    {
        //        HttpContext.Session.Clear();
        //        return RedirectToAction("Login", "Login");
        //    }

        //    // Check if user exists and session token matches
        //    var user = _context.Users.FirstOrDefault(u => u.UserId == userId);
        //    if (user == null || user.SessionToken != sessionToken)
        //    {
        //        HttpContext.Session.Clear();
        //        return RedirectToAction("Login", "Login");
        //    }

        //    if (userRole == "Loss Prevention")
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

            if (user.Role == "Loss Prevention")
            {
                return View();
            }

            // Fallback for unauthorized roles
            return RedirectToAction("Login", "Login");
        }

        [HttpGet]
        public async Task<IActionResult> GetVarianceCostReport()
        {
            var reportData = await _context.Set<VarianceCostReportViewModel>()
                .FromSqlRaw("EXEC sp_GetAllVarianceWithCost")
                .ToListAsync();

            return Json(reportData);
        }

        [HttpGet]
        public async Task<IActionResult> GetSlotsForSku(string sku)
        {
            if (string.IsNullOrEmpty(sku) || !decimal.TryParse(sku, out var skuValue))
            {
                return BadRequest("Invalid SKU.");
            }

            var slots = await _context.PhysicalCounts
                .Where(pc => pc.SKU == skuValue)
                .Select(pc => new { pc.Id, pc.Location })
                .Distinct()
                .ToListAsync();

            return Json(slots);
        }

        [HttpGet]
        public async Task<IActionResult> GetSlotDetails(int id)
        {
            var slot = await _context.PhysicalCounts.FindAsync(id);
            if (slot == null) return NotFound();

            var itemMaster = await _context.ItemMasterfiles.FirstOrDefaultAsync(im => im.SKU == slot.SKU);

            return Json(new
            {
                slot.Id,
                slot.Location,
                slot.SKU,
                Description = itemMaster?.Description,
                slot.UPC,
                slot.LPN,
                slot.Quantity,
                ExpiryDate = slot.ExpiryDate?.ToString("yyyy-MM-dd")
            });
        }

        [HttpGet]
        public async Task<IActionResult> GetItemDetailsByUpc(string upc)
        {
            if (string.IsNullOrWhiteSpace(upc))
            {
                return BadRequest("Invalid UPC format.");
            }

            // Remove leading zeros
            string trimmedUpc = upc.TrimStart('0');

            // If the result is empty after trimming, treat as invalid
            if (string.IsNullOrEmpty(trimmedUpc))
            {
                return BadRequest("Invalid UPC format.");
            }

            if (!decimal.TryParse(trimmedUpc, out var upcValue))
            {
                return BadRequest("Invalid UPC format.");
            }

            var item = await _context.ItemMasterfiles.FirstOrDefaultAsync(i => i.UPC == upcValue);

            if (item == null)
            {
                return NotFound();
            }

            return Ok(new { item.SKU, item.Description });
        }

        [HttpPost]
        public async Task<IActionResult> UpdateSlot([FromBody] LossPreventionUpdateModel model)
        {
            var slot = await _context.PhysicalCounts.FindAsync(model.Id);
            if (slot == null) return NotFound();

            var userId = HttpContext.Session.GetInt32("UserId");

            if (userId == null)
            {
                HttpContext.Session.Clear();
                return RedirectToAction("Login", "Login");
                //return Unauthorized("User not logged in.");
            }

            slot.UPC = model.UPC;
            slot.SKU = model.SKU;
            slot.LPN = model.LPN;
            slot.ExpiryDate = model.ExpiryDate;

            if (model.EditedQuantity != slot.Quantity)
            {
                slot.EditedQuantity = model.Quantity;
                slot.Quantity = model.EditedQuantity;
            }

            //slot.Status = "Edited";
            slot.DateTimeEdited = DateTime.Now;

            await _context.SaveChangesAsync();
            return Ok();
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

        [HttpGet]
        public async Task<IActionResult> GetAuditTrailReport()
        {
            try
            {
                var reportData = await _context.Set<AuditTrailDTO>()
                .FromSqlRaw("EXEC sp_AuditTrail")
                .ToListAsync();

                return Json(reportData);
            } 
            catch(Exception e)
            {
                Console.WriteLine(e.Message);
                return StatusCode(500, "An error occurred while fetching the audit trail report.");
            }
        }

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