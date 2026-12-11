using MeatShipment.Api.Models;

namespace MeatShipment.Api.Data;

// 可重現的測試資料：每次從空資料庫啟動都會帶入同樣的 2 位客戶、3 筆出貨紀錄，
// 其中一筆已結清、兩筆未結清，方便直接測月結彙總。
public static class SeedData
{
    public static void EnsureSeeded(AppDbContext db)
    {
        if (db.Customers.Any()) return;

        var customerA = new Customer { Name = "阿明自助餐", Contact = "0912-000-111" };
        var customerB = new Customer { Name = "小吃店老王", Contact = "0922-333-444" };

        db.Customers.AddRange(customerA, customerB);
        db.SaveChanges();

        db.ShipmentRecords.AddRange(
            new ShipmentRecord
            {
                CustomerId = customerA.Id,
                Item = "五花肉",
                Weight = 12.5m,
                UnitPrice = 95m,
                Amount = Math.Round(12.5m * 95m, 2),
                Date = new DateOnly(2026, 12, 2),
                IsSettled = false,
                RequestId = "seed-001"
            },
            new ShipmentRecord
            {
                CustomerId = customerA.Id,
                Item = "梅花肉",
                Weight = 8.2m,
                UnitPrice = 110m,
                Amount = Math.Round(8.2m * 110m, 2),
                Date = new DateOnly(2026, 12, 5),
                IsSettled = false,
                RequestId = "seed-002"
            },
            new ShipmentRecord
            {
                CustomerId = customerB.Id,
                Item = "豬腳",
                Weight = 5m,
                UnitPrice = 85m,
                Amount = Math.Round(5m * 85m, 2),
                Date = new DateOnly(2026, 11, 20),
                IsSettled = true,
                RequestId = "seed-003"
            }
        );

        db.SaveChanges();
    }
}
