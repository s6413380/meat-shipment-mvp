namespace MeatShipment.Api.Models;

public class ShipmentRecord
{
    public int Id { get; set; }
    public int CustomerId { get; set; }
    public string Item { get; set; } = string.Empty;
    public decimal Weight { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal Amount { get; set; }
    public DateOnly Date { get; set; }
    public bool IsSettled { get; set; }

    // 用來擋下同一筆出貨被重複提交（重複操作防護）
    public string RequestId { get; set; } = string.Empty;
}
