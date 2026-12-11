using Microsoft.EntityFrameworkCore;
using MeatShipment.Api.Data;
using MeatShipment.Api.Dtos;
using MeatShipment.Api.Models;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite("Data Source=meatshipment.db"));

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.EnsureCreated();
    SeedData.EnsureSeeded(db);
}

// Swagger 不管環境一律開啟，方便這次初試直接展示 API
app.UseSwagger();
app.UseSwaggerUI();

// 簡易前端頁面（wwwroot/index.html），方便錄demo影片時有畫面可以操作，不是題目要求的核心功能
app.UseDefaultFiles();
app.UseStaticFiles();

// 輔助端點：列出客戶清單，給前端下拉選單用（不算三支核心 API，單純方便展示）
app.MapGet("/customers", async (AppDbContext db) =>
{
    var customers = await db.Customers.ToListAsync();
    return Results.Ok(customers);
});

// 1) 建立出貨紀錄：輸入客戶、品項、重量、當日單價，系統自動算金額
app.MapPost("/shipments", async (CreateShipmentRequest request, AppDbContext db) =>
{
    // 輸入驗證：拒絕空白品項、非正數的重量/單價、缺少 RequestId
    if (string.IsNullOrWhiteSpace(request.Item))
        return Results.BadRequest(new { error = "品項不可空白" });
    if (request.Weight <= 0)
        return Results.BadRequest(new { error = "重量必須大於 0" });
    if (request.UnitPrice <= 0)
        return Results.BadRequest(new { error = "單價必須大於 0" });
    if (string.IsNullOrWhiteSpace(request.RequestId))
        return Results.BadRequest(new { error = "缺少 RequestId（用來避免同一筆出貨被重複送出）" });

    var customer = await db.Customers.FindAsync(request.CustomerId);
    if (customer is null)
        return Results.NotFound(new { error = $"找不到客戶 {request.CustomerId}" });

    // 重複操作防護：同一個 RequestId 已經處理過，就不再新增一筆，直接告知既有紀錄
    var existing = await db.ShipmentRecords.FirstOrDefaultAsync(s => s.RequestId == request.RequestId);
    if (existing is not null)
    {
        return Results.Conflict(new
        {
            error = "這筆出貨紀錄已經送出過了（重複操作）",
            existingShipmentId = existing.Id
        });
    }

    var shipment = new ShipmentRecord
    {
        CustomerId = request.CustomerId,
        Item = request.Item.Trim(),
        Weight = request.Weight,
        UnitPrice = request.UnitPrice,
        // 金額一律由系統計算，不接受前端直接傳入，避免被竄改
        Amount = Math.Round(request.Weight * request.UnitPrice, 2),
        Date = request.Date ?? DateOnly.FromDateTime(DateTime.UtcNow),
        IsSettled = false,
        RequestId = request.RequestId.Trim()
    };

    db.ShipmentRecords.Add(shipment);
    await db.SaveChangesAsync();

    return Results.Created($"/customers/{shipment.CustomerId}/shipments/{shipment.Id}", shipment);
});

// 2) 依客戶與月份查詢出貨紀錄，month 格式 yyyy-MM，不帶則回全部
app.MapGet("/customers/{customerId:int}/shipments", async (int customerId, string? month, AppDbContext db) =>
{
    var customer = await db.Customers.FindAsync(customerId);
    if (customer is null)
        return Results.NotFound(new { error = $"找不到客戶 {customerId}" });

    var query = db.ShipmentRecords.Where(s => s.CustomerId == customerId);

    if (!string.IsNullOrWhiteSpace(month))
    {
        if (!DateOnly.TryParseExact(month + "-01", "yyyy-MM-dd", out var monthStart))
            return Results.BadRequest(new { error = "month 格式要是 yyyy-MM，例如 2026-12" });

        var monthEnd = monthStart.AddMonths(1);
        query = query.Where(s => s.Date >= monthStart && s.Date < monthEnd);
    }

    var records = await query.OrderBy(s => s.Date).ToListAsync();
    return Results.Ok(records);
});

// 越權存取防護：查詢單筆出貨紀錄一定要同時比對 customerId 跟 shipmentId，
// 對不上的情況一律回 404，不區分「不存在」跟「屬於別的客戶」，避免洩漏資訊
app.MapGet("/customers/{customerId:int}/shipments/{shipmentId:int}", async (int customerId, int shipmentId, AppDbContext db) =>
{
    var record = await db.ShipmentRecords
        .FirstOrDefaultAsync(s => s.Id == shipmentId && s.CustomerId == customerId);

    if (record is null)
        return Results.NotFound(new { error = "找不到這筆出貨紀錄" });

    return Results.Ok(record);
});

// 3) 月結彙總：加總該客戶未結清金額，並標記為已結清
app.MapPost("/customers/{customerId:int}/settle", async (int customerId, AppDbContext db) =>
{
    var customer = await db.Customers.FindAsync(customerId);
    if (customer is null)
        return Results.NotFound(new { error = $"找不到客戶 {customerId}" });

    var unsettled = await db.ShipmentRecords
        .Where(s => s.CustomerId == customerId && !s.IsSettled)
        .ToListAsync();

    if (unsettled.Count == 0)
        return Results.Ok(new { customerId, totalAmount = 0m, settledCount = 0, message = "沒有未結清的紀錄" });

    var total = unsettled.Sum(s => s.Amount);

    foreach (var record in unsettled)
        record.IsSettled = true;

    await db.SaveChangesAsync();

    return Results.Ok(new
    {
        customerId,
        customerName = customer.Name,
        totalAmount = total,
        settledCount = unsettled.Count,
        settledShipmentIds = unsettled.Select(s => s.Id)
    });
});

app.Run();
