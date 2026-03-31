using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Security.Claims;
using WMS.Data;
using WMS_Inventory_System.Data;
using WMS_Inventory_System.Models;

namespace WMS_Inventory_System.Controllers
{
    public class LoginController : Controller
    {
        private readonly WMSDBContext _context;

        public LoginController(WMSDBContext context)
        {
            _context = context;
        }

        [HttpGet]
        public IActionResult Login()
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            var role = HttpContext.Session.GetString("UserRole");

            if (userId != null && !string.IsNullOrEmpty(role))
            {
                return role switch
                {
                    "Counter" => RedirectToAction("Index", "Counter"),
                    "Audit" => RedirectToAction("Index", "Audit"),
                    "Team Leader" => RedirectToAction("Index", "TeamLead"),
                    "Verifier" => RedirectToAction("Index", "Verifier"),
                    "Loss Prevention" => RedirectToAction("Index", "LossPrevention"),
                    _ => RedirectToAction("Index", "Home")
                };
            }

            // 4. If they aren't logged in, then (and only then) show the login view
            return View(new LoginModel());
        }

        [HttpPost]
        public async Task<IActionResult> Login(LoginModel model)
        {
            if (!ModelState.IsValid) return View(model);

            var user = _context.Users.FirstOrDefault(u =>
                u.Username == model.Username &&
                u.Password == model.Password &&
                u.IsActive == true);

            if (user != null)
            {
                // 1. Handle Session (Stored in SQL table now)
                var sessionToken = Guid.NewGuid().ToString();
                HttpContext.Session.SetString("SessionToken", sessionToken);
                HttpContext.Session.SetString("UserRole", user.Role);
                HttpContext.Session.SetInt32("UserId", user.UserId);
                HttpContext.Session.SetString("FullName", user.FullName ?? "");

                user.SessionToken = sessionToken;
                await _context.SaveChangesAsync();

                // 2. Handle Persistent Cookie (Stored on Handheld Device storage)
                var claims = new List<Claim>
                {
                    new Claim(ClaimTypes.NameIdentifier, user.UserId.ToString()),
                    new Claim(ClaimTypes.Name, user.Username),
                    new Claim(ClaimTypes.Role, user.Role)
                };

                var claimsIdentity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
                var authProperties = new AuthenticationProperties
                {
                    IsPersistent = true, // THIS IS THE FIX FOR THE WAREHOUSE
                    ExpiresUtc = DateTimeOffset.UtcNow.AddYears(1)
                };

                await HttpContext.SignInAsync(
                    CookieAuthenticationDefaults.AuthenticationScheme,
                    new ClaimsPrincipal(claimsIdentity),
                    authProperties);

                // 3. Redirect
                return user.Role switch
                {
                    "Counter" => RedirectToAction("Index", "Counter"),
                    "Audit" => RedirectToAction("Index", "Audit"),
                    "Team Leader" => RedirectToAction("Index", "TeamLead"),
                    "Verifier" => RedirectToAction("Index", "Verifier"),
                    "Loss Prevention" => RedirectToAction("Index", "LossPrevention"),
                    _ => RedirectToAction("Index", "Home")
                };
            }

            ModelState.AddModelError(string.Empty, "Invalid login attempt.");
            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> Logout()
        {
            // Clear the SQL Session
            HttpContext.Session.Clear();

            // Clear the Persistent Cookie
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);

            return RedirectToAction("Login", "Login");
        }
    }
}