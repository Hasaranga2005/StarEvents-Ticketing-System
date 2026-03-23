using System.ComponentModel.DataAnnotations;

namespace StarEventsTicketingSystem.Models
{
    public class Promotion
    {
        [Key]
        public int PromoId { get; set; } 

        [Required]
        public string Code { get; set; } = null!;

        [Required]
        [Range(0, 100)]
        public decimal DiscountPercent { get; set; }

        public DateTime ValidFrom { get; set; }

        public DateTime ValidTo { get; set; }

        public ICollection<Event>? Events { get; set; }
        public ICollection<PromotionUsage>? PromotionUsages { get; set; }
    }
}