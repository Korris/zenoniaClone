# Warrior: đại đao hai tay (bỏ kiếm + khiên)

Quyết định người dùng 08/12/2026 (nguyên văn): "chỉ làm đại đao thôi, ko dùng kiếm và khiên nữa". Một dạng vũ khí duy nhất, không reforge ở thợ rèn, không offhand.

ChatGPT (Tan Pham Plus) chat "Thiết kế đại đao Warrior": https://chatgpt.com/c/6b16eb10-98b0-83ec-be36-bce5d332c2fb
Thiết kế chốt: "Starbreaker Greatsword" `Assets/ArtLibrary/classes/warrior/greatsword/src/gs-design-2.png` (dài 110 % H, lưỡi ~80 %, rộng ~23 %).

## Phase 1 — hướng XUỐNG, skin thử `greatsword` (XONG phần art, chưa commit)

- Tool: `Tools/warrior_greatsword_build.py install <Resources>` / `proof <Resources> OUT.png`; ghép như game `Tools/warrior_greatsword_compose.py`.
- Nguồn: `Assets/ArtLibrary/classes/warrior/greatsword/src/` (gs-idle-hl-1, gs-walk-a-1, gs-walk-b-2, gs-hit1..4-1), ref `.../ref/`.
- Data: `Assets/Resources/Data/classes/warrior/test-skins/greatsword/{body,class}.json`; sprite `Sprites/classes/warrior/body/greatsword/`, `Sprites/classes/warrior/weapons/greatsword/greatsword-t0.png`.
- Bật: dev-start `"warriorTestSkin": "greatsword"` (hoặc dev-start.json cạnh exe).
- Proof: `docs/reference/warrior-greatsword/p1-down-proof.png`, `-neck.png`, `p1-idle-down-v62-overlay.png`.
- ChatGPT review vòng 1: 8/10 (đã sửa P0: Hit 2 lấy đà sai phía, Hit 4 kết về idle, frame chen giữa).

## Phase 2 — 7 hướng còn lại + game data (ART XONG 08/12 trong skin thử: 5 hướng vẽ + 3 hướng trái lật, hit 6 frame; game data CHƯA làm, xem docs/pending-tasks.md)

### Art (theo docs/sprite-rules.md, điều 11-12 art ChatGPT, khuôn V6.2)
- Hướng chéo xuống-phải, phải, chéo lên-phải, lên, chéo lên-trái, trái, chéo xuống-trái: idle, walk 8 frame, attack1-4 (4 key x 8 frame). Trái vẽ riêng, không lật (đao luôn hai tay, tay phải giải phẫu dưới).
- Mỗi hướng: thân không đầu = ChatGPT sửa thân trickster-baked cùng hướng (giữ cổ áo -> neo đầu + collar dùng lại), đường xanh #0000FF đánh dấu góc lưỡi cho attack.
- Dải cổ 8 hướng x mọi frame, lệch ≤ 2 px; đo `MEASURE_SKIN=greatsword python Tools/measure-sprite-proportions.py <RES> warrior 0,1,2,...`.
- Thay skin mặc định Warrior (trickster-baked) bằng greatsword khi đủ 8 hướng; xoá art kiếm / khiên không còn dùng (giữ trong ArtLibrary).
- 10 bậc vũ khí vẽ lại thành 10 đại đao (cỡ một, khác hình dáng / chất liệu theo bậc), icon `weapon-warrior-N`.

### Game data (chỉ liệt kê file, chưa sửa)
- `Assets/Scripts/Rpg/ItemDefs.cs`, `ItemInfo.cs`, `ItemFactory.cs`: bỏ offhand / shield của Warrior, kiểu vũ khí two-handed.
- `Assets/Scripts/Rpg/GearCatalog.cs`, `WeaponNames.cs`, `SecondWeaponStats.cs`: tên 10 đại đao, ngân sách chỉ số hai tay (gộp kiếm + khiên, không nhân 1,5 thẳng).
- `Assets/Scripts/Rpg/LootTable.cs`, `ChestLoot.cs`: bỏ khiên Warrior khỏi loot / rương.
- `Assets/Scripts/Rpg/RpgClasses.cs`, `HeroClassDef.cs` (`HandAnims`, ComboAnims -> attack1-4), `HeldGearData.cs`.
- `Assets/Scripts/InventoryPanel.Loadout.cs`: ô offhand Warrior ẩn / khoá.
- `Assets/Scripts/Net/Server/ServerInventoryActions.cs`; `server-api/src/rpg/item-validation.js`, `inventory-ops.js`, `rpg-constants.js`, `enhance-logic.js` (+ test `server-api/test/enhance-logic.test.js`).
- Save cũ có khiên Warrior: `Assets/Scripts/Rpg/SaveSerializer.cs` + server: khiên đang mặc -> tháo vào túi rồi đổi thành vàng / đá cường hoá theo bậc + cấp cường hoá (đề xuất: hoàn đá đã dùng + giá bán x2), log migration một lần.
- `Assets/Scripts/Rpg/Skills/SkillTable.Warrior.cs`: không skill nào dùng khiên; Charging Strike (ChatGPT: hợp kiếm khiên hơn) đổi mô tả / dáng thành lao chém đại đao. Đổi số liệu skill -> build lại zone server.
- Shop: `GearShopWindow.cs` + shop dùng chung server (`GearShops`) bỏ khiên Warrior.
- Icon: `Sprites/icons/` khiên Warrior, `Tools/build-class-gear-icons.py`.
- DevStartConfig `allWeapons`, `DebugCapture.Compare.cs` tham chiếu khiên.
- Test: `Tests/dotnet/ZenoniaSkills.Tests`, `ZenoniaNet.Tests` (item / loot / save), server-api vitest.
