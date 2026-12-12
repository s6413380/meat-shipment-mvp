# 資安風險對照表

跑過 `docs/api-tests.http` 裡對應的請求之後，把實際結果（狀態碼、回應內容）截圖貼在下面對應的「實際結果」欄位，取代目前先寫好的預期結果。

| 風險 | 防護措施 | 驗證方式 | 實際結果 |
| --- | --- | --- | --- |
| SQL Injection | 全部用 EF Core 做參數化查詢，程式裡沒有任何手拼 SQL 字串 | 在「品項」欄位塞 `五花肉'; DROP TABLE ShipmentRecords; --` 送 `POST /shipments`（見 api-tests.http 最後一個請求） | 已實測：回應 `201 Created`，之後查詢 `GET /customers/1/shipments`，該筆紀錄的 `item` 欄位完整顯示為 `"五花肉'; DROP TABLE ShipmentRecords; --"`（含單引號、分號、`--` 全部原樣保留），資料表未被破壞，證明字串被當成純文字存入、沒有被當成 SQL 指令執行。 |
| 越權存取 | 查詢單筆出貨紀錄時一定要同時比對 `customerId` 跟 `shipmentId`，對不上一律回 404，不區分「不存在」跟「屬於別人」兩種情況，避免洩漏資訊 | 用客戶 2 的路徑呼叫 `GET /customers/2/shipments/4`（這筆其實是客戶 1 的紀錄） | 已實測：回應 `404 Not Found`，內容為 `{"error":"找不到這筆出貨紀錄"}`，沒有洩漏該筆紀錄屬於客戶 1 或其內容。 |
| 輸入驗證／重複操作 | 重量、單價要求必須大於 0；每筆建立請求都要帶 `RequestId`，資料庫對 `RequestId` 建唯一索引，應用層跟資料庫層雙重擋下同一個 `RequestId` 的第二次請求 | 1) 送負數重量的 `POST /shipments` 2) 用同一個 `requestId`（`demo-001`）連送兩次 `POST /shipments` | 1) 已實測：回應 `400 Bad Request`，內容為 `{"error":"重量必須大於 0"}` 2) 已實測：第二次送出回應 `409 Conflict`，內容為 `{"error":"這筆出貨紀錄已經送出過了（重複操作）","existingShipmentId":4}`，沒有產生第二筆重複紀錄。 |

## 敏感資訊管理
客戶欠款金額（未結清的 Amount 加總）是商業機密，所有回應都只回傳給查詢者指定的 `customerId`，不會在任何一支 API 裡一次回傳所有客戶的資料；錯誤訊息也只說「找不到」，不會透露其他客戶的存在與否或資料內容。
