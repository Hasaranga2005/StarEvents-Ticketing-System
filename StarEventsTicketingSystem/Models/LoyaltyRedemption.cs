using System;
using System.ComponentModel.DataAnnotations;

namespace StarEventsTicketingSystem.Models
{
    public class LoyaltyRedemption
    {
        [Key]
        public int RedemptionId { get; set; }
        public int UserId { get; set; }
        public int PointsUsed { get; set; }
        public DateTime RedeemedAt { get; set; } = DateTime.Now;

        public User? User { get; set; }
    }
}
