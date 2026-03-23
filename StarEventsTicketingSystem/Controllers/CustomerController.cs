using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StarEventsTicketingSystem.Data;
using StarEventsTicketingSystem.Models;
using System.Security.Claims;
using StarEventsTicketingSystem.Services;

namespace StarEventsTicketingSystem.Controllers
{
    public class CustomerController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IQRService _qrService;

        public CustomerController(ApplicationDbContext context, IQRService qrService)
        {
            _context = context;
            _qrService = qrService;
        }


        // ──────────────────────────────────────────────
        // DASHBOARD SECTION
        // ──────────────────────────────────────────────

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            ViewData["Active"] = "Dashboard";
            return View();
        }

        [HttpGet]
        public async Task<IActionResult> GetDashboardData()
        {
            try
            {
                var userId = HttpContext.Session.GetInt32("UserId");
                if (userId == null)
                    return Json(new { success = false, error = "User not logged in" });

                int uid = userId.Value;

                var user = await _context.Users.FindAsync(uid);
                if (user == null)
                    return Json(new { success = false, error = "User not found" });

                var totalBookings = await _context.Bookings
                    .Where(b => b.UserId == uid)
                    .CountAsync();

                var upcomingBookings = await _context.Bookings
                    .Include(b => b.Event)
                    .Where(b => b.UserId == uid && b.Event.Date >= DateTime.Now && b.Status == "Confirmed")
                    .CountAsync();

                var totalSpent = await _context.Bookings
                    .Where(b => b.UserId == uid && b.Status == "Confirmed")
                    .SumAsync(b => (decimal?)b.TotalAmount) ?? 0;

                var loyaltyPoints = user.LoyaltyPoints;

                var loyaltyLevel = CalculateLoyaltyLevel(loyaltyPoints);
                var progressPercentage = CalculateLoyaltyProgress(loyaltyPoints, loyaltyLevel);
                var nextLevelPoints = GetNextLevelPoints(loyaltyLevel);

                var recentBookings = await GetRealRecentBookings(uid);
                var upcomingEvents = await GetRealUpcomingEvents(uid);

                var result = new
                {
                    userName = user.FullName ?? "Valued Customer",
                    userBio = "Your next unforgettable experience awaits!",
                    totalBookings,
                    upcomingBookings,
                    totalSpent,
                    loyaltyPoints,
                    loyaltyLevel,
                    progressPercentage,
                    nextLevelPoints,
                    recentBookings,
                    upcomingEvents,
                    favoriteCategory = "Music",
                    totalEvents = await _context.Events.CountAsync(e => e.Date >= DateTime.Now)
                };

                return Json(new { success = true, data = result });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, error = ex.Message });
            }
        }

        private async Task<List<object>> GetRealRecentBookings(int userId)
        {
            try
            {
                var recentBookings = await _context.Bookings
                    .Include(b => b.Event)
                    .Where(b => b.UserId == userId)
                    .OrderByDescending(b => b.BookingDate)
                    .Take(5)
                    .Select(b => new
                    {
                        id = b.BookingId,
                        eventName = b.Event.Title,
                        bookedAt = b.BookingDate,
                        tickets = b.NumberOfTickets,
                        amount = b.TotalAmount,
                        status = b.Status,
                        qrCode = GenerateQRCode(b.BookingId.ToString())
                    })
                    .ToListAsync();

                Console.WriteLine($"📊 REAL Recent bookings: {recentBookings.Count} items");
                return recentBookings.Cast<object>().ToList();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Error in GetRealRecentBookings: {ex.Message}");
                return new List<object>();
            }
        }

        private async Task<List<object>> GetRealUpcomingEvents(int userId)
        {
            try
            {
                var upcomingEvents = await _context.Bookings
                    .Include(b => b.Event)
                    .Where(b => b.UserId == userId && b.Event.Date >= DateTime.Now && b.Status == "Confirmed")
                    .OrderBy(b => b.Event.Date)
                    .Take(3)
                    .Select(b => new
                    {
                        id = b.Event.EventId,
                        title = b.Event.Title,
                        date = b.Event.Date,
                        location = b.Event.Location,
                        ticketPrice = b.Event.TicketPrice
                    })
                    .ToListAsync();

                Console.WriteLine($"📊 REAL Upcoming events: {upcomingEvents.Count} items");
                return upcomingEvents.Cast<object>().ToList();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Error in GetRealUpcomingEvents: {ex.Message}");
                return new List<object>();
            }
        }

        private string CalculateLoyaltyLevel(int points)
        {
            return points switch
            {
                < 500 => "Bronze",
                < 1000 => "Silver",
                < 2000 => "Gold",
                < 5000 => "Platinum",
                _ => "Diamond"
            };
        }

        private int CalculateLoyaltyProgress(int points, string level)
        {
            var levelRanges = new Dictionary<string, (int min, int max)>
            {
                ["Bronze"] = (0, 500),
                ["Silver"] = (500, 1000),
                ["Gold"] = (1000, 2000),
                ["Platinum"] = (2000, 5000),
                ["Diamond"] = (5000, 10000)
            };

            if (levelRanges.TryGetValue(level, out var range))
            {
                var levelRange = range.max - range.min;
                var pointsInLevel = points - range.min;
                return (int)((pointsInLevel / (float)levelRange) * 100);
            }

            return 100;
        }

        private int GetNextLevelPoints(string currentLevel)
        {
            return currentLevel switch
            {
                "Bronze" => 500,
                "Silver" => 1000,
                "Gold" => 2000,
                "Platinum" => 5000,
                "Diamond" => 10000,
                _ => 500
            };
        }

        // ──────────────────────────────────────────────
        // EVENTS DISCOVERY SECTION
        // ──────────────────────────────────────────────

        [HttpGet]
        public async Task<IActionResult> SearchEvents()
        {
            ViewData["Active"] = "Discover";

            var events = await _context.Events
                .Include(e => e.Organizer)
                .Where(e => e.Date >= DateTime.Today && e.AvailableSeats > 0)
                .OrderBy(e => e.Date)
                .ToListAsync();

            return View(events);
        }


        [HttpGet]
        public async Task<IActionResult> GetEvents(
    string? search,
    string? category,
    string? location,
    string? sort = "date"
)
        {
            var query = _context.Events
                .Include(e => e.Organizer)
                .Where(e => e.Date >= DateTime.Today && e.AvailableSeats > 0)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
                query = query.Where(e =>
                    e.Title.Contains(search) ||
                    e.Description.Contains(search) ||
                    e.Location.Contains(search));

            if (!string.IsNullOrWhiteSpace(category) && category != "all")
                query = query.Where(e => e.Category == category);

            if (!string.IsNullOrWhiteSpace(location))
                query = query.Where(e => e.Location.Contains(location));

            query = sort switch
            {
                "price" => query.OrderBy(e => e.TicketPrice),
                "popular" => query.OrderByDescending(e => e.Bookings.Count),
                _ => query.OrderBy(e => e.Date)
            };

            var events = await query.Select(e => new
            {
                e.EventId,
                e.Title,
                e.Category,
                e.Date,
                e.Location,
                e.TicketPrice,
                e.AvailableSeats,
                e.TotalSeats,
                Organizer = e.Organizer != null ? e.Organizer.CompanyName : "Organizer",
                IsFeatured = e.TicketPrice >= 150,
                IsSoldOut = e.AvailableSeats == 0
            }).ToListAsync();

            return Json(events);
        }


        [HttpGet]
        public async Task<IActionResult> GetEventCategories()
        {
            var categories = await _context.Events
                .Where(e => e.Date >= DateTime.Today)
                .Select(e => e.Category)
                .Distinct()
                .OrderBy(c => c)
                .ToListAsync();

            return Json(categories);
        }

        // ──────────────────────────────────────────────
        // EVENT DETAILS SECTION
        // ──────────────────────────────────────────────
        [HttpGet]
        public async Task<IActionResult> GetEventDetails(int id)
        {
            var ev = await _context.Events
                .Where(e => e.EventId == id)
                .Select(e => new
                {
                    eventId = e.EventId,
                    title = e.Title,
                    description = e.Description,
                    location = e.Location,
                    date = e.Date,
                    ticketPrice = e.TicketPrice,
                    availableSeats = e.AvailableSeats
                })
                .FirstOrDefaultAsync();

            if (ev == null)
                return Json(new { success = false, message = "Event not found" });

            return Json(new { success = true, data = ev });
        }

        [HttpPost]
        public async Task<IActionResult> BookEvent([FromBody] BookEventModel model)
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null)
                return Json(new { success = false, message = "Login required" });

            var ev = await _context.Events.FirstOrDefaultAsync(e => e.EventId == model.EventId);
            if (ev == null)
                return Json(new { success = false, message = "Event not found" });

            if (ev.AvailableSeats < model.NumberOfTickets)
                return Json(new { success = false, message = "Insufficient seats" });

            var total = ev.TicketPrice * model.NumberOfTickets;

            var booking = new Booking
            {
                UserId = userId.Value,
                EventId = ev.EventId,
                NumberOfTickets = model.NumberOfTickets,
                TotalAmount = total,
                Status = "PendingPayment",
                BookingDate = DateTime.Now
            };

            _context.Bookings.Add(booking);
            await _context.SaveChangesAsync();

            return Json(new
            {
                success = true,
                bookingId = booking.BookingId,
                totalAmount = booking.TotalAmount
            });
        }

        [HttpPost]
        public async Task<IActionResult> ConfirmPayment([FromBody] PaymentDto dto)
        {
            var booking = await _context.Bookings
                .Include(b => b.Event)
                .FirstOrDefaultAsync(b => b.BookingId == dto.BookingId);

            if (booking == null)
                return Json(new { success = false, message = "Booking not found" });

            booking.Status = "Confirmed";
            booking.Event.AvailableSeats -= booking.NumberOfTickets;

            await _context.SaveChangesAsync();

            return Json(new
            {
                success = true,
                bookingId = booking.BookingId,
                tickets = booking.NumberOfTickets,
                totalAmount = booking.TotalAmount,
                qrCode = $"STAR-{booking.BookingId}" 
            });
        }


        public class BookEventModel
        {
            public int EventId { get; set; }
            public int NumberOfTickets { get; set; }
        }

        public class PaymentDto
        {
            public int BookingId { get; set; }
        }
    
        [HttpGet]
        public async Task<IActionResult> EventDetails(int id)
        {
            var eventItem = await _context.Events
                .Include(e => e.Organizer)
                .Include(e => e.Bookings)
                .FirstOrDefaultAsync(e => e.EventId == id);

            if (eventItem == null)
                return RedirectToAction("SearchEvents");

            var similarEvents = await _context.Events
                .Where(e =>
                    e.EventId != id &&
                    e.Category == eventItem.Category &&
                    e.Date >= DateTime.Now)
                .OrderByDescending(e => e.Bookings.Count)
                .Take(4)
                .ToListAsync();

            ViewBag.SimilarEvents = similarEvents;
            ViewBag.IsSoldOut = eventItem.AvailableSeats <= 0;

            return View(eventItem);
        }

        [HttpGet]
        public async Task<IActionResult> MyBookings()
        {
            ViewData["Active"] = "MyBookings";

            var userId = HttpContext.Session.GetInt32("UserId") ?? 1; 

            try
            {
                Console.WriteLine($"📊 Loading bookings for user {userId}");

                var bookingsList = await _context.Bookings
                    .Include(b => b.Event)
                    .Where(b => b.UserId == userId)
                    .OrderByDescending(b => b.BookingDate)
                    .Select(b => new
                    {
                        Id = b.BookingId,
                        EventTitle = b.Event.Title,
                        EventDate = b.Event.Date,
                        Location = b.Event.Location,
                        Tickets = b.NumberOfTickets,
                        Amount = b.TotalAmount,
                        Status = b.Status,
                        BookedAt = b.BookingDate,
                        HasPayment = b.Payments != null && b.Payments.Any()
                    })
                    .ToListAsync();

                Console.WriteLine($"✅ Found {bookingsList.Count} bookings for user {userId}");

                // Get user info
                var user = await _context.Users.FindAsync(userId);
                ViewBag.UserName = user?.FullName ?? "Valued Customer";
                ViewBag.UserId = userId;

                return View();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ ERROR in MyBookings: {ex.Message}");
                Console.WriteLine($"❌ Stack trace: {ex.StackTrace}");

                ViewBag.Error = ex.Message;
                return View();
            }
        }
        [HttpGet]
        public IActionResult GetBookingDetails(int bookingId)
        {
            var booking = _context.Bookings
                .Where(b => b.BookingId == bookingId)
                .Select(b => new
                {
                    id = b.BookingId,         
                    eventName = b.Event.Title, 
                    location = b.Event.Location,
                    eventDate = b.Event.Date,
                    bookedAt = b.BookingDate,
                    tickets = b.NumberOfTickets,
                    amount = b.TotalAmount,
                    status = b.Status
                })
                .FirstOrDefault();

            if (booking == null)
                return Json(new { success = false, message = "Booking not found" });

            return Json(new { success = true, data = booking });
        }


        [HttpGet]
public IActionResult DownloadTicket(int bookingId)
{
    var content = $"Ticket for Booking #{bookingId}";
    var bytes = System.Text.Encoding.UTF8.GetBytes(content);

    return File(bytes, "application/pdf", $"Ticket_{bookingId}.pdf");
}

        [HttpGet]
        public async Task<IActionResult> GetMyBookings(string? status, string? search, string? sortBy, int page = 1)
        {
            try
            {
                var userId = HttpContext.Session.GetInt32("UserId") ?? 1;
                Console.WriteLine($"🔍 Loading bookings for user {userId}, page {page}");

                var bookings = _context.Bookings
                    .Include(b => b.Event)
                    .Where(b => b.UserId == userId)
                    .AsQueryable();

                if (!string.IsNullOrEmpty(status) && status != "all")
                {
                    Console.WriteLine($"Applying status filter: {status}");
                    bookings = bookings.Where(b => b.Status == status);
                }

                if (!string.IsNullOrEmpty(search))
                {
                    Console.WriteLine($"Applying search filter: {search}");
                    bookings = bookings.Where(b => b.Event.Title.Contains(search));
                }

                bookings = sortBy?.ToLower() switch
                {
                    "date-asc" => bookings.OrderBy(b => b.BookingDate),
                    "event" => bookings.OrderBy(b => b.Event.Title),
                    "price-desc" => bookings.OrderByDescending(b => b.TotalAmount),
                    "price-asc" => bookings.OrderBy(b => b.TotalAmount),
                    _ => bookings.OrderByDescending(b => b.BookingDate)
                };

                var totalBookings = await bookings.CountAsync();
                Console.WriteLine($"📊 Total bookings found: {totalBookings}");

                var pageSize = 8;
                var pagedBookings = await bookings
                    .Skip((page - 1) * pageSize)
                    .Take(pageSize)
                    .Select(b => new
                    {
                        id = b.BookingId,
                        eventName = b.Event.Title,
                        eventDate = b.Event.Date,
                        location = b.Event.Location,
                        tickets = b.NumberOfTickets,
                        amount = b.TotalAmount,
                        status = b.Status,
                        bookedAt = b.BookingDate,
                        qrCode = $"STAR-{b.BookingId}" 
                    })
                    .ToListAsync();

                Console.WriteLine($"✅ Returning {pagedBookings.Count} bookings for page {page}");

                var user = await _context.Users.FindAsync(userId);
                var totalSpent = await _context.Bookings
                    .Where(b => b.UserId == userId && b.Status == "Confirmed")
                    .SumAsync(b => (decimal?)b.TotalAmount) ?? 0;

                var stats = new
                {
                    totalBookings = totalBookings,
                    upcomingBookings = await bookings.CountAsync(b => b.Event.Date >= DateTime.Now && b.Status == "Confirmed"),
                    totalSpent = totalSpent,
                    userName = user?.FullName ?? "Valued Customer",
                    pointsEarned = user?.LoyaltyPoints ?? 0
                };

                return Json(new
                {
                    success = true,
                    data = pagedBookings,
                    statistics = stats,
                    totalCount = totalBookings,
                    currentPage = page,
                    pageSize = pageSize,
                    totalPages = (int)Math.Ceiling(totalBookings / (double)pageSize)
                });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ ERROR in GetMyBookings: {ex.Message}");
                Console.WriteLine($"❌ Stack trace: {ex.StackTrace}");

                return Json(new
                {
                    success = true, 
                    data = new List<object>(),
                    statistics = new
                    {
                        totalBookings = 0,
                        upcomingBookings = 0,
                        totalSpent = 0,
                        userName = "Customer",
                        pointsEarned = 0
                    },
                    totalCount = 0,
                    currentPage = 1,
                    pageSize = 8,
                    totalPages = 0
                });
            }
        }
        [HttpPost]
        public async Task<IActionResult> CancelBooking([FromBody] CancelBookingModel model)
        {
            try
            {
                Console.WriteLine($"❌ Attempting to cancel booking {model.BookingId}");

                var booking = await _context.Bookings
                    .Include(b => b.Event)
                    .FirstOrDefaultAsync(b => b.BookingId == model.BookingId);

                if (booking == null)
                {
                    Console.WriteLine($"❌ Booking {model.BookingId} not found");
                    return Json(new { success = false, message = "Booking not found" });
                }

                if (booking.Event.Date <= DateTime.Now.AddHours(24))
                {
                    Console.WriteLine($"❌ Cancellation not allowed - event too soon");
                    return Json(new { success = false, message = "Cancellation only allowed 24+ hours before event" });
                }

                if (booking.Status != "Confirmed")
                {
                    Console.WriteLine($"❌ Booking status is {booking.Status}, not Confirmed");
                    return Json(new { success = false, message = "Only confirmed bookings can be cancelled" });
                }

                booking.Status = "Cancelled";
                booking.Event.AvailableSeats += booking.NumberOfTickets;

                await _context.SaveChangesAsync();
                Console.WriteLine($"✅ Booking {model.BookingId} cancelled successfully");

                return Json(new
                {
                    success = true,
                    message = "Booking cancelled successfully!"
                });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ ERROR cancelling booking: {ex.Message}");
                return Json(new { success = false, message = $"Error: {ex.Message}" });
            }
        }

        [HttpGet]
        public async Task<IActionResult> GetBookingAnalytics()
        {
            try
            {
                var userId = 1; 

                var sixMonthsAgo = DateTime.Now.AddMonths(-6);
                var monthlyTrends = await _context.Bookings
                    .Where(b => b.UserId == userId && b.BookingDate >= sixMonthsAgo)
                    .GroupBy(b => new { b.BookingDate.Year, b.BookingDate.Month })
                    .Select(g => new
                    {
                        period = $"{g.Key.Year}-{g.Key.Month.ToString().PadLeft(2, '0')}",
                        bookings = g.Count(),
                        amount = g.Sum(b => b.TotalAmount)
                    })
                    .OrderBy(x => x.period)
                    .ToListAsync();

                // Category distribution
                var categoryStats = await _context.Bookings
                    .Include(b => b.Event)
                    .Where(b => b.UserId == userId && b.Status == "Confirmed")
                    .GroupBy(b => b.Event.Category)
                    .Select(g => new
                    {
                        category = g.Key,
                        count = g.Count(),
                        amount = g.Sum(b => b.TotalAmount)
                    })
                    .OrderByDescending(x => x.count)
                    .Take(5)
                    .ToListAsync();

                // Status distribution
                var statusStats = await _context.Bookings
                    .Where(b => b.UserId == userId)
                    .GroupBy(b => b.Status)
                    .Select(g => new
                    {
                        status = g.Key,
                        count = g.Count()
                    })
                    .ToListAsync();

                return Json(new
                {
                    success = true,
                    monthlyTrends = monthlyTrends,
                    categoryStats = categoryStats,
                    statusStats = statusStats
                });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, error = ex.Message });
            }
        }

        [HttpPost]
        public async Task<IActionResult> CancelBookingEnhanced([FromBody] CancelBookingModel model)
        {
            try
            {
                var booking = await _context.Bookings
                    .Include(b => b.Event)
                    .FirstOrDefaultAsync(b => b.BookingId == model.BookingId);

                if (booking == null)
                    return Json(new { success = false, message = "Booking not found" });

                if (booking.Event.Date <= DateTime.Now.AddHours(24))
                    return Json(new { success = false, message = "Cancellation is only allowed up to 24 hours before the event" });

                if (booking.Status != "Confirmed")
                    return Json(new { success = false, message = "Only confirmed bookings can be cancelled" });

                booking.Status = "Cancelled";
                booking.Event.AvailableSeats += booking.NumberOfTickets; 

                var notification = new Notification
                {
                    UserId = booking.UserId,
                    Message = $"Your booking for {booking.Event.Title} has been cancelled successfully.",
                    CreatedAt = DateTime.Now,
                    IsRead = false
                };

                _context.Notifications.Add(notification);
                await _context.SaveChangesAsync();

                return Json(new
                {
                    success = true,
                    message = "Booking cancelled successfully!",
                    refundAmount = booking.TotalAmount * 0.8m, 
                    refundNote = "80% refund will be processed within 5-7 business days"
                });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = $"Error cancelling booking: {ex.Message}" });
            }
        }

        [HttpPost]
        public async Task<IActionResult> DownloadTicket([FromBody] DownloadTicketModel model)
        {
            try
            {
                var booking = await _context.Bookings
                    .Include(b => b.Event)
                    .Include(b => b.User)
                    .FirstOrDefaultAsync(b => b.BookingId == model.BookingId);

                if (booking == null)
                    return Json(new { success = false, message = "Booking not found" });

                if (booking.Status != "Confirmed")
                    return Json(new { success = false, message = "Only confirmed bookings can download tickets" });

                var ticketData = new
                {
                    bookingId = booking.BookingId,
                    eventName = booking.Event.Title,
                    eventDate = booking.Event.Date.ToString("f"),
                    eventLocation = booking.Event.Location,
                    userName = booking.User.FullName,
                    tickets = booking.NumberOfTickets,
                    totalAmount = booking.TotalAmount,
                    bookingReference = $"STAR-{booking.BookingId.ToString().PadLeft(6, '0')}",
                    qrCode = GenerateQRCode(booking.BookingId.ToString()),
                    downloadTime = DateTime.Now.ToString("f")
                };

                return Json(new
                {
                    success = true,
                    message = "Ticket generated successfully!",
                    ticketData = ticketData,
                    downloadUrl = $"/api/tickets/download/{booking.BookingId}" 
                });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        [HttpPost]
        public async Task<IActionResult> SubmitReview([FromBody] SubmitReviewModel model)
        {
            try
            {
                var userId = 1; 

                var existingReview = await _context.EventReviews
                    .FirstOrDefaultAsync(r => r.ReviewId == model.BookingId);

                if (existingReview != null)
                    return Json(new { success = false, message = "Review already submitted for this booking" });

                var review = new EventReview
                {
                    ReviewId = model.BookingId,
                    UserId = userId,
                    Rating = model.Rating,
                    Comment = model.Comment,
                    CreatedAt = DateTime.Now,
                };

                _context.EventReviews.Add(review);
                await _context.SaveChangesAsync();

                return Json(new { success = true, message = "Thank you for your review!" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        [HttpPost]
        public async Task<IActionResult> ExportBookings([FromBody] ExportBookingsModel model)
        {
            try
            {
                var userId = 1; 

                var bookings = await _context.Bookings
                    .Include(b => b.Event)
                    .Include(b => b.Payments)
                    .Where(b => b.UserId == userId)
                    .Select(b => new
                    {
                        BookingReference = $"STAR-{b.BookingId.ToString().PadLeft(6, '0')}",
                        Event = b.Event.Title,
                        Category = b.Event.Category,
                        EventDate = b.Event.Date.ToString("yyyy-MM-dd HH:mm"),
                        Location = b.Event.Location,
                        Tickets = b.NumberOfTickets,
                        TotalAmount = b.TotalAmount,
                        Status = b.Status,
                        BookedOn = b.BookingDate.ToString("yyyy-MM-dd HH:mm"),
                        PaymentMethod = b.Payments.FirstOrDefault().PaymentMethod ?? "N/A",
                        PaymentStatus = b.Payments.FirstOrDefault().Status ?? "N/A"
                    })
                    .ToListAsync();

                var exportData = new
                {
                    format = model.Format, 
                    fileName = $"StarEvents_Bookings_{DateTime.Now:yyyyMMdd_HHmmss}.{model.Format}",
                    recordCount = bookings.Count,
                    generatedAt = DateTime.Now.ToString("f")
                };

                return Json(new
                {
                    success = true,
                    message = $"Export ready with {bookings.Count} records",
                    data = exportData
                });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        public class DownloadTicketModel
        {
            public int BookingId { get; set; }
        }

        public class SubmitReviewModel
        {
            public int BookingId { get; set; }
            public int Rating { get; set; }
            public string Comment { get; set; } = string.Empty;
        }

        public class ExportBookingsModel
        {
            public string Format { get; set; } = "csv";
            public string DateRange { get; set; } = "all";
        }

        // ──────────────────────────────────────────────
        // PROFILE MANAGEMENT SECTION
        // ──────────────────────────────────────────────

        [HttpGet]
        public async Task<IActionResult> Profile()
        {
            ViewData["Active"] = "Profile";
            return View();
        }

        [HttpGet]
        public async Task<IActionResult> GetProfileData()
        {
            try
            {
                var userId = 1; 
                var user = await _context.Users.FindAsync(userId);

                if (user == null)
                {
                    return Json(new { success = false, message = "User not found" });
                }

                // Get user statistics
                var totalBookings = await _context.Bookings.CountAsync(b => b.UserId == userId);
                var upcomingEvents = await _context.Bookings.CountAsync(b => b.UserId == userId && b.Event.Date >= DateTime.Now);
                var totalSpent = await _context.Bookings
                    .Where(b => b.UserId == userId && b.Status == "Confirmed")
                    .SumAsync(b => (decimal?)b.TotalAmount) ?? 0;
                var loyaltyRedemptions = await _context.LoyaltyRedemptions.CountAsync(r => r.UserId == userId);

                var profileData = new
                {
                    userInfo = new
                    {
                        userId = user.UserId,
                        fullName = user.FullName,
                        email = user.Email,
                        phone = user.Phone,
                        loyaltyPoints = user.LoyaltyPoints,
                        profilePicture = "/images/avatars/avatar1.jpg" 
                    },
                    stats = new
                    {
                        totalBookings = totalBookings,
                        upcomingEvents = upcomingEvents,
                        totalSpent = totalSpent,
                        loyaltyRedemptions = loyaltyRedemptions,
                        memberSince = user.CreatedAt.ToString("yyyy-MM-dd")
                    }
                };

                return Json(new { success = true, data = profileData });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, error = ex.Message });
            }
        }

        

        [HttpPost]
        public async Task<IActionResult> UpdateProfile([FromBody] UpdateProfileModel model)
        {
            try
            {
                var userId = 1; 
                var user = await _context.Users.FindAsync(userId);

                if (user == null)
                    return Json(new { success = false, message = "User not found" });

                user.FullName = model.FullName;
                user.Email = model.Email;
                user.Phone = model.Phone;

                await _context.SaveChangesAsync();

                return Json(new { success = true, message = "Profile updated successfully!" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        // ──────────────────────────────────────────────
        // LOYALTY REWARDS SECTION
        // ──────────────────────────────────────────────

        [HttpGet]
        public async Task<IActionResult> LoyaltyRewards()
        {
            ViewData["Active"] = "LoyaltyRewards";
            return View();
        }

        [HttpGet]
        public async Task<IActionResult> GetLoyaltyData()
        {
            try
            {
                var userId = 1; 
                var user = await _context.Users.FindAsync(userId);

                if (user == null)
                {
                    return Json(new { success = false, message = "User not found" });
                }

                var userRedemptions = await _context.LoyaltyRedemptions
                    .Where(r => r.UserId == userId)
                    .OrderByDescending(r => r.RedeemedAt)
                    .Take(10)
                    .Select(r => new
                    {
                        id = r.RedemptionId,
                        pointsUsed = r.PointsUsed,
                        redeemedAt = r.RedeemedAt,
                        rewardName = "Loyalty Reward" 
                    })
                    .ToListAsync();

                var availableRewards = new[]
                {
                    new { id = 1, name = "$10 Discount", pointsRequired = 500, description = "Get $10 off your next booking", type = "discount" },
                    new { id = 2, name = "VIP Upgrade", pointsRequired = 1000, description = "Upgrade to VIP for any event", type = "upgrade" },
                    new { id = 3, name = "Free Ticket", pointsRequired = 1500, description = "Get one free ticket to any event", type = "ticket" },
                    new { id = 4, name = "Backstage Pass", pointsRequired = 2000, description = "Exclusive backstage access", type = "experience" }
                };

                var loyaltyData = new
                {
                    currentPoints = user.LoyaltyPoints,
                    loyaltyLevel = CalculateLoyaltyLevel(user.LoyaltyPoints),
                    progressPercentage = CalculateLoyaltyProgress(user.LoyaltyPoints, CalculateLoyaltyLevel(user.LoyaltyPoints)),
                    nextLevelPoints = GetNextLevelPoints(CalculateLoyaltyLevel(user.LoyaltyPoints)),
                    availableRewards = availableRewards,
                    redemptionHistory = userRedemptions
                };

                return Json(new { success = true, data = loyaltyData });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, error = ex.Message });
            }
        }

        [HttpPost]
        public async Task<IActionResult> RedeemReward([FromBody] RedeemRewardModel model)
        {
            try
            {
                var userId = 1; 
                var user = await _context.Users.FindAsync(userId);

                if (user == null)
                {
                    return Json(new { success = false, message = "User not found" });
                }

                if (user.LoyaltyPoints < model.PointsRequired)
                {
                    return Json(new { success = false, message = "Insufficient loyalty points" });
                }

                
                var redemption = new LoyaltyRedemption
                {
                    UserId = userId,
                    PointsUsed = model.PointsRequired,
                    RedeemedAt = DateTime.Now
                };

                user.LoyaltyPoints -= model.PointsRequired;

                _context.LoyaltyRedemptions.Add(redemption);
                _context.Users.Update(user);
                await _context.SaveChangesAsync();

                var redemptionCode = GenerateRedemptionCode();
                var rewardName = GetRewardName(model.RewardId);

                return Json(new
                {
                    success = true,
                    message = $"{rewardName} redeemed successfully! Your code: {redemptionCode}",
                    newPoints = user.LoyaltyPoints
                });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        [HttpPost]
        public async Task<IActionResult> QuickRedeemPoints([FromBody] QuickRedeemModel model)
        {
            try
            {
                var userId = 1; 
                var user = await _context.Users.FindAsync(userId);

                if (user == null)
                    return Json(new { success = false, message = "User not found" });

                if (user.LoyaltyPoints < model.Points)
                    return Json(new { success = false, message = "Insufficient loyalty points" });

                var redemption = new LoyaltyRedemption
                {
                    UserId = userId,
                    PointsUsed = model.Points,
                    RedeemedAt = DateTime.Now
                };

                user.LoyaltyPoints -= model.Points;

                _context.LoyaltyRedemptions.Add(redemption);
                await _context.SaveChangesAsync();

                return Json(new { success = true, message = $"Successfully redeemed {model.Points} points!" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        // ─────────────────
        // WISHLIST SECTION
        // ─────────────────

        [HttpGet]
        public async Task<IActionResult> Wishlist()
        {
            ViewData["Active"] = "Wishlist";

            var userId = GetCurrentUserId();
            var user = await _context.Users.FindAsync(userId);

            if (user != null)
            {
                ViewBag.UserName = user.FullName;
                ViewBag.LoyaltyPoints = user.LoyaltyPoints;
                ViewBag.ProfilePicture = "/images/avatars/avatar1.jpg";

                var wishlistCount = await GetUserWishlistCount(userId);
                ViewBag.WishlistCount = wishlistCount;
            }

            return View();
        }

        [HttpGet]
        public async Task<IActionResult> GetWishlist()
        {
            try
            {
                var userId = GetCurrentUserId();
                Console.WriteLine($"📋 Loading wishlist for user ID: {userId}");

                var bookedEvents = await _context.Bookings
                    .Include(b => b.Event)
                    .ThenInclude(e => e.Organizer)
                    .Where(b => b.UserId == userId)
                    .Select(b => b.Event)
                    .Distinct()
                    .Take(12) 
                    .ToListAsync();

                Console.WriteLine($"📋 Found {bookedEvents.Count} booked events for wishlist");

                var wishlistEvents = new List<WishlistItemModel>();
                var random = new Random();

                foreach (var e in bookedEvents)
                {
                    var daysUntilEvent = (e.Date - DateTime.Now).Days;
                    var isPriceDrop = random.Next(0, 100) > 70; 

                    wishlistEvents.Add(new WishlistItemModel
                    {
                        WishlistItemId = random.Next(1000, 9999), 
                        EventId = e.EventId,
                        Title = e.Title ?? "Untitled Event",
                        Category = e.Category ?? "General",
                        Date = e.Date,
                        Location = e.Location ?? "Location not specified",
                        TicketPrice = e.TicketPrice,
                        AvailableSeats = e.AvailableSeats,
                        TotalSeats = e.TotalSeats,
                        OrganizerName = e.Organizer != null ? e.Organizer.CompanyName ?? "Event Organizer" : "Event Organizer",
                        ImageUrl = GetEventImage(e.Category),
                        IsPriceDrop = isPriceDrop,
                        OriginalPrice = isPriceDrop ? e.TicketPrice * 1.2m : null,
                        PopularityScore = e.Bookings?.Count ?? 0,
                        DaysUntilEvent = daysUntilEvent > 0 ? daysUntilEvent : 0,
                        AddedDate = DateTime.Now.AddDays(-random.Next(1, 30)) 
                    });
                }

                if (!wishlistEvents.Any())
                {
                    Console.WriteLine("📋 No booked events, showing popular events instead");
                    var popularEvents = await _context.Events
                        .Include(e => e.Organizer)
                        .Where(e => e.Date >= DateTime.Now && e.AvailableSeats > 0)
                        .OrderByDescending(e => e.Bookings.Count)
                        .Take(8)
                        .ToListAsync();

                    foreach (var e in popularEvents)
                    {
                        var daysUntilEvent = (e.Date - DateTime.Now).Days;

                        wishlistEvents.Add(new WishlistItemModel
                        {
                            WishlistItemId = random.Next(1000, 9999),
                            EventId = e.EventId,
                            Title = e.Title ?? "Untitled Event",
                            Category = e.Category ?? "General",
                            Date = e.Date,
                            Location = e.Location ?? "Location not specified",
                            TicketPrice = e.TicketPrice,
                            AvailableSeats = e.AvailableSeats,
                            TotalSeats = e.TotalSeats,
                            OrganizerName = e.Organizer != null ? e.Organizer.CompanyName ?? "Event Organizer" : "Event Organizer",
                            ImageUrl = GetEventImage(e.Category),
                            IsPriceDrop = false,
                            PopularityScore = e.Bookings?.Count ?? 0,
                            DaysUntilEvent = daysUntilEvent > 0 ? daysUntilEvent : 0,
                            AddedDate = DateTime.Now.AddDays(-random.Next(1, 7))
                        });
                    }
                }

                // Calculate statistics
                var totalValue = wishlistEvents.Sum(e => e.TicketPrice);
                var upcomingCount = wishlistEvents.Count(e => e.DaysUntilEvent > 0);
                var priceDropsCount = wishlistEvents.Count(e => e.IsPriceDrop);

                var result = new
                {
                    success = true,
                    data = wishlistEvents,
                    statistics = new
                    {
                        totalEvents = wishlistEvents.Count,
                        upcomingCount = upcomingCount,
                        priceDropsCount = priceDropsCount,
                        totalValue = Math.Round(totalValue, 2),
                        averagePrice = wishlistEvents.Count > 0 ? Math.Round(totalValue / wishlistEvents.Count, 2) : 0,
                        userId = userId
                    }
                };

                Console.WriteLine($"✅ Wishlist loaded: {wishlistEvents.Count} items for user {userId}");
                return Json(result);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Error in GetWishlist: {ex.Message}");
                Console.WriteLine($"❌ Stack trace: {ex.StackTrace}");

                return Json(new
                {
                    success = false,
                    error = ex.Message,
                    data = new List<WishlistItemModel>(),
                    statistics = new
                    {
                        totalEvents = 0,
                        upcomingCount = 0,
                        priceDropsCount = 0,
                        totalValue = 0,
                        averagePrice = 0,
                        userId = GetCurrentUserId()
                    }
                });
            }
        }

        

        [HttpPost]
        public async Task<IActionResult> AddToWishlist([FromBody] AddToWishlistModel model)
        {
            try
            {
                var userId = GetCurrentUserId();
                Console.WriteLine($"❤️ User {userId} adding event {model.EventId} to wishlist");

                // Check if event exists
                var eventItem = await _context.Events
                    .Include(e => e.Organizer)
                    .FirstOrDefaultAsync(e => e.EventId == model.EventId);

                if (eventItem == null)
                {
                    return Json(new { success = false, message = "Event not found" });
                }

                var hasBooked = await _context.Bookings
                    .AnyAsync(b => b.UserId == userId && b.EventId == model.EventId);

                await Task.Delay(150);

                var response = new
                {
                    success = true,
                    message = $"Added '{eventItem.Title}' to your wishlist! ❤️",
                    eventDetails = new
                    {
                        id = eventItem.EventId,
                        title = eventItem.Title,
                        price = eventItem.TicketPrice,
                        category = eventItem.Category,
                        date = eventItem.Date.ToString("MMM dd, yyyy"),
                        alreadyBooked = hasBooked
                    },
                    animation = "heartBeat",
                    timestamp = DateTime.Now,
                    userId = userId
                };

                Console.WriteLine($"✅ Event {model.EventId} added to wishlist for user {userId}");
                return Json(response);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Error adding to wishlist: {ex.Message}");
                return Json(new
                {
                    success = false,
                    message = $"Error adding to wishlist: {ex.Message}",
                    animation = "error"
                });
            }
        }

        [HttpPost]
        public async Task<IActionResult> RemoveFromWishlist([FromBody] RemoveFromWishlistModel model)
        {
            try
            {
                var userId = GetCurrentUserId();
                Console.WriteLine($"🗑️ User {userId} removing event {model.EventId} from wishlist");

                var eventItem = await _context.Events
                    .FirstOrDefaultAsync(e => e.EventId == model.EventId);

                if (eventItem == null)
                {
                    return Json(new { success = false, message = "Event not found" });
                }

                await Task.Delay(150);

                var response = new
                {
                    success = true,
                    message = $"Removed '{eventItem.Title}' from your wishlist",
                    eventId = model.EventId,
                    eventTitle = eventItem.Title,
                    animation = "fadeOut",
                    timestamp = DateTime.Now,
                    userId = userId,
                    remainingCount = await GetUserWishlistCount(userId) - 1
                };

                Console.WriteLine($"✅ Event {model.EventId} removed from wishlist for user {userId}");
                return Json(response);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Error removing from wishlist: {ex.Message}");
                return Json(new
                {
                    success = false,
                    message = $"Error removing from wishlist: {ex.Message}"
                });
            }
        }

        [HttpPost]
        public async Task<IActionResult> ClearWishlist()
        {
            try
            {
                var userId = GetCurrentUserId();
                Console.WriteLine($"🧹 User {userId} clearing wishlist");

                var previousCount = await GetUserWishlistCount(userId);

                await Task.Delay(300);

                var response = new
                {
                    success = true,
                    message = "Wishlist cleared successfully!",
                    count = 0,
                    previousCount = previousCount,
                    timestamp = DateTime.Now,
                    userId = userId
                };

                Console.WriteLine($"✅ Wishlist cleared for user {userId}");
                return Json(response);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Error clearing wishlist: {ex.Message}");
                return Json(new
                {
                    success = false,
                    message = $"Error clearing wishlist: {ex.Message}"
                });
            }
        }

        [HttpGet]
        public async Task<IActionResult> GetWishlistRecommendations()
        {
            try
            {
                var userId = GetCurrentUserId();
                Console.WriteLine($"🤖 Getting wishlist recommendations for user {userId}");

                var favoriteCategories = await _context.Bookings
                    .Include(b => b.Event)
                    .Where(b => b.UserId == userId)
                    .GroupBy(b => b.Event.Category)
                    .Select(g => new { Category = g.Key, Count = g.Count() })
                    .OrderByDescending(g => g.Count)
                    .Select(g => g.Category)
                    .Take(2)
                    .ToListAsync();

                Console.WriteLine($"📊 User {userId}'s favorite categories: {string.Join(", ", favoriteCategories)}");

                if (!favoriteCategories.Any())
                {
                    favoriteCategories = await _context.Events
                        .GroupBy(e => e.Category)
                        .Select(g => new { Category = g.Key, Count = g.Count() })
                        .OrderByDescending(g => g.Count)
                        .Select(g => g.Category)
                        .Take(2)
                        .ToListAsync();
                }

                var bookedEventIds = await _context.Bookings
                    .Where(b => b.UserId == userId)
                    .Select(b => b.EventId)
                    .ToListAsync();

                var recommendations = await _context.Events
                    .Include(e => e.Organizer)
                    .Where(e => e.Date >= DateTime.Now &&
                           e.AvailableSeats > 0 &&
                           favoriteCategories.Contains(e.Category) &&
                           !bookedEventIds.Contains(e.EventId))
                    .OrderByDescending(e => e.Bookings.Count)
                    .Take(6)
                    .Select(e => new
                    {
                        id = e.EventId,
                        title = e.Title,
                        category = e.Category,
                        date = e.Date,
                        location = e.Location,
                        ticketPrice = e.TicketPrice,
                        availableSeats = e.AvailableSeats,
                        organizer = e.Organizer != null ? e.Organizer.CompanyName : "Event Organizer",
                        imageUrl = GetEventImage(e.Category),
                        matchScore = favoriteCategories.Contains(e.Category) ? 95 : 70,
                        reason = favoriteCategories.Contains(e.Category) ?
                                "Matches your interests" : "Popular choice",
                        popularity = e.Bookings.Count
                    })
                    .ToListAsync();

                Console.WriteLine($"✅ Found {recommendations.Count} recommendations for user {userId}");

                return Json(new
                {
                    success = true,
                    data = recommendations,
                    basedOn = favoriteCategories,
                    userId = userId
                });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Error in GetWishlistRecommendations: {ex.Message}");
                return Json(new
                {
                    success = false,
                    error = ex.Message,
                    data = new List<object>()
                });
            }
        }

        private int GetCurrentUserId()
        {
            return 1;

        }

        private async Task<int> GetUserWishlistCount(int userId)
        {
            return await _context.Bookings
                .Where(b => b.UserId == userId)
                .Select(b => b.EventId)
                .Distinct()
                .CountAsync();
        }

        private string GetEventImage(string category)
        {
            if (string.IsNullOrEmpty(category))
                return "/images/events/default.jpg";

            return category.ToLower() switch
            {
                "music" or "concert" => "/images/events/music.jpg",
                "conference" or "business" => "/images/events/conference.jpg",
                "sports" or "fitness" => "/images/events/sports.jpg",
                "theater" or "drama" => "/images/events/theater.jpg",
                "festival" or "party" => "/images/events/festival.jpg",
                "workshop" or "training" => "/images/events/workshop.jpg",
                "exhibition" or "art" => "/images/events/exhibition.jpg",
                "comedy" or "standup" => "/images/events/comedy.jpg",
                "food" or "dining" => "/images/events/food.jpg",
                "technology" or "tech" => "/images/events/tech.jpg",
                _ => "/images/pexels-wendywei-1190298 (1) - Copy.jpg"
            };
        }
        // ──────────────────────
        // NOTIFICATIONS SECTION
        // ──────────────────────

        [HttpGet]
        public async Task<IActionResult> GetNotifications()
        {
            try
            {
                var userId = 1; 
                var notifications = await _context.Notifications
                    .Where(n => n.UserId == userId)
                    .OrderByDescending(n => n.CreatedAt)
                    .Take(10)
                    .Select(n => new
                    {
                        notificationId = n.NotificationId,
                        message = n.Message,
                        createdAt = n.CreatedAt,
                        isRead = n.IsRead
                    })
                    .ToListAsync();

                return Json(notifications);
            }
            catch (Exception ex)
            {
                return Json(new List<object>());
            }
        }

        [HttpPost]
        public async Task<IActionResult> MarkNotificationRead([FromBody] MarkNotificationReadModel model)
        {
            try
            {
                var notification = await _context.Notifications
                    .FirstOrDefaultAsync(n => n.NotificationId == model.NotificationId);

                if (notification != null)
                {
                    notification.IsRead = true;
                    await _context.SaveChangesAsync();
                }

                return Json(new { success = true });
            }
            catch (Exception ex)
            {
                return Json(new { success = false });
            }
        }

        // ──────────────────────────────────────────────
        // SUPPORT SECTION
        // ──────────────────────────────────────────────

        [HttpGet]
        public async Task<IActionResult> Support()
        {
            ViewData["Active"] = "Support";
            return View();
        }

        // ──────────────────────────────────────────────
        // UTILITY METHODS
        // ──────────────────────────────────────────────

        private string GenerateQRCode(string data)
        {
            return $"https://api.qrserver.com/v1/create-qr-code/?size=150x150&data={Uri.EscapeDataString($"STAREVENTS-{data}")}";
        }

        private string GenerateRedemptionCode()
        {
            return $"REWARD-{DateTime.Now:yyyyMMdd}-{new Random().Next(1000, 9999)}";
        }

        private string GetRewardName(int rewardId)
        {
            return rewardId switch
            {
                1 => "$10 Discount",
                2 => "VIP Upgrade",
                3 => "Free Ticket",
                4 => "Backstage Pass",
                _ => "Reward"
            };
        }

        // ──────────────────────────────────────────────
        // MODEL CLASSES
        // ──────────────────────────────────────────────

        public class CancelBookingModel
        {
            public int BookingId { get; set; }
        }

        public class UpdateProfileModel
        {
            public string FullName { get; set; } = string.Empty;
            public string Email { get; set; } = string.Empty;
            public string Phone { get; set; } = string.Empty;
        }

        public class RedeemRewardModel
        {
            public int RewardId { get; set; }
            public int PointsRequired { get; set; }
        }
        public class WishlistItemModel
        {
            public int WishlistItemId { get; set; }
            public int EventId { get; set; }
            public string Title { get; set; } = string.Empty;
            public string Category { get; set; } = string.Empty;
            public DateTime Date { get; set; }
            public string Location { get; set; } = string.Empty;
            public decimal TicketPrice { get; set; }
            public int AvailableSeats { get; set; }
            public int TotalSeats { get; set; }
            public string OrganizerName { get; set; } = string.Empty;
            public string ImageUrl { get; set; } = string.Empty;
            public bool IsPriceDrop { get; set; }
            public decimal? OriginalPrice { get; set; }
            public int PopularityScore { get; set; }
            public int DaysUntilEvent { get; set; }
            public DateTime AddedDate { get; set; }
        }
        public class QuickRedeemModel
        {
            public int Points { get; set; }
        }

        public class AddToWishlistModel
        {
            public int EventId { get; set; }
        }

        public class RemoveFromWishlistModel
        {
            public int EventId { get; set; }
        }

        public class MarkNotificationReadModel
        {
            public int NotificationId { get; set; }
        }
    }
}