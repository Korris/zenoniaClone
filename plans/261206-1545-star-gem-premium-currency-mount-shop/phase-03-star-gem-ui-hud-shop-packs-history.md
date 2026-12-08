# Phase 03: UI Star Gem (HUD, tab shop, gói, xác nhận, lịch sử)

## Context
**Đọc hết `docs/ui-layout-rules.md` trước (ghi rõ trong brief khi giao agent).** Nhánh `ro-soft-adventure`: mẫu `docs/reference/ui-style-ro-soft-adventure/`, mockup shop `docs/reference/mounts/shop-ui/mount-shop-mockup-chatgpt-2.png`, kit cắt `Tools/ui-ro-soft-sheets/mount-shop-a-kit.json` + `Tools/cut-ui-paper-sheet.py`, `RoSoftSprites*.cs`, `RoHudMenu.cs`, `MountShopWindow*.cs`.

## Overview
**Trạng thái 06/12 ~18:00: ĐÃ CODE (chưa commit), style RO Soft Fantasy theo `docs/reference/ui/star-gem-shop/fantasy/` (4 mockup duyệt); BỎ lịch sử (người dùng 06/12). ChatGPT review ảnh trong game 8,9/10, đã sửa P1. Chi tiết + file: mục Star Gem pha 03 trong `docs/pending-tasks.md`. Exe `C:/temp/builds/stargem-ui/Zenonia.exe`.**

P2. Cần phase 00-01 (nút mua gói cần phase 02). Mọi hình (icon Star Gem, pill số dư, tab, khung gói, badge x2, nút) do ChatGPT vẽ hoặc cắt từ mockup ChatGPT; KHÔNG vẽ bằng code (người dùng chốt 23/11). ChatGPT tự quyết bố cục/style (memory: relay yêu cầu, không ép nội dung).

## Requirements
- HUD: pill số dư Star Gem cạnh vàng (icon + số, padding/gap theo mục 1); bấm -> mở tab gói (mobile/PC) .
- Mount shop: tab/nhóm "Gold" | "Star Gem"; giá với icon đúng tiền; nhãn "Account-bound"; nút xám khi thiếu.
- Tab "Star Gem packs": 5 gói, badge "x2 first purchase", giá lấy từ store (mobile) hoặc VND (PC); iOS/Android KHÔNG hiện link web top-up.
- Hộp xác nhận mua bằng gem: tên, giá, số dư sau mua, dòng "Star Gem không đổi ra vàng, không trao đổi".
- Lịch sử: danh sách giao dịch (nạp/tiêu/hoàn) từ `GET /wallet/history` (JWT, phân trang 20, đọc `gem_ledger`).
- Ví âm: pill đỏ + tooltip.

## Related code files
Tạo: `Assets/ArtLibrary/ui/star-gem/src/*-chatgpt-N.png`, `Tools/ui-ro-soft-sheets/star-gem-kit.json`, `Resources/Sprites/ui/ro-soft/star-gem-*`, `Assets/Scripts/StarGemHudPill.cs`, `StarGemPackWindow.cs` (+`.History.cs`), `StarGemConfirmDialog.cs`; server-api route `GET /wallet/history` trong `iap-routes.js` hoặc `wallet-routes.js` + test.
Sửa: HUD (file HUD hiện tại chứa pill vàng), `RoHudMenu.cs`, `MountShopWindow.Detail.cs`/`.Grid.cs`, `RoSoftSprites*.cs`, `Net/Client/ClientRpgMirror.cs` (sự kiện đổi wallet).

## Implementation steps
1. ChatGPT: mockup HUD pill + tab gói + hộp xác nhận + lịch sử (gửi mockup shop cũ + style guide Adventure làm ref).
2. ChatGPT vẽ sheet mảnh UI nền trong suốt; cắt bằng kit json -> sprite 9-slice.
3. Code bố cục theo bảng box CSS (padding, gap, căn giữa, min-height) bằng hằng số.
4. Nối dữ liệu: wallet từ zone push; lịch sử từ REST; nút gói gọi `StarGemStore` (phase 02) hoặc ẩn khi chưa có.
5. Chụp trong game (1280x720 + mobile 4:3/19.5:9), so mockup, đo khoảng trên/dưới lệch <= 2 px; ChatGPT review ảnh trong game, sửa P1.

## Todo
- [x] mockup ChatGPT duyệt (Fantasy, 9,3)
- [x] sheet mảnh + cắt (`star-gem-a/b/c` json, 24 mảnh `ro-soft/star-gem-*`)
- [x] HUD pill (`RoHudCurrency.cs`; 16:9, 4:3, 19.5:9, `--hud mobile` đã chụp)
- [x] shop: lọc All / Standard / Legendary, pill Star Gem, Purchase / Equip / Equipped + Try Mount, "Star Gem Rules"
- [x] Star Gem Center 5 gói + x2 (`StarGemCenterWindow*.cs`; nút gói = stub "Top-up coming soon", `StarGemPacks.StorePrice/Purchase` chờ pha 02; không có link web)
- [x] hộp xác nhận đủ / thiếu (`StarGemConfirmDialog*.cs`)
- [-] lịch sử + route: BỎ (người dùng 06/12)
- [x] chụp + ChatGPT review (8,9 -> đã sửa P1; chưa chụp online thật)

## Tests
vitest `GET /wallet/history` (chỉ thấy của mình, phân trang). dotnet: logic thuần (định dạng số, trạng thái nút) nếu tách được. Hình: người dùng test trong game (memory testing-scope).
**Làm ngay được:** tất cả trừ nút mua gói thật (dùng gem admin cấp).

## Success criteria
Ảnh trong game khớp mockup; không chữ chạm viền; người dùng duyệt.

## Risks
Toast đè thẻ (lỗi cũ shop); chữ dài tiếng Anh "Not enough Star Gem" phải vừa nút; mobile safe area.

## Security
Không hiện link thanh toán ngoài trong bản mobile (vi phạm chính sách store).

## Next
Phase 04.
