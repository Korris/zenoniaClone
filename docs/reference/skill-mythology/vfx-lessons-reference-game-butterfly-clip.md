# Bài học VFX + ánh sáng từ clip game mẫu (19/12/2026)

Clip người dùng gửi: https://www.youtube.com/watch?v=H-JPPeRpgP4 ("Butterfly + Arcane Rhythm + Buttercup Bloom", 19 s, đúng game mẫu style của mình: bãi biển, cây dừa, cáo hồng). Skill: Arcane Rhythm (cast có thanh phím mũi tên) + Buttercup Bloom (hồi máu diện rộng). Claude xem từng khung 3 / 5 / 6 / 8,5 / 10,5 / 13 / 16 s.

## Họ làm gì

1. **Ánh sáng cả màn hình theo màu skill.** Lúc cast Arcane Rhythm cả màn ám hồng tím + vệt tốc độ trắng chéo từ mép màn hình; lúc Buttercup Bloom nổ cả màn ám xanh lá, mép tối nhẹ (vignette). Ánh sáng skill "nhuộm" thế giới chứ không chỉ nằm trên con quad.
2. **Nhịp nổ có rung hình ảnh:** đúng khoảnh khắc release có tách màu RGB (chromatic aberration) + loé sáng toàn màn rất ngắn. Chỉ 1 nhịp, không kéo dài.
3. **Vòng phép đất to, nét mảnh, sắc:** lục giác sao + vòng chia đoạn + rune quanh mép, trong mờ, phủ đúng cả vùng tác dụng. Đọc được phạm vi ngay, nhưng không che nhân vật (chỉ là nét).
4. **Một lõi sáng duy nhất:** quầng sáng nhỏ rất sáng (xanh trắng) ngay dưới chân caster, có bloom. Phần còn lại dịu hơn hẳn.
5. **Kết quả skill BIẾN THÀNH vật trong thế giới:** hồi máu = thảm hoa mao lương vàng mọc kín cả vùng + bướm bay lên, vẽ CÙNG style với map (pixel-painted), mỗi bông bật lên có nảy. Hoa ở lại vài giây, nền cỏ sáng xanh dưới từng cụm, rồi tàn theo từng cụm (hình cỏ 4 lá). Đây là "hình chính" của skill, đẹp vì là vật sống trong thế giới chứ không phải hình dán trôi nổi.
6. **Hạt nhỏ, nhiều, đúng chủ đề:** cánh hoa, bướm, lấp lánh nhỏ, không phải chấm tròn chung chung.
7. **Trình tự rõ:** cast (vòng phép vẽ dần + nhịp) -> release (loé + tách màu + nhuộm màn hình + vùng đất sáng bừng) -> nở (thảm hoa bật lên) -> ở lại (hoa + số hồi máu bay) -> tàn từng cụm.

## Áp dụng cho skill mình (vd. Inferno Crash)

- Lúc đáp / kết liễu: nhuộm cam ấm cả màn + vignette, 1 nhịp tách màu + loé ngắn (chỉ camera người cast), vệt tốc độ từ mép màn lúc nhảy.
- Vòng đất: vòng lửa rune nét mảnh sắc phủ đúng bán kính 3 ô (không mảng mờ đặc).
- Một lõi sáng cực mạnh đúng điểm kiếm chạm đất.
- Kết quả biến thành vật trong thế giới: mặt đất nứt dung nham phát sáng + lửa mọc lên từ đất (đứng thẳng, bập bùng, bật lên có nảy, cùng style map), ở lại 1-2 s rồi tàn thành tro / than theo từng cụm.
- Hạt đúng chủ đề: tàn lửa, than, vụn đá; không chấm tròn chung chung.
