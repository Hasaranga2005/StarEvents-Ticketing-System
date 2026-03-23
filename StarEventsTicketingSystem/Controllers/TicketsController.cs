using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StarEventsTicketingSystem.Data;
using StarEventsTicketingSystem.Models;
using System.IO;
using QRCoder;

namespace StarEventsTicketingSystem.Controllers
{
    public class TicketsController : Controller
    {
        private readonly ApplicationDbContext _context;
        public TicketsController(ApplicationDbContext context) => _context = context;

        [HttpGet]
        public async Task<IActionResult> Book(int eventId)
        {
            var ev = await _context.Events.FindAsync(eventId);
            if (ev == null) return NotFound();
            return View(ev);
        }

        [HttpPost]
        public async Task<IActionResult> Book(int eventId, int quantity)
        {
            int userId = (int)HttpContext.Session.GetInt32("UserId")!;
            var ev = await _context.Events.FindAsync(eventId);
            if (ev == null || ev.AvailableSeats < quantity) return BadRequest("Not enough seats");

            var payment = new Payment
            {
                UserId = userId,
                EventId = eventId,
                Amount = ev.TicketPrice * quantity,
                PaymentMethod = "Credit Card",
                Status = "Completed",
                PaymentDate = DateTime.Now
            };
            _context.Payments.Add(payment);
            await _context.SaveChangesAsync();

            var ticket = new Ticket
            {
                UserId = userId,
                EventId = eventId,
                Quantity = quantity,
                PaymentId = payment.PaymentId,
                QRCode = Guid.NewGuid().ToString()
            };
            _context.Tickets.Add(ticket);
            ev.AvailableSeats -= quantity;
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(TicketConfirmation), new { ticketId = ticket.TicketId });
        }

        public async Task<IActionResult> TicketConfirmation(int ticketId)
        {
            var ticket = await _context.Tickets.Include(t => t.Event)
                               .FirstOrDefaultAsync(t => t.TicketId == ticketId);
            if (ticket == null) return NotFound();

            var qrGenerator = new QRCodeGenerator();
            var qrData = qrGenerator.CreateQrCode(ticket.QRCode, QRCodeGenerator.ECCLevel.Q);
            using var qrCode = new PngByteQRCode(qrData);
            var qrCodeBytes = qrCode.GetGraphic(20);

            ViewBag.QRCodeImage = "data:image/png;base64," + Convert.ToBase64String(qrCodeBytes);

            return View(ticket);
        }

        public async Task<IActionResult> MyTickets()
        {
            int userId = (int)HttpContext.Session.GetInt32("UserId")!;
            var tickets = await _context.Tickets.Include(t => t.Event)
                                .Where(t => t.UserId == userId).ToListAsync();
            return View(tickets);
        }
    }
}
