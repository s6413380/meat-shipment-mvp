# AI 協作紀錄

這次 MVP 從提案到後端程式碼，全程跟 Claude 協作完成。以下記錄幾個比較有代表性的互動。

## 1. 最省時間的部分：一次生成完整後端骨架

把資料模型（Customer、ShipmentRecord）、資料庫設定、三支核心 API（建立出貨、查詢、月結）的需求一次講清楚後，Claude 直接生成了可編譯的 ASP.NET Core Minimal API 專案，包含輸入驗證、金額由後端計算（不信任前端傳入值）、重複送出防護（RequestId 唯一索引）這些細節都一次到位，省下從零刻 CRUD 跟一個一個補邊界條件的時間。

## 2. AI 寫的程式碼出過的錯，怎麼抓到的

**Swagger 打不開（404）**

Claude 一開始把 Swagger 的啟用寫在 `if (app.Environment.IsDevelopment())` 判斷式裡，這是 ASP.NET 專案常見的寫法。但實際執行 `dotnet run` 後，瀏覽器開 `/swagger` 一直是 404，查看終端機才發現專案沒有 `launchSettings.json`，預設跑在 Production 環境，所以 Swagger 中介軟體根本沒註冊。這是自己實際跑起來才抓到的問題，回報給 Claude 後，改成不分環境一律啟用 Swagger 解決。

**編譯錯誤（CS0246）**

`dotnet build` 第一次失敗，錯誤訊息是「找不到類型或命名空間名稱 'Models'」。原因是 Claude 寫 `new Models.ShipmentRecord` 時沒有加對應的 `using` 語句。把錯誤訊息直接貼給 Claude，很快定位到缺少的 `using MeatShipment.Api.Models;`，修正後重新編譯成功。

## 3. 沒有採用 AI 建議範圍的地方

這次刻意把範圍收斂在出貨紀錄跟月結這兩件事，像是完整的會員登入系統、庫存管理、LINE 機器人這類延伸功能都沒有做。越權存取的防護也不是做一套完整的身份驗證機制，而是用「客戶 ID 跟紀錄 ID 同時比對，對不上一律回 404」這種比較輕量的作法，符合 MVP 應該驗證核心假設、而不是把所有功能都做滿的原則。
