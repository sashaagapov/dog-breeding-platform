using Assignment.Api.Entities;
using Microsoft.EntityFrameworkCore;

namespace Assignment.Api.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Litter> Litters => Set<Litter>();

    public DbSet<BreederBenefit> BreederBenefits => Set<BreederBenefit>();

    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Litter>(entity =>
        {
            entity.Property(litter => litter.Status)
                .HasConversion<string>()
                .HasMaxLength(20)
                .IsRequired();
        });

        modelBuilder.Entity<BreederBenefit>(entity =>
        {
            entity.HasKey(benefit => benefit.BreederId);
        });

        modelBuilder.Entity<AuditLog>(entity =>
        {
            entity.Property(log => log.Action)
                .HasMaxLength(100)
                .IsRequired();
        });
    }
}
