# Luật mỹ thuật: ASTERIA — Cozy Storybook V4.0 (Hand-Painted Soft Cel)

Chốt 24/12/2026. Người dùng: "xoá sạch các rule trong repo và sẽ lấy R4 làm quy chuẩn để generate ra các nhân vật kia".
Mọi luật mỹ thuật cũ (Vivid Chibi, Soft Fantasy Hybrid, RO Soft Adventure, Asteria V3, chuẩn tỉ lệ V6.2, `tong-mau.png`, 2 ảnh game tham chiếu 16/12) **đã bỏ**, còn trong git nếu cần xem lại.

- **Hai chuẩn bổ trợ của cùng style V4.0** (không phải hai style):
  - **Chuẩn chất vẽ = Mechanic V4 R4:** màu, shading, tỉ lệ, hình khối, mật độ chi tiết. `docs/reference/art-direction/r4-master/mechanic-v4-r4-master.png` (nền magenta), trong game `r4-master/mechanic-v4-r4-ingame.png`. Test mù: R4 9,38 vs Mechanic cũ 8,90.
  - **Chuẩn viền = Mechanic V4 R5** (24/12/2026 tối): độ dày, độ đậm, màu viền ngoài, phân cấp nét, độ đọc rõ trong game. Sheet `r4-master/mechanic-r5-stride-master.png` (idle + đi 3 hướng), trong game `r4-master/mechanic-r5-ingame.png`, so phóng to `r4-master/mechanic-idle-r4-vs-r5.png`.
    - R5 = R4 vẽ lại chỉ đổi viền. "Dày hơn chút, đậm hơn 5–8 %" là yêu cầu lúc vẽ R5, không phải số đo; thực tế tai và đuôi đậm hơn mức đó.
    - Test mù pham tan (chụp trong game cùng một lần chạy): R5 9,5 vs R4 9,1; R5 9,3 vs bản gốc 8,6. Ảnh: `astral-kin-style-bible/mechanic-r4-sheets/r5shots/`, `.../r5-vs-old/`.
  - Mâu thuẫn về viền: R5 thắng. Mâu thuẫn khác: R4 thắng. Kết quả nghiệm thu trong game quyết định cuối cùng.
- **Nguyên văn ChatGPT** (pham tan): chuẩn R4 `r4-master/r4-standard-chatgpt.txt` (chat https://chatgpt.com/c/6b2c659a-46f0-83ec-ba25-005fb34dd270); duyệt luật viền R5 `r4-master/r5-outline-rules-review-chatgpt.txt` (chat https://chatgpt.com/c/6b2d28f6-d0e8-83ec-aae0-33cee4b11f97). File này là bản rút gọn để làm việc. Khi mâu thuẫn với nguồn cũ, file này thắng.
- Số liệu dưới đây là khoảng ước lượng từ ảnh raster hoặc quy định sản xuất, không phải số đo từ layer gốc.
- **Câu đầu mọi prompt vẽ:** "Đọc và tuân thủ world-art-direction-rules.md trước khi làm", gửi kèm file này + R4 master + R5 sheet + ảnh thiết kế gốc của asset.
- **Tài khoản:** chỉ dùng pham tan, không gửi 2 bên (người dùng 24/12).

## 1. Bản chất style

Anime chibi + minh hoạ truyện cổ tích + đổ bóng cel mềm vẽ tay. Không phải bỏ viền, không giảm chi tiết, không pastel hoá. Năm yếu tố phải cân bằng:
1. Hình khối tròn, dễ thương, có cá tính.
2. Viền màu mềm, đổi theo vật liệu và ánh sáng.
3. Mảng bóng có chiều sâu nhưng không gắt.
4. Trang phục fantasy nhiều chi tiết nhưng có tổ chức.
5. Màu ấm dễ chịu, vẫn phân biệt rõ từng vật liệu.

Không đánh đổi độ đọc rõ trong combat để lấy cảm giác cozy.
Triết lý: cozy nhưng không nhạt, mềm nhưng không mờ, chi tiết nhưng không rối, có viền nhưng không cứng, dễ thương nhưng vẫn chất RPG fantasy.

## 2. Tỉ lệ hero (Chibi Anatomy)

H = đỉnh tóc tới cằm, không tính tai / sừng. Tổng chiều cao **2,5–2,7 H** (R4 ~2,6).

| Phần | Quy định |
|---|---|
| Thân (cằm -> đũng) | 0,85–0,95 H |
| Chân (đũng -> đế) | 0,65–0,75 H |
| Đầu rộng gồm tóc | 1,45–1,60 H |
| Vai giải phẫu (không tính áo choàng, giáp vai, tay áo phồng) | 0,75–0,85 H |
| Mắt rộng / cao | 0,20–0,25 H / 0,18–0,23 H |
| Tâm mắt từ đỉnh tóc | 70–77 % H |
| Khoảng giữa hai mắt | 0,10–0,15 H |

- Mặt: mắt anime lớn, sáng, có chiều sâu (không mắt tròn đen); mũi rất nhỏ; miệng nhỏ, không viền môi; má đầy, cằm tròn.
- Biểu cảm theo class (Warrior nghiêm, Assassin lạnh, Cleric dịu, Mechanic vui), không ép chung một khuôn mặt.
- Tai, sừng, đuôi là đặc điểm loài, không tính vào chiều cao chuẩn.
- Tay chân hơi lớn kiểu chibi. Vũ khí được phóng đại để đọc rõ.
- Trông như sinh vật sống, không như búp bê nhựa hay 3D render.

## 3. Viền: Soft Colored Contour — R5 Standard

ChatGPT duyệt 24/12/2026 tối (nguyên văn `r4-master/r5-outline-rules-review-chatgpt.txt`).

### 3.1 Nguyên tắc
- Có viền, chọn lọc, màu theo vật liệu. Độ dày và độ đậm đổi theo ánh sáng, hình khối và độ quan trọng của silhouette.
- Không quay lại viền đen / tối đều của style cũ, cũng không quay lại viền quá nhạt của R4 ở các chỗ silhouette quan trọng.
- Viền giúp nhân vật nổi vừa đủ trên map, không như sticker dán lên.
- Hero nổi nhờ silhouette, mặt, màu và thiết kế, không nhờ viền thật đậm.
- Số liệu mâu thuẫn với hình: theo hình R5 và kết quả trong game.

### 3.2 Độ dày
H_sprite = chiều cao nhân vật idle-down, từ điểm cao nhất của tai / tóc / sừng tới đế giày. Không tính nền, khoảng trống ô, vũ khí nhô lên, bóng đất. Khác H giải phẫu ở mục 2.

Sheet R5 tham chiếu: 1254 × 1254 px, lưới 3 × 3, idle cao ~380 px.

| Vị trí | R5 master H380 | Quy đổi H1100 | Gameplay H200 (hero ~200 px ở 1080p) |
|---|---|---|---|
| Viền ngoài vùng khuất sáng | 3–5 px | 9–14 px | 1,6–2,6 px |
| Viền ngoài thường | 2–4 px | 6–12 px | 1,1–2,1 px |
| Viền ngoài vùng nhận sáng | 1,5–3 px | 4–9 px | 0,8–1,6 px |
| Nét phân chia vật liệu | 1–3 px | 3–9 px | 0,5–1,6 px |
| Nét chi tiết bên trong | 0,5–1,5 px | 1,5–4,5 px | 0,3–0,8 px |
| Lost edge | 0–0,5 px | 0–1 px | gần như mất |

- Quy đổi: độ dày mới = độ dày R5 × H_sprite mới / 380.
- Đo vuông góc với đường viền. Không tính anti-alias hay bóng tạo khối vào độ dày.
- Không lấy cỡ canvas / ô làm chiều cao nhân vật. Độ phân giải màn hình không tự quyết định độ dày: xét chiều cao nhân vật thật sau zoom camera.
- Khoảng số là định hướng, không ép mọi đoạn viền cùng một số px.

### 3.3 Phân cấp nét
1. **Outer contour:** silhouette ngoài, rõ nhất, giữ nhận diện khi thu nhỏ.
2. **Structural contour:** chia vật liệu, lớp áo, chỗ chồng khối; nhẹ hơn silhouette.
3. **Detail line:** đường may, hoa văn, nếp nhỏ, lọn tóc; mảnh và mềm nhất.

Không dùng độ dày / độ đậm của outer contour cho chi tiết bên trong. Viền ngoài nặng hơn nét trong, nhưng không thành một vòng tối đều quanh sprite.

### 3.4 Viền theo bộ phận

| Bộ phận | Quy định |
|---|---|
| Tai / sừng | Silhouette liên tục, rõ cả trên nền sáng. Đỉnh tai được sáng hơn nhưng không xoá viền. |
| Tóc | Viền ngoài rõ, giữ lọn lớn. Nét chia lọn bên trong nhẹ hơn rõ rệt. |
| Mặt / má | Viền mềm, sáng hơn tóc và áo. Không viền tối cứng quanh mặt. |
| Đuôi / lông | Giữ khối bông mềm, viền có biến thiên, không mất silhouette trên cát / tuyết. |
| Áo / áo choàng | Viền theo lớp vật liệu và nếp lớn; không viền đậm từng hoa văn. |
| Găng / tay | Rõ hình bàn tay và chỗ cầm vũ khí. |
| Giày / đế | Rõ silhouette và mặt dưới để đọc dáng bước, phân biệt hai chân. |
| Vũ khí | Viền ngoài đủ rõ để nhận hình; phân biệt cạnh kim loại bắt sáng với vùng khuất. |
| Mắt / biểu cảm | Giữ nét cần cho biểu cảm anime; không dùng độ dày outer contour cho nét mặt. |

- R5 là chuẩn mặc định và cũng là giới hạn trên về sức nặng viền hero. Không làm R6 để thử viền toàn thân.
- Một chỗ vẫn chìm trong game: được thử đậm cục bộ 3–5 % ở tai / tóc / đuôi / giày, rồi so A/B trong game. Không mặc định cộng 3–5 % cho mọi sprite, không tăng toàn thân để chữa một chỗ.

### 3.5 Màu viền theo vật liệu
Viền cùng họ màu vật liệu, hoặc nghiêng về nâu ấm / nâu đỏ / tím mận ấm ở vùng khuất. Màu viền ngoài khác màu nét bên trong.

| Vật liệu | Outer contour | Structural / detail line |
|---|---|---|
| Tóc hồng | #813B3C – #A65360 | #A36B79 – #B76F82 |
| Da / tai | #985052 – #B66F68 | #B08070 |
| Da thuộc | #633A32 – #805640 | #805640 – #965D45 |
| Kim loại vàng | #79502F – #946239 | #A47A43 |
| Vải xanh | #414B70 – #505D91 | #657BAA |
| Vải tím | #51364F – #62436F | #796173 |
| Vải xanh rêu | #414D3A – #52634C | #697D5C |
| Lông kem / trắng | #99545A – #AD7778 | #BC8F80 |
| Thép bạc | #4E596F – #68738C | #8792A4 |
| Khe khuất sâu | #50333A – #59404D | theo vật liệu |

- Mã màu là palette hướng dẫn, không phải bảng bắt buộc hay trích chính xác từ R5.
- Màu khác (tóc xanh Warrior, tóc tím Battlemage...) dùng viền cùng họ màu vật liệu đó. Không áp màu nâu đỏ của Mechanic cho mọi class.
- Vùng nhận sáng: viền sáng hơn, mảnh hơn, vẫn đọc được silhouette. Vùng khuất: tối hơn, có thể dày hơn.
- Không đen thuần #000000; không một màu viền cho cả nhân vật; không viền kép, viền phát sáng, halo, stroke hậu kỳ đều quanh sprite.

### 3.6 Lost edge (chọn lọc)
- **Được:** mép má sát tóc sáng; lọn tóc bên trong vùng nhận sáng; mép vải sáng, cạnh kim loại bắt sáng; chỗ hai vật liệu đủ tương phản màu; đoạn rất ngắn của lông nhận sáng nếu silhouette vẫn đọc tốt.
- **Không được mất viền ở:** silhouette chính của tai, sừng, tóc; đuôi bông trên nền sáng (cát, tuyết); đế giày và chỗ đọc dáng chân; silhouette vũ khí; tay cầm vũ khí và chỗ chồng khối quan trọng.
- Giữ rõ: dưới tóc, dưới cằm, nếp áo lớn, găng, đế giày, mặt dưới vũ khí, lớp vật liệu chồng nhau.
- Lost edge không có chỉ tiêu số lượng. Không cố tạo nếu làm giảm độ đọc rõ.

### 3.7 Viền trong cả thế giới
Camera gameplay hiện hành, hero cao ~200 px ở 1080p:

| Loại | Viền ngoài thường |
|---|---|
| Hero | 1,1–2,1 px |
| NPC | 0,9–1,8 px |
| Quái thường | 0,8–1,6 px |
| Elite / boss | 1,2–2,5 px |
| Pet | 0,6–1,3 px |
| Mount | 0,9–2,0 px |
| Prop tương tác | 0,6–1,3 px |
| Cây, bụi, đá | 0,3–1,2 px |
| Cát, cỏ nền, nước | không viền cứng |

Khoảng số là định hướng theo camera và vai trò, không phải giới hạn tuyệt đối.

- Hero dễ nhận và nặng thị giác hơn quái thường khi đứng cạnh nhau.
- Quái thường cùng chất viền với hero, ít nét trong hơn; không bắt buộc mảnh hơn hero theo px.
- Elite / boss được viền bằng hoặc mạnh hơn hero.
- NPC, pet, mount rõ silhouette nhưng không tranh với hero. Prop / môi trường viền nhẹ hơn hoặc hoà vào khối màu.
- **Quái KHÔNG bỏ viền**, không giảm viền hàng loạt theo tỉ lệ cố định. Chỉ sửa đoạn quá tối / dày / đều / lệch chất vẽ khi so cạnh hero R5 trong game. Chi tiết quái Sunshore: `docs/reference/art-direction/astral-kin-style-bible/v4-cozy-five/outline-hero-vs-monster-chatgpt.txt`.

### 3.8 Đồng nhất giữa các frame
- Cùng nhân vật, cùng vật liệu: cùng họ màu viền ở mọi frame, mọi hướng, mọi anim (idle, walk, attack, cast).
- Viền không dày / mỏng bất thường khi đổi tư thế; biến thiên chỉ do ánh sáng, góc, khối, chồng lớp.
- Không làm nét trong tối hơn chỉ vì đang đánh.
- Khi chạy anim: không nhấp nháy viền, nhảy màu, đổi sức nặng silhouette giữa các frame.
- Tách nền xong: anti-alias sạch, không sót magenta, không mất đoạn viền mảnh.

### 3.9 Nghiệm thu viền
Xem cả master phóng to và ảnh trong game; trên nền sáng, trung gian, tối, nhiều chi tiết; đứng cạnh quái, NPC, prop.
- Silhouette rõ: tai, tóc, vũ khí, dáng chân.
- Viền mềm, có màu, không đen, không đều.
- Mặt vẫn sáng, thân thiện, không bị nét tối lấn.
- Chi tiết trong không nhiễu khi thu nhỏ. Không như sticker.
- Hero và quái cùng ngôn ngữ. Không nhấp nháy viền khi chạy anim.
- Chất viền tương đương R5 trong game. Soft Colored Contour ≥ 9/10.
- Kết quả trong game quyết định: không chỉnh viền chỉ để đạt số px nếu hình đã đạt R5.

## 4. Màu: Warm Storybook Palette

Ramp mỗi vật liệu theo thứ tự highlight -> sáng -> trung gian -> bóng -> bóng sâu / nét phân chia vật liệu. Màu outer contour không mặc định lấy màu cuối ramp: theo mục 3.5 (R5), nếu không viền tóc hồng sẽ nhạt như R4.

| Vật liệu | Ramp |
|---|---|
| Da | #FFF0D7 #FFD9B8 #EFB095 #C98378 #B08070 |
| Tóc hồng (Mechanic) | #FBE0D1 #F1B2AE #DF9299 #B76F82 #A36B79 |
| Kim loại vàng | #FFF0BD #F6CB70 #DFA34B #B87835 #A47A43 |
| Da thuộc | #E0A67D #B87D58 #965D45 #704638 #50333A |
| Vải xanh | #B4C4E1 #859AC8 #657BAA #505D91 #39456C |
| Vải kem | #FFF3DD #F4DCC1 #DDB49B #B88E80 #987168 |
| Vải tối / quần | #A48B9B #796173 #624B60 #4E3A4D #3F303E |
| Kính / pha lê xanh | #E8F6FF #B3DDF5 #80B7E0 #5489BB #41638E |
| Lông trắng / đuôi | #FFF0DE #F9D9CB #EAB6B3 #CE919D #BC8F80 |

- **Màu nhận diện class** (là hướng màu, không đổi màu thiết kế gốc của class):
  - Warrior: xanh hoàng gia, kem, vàng cổ.
  - Battlemage: violet, tím mận, vàng.
  - Archer: cam cáo, xanh olive, nâu.
  - Cleric: kem hồng, xanh rêu, vàng mật ong.
  - Mechanic: hồng đào, xanh bụi, đồng vàng.
- **Nhiệt độ màu:** ánh sáng kem ấm / vàng nhạt / hồng đào nhẹ (~4500–5500 K cảm nhận).
  - Midtone giữ màu vật liệu.
  - Bóng nâu hồng, tím xám hoặc xanh lạnh nhẹ tuỳ vật liệu.
  - Highlight trắng kem, không trắng tinh. Pha lê / kính được gần trắng.
- **Không phủ cam / vàng / hồng lên toàn sprite.** Màu lạnh phải giữ bản sắc trong môi trường ấm.

## 5. Đổ bóng: Hand-Painted Soft Cel

| Tầng | Vai trò | Diện tích (định hướng) |
|---|---|---|
| Base / light | màu chính vật liệu | 50–65 % |
| Form shadow | tạo khối | 20–30 % |
| Deep shadow | khe sâu, vùng bị che | 8–15 % |
| Highlight | nhấn sáng, chất liệu | 3–8 % |

- Ranh giới bóng: ~70 % rõ khối, ~30 % chuyển mềm có chọn lọc. Không Gaussian blur toàn sprite, không airbrush làm mất cấu trúc.
- Nguồn sáng: trên, hơi lệch trái người nhìn. Đổi hướng nhân vật thì không lật ánh sáng theo sprite.
- **Bắt buộc có chiều sâu bóng:** dưới tóc và cằm, dưới khăn / cổ áo, giữa các lớp áo, dưới dây đai / túi / khoá, trong áo choàng, giữa hai chân, mặt dưới vũ khí.
- **Cách vẽ từng vật liệu:**
  - Da mềm, ít bóng sâu.
  - Tóc chia lọn lớn, highlight theo lọn.
  - Lông thành mảng bông tròn.
  - Vải bóng rộng, ít phản quang.
  - Da thuộc bóng ấm, highlight nhỏ theo cạnh.
  - Kim loại tương phản hơn vải, cạnh bắt sáng rõ, không bóng như chrome hay nhựa.
  - Kính / pha lê có lõi màu trong.
  - Gỗ / đá là mảng vẽ tay, ít nhiễu.

## 6. Mật độ chi tiết: Controlled Fantasy Detail

- **Chú ý thị giác:** đầu / tóc / mặt / tai 40 %, thân / áo / phụ kiện 30 %, vũ khí 20 %, chân / giày 10 %.
- **Ba cấp chi tiết:**
  - Cấp 1 (silhouette, tai, tóc, áo choàng, vũ khí): nhận ra ngay khi thu nhỏ.
  - Cấp 2 (khăn, dây đai, túi, giáp, kính, khoá, hoa văn lớn): đọc được ở cỡ gameplay.
  - Cấp 3 (đường may, vân kim loại, nếp nhỏ): chỉ cần đẹp khi phóng to, không gây nhiễu khi thu nhỏ.
- Không tự thêm phụ kiện. Giữ nguyên thiết kế class đã duyệt.
- Quái / pet / prop được đơn giản hơn hero, nhưng cùng ngôn ngữ: màu và khối R4, viền R5.

## 7. CẤM

- Viền đen bao quanh, viền dày đều mọi chỗ, bỏ hết viền.
- Cel anime quá sắc; airbrush quá mờ; dùng AI blur để giả mềm.
- 3D render, bóng nhựa, highlight trắng gắt khắp nơi.
- Neon trên vật liệu thường (VFX phép được dùng có kiểm soát).
- Tăng saturation toàn thân; phủ vàng / hồng cam toàn thân.
- Chi tiết li ti dày đặc.
- Tự đổi trang phục, vũ khí, khuôn mặt giữa các frame; đổi cỡ đầu khi chuyển động.
- Vẽ bóng đất vào sprite (game có hệ bóng riêng).

## 8. Sprite sheet

- **Master trước:** mỗi nhân vật phải có idle quay xuống được duyệt trước khi làm anim.
  - Master khoá thiết kế mặt, tóc, tai, đuôi, đồ, vũ khí, tỉ lệ, màu, chất vẽ.
  - R4 là chuẩn chất vẽ chung, R5 là chuẩn viền chung. Idle master của từng class là chuẩn hình học của class đó.
- **Nhiều khung:** ô bằng nhau tuyệt đối trong một sheet.
  - Cỡ đầu và tỉ lệ thân lệch tối đa ±2 % cùng hướng.
  - Đường chân idle cố định (lệch ≤ 1 px), pivot cố định.
  - Lề quanh sprite ≥ 5–8 % ô.
  - Jump / dash / attack nhấc chân thì chân được đổi chỗ, nhưng pivot và cỡ thân giữ nguyên.
- **Góc quay 4 hướng (ChatGPT chốt 24/12/2026, `astral-kin-style-bible/warrior-r5/idle4/side-idle-angle-verdict-chatgpt.txt`):** xuống 0° chính diện, trái 90° và phải 270° nhìn nghiêng hẳn (profile), lên 180° sau lưng. Idle, đi và đánh dùng cùng góc (lệch thị giác ≤ 5°); đòn đánh được vặn thân nhưng trở về đúng góc idle. KHÔNG dùng góc 3/4 cho idle ngang: dừng đi là nhân vật tự xoay người về camera. Góc 3/4 chỉ dùng cho màn chọn nhân vật / chân dung / quảng bá.
- **Nhiều hướng:** phát triển từ idle down, giữ thể tích đầu.
  - Đúng tay cầm vũ khí.
  - Không mirror nhân vật bất đối xứng; không đổi ngôi tóc / túi / kẹp sang bên kia.
  - Hướng lưng không thấy mắt.
  - Cùng màu, chất liệu, hướng sáng ở mọi hướng.
- **Nền:**
  - Magenta #FF00FF tuyệt đối, không gradient / noise / glow / bóng đất / chữ / lưới.
  - PNG lossless.
  - Tách nền xong: vùng đặc đục 100 %, mép giữ anti-alias, không viền hồng bám.
  - Màu tím / hồng trong viền nhân vật (vd pha lê) không được bị tách theo nền: dùng cách tách nền của `Tools/build-astral-v4-idle-test.py` (chỉ tách vùng magenta có nền nguyên chất).
- **Vẽ lại sheet đang chạy trong game:**
  - Gửi kèm sheet cũ, yêu cầu giữ y nguyên lưới, vị trí và cỡ từng dáng, chỉ đổi cách vẽ.
  - Sau đó canh lại từng ô theo chân và chiều cao của sheet cũ, vì code dùng toạ độ cố định.
- **Mẫu cho ChatGPT phải là hình đang thấy trong game:** gửi ảnh cắt từ game nếu nhân vật ghép nhiều lớp (vd kiếm Warrior là lớp riêng; bài học 24/12: ref thiếu kiếm, ChatGPT tự chế kiếm trơn).

## 9. Nghiệm thu

Chấm cả ảnh master phóng to lẫn ảnh chụp thật trong game 1920 × 1080. Kết quả trong game quyết định.

| Tiêu chí | Trọng số |
|---|---|
| Đồng bộ chất vẽ với R4 | 20 % |
| Hoà với map và sprite khác | 15 % |
| Cozy, dễ thương | 15 % |
| Giữ đúng thiết kế gốc (≥ 9,5 khi vẽ lại / chuyển style) | 15 % |
| Soft Colored Contour — R5 Standard (master hero mới phải ≥ 9/10) | 10 % |
| Đọc rõ ở cỡ gameplay | 10 % |
| Màu và đổ bóng | 10 % |
| Sạch kỹ thuật sprite | 5 % |

- **Điều kiện duyệt:** tổng ≥ 9,0 và không tiêu chí nào < 8,5.
- **Ngưỡng điểm:**
  - 9,5+: master reference.
  - 9,0–9,49: duyệt production.
  - 8,5–8,99: chỉnh nhẹ.
  - 8,0–8,49: sửa nhiều.
  - < 8: làm lại.
- **Checklist:**
  - Chất vẽ R4.
  - Đúng thiết kế, loài, đồ, vũ khí.
  - Đúng tỉ lệ chibi.
  - Viền theo vật liệu, không đen.
  - Phân cấp viền đúng R5, lost edge chọn lọc, không mất silhouette quan trọng.
  - Xem anim chạy thật, không chỉ từng frame (viền không nhấp nháy).
  - Màu ấm dịu, không bạc, không rực.
  - Bóng sâu, không blur.
  - Đọc rõ 1080p.
  - Cạnh hero / quái / NPC không lệch style.
  - Không lỗi tay / chân / mắt / phụ kiện.
  - Nền magenta sạch.
  - Frame / pivot / cỡ đầu / đường chân đúng.
- **So sánh A/B:** chụp cả hai bản trong CÙNG một lần chạy game (`--shots 8,12 --v4-idle-flip 10`; R4 / R5: `--v4-idle --r5-flip S`) để cảnh y hệt, và hỏi mù (đặt tên A/B, không nói bản nào mới).

## 10. Prompt mẫu (gửi kèm file này + R4 master + R5 sheet + ảnh gốc của asset)

> Đọc và tuân thủ world-art-direction-rules.md trước khi làm. Tuân thủ ASTERIA — Cozy Storybook Hand-Painted Soft Cel V4.0. Lấy ảnh Mechanic V4 R4 đính kèm làm chuẩn chất vẽ, màu sắc, shading, hình khối và mật độ chi tiết. Lấy sheet Mechanic V4 R5 đính kèm làm chuẩn độ dày, độ đậm, phân cấp và màu viền ngoài. Vẽ [TÊN ASSET / TƯ THẾ / HƯỚNG], giữ nguyên thiết kế và đặc điểm nhận diện theo ảnh gốc. Hero chibi khoảng 2,6 đầu, không tính tai / sừng. Mắt anime lớn, hình khối đầy đặn, chất vẽ tay, màu ấm dịu có chiều sâu. Soft Colored Contour đúng R5: viền ngoài rõ nhưng mềm, màu theo vật liệu, có phân cấp giữa silhouette, nét cấu trúc và nét chi tiết. Giữ rõ viền tai, tóc, đuôi, giày và vũ khí. Vùng nhận sáng được dùng viền nhẹ hơn nhưng không làm mất silhouette. Lost edge chỉ dùng chọn lọc tại các vùng không ảnh hưởng độ đọc rõ. Không tăng viền quá sức nặng thị giác của R5. Không quay lại viền quá nhạt của R4 hoặc viền tối cứng của style cũ. Không áp màu viền của Mechanic lên các vật liệu khác màu. Đổ bóng 3 tầng + highlight, không viền đen, không bóng nhựa, không blur, không tự ý thêm phụ kiện. Giữ đúng cỡ đầu, tỉ lệ, tư thế, pivot, đường chân, màu vật liệu và sức nặng viền giữa các frame. Nền phẳng #FF00FF tuyệt đối, không bóng đất, không chữ, không đường lưới, nhân vật nguyên vẹn và chừa lề theo quy cách sheet. Tự kiểm tra chất vẽ theo R4, viền theo R5, độ đồng nhất giữa các frame và khả năng đọc rõ ở cỡ gameplay trước khi xuất. Mục tiêu tổng thể ≥ 9/10; Soft Colored Contour ≥ 9/10.

## 11. Thứ tự áp vào game

| Bước | Việc |
|---|---|
| P1 | Khoá Mechanic R4 làm master (xong 24/12); viền chốt theo R5 (24/12 tối, đứng + đi xong; đánh búa còn R4) |
| P2 | Đồng bộ Warrior, Battlemage, Archer, Cleric theo R4 (chất vẽ) + R5 (viền) (idle-down V4 đã có ở phím Delete) |
| P3 | Hoàn thiện idle master, rồi làm anim (đang làm: thân Mechanic) |
| P4 | Quái: chỉ chỉnh chọn lọc đoạn viền lệch sau khi so cạnh hero R5 trong game |
| P5 | Đồng bộ NPC, pet, mount |
| P6 | Chỉnh chọn lọc prop môi trường lệch style |
| P7 | Nghiệm thu toàn bộ trong gameplay |

Map Sunshore (biển, cát, cỏ, dừa) đã hợp R4: không vẽ lại chỉ vì hero đổi style.
