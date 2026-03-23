using Microsoft.EntityFrameworkCore;
using StarEventsTicketingSystem.Models;

namespace StarEventsTicketingSystem.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<User> Users { get; set; }
        public DbSet<Organizer> Organizers { get; set; }
        public DbSet<Event> Events { get; set; }
        public DbSet<Ticket> Tickets { get; set; }
        public DbSet<Payment> Payments { get; set; }
        public DbSet<Promotion> Promotions { get; set; }
        public DbSet<Report> Reports { get; set; }
        public DbSet<EventReview> EventReviews { get; set; }
        public DbSet<Notification> Notifications { get; set; }
        public DbSet<LoyaltyRedemption> LoyaltyRedemptions { get; set; }
        public DbSet<PromotionUsage> PromotionUsages { get; set; }
        public DbSet<Venue> Venues { get; set; }
        public DbSet<Booking> Bookings { get; set; }


        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Promotion>().ToTable("Promotions");

            base.OnModelCreating(modelBuilder);
            modelBuilder.Entity<Booking>()
                .HasOne(b => b.User)
                .WithMany(u => u.Bookings)
                .HasForeignKey(b => b.UserId);

            modelBuilder.Entity<Booking>()
                .HasOne(b => b.Event)
                .WithMany(e => e.Bookings)
                .HasForeignKey(b => b.EventId);
            
            modelBuilder.Entity<Ticket>()
               .HasOne(t => t.Event)
               .WithMany(e => e.Tickets)
               .HasForeignKey(t => t.EventId)
               .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Ticket>()
                .HasOne(t => t.User)
                .WithMany(u => u.Tickets)
                .HasForeignKey(t => t.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Ticket>()
                .HasOne(t => t.Payment)
                .WithMany(p => p.Tickets)
                .HasForeignKey(t => t.PaymentId)
                .OnDelete(DeleteBehavior.SetNull);

            modelBuilder.Entity<Event>()
                .HasOne(e => e.Promotion)  
                .WithMany(p => p.Events)   
                .HasForeignKey(e => e.PromoId)  
                .HasPrincipalKey(p => p.PromoId)    
                .OnDelete(DeleteBehavior.SetNull);  

            modelBuilder.Entity<Event>()
                .Property(e => e.PromoId)
                .HasColumnName("PromoId");  

            modelBuilder.Entity<Event>()
                .HasOne(e => e.Organizer)
                .WithMany(o => o.Events)  
                .HasForeignKey(e => e.OrganizerId)
                .OnDelete(DeleteBehavior.Restrict);  

            modelBuilder.Entity<Event>()
                .HasIndex(e => e.Date);  

            modelBuilder.Entity<Event>()
                .HasIndex(e => e.PromoId);  
        }
    }
}