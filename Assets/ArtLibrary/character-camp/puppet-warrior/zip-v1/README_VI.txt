CCP_WAR • P1–P3 • 768 × 768

Key/ chứa 22 PNG, tương ứng 17 lớp hoạt động. Giữ khung, không trim. Chỉ lấy đúng RGB (0,255,0) làm alpha 0 trước khi nén/lọc. Để tránh viền xanh khi dùng Bilinear, lan màu cạnh nhân vật vào RGB của pixel đã trong suốt, vẫn giữ alpha 0. Không áp ngưỡng rộng.
CCP_WAR_Rig.csv và .json ghi toạ độ pixel từ trái trên. Trong CSV, tips_xy dùng x:y và phân tách các điểm bằng |. Xếp từ 0 ở sau tới 16 ở trước. Chọn các dòng rest=1. Mỗi lần chỉ bật đúng một Eyes và một Mouth. Dùng thứ tự draw_order riêng, không xếp theo số file.

Root (384,691.2) → Hips (399,419) → Chest (405,403). Chest đi cùng Torso, chỉ áp chuyển động ngực một lần. Hips cố định. Tạo xương trống trước rồi gắn các phần hiển thị theo bảng, tách danh sách vẽ khỏi cây xương. Bàn tay là parent của xiên dù được vẽ sau xiên. Tay sau bị che hoàn toàn ở tư thế nghỉ, phần này được dựng bù để lộ một phần khi cử động.

Cách ghép uGUI
Root có kích thước 768 × 768, pivot (0.5,0.1). Với các Image là con trực tiếp của Root, kích thước 768 × 768, anchorMin = anchorMax = (0,1), pivot = (x/768, 1-y/768), anchoredPosition = (x,-y). Nếu tất cả đều dùng pivot Root thì đặt cùng anchor (0.5,0.1) và anchoredPosition zero, dùng xương ngoài để xoay quanh điểm đúng. Tránh áp cả hai cách. Chỉ scale cả nhóm một lần.
Khi tạo cây xương, vị trí local của điểm con so với cha ở tư thế nghỉ là (xCon - xCha, yCha - yCon). Tính pose trên cây này rồi đưa vị trí góc xoay đã tích luỹ về các Image cùng cấp. Điểm nắm (496,300), local so với pivot Hand là (33,26) trong Unity. Ảnh đã có góc xiên khoảng 28° nên góc xoay tương đối lúc nghỉ là 0°.

Ràng buộc
- Base gồm gỗ và kiếm, giữ đứng yên. Base được vẽ trước Cape. Mép áo đã cắt theo kiếm. Khi deform Cape, ghim cụm quanh kiếm (x=146–265, y=380–480) và giữ dải tiếp xúc ủng. Chỉ thả phần tà tự do 2–4 px ở khung 768. Không xoay nguyên tấm áo.
- Gốc đuôi khuất sau áo. Giữ điểm gắn theo hông, cho chóp chuyển động. Tóc chính nằm trong Head, Hair là tóc mái và lọn trước. Ghim vùng chân tóc và giới hạn dịch chuyển gần mắt. Tách tai theo trái/phải của người xem.
- Các phần vẽ bù dành cho dao động nhỏ trong góc máy hiện tại. Không dùng để tháo hẳn áo hay duỗi tay tối đa. Tránh xoay cứng cả thân. Hạn chế phơi đường ghép ở vai và cổ tay khi làm IK.
- Rotation.png là hai mẫu kiểm tra offline, chưa phải clip Unity. Thử góc tương đối hai chiều cho đầu 3°, tóc 1°, tai 5° và 4°, đuôi 4°, bắp tay 6°, cẳng tay 6°, bàn tay 3°, xiên 11°. Chưa kiểm toàn bộ timeline hoặc biến dạng lưới trong game.
- Expressions.png lần lượt ghép Eyes/Mouth 0/0, 1/0, 2/1, 3/2. Rest.png được ghép lại từ PNG đã xuất, so RGB với Master 0 pixel khác.

Đo giao nhau qua đường cắt tại khớp, đơn vị px. Không phải độ dày tối thiểu của toàn bộ viền.
Đầu–cổ dọc x=399 33. Vai–tay dọc x=349 30. Khuỷu ngang y=346 20. Cổ tay ngang y=326 16. Tóc–đầu dọc x=392 31. Gốc đuôi–áo che hông ngang y=365 36. Áo–vai dọc x=377 32.
