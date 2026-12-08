---
title: "Star Gem (tiền nạp) + làm lại shop thú cưỡi"
description: "Ví Star Gem trên server + ledger, thú cưỡi lên server, shop vàng / Star Gem, IAP Google / Apple / PC, UI, admin."
status: in-progress (phase 00 + 01 coded 06/12 incl. online riding)
priority: P2
effort: 100h
branch: ro-soft-adventure
tags: [monetization, iap, mounts, server-api, zone, ui]
created: 2026-12-06
---

# Star Gem + Mount Shop

Nguồn: `plans/reports/brainstormer-261206-1530-premium-currency-ruby-shop.md`, mục đầu `docs/pending-tasks.md` (chốt 06/12 15:40-15:45).

## Hiện trạng (đã đọc code)
- Thú cưỡi offline: `MountRules.cs` (boar/galebeak/stag free +30/40/40 %, 4 premium 150k G +50 %), sở hữu theo NHÂN VẬT `PlayerState.Mounts.cs` + `SaveData.mounts/mountPick`; server-api strip 2 trường; zone không biết mount (tốc độ zone quyết).
- Heo rừng có: `boar` Brambleback Boar. **Hươu đã có: `stag` Moonblossom Stag. "Gà": `galebeak` Galebeak Runner là chim chạy (giống chocobo), không phải gà** -> xem Câu hỏi 1.
- Tài khoản: `accounts` (server-api) `{_id:userId, rev, state:AccountState, recentOps}`; zone ghi CẢ `state` qua `ZoneAccountQueue` (rev + reqId, 409 -> tải lại, tính lại). PetBuy = mẫu "vàng nhân vật -> mở khoá cấp tài khoản" (`PlayerRpg.Account.cs`, `AccountPets.Buy`).
- Mongo replica set có sẵn (transaction đã dùng cho trade / wager). Có collection `ledger` (account/trade). Chưa có IAP package, chưa có admin.

## Quyết định kiến trúc
1. Ví nằm trong doc `accounts`, field gốc `wallet {paid, free}` NGOÀI `state` -> zone `$set state` không đụng ví; chỉ server-api ghi ví (IAP, mua, admin) trong transaction + `gem_ledger` append-only, `opId` unique.
2. Sở hữu thú cưỡi = `AccountState.mounts` (cấp tài khoản, cả 2 loại). Gà/hươu: zone mua bằng vàng như PetBuy. Premium: zone gọi `/internal/.../gem-shop/buy`, server-api trừ ví + push `state.mounts` + rev+1 trong 1 transaction, trả `{rev,state,wallet}`.
3. Giá Star Gem chỉ server-api quyết (catalog JSON dùng chung, test C# đối chiếu như `card-ids.json`).
4. Tốc độ: thú thường **+30 %**, premium **+40 %** (= nhanh hơn thú thường 7,7 %). Zone áp tốc độ khi cưỡi.
5. PC: web top-up riêng (SePay/VietQR, sau Stripe) trước; Steam MicroTxn chỉ khi lên Steam (bảng so sánh ở phase 02).

## Phase
| # | File | Việc | Effort | Làm/test ngay không cần tiền thật |
|---|---|---|---|---|
| 0 | [phase-00](phase-00-server-mount-ownership-star-gem-wallet-ledger.md) | Mount lên server + ví + ledger (XONG, gồm cưỡi online) | 28h | CÓ (gem admin cấp bằng script) |
| 1 | [phase-01](phase-01-mount-shop-rework-prices-speeds.md) | Shop: giá vàng / Star Gem, tốc độ, gà/hươu (XONG, đã chụp xem trong game) | 8h | CÓ |
| 1b | [phase-01b](phase-01b-chicken-deer-mount-art-chatgpt.md) | Art gà (+ hươu nếu vẽ mới) | 12h | CÓ (tuỳ Câu hỏi 1) |
| 2 | [phase-02](phase-02-payments-google-apple-pc-refunds.md) | IAP Google/Apple, PC top-up, refund | 32h | MỘT PHẦN (sandbox, mock) |
| 3 | [phase-03](phase-03-star-gem-ui-hud-shop-packs-history.md) | UI HUD, tab, gói, xác nhận (BỎ lịch sử, người dùng 06/12) | 14h | CÓ (trừ nút mua gói thật) |
| 4 | [phase-04](phase-04-admin-ops-reconciliation.md) | Admin, đối soát, vận hành | 6h | CÓ |

Phụ thuộc: 0 -> 1 -> 3; 1b song song với 0; 2 cần 0 (+ 3 cho nút mua gói); 4 cần 0, xong sau 2.
**Chặn phát hành thanh toán thật:** giấy phép G1 / nhà phát hành (brainstorm), tài khoản Play Console + Apple Paid Apps.

## Luật chung
- Không build / batch vào project Unity đang mở: `Tools/build-from-copy.ps1`. Đổi code dùng chung zone -> build lại zone server.
- Test: `dotnet test Tests/dotnet/ZenoniaSkills.Tests`, `dotnet test Tests/dotnet/ZenoniaNet.Tests`, `cd server-api && npm test` (vitest + mongodb-memory-server replset).
- UI: đọc hết `docs/ui-layout-rules.md`; art UI do ChatGPT vẽ, không vẽ bằng code. Art thú: đọc hết `docs/sprite-rules.md`.
- Ghi tiến độ vào `docs/pending-tasks.md` (không memory). Protocol `NetOpcodes.Version` 39 -> 40.

## Đã chốt 06/12 (người dùng)
1. Gà = Galebeak Runner, hươu = Moonblossom Stag (không vẽ mới, bỏ phase 01b), 50.000 G mỗi con. 2. Star Gem chỉ online. 3. Hoàn tiền = pha 02 (ledger đã hỗ trợ). 4. Tiêu gem free trước. 8. Thú cưỡi theo tài khoản, cả loại mua vàng. 7. 4 xịn giữ 990 SG.

## Câu hỏi chưa giải quyết (cũ, đã trả lời một phần ở trên)
1. "Gà" = Galebeak Runner có sẵn hay vẽ con gà mới? "Hươu" = Moonblossom Stag có sẵn? (đề xuất: dùng Stag; gà hỏi người dùng)
2. Bản offline (không server) có bán premium không? Đề xuất: Star Gem chỉ online; offline chỉ cheat dev.
3. Hoàn tiền khi gem đã tiêu: cho ví âm + chặn tiêu (đề xuất) hay thu hồi thú?
4. Tiêu gem miễn phí trước hay gem nạp trước? Đề xuất miễn phí trước.
5. Pháp nhân / G1 / nhà phát hành; thị trường VN hay quốc tế (giá Apple/Google theo bậc).
6. Có lên Steam không (quyết PC path)? Chính sách Steam về thanh toán ngoài cần kiểm văn bản gốc.
7. Giá 50.000 G cho gà/hươu: cần số vàng/giờ Lv25-60 để cân; 4 premium giữ 990 SG?
8. Mua 1 lần sở hữu cho mọi nhân vật trong tài khoản (đề xuất) - xác nhận cả với thú mua bằng vàng.
