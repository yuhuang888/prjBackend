# 綠界信用卡訂金

## 本機測試

1. 使用獨立測試資料庫。測試金流不會扣款，但仍會寫入 Orders 並更新 Cars。請先確認資料庫允許下列狀態。
2. 在 Visual Studio 使用 Development 的 https 設定啟動後端（https://localhost:7075），信任本機憑證。在 prjfrontend 執行 npm run dev，預設 http://localhost:5173。
3. 後端在 Development 且未啟用 Ecpay:Live 時使用綠界公開測試特店 3002607。若前端連接埠不同，請在後端使用者祕密設定 Ecpay:FrontendUrl。
4. 綠界伺服器不能直接呼叫 localhost。測試完整通知時，設定 Ecpay:BackendUrl 為可公開存取、具有有效憑證的 HTTPS 網站根網址，反向代理只需公開以下兩個 POST 路徑。請在建單前完成設定並重啟後端。
   - /api/orders/ecpay/notify 接收 ReturnURL，驗證後回覆 1|OK。
   - /api/orders/ecpay/return 接收 OrderResultURL，驗證後以 303 導回會員訂單明細。
5. 登入會員，選上架車輛 → 線上付訂 → 前往綠界信用卡付款。只使用[綠界測試資料](https://developers.ecpay.com.tw/27979/)。若瀏覽器無法導回，從「我的訂單」點「查看明細」，後端會主動向綠界查詢未付款訂單。請勿用後台模擬付款通知作為成功入帳依據。

## 驗收與例外處理

- POST /api/orders 只接收 carId 和 expectedAmount。金額依資料庫售價的 5% 四捨五入至元。金額已變更、車輛下架或被鎖定時回傳 409。
- 後端以 SQL Server 交易鎖定車輛。Cars.Status 由「上架中」轉為「付款中」，成功後轉為「已保留」，失敗或確認逾期後回到「上架中」。
- Orders.PaymentMethod 使用「綠界信用卡」。Orders.PaymentStatus 使用「未付款」「已付款」「付款失敗」「已逾期」「已收款待人工確認」。時間沿用資料庫的台灣當地時間。測試單以 HCT 開頭，正式單以 HCP 開頭。
- 後端每 30 秒檢查保留超過 15 分鐘的訂單。綠界確認未付款才釋放車輛。若未送達綠界、查單失敗或無法驗證回應，車輛可能持續鎖定，請依日誌中的訂單號至綠界後台核對後人工處理。保留時間不等同綠界付款頁的有效期限。
- 逾期釋放後收到成功付款，會留下交易編號、付款時間並記錄重大警告，不會覆蓋其他人的保留。請人工核帳及安排退款。
- POST /api/orders/{id}/refresh 僅限訂單本人。會員與管理員皆不能透過手動更新狀態 API 改寫綠界訂單。

## 正式環境

後端環境變數須設定 Ecpay__Live=true、Ecpay__MerchantId、Ecpay__HashKey、Ecpay__HashIV、Ecpay__BackendUrl、Ecpay__FrontendUrl。兩個網址都使用 HTTPS 網站根網址，不加路徑。金鑰只放在後端祕密設定。非 Development 環境若未設定正式金流會停止受理建單。

上線前須核對 SQL Server 欄位限制、確認車輛新增及修改權限、測試通知重送、異常交易與逾時釋放，並監控後端查單日誌。測試資料庫與正式資料庫須分開。

[付款介接](https://developers.ecpay.com.tw/2864/) · [付款通知](https://developers.ecpay.com.tw/2878/) · [查單](https://developers.ecpay.com.tw/2890/) · [檢查碼](https://developers.ecpay.com.tw/2902/)
