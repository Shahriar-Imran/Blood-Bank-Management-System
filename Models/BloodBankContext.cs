using Microsoft.EntityFrameworkCore;

namespace BloodBankManagementSystem.Models
{
    public class BloodBankContext : DbContext
    {
        public BloodBankContext(DbContextOptions<BloodBankContext> options) : base(options) { }

        public DbSet<User> Users { get; set; }
        public DbSet<BloodStock> BloodStocks { get; set; }
        public DbSet<Request> BloodRequests { get; set; }
        public DbSet<DonationRequest> DonationRequests { get; set; }
        public DbSet<Admin> Admins { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            // Donor relationship
            modelBuilder.Entity<DonationRequest>()
                .HasOne(dr => dr.User)
                .WithMany(u => u.DonationRequestsAsDonor)
                .HasForeignKey(dr => dr.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            // Requester relationship
            modelBuilder.Entity<DonationRequest>()
                .HasOne(dr => dr.Requester)
                .WithMany(u => u.DonationRequestsAsRequester)
                .HasForeignKey(dr => dr.RequesterId)
                .OnDelete(DeleteBehavior.Restrict);

            base.OnModelCreating(modelBuilder);
        }
    }
}
