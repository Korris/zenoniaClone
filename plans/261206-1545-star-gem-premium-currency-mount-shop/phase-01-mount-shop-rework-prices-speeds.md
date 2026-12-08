# Phase 01: Làm lại shop thú cưỡi (giá vàng / Star Gem, tốc độ, gà + hươu)

## Context
`Rpg/MountRules.cs`, `MountShopWindow.cs` (+`.Grid`, `.Detail`, `.Testing`), `MountShopArt.cs`, `DebugCapture.MountShop.cs`, `Tests/dotnet/ZenoniaSkills.Tests/MountShopTests.cs`, `docs/reference/mounts/mount-designs-chatgpt.txt`.

## Overview
P1, **DONE 06/12** (chưa chụp shop so mockup; icon Star Gem tạm = `gacha-crystal`). Cần phase 00. Đổi bảng thú: heo rừng free, gà + hươu bán 50.000 G, 4 premium bán Star Gem; tốc độ mới. Test được ngay bằng gem admin.

## Key insights
- Hiện galebeak/stag free +40 %, premium +50 % (P2W nếu bán gem). Người dùng chốt premium chỉ nhanh hơn "một chút".
- Đề xuất số: thú thường (boar, gà, hươu) **+30 %**; premium **+40 %** (1,40/1,30 = +7,7 %, nằm giữa 5-10 %). Dễ nhớ, 1 hằng số mỗi hạng.
- 50.000 G: ChatGPT ước 150k G = ~3.500 quái Lv25 -> 50k ~1.200 quái Lv25; ghi chú cần cân lại khi có số vàng/giờ Lv25-60 (Câu hỏi 7).
- Giá premium đề xuất 990 SG mỗi con (~99.000 đ theo 100 đ = 1 SG), không combo lúc đầu (YAGNI).

## Requirements
- `MountDef` thêm `Currency {Free, Gold, StarGem}` + `Price`, bỏ `ShopPrice` mơ hồ; hằng `NormalSpeedBonus = 0.30`, `PremiumSpeedBonus = 0.40`.
- Bảng: boar Free; gà (`galebeak` hoặc id mới `chicken`, Câu hỏi 1) Gold 50.000; hươu (`stag`) Gold 50.000; leon/frostfang/drake/kirin StarGem (giá đọc từ catalog phase 00, không hard-code).
- Shop: 2 nhóm "Gold" và "Star Gem"; nút mua gửi InvOp `MountBuy` hoặc `GemShopBuy`; thiếu tiền -> nút xám ("Not enough gold" / "Not enough Star Gem"); premium ghi "Account-bound".
- Aura premium giữ; chỉ đổi chữ "+50 %" thành số mới (`MountShopArt.cs`).

## Related code files
Sửa: `Rpg/MountRules.cs`, `Rpg/PlayerState.Mounts.cs`, `MountShopWindow*.cs`, `MountShopArt.cs`, `DebugCapture.MountShop.cs`, `Tests/dotnet/ZenoniaSkills.Tests/MountShopTests.cs`, `docs/reference/mounts/mount-designs-chatgpt.txt` (ghi giá/tốc mới).
Tạo: không (trừ id `chicken` + data nếu phase 01b vẽ gà mới).

## Implementation steps
1. Sửa `MountDef`/`MountRules.All` theo bảng; xoá `PriceLeon..PriceKirin`.
2. `PlayerState.Mounts`: `OwnsMount` = free hoặc có trong account `mounts`; bỏ `BuyMount` vàng cục bộ (offline đi qua AccountLink offline cùng code `AccountMounts`).
3. Shop: nhóm theo Currency, nhãn giá (icon vàng / icon Star Gem tạm = sprite có sẵn đến phase 03), trạng thái nút.
4. Online: gửi InvOp, đợi trả lời (account op) rồi vẽ lại; toast không đè thẻ (lỗi cũ: toast đè chữ "Legendary").
5. Cập nhật test + chụp `--mount-shop-demo` từ bản build sao chép.

## Todo
- [x] MountDef Currency/Price + tốc độ mới (+30 % / +40 %)
- [x] ownership từ account
- [x] shop: pill Star Gem, giá theo tiền, nút xám "Not enough Star Gem / gold"
- [x] test MountShopTests / MountRulesTests / StarGemCatalogTests cập nhật
- [ ] chụp shop, so mockup (chưa)

## Tests
dotnet Skills: tốc độ đúng hạng (SpeedMul 1,30 / 1,40); gà/hươu không sở hữu khi mới; mua vàng 50k trừ đúng; premium không mua được bằng vàng; Shift+C bỏ qua thú chưa có; catalog C# = catalog server (cùng sku, mountId, giá).

## Success criteria
Shop hiện 3 loại đúng tiền; mua gà bằng vàng, mua Leon bằng gem admin cấp; cưỡi tốc đúng; test xanh.

## Risks
- Người chơi test đã "mua" premium bằng vàng trong save offline: chưa phát hành, bỏ.
- Đổi id galebeak -> chicken làm hỏng `Data/mounts/*.json`, `Tools/build-mount-sheets.py`: chỉ đổi nếu vẽ mới.

## Security
Client chỉ gửi index/sku; giá kiểm ở zone (vàng) và server-api (gem).

## Next
Phase 03 thay icon tạm bằng art ChatGPT.
