# Dựng lại bản sao build `D:/temp/zu-copy` (05/12/2026)

## Vấn đề khi chạy lại tool theo lịch sử

- Repo chỉ có skin `trickster-baked` cũ: idle snapshot 03/12 23:24, thiết kế V6 trước V6.2, khác bản cuối tới 300k px mỗi sheet. Không có walk, attack, đầu `female-v6`, `male-v62`.
- Chuỗi cài 01–04/12 rất dài: build-warrior-v6-layered-skin → build-male-v62-skins → build-archer-v62-skin → build-male-v62-eyes → build-male-v62-anims (walk/attack, v62/v64) → male-v64-walk-grips; build-female-baked-skins heads/write → female_v62_motion install (walk v62 → v63 → v64/v65) → female-staff-carry-pose → unity-branch-hold-pose (đọc backup class.json tạo ở lần chạy đầu 03/12 15:00) → warrior installwalk (3D template) → warrior-walk-left-shield-front → warrior-attack-3dpose-install (ghi grip vào cả backup) → hold-pose lại.
- Có nhiều bước sửa tay chỉ làm trong bản sao, không có lệnh:
  - thay hàng d0 / d2 của `idle.png` Wizard / Cleric (03/12 11:00–14:00);
  - sửa thẳng `body.json` Warrior d4 (nay đã có `V64_DY` trong code);
  - các lần cài thử rồi cài đè.
- Không có ghi chép Wizard walk V6.5 (`walk-v65`, trái/phải).
- Thư mục `zu-unity-style-backup` (base của hold-pose) đã mất.
- `Library` cũng mất hết, chỉ còn `PlayerDataCache`, nên dù sao cũng phải import lại toàn bộ.

## Cách đã làm: lấy lại trạng thái cuối từ exe

- Hai exe build từ bản sao đều còn:
  - `E:/builds/aurelith-fix` (04/12 22:40);
  - `C:/temp/builds/hud-fix` (05/12 00:23, 2 phút trước sự cố).
- Texture hero trong exe là RGBA32 không nén. Dùng UnityPy (venv scratchpad) đọc `ResourceManager` + `resources.assets`, trích:
  - mọi `Sprites/classes/*/{body,weapons}/trickster-baked/**`;
  - `Sprites/heroes/heads/**`;
  - 12 `Data/classes/*/test-skins/trickster-baked/{body,class}.json`.
- Kiểm cách trích không mất dữ liệu: 60+ file không đổi so với repo (kiếm, khiên, đầu v1, bow / cannon) giống từng pixel.
- Hai exe giống nhau từng byte trên toàn bộ 205 file skin, nên đó là trạng thái người dùng xem lần cuối.
- Mọi file JSON khác trong exe (dev-start, hair-styles, hero-layered, held-*) giống repo, nên không có gì khác bị mất.
- Danh sách file trong `build.log` của aurelith-fix có tên đúng hoa thường. Bản cuối có đúng các file đó; chỉ `cleric/weapons/trickster-baked/staff-front.png` của repo không có trong bản cuối nên đã xoá khỏi bản sao.

## Các bước

1. `robocopy D:\zenoniaClone D:\temp\zu-copy /E`, trừ Library, Temp, Logs, Build, .git, node_modules, server-api, Prototypes, deploy, DefaultCompany, docs, plans, Tests, .claude.
2. `overlay_ref.py ref-0512-hud-fix manifest.txt D:/temp/zu-copy`: chép 205 file, rồi kiểm lại bản sao bằng reference: 0 khác biệt.
3. Đồng bộ lại `Assets/Scripts` (/MIR) và `Sprites/ui` sau khi agent HUD sửa xong.
4. Import setting texture do `Assets/Editor/ResourceTextureImportSettings.cs` ép (RGBA, 4096, mip), nên không cần `.meta`.
5. Proof: `docs/reference/rebuild-0512/`. Proof attack Warrior giống từng pixel `3d-to-2d-trial/attack/attack-installed-game-8dir.png`.

Bản trích reference: `D:/temp/builds/ref-0512-hud-fix/`, `D:/temp/builds/ref-0412-aurelith-fix/` (+ `manifest.txt`, `text/`).

## Chưa dựng lại được

- `D:/temp/zu-unity-style-backup/<class>/class.json` (base của `unity-branch-hold-pose.py` và `warrior-attack-3dpose-install.py`) cùng các backup `pre-*`. Lần chạy hold-pose tới sẽ tạo backup từ class.json hiện tại, vốn đã có hold:
  - simple_hold gần như không đổi kết quả khi chạy lại;
  - staff_hold dò lại nắm tay.
  - Phải kiểm proof sau lần chạy đó.
- Cache tool (`male-v62-anims-cache*.pkl`, `warrior-v6-layered-cache.pkl`, ...) tự dựng lại ở lần chạy đầu.
