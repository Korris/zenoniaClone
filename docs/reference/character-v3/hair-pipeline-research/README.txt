ChatGPT (Tay), 26/11/2026, chat "So sánh pipeline tóc RPG": https://chatgpt.com/c/6b08192d-6c14-83ec-ab5d-deef51d8707b
Hỏi: game chuyên nghiệp (RO, MapleStory, Trickster, Spine, 3D->sprite, 3D) xử lý tóc thế nào; team nhỏ dùng AI nên chọn hướng nào.
Tóm tắt trả lời:
- RO: thân/đầu/mũ/vũ khí sprite riêng, file ACT giữ neo + layer từng frame; đổi tóc = thay sprite đầu, màu = palette; đầu dùng lại qua nhiều frame thân.
- MapleStory: đầu, mặt, tóc trước, tóc sau, tóc dưới mũ, ghép theo anchor + bảng z-order.
- Spine: head/hair bone, slot tóc trước/sau, draw order theo keyframe, đổi skin/attachment.
- 3D->sprite / 3D: mesh tóc gắn skeleton.
- Lỗi gốc của mình: AI vẽ lại cả người mỗi frame (đầu không nhất quán), Python đang sửa hậu quả.
- Chấm: Paper doll cải tiến 9.5, Paper doll + rig cục bộ 9.5, 3D->sprite 8, 3D thật 7, Full Spine 8 hướng 6.5, paper doll hiện tại 5.5. Spine không tự tạo góc nhìn 8 hướng; rig FK Warrior đã gặp lỗi khuỷu tay chéo + áo choàng.
- ĐỀ XUẤT "Hybrid Paper Doll V2": thân frame-by-frame như cũ; ĐẦU MASTER cố định (5 hướng gốc, mirror), không co giãn đầu/tóc theo frame, chỉ dịch X/Y + xoay nhẹ theo neo cổ; tóc tách TRƯỚC/SAU vẽ trên khuôn đầu master (5-8 sprite mỗi layer mỗi kiểu); mũ/vũ khí là attachment; metadata từng frame (headAnchor, headRotation, hand sockets, order override) do Python tạo + duyệt bằng editor, Unity chỉ đọc; màu tóc bằng palette shader (grayscale/mask -> 4 cấp); rig cục bộ cho đuôi tóc / áo choàng.
- Layer: 0 tóc sau, 10 áo choàng sau, 20 tay/vũ khí xa, 30 thân, 40 đầu trọc, 50 tóc trước, 60 mũ, 70 tay/vũ khí gần (override theo hướng/frame).
- Bước 1: Master Head Library + Attachment Editor, prototype Warrior đủ 8 hướng, nhiều tóc/mũ/vũ khí, rồi mới áp cho 5 class còn lại.
