using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Newtonsoft.Json;
using WMS.Data;
using WMS_Inventory_System.Data.DTO;
using WMS_Inventory_System.Filters;
using WMS_Inventory_System.Models;

namespace WMS_Inventory_System.Controllers
{
    //[SessionCheck]
    public class CounterController : Controller
    {
        private readonly WMSDBContext _context;

        public CounterController(WMSDBContext context)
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

        //    if (userRole == "Counter")
        //    {
        //        CounterViewModel model;
        //        if (TempData["SubmittedModel"] is string serializedModel)
        //        {
        //            model = JsonConvert.DeserializeObject<CounterViewModel>(serializedModel);
        //            ViewData["IsSubmitted"] = TempData["IsSubmitted"];
        //        }
        //        else
        //        {
        //            model = new CounterViewModel();
        //        }
        //        return View(model);
        //    }

        //    HttpContext.Session.Clear();
        //    return RedirectToAction("Login", "Login");
        //}

        public IActionResult Index()
        {
            var userRole = HttpContext.Session.GetString("UserRole");
            var userId = HttpContext.Session.GetInt32("UserId");
            var sessionToken = HttpContext.Session.GetString("SessionToken");

            if (userId == null || string.IsNullOrEmpty(sessionToken))
            {
                return RedirectToAction("Login", "Login");
            }

            var user = _context.Users.Find(userId);

            if (user == null || user.SessionToken != sessionToken || user.IsActive == false)
            {
                HttpContext.Session.Clear();
                return RedirectToAction("Login", "Login");
            }

            if (userRole == "Counter")
            {
                CounterViewModel model;
                if (TempData["SubmittedModel"] is string serializedModel)
                {
                    model = JsonConvert.DeserializeObject<CounterViewModel>(serializedModel) ?? new CounterViewModel();
                    ViewData["IsSubmitted"] = TempData["IsSubmitted"];
                }
                else
                {
                    model = new CounterViewModel();
                }
                return View(model);
            }

            return RedirectToAction("Login", "Login");
        }

        [HttpGet]
        public IActionResult ValidateLocation(string location)
        {
            if (string.IsNullOrWhiteSpace(location))
                return Json(new { exists = false });

            bool exists = _context.PickingSlots.Any(s => s.SlotNumber == location);

            return Json(new { exists });
        }

        [HttpGet]
        public IActionResult GetProductDetails(string upc)
        {
            // Remove leading zeros
            string trimmedUpc = upc.TrimStart('0');

            if (string.IsNullOrEmpty(trimmedUpc))
            {
                return Json(null);
            }

            if (decimal.TryParse(upc, out decimal upcValue))
            {
                var product = _context.ItemMasterfiles.FirstOrDefault(item => item.UPC == upcValue);

                if (product != null)
                {
                    return Json(new { sku = product.SKU.ToString(), description = product.Description });
                }
            }

            return Json(null);
        }

        [HttpGet]
        public async Task<IActionResult> GetCountDetailsByLocation(string location)
        {
            var physicalCount = await _context.PhysicalCounts.FirstOrDefaultAsync(pc => pc.Location == location && pc.InvStat == 1);

            if (physicalCount == null)
            {
                return NotFound();
            }

            if (physicalCount.UPC == 0)
            {
                return Json(new
                {
                    upc = "-",
                    sku = "-",
                    description = "-",
                    quantity = 0
                });
            }

            var product = await _context.ItemMasterfiles.FirstOrDefaultAsync(p => p.SKU == physicalCount.SKU);

            return Json(new
            {
                upc = product?.UPC,
                sku = physicalCount.SKU,
                description = product?.Description,
                quantity = physicalCount.Quantity
            });
        }

        [HttpPost]
        public IActionResult Submit(CounterViewModel model)
        {
            try
            {
                if (_context.PhysicalCounts.Any(p => p.Location == model.Location))
                {
                    ModelState.AddModelError("Location", "Location already exists.");
                }

                if (string.IsNullOrEmpty(model.UPC))
                {
                    ModelState.AddModelError("UPC", "UPC is required.");
                }

                if (model.Quantity == 0)
                {
                    ModelState.AddModelError("Quantity", "Quantity is required.");
                }

                if (!ModelState.IsValid)
                {
                    return View("Index", model);
                }

                var userId = HttpContext.Session.GetInt32("UserId");

                if (userId == null)
                {
                    HttpContext.Session.Clear();
                    return RedirectToAction("Login", "Login");
                    //return Unauthorized("User not logged in.");
                }

                var physicalCount = new PhysicalCountDTO
                {
                    Location = model.Location,
                    UPC = Convert.ToInt64(model.UPC),
                    SKU = Convert.ToInt64(model.SKU),
                    Quantity = (decimal)model.Quantity,
                    InvStat = 1,
                    CreatedBy = HttpContext.Session.GetInt32("UserId").Value,
                    DateTimeCreated = DateTime.Now
                };

                _context.PhysicalCounts.Add(physicalCount);
                _context.SaveChanges();

                TempData["SuccessMessage"] = "Saved successfully!";
                TempData["IsSubmitted"] = true;
                TempData["SubmittedModel"] = JsonConvert.SerializeObject(model);

                return RedirectToAction("Index");
            }
            catch(Exception e)
            {
                Console.WriteLine(e.Message);
                return RedirectToAction("Index");
            }
        }

        [HttpPost]
        public IActionResult Vacant(CounterViewModel model)
        {
            try
            {
                ModelState.Remove(nameof(model.UPC));
                ModelState.Remove(nameof(model.Quantity));
                ModelState.Remove(nameof(model.SKU));

                if (_context.PhysicalCounts.Any(p => p.Location == model.Location))
                {
                    ModelState.AddModelError("Location", "Location already exists.");
                }

                if (string.IsNullOrEmpty(model.Location))
                {
                    ModelState.AddModelError("Location", "Location is required to mark as vacant.");
                }

                if (!ModelState.IsValid)
                {
                    return View("Index", model);
                }

                var userId = HttpContext.Session.GetInt32("UserId");

                if (userId == null)
                {
                    HttpContext.Session.Clear();
                    return RedirectToAction("Login", "Login");
                    //return Unauthorized("User not logged in.");
                }

                var physicalCount = new PhysicalCountDTO
                {
                    Location = model.Location,
                    UPC = 0,
                    SKU = 0,
                    Quantity = 0,
                    InvStat = 1,
                    CreatedBy = HttpContext.Session.GetInt32("UserId").Value,
                    DateTimeCreated = DateTime.Now,
                    Status = "Vacant"
                };

                _context.PhysicalCounts.Add(physicalCount);
                _context.SaveChanges();

                TempData["SuccessMessage"] = $"Location {model.Location} marked as vacant.";
                TempData["IsSubmitted"] = true;
                TempData["SubmittedModel"] = JsonConvert.SerializeObject(model);

                return RedirectToAction("Index");
            }
            catch(Exception e) {
                Console.WriteLine(e.Message);
                return RedirectToAction("Index");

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
    }
}