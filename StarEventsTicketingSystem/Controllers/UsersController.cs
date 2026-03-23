using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StarEventsTicketingSystem.Data;
using StarEventsTicketingSystem.Models;
using System.Security.Cryptography;
using System.Text;

namespace StarEventsTicketingSystem.Controllers
{
    public class UsersController : Controller
    {
        private readonly ApplicationDbContext _context;

        public UsersController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Users()
        {
            var users = await _context.Users
                .OrderByDescending(u => u.CreatedAt)
                .ToListAsync();

            return View("~/Views/Admin/Users.cshtml", users);
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(User user, string Password)
        {
            if (!ModelState.IsValid)
            {
                TempData["Error"] = "Invalid user data!";
                return RedirectToAction(nameof(Users));
            }

            user.PasswordHash = HashPassword(Password);
            user.CreatedAt = DateTime.Now;

            _context.Users.Add(user);
            await _context.SaveChangesAsync();

            TempData["Success"] = "User added successfully!";
            return RedirectToAction(nameof(Users)); 
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(User user, string? Password)
        {
            var existing = await _context.Users.FindAsync(user.UserId);
            if (existing == null)
            {
                TempData["Error"] = "User not found!";
                return RedirectToAction(nameof(Users));
            }

            existing.FullName = user.FullName;
            existing.Email = user.Email;
            existing.Role = user.Role;
            existing.Phone = user.Phone;
            existing.LoyaltyPoints = user.LoyaltyPoints;

            if (!string.IsNullOrEmpty(Password))
                existing.PasswordHash = HashPassword(Password);

            await _context.SaveChangesAsync();

            TempData["Success"] = "User updated successfully!";
            return RedirectToAction(nameof(Users)); 
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var user = await _context.Users.FindAsync(id);
            if (user == null)
            {
                TempData["Error"] = "User not found!";
                return RedirectToAction(nameof(Users));
            }

            _context.Users.Remove(user);
            await _context.SaveChangesAsync();

            TempData["Success"] = "User deleted successfully!";
            return RedirectToAction(nameof(Users)); 
        }

        private string HashPassword(string password)
        {
            using (var sha = SHA256.Create())
            {
                var bytes = Encoding.UTF8.GetBytes(password);
                var hash = sha.ComputeHash(bytes);
                return Convert.ToBase64String(hash);
            }
        }
    }
}
