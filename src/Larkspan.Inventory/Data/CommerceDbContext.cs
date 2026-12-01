using Microsoft.EntityFrameworkCore;

namespace Larkspan.Inventory.Data;

/// <summary>Read access to stock in the commerce schema. Writes go through reserve_stock.</summary>
public class CommerceDbContext(DbContextOptions<CommerceDbContext> options) : DbContext(options)
{
    public DbSet<StockLevel> StockLevels => Set<StockLevel>();
    public DbSet<StockReservation> StockReservations => Set<StockReservation>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<StockLevel>().HasKey(s => new { s.Sku, s.WarehouseCode });
        modelBuilder.Entity<StockReservation>().HasKey(r => new { r.OrderId, r.Sku });
    }
}
