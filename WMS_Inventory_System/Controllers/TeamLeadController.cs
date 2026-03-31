using Microsoft.AspNetCore.Authorization;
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

        public TeamLeadController(WMSDBContext context)
        {
            _context = context;
        }

        #region Helper Methods (Real-Time DB Queries)

        private async Task<HashSet<string>> GetPhysicalCountLocationsAsync()
        {
            var locations = await _context.PhysicalCounts
                .Select(pc => pc.Location)
                .Distinct()
                .ToListAsync();
            return new HashSet<string>(locations);
        }

        private async Task<List<string>> GetAllPickingSlotNumbersAsync()
        {
            return await _context.PickingSlots
                .Select(ps => ps.SlotNumber)
                .Distinct()
                .ToListAsync();
        }

        private async Task<List<VarianceReportViewModel>> GetVarianceReportsAsync()
        {
            return await _context.VarianceReports
                .FromSqlRaw("EXEC sp_GetAllVariance")
                .ToListAsync();
        }

        #endregion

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

            if (user.Role == "Team Leader")
            {
                return View();
            }

            return RedirectToAction("Login", "Login");
        }

        [HttpGet]
        public async Task<IActionResult> GetPickingStatusCounts(string[] blockFilters)
        {
            // Query DB directly for real-time status
            var allPickingSlotNumbers = await GetAllPickingSlotNumbersAsync();
            var physicalCountLocationsSet = await GetPhysicalCountLocationsAsync();

            var relevantSlots = allPickingSlotNumbers.AsEnumerable();
            if (blockFilters != null && blockFilters.Any() && !blockFilters.Contains("All"))
            {
                relevantSlots = relevantSlots.Where(s => s != null && blockFilters.Any(bf => s.StartsWith(bf + "-")));
            }

            var closedSlotsCount = relevantSlots.Count(slot => slot != null && physicalCountLocationsSet.Contains(slot));
            var totalSlotsCount = relevantSlots.Count();
            var openSlotsCount = totalSlotsCount - closedSlotsCount;

            return Json(new
            {
                open = openSlotsCount,
                closed = closedSlotsCount,
                total = totalSlotsCount
            });
        }

        [HttpGet]
        public async Task<IActionResult> GetOpenSlots(string[] blockFilters)
        {
            var allPickingSlotNumbers = await GetAllPickingSlotNumbersAsync();
            var physicalCountLocationsSet = await GetPhysicalCountLocationsAsync();

            var openSlots = allPickingSlotNumbers.Where(slot => slot != null && !physicalCountLocationsSet.Contains(slot));

            if (blockFilters != null && blockFilters.Any() && !blockFilters.Contains("All"))
            {
                openSlots = openSlots.Where(s => s != null && blockFilters.Any(bf => s.StartsWith(bf + "-")));
            }
            return Json(openSlots.ToList());
        }

        [HttpGet]
        public async Task<IActionResult> GetClosedSlots(string[] blockFilters)
        {
            var allPickingSlotNumbers = await GetAllPickingSlotNumbersAsync();
            var physicalCountLocationsSet = await GetPhysicalCountLocationsAsync();

            var closedSlots = allPickingSlotNumbers.Where(slot => slot != null && physicalCountLocationsSet.Contains(slot));

            if (blockFilters != null && blockFilters.Any() && !blockFilters.Contains("All"))
            {
                closedSlots = closedSlots.Where(s => s != null && blockFilters.Any(bf => s.StartsWith(bf + "-")));
            }
            return Json(closedSlots.ToList());
        }

        [HttpGet]
        public async Task<IActionResult> GetAllSlots(string[] blockFilters)
        {
            var allPickingSlotNumbers = await GetAllPickingSlotNumbersAsync();
            var allSlots = allPickingSlotNumbers.AsEnumerable();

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
            var allPickingSlotNumbers = await GetAllPickingSlotNumbersAsync();
            var blocks = allPickingSlotNumbers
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
            var physicalCountLocationsSet = await GetPhysicalCountLocationsAsync();
            var blocks = physicalCountLocationsSet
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
            var varianceReports = await GetVarianceReportsAsync();

            if (varianceReports == null || !varianceReports.Any())
            {
                return Ok(new { labels = new string[] { }, data = new int[] { } });
            }

            var filteredReports = varianceReports.AsEnumerable();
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
            var varianceReports = await GetVarianceReportsAsync();
            var data = varianceReports.Where(r => r.VerifiedBy != null);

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
            var varianceReports = await GetVarianceReportsAsync();
            var data = varianceReports.Where(r => r.VerifiedBy == null);

            if (blockFilters != null && blockFilters.Any() && !blockFilters.Contains("All"))
            {
                data = data.Where(r => r.SlotNo != null && blockFilters.Any(bf => r.SlotNo.StartsWith(bf + "-")));
            }

            var result = data.Select(r => new
            {
                r.SKU,
                r.SlotNo,
                VerifiedBy = "-",
                IsPending = true,
                r.VerifiedDateTime
            });

            return Ok(result.ToList());
        }

        [HttpGet]
        public async Task<IActionResult> GetAllVariance(string[] blockFilters)
        {
            var varianceReports = await GetVarianceReportsAsync();
            var data = varianceReports.AsEnumerable();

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