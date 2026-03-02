using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using WMS.Data;
using WMS_Inventory_System.Models;

namespace WMS_Inventory_System.Controllers
{
    public class TeamLeadController : Controller
    {
        private readonly WMSDBContext _context;
        private static List<string> _allPhysicalCountBlocks;
        private static List<string> _allPickingSlotNumbers;
        private static HashSet<string> _physicalCountLocationsSet;

        private static List<VarianceReportViewModel> _varianceReports;
        private static bool _isDataCached = false;
        private static bool _isVarianceDataCached = false;

        public TeamLeadController(WMSDBContext context)
        {
            _context = context;
        }

        private async Task EnsureDataIsCachedAsync()
        {
            if (!_isDataCached)
            {
                var physicalCountLocations = await _context.PhysicalCounts
                    .Select(pc => pc.Location)
                    .Distinct()
                    .ToListAsync();
                _physicalCountLocationsSet = new HashSet<string>(physicalCountLocations);

                _allPhysicalCountBlocks = await _context.PickingSlots
                    .Select(pc => pc.SlotNumber)
                    .Distinct()
                    .ToListAsync();

                _allPickingSlotNumbers = await _context.PickingSlots
                    .Select(ps => ps.SlotNumber)
                    .Distinct()
                    .ToListAsync();

                _isDataCached = true;
            }
        }

        private async Task EnsureVarianceDataIsCachedAsync()
        {
            if (!_isVarianceDataCached)
            {
                _varianceReports = await _context.VarianceReports
                    .FromSqlRaw("EXEC sp_GetAllVariance")
                    .ToListAsync();
                _isVarianceDataCached = true;
            }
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

            if (userRole == "Team Leader")
            {
                _isDataCached = false;
                _isVarianceDataCached = false;
                return View();
            }

            HttpContext.Session.Clear();
            return RedirectToAction("Login", "Login");
        }

        [HttpGet]
        public async Task<IActionResult> GetPickingStatusCounts(string[] blockFilters)
        {
            await EnsureDataIsCachedAsync();

            var relevantSlots = _allPickingSlotNumbers.AsEnumerable();
            if (blockFilters != null && blockFilters.Any() && !blockFilters.Contains("All"))
            {
                relevantSlots = relevantSlots.Where(s => s != null && blockFilters.Any(bf => s.StartsWith(bf + "-")));
            }

            var closedSlots = relevantSlots.Count(slot => slot != null && _physicalCountLocationsSet.Contains(slot));
            var openSlots = relevantSlots.Count() - closedSlots;

            return Json(new
            {
                open = openSlots,
                closed = closedSlots,
                total = relevantSlots.Count()
            });
        }

        [HttpGet]
        public async Task<IActionResult> GetOpenSlots(string[] blockFilters)
        {
            await EnsureDataIsCachedAsync();
            var openSlots = _allPickingSlotNumbers.Where(slot => slot != null && !_physicalCountLocationsSet.Contains(slot));
            if (blockFilters != null && blockFilters.Any() && !blockFilters.Contains("All"))
            {
                openSlots = openSlots.Where(s => s != null && blockFilters.Any(bf => s.StartsWith(bf + "-")));
            }
            return Json(openSlots.ToList());
        }

        [HttpGet]
        public async Task<IActionResult> GetClosedSlots(string[] blockFilters)
        {
            await EnsureDataIsCachedAsync();
            var closedSlots = _allPickingSlotNumbers.Where(slot => slot != null && _physicalCountLocationsSet.Contains(slot));
            if (blockFilters != null && blockFilters.Any() && !blockFilters.Contains("All"))
            {
                closedSlots = closedSlots.Where(s => s != null && blockFilters.Any(bf => s.StartsWith(bf + "-")));
            }
            return Json(closedSlots.ToList());
        }

        //[HttpGet]
        //public async Task<IActionResult> GetAllSlots(string[] blockFilters)
        //{
        //    await EnsureDataIsCachedAsync();
        //    var allSlots = _allPickingSlotNumbers.AsEnumerable();
        //    if (blockFilters != null && blockFilters.Any() && !blockFilters.Contains("All"))
        //    {
        //        allSlots = allSlots.Where(s => s != null && blockFilters.Any(bf => s.StartsWith(bf + "-")));
        //    }
        //    return Json(allSlots.ToList());
        //}

        [HttpGet]
        public async Task<IActionResult> GetAllSlots(string[] blockFilters)
        {
            await EnsureDataIsCachedAsync();
            var allSlots = _allPickingSlotNumbers.AsEnumerable();

            if (blockFilters != null && blockFilters.Any() && !blockFilters.Contains("All"))
            {
                allSlots = allSlots.Where(s => s != null && blockFilters.Any(bf => s.StartsWith(bf + "-")));
            }

            var sortedSlots = allSlots.OrderBy(s => s).ToList();

            return Json(sortedSlots);
        }

        [HttpGet]
        public async Task<IActionResult> GetBlocks()
        {
            await EnsureDataIsCachedAsync();
            var blocks = _allPhysicalCountBlocks
                .Where(location => !string.IsNullOrEmpty(location) && location.Contains('-'))
                .Select(location => location.Split('-')[0])
                .Distinct()
                .OrderBy(block => block)
                .ToList();
            return Json(blocks);
        }

        [HttpGet]
        public async Task<IActionResult> GetBlocksPV()
        {
            await EnsureDataIsCachedAsync();
            var blocks = _physicalCountLocationsSet
                .Where(location => !string.IsNullOrEmpty(location) && location.Contains('-'))
                .Select(location => location.Split('-')[0])
                .Distinct()
                .OrderBy(block => block)
                .ToList();
            return Json(blocks);
        }

        [HttpGet]
        public async Task<IActionResult> GetVarianceChartData(string[] blockFilters)
        {
            await EnsureVarianceDataIsCachedAsync();

            if (_varianceReports == null || !_varianceReports.Any())
            {
                return Ok(new { labels = new string[] { }, data = new int[] { } });
            }

            var filteredReports = _varianceReports.AsEnumerable();
            if (blockFilters != null && blockFilters.Any() && !blockFilters.Contains("All"))
            {
                filteredReports = filteredReports.Where(r => r.SlotNo != null && blockFilters.Any(bf => r.SlotNo.StartsWith(bf + "-")));
            }

            var verifiedCount = filteredReports.Count(x => x.VerifiedBy != null);
            var forVerificationCount = filteredReports.Count(x => x.VerifiedBy == null);

            var chartData = new
            {
                Labels = new[] { "Verified", "For Verification" },
                Counts = new[] { verifiedCount, forVerificationCount }
            };

            return Ok(chartData);
        }

        [HttpGet]
        public async Task<IActionResult> GetVerifiedVariance(string[] blockFilters)
        {
            await EnsureVarianceDataIsCachedAsync();
            var data = _varianceReports.Where(r => r.VerifiedBy != null);
            if (blockFilters != null && blockFilters.Any() && !blockFilters.Contains("All"))
            {
                data = data.Where(r => r.SlotNo != null && blockFilters.Any(bf => r.SlotNo.StartsWith(bf + "-")));
            }

            var users = await _context.Users.ToDictionaryAsync(u => u.UserId, u => u.FullName);

            var result = data.Select(r => new
            {
                r.SKU,
                r.SlotNo,
                VerifiedBy = r.VerifiedBy.HasValue && users.ContainsKey(r.VerifiedBy.Value) ? users[r.VerifiedBy.Value] : "-",
                r.VerifiedDateTime
            });

            return Ok(result.ToList());
        }

        [HttpGet]
        public async Task<IActionResult> GetForVerificationVariance(string[] blockFilters)
        {
            await EnsureVarianceDataIsCachedAsync();
            var data = _varianceReports.Where(r => r.VerifiedBy == null);
            if (blockFilters != null && blockFilters.Any() && !blockFilters.Contains("All"))
            {
                data = data.Where(r => r.SlotNo != null && blockFilters.Any(bf => r.SlotNo.StartsWith(bf + "-")));
            }

            var result = data.Select(r => new
            {
                r.SKU,
                r.SlotNo,
                VerifiedBy = "-",
                IsPending = !r.VerifiedBy.HasValue,
                r.VerifiedDateTime
            });

            return Ok(result.ToList());
        }

        [HttpGet]
        public async Task<IActionResult> GetAllVariance(string[] blockFilters)
        {
            await EnsureVarianceDataIsCachedAsync();

            var data = _varianceReports.AsEnumerable();

            if (blockFilters != null && blockFilters.Any() && !blockFilters.Contains("All"))
            {
                data = data.Where(r => r.SlotNo != null && blockFilters.Any(bf => r.SlotNo.StartsWith(bf + "-")));
            }

            var users = await _context.Users.ToDictionaryAsync(u => u.UserId, u => u.FullName);

            var result = data.Select(r => new
            {
                r.SKU,
                r.SlotNo,
                VerifiedBy = r.VerifiedBy.HasValue && users.ContainsKey(r.VerifiedBy.Value) ? users[r.VerifiedBy.Value] : "-",
                IsPending = !r.VerifiedBy.HasValue,
                r.VerifiedDateTime
            });

            return Ok(result.ToList());
        }
    }
}