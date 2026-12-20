# Quy chuẩn mỹ thuật cho thế giới 2D

## Mục tiêu ở kích thước chơi

Người chơi nhận ra nhân vật, hướng mặt và hành động của quái trong một thoáng. Nhìn xuống chân phải thấy nhân vật đang đứng trên cát, chạm cỏ hay sát mép nước. Đánh giá bằng khung hình ở camera chơi thật trước khi phóng to sprite.

### Nét và khối

| Thành phần | Giữ rõ | Giảm cạnh tranh với mắt người chơi |
|---|---|---|
| Warrior | Hướng mắt, đường bao tóc, vai, gấu áo, bàn chân | Các vệt sáng lẻ trên lông, nếp áo và phụ kiện nhỏ |
| Quái | Dáng tổng thể, nét mặt và tư thế báo đòn | Nét đen ở chi tiết bên trong và chấm sáng trên mọi bề mặt |
| Cây, đá, đồ trang trí | Gốc chạm đất, mặt sáng của cụm lá, cạnh chắn đường | Từng gân lá, vệt trắng nhỏ và viền đen đồng loạt |
| Nền | Vùng đi được, đường bờ và lớp che phía trước | Tương phản của hạt cát, họa tiết lặp, đường nối mảnh |

Khi vẽ mới, chia khối thành ba mảng chính gồm tối, màu nền và sáng. Dành mức sáng thứ tư cho điểm nhấn như mắt và kim loại. Giữ chuyển sắc mềm trong từng mảng. Ở khung hình cao khoảng 930 px với Warrior cao khoảng 150 px, thử nét ngoài 1–2 px và nét trong mảnh hơn. Kiểm tra bóng dáng ở cả bốn hướng. Tránh viền đôi tại chỗ ghép tóc, mặt, tay và thân.

## Sunshore ban ngày

### So nét quái trong bản thử

- F6 dùng cảnh và Warrior của F8 với bộ quái Anime RPG riêng. Trên Sunshore, dùng Shift + F6 để chọn Archer khi chơi offline. Ngoài Sunshore, F6 vẫn chọn Archer.
- F7 dùng ảnh gốc. F8 dùng bộ quái vẽ lại. F9 giữ phép so sánh cũ giữa ảnh gốc và bộ mềm.
- Chạy `python Tools/build-sunshore-anime.py` để tạo lại bộ F6 trong `monsters/sunshore-anime` từ `monsters/sunshore-painted`. Giữ nguyên kênh alpha, ô khung và điểm neo. Dùng `./Tools/preview-sunshore-painted.ps1 -Anime` để đối chiếu, rồi chạy `./Tools/play-sunshore-presets.ps1 -Preset Anime -Wildlife` để xem khi di chuyển.

| Vai trò | Màu tham chiếu | Cách dùng |
|---|---|---|
| Viền chung | `#724840` | Nâu ấm cho nét ngoài Warrior và quái. Pha màu vật thể vào nét bên trong. |
| Bóng tiếp xúc | `#684F59` | Tập trung ở đế giày, chân quái và chân vật thể. |
| Bóng đổ | `#73594E` | Bóng trên cát lệch phải, chếch lên khoảng 8° theo trục thế giới. |
| Nắng trên cát | `#FFEBCC` | Kem ấm ở vùng sáng. Giữ đủ tương phản để đọc đường bờ. |
| Cây lá | `#8B9853` | Mốc olive cho các cụm lá lớn. Dành xanh sáng cho ngọn hứng nắng. |
| Ánh hắt mặt biển | `#A8DCE5` | Xanh nhạt ở phía gần nước, giảm dần khi đi sâu vào bờ. |

Màu trong bảng là mốc phối màu. Khi chuyển sang vùng khác, chọn lại màu hắt và bóng theo vật liệu địa phương. Kiểm tra cả nhân vật sáng màu và tối màu dưới cùng nguồn sáng.

### Ánh sáng và chuyển động F8

- Lấy hướng bóng và độ dài từ `FakeSun` và `SunshoreShadowProfile`. Vùng râm dưới tán dừa được ước lượng bằng hình elip theo kích thước tán và hướng đổ bóng. Dùng vùng đậm nhất khi các tán giao nhau. Làm dịu chuyển tiếp theo thời gian trên nhân vật và quái.
- Ánh sáng trên cây, nhân vật và đất dùng chung trường mây trôi. Cây trong vùng sáng hơi ấm, trong bóng hơi lạnh. Giữ HUD, thanh máu và nhãn tên độc lập.
- Dùng một nhịp gió `SharedWindGust` thổi sang phải cho tán dừa, cỏ, lá bay và lớp tóc, lông cổ, áo choàng của Warrior khi đứng yên ở hướng có mặt nạ chuyển động. Giữ mắt, chân và các điểm ghép tay ổn định.
- Cỏ sát chân người chơi nghiêng theo hướng đi ngang hoặc tách sang hai bên khi đi dọc. Giữ gốc tại chỗ, cho ngọn trở về chậm hơn lúc bị ép. Đá, vỏ sò và vật cản giữ nguyên.

### Sinh vật và dấu vết trên bãi biển

- Chạy `./Tools/play-sunshore-presets.ps1 -Wildlife` để xem Sunshore 1 ở F8, bật chế độ miễn sát thương và để quái di chuyển. Khi cần xem lại nét tĩnh, bỏ tham số này để về F7 với quái đứng yên.
- Dấu chân xuất hiện theo quãng đường trên cát. Cua để lại cụm vết nhọn, quái nhảy để lại hai dấu cạnh nhau. Quái lơ lửng không in dấu. Bụi chỉ xuất hiện trên cát khô. Bọt ở mép nước phủ thấp ngang giày.
- Sinh vật nhỏ là cảnh nền, không có thanh máu, va chạm hoặc phần thưởng. Cua tránh người chơi, hải âu rời chỗ đậu khi người chơi lại gần, bướm lượn quanh hoa, đàn cá hiện dưới nước.
- Bản thử F7 dùng chung sinh vật, dấu chân cát, gió và chuyển động cỏ với F6/F8. Dùng `./Tools/play-sunshore-presets.ps1 -Preset Sharp -Wildlife` để xem. Khi đổi từ F8 về F7, kiểm tra sinh vật vẫn di chuyển, nền và nhân vật về màu gốc, lớp đá mới, ánh sáng bổ sung, bụi và bọt phủ giày biến mất. Tham số game `--sharp-static` tắt phần thử nghiệm ở F7 cho lần chạy đó.

## Kiểm tra trước khi duyệt

1. Giữ cùng camera, hướng nhìn và skin. Đổi F7 → F8 → F7 tại một điểm. So nét, màu, bóng và vị trí các lớp. F9 chỉ đối chiếu quái.
2. Ở Sunshore 1, xem bờ biển tại `36,56` với `--zoom 116`. Thử đi từ `47,56` sang trái qua cụm cỏ. Xem vùng tán dừa ở `47,65` và kiểm tra thêm Sunshore 2 ở `63,56`. Chờ qua một cơn gió.
3. Xem idle, chớp mắt, quay ngang, chạy và tấn công. Kiểm tra vị trí bóng chân và các phần bị che khi đứng trước và sau cây. Đổi map và kiểm tra không còn hiệu ứng cũ.
4. Dùng [quy tắc tách ảnh F7/F8](map-design-rules.md) cho mọi thay đổi sprite. Các công cụ hiện có gồm `Tools/soften-sunshore-warrior.py`, `Tools/soften-sunshore.py` và `Tools/soften-sunshore-map.py`. Chạy lại từ PNG gốc khi cần sửa màu hoặc nét.
