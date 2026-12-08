# Rà style UI trong game: Fantasy hay Adventure (06/12/2026, chỉ đọc code)

Quyết định người dùng 06/12 16:50: mọi màn = **RO Soft Fantasy**. Rà `Assets/Scripts` để biết màn nào phải đổi.

## Cách chuyển style trong code

- **Không có cờ Fantasy/Adventure.** Kế hoạch Adventure (`plans/261122-0715-ro-soft-adventure-redesign/`, phase 01 "code chưa") định thêm `--ui-skin fantasy|adventure` + thư mục `Sprites/ui/ro-adventure/`: CHƯA làm, grep `ui-skin` / `ro-adventure` = 0 kết quả. Da Adventure chỉ có ở những màn vẽ riêng (dưới).
- `UiStyle` (`UiStyle.cs`): `RoSoft` (mặc định) | `Classic`, cờ `--ui-style ro|classic`. `UiStyle.Ro` bật da RO Soft Fantasy.
- `RoSoftSkin.Light/Dark(root)` (`RoSoftSkin.cs`): phủ da Fantasy lên các cửa sổ cũ (UiKit / UiWinKit) bằng cách đổi sprite + màu mỗi frame. Gọi ở `WindowsHost.MenuLayers` + `SkillTreeWindow` + `RpgHud`.
- `UiScreens.UseNew(UiScreen.X)` (`UiScreens.cs`): mỗi màn 1 công tắc sang bộ **Adventure Paper** cũ (16-17/11, gỗ dày, `Sprites/ui/paper/`, KHÁC RO Soft Adventure). Mặc định TẮT hết; chỉ bật bằng `--ui new` / `--ui-new bag,...`.
- Màn vẽ riêng tự chọn kit (theo từng cửa sổ): `RoSoftSprites` (`Sprites/ui/ro-soft/`, 313 mảnh, Fantasy), `GemUiArt` (`Sprites/ui/paper/cards/`, vẽ theo Fantasy), `hero-select-ro` / `char-create` (Adventure), `MountShopArt` + `ro-soft`.

## Bảng màn -> style hiện tại -> việc cần làm

| Màn | Code | Style hiện tại | Cần làm |
|---|---|---|---|
| HUD (khung trạng thái, minimap, menu tròn, hotbar PC, chat, Wanted, nút điều khiển) | `RoHud*.cs`, `RoHudStatus`, `RoHudMapPanel`, `RoHudHotbar` | Fantasy (`RoHud.Active` = `UiStyle.Ro && !UseNew(Hud)`) | Giữ. Thêm pill vàng + Star Gem theo mockup mới |
| Thanh boss / Wanted | `RoHudBossBar`, `RoHudWanted*` | Fantasy | Giữ |
| Túi đồ | `InventoryPanel*.cs` (`RoSoftTheme`) | Fantasy (03-bag) | Giữ |
| Skill tree | `SkillTreeWindow` + `RoSoftSkin.Light` | Fantasy (da phủ) | Giữ |
| Pet | `PetRoWindow*.cs` | Fantasy | Giữ |
| Gacha | `RoGachaWindow*.cs` | Fantasy | Giữ |
| Bảng Truy Nã | `RoWantedBoard` (khi `RoHud.Active`) | Fantasy | Giữ |
| Bản đồ lớn | `WorldMapWindow*.cs` (`ro-soft wm-*`) | Fantasy | Giữ |
| Shop trang bị (+ mũ) | `GearShopWindow*.cs` + `RoSoftSkin` | Fantasy | Giữ |
| Shop bình, Quest log / offer, NPC dialogue, Party, Trade, Settings, Pet cũ, Talk | WindowsHost `MenuLayers` + `RoSoftSkin.Light` | Fantasy (da phủ lên builder cũ) | Giữ (chất lượng da phủ kém hơn màn vẽ riêng; nâng dần) |
| Mount Shop | `MountShopWindow*.cs` (`MountShopArt`, `RoSoftTheme`) | Fantasy (trắng ngà + xanh, ảnh `docs/reference/mounts/shop-ui/ingame-shop-open-v2.png`) | Thêm pill Star Gem, nhóm giá gem, hộp xác nhận theo `star-gem-shop/fantasy/` |
| Star Gem Center | chưa có | - | Làm mới theo `fantasy/star-gem-fantasy-3-*` (không có tab History) |
| Card / Soul Gem / Card Duel | `CardWindow`, `CardDuel*` (`GemUiArt`) | Fantasy (design-notes: người dùng chọn Fantasy) | Giữ |
| Màn chọn slot nhân vật | `Net/Client/CharacterListScreen*` (`Sprites/ui/character-select`) | Fantasy (`character-select-ro-fantasy`) | Giữ |
| **Chọn class** | `HeroSelectScreen*.cs` (`Sprites/ui/hero-select-ro`, 26/11) | **RO Soft Adventure** | **ĐỔI sang Fantasy** (vẽ lại kit hero-select-ro: nền, khung, cờ, nút, thanh chỉ số) |
| **Tạo nhân vật (Customize + Name)** | `Net/Client/CharacterCustomize*` (`Sprites/ui/char-create` + nền/ruy băng/bệ của hero-select-ro) | **RO Soft Adventure** (flow-chatgpt-1: "Customize Character – RO Soft Adventure") | **ĐỔI sang Fantasy** (kit char-create + phần mượn của hero-select-ro) |
| Bag "Armory", Skill "Training Hall", Pet Camp, Lumi Counter, Wanted board full-screen, chat compact, HUD Paper | `ArmoryWindow`, `TrainingHallWindow`, `PetCampWindow`, `LumiCounterWindow`, `WantedBoardWindow`, `Paper*` | Adventure Paper cũ (16-17/11), chỉ chạy với `--ui new` | Không cần đổi (mặc định tắt); có thể xoá sau |
| Nhãn quái / tên người chơi | `Monster.RoFootLabel`, `NameTags` | Fantasy | Giữ |

Kết luận: ngoài 2 màn tạo nhân vật (chọn class + customize) thì game đang chạy Fantasy. Đổi = vẽ lại kit `hero-select-ro` + `char-create` theo Fantasy, code bố cục giữ.

## Câu hỏi mở

- Có xoá hẳn bộ Adventure Paper cũ (`--ui new`, ~426 file `Sprites/ui/paper/` trừ `cards/`) không?
- Nhánh vẫn tên `ro-soft-adventure`: có đổi tên / ghi chú không?
