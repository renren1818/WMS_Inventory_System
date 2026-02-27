using Microsoft.AspNetCore.Mvc;
using WMS.Data;
using WMS_Inventory_System.Data;
using WMS_Inventory_System.Models;
using System;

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
            return View();
        }

        [HttpPost]
        public IActionResult Login(LoginModel model)
        {
            if (ModelState.IsValid)
            {
                var user = _context.Users.FirstOrDefault(u => u.Username == model.Username && u.Password == model.Password && u.IsActive == true);

                if (user != null)
                {
                    // Generate a new session token
                    var sessionToken = Guid.NewGuid().ToString();

                    // Store the token in the session
                    HttpContext.Session.SetString("SessionToken", sessionToken);
                    HttpContext.Session.SetString("UserRole", user.Role);
                    HttpContext.Session.SetInt32("UserId", user.UserId);
                    HttpContext.Session.SetString("FullName", user.FullName ?? "");

                    // Store the token in the database
                    user.SessionToken = sessionToken;
                    _context.SaveChanges();

                    // Redirect based on role
                    if (user.Role == "Counter")
                        return RedirectToAction("Index", "Counter");
                    else if (user.Role == "Audit")
                        return RedirectToAction("Index", "Audit");
                    else if (user.Role == "Team Leader")
                        return RedirectToAction("Index", "TeamLead");
                    else if (user.Role == "Verifier")
                        return RedirectToAction("Index", "Verifier");
                    else if (user.Role == "Loss Prevention")
                        return RedirectToAction("Index", "LossPrevention");

                    return RedirectToAction("Index", "Home");
                }

                ModelState.AddModelError(string.Empty, "Invalid login attempt.");
            }

            return View(model);
        }

        [HttpPost]
        public IActionResult Logout()
        {
            HttpContext.Session.Clear();
            return RedirectToAction("Login", "Login");
        }
    }
}