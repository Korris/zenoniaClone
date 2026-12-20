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

Dùng tài khoản Tan Pham (Plus), kiểm tra đúng tên tài khoản trước khi gửi. Tay đã huỷ gói Plus (người dùng báo 29/11/2026), nhưng khi Tan Pham hết lượt tạo ảnh thì chuyển sang Tay (Plus) (người dùng chốt 30/11/2026). Không dùng tài khoản "xaochai" hay "Tieu Duy Phuong".

**ĐỔI CHUẨN STYLE 16/12/2026 (người dùng: "tui ko muốn dùng tong-mau.png làm chuẩn màu nữa, tôi muốn style màu giống 2 game kia, thực ra 2 game đó là 1"): chuẩn style mới = 2 ảnh cùng một game `docs/reference/art-direction/world-style-reference/reference-game-beach-user.png` + `reference-game-library-user.png` (học màu, ánh sáng, nét mềm có chọn lọc, hoà nhập; không chép lưới pixel). Luật chi tiết: `docs/world-art-direction-rules.md`. Không gửi `tong-mau.png` / Color Bible Vivid cho ChatGPT nữa. Đoạn sau chỉ còn là lịch sử:** **Style chuẩn của game = ảnh `docs/reference/art-direction/beach-tone/beach-tone-reference-user.png` (bản sao `D:\tong-mau.png`) (người dùng chốt 12/12/2026: "game của tao phải y chang cái style đó", thiết kế lại cũng được):** Stylized Chibi Fantasy, hand-painted cel shading: viền ngoài rõ đậm, mảng sáng tối tách bạch, khối to tròn, màu tươi bão hòa có vùng tối sâu, ít chi tiết li ti; nền cát mềm, mọi vật trên nền sắc nét. Mọi prompt vẽ map / hero / quái / prop PHẢI gửi kèm ảnh này và yêu cầu giống y chang style đó; ChatGPT chấm "giống ảnh mẫu" ≥ 9 mới chốt. Tên chuẩn: **Vivid Chibi Fantasy — Hand-Painted Cel V1.0** + **Color Bible — Vivid Fantasy V1.0**, thay Soft Fantasy Hybrid (bảng màu, quy chuẩn viền/khối/tỉ lệ hero 2.3–2.5 đầu, kế hoạch làm lại: `docs/reference/art-direction/beach-tone/vivid-chibi-style-plan-chatgpt.txt`; phân tích: `tong-mau-style-check-chatgpt.txt`). Đoạn Hybrid / Beach V1.0 bên dưới chỉ còn là lịch sử. Màu nhận diện của hero (tóc, mắt, màu áo chính) theo đúng ảnh thiết kế của người dùng; Color Bible chỉ quyết cách đổ bóng, viền và màu môi trường (12/12: tóc Warrior bị kéo sang hồng, người dùng: "sao quả tóc màu hồng vậy", tóc đúng là trắng bạc). Mọi prompt vẽ gửi kèm `D:\tong-mau.png` + bảng `docs/reference/art-direction/vivid-chibi/color-bible-vivid-fantasy-v1.png` (hex, mẫu viền, cel shading, bóng) và ghi tên style; chat vẽ chính (pham tan) và checklist: `docs/reference/art-direction/vivid-chibi/chat-url.txt`, `style-checklist-pham-tan.txt`. Hero (người dùng chốt 12/12): thiết kế (trang phục, tóc, phụ kiện, vũ khí) giữ nguyên 100 % như hero của người dùng (`six-heroes-compare/new-six-heroes-user.png`, `hybrid-heroes-idle/`), chỉ tỉ lệ cơ thể + cỡ theo nhân vật trong `D:\tong-mau.png`, màu + nét theo Color Bible; không để ChatGPT thiết kế lại.

**Đồng bộ map và nhân vật (người dùng chốt 12/12/2026):** mọi prompt design / vẽ art mới (map, quái, hero, NPC, prop, VFX) PHẢI gửi kèm bảng màu chuẩn `docs/reference/art-direction/beach-tone/beach-8316ea64.png` (Color Bible Beach V1.0) và ghi rõ nét vẽ "Soft Fantasy Hybrid V1.0" (thiết kế mới, cách vẽ sprite cũ: viền màu theo vật liệu, rõ nét có kiểm soát), để map và nhân vật cùng một nét, không lặp lại chuyện map mềm còn hero sắc. Ảnh mẫu nét: `docs/reference/art-direction/beach-tone/beach-six-heroes-chatgpt.png`, `frost-hollow-new-tone-six-heroes-chatgpt.png`.

Tỉ lệ cơ thể chuẩn của mọi nhân vật là **chuẩn V6.2**, mục "Chuẩn tỉ lệ V6.2" trong `docs/sprite-rules.md` (chốt 01/12/2026 cùng ChatGPT, theo bộ Warrior + 3 nữ v6 đã chỉnh mặt).
- Đơn vị B = cằm → đế, bằng 240 px ô game. Nam và nữ dùng chung cỡ đầu, mặt và mắt; chỉ vai và eo khác.
- Dáng là "lùn lùn nhưng không mập": tay chân thon. Thiết kế tham khảo lineup v6 `docs/reference/character-trickster-style/lineup-v6-proportion-chatgpt.png`.
- Vẽ sprite mới phải gửi kèm khuôn `v6-direction-guide-template.png` và prompt `v6-direction-guide-prompt.txt`, rồi đo bằng `python Tools/measure-sprite-proportions.py`.
- Số V6 cũ (2,2 đầu, đầu 45,5 % H) tự mâu thuẫn, đã bỏ. Lineup-2 và v3/v4/v5 cũng đã bỏ. Không gửi sheet nhân vật cũ (ChatGPT hay chép thiết kế cũ). Chuẩn cũ (bóng xám Warrior `knight-proportion-silhouette-5dir.png`, sọ tới cằm 34,7 %) đã bỏ.

## Unity

Người dùng thường mở Unity trên chính project này:
- Không build hay chạy batch vào project đang mở; build từ bản sao (`Tools/build-from-copy.ps1`).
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
