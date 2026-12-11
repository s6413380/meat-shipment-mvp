namespace MeatShipment.Api.Dtos;

// RequestId 由呼叫端產生並附上，用來讓建立出貨紀錄這個操作具備冪等性，
// 避免網路重試或手滑重複點擊造成同一筆出貨被記錄兩次。
public record CreateShipmentRequest(
    int CustomerId,
    string Item,
    decimal Weight,
    decimal UnitPrice,
    DateOnly? Date,
    string RequestId
);
