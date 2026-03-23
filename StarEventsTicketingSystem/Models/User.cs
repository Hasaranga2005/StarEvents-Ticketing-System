using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace StarEventsTicketingSystem.Models
{
    public class User
    {
        [Key]
        public int UserId { get; set; }
        public string FullName { get; set; } = null!;
        public string Email { get; set; } = null!;
        public string PasswordHash { get; set; } = null!;
        public string Role { get; set; } = null!; 
        public string Phone { get; set; } = null!;
        public int LoyaltyPoints { get; set; } = 0;
        public DateTime CreatedAt { get; set; } = DateTime.Now;
        public string? ResetToken { get; set; }
        public DateTime? TokenExpiry { get; set; }

        public ICollection<Ticket>? Tickets { get; set; }
        public ICollection<Payment>? Payments { get; set; }
        public ICollection<Report>? Reports { get; set; }
        public ICollection<EventReview>? EventReviews { get; set; }
        public ICollection<Notification>? Notifications { get; set; }
        public ICollection<LoyaltyRedemption>? LoyaltyRedemptions { get; set; }
        public ICollection<PromotionUsage>? PromotionUsages { get; set; }
        public ICollection<Organizer>? Organizers { get; set; }
        public ICollection<Booking>? Bookings { get; set; }
    }
}
