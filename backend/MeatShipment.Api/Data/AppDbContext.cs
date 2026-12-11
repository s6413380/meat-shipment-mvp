using Microsoft.EntityFrameworkCore;
using MeatShipment.Api.Models;

namespace MeatShipment.Api.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<ShipmentRecord> ShipmentRecords => Set<ShipmentRecord>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // RequestId 建唯一索引，資料庫層面再擋一次重複提交，跟應用層的檢查形成雙重防護
        modelBuilder.Entity<ShipmentRecord>()
            .HasIndex(s => s.RequestId)
            .IsUnique();

        modelBuilder.Entity<ShipmentRecord>()
            .Property(s => s.Amount)
            .HasPrecision(18, 2);

        modelBuilder.Entity<ShipmentRecord>()
            .Property(s => s.Weight)
            .HasPrecision(18, 3);

        modelBuilder.Entity<ShipmentRecord>()
            .Property(s => s.UnitPrice)
            .HasPrecision(18, 2);
    }
}
