using System;
using System.ComponentModel.DataAnnotations;

namespace StarEventsTicketingSystem.Models
{
    public class Report
    {
        [Key]
        public int ReportId { get; set; }
        public int AdminId { get; set; }
        public string Type { get; set; } = null!;
        public DateTime GeneratedDate { get; set; } = DateTime.Now;
        public string DataJSON { get; set; } = null!;

        public User? Admin { get; set; }
    }
}
