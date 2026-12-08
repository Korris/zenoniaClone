# Phase 02: Thanh toán (Google Play, App Store, PC) + hoàn tiền

## Context
Brainstorm mục "Nền tảng / thanh toán"; phase 00 `wallet-service.js`; `server-api/src/routes/auth-routes.js` (JWT người chơi), `reset-page.js` (mẫu trang web do server-api phục vụ), `deploy/` (nginx, pm2).
Tài liệu cần đọc lúc làm (docs-seeker / context7): Unity IAP 5 (`com.unity.purchasing`), Google Play Developer API `purchases.products` + Voided Purchases API + RTDN, Apple `@apple/app-store-server-library` (SignedDataVerifier, App Store Server API, Notifications V2).

## Overview
P2 (chặn bởi giấy phép G1 + tài khoản store khi chạy thật). Phần code + sandbox làm trước được; tiền thật chỉ sau khi có pháp nhân.

## Key insights
- Mobile: đồ số trong app BẮT BUỘC billing store (15 % < 1 triệu USD/năm). App không được dẫn ra web top-up (trừ thị trường ngoại lệ, bỏ qua).
- Apple 3.1.3(b) multiplatform: gem nạp nơi khác dùng được trên iOS nếu gói gem cũng bán bằng IAP trong app -> ví chung tài khoản hợp lệ.
- Gói gem = consumable. Server verify xong mới cộng; client chỉ "confirm/consume" sau khi server trả OK (Google: phải acknowledge/consume trong 3 ngày, không thì tự hoàn).
- Gắn giao dịch với tài khoản: Google `obfuscatedAccountId` = hash(userId); Apple `appAccountToken` = UUID từ userId. Server so khớp -> chống dùng hoá đơn người khác.
- opId: `gp:<orderId>`, `ios:<transactionId>`, `pc:<provider>:<txnId>`; unique index ledger chặn cộng đôi kể cả gửi lại.

## PC: web top-up riêng vs Steam
| | Web top-up riêng (SePay/VietQR, sau Stripe) | Steam MicroTxn |
|---|---|---|
| Phí | ~0-3 % | 30 % |
| Làm | Trang web + webhook ký, tự lo hoá đơn/thuế | Steamworks API + Steam wallet, Valve lo thanh toán |
| Điều kiện | Chạy ngay với bản PC tự phát hành | Chỉ khi game lên Steam; build Steam phải dùng ví Steam (kiểm chính sách Valve) |
| Rủi ro | Gian lận thẻ (Stripe), đối soát chuyển khoản | Phí cao, duyệt Valve |
**Đề xuất:** làm web top-up (SePay VN trước) vì chưa có trang Steam; giữ `wallet-service.credit` chung để thêm Steam sau mà không đổi ví. Client PC mở trình duyệt ngoài tới trang top-up (đăng nhập tài khoản game), KHÔNG webview trong app mobile.

## Requirements
- Gói (brainstorm, 100 đ = 1 SG): 200 / 500+25 / 1000+100 / 2000+300 / 5000+1000; x2 lần đầu mỗi gói (`wallet.firstBuy[packId]`). Phần thưởng thêm ghi `free`, phần mua ghi `paid`.
- Catalog gói `server-api/src/rpg/star-gem-packs.json` (packId, productId Google/Apple, gem, bonus, giá VND cho PC); giá mobile do store quyết theo bậc.
- Endpoint người chơi (JWT): `POST /iap/google/verify {productId, purchaseToken}`, `POST /iap/apple/verify {signedTransaction}`, `GET /wallet` (số dư), `POST /topup/orders` (PC).
- Endpoint webhook: `POST /iap/google/rtdn` (Pub/Sub push, xác thực OIDC token), `POST /iap/apple/notifications` (JWS verify), `POST /topup/sepay/webhook` (API key/HMAC), sau `/topup/stripe/webhook` (chữ ký).
- Hoàn tiền: REFUND/REVOKE (Apple), voided (Google), chargeback PC -> ledger `refund` trừ `paid` (cả bonus `free` của đơn đó); cho ví âm, ví âm thì chặn tiêu + hiện cảnh báo (Câu hỏi 3); >= 2 refund -> cờ `wallet.flagged`, chặn nạp.
- Giới hạn: rate limit verify; tài khoản < 24h hoặc chưa xác thực email giới hạn nạp/ngày (số trong config).

## Architecture
```
Mobile: Unity IAP buy -> receipt -> POST /iap/<store>/verify (JWT)
  server: gọi Google API / verify JWS Apple -> check productId, account binding, trạng thái -> txn credit (opId) -> {wallet}
  client: thấy OK -> ConfirmPendingPurchase (Google consume) ; lỗi mạng -> giao dịch pending, gửi lại lúc mở game (idempotent)
  client gửi InvOp WalletRefresh -> zone account/get -> push wallet
Store -> RTDN / Notifications V2 -> refund -> txn debit
PC: client mở web /topup -> đăng nhập -> tạo order (orderCode unique) -> VietQR -> SePay webhook (khớp orderCode + số tiền) -> credit
```
Collection mới: `iap_receipts` (store, orderId/transactionId unique, userId, productId, raw, status), `topup_orders` (orderCode unique, userId, packId, amountVnd, status, expiresAt TTL cho đơn chưa trả).

## Related code files
Tạo (server-api): `src/routes/iap-routes.js`, `src/routes/topup-routes.js`, `src/services/iap-google-service.js`, `src/services/iap-apple-service.js`, `src/services/topup-sepay-service.js`, `src/services/refund-service.js`, `src/rpg/star-gem-packs.json`, `src/topup-page.js`; test `test/iap-google.test.js`, `test/iap-apple.test.js`, `test/topup-sepay.test.js`, `test/refund.test.js`. Phụ thuộc mới: `googleapis` (hoặc `google-auth-library` + fetch), `@apple/app-store-server-library`.
Tạo (Unity): `Assets/Scripts/Payments/StarGemStore.cs` (bọc Unity IAP, chỉ build Android/iOS), `StarGemStore.Verify.cs` (gọi server-api, xử lý pending), `StarGemPcTopup.cs` (mở trình duyệt).
Sửa: `server-api/src/config.js` (khoá Google service account, Apple issuer/key/bundleId, SePay key, giới hạn), `src/app.js`, `db/indexes.js`, `Packages/manifest.json` (+`com.unity.purchasing`), `Net/Protocol/NetOpcodes.cs` (InvOp `WalletRefresh`), `deploy/nginx` (route webhook).

## Implementation steps
1. Catalog gói + `wallet.firstBuy`; test credit gói/bonus/x2 bằng hàm thuần.
2. PC trước (dễ test end-to-end trên máy): trang topup, order, webhook SePay (test bằng payload mẫu ký), credit.
3. Google: service account, verify + consume server-side, RTDN endpoint + job hằng ngày quét Voided Purchases API; test bằng mock HTTP; sau đó Play Console internal testing track + license tester.
4. Apple: verify JWS bằng library (môi trường Sandbox/Production theo `environment`), Notifications V2; test bằng JWS ký giả (library hỗ trợ cert test) rồi Sandbox tester thật.
5. Unity IAP: thêm package VÀO BẢN SAO trước, báo người dùng trước khi đụng `Packages/manifest.json` project đang mở; `#if UNITY_ANDROID || UNITY_IOS`.
6. Refund service + ví âm + cờ.
7. Build Android/iOS từ bản sao; thử sandbox mua -> ví tăng -> mua Leon.

## Todo
- [ ] catalog gói + firstBuy
- [ ] PC SePay topup + webhook
- [ ] Google verify/consume/RTDN/voided
- [ ] Apple verify/Notifications V2
- [ ] Unity IAP wrapper + pending retry
- [ ] refund + ví âm + cờ
- [ ] sandbox end-to-end 3 nền tảng

## Tests
vitest (mock Google/Apple/SePay): hoá đơn hợp lệ cộng đúng paid/free; gửi lại cùng orderId không cộng đôi; hoá đơn của tài khoản khác bị từ chối; productId lạ từ chối; hoá đơn pending/cancelled không cộng; webhook sai chữ ký 401; số tiền SePay lệch không cộng; refund sau khi đã tiêu -> ví âm, mua bị chặn; x2 lần đầu chỉ 1 lần mỗi gói. dotnet Net: round trip WalletRefresh.
**Làm được ngay không cần tiền thật:** mọi test mock, PC topup với webhook giả lập, Google internal test + license tester (không trừ tiền), Apple Sandbox.

## Success criteria
Sandbox 3 nền tảng: nạp -> ví tăng 1 lần -> hiện HUD -> mua premium; refund sandbox thu hồi đúng; ledger khớp từng giao dịch.

## Risks
- Pháp lý G1 / thuế: chặn thu tiền thật VN (brainstorm). Không bật production trước khi có giấy phép.
- Mất giao dịch khi app tắt giữa chừng: Unity IAP giữ pending, verify idempotent lúc mở lại.
- Bậc giá Apple/Google lệch 100 đ = 1 SG: số gem cố định theo gói, giá hiển thị lấy từ store.
- Khoá bí mật (service account, Apple key, SePay key): chỉ ở env server, không commit.

## Security
Verify tất cả ở server; không tin client; webhook chữ ký + idempotent; giới hạn nạp tài khoản mới; log không ghi token đầy đủ.

## Next
Phase 03 gắn nút mua gói; phase 04 đối soát với báo cáo store.
