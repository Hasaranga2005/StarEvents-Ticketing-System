using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace StarEventsTicketingSystem.Models
{
    public class Payment
    {
        [Key]
        public int PaymentId { get; set; }
        public int UserId { get; set; }
        public int EventId { get; set; }
        public decimal Amount { get; set; }
        public string Method { get; set; } = string.Empty;
        public string PaymentMethod { get; set; } = null!;
        public string Status { get; set; } = null!; 
        public DateTime PaymentDate { get; set; } = DateTime.Now;
        public int BookingId { get; set; }
        public Booking? Booking { get; set; }
        public User? User { get; set; }
        public Event? Event { get; set; }
        public ICollection<Ticket>? Tickets { get; set; }
    }
}
