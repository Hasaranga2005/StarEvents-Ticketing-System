using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace StarEventsTicketingSystem.Models
{
    public class Organizer
    {
        [Key]
        public int OrganizerId { get; set; }
        public int UserId { get; set; }
        public string CompanyName { get; set; } = null!;
        public string ContactInfo { get; set; } = null!;

        public User? User { get; set; }
        public ICollection<Event>? Events { get; set; }
    }
}
