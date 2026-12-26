# zenoniaClone

RPG 2D kiểu Zenonia: client Unity 6000.3.9f1 (branch `unity`), online qua zone server C# và `server-api` (node).

Trả lời người dùng bằng tiếng Việt.

## Luật mỹ thuật chung (đọc đầu tiên)

**Mọi việc vẽ, thiết kế, chấm map / hero / quái / NPC / prop / VFX / UI trong thế giới game: đọc `docs/world-art-direction-rules.md` trước. Gửi kèm file đó cho ChatGPT, câu đầu prompt là "Đọc và tuân thủ world-art-direction-rules.md trước khi làm". Ghi yêu cầu này trong brief agent** (người dùng chốt 16/12/2026). File gồm: style, nét sắc / mềm, tông màu, bóng và ánh sáng, hero Astral Kin, quái, mật độ map, ghép vào Unity, nghiệm thu ≥ 9. Khi mâu thuẫn với nguồn cũ, file đó thắng.

## Sprite và VFX

**Trước mọi việc về sprite nhân vật, vũ khí hay hiệu ứng, kể cả khi giao cho agent: đọc hết `docs/sprite-rules.md` rồi mới làm.** Khi giao agent, ghi rõ yêu cầu này trong brief.

**Hiệu ứng skill / đòn đánh KHÔNG làm bằng sprite nữa (người dùng chốt 20/11):** làm như RO Mobile / RO3: Particle System (tia lửa, khói bụi, luồng gió), Mesh Trail (vệt chém uốn theo đường kiếm), shader (Bloom, Distortion, Dissolve). Chi tiết đầu `docs/sprite-rules.md`.

**Làm hoặc sửa skill / hiệu ứng thì làm luôn âm thanh (ElevenLabs, `server-api/scripts/generate-sound-effects.mjs`), không đợi nhắc (người dùng chốt 19/12/2026, điều 8a `docs/sprite-rules.md`).** Ghi yêu cầu này trong brief agent.

- Mỗi lỗi sprite hoặc VFX mới phải ghi ngay vào mục "Sổ lỗi" của file đó, kèm nguyên nhân và cách sửa.
- Những lỗi đã gây mất thời gian nhất:
  - Vũ khí đè lên tay, sai hướng, đổi tay khi quay trái, đổi cỡ giữa lúc cầm và lúc đánh.
  - Art ChatGPT bị vẽ cứng ô caro hoặc quá trong suốt nên trông nhạt.
  - Thời gian trong `*Fx.cs` không khớp `SkillTable`.
  - Sprite ChatGPT vẽ lại bị to đầu so với idle: prompt phải gửi kèm idle cùng hướng và ghi cỡ đầu (điều 8 mục art ChatGPT).
  - Anim nhân vật mới chỉ có `body/bare` nên không đổi được kiểu tóc: phải có thêm `body/headless` và anchor đầu (mục "Hình mẫu nhân vật").
  - Các nhóm hướng ChatGPT vẽ trong ảnh riêng lệch tỉ lệ nhau (đầu to, cổ dài, vai cao, thân quay ngược, cầm nhầm tay). Phải làm theo điều 11 mục art ChatGPT của `docs/sprite-rules.md` (người dùng chốt 01/12):
    - Gửi khuôn đường mốc `v6-direction-guide-template.png` cùng prompt `v6-direction-guide-prompt.txt`.
    - Liệt kê hướng mặt và tay cầm của từng hình.
    - Đo bằng code sau mỗi ảnh; lệch quá 4 px thì vẽ lại riêng hình đó.
    - Đầu và thân tách lớp phải canh theo ảnh nguyên con đã duyệt, chân đặt trên đường chân.
  - Cổ dài, cổ lòi ra ngoài áo, đầu chúi tới khi ghép đầu rời (lỗi lặp lại nhiều nhất 01–02/12, người dùng nhắc nhiều lần). Mọi anim có đầu rời (idle, walk, attack, skill), trước khi báo xong:
    - Dựng dải ảnh phóng to vùng cằm, gáy, cổ áo: idle đã duyệt cạnh từng frame, đủ 8 hướng. Tự xem từng ô.
    - Cổ lộ ra và vị trí ngang của đầu phải bằng idle cùng hướng, lệch tối đa 2 px.
    - Số đo bằng máy (`neck_len`) đã từng báo "lệch 0" trong khi cổ vẫn dài, nên không thay được việc nhìn.
- Sửa xong phải tự xem ảnh: ghép đúng cách game vẽ (sheet `body/bare/` + overlay), xem từng frame. Báo cáo "xong" của agent hay chỉ số không đủ. Chỉ nói đã sửa khi đã thấy, và nói rõ phần chưa xem trong game.

## Map

**Trước mọi việc tạo hoặc sửa map, kể cả khi giao agent: đọc hết `docs/map-design-rules.md`.** Ghi rõ yêu cầu này trong brief.

- Đường, cầu, cầu thang, bãi quái phải trống; trang trí đặt ở ven đường, chân vách, góc map. Đồ nhỏ đi xuyên qua được.
- Rà từng cầu thang trên ảnh tô ô chặn: script phân loại màu hay chặn nhầm bậc đá.
- Map mới (người dùng chốt 15/12/2026, điều 36 của file đó): ChatGPT vẽ map đầy đủ có đồ vật + quái (dùng sprite đang có), người dùng duyệt -> vẽ lại y chang không đồ vật / quái -> từ đó mới chia mảnh nền + đặt sprite đúng chỗ. Map trong game phải y chang concept. Map là thế giới sống: sông chảy, kẹo trôi, cây / bụi / cây kẹo lung lay như Sunshore.

## UI

**Trước mọi việc làm hoặc sửa UI (HUD, túi đồ, menu, nút), kể cả khi giao agent: đọc hết `docs/ui-layout-rules.md`.** Ghi rõ yêu cầu này trong brief.

- Nút, tab, pill bố cục như HTML/CSS: padding đủ, gap icon-chữ, căn giữa dọc, bo góc đều. Chụp trong game so với mockup trước khi báo xong.
- Icon, khung, nút, nền, ảnh trên card, ngọc, badge: nhờ ChatGPT vẽ hoặc cắt từ mockup ra PNG nền trong suốt rồi dùng. KHÔNG tự vẽ bằng code / script / shape (người dùng chốt 23/11: tự vẽ xấu).

## Asset để đúng chỗ, không thả lung tung

Asset của class nào nằm trong folder class đó (warrior, wizard, mechanic, assassin, cleric):

```
Assets/Resources/Sprites/classes/<class>/
  body/        armed, bare, hand (sheet nhân vật)
  weapons/     sword, shield, staff, gun, dagger
  companion/   art, float (robot, spirit)
  fx/          <tên-skill>, combat, attack (hình hiệu ứng)
  skills/      <skill>/ (frame và icon của skill)
  skill-icons/ <index>.png
Assets/Resources/Data/classes/<class>/   held-*.json, vfx-attack*.json, skills/<skill>.json
Assets/ArtLibrary/classes/<class>/       ảnh gốc: anim, frames, overlays, skill-vfx, vfx, skill-icons-src
```

- Dùng chung mới để ngoài `classes/`: `Sprites/{monsters,village,tiles,ui,icons,fx}`, `Data/dev-start.json`.
- Âm thanh: `Assets/Resources/Audio/sfx/<class>`, `Audio/sfx/skills/<class>`.
- Ảnh tham khảo: `docs/reference/`, đặt tên có nghĩa. Không để ảnh ở thư mục gốc repo.
- `Resources.Load` dùng đường dẫn chuỗi: chuyển file phải sửa cả code và `Tools/`, và chuyển kèm `.meta` bằng `git mv`.

## Art trên ChatGPT

**Chuẩn mỹ thuật duy nhất từ 24/12/2026 (người dùng: "xoá sạch các rule trong repo và sẽ lấy R4 làm quy chuẩn"): `docs/world-art-direction-rules.md` = ASTERIA Cozy Storybook V4.0, mẫu Mechanic V4 R4 (`docs/reference/art-direction/r4-master/`).** Mọi chuẩn cũ (Vivid Chibi / `tong-mau.png`, Soft Fantasy Hybrid, RO Soft Adventure, 2 ảnh game tham chiếu, chuẩn tỉ lệ V6.2) đã bỏ, chỉ còn trong git.

- Tài khoản ChatGPT: chỉ dùng **pham tan** (Chrome Browser 5), hỏi / vẽ / chấm một bên, không gửi thêm tài khoản khác (người dùng 24/12/2026). Không dùng "xaochai", "Tieu Duy Phuong".
- Prompt vẽ: gửi kèm R4 master + sheet R5 (`r4-master/mechanic-r5-stride-master.png`, chuẩn độ dày / đậm viền từ 24/12 tối) + ảnh thiết kế gốc của asset (cắt từ game nếu nhân vật ghép lớp), theo prompt mẫu mục 10 của file luật.
- Hero giữ 100 % thiết kế đã duyệt (đồ, tóc, phụ kiện, vũ khí, màu nhận diện); chỉ đổi cách vẽ theo R4.

## Unity

Người dùng thường mở Unity trên chính project này:
- **Unity KHÔNG mở (không có process `Unity`): build thẳng từ repo `D:\zenoniaClone`** (`Unity.exe -batchmode -quit -projectPath D:\zenoniaClone -executeMethod ZenoniaProto.EditorTools.PlayerBuildScript.BuildWindows -buildOut D:\zbuilds\zenonia\Zenonia.exe -logFile D:\zbuilds\zenonia\build.log`), không chép qua ổ E (người dùng chốt 21/12/2026: "sao mày ko build đè vào repo này luôn"). Chỉ khi Unity ĐANG mở project mới build từ bản sao (`Tools/build-from-copy.ps1`, không chạy batch vào project đang mở).
- **Build PC luôn ĐÈ vào một chỗ cố định `D:\zbuilds\zenonia\Zenonia.exe`** (`-OutExe D:\zbuilds\zenonia\Zenonia.exe`), không tạo thư mục build mới mỗi lần (người dùng chốt 19/12/2026: "build đè vào bản cũ đi"; ổ E đã đầy vì các bản build riêng). Bản sao project: `E:\zu-unity`.
- Unity có thể biên dịch giữa hai lần lưu file nên báo lỗi thoáng qua: đọc lần biên dịch mới nhất trong `%LOCALAPPDATA%\Unity\Editor\Editor.log`.
- Người dùng có thể tự đổi file trong lúc test, như `dev-start.json`; đừng tự đổi lại khi chưa hỏi.

## Kiểm tra

```
dotnet test Tests/dotnet/ZenoniaSkills.Tests
dotnet test Tests/dotnet/ZenoniaNet.Tests
```

Các test này không chạy phần hình ảnh. Bảng skill dùng chung với server: đổi số liệu skill thì phải build lại server.

## Trước khi phát hành

`Assets/Resources/Data/dev-start.json` đang bật cheat để test (`noCooldowns`, `noMpCost`, level, vàng). Phím F10 (`DevBuffKey`) là phím test tạm.

## Tiếp tục việc cũ

Người dùng hay đổi máy: lịch sử, việc dở và nội dung đang bàn phải ghi vào file trong git (`docs/pending-tasks.md`), không ghi vào memory.

`docs/pending-tasks.md` ghi việc đang dở và chat ChatGPT của từng việc: đọc trước. `docs/session-handoff.md` ghi việc dở, nhưng có thể đã cũ: đối chiếu với `git log` trước khi làm theo.
