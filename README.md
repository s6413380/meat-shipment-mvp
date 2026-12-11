# 肉品出貨與月結對帳系統

傳統肉品攤商／小盤商的出貨紀錄與月結工具後端 API。核心概念是浮動單價 × 實際重量 × 月結賒帳，產品提案全文在 `docs/proposal.md`。

## 環境需求
- .NET 8 SDK
- 不需要另外安裝資料庫，程式第一次啟動會自動建立 SQLite 檔案資料庫並帶入測試資料

## 啟動方式
```bash
cd backend/MeatShipment.Api
dotnet restore
dotnet run
```
預設在 http://localhost:5000：
- 開 `http://localhost:5000/` 可以看到一個簡易展示頁面（純粹方便操作測試，不是題目要求的必要功能）
- 開 `http://localhost:5000/swagger` 是 Swagger UI，可以直接打 API，不用另外做前端

## 測試資料
程式第一次啟動會自動建立 2 位客戶、3 筆出貨紀錄（見 `backend/MeatShipment.Api/Data/SeedData.cs`），其中一筆已結清、兩筆未結清，方便直接測月結彙總。

## API
| 方法 | 路徑 | 說明 |
| --- | --- | --- |
| POST | /shipments | 建立出貨紀錄 |
| GET | /customers/{id}/shipments?month=yyyy-MM | 查詢客戶指定月份的出貨紀錄 |
| GET | /customers/{id}/shipments/{shipmentId} | 查詢單筆出貨紀錄（含越權防護） |
| POST | /customers/{id}/settle | 月結彙總並標記已結清 |

## 驗收步驟

**正常情境（已實測）**
1. `dotnet run` 啟動服務，資料庫自動建立並帶入 2 位客戶、3 筆出貨紀錄的測試資料
2. `POST /shipments` 建立一筆出貨紀錄，回應 `201 Created`，金額由後端自動計算（重量 × 單價）
3. `GET /customers/{id}/shipments` 依客戶查詢，回應該客戶的出貨紀錄列表
4. `POST /customers/{id}/settle` 對該客戶月結，回應結清筆數與總金額，對應紀錄的 `isSettled` 變成 `true`

**異常情境（已實測）**
5. 同一個 `requestId` 連送兩次 `POST /shipments`：第二次回應 `409 Conflict`，附帶第一次建立的 `existingShipmentId`，不會產生重複紀錄
6. `POST /shipments` 帶負數重量：回應 `400 Bad Request`，訊息「重量必須大於 0」
7. 用客戶 A 的路徑查客戶 B 的出貨紀錄 id：回應 `404 Not Found`，訊息「找不到這筆出貨紀錄」，不會透露該筆紀錄其實存在但屬於別人

**異常情境（待測）**
8. 品項欄位帶 SQL Injection 字串（`'; DROP TABLE ShipmentRecords; --`）：預期會被當成純文字存進 `Item` 欄位，資料表不會被破壞，查詢後會原樣顯示該字串，證明未被當成 SQL 指令執行

完整的測試請求與對照表見 `docs/api-tests.http` 跟 `docs/security-tests.md`。

## 已知限制
沒有做登入／身分驗證，越權防護目前只做到「資料範圍一定要對得上 customerId」這一層，不是完整的使用者權限系統。這個取捨在 `docs/proposal.md` 的 Q3 有說明理由。
