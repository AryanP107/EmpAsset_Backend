using EmpAsset.Core.Models;
using Microsoft.EntityFrameworkCore;

namespace EmpAsset.Infrastructure.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options) { }

        public DbSet<User> Users { get; set; }
        public DbSet<Asset> Assets { get; set; }
        public DbSet<Category> Categories { get; set; }
        public DbSet<BorrowingRequest> BorrowingRequests { get; set; }
        public DbSet<ServiceRequest> ServiceRequests { get; set; }
        public DbSet<AuditRecord> Audits { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Fluent API Configurations
            
            // Asset Relationships
            modelBuilder.Entity<Asset>()
                .HasOne(a => a.Category)
                .WithMany(c => c.Assets)
                .HasForeignKey(a => a.CategoryId);

            // Borrowing Request Relationships
            modelBuilder.Entity<BorrowingRequest>()
                .HasOne(br => br.Employee)
                .WithMany()
                .HasForeignKey(br => br.EmployeeId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<BorrowingRequest>()
                .HasOne(br => br.Asset)
                .WithMany()
                .HasForeignKey(br => br.AssetId)
                .OnDelete(DeleteBehavior.Restrict);

            // Audit Records
            modelBuilder.Entity<AuditRecord>()
                .HasOne(ar => ar.Employee)
                .WithMany()
                .HasForeignKey(ar => ar.EmployeeId)
                .OnDelete(DeleteBehavior.Restrict);

            // Unique Constraints
            modelBuilder.Entity<User>().HasIndex(u => u.Email).IsUnique();
            modelBuilder.Entity<Asset>().HasIndex(a => a.AssetNo).IsUnique();
            
            // Seed Data (Here / Migrations)
            modelBuilder.Entity<Category>().HasData(
                new Category { Id = 1, Name = "Laptops" },
                new Category { Id = 2, Name = "Furniture" },
                new Category { Id = 3, Name = "Mobile Devices" },
                new Category { Id = 4, Name = "Vehicles" }
            );
        }
    }
}