using Microsoft.EntityFrameworkCore;
using MaskAL.CloudPlatform.Domain.Entities;
using MaskAL.CloudPlatform.Domain.ValueObjects;

namespace MaskAL.CloudPlatform.Infrastructure.Persistence;

public class CloudDbContext : DbContext
{
    public DbSet<SimulationInstance> Simulations { get; set; }

    public CloudDbContext(DbContextOptions<CloudDbContext> options) : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<SimulationInstance>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Name).IsRequired().HasMaxLength(100);
            
            // Value Object Mapping (Owned Type)
            entity.OwnsOne(e => e.Resources, resources =>
            {
                resources.Property(r => r.CpuCores).HasColumnName("CpuCores");
                resources.Property(r => r.RamGB).HasColumnName("RamGB");
            });
        });
    }
}
