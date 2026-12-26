CCP_WAR • P4c • Master v2
Dùng toàn bộ Key/ và bảng rig mới. 25 PNG, 20 lớp hiện cùng lúc. Mỗi lớp RGB 768×768, loại chính xác RGB(0,255,0) trước khi scale, nén hoặc lọc. Giữ nguyên khung. Không trim. Ráp từ draw_order nhỏ đến lớn, mỗi nhóm Eyes/Mouth chọn một trạng thái, mặc định rest=1. Tên số chỉ là ID. Tọa độ px từ góc trái trên, y tăng xuống. Root (384,691.2), pivot Unity (0.5,0.1). Điểm nắm xiên (496,300).

Trong uGUI dùng các Image cùng kích thước, cùng gốc khi nghỉ. Nếu dùng pivot từng lớp, đặt vị trí pivot tương ứng thay vì đưa mọi pivot về cùng một điểm. Tách hierarchy xương khỏi thứ tự vẽ bằng các Image cùng cấp và áp ma trận xương từ rest. Cột parent mô tả liên kết xương. Hips đứng yên. Chest ở (405,403) điều khiển thân trên như rig trước.

03_Torso đã thay nền áo trắng bằng navy, vùng xử lý mở rộng 14 px mỗi phía trong phần bị che. 04B_CapeBack là vạt xa đặt sau tay trái. Ghim theo đùi tại chỗ tiếp xúc găng và ghim mép dưới như cũ. 04_Cape vẫn ở trước tay cầm xiên. Không giữ lại bản 04 hay 12 cũ.
12_ArmBack (vai) → 18_ForearmBack (khuỷu, vòng vàng) → 19_HandBack (cổ tay, găng). Các lớp có phần vẽ chồng. Găng nằm trên gối xa, sau tay cầm xiên. Không xoay theo xiên.

Chuyển động đề xuất • BackArmMotion.csv
Góc dương ngược chiều kim đồng hồ trên màn hình. Nội suy smoothstep giữa các mốc. Tham số vai là độ lệch bổ sung tính trong khung ảnh sau khi lấy 65% dịch chuyển vai do Chest (bao gồm nhịp thở và nghiêng). Góc găng là góc tuyệt đối tương đối với hình nghỉ, không cộng góc từ cẳng tay. Khi chọn, pha vào đường react trong 0.12 s rồi pha về idle đang chạy từ 0.82 đến 1.20 s, không reset idle.
Khóa điểm chạm ngón F=(518,414) theo Hips. Với góc găng a, đích cổ tay W=F−R(a)·(33,36), R trong tọa độ ảnh dùng góc −a. Giải IK hai đoạn từ vai đến W theo chiều gập khuỷu hướng xuống, chọn nghiệm gần khuỷu nghỉ (449,361). Chiều dài lần lượt sqrt(2146), sqrt(1585) px. Không co giãn, đặt góc local của găng bù lại góc cha để đạt a. Nếu không dùng IK, có thể giữ nguyên cả tay sau ở rest theo Hips. Mục tiêu trượt đầu ngón dưới 1 px master.
QA/ gồm ảnh thử offline, hạ −15° / xiên −19°, nghỉ, nâng +8° / xiên +10° (góc tổng từ rest). Ảnh thử xoay tay trước quanh vai, giữ tay sau tại rest, đổi biểu cảm khi nâng. Chưa mô phỏng các chuyển động phụ và nội suy trong Unity.
