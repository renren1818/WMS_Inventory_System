using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;
using System.Linq.Expressions;
using System.Threading.Tasks;
using WMS.Data;
using WMS_Inventory_System.Models;

namespace WMS_Inventory_System.Controllers
{
    public class VerifierController : Controller
    {
        private readonly WMSDBContext _context;

        public VerifierController(WMSDBContext context)
        {
            _context = context;
        }

        public IActionResult Index()
        {
            var userRole = HttpContext.Session.GetString("UserRole");
            var userId = HttpContext.Session.GetInt32("UserId");
            var sessionToken = HttpContext.Session.GetString("SessionToken");

            // Not logged in or missing session info
            if (string.IsNullOrEmpty(userRole) || userId == null || string.IsNullOrEmpty(sessionToken))
            {
                HttpContext.Session.Clear();
                return RedirectToAction("Login", "Login");
            }

            // Check if user exists and session token matches
            var user = _context.Users.FirstOrDefault(u => u.UserId == userId);
            if (user == null || user.SessionToken != sessionToken)
            {
                HttpContext.Session.Clear();
                return RedirectToAction("Login", "Login");
            }

            if (userRole == "Verifier")
            {
                return View();
            }

            HttpContext.Session.Clear();
            return RedirectToAction("Login", "Login");
        }

        [HttpGet]
        public async Task<IActionResult> GetLocationFilters()
        {
            var locations = await _context.PhysicalCounts
                .Where(pc => !string.IsNullOrEmpty(pc.Location) && pc.Location.Contains("-"))
                .Select(pc => pc.Location)
                .Distinct()
                .ToListAsync();

            var parts = locations.Select(l => l.Split('-')).Where(p => p.Length >= 4).ToList();

            var blocks = parts.Select(p => p[0]).Distinct().OrderBy(b => b).ToList();
            var sides = parts.Select(p => p[1]).Distinct().OrderBy(s => s).ToList();
            var levels = parts.Select(p => p[3]).Distinct().OrderBy(l => l).ToList();

            return Json(new { blocks, sides, levels });
        }

        [HttpGet]
        public async Task<IActionResult> GetLevelsByBlock(string block)
        {
            try
            {
                List<LevelModel> levelModels;

                levelModels = await _context.Levels
                    .FromSqlRaw("EXEC sp_Verifier_GetLevels @Block={0}", block)
                    .ToListAsync();


                var levels = levelModels
                    .Select(l => l.Level)
                    .ToList();

                return Json(levels);
            }
            catch (Exception e)
            {
                Console.WriteLine(e.InnerException?.Message ?? e.Message);
                return StatusCode(500, "Internal server error");
            }
        }

        [HttpGet]
        public async Task<IActionResult> SearchLocations(
            string block,
            string side,
            [FromQuery] string[] levels,
            string status,
            int page = 1,
            int pageSize = 200)
        {
            var query = from p in _context.PhysicalCounts
                        join i in _context.ItemMasterfiles
                            on p.UPC equals i.UPC
                        select new
                        {
                            Id = p.Id,
                            SlotNo = p.Location,
                            SKU = p.SKU,
                            LPN = p.LPN,
                            Qty = p.Quantity,
                            Status = p.Status,
                            Description = i.Description,
                            UPC = i.UPC
                        };

            if (!string.IsNullOrEmpty(block))
                query = query.Where(x => x.SlotNo.StartsWith(block + "-"));

            if (!string.IsNullOrEmpty(side))
                query = query.Where(x => EF.Functions.Like(x.SlotNo, $"%-{side}-%"));

            //if (levels != null && levels.Any())
            //{
            //    Expression<Func<PhysicalCounts, bool>> predicate = x => false;

            //    foreach (var lvl in levels)
            //    {
            //        var suffix = "%-" + lvl;
            //        predicate = predicate.Or(x => EF.Functions.Like(x.SlotNo, suffix));
            //    }

            //    query = query.Where(predicate);
            //}

            if (!string.IsNullOrEmpty(status) && status != "All")
            {
                if (status == "Verified")
                    query = query.Where(x => x.Status == "Verified" && x.Qty != null && x.Qty != 0);
                else if (status == "Not Verified")
                    query = query.Where(x => x.Status != "Verified" && x.Status != "Vacant" && x.Qty != null && x.Qty != 0);
                else
                    query = query.Where(x => x.Status == status && x.Qty != null && x.Qty != 0);
            }
            else
            {
                query = query.Where(x => x.Status != "Vacant" && x.Qty != null && x.Qty != 0);
            }

            var pagedResults = await query
                .OrderBy(x => x.SlotNo)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return Json(pagedResults);
        }

        //[HttpGet]
        //public async Task<IActionResult> SearchLocations(string block, string side, [FromQuery] string[] levels)
        //{
        //    var query = _context.PhysicalCounts.AsQueryable();

        //    if (!string.IsNullOrEmpty(block))
        //    {
        //        query = query.Where(pc => pc.Location.StartsWith(block + "-"));
        //    }

        //    var initialResults = await query.ToListAsync();
        //    var filteredResults = initialResults.AsEnumerable();

        //    if (!string.IsNullOrEmpty(side))
        //    {
        //        filteredResults = filteredResults.Where(pc => pc.Location.Split('-').Length > 1 && pc.Location.Split('-')[1] == side);
        //    }

        //    if (levels != null && levels.Any())
        //    {
        //        filteredResults = filteredResults.Where(pc => pc.Location.Split('-').Length > 3 && levels.Contains(pc.Location.Split('-')[3]));
        //    }

        //    var results = filteredResults
        //        .Select(pc => new { pc.Id, pc.Location, pc.SKU, pc.Quantity, pc.Status })
        //        .ToList();

        //    return Json(results);
        //}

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
                UPC = itemMaster?.UPC,
                slot.LPN,
                slot.Quantity,
                slot.ExpiryDate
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

            var item = await _context.ItemMasterfiles
                                     .FirstOrDefaultAsync(i => i.UPC == upcValue);

            if (item == null)
            {
                return NotFound();
            }

            return Ok(new { item.SKU, item.Description });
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
                return Unauthorized("User not logged in.");
            }

            slot.Status = "Verified";
            slot.VerifiedBy = userId;
            slot.VerifiedDateTime = DateTime.Now;

            await _context.SaveChangesAsync();
            return Ok();
        }

        [HttpPost]
        public async Task<IActionResult> UpdateSlot([FromBody] VerifierUpdateModel model)
        {
            var slot = await _context.PhysicalCounts.FindAsync(model.Id);
            if (slot == null) return NotFound();

            slot.UPC = model.UPC;
            slot.SKU = model.SKU;
            slot.LPN = model.LPN;
            slot.ExpiryDate = model.ExpiryDate;

            if (model.EditedQuantity != slot.Quantity)
            {
                slot.EditedQuantity = model.Quantity;
                slot.Quantity = model.EditedQuantity;
            }

            slot.Status = "Verified";
            slot.DateTimeEdited = DateTime.Now;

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
                return Unauthorized("User not logged in.");
            }

            slot.UPC = null;
            slot.SKU = null;
            slot.LPN = null;
            slot.ExpiryDate = null;
            slot.Quantity = 0;
            slot.EditedQuantity = 0;
            slot.Status = "Vacant";
            slot.VerifiedBy = userId;
            slot.VerifiedDateTime = DateTime.Now;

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
                return Json(true);

            bool exists = await _context.PhysicalCounts.AnyAsync(pc => pc.LPN == lpn && pc.Id != excludeId);

            return Json(!exists);
        }

    }
}