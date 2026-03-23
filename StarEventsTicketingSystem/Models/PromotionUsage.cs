using System;
using System.ComponentModel.DataAnnotations;

namespace StarEventsTicketingSystem.Models
{
    public class PromotionUsage
    {
        [Key]
        public int UsageId { get; set; }
        public int PromoId { get; set; }
        public int UserId { get; set; }
        public int EventId { get; set; }
        public DateTime AppliedAt { get; set; } = DateTime.Now;

        public Promotion? Promotion { get; set; }
        public User? User { get; set; }
        public Event? Event { get; set; }
    }
}
