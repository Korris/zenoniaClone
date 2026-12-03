# Bộ đầu nam dùng chung V6.2 (male-v62): quy ước

Ngày 01/12/2026. Tool: `Tools/build-male-v62-skins.py`. Ai làm đầu cho class nam mới (Archer...) phải theo đúng các mục dưới đây.

## Ô đầu
- Mỗi kiểu tóc là một dải 8 ô ngang: `head-<n>.png`. Mỗi ô 406 x 510 px, bằng ô thân, thứ tự Dir8:
  0 xuống, 1 chéo xuống-phải, 2 phải, 3 chéo lên-phải, 4 lên, 5 chéo lên-trái, 6 trái, 7 chéo xuống-trái.
- Hướng trái là hình vẽ riêng, KHÔNG lật hình hướng phải.
- Ô chỉ chứa: tóc, mặt, tai, phụ kiện trên đầu (kính Mechanic) và một đoạn cổ trần vẽ sẵn dưới cằm.
- Ô không chứa áo, cổ áo, khăn. Cổ áo là lớp `collar/` của thân, vẽ đè lên chân cổ.

## Điểm cổ (neck point)
- Điểm cổ = tâm ngang của mép TRÊN đoạn cổ vẽ sẵn:
  - hướng có mặt: mép trên cổ ngay dưới cằm;
  - hướng lưng: chỗ tóc gáy hết, cổ bắt đầu lộ ra.
- Đo bằng `neck_point()` trong tool: lấy vùng da thấp nhất, đi lên tới hàng nơi bề ngang da nở ra hơn 1,7 lần bề ngang cổ.
- Trong MỌI ô của MỌI kiểu tóc, điểm cổ nằm đúng tại **(203, 257)**, tức `ax = 203`, `ay = 257` (257 = hàng cằm của chuẩn V6.2).
- Thân của từng class ghi trong `body.json head[]` toạ độ `x, y` nơi điểm cổ phải nằm trên thân, cho từng (anim, dir, frame).
- Vì mọi kiểu tóc chung điểm cổ, một neo đầu dùng được cho mọi kiểu tóc. Nhờ vậy mọi class nam đổi được mọi kiểu tóc nam (phím H).

## Cỡ đầu
- Theo chuẩn V6.2 (`docs/sprite-rules.md`): B = cằm -> đế = 240 px, đế ở hàng 497.
  - Đỉnh khối tóc chính -> cằm ≈ 60 % B = 144 px.
  - Tâm mắt -> cằm ≈ 29 px.
  - Tròng mắt cao ≈ 24 px.
  - Mặt rộng ngang mắt ≈ 110 px (hướng xuống).
- Kiểu Warrior (0 Spiky, 1 Swept) lấy từ đầu Warrior đúng như vẽ trong game. Cỡ đã nướng sẵn vào ảnh:
  - `HEAD_GLOBAL` 0,93 (cân mặt);
  - × `HEAD_SCALE` {xuống: 0,94}.
- Kiểu của class khác: đầu cắt từ ảnh nguyên con đã duyệt của class đó, đặt vào ô bằng cùng phép ánh xạ với thân:
  - hình hướng có mặt: co sao cho cằm -> đế = 240;
  - hình hướng lưng: lấy cùng tỉ lệ với các hình có mặt trong cùng ảnh;
  - không co riêng đầu.
- Nếu đo ra mặt lệch quá 4 % so với Spiky (`Tools/measure-sprite-proportions.py`, `Tools/v6_face_measure.py`), co cả kiểu tóc quanh điểm cổ.
- Không scale khi chạy: `refW` = 1, `w` = 1.

## Màu xám để nhuộm
- Tóc và lông mày vẽ XÁM trung tính: viền xám đen, bóng sâu, vệt sáng trắng; không ánh vàng, cam, tím.
- Tool không ép về đúng 5 mã xám. HeroRecolor Ramp5 nhuộm theo độ sáng, mốc `baked_hair_dye.KNOTS`:
  0,12 line, 0,28 deep, 0,41 shadow, 0,65 base, 0,86 light.
- Phần xám nên trải đều các mốc này. Tham khảo đầu Warrior: lõi xám khoảng #555 – #9A9A9A, viền #252525, vệt sáng #E5E5E5.
- Mặt nạ `head-<n>-mask.png`:
  - cùng lưới với `head-<n>.png`;
  - kênh R = trọng số tóc + lông mày (0..255), tính bằng `female_baked_split.hair_weight(head_only=True)`;
  - kênh A = 255;
  - da, mắt, kính, dây buộc giữ màu, R = 0.
- Màu mặc định của class ghi ở `class.json hairRamp` dạng `"deep,shadow,base,light,line"`, đọc từ màu tóc của ảnh nguyên con đã duyệt.

## File
```
Assets/Resources/Sprites/heroes/heads/male-v62/
  head-0.png, head-0-mask.png   Spiky   (Warrior)
  head-1.png, head-1-mask.png   Swept   (Warrior)
  head-2.png, head-2-mask.png   Goggles (Mechanic, kính vẽ liền trong kiểu tóc)
  head-3.png, head-3-mask.png   Messy   (Archer: agent Archer làm, giao ảnh 8 ô + mask đúng quy ước này)
```
- Art gốc của mỗi class nằm ở `Assets/ArtLibrary/classes/<class>/trickster-v6/`:
  - `head/src/` (ảnh ChatGPT chỉ có đầu, tóc xám);
  - `headless/src/` (thân không đầu, không vũ khí, giữ đoạn cổ);
  - `guide/` (khuôn điều 11).
- Archer: các ảnh `head/src/v62-arch-head-*` và `headless/src/v62-arch-hl-*` đã có sẵn (agent Mechanic làm trong chat pham tan "Edit body layer"). Agent Archer dùng lại được hoặc vẽ lại.

## class.json hair[]
Mỗi class liệt kê đủ 4 kiểu, kiểu của chính class đứng đầu (style 0 = mặc định của class); H xoay vòng qua cả 4:
```json
"hair": [
  {"style": 0, "name": "Goggles", "sheet": "Sprites/heroes/heads/male-v62/head-2", "mask": "Sprites/heroes/heads/male-v62/head-2-mask",
   "cellW": 406, "cellH": 510, "ax": 203.0, "ay": 257.0, "refW": 1},
  {"style": 1, "name": "Spiky", ... "head-0" ...},
  {"style": 2, "name": "Swept", ... "head-1" ...},
  {"style": 3, "name": "Messy", ... "head-3" ...}
],
"hairRamp": "#...,#...,#...,#...,#...",
"face": [], "headgear": []
```
- `body.json head[]`: `{"anim", "dir", "f", "x", "y", "w": 1, "angle": 0}`, với (x, y) = điểm cổ trên thân của frame đó.
- Lớp `collar/<anim>.png` của thân: điểm áo của thân nằm dưới đoạn cổ của BẤT KỲ kiểu tóc nào khi đặt tại (x, y) đó, nở 2 px (`collar_cell` trong tool).
- Thứ tự vẽ: `HeroLayeredView.Ord`. Đầu (7-9) vẽ trên thân (2) và trên vũ khí; cổ áo (10) vẽ trên đầu.
