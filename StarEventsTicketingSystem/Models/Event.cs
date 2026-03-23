using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace StarEventsTicketingSystem.Models
{
    public class Event
    {
        [Key]
        public int EventId { get; set; }

        [Required]
        public string Title { get; set; } = null!;

        public string Description { get; set; } = null!;

        [Required]
        public string Category { get; set; } = null!;

        [Required]
        [Display(Name = "Event Date")]
        public DateTime Date { get; set; }

        [Required]
        public string Location { get; set; } = null!;

        [Required]
        [Column(TypeName = "decimal(18,2)")]
        public decimal TicketPrice { get; set; }

        [Required]
        public int TotalSeats { get; set; }

        [Required]
        public int AvailableSeats { get; set; }

        public int OrganizerId { get; set; }
        public int? PromoId { get; set; } 

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        [ForeignKey("OrganizerId")]
        public Organizer? Organizer { get; set; }

        [ForeignKey("PromoId")]
        public Promotion? Promotion { get; set; }  

        public ICollection<Booking>? Bookings { get; set; }
        public ICollection<Ticket>? Tickets { get; set; }
    }
}