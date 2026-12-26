M11 • RIDER RIG 2×
Các file cùng tên ở thư mục gốc thay cho bản V1. Back và Rider nền #FF00FF. Front nền trong suốt, giữ RGB từ Back.
Để giữ viền mềm khi đưa vào game, dùng Back và Rider trong Unity_RGBA với Front ở thư mục gốc. Các file trong Unity_RGBA đã có alpha, không cần tách màu. Chỉ nhập một bộ Back và Rider.
Mỗi ô 640 × 640 px. Pivot chuẩn hóa (0.5, 0.1125). Dùng PPU gấp đôi V1 nếu giữ nguyên scale. Dùng cùng PPU và transform cho ba lớp. Giữ nguyên kích thước khi nhập, tránh giảm cỡ atlas xuống dưới 2560 px.
Back → Rider → Front. Hai lớp thú đồng bộ frame. Bốn hàng Down / Up / Left / Right. Rider 2 × 2, cùng thứ tự đọc từ trái sang phải rồi xuống hàng.
Check_4Classes gồm Mechanic, Battlemage, Archer, Cleric lần lượt từ trên xuống, mỗi hàng một frame khác nhau. Check_Motion gồm Walk bên trái và Idle Cute bên phải. Check_V3 gồm bản tham chiếu vẽ liền ở trên và bản ba lớp ở dưới. Check_Edges_200pct là ảnh cắt phóng 200% để xem pixel.
Rider_Rig.json lấy tọa độ pixel từ góc trên trái mỗi ô. Chỉ số hàng, cột bắt đầu từ 0. Rider_Rig_Guides.png đặt chồng lên một sheet Rider 1280 × 1280.
