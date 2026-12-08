# Phase 04: Admin + vận hành + đối soát

## Context
Phase 00 `wallet-service.js`, `gem_ledger`; phase 02 `iap_receipts`, `topup_orders`; `server-api/scripts/dev-read-account.mjs` (mẫu script), `deploy/` (backup, pm2, nginx, preflight).

## Overview
P3, pending. Cấp phát / thu hồi gem có lý do, tra cứu, đối soát, cảnh báo. Làm được ngay (không cần tiền thật) trừ đối soát báo cáo store.

## Key insights
- Chưa có hệ admin: YAGNI -> route admin trong server-api dùng `ADMIN_KEY` riêng (không phải service key zone) + chỉ nghe qua nginx allowlist IP / localhost; chưa cần web admin, dùng script CLI gọi route.
- Mọi thao tác admin = dòng ledger `actor: "admin:<name>"`, `reason` bắt buộc; không có lệnh sửa/xoá ledger.

## Requirements
- `POST /admin/wallet/grant` / `revoke` {username|userId, amount, bucket, reason, opId}; `GET /admin/wallet/:user` (số dư, 50 dòng ledger, receipts, orders); `POST /admin/wallet/:user/unflag`.
- Script `server-api/scripts/admin-wallet.mjs` gọi các route trên.
- Đối soát hằng ngày (`scripts/reconcile-gems.mjs`, pm2 cron): tổng ledger mỗi user == wallet; receipts `verified` đều có ledger `purchase`; order PC `paid` đều có ledger; lệch -> log error + mail (đã có `src/mail`).
- Hằng tháng: so `purchase` với báo cáo Google Play / App Store Connect / sao kê SePay (thủ công, script xuất CSV).
- Backup: `gem_ledger`, `iap_receipts`, `topup_orders` vào lịch backup `deploy/backup`.

## Related code files
Tạo: `server-api/src/routes/admin-routes.js`, `server-api/scripts/admin-wallet.mjs`, `server-api/scripts/reconcile-gems.mjs`, `server-api/test/admin-wallet.test.js`, `server-api/test/reconcile-gems.test.js`.
Sửa: `server-api/src/config.js` (`ADMIN_KEY`), `src/app.js`, `deploy/nginx` (chặn `/admin` từ ngoài), `deploy/pm2` (cron), `deploy/backup`, docs: `docs/system-architecture.md`, `docs/deployment-guide.md` (nếu có), `docs/pending-tasks.md`.

## Implementation steps
1. Guard `requireAdmin` (so sánh hằng thời gian, key từ env, placeholder bị từ chối như `PLACEHOLDER` trong config).
2. Route grant/revoke dùng lại `wallet-service`; lookup.
3. Script CLI + reconcile; cron pm2.
4. nginx chặn `/admin`; backup collections mới.
5. Cập nhật docs.

## Todo
- [ ] requireAdmin + routes
- [ ] admin-wallet script
- [ ] reconcile + cron + mail
- [ ] nginx/backup
- [ ] docs

## Tests
vitest: không key / sai key 401; grant ghi ledger actor + reason, thiếu reason 400; opId trùng không cộng đôi; revoke cho phép âm có cờ; reconcile phát hiện ví bị sửa tay (lệch ledger).

## Success criteria
Có thể cấp/thu gem có dấu vết; reconcile chạy mỗi ngày báo 0 lệch trên staging.

## Risks
Lộ `ADMIN_KEY` = in tiền: env riêng, chỉ localhost/allowlist, xoay key; cảnh báo khi grant > ngưỡng.

## Security
Tách key admin khỏi service key zone; log mọi lệnh admin; không endpoint xoá ledger.

## Next
Sau phát hành: gem miễn phí từ quest/event (bucket `free`), gacha bằng gem (cần công khai tỉ lệ) - ngoài phạm vi.
