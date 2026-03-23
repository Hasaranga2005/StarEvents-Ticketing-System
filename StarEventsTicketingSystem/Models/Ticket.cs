using System;
using System.ComponentModel.DataAnnotations;

namespace StarEventsTicketingSystem.Models
{
    public class Ticket
    {
        [Key]
        public int TicketId { get; set; }
        public int EventId { get; set; }  
        public int UserId { get; set; }  
        public DateTime PurchaseDate { get; set; } = DateTime.Now;
        public int Quantity { get; set; }  
        public string QRCode { get; set; } = null!; 
        public int? PaymentId { get; set; }  
        public int BookingId { get; set; }
        public Booking? Booking { get; set; }

        public Event? Event { get; set; } 
        public User? User { get; set; }   
        public Payment? Payment { get; set; }  
    }
}