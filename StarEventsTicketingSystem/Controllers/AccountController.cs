using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StarEventsTicketingSystem.Data;
using StarEventsTicketingSystem.Models;
using StarEventsTicketingSystem.Models.ViewModels;
using System.Security.Cryptography;
using StarEventsTicketingSystem.Services;
using System.Text;

namespace StarEventsTicketingSystem.Controllers
{
    public class AccountController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IEmailSender _emailSender;

        public AccountController(ApplicationDbContext context, IEmailSender emailSender)
        {
            _context = context;
            _emailSender = emailSender;
        }

        // REGISTRATION
        [HttpGet]
        public IActionResult Register()
        {
            return View(new User());
        }

        [HttpPost]
        public async Task<IActionResult> Register(User model)
        {
            if (string.IsNullOrWhiteSpace(model.Email))
            {
                ViewBag.Error = "Email is required.";
                return View(model);
            }
            if (await _context.Users.AnyAsync(u => u.Email == model.Email))
            {
                ViewBag.Error = "Email already exists.";
                return View(model);
            }
            model.PasswordHash = HashPassword(model.PasswordHash);
            model.CreatedAt = DateTime.Now;
            model.LoyaltyPoints = 0;
            model.Phone ??= "";
            model.Role ??= "Customer";
            _context.Users.Add(model);
            await _context.SaveChangesAsync();
            TempData["Success"] = "User registered! Please log in.";
            return RedirectToAction("Login");
        }

        // LOGIN
        [HttpGet]
        public IActionResult Login()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Login(string email, string password)
        {
            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
            {
                ViewBag.Error = "Email and password required.";
                return View();
            }

            if (email == "admin@test.com" && password == "admin123")
            {
                var adminUser = await _context.Users
                    .FirstOrDefaultAsync(u => u.Email == "admin@test.com" && u.Role == "Admin");

                if (adminUser == null)
                {
                    adminUser = new User
                    {
                        FullName = "Administrator",
                        Email = "admin@test.com",
                        PasswordHash = HashPassword("admin123"),
                        Role = "Admin",
                        LoyaltyPoints = 0,
                        CreatedAt = DateTime.Now,
                        Phone = ""
                    };
                    _context.Users.Add(adminUser);
                    await _context.SaveChangesAsync();
                }

                HttpContext.Session.SetInt32("UserId", adminUser.UserId);
                HttpContext.Session.SetString("Role", "Admin");
                HttpContext.Session.SetString("UserName", "Administrator");

                TempData["Success"] = "Logged in as Administrator!";
                return RedirectToAction("Dashboard", "Admin");
            }

            var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == email);

            if (user != null && VerifyPassword(password, user.PasswordHash))
            {
                HttpContext.Session.SetInt32("UserId", user.UserId);
                HttpContext.Session.SetString("Role", user.Role);
                HttpContext.Session.SetString("UserName", user.FullName);

                TempData["Success"] = $"Welcome back, {user.FullName}!";

                if (user.Role == "Admin")
                    return RedirectToAction("Dashboard", "Admin");
                if (user.Role == "Organizer")
                    return RedirectToAction("Dashboard", "Organizer");

                return RedirectToAction("Index", "Customer");
            }

            ViewBag.Error = "Invalid email or password.";
            return View();
        }

        // LOGOUT
        public IActionResult Logout()
        {
            HttpContext.Session.Clear();
            TempData["Success"] = "You have been logged out successfully.";
            return RedirectToAction("Login");
        }

        // FORGOT PASSWORD
        [HttpGet]
        public IActionResult ForgotPassword() => View();

        [HttpPost]
        public async Task<IActionResult> ForgotPassword(string email)
        {
            if (string.IsNullOrEmpty(email))
            {
                ModelState.AddModelError("", "Email is required");
                return View();
            }

            if (email == "admin@test.com")
            {
                TempData["Error"] = "Password reset not available for admin account. Contact system administrator.";
                return RedirectToAction("ForgotPassword");
            }

            var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == email);
            if (user == null)
            {
                return RedirectToAction("ForgotPasswordConfirmation");
            }

            var token = Guid.NewGuid().ToString();
            user.ResetToken = token;
            user.TokenExpiry = DateTime.Now.AddHours(1);
            await _context.SaveChangesAsync();

            var resetUrl = Url.Action(
                "ResetPassword",
                "Account",
                new { token = token, email = user.Email },
                protocol: HttpContext.Request.Scheme
            );

            await _emailSender.SendEmailAsync(user.Email, "Reset Password - StarEvents",
                $"Click <a href='{resetUrl}'>here</a> to reset your password. This link expires in 1 hour.");

            return RedirectToAction("ForgotPasswordConfirmation");
        }

        public IActionResult ForgotPasswordConfirmation() => View();

        [HttpGet]
        public IActionResult ResetPassword(string email, string token)
        {
            if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(token))
                return RedirectToAction("Login");

            if (email == "admin@test.com")
            {
                TempData["Error"] = "Password reset not available for admin account.";
                return RedirectToAction("Login");
            }

            var model = new ResetPasswordViewModel
            {
                Email = email,
                Token = token
            };
            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> ResetPassword(ResetPasswordViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            if (model.Email == "admin@test.com")
            {
                ModelState.AddModelError("", "Password reset not available for admin account.");
                return View(model);
            }

            var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == model.Email && u.ResetToken == model.Token);
            if (user == null || user.TokenExpiry < DateTime.Now)
            {
                ModelState.AddModelError("", "Invalid or expired token.");
                return View(model);
            }

            user.PasswordHash = HashPassword(model.NewPassword);
            user.ResetToken = null;
            user.TokenExpiry = null;

            _context.Users.Update(user);
            await _context.SaveChangesAsync();

            TempData["Message"] = "Password reset successfully! You can now login.";
            return RedirectToAction("Login");
        }

        [HttpGet]
        [Route("/reset-admin")]
        public async Task<IActionResult> ResetAdmin()
        {
            if (!HttpContext.Request.Host.Host.Contains("localhost"))
            {
                return Content("Access denied. This endpoint is only available in development.");
            }

            try
            {
                var adminUser = await _context.Users
                    .FirstOrDefaultAsync(u => u.Email == "admin@test.com" && u.Role == "Admin");

                if (adminUser == null)
                {
                    adminUser = new User
                    {
                        FullName = "Administrator",
                        Email = "admin@test.com",
                        PasswordHash = HashPassword("admin123"),
                        Role = "Admin",
                        LoyaltyPoints = 0,
                        CreatedAt = DateTime.Now,
                        Phone = ""
                    };
                    _context.Users.Add(adminUser);
                }
                else
                {
                    adminUser.PasswordHash = HashPassword("admin123");
                    _context.Users.Update(adminUser);
                }

                await _context.SaveChangesAsync();

                return Content(@"
                    <html>
                    <head><title>Admin Reset</title></head>
                    <body style='padding: 20px; font-family: Arial;'>
                        <h1 style='color: green;'>✓ Admin Account Reset Successfully!</h1>
                        <p><strong>Login Credentials:</strong></p>
                        <ul>
                            <li><strong>Email:</strong> admin@test.com</li>
                            <li><strong>Password:</strong> admin123</li>
                        </ul>
                        <p><a href='/Account/Login'>Click here to login</a></p>
                    </body>
                    </html>", "text/html");
            }
            catch (Exception ex)
            {
                return Content($"<h1 style='color: red;'>Error: {ex.Message}</h1>", "text/html");
            }
        }

        // HELPER METHODS
        private string HashPassword(string password)
        {
            using var sha256 = SHA256.Create();
            var bytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(password));
            return Convert.ToBase64String(bytes);
        }

        private bool VerifyPassword(string password, string hash)
        {
            return HashPassword(password) == hash;
        }
    }
}