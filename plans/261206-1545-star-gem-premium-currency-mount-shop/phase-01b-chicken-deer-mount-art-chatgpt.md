# Phase 01b: Art thú cưỡi gà (+ hươu nếu vẽ mới) bằng ChatGPT

## Context
**Đọc hết `docs/sprite-rules.md` trước (ghi rõ trong brief khi giao agent).** `Tools/build-mount-sheets.py` (SEAT, SCALE_MUL, CUT, build), `Tools/build-mount-rider-seated.py`, `Tools/build-mount-portraits.py`, `Assets/ArtLibrary/mounts/<folder>/`, `Resources/Sprites/mounts/<folder>/run.png`, `Resources/Data/mounts/<folder>.json`, chat ChatGPT "Thiết kế pet cưỡi" https://chatgpt.com/c/6b141e09-6d38-83ec-9c84-2edcd04e1ef6, `docs/reference/mounts/mount-designs-chatgpt.txt`.

## Overview
P2, pending, CÓ ĐIỀU KIỆN (Câu hỏi 1). Hươu: `moonblossom-stag` đã có đủ sheet -> mặc định KHÔNG vẽ lại. Gà: `galebeak-runner` là chim chạy, không phải gà; nếu người dùng muốn con gà thật -> vẽ mới. Song song phase 00.

## Key insights
- Quy trình mount đã chạy được (4 premium 06/12): sheet chạy 4 x 3, nền #00FF00, không aura trong sprite, chỉnh SEAT/cỡ theo ChatGPT chấm ảnh trong game.
- Thú thường phải trông "thường" hơn 4 premium (không giáp vàng, không hào quang) nhưng vẫn dễ thương; cỡ tầm boar/galebeak (~1,29H tính cả người cưỡi).
- Tài khoản ChatGPT theo `CLAUDE.md` / `docs/pending-tasks.md` (Tan Pham -> hết lượt thì tài khoản Plus kia; kiểm `/api/auth/session`).
- Review bằng ChatGPT (gửi ref + ảnh trong game) trước khi báo xong; tự xem ảnh ghép từng frame.

## Requirements
- Gà: concept (ChatGPT tự thiết kế theo lineup mount v4 + style game), duyệt -> sheet chạy 4 x 3 -> `Tools/build-mount-sheets.py build chicken` -> `Sprites/mounts/<folder>/run.png` + `Data/mounts/<folder>.json`; chân dung shop `portrait.png` qua `build-mount-portraits.py`.
- Người cưỡi ngồi: 6 class trên con mới phải đúng chỗ ngồi 4 hướng (`build-mount-rider-seated.py`, hướng lên theo mẫu `-up-solo-`).

## Related code files
Tạo: `Assets/ArtLibrary/mounts/<chicken-folder>/` (src + sheet), `Resources/Sprites/mounts/<chicken-folder>/{run,portrait}.png`, `Resources/Data/mounts/<chicken-folder>.json`.
Sửa: `Tools/build-mount-sheets.py` (thêm mount, SEAT/SCALE_MUL/CUT), `Rpg/MountRules.cs` (folder), `docs/reference/mounts/mount-designs-chatgpt.txt`, Sổ lỗi `docs/sprite-rules.md` nếu gặp lỗi mới.

## Implementation steps
1. Hỏi người dùng Câu hỏi 1. Nếu dùng galebeak làm "gà": bỏ phase này (chỉ đổi tên hiển thị nếu muốn).
2. ChatGPT: concept gà trong cùng chat thiết kế (kèm lineup mount + 1 premium để giữ chênh lệch), chấm >= 9.
3. Sheet chạy 4 x 3 (#00FF00), cắt + build; chỉnh SEAT theo ảnh trong game 6 class x 4 hướng.
4. Chân dung shop; ảnh ghép contact; ChatGPT review trong game, sửa P1.
5. Build từ bản sao, chụp `--mount N --mount-moving --mount-face dir`.

## Todo
- [ ] chốt Câu hỏi 1
- [ ] concept gà duyệt
- [ ] sheet + build + SEAT
- [ ] chân dung shop
- [ ] ChatGPT review trong game + tự xem từng frame

## Tests
Không có test hình; `dotnet test` Skills vẫn xanh (MountRules có folder mới). Kiểm `Resources.Load` đường dẫn đúng.

## Success criteria
6 class cưỡi gà 4 hướng không lệch chỗ ngồi, không cắt sai lớp; ChatGPT chấm >= 9; người dùng duyệt.

## Risks
Lệch tỉ lệ với người cưỡi (lỗi cũ "ngồi xổm trên mông"): dùng SEAT/CUT như premium, review hướng lên kỹ.

## Next
Phase 01 cắm id/folder vào bảng.
