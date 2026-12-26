# Luật mỹ thuật chung: map, hero, quái, prop (World Art Direction Rules)

Chốt 16/12/2026. Người dùng: "1 file rule để thống nhất việc làm map, làm hero, làm quái và các đề xuất của ChatGPT thành 1, để khi nào làm thì ChatGPT sẽ đọc rule trong đó trước, bao gồm cả nét vẽ mềm hay sắc, tông màu, tất cả những cái cần thiết để thiết kế map và nhân vật trong hệ thống".

Tổng hợp từ:
- Vivid Chibi style pack (12/12).
- Astral Kin Style Bible V1.0 (14/12).
- Đánh giá mật độ map V5.1 (16/12).
- Đánh giá "World Integration" so với 2 game tham chiếu (16/12).

Nguồn gốc ở mục 13. Khi các nguồn cũ mâu thuẫn với file này, **theo file này**.

## 0. Cách dùng (bắt buộc)

**Với ChatGPT:**
- Mọi việc vẽ / thiết kế / chấm map, hero, quái, NPC, prop, VFX, UI trong thế giới game: gửi ChatGPT **file này** (đính kèm .md) cùng các ảnh mẫu ở mục 2.
- Câu đầu prompt: "Đọc và tuân thủ world-art-direction-rules.md trước khi làm".
- ChatGPT chấm ≥ 9/10 theo mục 11 mới chốt. Thấy lỗi sửa được thì cho vẽ lại ngay, không hỏi người dùng.

**Với Claude / agent:**
- Đọc file này cùng `docs/map-design-rules.md` (map) hoặc `docs/sprite-rules.md` (sprite / VFX). Hai file đó giữ luật kỹ thuật chi tiết; file này giữ luật **nhìn**.
- Ghi yêu cầu đọc file này trong brief của agent.

**Cập nhật file:**
- Người dùng chốt điều mới về mỹ thuật thì sửa file này, ghi ngày.
- Lỗi mới về nhìn thì ghi vào "Sổ lỗi" ở cuối.

## 1. Style chính thức

**Cozy Fantasy Painterly Cel — Soft World-Integrated Edition** (Style Bible V2.0, 16/12/2026: Hand-Painted Chibi Fantasy · Soft Selective Edges · Diffused Cinematic Lighting; đầy đủ `docs/reference/art-direction/world-style-reference/world-style-bible-v2-chatgpt.txt`). Tên cũ "Vivid Chibi Soft Cel" chỉ còn lịch sử.

- **Thế giới:** thế giới fantasy chibi rực rỡ, ấm, có ánh sáng, không khí, chiều sâu và sức sống. Hero luôn là trung tâm gameplay.
- **Điều quan trọng nhất:** không phải vẽ thêm nhiều asset đẹp, mà làm các asset đã đẹp **cùng tồn tại trong một thế giới**:
  - cùng ánh sáng;
  - cùng hướng bóng;
  - cùng tông màu;
  - cùng mật độ chi tiết.
  Một asset đẹp riêng mà lệch thế giới là hỏng.
- **Ảnh chuẩn style (ĐỔI 16/12/2026):** game tham chiếu của người dùng, gồm 2 ảnh cùng một game:
  - `docs/reference/art-direction/world-style-reference/reference-game-beach-user.png` (bãi biển, ngoài trời);
  - `docs/reference/art-direction/world-style-reference/reference-game-library-user.png` (thư viện, trong nhà).

  Người dùng: "tui ko muốn dùng tong-mau.png làm chuẩn màu nữa, tôi muốn style màu giống 2 game kia, thực ra 2 game đó là 1".

  **Học từ game đó:**
  - màu và tông (pastel ấm, hài hoà, ít gắt);
  - ánh sáng khuếch tán, hạt sáng, tia nắng;
  - nét mềm có chọn lọc, viền tan vào ánh sáng (lost edge);
  - bóng cùng hướng, nhân vật hoà vào nền.

  **Không chép:**
  - lưới pixel (game mình vẽ tay, không pixel art);
  - thiết kế nhân vật / quái của họ.

  Trong nhà được tối như ảnh thư viện; ngoài trời sáng như ảnh bãi biển.

  `tong-mau.png` **hết là chuẩn**, chỉ còn lịch sử. Mục 3 (nét), 4 (ánh sáng) và 5 (màu) đã viết lại theo chuẩn mới (16/12). Chỗ nào còn mâu thuẫn với 2 ảnh mới thì theo 2 ảnh mới.
- **KHÔNG:**
  - pixel art (lưới pixel);
  - anime illustration quá chi tiết;
  - pastel bạc màu toàn cảnh;
  - blur cả sprite;
  - outline đen bằng shader;
  - neon diện rộng;
  - phủ vàng / phủ màu cả màn hình;
  - map ngoài trời tối như ảnh thư viện.

## 1a. Asset-First: sửa asset gốc, không chỉnh màu bằng code toàn cục

Người dùng 16/12: "cái nào nên làm lại sprite thì làm luôn, ko cần chỉnh màu bằng tay vì như vậy có ảnh hưởng đến các map khác". ChatGPT đồng ý: chỉnh màu toàn cục sẽ làm hỏng map khác, ví dụ biển Sunshore mất xanh ngọc, tuyết Frost Hollow ngả kem, màu class của hero đổi theo môi trường.

Mọi việc chia 3 nhóm:

| Nhóm | Làm gì | Ai làm |
|---|---|---|
| **A. Asset**: vẽ lại / sửa file gốc | Nét, màu, đổ khối, chất liệu, mật độ chi tiết của hero / quái / boss; texture nền (cỏ quá rực, đất đều màu, mối nối); HUD (UI atlas) | ChatGPT vẽ, Claude ghép |
| **B. Riêng từng map**: code theo profile map | Ánh sáng cục bộ (đèn, cổng, pha lê), hạt không khí, màu bóng theo mặt đất, hiệu ứng thời tiết. Mỗi map một profile (`MapEnvironmentProfile`); vào map chỉ nạp profile map đó, rời map thì gỡ; map chưa có profile giữ nguyên như đã duyệt | Claude |
| **C. Chung toàn game**: công nghệ, không quyết định màu | Bóng sát chân + bóng đổ (màu / hướng lấy từ profile map), Y-sort, Sorting Group, kiểm import sprite (alpha edge, filter), pool hạt, gió lắc cây, bụi chân theo chất liệu nền, xử lý hero bị che, khả năng đọc chiến đấu, logic HUD | Claude, có kiểm hồi quy các map cũ |

**Mặc định TẮT:**
- color grading toàn cảnh;
- ambient tint;
- shader chỉnh màu nhân vật;
- bloom / vignette toàn cảnh.

Chỉ bật theo **từng map hoặc sự kiện** (hoàng hôn, ban đêm, cinematic) sau khi duyệt.

**Không bao giờ:**
- ghi đè `sharedMaterial` hay asset dùng chung lúc chạy game;
- lưu màu biome trong biến shader toàn cục.

**Shader:**

| Được phép | Không được phép |
|---|---|
| Nước chảy | Sửa màu tóc |
| Cây lắc | Làm ấm cả sprite |
| Cờ bay | Giảm độ rực cỏ |
| Cổng phép | Làm mềm nét |
| Chớp trúng đòn | Thêm viền đen |
| Hoà tan khi chết | |
| Phản ứng nguồn sáng thật trong cảnh (có kiểm soát) | |

Shader không bao giờ thay việc hoàn thiện asset.

**Thứ tự làm (World Integration V1.1 – Asset-First Pass)**, map 2 V5.1 giữ nguyên:
1. Khoá baseline: chụp cùng camera ở Sweet Citadel, Sunshore, Frost Hollow, làng.
2. Vẽ lại mẫu hero Warrior sư tử (1 pose idle).
3. Chuẩn hoá bóng + sorting.
4. Vẽ lại mẫu nền cỏ và cát Sweet Citadel.
5. Áp nền mới + vá mối nối.
6. Sửa sân boss trước, rồi Duchess nếu vẫn chìm.
7. Hoàn thiện sprite hero, kiểm lại quái.
8. Vẽ lại HUD.
9. Profile môi trường, hạt, ánh sáng theo map.
10. Kiểm mọi map, nghiệm thu.

Mỗi lần chỉ thay **một** nhóm asset, để biết cái gì làm đẹp lên hay xấu đi.

## 2. Ảnh mẫu gửi kèm

| Việc | Ảnh |
|---|---|
| Mọi việc | 2 ảnh chuẩn style mới `docs/reference/art-direction/world-style-reference/reference-game-{beach,library}-user.png`. KHÔNG gửi `tong-mau.png` hay Color Bible Vivid cũ nữa: chúng kéo về nét sắc, màu gắt. Bảng màu mới: mục 5 (Style Bible V2.0). |
| Hero / NPC | `docs/reference/art-direction/astral-kin-style-bible/astral-kin-style-bible-v1-palette-chatgpt.png`; thiết kế hero của người dùng (`six-heroes-compare/animal-kemonomimi-six-heroes-user.png`, sheet class trong `astral-kin-style-bible/`); khuôn `v6-direction-guide-template.png` khi vẽ hướng / anim (xem sprite-rules) |
| Map / prop | Ảnh trong game map đã duyệt gần nhất (hiện là Sweet Citadel 2 V5.1, `plans/reports/sweet-citadel2-v51-lion/`) + concept map đó |
| Sweet Citadel (nền, prop, quái, HUD) | **Cảnh mẫu đã duyệt** `docs/reference/art-direction/world-style-reference/sweet-citadel-style-sample-v1.png` (V1.1: màu, camera, HUD; người dùng "ok duyệt" 16/12) + `sweet-citadel-style-sample-r3.png` (V1.2: chỉ mẫu nét / mật độ chi tiết; bỏ qua bảng điểm in ở đáy) + `sweet-citadel-palette-v2-chatgpt.txt` |
| Không khí, đồng bộ | `d:\bcccccc.png` (game bãi biển: nắng khuếch tán, bóng cùng hướng, hạt sáng) và `d:\caaaaa.png` (game thư viện: phân cấp ánh sáng, chiều sâu). **Chỉ học cách làm không khí / đồng bộ, KHÔNG chép pixel art, KHÔNG chép độ tối.** |

## 3. Nét vẽ: Painterly Edge Control (Soft Selective Edges)

Viết lại 16/12/2026 theo game tham chiếu (Style Bible V2.0, `docs/reference/art-direction/world-style-reference/world-style-bible-v2-chatgpt.txt`; phân tích nét `line-style-soft-edges-chatgpt.txt`). Bỏ luật cũ "hero 60 % cạnh cứng".

Nguyên tắc: **nền mềm, vật thể mềm có chọn lọc; nhân vật rõ nhưng không gắt.** Không phải bớt chi tiết đẹp mà **phân cấp**: chỗ nào sắc, chỗ nào mềm, chỗ nào để viền biến mất.

| Thành phần | Cạnh sắc / mềm | Viền ngoài (ở 720p) | Tương phản viền | Lost edge | Ghi chú |
|---|---|---|---|---|---|
| Nền đất, cát, cỏ nền, nước | 15 / 85 | không viền | | tự nhiên | Nét cọ mềm, mảng sáng tối lớn |
| Vách đá, kiến trúc | 50 / 50 | 0,7–1,3 px | 15–25 % | có | Giữ cạnh kết cấu |
| Cây, bụi, prop | 40 / 60 | 0,8–1,4 px | 12–22 % | có | Khối lớn, ít nét nhỏ |
| Quái, boss | 30 / 70 | 0,8–1,3 px | 12–22 % | có | Thân mềm, biểu cảm rõ |
| Hero, NPC | 35 / 65 | 0,8–1,4 px | 15–25 % | **bắt buộc** | Mắt, silhouette, dấu hiệu class rõ |
| Vũ khí, mắt, pha lê, kim loại | 80 / 20 | 0,8–1,5 px | 20–35 % | hạn chế | Sắc ở điểm quan trọng |

Các tỉ lệ là mục tiêu nhìn ở cỡ chơi thật, phải kiểm trong game.

**Lost and found edges:**
- Cạnh phía nhận sáng (trên trái): viền mảnh, nhạt, gần màu thân; vài đoạn hoà hẳn vào mảng sáng (tóc, lông, áo choàng).
- Cạnh phía khuất sáng: viền rõ và đậm hơn.
- Khe giữa hai vật liệu: giữ cạnh rõ để tách lớp.
- Mắt, tay cầm vũ khí, bàn chân: luôn rõ (gameplay).
- Đường bao hero / quái: khoảng 15–25 % chiều dài là lost edge.

**Viền:** màu tối theo vật liệu (mục 5), **không đen thuần, không một màu viền cho cả sprite**. Nét trong ít hơn bản cũ 30–40 %.

**Độ dày ở ô gốc 406 × 510 px** (vẽ lớn n lần thì nhân n):

| Vật liệu | Viền ngoài | Nét trong | Chuyển mềm |
|---|---|---|---|
| Da | 2–4 px | 1–2 px | 5–8 px |
| Tóc, lông | 3–5 px | 1–2 px | 4–7 px |
| Vải | 2–4 px | 1–2 px | 5–8 px |
| Da thuộc | 2–4 px | 1–2 px | 3–5 px |
| Kim loại | 3–5 px | 1–2 px | 1–3 px |

**Mật độ chi tiết:** tóc gom lọn (bớt 30–40 % nét nhỏ), lông gom cụm lớn, giáp dùng mảng sáng tối thay nét chia, vải ít nếp, kim loại highlight nhỏ có chọn lọc, mặt đất mảng màu lớn.

**"Soft" không có nghĩa là mờ hay nhạt:** làm mềm bằng kiểm soát cạnh, màu viền, mảng màu và chuyển sắc ngay trên asset; không blur, không giảm alpha, không shader làm mềm, không viền phát sáng.

## 4. Đổ khối, ánh sáng, bóng

- **Tô:** Painterly cel: 3 tầng màu chính cho môi trường, 3–4 tầng cho hero; chuyển sáng tối mềm có chọn lọc (không cel cứng toàn bộ).
- **Hướng sáng thống nhất toàn game:** nắng từ **trên trái màn hình**, bóng đổ **xuống phải** (chốt 16/12; Style Bible 14/12 "trên phải" đã bỏ). Trước khi khoá cho map nào, đối chiếu hướng nắng vẽ sẵn trên nền map đó.
- **Vùng tối có màu:** nâu tím / xanh tím / xanh rêu / màu tối của vật liệu, **không xám chết, không đen, không lạnh hơn ánh sáng của map**.
- **Highlight:** kem ấm, không trắng lạnh gắt. Rim light không có hoặc rất nhẹ, chỉ khi có nguồn sáng thật.
- **Ngoài trời và trong nhà** (theo 2 ảnh game tham chiếu):

| | Ngoài trời (bãi biển) | Trong nhà (thư viện) |
|---|---|---|
| Độ sáng | sáng, thoáng | trung bình đến tối |
| Tông chủ đạo | kem, vàng cát, xanh tự nhiên | nâu gỗ, tím nâu, vàng ấm |
| Nguồn sáng | nắng khuếch tán, tia nắng nhẹ, bụi sáng | đèn, nến, cửa sổ; vùng sáng cục bộ |
| Bóng | mềm, nhẹ | sâu hơn, có màu |
| Tương phản | thấp đến trung bình | trung bình đến cao, có chọn lọc |
| Hero | tự nhiên trên nền sáng | đọc rõ trong vùng tối |

  Nguồn sáng cục bộ trong nhà được tạo bóng phụ, nhưng không phá hướng nguồn sáng chính.
- **Bảng màu ánh sáng và bóng:**

| Vai trò | Mã |
|---|---|
| Nắng ngoài trời | #FFE6B3 |
| Không khí ngoài trời (khuếch tán) | #FFF0D3 |
| Phản quang từ nước | #D0E9E3 |
| Đèn, nến trong nhà | #FFD18A |
| Lõi đèn | #FFF1C4 |
| Môi trường trong nhà (tím ấm dịu) | #B3A0B5 |
| Lõi bóng tiếp xúc (chân, khe khuất) | #684F59 |
| Bóng trên cát (Sunshore) | #A38A6F |
| Bóng trên cỏ | #667F58 |
| Bóng trên nền bánh kẹo (Sweet Citadel) | #9F7F88 |
| Bóng trên tuyết (Frost Hollow) | #8C9CB5 |
| Bóng trong nhà | #544450 |

- **Bóng đất (vẽ trong game, không vẽ dính vào sprite):**

| | Bóng tiếp xúc (sát chân) | Bóng đổ (theo hướng nắng) |
|---|---|---|
| Màu | theo profile map (lõi #684F59) | theo vật liệu mặt đất (bảng trên) |
| Alpha | 30–45 % | 15–25 % |
| Cỡ | rộng 50–70 % thân (≈ 0,85–1,1 lần bề rộng chân), cao 10–16 % chiều cao nhân vật | dài 0,35–0,5 lần chiều cao |
| Mép | mềm | mép xa mềm 6–10 px |
| Hướng | sát đế chân | xuống phải |

  - Tổng alpha tối đa 60 %. Pivot đúng bàn chân. Khi bay, bóng vẫn bám đất, nhạt và rộng dần.
  - Vòng chọn mục tiêu là lớp gameplay riêng, **không thay bóng**.
  - Vật đã có bóng vẽ sẵn (cây, trụ, lâu đài): chỉ bổ sung khi thiếu, tránh bóng kép.

## 5. Màu sắc: Color Bible V2.0 — Warm Painterly Fantasy

Viết lại 16/12/2026 theo game tham chiếu (thay Color Bible Vivid V1.0 và `tong-mau.png`, hai cái đó chỉ còn lịch sử). Pastel ấm, hài hoà, có chiều sâu, **không bạc màu**. Mã hex là bảng định hướng ChatGPT rút từ cảm nhận 2 ảnh tham chiếu, cần kiểm trong game.

**Thứ bậc độ rực** (tương đối về thị giác, KHÔNG nhập vào thanh Saturation của Unity):

| Thành phần | Độ rực |
|---|---|
| Nền đất, cát, cỏ | 50–60 % |
| Cây, bụi, đá | 60–70 % |
| Công trình, prop | 60–75 % |
| Quái thường | 75–85 % |
| Boss | 80–90 % |
| Hero | 85–95 % |
| VFX, điểm phát sáng | 95–100 % (chỉ tại điểm tác động) |

Hệ quả: nền phải dịu hơn nhân vật, có biến thiên sáng tối. Cỏ xanh vàng quá rực và bãi đất vàng cam đều màu là lỗi. Hero chìm thì tăng tương phản cục bộ, không tăng độ rực toàn thân.

**Môi trường** (sáng / chính / bóng / viền):

| Nhóm | Sáng | Chính | Bóng | Viền |
|---|---|---|---|---|
| Đất tự nhiên | #E9D5AC | #CDB18A | #A78B6F | #806B58 |
| Cát biển | #F9E9BB | #EBD2A0 | #C5AA80 | #9D8467 |
| Cỏ nền | #B4CB89 | #91AE70 | #718C58 | #566D48 |
| Tán lá | #CADB91 | #82A762 | #577C4D | #465F42 |
| Nước biển | #C0E9DF | #72BDCF | #448DB3 | #386D91 |
| Đá tự nhiên | #E5D8AB | #C6B58E | #9B896F | #796B5C |
| Kiến trúc sáng | #EFE0C6 | #CFB79A | #A58B7C | #79655E |
| Kiến trúc tối | #A28B79 | #796375 | #50434D | #392F3A |
| Gỗ sáng | #D9BA89 | #B38C64 | #89664F | #694D41 |
| Gỗ tối | #AD896C | #80604D | #59434A | #423238 |

**Nhân vật, quái, trang bị** (sáng / chính / bóng / viền):

| Vật liệu | Sáng | Chính | Bóng | Viền |
|---|---|---|---|---|
| Da sáng | #FFF0D8 | #F0C8A7 | #CD987E | #A67568 |
| Da trung bình | #EBC6A2 | #D3A17C | #AC795F | #80594C |
| Da sẫm | #C89A78 | #A8795D | #805849 | #61443C |
| Lông kem | #FFF1D8 | #E7CEAE | #C4A18B | #A28B75 |
| Lông sư tử | #F6D69C | #DDB17D | #B8875F | #8F684F |
| Lông cáo | #F7C89E | #D99A72 | #B4755E | #915D50 |
| Lông thỏ | #F5E9E1 | #DCCFD1 | #B7A4B2 | #95818F |
| Tóc xanh Warrior | #A5B8E0 | #718FC5 | #566B9D | #495B83 |
| Da thuộc | #D4AD8C | #AF8265 | #89604E | #6C4D43 |
| Kim loại vàng | #FFF0B9 | #DDB66F | #B18B50 | #937142 |
| Kim loại bạc | #F3F0E9 | #C7CBD4 | #949DAD | #707A8C |
| Vải kem | #FFF1D8 | #E7D4B6 | #BDA58E | #A08A79 |
| Vải xanh | #8FB6DB | #3989D4 | #426DA0 | #354F78 |
| Vải đỏ | #E5ABA0 | #C97E79 | #9E5C60 | #79494F |
| Vải tím | #D0B2DB | #AA8BBE | #816B9C | #645275 |

- **Màu nhận diện hero** (tóc, mắt, áo chính theo thiết kế người dùng) và **màu class** giữ nguyên 100 %: Warrior #3989D4, Archer #91BF32, Battlemage #A250C2, Assassin #CF4543, Mechanic #EEA333, Cleric #E7799C. Bảng trên chỉ quyết cách phối, đổ bóng, viền; không phải lệnh đổi màu hero (12/12 tóc Warrior bị kéo sang hồng: sai).

**Biome:**
- Mỗi map có tông riêng: tuyết lạnh, dung nham nóng, bánh kẹo hồng kem. Không ép mọi map thành màu bãi biển hay vàng kem.
- Mọi map giữ chung độ tương phản, cách đổ bóng, màu viền theo vật liệu và cách dựng khối.

**Palette riêng từng biome:**
- **Sweet Citadel: Biome Palette V2.0 "Warm Patisserie Fantasy"** (ChatGPT 16/12/2026, `docs/reference/art-direction/world-style-reference/sweet-citadel-palette-v2-chatgpt.txt`).
  - Mã hex sáng / chính / bóng / viền / highlight cho: cỏ, tán kẹo bông hồng và kem, bụi, bãi cát, đường bánh quy, đường lát kem, sân cẩm thạch hồng + hoa văn, tường lâu đài, mái / viền vàng, kem, bánh quy, sô-cô-la, sông sô-cô-la, kẹo mút, kẹo gậy, đèn kẹo, rào, nước, pha lê đường.
  - Kèm màu bóng theo mặt đất, ánh sáng / hạt của map, mức dịu đi so với V5.1 (cỏ 10–15 %, đất 8–12 %, sân hồng 5–10 %, tường 12–18 %, mái / viền vàng 15–20 %), cách tách Duchess và quái khỏi nền.
  - Chỉ áp cho Sweet Citadel; dùng khi vẽ lại asset (nhóm A), không tint bằng code.
  - Cảnh mẫu ĐÃ DUYỆT (người dùng 16/12): `sweet-citadel-style-sample-v1.png` (V1.1) là đích style của Sweet Citadel; V1.2 (`-r3`) là mẫu nét.

**Tách nhân vật khỏi nền:**
- Quái / boss không cùng màu với sàn nó đứng (lỗi Duchess hồng trên sân hồng, 16/12).
- Tách bằng tương phản ở đường bao và vùng chân, **không thêm viền đen dày**.
- Hoa văn lớn dưới chân boss không được nổi hơn boss.

## 6. Hero (Astral Kin)

- **Tộc:** 100 % Astral Kin (tộc thú), không có tộc người (chốt 14/12).
  - Mặt chibi kemonomimi, một đôi tai thú + đuôi đúng loài, tóc che kín chỗ tai người.
  - Tóc và lông nhuộm độc lập.
  - Trang phục fantasy, họa tiết tinh tú.
- **Hero mặc định trong game = sư tử của class** (người dùng 16/12: "gắn nhân vật sư tử vào luôn, ko xài nhân vật cũ nữa"). Thỏ / cáo đổi bằng nút Race.
- **Thiết kế giữ 100 % như hero của người dùng** (trang phục, tóc, phụ kiện, vũ khí, màu nhận diện). ChatGPT chỉ chỉnh tỉ lệ, nét, màu bóng theo luật này, **không thiết kế lại** (chốt 12/12; 12/12 tóc Warrior bị kéo sang hồng: sai).
- **Tỉ lệ:** chuẩn V6.2 (`docs/sprite-rules.md`).
  - Khoảng 2,3–2,5 đầu; đầu 40–44 % chiều cao; dáng "lùn lùn nhưng không mập", tay chân thon.
  - Trong game cao khoảng 1,6–1,8 ô (64 px/ô).
- **Mật độ chi tiết** (theo mục 3, cạnh sắc / mềm 35 / 65, lost edge bắt buộc):
  - Phụ kiện nhỏ ít hơn 15–25 %, nét trong ít hơn 30–40 %.
  - Highlight tóc gộp thành mảng lớn, highlight kim loại nhỏ, có chọn lọc.
  - Lý do: hero hiện chi tiết dày hơn cảnh, nên trông như tranh minh hoạ anime dán lên map. Đây là nguyên nhân chính của cảm giác "sticker" (ChatGPT 16/12: hero 7,6/10).
- **Hướng / anim:** 4 hướng (xuống, lên, trái, phải; trái vẽ riêng, không lật), xếp lớp thân / đầu / tai / đuôi. Luật cổ, đầu, tay cầm vũ khí: `docs/sprite-rules.md`.
- **Sửa thẳng trên sprite (Asset-First, mục 1a):** nét, đổ khối, vùng tối, mật độ chi tiết vẽ lại trên sprite gốc, không bù bằng shader ám màu.
  - Hero dùng ở mọi biome, nên **không vẽ ám vàng theo một map**. Vùng tối theo chất liệu, hơi ấm hoặc trung tính, đặt được trên tuyết, biển, làng, lâu đài.
  - Ánh sáng vẽ sẵn từ trên trái.
  - Vẽ mẫu 1 pose idle trước, duyệt rồi mới làm walk / attack.
- **Khi ghép vào game:** hero có bóng mục 4. Không blur, không giảm alpha, không đổi màu tóc, không tô nâu tím đồng loạt cả nhân vật.

## 7. Quái và boss

- **Thiết kế:**
  - Quái làm lại = **thiết kế mới** có cá tính, không tô lại frame cũ.
  - Ngoại lệ: **sửa kỹ thuật mỹ thuật** trên quái đã duyệt (vùng bóng, nét trong, highlight, mật độ chi tiết để hoà vào nền) thì giữ nguyên thiết kế, tỉ lệ, cỡ, vũ khí, anim. Đây không phải "làm lại".
  - Độ dễ thương giảm dần theo vùng: vùng đầu dễ thương, vùng sau ngầu hơn.
  - Quái mang vật liệu / màu của map nó sống (Sugar Knight hợp lâu đài kẹo nên hoà tốt, 8,3/10).
- **Nét:**
  - 35 % cạnh cứng / 65 % mềm.
  - Thân khối lớn tròn, viền theo màu cơ thể, biểu cảm dễ đọc.
  - Highlight gom một chỗ, không chi tiết li ti.
  - Mẫu chuẩn: Sandy Puffle.
- **Cỡ:**
  - Đo cạnh hero trong game. Quái thường không to hơn hero quá mức cần.
  - Boss to rõ nhưng không che màn hình.
  - Số cụ thể theo `RenderScale` trong code; lần chỉnh 16/12: Macaron 0,82, Knight 0,93, Golem 1,54, Duchess 1,98.
- **Anim:**
  - Idle / walk / attack 4 hướng. Quái cầm vũ khí một tay vẽ đủ 4 hàng, không lật.
  - Boss có idle thở, váy / phụ kiện động nhẹ.
- **Bầy quái:** không dồn cục. Đứng vòng quanh hero theo slot; khi bị bao quanh, hero vẫn phải đọc được (viền sáng nhẹ khi bị che).

## 8. Map

**Sweet Citadel (16/12/2026):** vẽ lại nền, prop, quái, HUD phải giống cảnh mẫu đã duyệt `sweet-citadel-style-sample-v1.png` (màu, ánh sáng, camera, HUD theo V1.1; nét theo V1.2 `-r3`), giữ nguyên bố cục / va chạm V5.1. Thứ tự: nền trước, rồi prop, quái, HUD.

**Sweet Citadel 2, không khí theo profile map (16/12/2026, nhóm B):** `SweetCitadel2Atmosphere` (vệt nắng, hạt sáng, quầng đèn, cổng). Mọi thứ vẽ ở lớp đất, dưới đơn vị và telegraph; không chỉnh màu toàn cảnh. Cụm trang trí nhỏ ở chân prop / mép bãi / góc kể chuyện giữ cỏ trống ≈ 69 %.

**Quy trình (map-design-rules điều 36):**
1. Bố cục toạ độ.
2. ChatGPT vẽ concept **đầy đủ** đồ vật + quái, dùng sprite đang có → người dùng duyệt.
3. Vẽ lại y chang **chỉ nền**.
4. Chia mảnh nền 64 px/ô.
5. Đặt sprite đúng chỗ.

Map trong game phải giống concept.

**Bố cục kiểu RPG** (người dùng 16/12: "map gì mà đi thẳng lên cái là xong map"):
- Cỡ lớn như map 1 / Beach (map 2 Sweet Citadel là 96 × 96).
- Đường vòng qua các bãi quái, có ngã rẽ, khu nghỉ, vườn thưởng, sân boss.
- Đường ngắn nhất từ lối vào tới boss phải đi qua các bãi quái; 0 lối tắt.

**Mật độ đã duyệt (V5.1, ChatGPT 8,9/10, người dùng thích hơn V5.2):**

| Tỉ lệ trên diện tích cỏ | |
|---|---|
| Cỏ trống | ≈ 65–70 % |
| Bụi | ≈ 12–20 % |
| Cây | ≈ 10 % |
| Rào / đèn / kẹo / đá | ≈ 5 % |

| Vùng | Cỏ trống |
|---|---|
| Quanh sân boss / lâu đài | 75–85 % |
| Vườn thưởng | 80–90 % |
| Bãi quái | 65–80 % |
| Hành lang đường chính | 75–85 % |
| Khu nghỉ | 85–95 % |

- **Cây đứng thành cụm tự nhiên:**
  - Cây đơn cách nhau 5–7 ô; trong cụm 2–3 ô; cụm cách cụm 6–10 ô.
  - Dày ở viền map và góc, thưa bên trong.
  - Không đặt cây lớn ở ngã ba, khúc cua, điểm quái xuất hiện.
  - Cách mép đường 1,5–2 ô cỏ trống; cách bãi quái 2–3 ô.
  - Viền map 2–3 ô thực vật.
- **Vách chặn tách khỏi trang trí:**
  - Không lấp kín vùng không đi được bằng rừng.
  - Vách = **một** hàng bụi thấp 1–1,5 ô (collider khớp đúng hàng nhìn thấy, không khe trông như lối đi) + rào kẹo nối liền hàng bụi.
  - Vài cụm 2–3 cây + bụi ở góc / chỗ phân cách lớn.
  - Mép sân / công trình có sẵn cũng dùng làm vách.
  - Tỉ lệ chiều dài vách gợi ý: 50 % bụi thấp, 25 % rào, 15 % cụm cây, 10 % mép công trình.
  - Không có tường vô hình trên khoảng cỏ nhìn thấy là đi được. Vùng cỏ đã bị rào kín thì được để trống.
- **KHÔNG tô tối bụi để làm vách** (người dùng 16/12: "mấy cái cỏ màu tối quá làm xấu cả map"). Bụi vách giữ màu tự nhiên như bụi trang trí, chỉ cần liền hàng và đủ cỡ (0,85–0,95). Không trộn hoa nhỏ vào hàng vách vì trông như trang trí.
- **Nền:**
  - Mềm, ít chi tiết, biến thiên sáng tối.
  - Không mối nối lộ, không bóng ma, không hoa văn lẻ. Sửa thẳng trên texture, không che bằng post-process.
  - Đường, cầu, cầu thang, bãi quái luôn trống; trang trí ở ven đường, chân vách, góc map. Đồ nhỏ đi xuyên được.
- **Thế giới sống:**
  - Sông chảy, kẹo trôi.
  - Cây kẹo bông lắc 1–2°; ngọn bụi biến dạng 1–3 %; cờ bay; đèn dao động sáng ±5–8 %; cổng có hạt và ánh sáng.
  - Mỗi vật lệch pha, gốc đứng yên.
- **Sorting:** Ground → GroundDecal (hoa phẳng, hoa văn) → WorldShadow → WorldObjects (sort theo chân / Y) → Foreground (tán / kiến trúc che có chủ đích) → WorldVFX → UI. Hero đi sau tán cây / lâu đài thì bị che đúng.
- **Cây / prop CHE hero, không làm mờ** (người dùng 16/12/2026: "cây che nhân vật nha chứ ko cho mờ như hiện tại"): hero đứng sau tán cây, lâu đài, prop cao thì bị che hẳn theo Y-sort. Đã tắt `SweetPropFade` (Sweet Citadel) và `PaintedOccluderFade` (map vẽ 1 bức: Aurelith, Solara...). Không thêm viền / bóng hero xuyên vật khi chưa được yêu cầu. Luật cũ "prop mờ khi phủ hero" (ChatGPT P0-08, 14/12) bị thay.

## 9. Prop và kiến trúc

- Khối lớn, cạnh sắc 70–80 %, viền theo vật liệu, ít chi tiết li ti, có chất cọ.
- Dùng lại sprite có sẵn trước, vẽ mới chỉ khi thiếu.
- Cây / bụi là sprite rời (để lắc), không vẽ chết vào nền.
- Lâu đài / công trình có bóng mềm ở chân.
- Đèn, trụ, kẹo mút, rào là điểm nhấn bản sắc. Không thay chúng bằng bụi lá.

## 10. Ghép vào Unity: World Integration Pass

**Sửa 16/12 theo mục 1a (Asset-First):**
- Mục 2 (ánh sáng) và mục 6 (hạt) bên dưới chỉ làm **theo profile từng map**.
- Mục 3 (chỉnh màu toàn cảnh) và mục 4 (shader ám màu nhân vật) **mặc định TẮT**; lỗi màu thì sửa asset (nhóm A).
- Các thông số mục 3, 4 chỉ còn là tham khảo cho profile đặc biệt (hoàng hôn, đêm, cinematic).
- ~~Bảng màu cỏ / cát Sweet Citadel cũ (#88B54A…, #F8D38D…)~~: BỎ 16/12. Bảng này được lấy theo chuẩn cũ `tong-mau`. Dùng Color Bible V2.0 và **Sweet Citadel Biome Palette V2.0 (đã có, mục 5)** + cảnh mẫu đã duyệt `sweet-citadel-style-sample-v1.png`.

- Giảm cảm nhận độ rực cỏ 10–15 %, hoạ tiết lá sao bớt 20–30 %.
- Đất dịu 8–12 %, có biến thiên sáng tối 5–8 %.
- Sân hồng boss dịu 5–10 %, hoa văn giữa giảm tương phản 10–20 %.
- **Sweet Citadel 2 (người dùng 16/12):** vệt nắng chéo GẮN THẾ GIỚI, alpha **13 %**, vệt nhấn **19 %** ở 6 chỗ (lần đầu 10–12 %) (cao hơn mức 3–8 % của mục 6 bên dưới, để nhìn rõ; vẽ ở lớp đất nên không che hero / HUD); dải bóng chân lâu đài 0,25.
- **Sweet Citadel 2 ánh sáng V6.5 (16/12/2026, theo `docs/reference/art-direction/world-style-reference/sc2-v64-lighting-vs-ref-chatgpt.txt`), chỉ map 2, gắn thế giới:**
  - Light map tần số thấp (`SweetCitadel2LightMap`, nhân 2x trên lớp đất, không đụng nhân vật): ≈25 % diện tích bóng râm −10–15 % (mảng 5–12 ô, mép 2–4 ô, hơi tím ấm), vùng nắng +5–10 % (hơi ấm), điểm nhấn +12–18 %; bóng thêm ở chân tường lâu đài và phía dưới phải cây kẹo bông; bãi Sugar Knight tương phản ×1,3.
  - Tia nắng 2 lớp (`SweetCitadel2Rays`): tia rộng 4 ô, đỉnh ≈14 % (trước lâu đài 12 %, vườn thưởng 13,5 %, bãi quái 15,5 %), #FFF0C7, cách 3–6 ô; tia nhấn 1,3 ô ≈21 %, #FFF6DB, không đặt trong bãi quái; nghiêng 25° so với phương đứng; profile ngang theo bảng tham chiếu + noise thấp; alpha ±2 % / 12 s, lắc 0,1–0,25 ô tại chỗ.
  - Hạt 3 loại (`SweetCitadel2Motes`, toạ độ thế giới): bụi mịn ≈38, hạt vàng ≈20 (nhấp nháy 1,8–4,5 s), bokeh ≈6; sống 6–12 s, dày hơn ở vùng nắng.
  - Tia nắng có 2 bản: bản trên đất (dưới nhân vật) và bản TRONG KHÔNG KHÍ (trên nhân vật / prop, dưới FX combat, thanh HP, HUD; nhân vật đứng trong tia sáng lên khoảng 8 %) (người dùng 16/12: "tia nắng nằm sau lưng nhân vật").
  - Nhân vật phản ứng với light map (`SweetCitadel2UnitLight`, MaterialPropertyBlock `_Color` từng renderer): hệ số 0,9 theo light map: bóng râm −10–13 % hơi tím, nắng +6–9 % kem ấm, điểm nhấn +10–13 %, chuyển 0,3 s (lead 16/12: 6 % không nhìn thấy); trả về trắng khi rời map. Bóng râm của light map sâu hơn: −16,5 %; vùng nắng +10 %; điểm nhấn +15 % cộng sau khi làm mờ.
  - Quầng đèn: vũng tròn đều 24 % + quầng nhỏ ở bóng đèn. Vignette rất nhẹ 0,15 (#695744) bằng sprite theo camera, dưới HUD; không làm chỉnh contrast / saturation / nhiệt độ (không có post-process, giữ luật 1a).
- **V6.6 (16/12, sau đánh giá `sc2-v65-lighting-review-chatgpt.txt`: lâu đài / vườn bị cháy trắng):** tia rộng 11–13 %, tia nhấn 15–17 % rộng 1,75 ô, lõi −30 %, mép mềm hơn, cường độ cộng 1,0; lớp không khí chỉ 5 % và rộng 1,4×; light map nắng +9 %, nhấn +12 %, râm −16,5 %. Hạt: bụi 42 (35–55 %), hạt vàng 24 có lõi sáng + quầng (55–85 %), bokeh 8 (15–28 %). Nhân vật: râm sâu −10 %, râm nhẹ −5 %, nắng +6 %, nhấn tối đa +10 %, chuyển 0,35 s. Chưa có bảo vệ vùng rất sáng (cần sửa shader dùng chung, không làm).
- **Bóng theo map đã vào code (16/12/2026):** `Assets/Scripts/Shadows/MapEnvironmentProfile.cs` (đọc qua `FakeSun.Profile`; test `MapEnvironmentProfileTests`).
  - Mask bóng 2 kênh: đỏ = bóng tiếp xúc, xanh = bóng đổ; mỗi kênh một màu.
  - Màu (tiếp xúc / đổ): Sweet Citadel 1 + 2 #684B58 / #684B58 (bóng xuống phải); Sunshore Beach 1 + 2 lõi #684F59 / #73594E (lõi ấm hơi cát; #A38A6F của ChatGPT 16/12 thử trong game quá nhạt, bóng đổ gần như mất); Frost Hollow #74849B / #74849B; làng khởi đầu `tauWillowbrookVillage` #756052 / #756052.
  - Composite NHÂN (multiply) màu nền. Màu "bóng trên nền" nhạt của bảng mục 4 (#9F7F88, #8C9CB5) ở alpha đổ 0,15–0,25 chỉ tối nền ~5–8 %, nên bóng cây / nhân vật gần như mất (A/B trong game 16/12). Vì vậy mọi map dùng màu lõi (hoặc lõi ấm hơn) cho cả bóng đổ.
  - Sunshore giữ hướng nắng vẽ sẵn trên nền (sang phải, chếch lên ~8°) tới khi vẽ lại bãi biển.
  - Hero, quái, boss, NPC: bóng tiếp xúc (rộng 0,62 thân, cao 0,13 H, alpha 0,36–0,42) + bóng đổ (dài 0,40–0,42 H, alpha 0,18–0,22), trần tổng 0,50–0,58.
  - Màu bóng gán vào material riêng của `GroundShadowRenderer`, không dùng biến shader toàn cục.
  - Map chưa có profile giữ như cũ. `--env-profile off` để so A/B.

Thứ tự ưu tiên gốc (ChatGPT 16/12), thông số khởi điểm, phải A/B trong game:

**P0, làm trước:**
1. **Bóng thống nhất:** prefab bóng dùng chung cho hero, quái, boss và prop phù hợp, theo mục 4.
2. **Ánh sáng 2D chung:**
   - Global intensity 0,85–1,0, ambient kem ấm (#FFF3E0).
   - Đèn vàng ấm bán kính 2–3 ô; cổng xanh lam nhạt; boss hồng vàng nhẹ cục bộ.
   - Không ánh sáng mạnh phủ toàn map (nền đã vẽ sáng sẵn).
   - Normal map chỉ thử trên hero / boss / prop lớn, không tạo hàng loạt.
3. **Chỉnh màu toàn cảnh:**
   - Exposure −0,05, contrast −5, saturation −8, temperature +4.
   - Bloom threshold 1,1, intensity 0,08–0,15; vignette 0,06–0,12 (smoothness 0,7).
   - Cỏ nền có thể giảm độ rực thêm 5–10 % riêng.
   - Không giảm mạnh độ rực hero / quái. HUD không chịu chỉnh màu này.
4. **Shader hoà nhập nhân vật:**
   - Ám màu môi trường 5–12 %, vùng tối ngả nâu tím ấm, giảm tương phản ≈ 5 % nếu cần.
   - Bilinear, kiểm viền trắng / đen của atlas, rim light rất nhẹ hoặc không.
   - Hệ số tint theo vật liệu (khởi điểm Beach): da ×0,45, tóc ×0,8, vải ×1,0, kim loại ×1,15.
   - Không blur, không outline shader.

**P1:**
5. **Sửa mối nối nền + chuẩn sorting layer** (mục 8).
6. **Hạt không khí:**
   - Bụi sáng vàng 15–30 hạt / màn hình (alpha 10–25 %).
   - Cánh hoa 3–8; hạt phép quanh chỗ đặc biệt 5–12; vùng nắng khuếch tán 1–2 (alpha 3–8 %).
   - Bụi chân khi chạy 2–4 hạt; sparkle quanh cổng.
   - Hạt trôi chậm 0,1–0,3 ô/s. Không hàng trăm hạt, không additive quá sáng, không tia nắng che nhân vật.
7. **Chuyển động môi trường** (mục 8, thế giới sống).
8. **HUD:**
   - Cùng ngôn ngữ chất liệu với thế giới: bớt bóng glossy, phối kem / vàng dịu / navy cùng màu xanh nhận diện, gọn hơn 10–15 %.
   - Tên khu vực không đè HUD; HP boss không che chỗ đánh nhau.
   - Ưu tiên báo đòn / chớp trúng / số sát thương dễ đọc.
   - Luật bố cục UI: `docs/ui-layout-rules.md`.

## 11. Nghiệm thu (ChatGPT chấm, mục tiêu ≥ 9)

**Cách chấm:**
- Chụp trong game ở 1280 × 720 hoặc 1600 × 900, cỡ chơi thật, có HUD.
- So A/B cùng vị trí, cùng camera, cùng cỡ nhân vật.
- Kiểm cả lúc đứng gần quái, trên nền sáng và nền tối, và lúc đang chạy (rung nét).

**Bảng chấm:**

| Tiêu chí | Điểm 16/12 (V5.1) | Mục tiêu |
|---|---|---|
| Hero hoà vào nền (không còn "sticker") | 7,6 | ≥ 9 |
| Quái hoà vào nền | 8,3 | ≥ 9 |
| Boss hoà vào nền, tách khỏi sàn | 7,9 | ≥ 9 |
| Không khí và ánh sáng | 7,0 | ≥ 9 |
| Chiều sâu không gian | 7,0 | ≥ 9 |
| Đồng bộ mỹ thuật (map + nhân vật + prop + HUD) | 7,8 | ≥ 9 |
| Độ sống động (hạt, chuyển động) | 6,5 | ≥ 9 |
| Chi tiết nền | 8,0 | ≥ 8,8 |
| Dễ đọc gameplay | 8,5 | ≥ 9 |
| Giống game tham chiếu (màu, nét, ánh sáng, chiều sâu, hoà nhập; không chấm thiết kế) | | ≥ 9 |
| Giữ thiết kế đã duyệt (hero / quái được vẽ lại) | | ≥ 9,5 |

Asset vẽ lẻ trên nền trắng không đủ để chốt: phải chấm khi đã đặt vào cảnh.

## 12. Danh sách KHÔNG

- Không thiết kế lại hero của người dùng; không đổi màu tóc / áo nhận diện.
- Không chép pixel art hay độ tối của game tham chiếu.
- Không blur cả sprite, không giảm alpha nhân vật, không outline đen bằng shader, không viền phát sáng quanh thân.
- Không pastel bạc màu toàn cảnh, không phủ vàng cả màn hình, không neon diện rộng.
- Không gửi `tong-mau.png` hay Color Bible Vivid V1.0 cho ChatGPT nữa (chuẩn cũ, kéo về nét sắc, màu gắt).
- Không viền đều một độ dày / một màu cả sprite; không viền đen thuần.
- Không dùng shader / post-process để che lỗi nét vẽ hay mối nối nền.
- Không chỉnh màu toàn cục (color grading, ambient tint, shader màu nhân vật) cho mọi map; lỗi màu thì vẽ lại asset (mục 1a).
- Không lấp map bằng rừng bụi dày. Không tô tối bụi làm vách. Không tường vô hình trên cỏ trống.
- Không vẽ cây, bụi, prop dính vào nền (phải là sprite rời).
- Không gửi sheet nhân vật cũ cho ChatGPT (nó hay chép thiết kế cũ).
- UI không tự vẽ bằng code: ChatGPT vẽ hoặc cắt từ mockup.

## 13. Nguồn (đọc khi cần chi tiết)

- `docs/reference/art-direction/world-style-reference/world-style-bible-v2-chatgpt.txt`: Style Bible V2.0 (16/12), bảng màu theo vai trò, bảng nét, ánh sáng trong / ngoài nhà, checklist, prompt mẫu. **Chuẩn hiện hành.**
- `docs/reference/art-direction/world-style-reference/line-style-soft-edges-chatgpt.txt`: phân tích nét, Painterly Edge Control V1.1.
- `docs/reference/art-direction/world-style-reference/reference-game-{beach,library}-user.png`: 2 ảnh game tham chiếu.
- Lịch sử (không dùng làm chuẩn nữa):
  - `docs/reference/art-direction/vivid-chibi/vivid-chibi-style-pack-for-chatgpt.txt`: Vivid Chibi Fantasy V1.0, Color Bible cũ.
  - `docs/reference/art-direction/astral-kin-style-bible/astral-kin-style-bible-v1-chatgpt.txt`: Astral Kin Soft Cel V1.0 (thiết kế tộc vẫn dùng, hex / viền đã thay bằng mục 3, 5).
  - `docs/reference/art-direction/beach-tone/vivid-chibi-style-plan-chatgpt.txt`, `tong-mau-style-check-chatgpt.txt`.
- `docs/reference/art-direction/sweet-citadel-map/concept-match/v5-map2-density-chatgpt.txt`: mật độ cây / vách (V5.1, V5.2).
- `docs/reference/art-direction/sweet-citadel-map/concept-match/v51-art-quality-vs-refs-chatgpt.txt`: World Integration, so với 2 game tham chiếu, 8 việc ưu tiên.
- `docs/reference/art-direction/sweet-citadel-map/concept-match/redraw-vs-code-chatgpt.txt`: Asset-First, phân nhóm A / B / C, profile theo map, 10 bước.
- Luật kỹ thuật: `docs/map-design-rules.md`, `docs/sprite-rules.md` (V6.2, anim, cổ / đầu, VFX bằng particle / trail / shader), `docs/ui-layout-rules.md`.

## Sổ lỗi mỹ thuật

| Ngày | Lỗi | Nguyên nhân | Cách sửa / luật |
|---|---|---|---|
| 16/12 | Vẽ lại nền theo cửa sổ: ChatGPT trả cỏ vàng chanh (style cũ) ở 3 cửa sổ giữa map dù prompt ghi mã màu | Ảnh gửi đi còn nhiều cỏ cũ, ChatGPT bám theo | Sau mỗi vùng đo màu cả canvas (tỉ lệ điểm "lime" HSV), làm lại cửa sổ lệch; prompt ghi rõ "KHÔNG vàng chanh, cùng màu phần đã vẽ" |
| 16/12 | Prop vẽ lại trên nền key bị ChatGPT phóng / dời vật, viền cyan dính mép | ChatGPT không giữ toạ độ tấm prop | Tìm blob từng vật, khớp hộp vào hộp alpha gốc, giữ alpha gốc, vá điểm giống màu key hơn màu cũ (`Tools/sweet-citadel-v6-prop-sheet.py`) |
| 16/12 | Vệt nắng đi theo nhân vật như đèn, zoom là vệt nắng dịch | Vệt nắng neo theo camera (vị trí / cỡ tính theo khung nhìn) | Hiệu ứng không khí phải GẮN THẾ GIỚI: vị trí, cỡ, hướng cố định trên map; chỉ tự nhấp nháy / lắc tại chỗ. Kiểm bằng 2 mức zoom + đổi chỗ hero |
| 16/12 | Vụn kẹo đặt dọc mép đường bánh quy trông như đồ rơi từ quái | Decal nhiều màu, nhỏ, rải trong bãi quái | Bỏ; mép đường đều phải sửa bằng vẽ lại nền, không rải vật nhỏ màu sắc trong bãi quái |
| 16/12 | Cây / prop mờ đi khi hero đứng sau, người dùng không thích | Luật cũ ChatGPT P0-08 (14/12): làm mờ prop để hero dễ đọc | Cây / prop che hẳn hero (mục 8), tắt `SweetPropFade` + `PaintedOccluderFade` |
| 16/12 | Bóng đổ dùng màu "bóng trên nền" nhạt (#9F7F88) gần như biến mất trong game | Composite nhân màu: màu nhạt ở alpha 0,15–0,25 chỉ tối nền ~5–8 % | Bóng đổ dùng màu lõi của map; màu nhạt chỉ hợp khi vẽ thẳng vào asset |
| 16/12 | Hero sư tử có 2 ellipse ĐEN riêng (alpha 0,28 + 0,2), không theo màu bóng map, không có bóng đổ; quái thì có bóng FakeSun | `AstralKinDemo` tắt mọi renderer của hero cũ (kể cả sprite bóng FakeSun) rồi tự vẽ bóng riêng | Sư tử đăng ký blob vào `GroundShadowBlobs` (chiều cao = ảnh idle), bỏ 2 ellipse; mọi đơn vị trên map có profile dùng chung `UnitShadowShape` (mục 4) |
| 16/12 | Map 2 V5 rừng bụi dày, người dùng chê "nhiều quá" | Dùng bụi phủ kín làm vách | Mục 8: vách mỏng + rào, cỏ trống ~65–70 % |
| 16/12 | V5.2 bụi vách tô tối 0,85, "xấu cả map" | Làm vách dễ nhận bằng cách tô tối | Bỏ tô tối; vách = liền hàng + đủ cỡ, màu tự nhiên |
| 16/12 | Hero trông như sticker | Chi tiết dày hơn cảnh, bóng chỉ là vòng marker, vùng tối lạnh trên map ấm | Mục 4, 6, 10 (bóng, ám màu, vùng tối ấm, giảm chi tiết) |
| 16/12 | Vẽ lại hero "chỉ đổi cách tô" (Warrior sư tử V1.1) vẫn lệch thiết kế: mắt thấp ~5 px, tóc đậm / tím hơn, bờm / tai / ủng / hoa văn bị diễn giải lại (trung thành 9,05) | Chỉ gửi ảnh nguyên con cỡ nhỏ, ChatGPT tự hiểu lại chi tiết | Gửi kèm mảnh bản đã duyệt phóng 4x nearest (đầu, thân, chân), xin SỬA CỤC BỘ trên bản tô mới; đo mắt / cằm / nắm tay bằng lưới số hàng (V1.3: 9,59) |
| 16/12 | Duchess lẫn vào sân hồng | Cùng màu với sàn + hoa văn sàn nổi | Mục 5: tách bằng tương phản đường bao / vùng chân |
| 16/12 | Chuẩn `tong-mau.png` + Vivid cũ làm nét sắc, màu gắt, hero "sticker" so với game tham chiếu | Chuẩn style cũ | Đổi chuẩn sang 2 ảnh game tham chiếu, viết lại mục 3–5 (Style Bible V2.0) |
| 12/12 | Tóc Warrior bị kéo sang hồng | Color Bible áp lên màu nhận diện | Màu nhận diện theo thiết kế người dùng; Color Bible chỉ quyết bóng / viền / môi trường |
