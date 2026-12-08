# Chọn class + Tạo nhân vật: RO Soft Adventure -> RO Soft Fantasy (06/12/2026)

Người dùng 06/12: "thôi làm ro fantasy hết đi", "ok làm song song 1 và 2". Rà style: `plans/261206-1545-star-gem-premium-currency-mount-shop/reports/general-purpose-261206-1700-ui-style-audit-fantasy-vs-adventure.md`.

Phạm vi: chỉ đổi da (khung, nút, tab, banner, cờ, font tiêu đề, nền). Giữ bố cục, luồng, chức năng, `HeroPreviewStage` (hero trên bệ, thumbnail ngoại hình).

## Phase
| # | Việc | Trạng thái |
|---|---|---|
| 1 | Chụp màn hiện tại (`--create-face-test`), gửi ChatGPT (pham tan Plus) + bộ Fantasy, xin mockup 3 màn, tự chấm, vẽ lại lỗi | xong |
| 2 | ChatGPT vẽ mảnh trên nền key, cắt bằng `Tools/cut-ui-paper-sheet.py` -> `Sprites/ui/hero-select-fantasy/`, `Sprites/ui/char-create-fantasy/` (kit Adventure giữ làm backup) | xong |
| 3 | Code: `HeroSelectScreen*.cs`, `CharacterCustomize*.cs` đọc kit Fantasy (hằng số thư mục), chỉnh border / màu chữ / font | xong |
| 4 | Build bản sao `C:/temp/zu-copy-xiii` (khoá `C:/temp/zu-copy-build.lock`), chụp nhiều class, ChatGPT review, sửa | xong (9,6 / 9,5 / 9,6) |
| 5 | Docs: `docs/reference/ui/hero-select-fantasy/`, `docs/reference/ui/character-create-fantasy/`, Sổ lỗi `ui-layout-rules.md`, `pending-tasks.md` | xong |

Không đụng: `MountShopWindow*`, `RoHud*`, `StarGem*`, `PlayerRpg*`, mảnh HUD ro-soft agent khác đang thêm.
