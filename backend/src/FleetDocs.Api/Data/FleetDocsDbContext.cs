using FleetDocs.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace FleetDocs.Api.Data;

public class FleetDocsDbContext : DbContext
{
    public FleetDocsDbContext(DbContextOptions<FleetDocsDbContext> options) : base(options) { }

    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Truck> Trucks => Set<Truck>();
    public DbSet<ComplianceDocument> ComplianceDocuments => Set<ComplianceDocument>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Customer>(entity =>
        {
            entity.HasKey(c => c.Id);
            entity.Property(c => c.Name).IsRequired().HasMaxLength(200);
            entity.Property(c => c.ContainerId).HasMaxLength(100);
            entity.Property(c => c.ContactEmail).IsRequired().HasMaxLength(250);
        });

        modelBuilder.Entity<Truck>(entity =>
        {
            entity.HasKey(t => t.Id);
            entity.Property(t => t.RegistrationNumber).IsRequired().HasMaxLength(20);
            entity.Property(t => t.Make).IsRequired().HasMaxLength(50);
            entity.Property(t => t.Model).IsRequired().HasMaxLength(50);
            entity.Property(t => t.VinNumber).IsRequired().HasMaxLength(17);

            entity.HasIndex(t => t.RegistrationNumber).IsUnique();
            entity.HasIndex(t => t.CustomerId);

            entity.HasOne(t => t.Customer)
                  .WithMany(c => c.Trucks)
                  .HasForeignKey(t => t.CustomerId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<ComplianceDocument>(entity =>
        {
            entity.HasKey(d => d.Id);
            entity.Property(d => d.FileName).IsRequired().HasMaxLength(500);
            entity.Property(d => d.SharePointItemId).HasMaxLength(100);
            entity.Property(d => d.UploadedBy).IsRequired().HasMaxLength(250);

            entity.Property(d => d.DocumentType)
                  .HasConversion<string>()
                  .HasMaxLength(50);

            entity.Property(d => d.ApprovalStatus)
                  .HasConversion<string>()
                  .HasMaxLength(20);

            entity.HasIndex(d => d.TruckId);
            entity.HasIndex(d => d.CustomerId);
            entity.HasIndex(d => d.ExpiryDate);

            entity.HasOne(d => d.Truck)
                  .WithMany(t => t.Documents)
                  .HasForeignKey(d => d.TruckId)
                  .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
