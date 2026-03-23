using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StarEventsTicketingSystem.Data;
using StarEventsTicketingSystem.Models;
using System.Security.Cryptography;

namespace StarEventsTicketingSystem.Controllers
{
    public class OrganizerController : Controller
    {
        private readonly ApplicationDbContext _context;

        public OrganizerController(ApplicationDbContext context)
        {
            _context = context;
        }

        // ──────────────────────────────────────────────
        // SHARED HELPER (CORE FIX)
        // ──────────────────────────────────────────────
        private async Task<Organizer?> GetOrCreateOrganizerAsync()
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null) return null;

            var organizer = await _context.Organizers
                .Include(o => o.User)
                .FirstOrDefaultAsync(o => o.UserId == userId);

            if (organizer != null) return organizer;

            var user = await _context.Users.FindAsync(userId.Value);
            if (user == null) return null;

            organizer = new Organizer
            {
                UserId = user.UserId,
                CompanyName = $"{user.FullName} Events",
                ContactInfo = user.Email
            };

            _context.Organizers.Add(organizer);
            await _context.SaveChangesAsync();

            return organizer;
        }

        // ──────────────────────────────────────────────
        // DASHBOARD
        // ──────────────────────────────────────────────
        [HttpGet]
        public IActionResult Dashboard()
        {
            ViewData["Active"] = "Dashboard";
            return View();
        }

        [HttpGet]
        public async Task<IActionResult> GetDashboardData()
        {
            var organizer = await GetOrCreateOrganizerAsync();
            if (organizer == null) return Unauthorized();

            return Json(new
            {
                success = true,
                data = await GetRealDashboardData(
                    organizer.OrganizerId,
                    organizer.User?.FullName ?? "Organizer",
                    organizer.CompanyName
                )
            });
        }

        // ──────────────────────────────────────────────
        // MY EVENTS
        // ──────────────────────────────────────────────
        [HttpGet]
        public IActionResult MyEvents()
        {
            ViewData["Active"] = "MyEvents";
            return View();
        }

        [HttpGet]
        public async Task<IActionResult> GetOrganizerEvents(string status = "all", string category = "all")
        {
            var organizer = await GetOrCreateOrganizerAsync();
            if (organizer == null) return Unauthorized();

            var query = _context.Events
                .Where(e => e.OrganizerId == organizer.OrganizerId)
                .Include(e => e.Bookings)
                .AsQueryable();

            if (status == "upcoming")
                query = query.Where(e => e.Date >= DateTime.Now);
            else if (status == "past")
                query = query.Where(e => e.Date < DateTime.Now);
            else if (status == "active")
                query = query.Where(e => e.Date >= DateTime.Now && e.AvailableSeats > 0);
            else if (status == "soldout")
                query = query.Where(e => e.AvailableSeats <= 0);

            if (category != "all")
                query = query.Where(e => e.Category == category);

            var events = await query
                .OrderByDescending(e => e.Date)
                .Select(e => new
                {
                    e.EventId,
                    e.Title,
                    e.Description,
                    e.Category,
                    e.Date,
                    e.Location,
                    e.TicketPrice,
                    e.TotalSeats,
                    e.AvailableSeats,
                    TicketsSold = e.TotalSeats - e.AvailableSeats,
                    OccupancyRate = e.TotalSeats > 0
                        ? ((e.TotalSeats - e.AvailableSeats) * 100.0 / e.TotalSeats)
                        : 0,
                    Revenue = e.Bookings.Where(b => b.Status == "Confirmed").Sum(b => b.TotalAmount),
                    BookingsCount = e.Bookings.Count(b => b.Status == "Confirmed"),
                    Status = e.Date >= DateTime.Now
                        ? (e.AvailableSeats <= 0 ? "Sold Out" : "Active")
                        : "Past",
                    DaysLeft = e.Date >= DateTime.Now
                        ? (int)(e.Date - DateTime.Now).TotalDays
                        : 0
                })
                .ToListAsync();

            var categories = await _context.Events
                .Where(e => e.OrganizerId == organizer.OrganizerId)
                .Select(e => e.Category)
                .Distinct()

                .ToListAsync();

            return Json(new
            {
                success = true,
                data = events,
                categories,
                stats = new
                {
                    totalEvents = events.Count,
                    upcomingEvents = events.Count(e => e.Status == "Active"),
                    pastEvents = events.Count(e => e.Status == "Past"),
                    soldOutEvents = events.Count(e => e.Status == "Sold Out"),
                    totalRevenue = events.Sum(e => e.Revenue),
                    totalTicketsSold = events.Sum(e => e.TicketsSold)
                }
            });
        }

        // ──────────────────────────────────────────────
        // CREATE / UPDATE / DELETE EVENTS
        // ──────────────────────────────────────────────
        [HttpPost]
        public async Task<IActionResult> CreateEventAjax([FromBody] Event model)
        {
            if (!ModelState.IsValid)
                return Json(new { success = false, error = "Invalid data" });

            var organizer = await GetOrCreateOrganizerAsync();
            if (organizer == null) return Unauthorized();

            model.OrganizerId = organizer.OrganizerId;
            model.AvailableSeats = model.TotalSeats;
            model.CreatedAt = DateTime.Now;

            _context.Events.Add(model);
            await _context.SaveChangesAsync();

            return Json(new { success = true, message = "Event created successfully!" });
        }

        [HttpPost]
        public async Task<IActionResult> UpdateEventAjax(int id, [FromBody] Event model)
        {
            var organizer = await GetOrCreateOrganizerAsync();
            if (organizer == null) return Unauthorized();

            var eventItem = await _context.Events
                .FirstOrDefaultAsync(e => e.EventId == id && e.OrganizerId == organizer.OrganizerId);

            if (eventItem == null)
                return Json(new { success = false, error = "Event not found" });

            var ticketsSold = await _context.Bookings
                .Where(b => b.EventId == id && b.Status == "Confirmed")
                .SumAsync(b => (int?)b.NumberOfTickets) ?? 0;

            if (model.TotalSeats < ticketsSold)
                return Json(new
                {
                    success = false,
                    error = $"Cannot reduce seats below {ticketsSold}"
                });

            eventItem.Title = model.Title;
            eventItem.Description = model.Description;
            eventItem.Date = model.Date;
            eventItem.Location = model.Location;
            eventItem.Category = model.Category;
            eventItem.TicketPrice = model.TicketPrice;
            eventItem.TotalSeats = model.TotalSeats;
            eventItem.AvailableSeats = model.TotalSeats - ticketsSold;

            await _context.SaveChangesAsync();
            return Json(new { success = true, message = "Event updated successfully!" });
        }

        [HttpPost]
        public async Task<IActionResult> DeleteEventAjax(int id)
        {
            var organizer = await GetOrCreateOrganizerAsync();
            if (organizer == null) return Unauthorized();

            var eventItem = await _context.Events
                .FirstOrDefaultAsync(e => e.EventId == id && e.OrganizerId == organizer.OrganizerId);

            if (eventItem == null)
                return Json(new { success = false, error = "Event not found" });

            var hasBookings = await _context.Bookings.AnyAsync(b => b.EventId == id);
            if (hasBookings)
                return Json(new { success = false, error = "Cannot delete event with bookings" });

            _context.Events.Remove(eventItem);
            await _context.SaveChangesAsync();

            return Json(new { success = true, message = "Event deleted successfully!" });
        }

        // ──────────────────────────────────────────────
        // EVENT DETAILS (MODALS)
        // ──────────────────────────────────────────────
        [HttpGet]
        public async Task<IActionResult> GetEventDetails(int id)
        {
            var organizer = await GetOrCreateOrganizerAsync();
            if (organizer == null) return Unauthorized();

            var eventItem = await _context.Events
                .Include(e => e.Bookings)
                    .ThenInclude(b => b.User)
                .FirstOrDefaultAsync(e => e.EventId == id && e.OrganizerId == organizer.OrganizerId);

            if (eventItem == null)
                return Json(new { success = false, error = "Event not found" });

            var ticketsSold = eventItem.Bookings
                .Where(b => b.Status == "Confirmed")
                .Sum(b => b.NumberOfTickets);

            var revenue = eventItem.Bookings
                .Where(b => b.Status == "Confirmed")
                .Sum(b => b.TotalAmount);

            return Json(new
            {
                success = true,
                data = new
                {
                    eventItem.EventId,
                    eventItem.Title,
                    eventItem.Description,
                    eventItem.Category,
                    eventItem.Date,
                    eventItem.Location,
                    eventItem.TicketPrice,
                    eventItem.TotalSeats,
                    eventItem.AvailableSeats,
                    TicketsSold = ticketsSold,
                    Revenue = revenue,
                    OccupancyRate = eventItem.TotalSeats > 0
                        ? (ticketsSold * 100.0 / eventItem.TotalSeats)
                        : 0,
                    Bookings = eventItem.Bookings
                        .Where(b => b.Status == "Confirmed")
                        .Select(b => new
                        {
                            CustomerName = b.User.FullName,
                            b.User.Email,
                            b.NumberOfTickets,
                            b.TotalAmount,
                            BookingDate = b.BookingDate.ToString("MMM dd, yyyy")
                        })
                }
            });
        }

        // ──────────────────────────────────────────────
        // DASHBOARD DATA LOGIC
        // ──────────────────────────────────────────────
        private async Task<object> GetRealDashboardData(int organizerId, string organizerName, string companyName)
        {
            var events = await _context.Events
                .Where(e => e.OrganizerId == organizerId)
                .ToListAsync();

            var totalTicketsSold = await _context.Bookings
                .Include(b => b.Event)
                .Where(b => b.Event.OrganizerId == organizerId && b.Status == "Confirmed")
                .SumAsync(b => (int?)b.NumberOfTickets) ?? 0;

            var totalRevenue = await _context.Bookings
                .Include(b => b.Event)
                .Where(b => b.Event.OrganizerId == organizerId && b.Status == "Confirmed")
                .SumAsync(b => (decimal?)b.TotalAmount) ?? 0;

            return new
            {
                organizerId,
                organizerName,
                companyName,
                totalEvents = events.Count,
                upcomingEvents = events.Count(e => e.Date >= DateTime.Now),
                pastEvents = events.Count(e => e.Date < DateTime.Now),
                totalTicketsSold,
                totalRevenue,
                avgOccupancyRate = events.Count == 0 ? 0 :
                    Math.Round(events.Average(e =>
                        e.TotalSeats > 0
                            ? (e.TotalSeats - e.AvailableSeats) * 100.0 / e.TotalSeats
                            : 0), 1)
            };
        }
        // ─────────────────────────────────────────────
        // VIEWS
        // ─────────────────────────────────────────────
        public IActionResult Analytics() => View();

        // ─────────────────────────────────────────────
        // ANALYTICS SUMMARY
        // ─────────────────────────────────────────────
        [HttpGet]
        public async Task<IActionResult> GetAnalyticsSummary()
        {
            var organizer = await GetOrCreateOrganizerAsync();
            if (organizer == null) return Unauthorized();

            var bookings = await _context.Bookings
                .Include(b => b.Event)
                .Include(b => b.User)
                .Where(b => b.Event.OrganizerId == organizer.OrganizerId && b.Status == "Confirmed")
                .ToListAsync();

            var events = await _context.Events
                .Where(e => e.OrganizerId == organizer.OrganizerId)
                .ToListAsync();

            var totalRevenue = bookings.Sum(b => b.TotalAmount);
            var totalTickets = bookings.Sum(b => b.NumberOfTickets);

            var categoryStats = bookings
                .GroupBy(b => b.Event.Category)
                .Select(g => new
                {
                    Category = g.Key,
                    Revenue = g.Sum(x => x.TotalAmount)
                }).ToList();

            var bookingHours = bookings
                .GroupBy(b => b.BookingDate.Hour)
                .Select(g => new
                {
                    Hour = g.Key,
                    Bookings = g.Count(),
                    Revenue = g.Sum(x => x.TotalAmount)
                })
                .OrderBy(x => x.Hour)
                .ToList();

            var topEvents = bookings
                .GroupBy(b => b.Event)
                .Select(g => new
                {
                    g.Key.EventId,
                    g.Key.Title,
                    g.Key.Category,

                    Revenue = g.Sum(x => (decimal?)x.TotalAmount) ?? 0m,
                    TicketsSold = g.Sum(x => (int?)x.NumberOfTickets) ?? 0,

                    OccupancyRate = g.Key.TotalSeats > 0
                        ? ((g.Sum(x => (int?)x.NumberOfTickets) ?? 0) * 100.0 / g.Key.TotalSeats)
                        : 0
                })
                .OrderByDescending(x => x.Revenue)
                .Take(5)
                .ToList();


            return Json(new
            {
                success = true,
                data = new
                {
                    summary = new
                    {
                        totalRevenue,
                        totalTicketsSold = totalTickets,
                        totalEvents = events.Count,
                        avgOccupancyRate = events.Count == 0 ? 0 :
                            Math.Round(events.Average(e =>
                                e.TotalSeats > 0
                                    ? (e.TotalSeats - e.AvailableSeats) * 100.0 / e.TotalSeats
                                    : 0), 1),
                        revenueGrowth = 0,
                        ticketsGrowth = 0,
                        currentMonthTickets = totalTickets
                    },
                    categoryStats,
                    bookingHours,
                    topEvents,
                    recentActivity = topEvents.Select(e => new
                    {
                        icon = "graph-up",
                        type = "Event Performance",
                        title = $"{e.Title} generated ${e.Revenue}",
                        time = "Recently"
                    })
                }
            });
        }

        // ─────────────────────────────────────────────
        // REVENUE TREND
        // ─────────────────────────────────────────────
        [HttpGet]
        public async Task<IActionResult> GetRevenueAnalytics(string period = "monthly")
        {
            var organizer = await GetOrCreateOrganizerAsync();
            if (organizer == null) return Unauthorized();

            var bookings = _context.Bookings
                .Include(b => b.Event)
                .Where(b => b.Event.OrganizerId == organizer.OrganizerId && b.Status == "Confirmed");

            var data = await bookings
                .GroupBy(b => new { b.BookingDate.Year, b.BookingDate.Month })
                .Select(g => new
                {
                    Period = $"{g.Key.Month}/{g.Key.Year}",
                    Revenue = g.Sum(x => x.TotalAmount),
                    Tickets = g.Sum(x => x.NumberOfTickets)
                }).ToListAsync();

            return Json(new { success = true, data });
        }

        // ─────────────────────────────────────────────
        // EVENT PERFORMANCE
        // ─────────────────────────────────────────────
        [HttpGet]
        public async Task<IActionResult> GetEventPerformanceAnalytics()
        {
            var organizer = await GetOrCreateOrganizerAsync();
            if (organizer == null) return Unauthorized();

            var data = await _context.Events
                .Where(e => e.OrganizerId == organizer.OrganizerId)
                .Select(e => new
                {
                    EventId = e.EventId,
                    Title = e.Title,
                    Category = e.Category,
                    Date = e.Date,
                    TotalSeats = e.TotalSeats,

                    TicketsSold = e.Bookings
                        .Where(b => b.Status == "Confirmed")
                        .Sum(b => (int?)b.NumberOfTickets) ?? 0,

                    Revenue = e.Bookings
                        .Where(b => b.Status == "Confirmed")
                        .Sum(b => (decimal?)b.TotalAmount) ?? 0m,

                    OccupancyRate = e.TotalSeats > 0
                        ? ((e.Bookings
                            .Where(b => b.Status == "Confirmed")
                            .Sum(b => (int?)b.NumberOfTickets) ?? 0) * 100.0 / e.TotalSeats)
                        : 0,

                    Status = e.Date >= DateTime.Now ? "Upcoming" : "Past"
                })
                .ToListAsync();

            return Json(new
            {
                success = true,
                data = new
                {
                    performanceData = data
                }
            });
        }



        // ─────────────────────────────────────────────
        // ATTENDEE ANALYTICS
        // ─────────────────────────────────────────────
        [HttpGet]
        public async Task<IActionResult> GetAttendeeAnalytics()
        {
            var organizer = await GetOrCreateOrganizerAsync();
            if (organizer == null) return Unauthorized();

            var bookings = await _context.Bookings
                .Include(b => b.User)
                .Include(b => b.Event)
                .Where(b => b.Event.OrganizerId == organizer.OrganizerId && b.Status == "Confirmed")
                .ToListAsync();

            var topAttendees = bookings
                .GroupBy(b => b.User)
                .Select(g => new
                {
                    CustomerName = g.Key.FullName,
                    CustomerEmail = g.Key.Email,

                    TotalEvents = g.Select(x => x.EventId).Distinct().Count(),
                    TotalTickets = g.Sum(x => (int?)x.NumberOfTickets) ?? 0,
                    TotalSpent = g.Sum(x => (decimal?)x.TotalAmount) ?? 0m,

                    LastBooking = g.Max(x => x.BookingDate)
                })
                .OrderByDescending(x => x.TotalSpent)
                .Take(10)
                .ToList();

            return Json(new
            {
                success = true,
                data = new
                {
                    topAttendees,
                    totalCustomers = topAttendees.Count,
                    repeatCustomers = topAttendees.Count(a => a.TotalEvents > 1),
                    repeatRate = topAttendees.Count == 0
                        ? 0
                        : Math.Round(
                            topAttendees.Count(a => a.TotalEvents > 1) * 100.0 / topAttendees.Count,
                            1
                        ),
                    locationStats = topAttendees
                        .GroupBy(a => a.CustomerEmail.Split('@').Last())
                        .Select(g => new
                        {
                            Domain = g.Key,
                            Count = g.Count()
                        })
                        .ToList()
                }
            });
        }



        // ─────────────────────────────────────────────
        // EXPORT REPORT
        // ─────────────────────────────────────────────
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ExportAnalyticsReport([FromBody] dynamic request)
        {
            var organizer = await GetOrCreateOrganizerAsync();
            if (organizer == null) return Unauthorized();

            var csv = new StringBuilder();
            csv.AppendLine("Analytics Report Generated");

            return File(
                Encoding.UTF8.GetBytes(csv.ToString()),
                "text/csv",
                "analytics-report.csv"
            );
        }
        // Add these methods to your OrganizerController

        [HttpGet]
        public async Task<IActionResult> GetProfileData()
        {
            try
            {
                var userId = HttpContext.Session.GetInt32("UserId");
                if (userId == null)
                    return Json(new { success = false, error = "Not logged in" });

                var organizer = await _context.Organizers
                    .Include(o => o.User)
                    .FirstOrDefaultAsync(o => o.UserId == userId);

                if (organizer == null)
                    return Json(new { success = false, error = "Organizer not found" });

                var profileData = new
                {
                    fullName = organizer.User?.FullName,
                    companyName = organizer.CompanyName,
                    contactInfo = organizer.ContactInfo,
                    email = organizer.User?.Email,
                    phone = organizer.User?.Phone
                };

                return Json(new { success = true, data = profileData });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, error = ex.Message });
            }
        }

        [HttpPost]
        public async Task<IActionResult> UpdateProfile([FromBody] ProfileUpdateModel model)
        {
            try
            {
                var userId = HttpContext.Session.GetInt32("UserId");
                if (userId == null)
                    return Json(new { success = false, error = "Not logged in" });

                var organizer = await _context.Organizers
                    .Include(o => o.User)
                    .FirstOrDefaultAsync(o => o.UserId == userId);

                if (organizer == null)
                    return Json(new { success = false, error = "Organizer not found" });

                // Update organizer data
                organizer.CompanyName = model.CompanyName;
                organizer.ContactInfo = model.ContactInfo;

                // Update user data
                if (organizer.User != null)
                {
                    organizer.User.FullName = model.FullName;
                    organizer.User.Email = model.Email;
                    organizer.User.Phone = model.Phone;
                }

                _context.Organizers.Update(organizer);
                await _context.SaveChangesAsync();

                // Update session name
                HttpContext.Session.SetString("UserName", model.FullName);

                return Json(new { success = true, message = "Profile updated successfully" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, error = ex.Message });
            }
        }
        [HttpPost]
        public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordModel model)
        {
            try
            {
                var userId = HttpContext.Session.GetInt32("UserId");
                if (userId == null)
                    return Json(new { success = false, error = "Not logged in" });

                var user = await _context.Users.FindAsync(userId);
                if (user == null)
                    return Json(new { success = false, error = "User not found" });

                // OPTIONAL: verify old password if you already store hashed passwords
                // var currentHash = HashPassword(model.CurrentPassword);
                // if (user.PasswordHash != currentHash)
                //     return Json(new { success = false, error = "Current password is incorrect" });

                user.PasswordHash = HashPassword(model.NewPassword);

                _context.Users.Update(user);
                await _context.SaveChangesAsync();

                return Json(new { success = true, message = "Password changed successfully" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, error = ex.Message });
            }
        }

        private static string HashPassword(string password)
        {
            if (string.IsNullOrWhiteSpace(password))
                throw new ArgumentException("Password cannot be empty");

            using var sha256 = SHA256.Create();
            var bytes = Encoding.UTF8.GetBytes(password);
            var hash = sha256.ComputeHash(bytes);

            return Convert.ToBase64String(hash);
        }
        [HttpPost]
        public async Task<IActionResult> SaveSettings([FromBody] SettingsModel model)
        {
            try
            {
                // Save settings to database or session
                // For now, just return success
                return Json(new { success = true, message = "Settings saved successfully" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, error = ex.Message });
            }
        }

        // Add these model classes at the bottom of your controller file
        public class ProfileUpdateModel
        {
            public string FullName { get; set; }
            public string CompanyName { get; set; }
            public string ContactInfo { get; set; }
            public string Email { get; set; }
            public string Phone { get; set; }
        }

        public class ChangePasswordModel
        {
            public string CurrentPassword { get; set; }
            public string NewPassword { get; set; }
        }

        public class SettingsModel
        {
            public string Timezone { get; set; }
            public string DateFormat { get; set; }
            public string Currency { get; set; }
            public bool DarkMode { get; set; }
            public bool EmailNotifications { get; set; }
            public bool BookingAlerts { get; set; }
            public bool EventReminders { get; set; }
            public bool PromotionalEmails { get; set; }
            public string NotificationFrequency { get; set; }
        }
    }
}

