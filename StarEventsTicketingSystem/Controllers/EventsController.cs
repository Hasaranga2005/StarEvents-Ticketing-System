using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StarEventsTicketingSystem.Data;
using StarEventsTicketingSystem.Models;

namespace StarEventsTicketingSystem.Controllers
{
    [Route("Admin")]
    public class EventsController : Controller
    {
        private readonly ApplicationDbContext _db;
        public EventsController(ApplicationDbContext db) => _db = db;

        [HttpGet("List")]
        public async Task<IActionResult> List(string q = "", string category = "", DateTime? from = null, DateTime? to = null)
        {
            var events = _db.Events.AsQueryable();

            if (!string.IsNullOrWhiteSpace(q))
                events = events.Where(e => e.Title.Contains(q) || e.Location.Contains(q) || e.Category.Contains(q));

            if (!string.IsNullOrWhiteSpace(category))
                events = events.Where(e => e.Category == category);

            if (from.HasValue)
                events = events.Where(e => e.Date >= from.Value);

            if (to.HasValue)
                events = events.Where(e => e.Date <= to.Value);

            var result = await events.OrderByDescending(e => e.Date).ToListAsync();
            return Json(result);
        }

        [HttpGet("Get/{id}")]
        public async Task<IActionResult> Get(int id)
        {
            var ev = await _db.Events.FindAsync(id);
            if (ev == null) return NotFound();
            return Json(ev);
        }

        [HttpPost("Create")]
        public async Task<IActionResult> Create([FromBody] Event ev)
        {
            if (ev == null) return BadRequest("Invalid data");
            if (string.IsNullOrWhiteSpace(ev.Title) ||
                string.IsNullOrWhiteSpace(ev.Description) ||
                string.IsNullOrWhiteSpace(ev.Category) ||
                string.IsNullOrWhiteSpace(ev.Location) ||
                ev.TotalSeats <= 0 ||
                ev.TicketPrice < 0)
            {
                return BadRequest("Please fill all required fields correctly.");
            }

            var hasValidOrganizer = ev.OrganizerId > 0 && await _db.Organizers.AnyAsync(o => o.OrganizerId == ev.OrganizerId);
            if (!hasValidOrganizer)
            {
                var defaultOrgId = await _db.Organizers
                    .Select(o => o.OrganizerId)
                    .OrderBy(id => id)
                    .FirstOrDefaultAsync();

                if (defaultOrgId == 0)
                {
                    return BadRequest("No organizer exists. Create an organizer first, or provide OrganizerId.");
                }

                ev.OrganizerId = defaultOrgId;
            }

            if (ev.AvailableSeats <= 0 || ev.AvailableSeats > ev.TotalSeats)
            {
                ev.AvailableSeats = ev.TotalSeats;
            }

            ev.CreatedAt = DateTime.Now;
            _db.Events.Add(ev);
            await _db.SaveChangesAsync();
            return Json(ev);
        }

        [HttpPut("Edit/{id}")]
        public async Task<IActionResult> Edit(int id, [FromBody] Event ev)
        {
            var existing = await _db.Events.FindAsync(id);
            if (existing == null) return NotFound();

            existing.Title = ev.Title;
            existing.Description = ev.Description;
            existing.Category = ev.Category;
            existing.Date = ev.Date;
            existing.Location = ev.Location;
            existing.TicketPrice = ev.TicketPrice;
            existing.TotalSeats = ev.TotalSeats;

            var requestedAvailable = ev.AvailableSeats == 0 ? existing.AvailableSeats : ev.AvailableSeats;
            if (requestedAvailable < 0) requestedAvailable = 0;
            if (requestedAvailable > existing.TotalSeats) requestedAvailable = existing.TotalSeats;
            existing.AvailableSeats = requestedAvailable;

            await _db.SaveChangesAsync();
            return Json(existing);
        }

        [HttpDelete("Delete/{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            var ev = await _db.Events.FindAsync(id);
            if (ev == null) return NotFound();
            _db.Events.Remove(ev);
            await _db.SaveChangesAsync();
            return Json(new { success = true });
        }

        [HttpGet("Export")]
        public async Task<IActionResult> Export()
        {
            var events = await _db.Events.ToListAsync();
            var csv = "EventID,Title,Category,Date,Location,Tickets,Revenue,Status\n";

            foreach (var e in events)
            {
                var ticketsSold = e.TotalSeats - e.AvailableSeats;
                var revenue = e.TicketPrice * ticketsSold;
                var status = e.AvailableSeats == 0 ? "Sold Out" : "Active";
                string Quote(string s) => string.IsNullOrEmpty(s) ? "" : (s.Contains(",") ? $"\"{s}\"" : s);
                csv += $"{e.EventId},{Quote(e.Title)},{Quote(e.Category)},{e.Date:o},{Quote(e.Location)},{ticketsSold}/{e.TotalSeats},{revenue},{status}\n";
            }

            return File(System.Text.Encoding.UTF8.GetBytes(csv), "text/csv", "events.csv");
        }
    }
}