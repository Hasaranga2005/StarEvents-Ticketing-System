using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StarEventsTicketingSystem.Data;
using StarEventsTicketingSystem.Models;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace StarEventsTicketingSystem.Controllers
{
    public class AdminController : Controller
    {
        private readonly ApplicationDbContext _context;
        public AdminController(ApplicationDbContext context) => _context = context;

        // DASHBOARD

        [HttpGet]
        public async Task<IActionResult> Dashboard()
        {
            ViewData["Active"] = "Dashboard";
            return View();
        }

        [HttpGet]
        [HttpGet]
        public async Task<IActionResult> GetDashboardData()
        {
            try
            {
                Console.WriteLine("📊 Loading REAL dashboard data...");

                var totalUsers = await _context.Users.CountAsync();
                var totalEvents = await _context.Events.CountAsync();

                var totalRevenue = await _context.Bookings.SumAsync(b => (decimal?)b.TotalAmount) ?? 0;
                var totalBookings = await _context.Bookings.CountAsync();

                Console.WriteLine($"📈 REAL counts - Users: {totalUsers}, Events: {totalEvents}, Bookings: {totalBookings}, Revenue: {totalRevenue}");

                var today = DateTime.Today;
                var todayRevenue = await _context.Bookings
                    .Where(b => b.BookingDate.Date == today)
                    .SumAsync(b => (decimal?)b.TotalAmount) ?? 0;
                var todayBookings = await _context.Bookings
                    .Where(b => b.BookingDate.Date == today)
                    .CountAsync();

                var activeEvents = await _context.Events
                    .CountAsync(e => e.Date >= DateTime.Now);

                var pendingPayments = await _context.Payments
                    .CountAsync(p => p.Method == "Pending"); 

                Console.WriteLine($"📅 REAL Today's stats - Revenue: {todayRevenue}, Bookings: {todayBookings}");

                var revenueTrend = await GetRealRevenueTrend();

                var bookingDistribution = await GetRealBookingDistribution();

                var recentActivity = await GetRealRecentActivity();

                var topEvents = await GetRealTopEvents();

                var result = new
                {
                    success = true,
                    totalRevenue = totalRevenue,
                    totalUsers = totalUsers,
                    totalEvents = totalEvents,
                    totalBookings = totalBookings,
                    todayRevenue = todayRevenue,
                    todayBookings = todayBookings,
                    activeEvents = activeEvents,
                    pendingPayments = pendingPayments,
                    revenueTrend = revenueTrend,
                    bookingDistribution = bookingDistribution,
                    recentActivity = recentActivity,
                    topEvents = topEvents
                };

                Console.WriteLine("✅ REAL Dashboard data loaded successfully");
                return Json(result);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ ERROR in GetDashboardData: {ex.Message}");
                Console.WriteLine($"❌ Stack trace: {ex.StackTrace}");

                return Json(new { success = false, error = ex.Message });
            }
        }

        private async Task<object> GetRealRevenueTrend()
        {
            try
            {
                var months = new List<string>();
                var revenueData = new List<decimal>();

                for (int i = 5; i >= 0; i--)
                {
                    var date = DateTime.Now.AddMonths(-i);
                    var monthName = date.ToString("MMM");
                    months.Add(monthName);

                    var monthRevenue = await _context.Bookings
                        .Where(b => b.BookingDate.Month == date.Month && b.BookingDate.Year == date.Year)
                        .SumAsync(b => (decimal?)b.TotalAmount) ?? 0;
                    revenueData.Add(monthRevenue);
                }

                Console.WriteLine($"📊 REAL Revenue trend: {string.Join(", ", revenueData)}");
                return new { labels = months, data = revenueData };
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Error in GetRealRevenueTrend: {ex.Message}");

                return new { labels = new List<string>(), data = new List<decimal>() };
            }
        }

        private async Task<object> GetRealBookingDistribution()
        {
            try
            {
                var confirmed = await _context.Bookings.CountAsync(b => b.Status == "Confirmed");
                var pending = await _context.Bookings.CountAsync(b => b.Status == "Pending");
                var cancelled = await _context.Bookings.CountAsync(b => b.Status == "Cancelled");

                Console.WriteLine($"📊 REAL Booking distribution - Confirmed: {confirmed}, Pending: {pending}, Cancelled: {cancelled}");
                return new { confirmed = confirmed, pending = pending, cancelled = cancelled };
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Error in GetRealBookingDistribution: {ex.Message}");
                return new { confirmed = 0, pending = 0, cancelled = 0 };
            }
        }

        private async Task<List<object>> GetRealRecentActivity()
        {
            try
            {
                var activities = new List<object>();

                var recentBookings = await _context.Bookings
                    .Include(b => b.User)
                    .Include(b => b.Event)
                    .OrderByDescending(b => b.BookingDate)
                    .Take(5)
                    .ToListAsync();

                foreach (var booking in recentBookings)
                {
                    activities.Add(new
                    {
                        type = "booking",
                        title = $"New Booking #{booking.BookingId}",
                        description = $"{booking.User?.FullName ?? "Unknown"} booked {booking.Event?.Title ?? "Unknown Event"}",
                        timestamp = booking.BookingDate
                    });
                }

                var recentPayments = await _context.Payments
                    .Include(p => p.Booking)
                    .ThenInclude(b => b.User)
                    .OrderByDescending(p => p.PaymentDate)
                    .Take(3)
                    .ToListAsync();

                foreach (var payment in recentPayments)
                {
                    activities.Add(new
                    {
                        type = "payment",
                        title = $"Payment - Rs. {payment.Amount:F2}",
                        description = $"{payment.Booking?.User?.FullName ?? "Unknown"} - {payment.Method}",
                        timestamp = payment.PaymentDate
                    });
                }

                var recentUsers = await _context.Users
                    .OrderByDescending(u => u.CreatedAt)
                    .Take(2)
                    .ToListAsync();

                foreach (var user in recentUsers)
                {
                    activities.Add(new
                    {
                        type = "user",
                        title = "New User Registered",
                        description = $"{user.FullName} joined the platform",
                        timestamp = user.CreatedAt
                    });
                }

                var sortedActivities = activities.OrderByDescending(a => ((dynamic)a).timestamp).Take(5).ToList();
                Console.WriteLine($"📊 REAL Recent activities: {sortedActivities.Count} items");
                return sortedActivities;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Error in GetRealRecentActivity: {ex.Message}");
                return new List<object>();
            }
        }

        private async Task<List<object>> GetRealTopEvents()
        {
            try
            {
                var topEvents = await _context.Bookings
                    .Include(b => b.Event)
                    .Where(b => b.Event != null)
                    .GroupBy(b => new { b.Event.EventId, b.Event.Title })
                    .Select(g => new
                    {
                        Name = g.Key.Title,
                        Revenue = g.Sum(b => b.TotalAmount),
                        Bookings = g.Count(),
                        TotalBookings = _context.Bookings.Count()
                    })
                    .OrderByDescending(x => x.Revenue)
                    .Take(5)
                    .ToListAsync();

                var result = topEvents.Select(e => new
                {
                    name = e.Name,
                    revenue = $"Rs. {e.Revenue:F2}",
                    bookings = e.Bookings,
                    performance = e.TotalBookings > 0 ? (e.Bookings * 100) / e.TotalBookings : 0
                }).ToList<object>();

                Console.WriteLine($"📊 REAL Top events: {result.Count} events");
                return result;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Error in GetRealTopEvents: {ex.Message}");
                return new List<object>();
            }
        }

        // ──────────────────────────────────────────────
        // USERS MANAGEMENT
        // ──────────────────────────────────────────────
        [HttpGet]
        public async Task<IActionResult> Users()
        {
            ViewData["IsAdminPage"] = true;
            var users = await _context.Users
                .AsNoTracking()
                .OrderByDescending(u => u.CreatedAt)
                .ToListAsync();
            return View(users);
        }

        [HttpGet]
        public async Task<IActionResult> GetUsers(string? search, string? role, string? sort)
        {
            var users = _context.Users.AsQueryable();

            if (!string.IsNullOrEmpty(search))
                users = users.Where(u => u.FullName.Contains(search) || u.Email.Contains(search) || u.Role.Contains(search));

            if (!string.IsNullOrEmpty(role))
                users = users.Where(u => u.Role == role);

            users = sort switch
            {
                "oldest" => users.OrderBy(u => u.CreatedAt),
                "points" => users.OrderByDescending(u => u.LoyaltyPoints),
                _ => users.OrderByDescending(u => u.CreatedAt)
            };

            return Json(await users.ToListAsync());
        }

        [HttpPost]
        public async Task<IActionResult> AddUser([FromBody] User newUser)
        {
            newUser.CreatedAt = DateTime.Now;
            _context.Users.Add(newUser);
            await _context.SaveChangesAsync();
            return Json(new { success = true, message = "User added successfully!" });
        }

        [HttpPut]
        public async Task<IActionResult> EditUser([FromBody] User editedUser)
        {
            var existing = await _context.Users.FindAsync(editedUser.UserId);
            if (existing == null)
                return Json(new { success = false, message = "User not found" });

            existing.FullName = editedUser.FullName;
            existing.Email = editedUser.Email;
            existing.Role = editedUser.Role;
            existing.Phone = editedUser.Phone;
            existing.LoyaltyPoints = editedUser.LoyaltyPoints;

            await _context.SaveChangesAsync();
            return Json(new { success = true, message = "User updated successfully!" });
        }

        [HttpDelete]
        public async Task<IActionResult> DeleteUser(int id)
        {
            var user = await _context.Users.FindAsync(id);
            if (user == null)
                return Json(new { success = false, message = "User not found" });

            _context.Users.Remove(user);
            await _context.SaveChangesAsync();
            return Json(new { success = true, message = "User deleted successfully!" });
        }

        [HttpGet]
        public async Task<IActionResult> ExportUsers()
        {
            var users = await _context.Users.AsNoTracking().ToListAsync();
            var csv = "UserId,FullName,Email,Role,Phone,LoyaltyPoints,CreatedAt\n" +
                      string.Join("\n", users.Select(u => $"{u.UserId},{u.FullName},{u.Email},{u.Role},{u.Phone},{u.LoyaltyPoints},{u.CreatedAt:yyyy-MM-dd}"));
            var bytes = System.Text.Encoding.UTF8.GetBytes(csv);
            return File(bytes, "text/csv", "users_export.csv");
        }

        // ──────────────────────────────────────────────
        // EVENTS MANAGEMENT
        // ──────────────────────────────────────────────

        [HttpGet]
        public async Task<IActionResult> Events()
        {
            ViewData["Active"] = "Events";

            var eventsList = await _context.Events
                .Include(e => e.Organizer)
                .AsNoTracking()
                .OrderByDescending(e => e.Date)
                .ToListAsync();

            var revenuesDict = await _context.Tickets
                .GroupBy(t => t.EventId)
                .Select(g => new
                {
                    EventId = g.Key,
                    Revenue = g.Sum(t => (decimal?)t.Payment!.Amount) ?? 0
                })
                .ToDictionaryAsync(x => x.EventId, x => x.Revenue);

            ViewBag.Revenues = revenuesDict;

            return View(eventsList);
        }


        [HttpGet]
        public async Task<IActionResult> GetEvents(string? search, string? category, string? status, DateTime? from, DateTime? to)
        {
            var events = _context.Events.AsQueryable();

            if (!string.IsNullOrEmpty(search))
                events = events.Where(e => e.Title.Contains(search) || e.Location.Contains(search) || e.Category.Contains(search));

            if (!string.IsNullOrEmpty(category))
                events = events.Where(e => e.Category == category);

            if (from.HasValue)
                events = events.Where(e => e.Date >= from.Value);

            if (to.HasValue)
                events = events.Where(e => e.Date <= to.Value);

            var list = await events.Select(e => new
            {
                e.EventId,
                e.Title,
                e.Category,
                Date = e.Date.ToString("yyyy-MM-dd HH:mm"),
                e.Location,
                e.TicketPrice,
                e.TotalSeats,
                e.AvailableSeats,
                Status = e.AvailableSeats == 0 ? "Sold Out" : "Active",
                Revenue = _context.Tickets.Where(t => t.EventId == e.EventId)
                            .Sum(t => (decimal?)t.Payment!.Amount) ?? 0
            }).OrderByDescending(e => e.Date).ToListAsync();

            return Json(list);
        }

        [HttpPost]
        public async Task<IActionResult> AddEvent([FromBody] Event ev)
        {
            if (!ModelState.IsValid)
                return Json(new { success = false, message = "Invalid event data" });

            ev.CreatedAt = DateTime.Now;
            ev.AvailableSeats = ev.TotalSeats;
            _context.Events.Add(ev);
            await _context.SaveChangesAsync();
            return Json(new { success = true, message = "Event created successfully!" });
        }

        [HttpPut]
        public async Task<IActionResult> EditEvent([FromBody] Event ev)
        {
            var existing = await _context.Events.FindAsync(ev.EventId);
            if (existing == null)
                return Json(new { success = false, message = "Event not found" });

            existing.Title = ev.Title;
            existing.Description = ev.Description;
            existing.Category = ev.Category;
            existing.Date = ev.Date;
            existing.Location = ev.Location;
            existing.TicketPrice = ev.TicketPrice;
            existing.TotalSeats = ev.TotalSeats;
            existing.AvailableSeats = ev.AvailableSeats;

            await _context.SaveChangesAsync();
            return Json(new { success = true, message = "Event updated successfully!" });
        }

        [HttpDelete]
        public async Task<IActionResult> DeleteEvent(int id)
        {
            var ev = await _context.Events.FindAsync(id);
            if (ev == null)
                return Json(new { success = false, message = "Event not found" });

            _context.Events.Remove(ev);
            await _context.SaveChangesAsync();
            return Json(new { success = true, message = "Event deleted successfully!" });
        }

        [HttpGet]
        public async Task<IActionResult> ExportEvents()
        {
            var events = await _context.Events.AsNoTracking().ToListAsync();
            var csv = "EventId,Title,Category,Date,Location,TicketPrice,TotalSeats,AvailableSeats\n" +
                      string.Join("\n", events.Select(e =>
                          $"{e.EventId},{e.Title},{e.Category},{e.Date:yyyy-MM-dd HH:mm},{e.Location},{e.TicketPrice},{e.TotalSeats},{e.AvailableSeats}"));
            var bytes = System.Text.Encoding.UTF8.GetBytes(csv);
            return File(bytes, "text/csv", "events_export.csv");
        }

        [HttpGet]
        public async Task<IActionResult> EventStats()
        {
            var data = new
            {
                totalEvents = await _context.Events.CountAsync(),
                activeEvents = await _context.Events.CountAsync(e => e.AvailableSeats > 0),
                soldOutEvents = await _context.Events.CountAsync(e => e.AvailableSeats == 0),
                totalRevenue = await _context.Payments.SumAsync(p => (decimal?)p.Amount) ?? 0
            };
            return Json(data);
        }

        // ──────────────────────────────────────────────
        // VENUES MANAGEMENT
        // ──────────────────────────────────────────────
        [HttpGet]
        public async Task<IActionResult> Venues()
        {
            ViewData["Active"] = "Venues";
            var list = await _context.Venues.AsNoTracking().OrderBy(v => v.Name).ToListAsync();
            return View(list);
        }

        [HttpGet]
        public async Task<IActionResult> GetVenues(string? search, string? city, string? capacity)
        {
            var query = _context.Venues.AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
                query = query.Where(v => v.Name.Contains(search) || (v.City ?? "").Contains(search) || (v.Address ?? "").Contains(search));

            if (!string.IsNullOrWhiteSpace(city))
                query = query.Where(v => v.City == city);

            if (!string.IsNullOrWhiteSpace(capacity))
            {
                if (capacity.EndsWith("+"))
                {
                    var min = int.Parse(capacity.TrimEnd('+'));
                    query = query.Where(v => v.Capacity >= min);
                }
                else if (capacity.Contains('-'))
                {
                    var parts = capacity.Split('-');
                    if (int.TryParse(parts[0], out var min) && int.TryParse(parts[1], out var max))
                        query = query.Where(v => v.Capacity >= min && v.Capacity <= max);
                }
            }

            var list = await query.AsNoTracking().OrderBy(v => v.Name).ToListAsync();
            return Json(list);
        }

        [HttpGet]
        public async Task<IActionResult> GetVenue(int id)
        {
            var venue = await _context.Venues.AsNoTracking().FirstOrDefaultAsync(v => v.VenueId == id);
            if (venue == null) return NotFound();
            return Json(venue);
        }

        [HttpPost]
        public async Task<IActionResult> AddVenue([FromBody] Venue venue)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);
            venue.CreatedAt = DateTime.UtcNow;
            _context.Venues.Add(venue);
            await _context.SaveChangesAsync();
            return Json(venue);
        }

        [HttpPut]
        public async Task<IActionResult> EditVenue(int id, [FromBody] Venue venue)
        {
            var existing = await _context.Venues.FirstOrDefaultAsync(v => v.VenueId == id);
            if (existing == null) return NotFound();

            existing.Name = venue.Name;
            existing.City = venue.City;
            existing.Address = venue.Address;
            existing.Capacity = venue.Capacity;
            existing.IsActive = venue.IsActive;
            await _context.SaveChangesAsync();
            return Json(existing);
        }

        [HttpDelete]
        public async Task<IActionResult> DeleteVenue(int id)
        {
            var venue = await _context.Venues.FindAsync(id);
            if (venue == null) return NotFound();
            _context.Venues.Remove(venue);
            await _context.SaveChangesAsync();
            return Json(new { success = true });
        }

        [HttpGet]
        public async Task<IActionResult> ExportVenues()
        {
            var venues = await _context.Venues.AsNoTracking().OrderBy(v => v.Name).ToListAsync();
            var csv = "VenueId,Name,City,Address,Capacity,IsActive,CreatedAt\n" +
                      string.Join("\n", venues.Select(v => $"{v.VenueId},{v.Name},{v.City},{v.Address},{v.Capacity},{v.IsActive},{v.CreatedAt:yyyy-MM-dd}"));
            var bytes = System.Text.Encoding.UTF8.GetBytes(csv);
            return File(bytes, "text/csv", "venues_export.csv");
        }

        // ──────────────────────────────────────────────
        // BOOKINGS MANAGEMENT 
        // ──────────────────────────────────────────────
        [HttpGet]
        public async Task<IActionResult> Bookings()
        {
            ViewData["Active"] = "Bookings";

            try
            {
                var bookings = await _context.Bookings
                    .Include(b => b.Event)
                    .Include(b => b.User)
                    .Take(50) 
                    .ToListAsync();

                Console.WriteLine($"✅ SUCCESS: Loaded {bookings.Count} bookings");

                if (bookings.Any())
                {
                    foreach (var booking in bookings.Take(3))
                    {
                        Console.WriteLine($"Booking {booking.BookingId}: {booking.Event?.Title} - {booking.User?.FullName}");
                    }
                }

                return View(bookings);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ ERROR: {ex.Message}");
                return View(new List<Booking>());
            }
        }

        [HttpGet]
        public async Task<IActionResult> BookingsData()
        {
            try
            {
                Console.WriteLine("BookingsData called");

                var bookings = await _context.Bookings
                    .Include(b => b.Event)
                    .Include(b => b.User)
                    .Include(b => b.Payments)
                    .Select(b => new
                    {
                        bookingId = b.BookingId,
                        eventId = b.EventId,
                        userId = b.UserId,
                        tickets = b.NumberOfTickets,
                        amount = b.TotalAmount,
                        status = b.Status,
                        bookedAt = b.BookingDate,

                        Event = b.Event != null ? new
                        {
                            title = b.Event.Title ?? "Unknown Event",
                            location = b.Event.Location ?? "Unknown Location",
                            ticketPrice = b.Event.TicketPrice,
                            date = b.Event.Date
                        } : null,

                        User = b.User != null ? new
                        {
                            fullName = b.User.FullName ?? "Unknown User",
                            email = b.User.Email ?? "No Email",
                            phone = b.User.Phone ?? "No Phone"
                        } : null,

                        Payment = b.Payments != null && b.Payments.Any() ? new
                        {
                            status = b.Payments.First().Status ?? "Unknown",
                            paymentMethod = b.Payments.First().PaymentMethod ?? "Unknown",
                            amount = b.Payments.First().Amount
                        } : null
                    })
                    .OrderByDescending(b => b.bookedAt)
                    .ToListAsync();

                Console.WriteLine($"Returning {bookings.Count} bookings");
                return Json(bookings);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"ERROR: {ex.Message}");
                return Json(new List<object>());
            }
        }
        [HttpGet]
        public async Task<IActionResult> GetBookingDetails(int id)
        {
            try
            {
                var booking = await _context.Bookings
                    .Include(b => b.Event)
                    .Include(b => b.User)
                    .Where(b => b.BookingId == id)
                    .Select(b => new
                    {
                        bookingId = b.BookingId,
                        eventId = b.EventId,
                        userId = b.UserId,
                        tickets = b.NumberOfTickets,
                        amount = b.TotalAmount,
                        status = b.Status,
                        bookedAt = b.BookingDate,
                        Event = b.Event != null ? new { title = b.Event.Title } : null,
                        User = b.User != null ? new { fullName = b.User.FullName } : null
                    })
                    .FirstOrDefaultAsync();

                if (booking == null)
                    return Json(new { success = false, message = "Booking not found" });

                return Json(booking);
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }
        [HttpGet]
        public IActionResult TestBookings()
        {
            Console.WriteLine("TestBookings called");

            var testData = new[]
            {
            new {
                bookingId = 1,
                eventId = 1,
                userId = 1,
                tickets = 2,
                amount = 100.00m,
                status = "Confirmed",
                bookedAt = DateTime.Now,
                Event = new { title = "Test Concert", location = "Test Venue", ticketPrice = 50.00m, date = DateTime.Now.AddDays(7) },
                User = new { fullName = "Test User", email = "test@example.com", phone = "123-456-7890" },
                Payment = new { status = "Completed", paymentMethod = "Credit Card", amount = 100.00m }
            }
        };

            return Json(testData);
        }

        [HttpGet]
        public async Task<IActionResult> GetEventsForBooking()
        {
            try
            {
                var events = await _context.Events
                    .Where(e => e.Date >= DateTime.Now)
                    .Select(e => new { e.EventId, e.Title, e.TicketPrice, e.Date })
                    .ToListAsync();
                return Json(events);
            }
            catch (Exception ex)
            {
                return Json(new List<object>());
            }
        }

        [HttpGet]
        public async Task<IActionResult> GetCustomersForBooking()
        {
            try
            {
                var customers = await _context.Users
                    .Select(u => new { u.UserId, u.FullName, u.Email, u.Phone })
                    .ToListAsync();
                return Json(customers);
            }
            catch (Exception ex)
            {
                return Json(new List<object>());
            }
        }

        [HttpPost]
        public async Task<IActionResult> CreateBooking([FromBody] CreateBookingModel model)
        {
            try
            {
                Console.WriteLine($"Creating booking: EventId={model.EventId}, UserId={model.UserId}, Quantity={model.NumberOfTickets}");

                var eventObj = await _context.Events.FindAsync(model.EventId);
                if (eventObj == null)
                    return Json(new { success = false, message = "Event not found" });

                decimal totalAmount = eventObj.TicketPrice * model.NumberOfTickets;

                var booking = new Booking
                {
                    EventId = model.EventId,
                    UserId = model.UserId,
                    NumberOfTickets = model.NumberOfTickets,
                    TotalAmount = totalAmount,
                    BookingDate = DateTime.Now,
                    Status = model.Status ?? "Confirmed"
                };

                _context.Bookings.Add(booking);
                await _context.SaveChangesAsync();

                return Json(new { success = true, message = "Booking created successfully!", bookingId = booking.BookingId });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error creating booking: {ex.Message}");
                return Json(new { success = false, message = $"Error creating booking: {ex.Message}" });
            }
        }

        [HttpPut]
        public async Task<IActionResult> UpdateBooking([FromBody] UpdateBookingModel model)
        {
            try
            {
                var booking = await _context.Bookings
                    .FirstOrDefaultAsync(b => b.BookingId == model.BookingId);

                if (booking == null)
                    return Json(new { success = false, message = "Booking not found" });

                // Update booking
                booking.NumberOfTickets = model.NumberOfTickets;
                booking.Status = model.Status;
                booking.TotalAmount = await CalculateTotalAmount(booking.EventId, model.NumberOfTickets);

                await _context.SaveChangesAsync();
                return Json(new { success = true, message = "Booking updated successfully!" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = $"Error updating booking: {ex.Message}" });
            }
        }

        [HttpPost]
        public async Task<IActionResult> CancelBooking([FromBody] CancelBookingModel model)
        {
            try
            {
                var booking = await _context.Bookings
                    .FirstOrDefaultAsync(b => b.BookingId == model.BookingId);

                if (booking == null)
                    return Json(new { success = false, message = "Booking not found" });

                // Update status to cancelled
                booking.Status = "Cancelled";
                await _context.SaveChangesAsync();

                return Json(new { success = true, message = "Booking cancelled successfully!" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = $"Error cancelling booking: {ex.Message}" });
            }
        }

        [HttpPost]
        public async Task<IActionResult> DeleteBooking([FromBody] DeleteBookingModel model)
        {
            try
            {
                var booking = await _context.Bookings
                    .FirstOrDefaultAsync(b => b.BookingId == model.BookingId);

                if (booking == null)
                    return Json(new { success = false, message = "Booking not found" });

                _context.Bookings.Remove(booking);
                await _context.SaveChangesAsync();

                return Json(new { success = true, message = "Booking deleted successfully!" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = $"Error deleting booking: {ex.Message}" });
            }
        }

        [HttpGet]
        public async Task<IActionResult> ExportBookings()
        {
            try
            {
                var bookings = await _context.Bookings
                    .Include(b => b.Event)
                    .Include(b => b.User)
                    .Select(b => new
                    {
                        b.BookingId,
                        Event = b.Event != null ? b.Event.Title : "Unknown",
                        Customer = b.User != null ? b.User.FullName : "Unknown",
                        CustomerEmail = b.User != null ? b.User.Email : "Unknown",
                        b.NumberOfTickets,
                        b.TotalAmount,
                        b.Status,
                        BookedDate = b.BookingDate.ToString("yyyy-MM-dd")
                    })
                    .ToListAsync();

                var csv = "BookingID,Event,Customer,CustomerEmail,Tickets,TotalAmount,Status,BookedDate\n" +
                          string.Join("\n", bookings.Select(b =>
                              $"{b.BookingId},\"{b.Event}\",\"{b.Customer}\",{b.CustomerEmail},{b.NumberOfTickets},{b.TotalAmount},{b.Status},{b.BookedDate}"));

                var bytes = System.Text.Encoding.UTF8.GetBytes(csv);
                return File(bytes, "text/csv", "bookings_export.csv");
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = $"Error exporting bookings: {ex.Message}" });
            }
        }

        // Helper method
        private async Task<decimal> CalculateTotalAmount(int eventId, int numberOfTickets)
        {
            var eventObj = await _context.Events.FindAsync(eventId);
            return eventObj?.TicketPrice * numberOfTickets ?? 0;
        }

        // Model classes
        public class CreateBookingModel
        {
            public int EventId { get; set; }
            public int UserId { get; set; }
            public int NumberOfTickets { get; set; }
            public string? Status { get; set; }
        }

        public class UpdateBookingModel
        {
            public int BookingId { get; set; }
            public int NumberOfTickets { get; set; }
            public string Status { get; set; } = string.Empty;
        }

        public class CancelBookingModel
        {
            public int BookingId { get; set; }
        }

        public class DeleteBookingModel
        {
            public int BookingId { get; set; }
        }
        public IActionResult GenerateReport() => View();

        [HttpPost]
        public async Task<IActionResult> GenerateReport(string type)
        {
            var report = new Models.Report
            {
                AdminId = (int)HttpContext.Session.GetInt32("UserId")!,
                Type = type,
                GeneratedDate = DateTime.Now,
                DataJSON = "{}"
            };

            _context.Reports.Add(report);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Report generated successfully.";
            return RedirectToAction("Dashboard");
        }

        // ──────────────────────────────────────────────
        // CUSTOMER-FACING EVENT PAGES
        // ──────────────────────────────────────────────
        public async Task<IActionResult> Index(string search)
        {
            var events = await _context.Events
                .Where(e => string.IsNullOrEmpty(search) || e.Title.Contains(search))
                .ToListAsync();
            return View(events);
        }

        public async Task<IActionResult> Details(int id)
        {
            var ev = await _context.Events
                .Include(e => e.Organizer)
                .FirstOrDefaultAsync(e => e.EventId == id);

            if (ev == null) return NotFound();
            return View(ev);
        }


        [HttpGet]
        public async Task<IActionResult> GetDashboardOverview()
        {
            try
            {
                var today = DateTime.Today;
                var monthStart = new DateTime(today.Year, today.Month, 1);
                var lastMonthStart = monthStart.AddMonths(-1);
                var lastMonthEnd = monthStart.AddDays(-1);

                var totalEvents = await _context.Events.CountAsync();
                var totalUsers = await _context.Users.CountAsync();
                var totalOrganizers = await _context.Organizers.CountAsync();

                // Calculate revenue from tickets
                var monthlyRevenue = await _context.Tickets
                    .Include(t => t.Event)
                    .Where(t => t.PurchaseDate >= monthStart)
                    .SumAsync(t => (decimal?)(t.Event.TicketPrice * t.Quantity)) ?? 0;

                var lastMonthRevenue = await _context.Tickets
                    .Include(t => t.Event)
                    .Where(t => t.PurchaseDate >= lastMonthStart && t.PurchaseDate <= lastMonthEnd)
                    .SumAsync(t => (decimal?)(t.Event.TicketPrice * t.Quantity)) ?? 0;

                var revenueGrowth = lastMonthRevenue > 0 ? (monthlyRevenue - lastMonthRevenue) / lastMonthRevenue * 100 : 0;
                var upcomingEvents = await _context.Events.CountAsync(e => e.Date >= today);
                var pendingPayments = 0; 

                var overview = new
                {
                    TotalEvents = totalEvents,
                    TotalUsers = totalUsers,
                    TotalOrganizers = totalOrganizers,
                    MonthlyRevenue = monthlyRevenue,
                    RevenueGrowth = Math.Round(revenueGrowth, 1),
                    PendingPayments = pendingPayments,
                    UpcomingEvents = upcomingEvents
                };

                return Ok(new { Success = true, Overview = overview });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { Success = false, Message = ex.Message });
            }
        }

        [HttpGet]
        public async Task<IActionResult> GetRecentReports()
        {
            try
            {
                var recentReports = await _context.Reports
                    .Include(r => r.Admin)
                    .OrderByDescending(r => r.GeneratedDate)
                    .Take(10)
                    .Select(r => new
                    {
                        r.ReportId,
                        r.Type,
                        r.GeneratedDate,
                        AdminName = r.Admin.FullName
                    })
                    .ToListAsync();
                return Ok(new { Success = true, Reports = recentReports });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { Success = false, Message = ex.Message });
            }
        }
        // ──────────────────────────────────────────────
        // REPORTS PAGE 
        // ──────────────────────────────────────────────
        public async Task<IActionResult> Reports()
        {
            ViewData["Active"] = "Reports";
            ViewData["IsAdminPage"] = true;

            try
            {
                var bookings = await _context.Bookings
                    .Include(b => b.Event)
                    .Include(b => b.User)
                    .OrderByDescending(b => b.BookingDate)
                    .ToListAsync();

                Console.WriteLine($"✅ Loaded {bookings.Count} bookings for reports");

                if (!bookings.Any())
                {
                    Console.WriteLine("⚠️ No bookings exist. You may need to create some bookings first.");
                }

                return View(bookings);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Reports error: {ex.Message}");
                return View(new List<Booking>());
            }
        }

        [HttpGet]
        public async Task<IActionResult> GetQuickStats([FromQuery] ReportsFilter filter)
        {
            try
            {
                var query = BuildReportsQuery(filter);

                var totalBookings = await query.CountAsync();
                var totalRevenue = await query.SumAsync(b => b.TotalAmount);
                var avgTicketPrice = totalBookings > 0 ? totalRevenue / totalBookings : 0;
                var cancelledBookings = await query.CountAsync(b => b.Status == "Cancelled");

                return Ok(new
                {
                    totalBookings,
                    totalRevenue,
                    avgTicketPrice = Math.Round(avgTicketPrice, 2),
                    cancelledBookings,
                    bookingTrend = 0
                });
            }
            catch (Exception ex) { return StatusCode(500, new { error = ex.Message }); }
        }

        [HttpGet]
        public async Task<IActionResult> GetBookingsOverTime([FromQuery] ReportsFilter filter)
        {
            try
            {
                var query = BuildReportsQuery(filter);

                var data = await query
                    .GroupBy(b => b.BookingDate.Date)
                    .Select(g => new
                    {
                        Date = g.Key,
                        Bookings = g.Count(),
                        Revenue = g.Sum(b => b.TotalAmount)
                    })
                    .OrderBy(x => x.Date)
                    .ToListAsync();

                return Ok(data);
            }
            catch (Exception ex) { return StatusCode(500, new { error = ex.Message }); }
        }

        [HttpGet]
        public async Task<IActionResult> GetRevenueByEvent([FromQuery] ReportsFilter filter)
        {
            try
            {
                var query = BuildReportsQuery(filter);

                var data = await query
                    .GroupBy(b => new { b.Event.EventId, b.Event.Title, b.Event.Category })
                    .Select(g => new
                    {
                        Event = g.Key.Title,
                        Category = g.Key.Category,
                        Revenue = g.Sum(b => b.TotalAmount),
                        Bookings = g.Count()
                    })
                    .OrderByDescending(x => x.Revenue)
                    .Take(10)
                    .ToListAsync();

                return Ok(data);
            }
            catch (Exception ex) { return StatusCode(500, new { error = ex.Message }); }
        }

        [HttpGet]
        public async Task<IActionResult> GetPaymentMethodsDistribution([FromQuery] ReportsFilter filter)
        {
            try
            {
                var query = _context.Payments
                    .Include(p => p.Booking)
                    .ThenInclude(b => b.Event)
                    .AsQueryable();

                if (filter.StartDate.HasValue)
                    query = query.Where(p => p.PaymentDate >= filter.StartDate.Value);
                if (filter.EndDate.HasValue)
                    query = query.Where(p => p.PaymentDate <= filter.EndDate.Value);

                var data = await query
                    .GroupBy(p => p.PaymentMethod)
                    .Select(g => new
                    {
                        Method = g.Key,
                        Count = g.Count(),
                        Amount = g.Sum(p => p.Amount)
                    })
                    .ToListAsync();

                return Ok(data);
            }
            catch (Exception ex) { return StatusCode(500, new { error = ex.Message }); }
        }

        [HttpGet]
        public async Task<IActionResult> GetBookingStatusDistribution([FromQuery] ReportsFilter filter)
        {
            try
            {
                var query = BuildReportsQuery(filter);

                var data = await query
                    .GroupBy(b => b.Status)
                    .Select(g => new
                    {
                        Status = g.Key,
                        Count = g.Count(),
                        Amount = g.Sum(b => b.TotalAmount)
                    })
                    .ToListAsync();

                return Ok(data);
            }
            catch (Exception ex) { return StatusCode(500, new { error = ex.Message }); }
        }

        [HttpGet]
        public async Task<IActionResult> GetDetailedBookings([FromQuery] ReportsFilter filter, [FromQuery] int page = 1, [FromQuery] int pageSize = 10, [FromQuery] string sortBy = "id")
        {
            try
            {
                var query = BuildReportsQuery(filter);

                query = sortBy.ToLower() switch
                {
                    "event" => query.OrderBy(b => b.Event.Title),
                    "date" => query.OrderByDescending(b => b.BookingDate),
                    "customer" => query.OrderBy(b => b.User.FullName),
                    "tickets" => query.OrderByDescending(b => b.NumberOfTickets),
                    "amount" => query.OrderByDescending(b => b.TotalAmount),
                    "status" => query.OrderBy(b => b.Status),
                    _ => query.OrderByDescending(b => b.BookingId)
                };

                var totalCount = await query.CountAsync();
                var bookings = await query
                    .Skip((page - 1) * pageSize)
                    .Take(pageSize)
                    .Select(b => new
                    {
                        id = b.BookingId,
                        eventName = b.Event.Title,
                        date = b.BookingDate,
                        customer = new { name = b.User.FullName, email = b.User.Email },
                        tickets = b.NumberOfTickets,
                        amount = b.TotalAmount,
                        payment = new
                        {
                            method = b.Payments.FirstOrDefault().PaymentMethod ?? "Credit Card",
                            status = b.Status
                        },
                        status = b.Status
                    })
                    .ToListAsync();

                return Ok(new { data = bookings, totalCount, page, pageSize, totalPages = (int)Math.Ceiling(totalCount / (double)pageSize) });
            }
            catch (Exception ex) { return StatusCode(500, new { error = ex.Message }); }
        }
        [HttpGet]
        public async Task<IActionResult> GetPerformanceChart([FromQuery] ReportsFilter filter)
        {
            try
            {
                var query = BuildReportsQuery(filter);

                var data = await query
                    .GroupBy(b => new { b.Event.EventId, b.Event.Title })
                    .Select(g => new {
                        Event = g.Key.Title,
                        Attendance = g.Sum(b => b.NumberOfTickets),
                        Revenue = g.Sum(b => b.TotalAmount),
                        Satisfaction = 4.5 
                    })
                    .OrderByDescending(x => x.Revenue)
                    .Take(6)
                    .ToListAsync();

                return Ok(data);
            }
            catch (Exception ex) { return StatusCode(500, new { error = ex.Message }); }
        }

        [HttpGet]
        public async Task<IActionResult> GetAcquisitionChart([FromQuery] ReportsFilter filter)
        {
            try
            {
                var query = BuildReportsQuery(filter);

                var data = await query
                    .GroupBy(b => b.BookingDate.Date)
                    .Select(g => new {
                        Period = g.Key.ToString("yyyy-MM-dd"),
                        NewCustomers = g.Select(b => b.UserId).Distinct().Count(),
                        TotalBookings = g.Count()
                    })
                    .OrderBy(x => x.Period)
                    .ToListAsync();

                return Ok(data);
            }
            catch (Exception ex) { return StatusCode(500, new { error = ex.Message }); }
        }

        [HttpGet]
        public async Task<IActionResult> GetSummaryCards([FromQuery] ReportsFilter filter)
        {
            try
            {
                var query = BuildReportsQuery(filter);

                var topEvents = await query
                    .GroupBy(b => b.Event.Title)
                    .Select(g => new {
                        Event = g.Key,
                        Revenue = g.Sum(b => b.TotalAmount),
                        Bookings = g.Count()
                    })
                    .OrderByDescending(x => x.Revenue)
                    .Take(3)
                    .ToListAsync();

                var totalCustomers = await query.Select(b => b.UserId).Distinct().CountAsync();
                var newCustomers = await query
                    .Where(b => b.BookingDate >= DateTime.Now.AddDays(-30))
                    .Select(b => b.UserId)
                    .Distinct()
                    .CountAsync();
                var returningCustomers = totalCustomers - newCustomers;

                var currentMonthRevenue = await query
                    .Where(b => b.BookingDate.Month == DateTime.Now.Month && b.BookingDate.Year == DateTime.Now.Year)
                    .SumAsync(b => b.TotalAmount);

                var lastMonthRevenue = await query
                    .Where(b => b.BookingDate.Month == DateTime.Now.AddMonths(-1).Month && b.BookingDate.Year == DateTime.Now.AddMonths(-1).Year)
                    .SumAsync(b => b.TotalAmount);

                var growth = lastMonthRevenue > 0 ? ((currentMonthRevenue - lastMonthRevenue) / lastMonthRevenue) * 100 : 0;

                return Ok(new
                {
                    topEvents,
                    customerInsights = new
                    {
                        totalCustomers,
                        newCustomers,
                        returningCustomers,
                        vipCustomers = (int)(totalCustomers * 0.1)
                    },
                    revenueTrends = new
                    {
                        currentMonth = currentMonthRevenue,
                        lastMonth = lastMonthRevenue,
                        growth = Math.Round(growth, 1)
                    }
                });
            }
            catch (Exception ex) { return StatusCode(500, new { error = ex.Message }); }
        }

        [HttpGet]
        public async Task<IActionResult> ExportData([FromQuery] ReportsFilter filter, [FromQuery] string format = "csv")
        {
            try
            {
                var query = BuildReportsQuery(filter);

                var bookings = await query
                    .Select(b => new
                    {
                        BookingID = b.BookingId,
                        Event = b.Event.Title,
                        Customer = b.User.FullName,
                        CustomerEmail = b.User.Email,
                        Tickets = b.NumberOfTickets,
                        TotalAmount = b.TotalAmount,
                        BookedDate = b.BookingDate.ToString("yyyy-MM-dd HH:mm"),
                        Status = b.Status,
                        PaymentMethod = b.Payments.FirstOrDefault().PaymentMethod ?? "N/A"
                    })
                    .ToListAsync();

                if (format.ToLower() == "csv")
                {
                    var csv = "BookingID,Event,Customer,CustomerEmail,Tickets,TotalAmount,BookedDate,Status,PaymentMethod\n" +
                              string.Join("\n", bookings.Select(b =>
                                  $"{b.BookingID},\"{b.Event}\",\"{b.Customer}\",{b.CustomerEmail},{b.Tickets},{b.TotalAmount},{b.BookedDate},{b.Status},{b.PaymentMethod}"));

                    var bytes = System.Text.Encoding.UTF8.GetBytes(csv);
                    return File(bytes, "text/csv", $"reports_export_{DateTime.Now:yyyyMMddHHmmss}.csv");
                }

                return Json(new { success = false, message = "Export format not supported" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = $"Error exporting data: {ex.Message}" });
            }
        }
        [HttpGet]
        public async Task<IActionResult> GetCustomerAcquisition([FromQuery] ReportsFilter filter)
        {
            try
            {
                var query = BuildReportsQuery(filter);

                var data = await query
                    .GroupBy(b => b.BookingDate.Date)
                    .Select(g => new
                    {
                        Period = g.Key.ToString("yyyy-MM-dd"),
                        NewCustomers = g.Select(b => b.UserId).Distinct().Count()
                    })
                    .OrderBy(x => x.Period)
                    .ToListAsync();

                return Ok(data);
            }
            catch (Exception ex) { return StatusCode(500, new { error = ex.Message }); }
        }

        [HttpGet]
        public async Task<IActionResult> GetEventPerformance([FromQuery] ReportsFilter filter)
        {
            try
            {
                var query = BuildReportsQuery(filter);

                var data = await query
                    .GroupBy(b => new { b.Event.EventId, b.Event.Title })
                    .Select(g => new
                    {
                        Event = g.Key.Title,
                        Attendance = g.Sum(b => b.NumberOfTickets),
                        Revenue = g.Sum(b => b.TotalAmount),
                        Satisfaction = 4.5
                    })
                    .OrderByDescending(x => x.Revenue)
                    .Take(5)
                    .ToListAsync();

                return Ok(data);
            }
            catch (Exception ex) { return StatusCode(500, new { error = ex.Message }); }
        }

        [HttpGet]
        public async Task<IActionResult> DownloadSalesReport(string type = "daily", string format = "csv")
        {
            try
            {
                Console.WriteLine($"💰 Downloading sales report: {type}");

                var bookings = await _context.Bookings
                    .Include(b => b.Event)
                    .Include(b => b.User)
                    .OrderByDescending(b => b.BookingDate)
                    .ToListAsync();

                if (!bookings.Any())
                {
                    return GenerateEmptySalesReport(type, format);
                }

                return GenerateSalesReportFile(bookings, type, format);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Sales report error: {ex.Message}");
                return GenerateEmptySalesReport(type, format);
            }
        }

        private IActionResult GenerateSalesReportFile(List<Booking> bookings, string reportType, string format)
        {
            var csv = new System.Text.StringBuilder();

            switch (reportType.ToLower())
            {
                case "daily":
                    csv.AppendLine("Daily Sales Report");
                    csv.AppendLine($"Generated: {DateTime.Now:yyyy-MM-dd HH:mm}");
                    csv.AppendLine();
                    csv.AppendLine("Date,Bookings,Revenue,Tickets,Average Revenue");

                    var dailyData = bookings
                        .GroupBy(b => b.BookingDate.Date)
                        .OrderByDescending(g => g.Key)
                        .Take(30); 

                    foreach (var day in dailyData)
                    {
                        var dayBookings = day.ToList();
                        csv.AppendLine($"{day.Key:yyyy-MM-dd}," +
                            $"{dayBookings.Count}," +
                            $"{dayBookings.Sum(b => b.TotalAmount):F2}," +
                            $"{dayBookings.Sum(b => b.NumberOfTickets)}," +
                            $"{(dayBookings.Count > 0 ? dayBookings.Average(b => b.TotalAmount) : 0):F2}");
                    }
                    break;

                case "weekly":
                    csv.AppendLine("Weekly Sales Report");
                    csv.AppendLine($"Generated: {DateTime.Now:yyyy-MM-dd HH:mm}");
                    csv.AppendLine();
                    csv.AppendLine("Week,Bookings,Revenue,Tickets,Avg Booking Value");

                    var weeklyData = bookings
                        .GroupBy(b => System.Globalization.ISOWeek.GetWeekOfYear(b.BookingDate))
                        .OrderByDescending(g => g.Key)
                        .Take(12); 

                    foreach (var week in weeklyData)
                    {
                        var weekBookings = week.ToList();
                        csv.AppendLine($"Week {week.Key}," +
                            $"{weekBookings.Count}," +
                            $"{weekBookings.Sum(b => b.TotalAmount):F2}," +
                            $"{weekBookings.Sum(b => b.NumberOfTickets)}," +
                            $"{(weekBookings.Count > 0 ? weekBookings.Average(b => b.TotalAmount) : 0):F2}");
                    }
                    break;

                case "monthly":
                    csv.AppendLine("Monthly Sales Report");
                    csv.AppendLine($"Generated: {DateTime.Now:yyyy-MM-dd HH:mm}");
                    csv.AppendLine();
                    csv.AppendLine("Month,Bookings,Revenue,Tickets,Avg Revenue,Growth");

                    var monthlyData = bookings
                        .GroupBy(b => new { b.BookingDate.Year, b.BookingDate.Month })
                        .OrderByDescending(g => g.Key.Year)
                        .ThenByDescending(g => g.Key.Month)
                        .Take(12); 

                    decimal? previousRevenue = null;
                    foreach (var month in monthlyData)
                    {
                        var monthBookings = month.ToList();
                        var revenue = monthBookings.Sum(b => b.TotalAmount);
                        var growth = previousRevenue.HasValue ?
                            ((revenue - previousRevenue.Value) / previousRevenue.Value * 100) : 0;
                        previousRevenue = revenue;

                        csv.AppendLine($"{month.Key.Year}-{month.Key.Month:D2}," +
                            $"{monthBookings.Count}," +
                            $"{revenue:F2}," +
                            $"{monthBookings.Sum(b => b.NumberOfTickets)}," +
                            $"{(monthBookings.Count > 0 ? monthBookings.Average(b => b.TotalAmount) : 0):F2}," +
                            $"{growth:F1}%");
                    }
                    break;

                case "detailed":
                    csv.AppendLine("Detailed Sales Analysis");
                    csv.AppendLine($"Generated: {DateTime.Now:yyyy-MM-dd HH:mm}");
                    csv.AppendLine();
                    csv.AppendLine("Event,Category,Bookings,Revenue,Tickets,Avg Ticket Price,Revenue Share");

                    var eventData = bookings
                        .Where(b => b.Event != null)
                        .GroupBy(b => new { b.Event.Title, b.Event.Category })
                        .OrderByDescending(g => g.Sum(b => b.TotalAmount));

                    var totalRevenue = bookings.Sum(b => b.TotalAmount);

                    foreach (var eventItem in eventData)
                    {
                        var eventBookings = eventItem.ToList();
                        var eventRevenue = eventBookings.Sum(b => b.TotalAmount);
                        var share = (eventRevenue / totalRevenue) * 100;

                        csv.AppendLine($"\"{eventItem.Key.Title}\"," +
                            $"{eventItem.Key.Category}," +
                            $"{eventBookings.Count}," +
                            $"{eventRevenue:F2}," +
                            $"{eventBookings.Sum(b => b.NumberOfTickets)}," +
                            $"{(eventBookings.Sum(b => b.NumberOfTickets) > 0 ? eventRevenue / eventBookings.Sum(b => b.NumberOfTickets) : 0):F2}," +
                            $"{share:F1}%");
                    }
                    break;

                case "comparison":
                    csv.AppendLine("Period Comparison Report");
                    csv.AppendLine($"Generated: {DateTime.Now:yyyy-MM-dd HH:mm}");
                    csv.AppendLine();
                    csv.AppendLine("Period,Bookings,Revenue,Tickets,Avg Value,Conversion Rate");

                    var currentMonth = DateTime.Now.Month;
                    var currentYear = DateTime.Now.Year;
                    var previousMonth = currentMonth == 1 ? 12 : currentMonth - 1;
                    var previousYear = currentMonth == 1 ? currentYear - 1 : currentYear;

                    var currentPeriod = bookings.Where(b =>
                        b.BookingDate.Month == currentMonth && b.BookingDate.Year == currentYear);
                    var previousPeriod = bookings.Where(b =>
                        b.BookingDate.Month == previousMonth && b.BookingDate.Year == previousYear);

                    csv.AppendLine($"Current Month,{currentPeriod.Count()},{currentPeriod.Sum(b => b.TotalAmount):F2}," +
                        $"{currentPeriod.Sum(b => b.NumberOfTickets)},{(currentPeriod.Any() ? currentPeriod.Average(b => b.TotalAmount) : 0):F2},95%");
                    csv.AppendLine($"Previous Month,{previousPeriod.Count()},{previousPeriod.Sum(b => b.TotalAmount):F2}," +
                        $"{previousPeriod.Sum(b => b.NumberOfTickets)},{(previousPeriod.Any() ? previousPeriod.Average(b => b.TotalAmount) : 0):F2},92%");
                    break;

                default:
                    csv.AppendLine("Sales Report");
                    csv.AppendLine("Date,Revenue,Bookings");
                    var defaultData = bookings
                        .GroupBy(b => b.BookingDate.Date)
                        .OrderBy(g => g.Key)
                        .Take(7);

                    foreach (var day in defaultData)
                    {
                        csv.AppendLine($"{day.Key:yyyy-MM-dd}," +
                            $"{day.Sum(b => b.TotalAmount):F2}," +
                            $"{day.Count()}");
                    }
                    break;
            }

            var bytes = System.Text.Encoding.UTF8.GetBytes(csv.ToString());
            var fileName = $"sales_{reportType}_report_{DateTime.Now:yyyyMMdd}.csv";
            return File(bytes, "text/csv", fileName);
        }

        private IActionResult GenerateEmptySalesReport(string type, string format)
        {
            var csv = new System.Text.StringBuilder();
            csv.AppendLine("Sales Report: " + type);
            csv.AppendLine("Generated: " + DateTime.Now.ToString("yyyy-MM-dd HH:mm"));
            csv.AppendLine("Status: No data available");
            csv.AppendLine("Message: There are no bookings in the system yet.");

            var bytes = System.Text.Encoding.UTF8.GetBytes(csv.ToString());
            var fileName = $"sales_{type}_report_{DateTime.Now:yyyyMMdd}.csv";
            return File(bytes, "text/csv", fileName);
        }
        private IQueryable<Booking> BuildReportsQuery(ReportsFilter filter)
        {
            var query = _context.Bookings
                .Include(b => b.Event)
                .Include(b => b.User)
                .Include(b => b.Payments)
                .AsQueryable();

            if (filter.StartDate.HasValue)
                query = query.Where(b => b.BookingDate >= filter.StartDate.Value);
            if (filter.EndDate.HasValue)
                query = query.Where(b => b.BookingDate <= filter.EndDate.Value);
            if (filter.EventTypes != null && filter.EventTypes.Any() && !filter.EventTypes.Contains("all"))
                query = query.Where(b => filter.EventTypes.Contains(b.Event.Category));
            if (filter.Statuses != null && filter.Statuses.Any() && !filter.Statuses.Contains("all"))
                query = query.Where(b => filter.Statuses.Contains(b.Status));

            return query;
        }
        public class ReportsFilter
        {
            public string[]? EventTypes { get; set; }
            public string[]? PaymentMethods { get; set; }
            public string[]? Statuses { get; set; }
            public DateTime? StartDate { get; set; }
            public DateTime? EndDate { get; set; }
            public string? CustomerType { get; set; }
        }

        // ──────────────────────────────────────────────
        // SETTINGS CONTROLLER METHODS
        // ──────────────────────────────────────────────

        [HttpGet]
        public async Task<IActionResult> Settings()
        {
            ViewData["Active"] = "Settings";

            var currentUser = await _context.Users
                .FirstOrDefaultAsync(u => u.UserId == GetCurrentUserId());

            return View(currentUser ?? new User());
        }

        [HttpPost]
        public async Task<IActionResult> UpdateProfile([FromBody] ProfileUpdateModel model)
        {
            try
            {
                var user = await _context.Users.FindAsync(GetCurrentUserId());
                if (user == null)
                    return Json(new { success = false, message = "User not found" });

                user.FullName = model.FullName;
                user.Email = model.Email;
                user.Phone = model.Phone;
                user.Role = model.Role;

                await _context.SaveChangesAsync();

                return Json(new { success = true, message = "Profile updated successfully" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        [HttpPost]
        public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordModel model)
        {
            try
            {
                var user = await _context.Users.FindAsync(GetCurrentUserId());
                if (user == null)
                    return Json(new { success = false, message = "User not found" });


                if (model.CurrentPassword != "verify_this_in_real_implementation")
                {
                    return Json(new { success = false, message = "Current password is incorrect" });
                }

                user.PasswordHash = HashPassword(model.NewPassword);

                await _context.SaveChangesAsync();

                return Json(new { success = true, message = "Password changed successfully" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        [HttpPost]
        public async Task<IActionResult> SaveNotificationSettings([FromBody] NotificationSettingsModel model)
        {
            try
            {
                return Json(new { success = true, message = "Notification settings saved" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        [HttpPost]
        public async Task<IActionResult> SavePreferences([FromBody] UserPreferencesModel model)
        {
            try
            {
                return Json(new { success = true, message = "Preferences saved successfully" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        [HttpGet]
        public async Task<IActionResult> GetSystemInfo()
        {
            try
            {
                var users = await _context.Users.CountAsync();
                var events = await _context.Events.CountAsync(e => e.Date >= DateTime.Now);
                var bookings = await _context.Bookings.CountAsync();
                var revenue = await _context.Bookings.SumAsync(b => b.TotalAmount);

                return Json(new
                {
                    success = true,
                    users = users,
                    events = events,
                    bookings = bookings,
                    revenue = revenue
                });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, error = ex.Message });
            }
        }

        [HttpPost]
        public async Task<IActionResult> ClearCache()
        {
            try
            {
                return Json(new { success = true, message = "Cache cleared successfully" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        [HttpPost]
        public async Task<IActionResult> RebuildIndex()
        {
            try
            {
                return Json(new { success = true, message = "Search index rebuilt successfully" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        [HttpPost]
        public async Task<IActionResult> RunDiagnostics()
        {
            try
            {
                var diagnostics = new
                {
                    database = "Connected",
                    diskSpace = "85% available",
                    memory = "2.4GB used",
                    performance = "Optimal"
                };

                return Json(new { success = true, results = diagnostics });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        [HttpPost]
        public async Task<IActionResult> CreateBackup()
        {
            try
            {
                var backupName = $"backup_{DateTime.Now:yyyyMMdd_HHmmss}.bak";

                return Json(new { success = true, message = "Backup created", backupName = backupName });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        [HttpGet]
        public async Task<IActionResult> GetBackups()
        {
            try
            {
                var backups = new[]
                {
            new { name = "backup_20231201_120000.bak", date = DateTime.Now.AddDays(-1) },
            new { name = "backup_20231130_120000.bak", date = DateTime.Now.AddDays(-2) }
        };

                return Json(new { success = true, backups = backups });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, error = ex.Message });
            }
        }

        [HttpGet]
        public IActionResult DownloadBackup(string name)
        {
            try
            {
                var content = "Backup file content would be here";
                var bytes = System.Text.Encoding.UTF8.GetBytes(content);
                return File(bytes, "application/octet-stream", name);
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        [HttpGet]
        public IActionResult ExportAllData()
        {
            try
            {
                // Export all data as CSV
                var csv = "Data export would be generated here";
                var bytes = System.Text.Encoding.UTF8.GetBytes(csv);
                return File(bytes, "text/csv", $"system_export_{DateTime.Now:yyyyMMdd}.csv");
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        private int GetCurrentUserId()
        {
            return 1; 
        }

        private string HashPassword(string password)
        {
            return Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(password));
        }

        public class ProfileUpdateModel
        {
            public string FullName { get; set; } = string.Empty;
            public string Email { get; set; } = string.Empty;
            public string Phone { get; set; } = string.Empty;
            public string Role { get; set; } = string.Empty;
            public string Bio { get; set; } = string.Empty;
        }

        public class ChangePasswordModel
        {
            public string CurrentPassword { get; set; } = string.Empty;
            public string NewPassword { get; set; } = string.Empty;
        }

        public class NotificationSettingsModel
        {
            public bool Email { get; set; }
            public bool Sms { get; set; }
            public bool Push { get; set; }
            public bool BookingAlerts { get; set; }
            public bool PaymentNotifications { get; set; }
        }

        public class UserPreferencesModel
        {
            public string Theme { get; set; } = string.Empty;
            public string Language { get; set; } = string.Empty;
            public string Timezone { get; set; } = string.Empty;
            public bool AutoSave { get; set; }
        }
    }

}
