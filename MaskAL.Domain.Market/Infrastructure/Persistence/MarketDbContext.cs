using Microsoft.EntityFrameworkCore;
using MaskAL.Domain.Market.Domain.OrderBook.Entities;
using System.Collections.Generic;
using System.Reflection.Emit;

namespace MaskAL.Domain.Market.Infrastructure.Persistence;

/// <summary>
/// Market veritabanı bağlamı. 
/// High-performance için 'Read-Only' ve 'Write' ayrımı yapılabilir.
/// </summary>
public class MarketDbContext : DbContext
{
    public MarketDbContext(DbContextOptions<MarketDbContext> options) : base(options) { }

    // Emir defteri seviyeleri (Sadece snapshot için tutulabilir)
    public DbSet<OrderBookEntry> OrderBookEntries { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Fluent API ayarları
        modelBuilder.Entity<OrderBookEntry>().HasKey(e => new { e.Price });
        modelBuilder.Entity<OrderBookEntry>().Property(e => e.Amount).HasPrecision(18, 8);

        base.OnModelCreating(modelBuilder);
    }
}