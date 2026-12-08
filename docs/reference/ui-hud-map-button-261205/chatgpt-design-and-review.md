# Nút World Map + zoom minimap (05/12/2026)

Chat ChatGPT (Tan Pham): "Thiết kế minimap HUD" https://chatgpt.com/c/6b13a529-63b4-83ec-a550-cdaad8da4336

Người dùng: "khó hiểu vậy, thôi ko cần gắn nút M ở đó đâu, làm UI/UX nào dễ hiểu hơn đi" (badge "M" góc dưới trái minimap).

## Thiết kế ChatGPT tự chọn (tóm tắt)

- Bỏ badge M trên vòng; phím M vẫn chạy.
- Nút "World Map" (icon bản đồ gấp + chữ) ngay dưới minimap, rộng bằng minimap, cao 30, cách 5; gợi ý phím M nằm TRONG nút, chỉ PC.
- Nút "+" thay bằng 1 nút tròn kính lúp chứa + / − (36, vùng bấm 44), theo hành động kế tiếp (3 mức zoom xoay vòng).
- Bấm / tap minimap vẫn mở bản đồ lớn.
- Mockup: `map-btn-mockup-chatgpt-1.png` (bản đầu, chưa khớp thông số, ChatGPT tự nhận), `map-btn-mockup-chatgpt-2.png` (bản chốt).
- Sheet asset: `Assets/ArtLibrary/ui/ro-soft-hud/src/ro-hud-m-map-button-chatgpt-1.png` -> `Tools/ui-ro-soft-sheets/ro-hud-m-map-button.json`.

## Review 1 (bản v1/v2 trong game): 9,5/10

Khớp mockup 96 %, style 94 %, PC 97 %, mobile 92 %, nhận biết 98 %. Cần sửa (đã sửa hết):
1. Nút World Map sát nhãn đỏ WANTED: PC hở 6-8, mobile 4-6 (đo tới nhãn đỏ, không phải thẻ).
2. Chữ World Map ExtraBold hơi bết: về Bold.
3. Ô phím M chìm trên nút xanh: tối hơn 15-20 %.
4. Padding 8-10, icon-chữ 6, chữ-ô M 8.
5. Mobile: vùng bấm nút 44, mở rộng về phía minimap.
Giữ: nút zoom 36 / 44, vị trí, asset, rộng bằng minimap, mobile đè đáy vòng 6, đổi +/− theo hành động kế tiếp. Không thêm chữ Zoom / x1 x2 / hướng dẫn thường trực.

## Review 2 (v3): 9,8/10 "APPROVED — Production Ready"

Khớp mockup 99 %, style 98 %, PC 99 %, mobile 98 %, nhận biết 99 %. Không còn lỗi thị giác. Nhắc kiểm kỹ thuật: vùng bấm zoom ưu tiên hơn vùng bấm World Map khi chồng (đã làm: zoom là sibling sau cùng), +/− đúng ở cả 3 mức (đã chụp), vùng 44 trên máy thật (chưa thử).
