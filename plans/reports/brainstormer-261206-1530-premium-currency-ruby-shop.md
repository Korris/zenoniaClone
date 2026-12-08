# Brainstorm: Ruby (tiền nạp) + shop skin — 06/12/2026

Người dùng: "muốn người dùng bỏ tiền mua vật phẩm hiếm... đầu tiên 4 skin pet xịn, 2 skin pet gà và hươu bán 50k vàng, có nên cho nạp mua ruby?"

## Kết luận
CÓ làm ruby, với 4 luật: ruby trên server gắn account, không trade, không đổi ra vàng; đồ ruby khoá account; ruby chỉ mua cosmetic (0 chỉ số); chưa bán gacha bằng tiền thật.
Rủi ro lớn nhất: giấy phép G1 (NĐ 147/2024, thay NĐ 72/2013) trước khi thu tiền người chơi VN. Indie: đi qua nhà phát hành có giấy phép hoặc lập công ty xin phép.

## Code hiện có
- Vàng: PlayerState.Gold; server-api item-validation.js / inventory-ops.js; zone trừ vàng (ServerInventoryActions.cs: PotionBuy/PetBuy/GearBuy/BallBuy); trade vàng trade-move.js.
- Gacha pet account-level (tickets, crystals, urShards, pity) — không bán.
- Mount shop 4 Legendary 150k G (+50 % tốc) chưa commit, offline; server-api đang xoá `mounts` khỏi save.
- Thiếu: hệ skin pet/mount, pet gà/hươu, ví ruby, IAP, receipt verify, ledger, refund.

## Kinh tế
- Vàng = tiến trình (potion, gear, mount, gà + hươu 50k G). Ruby = cosmetic xịn (4 skin premium). Pet Crystals giữ là tiền gacha kiếm được.
- Không cho ruby -> vàng (RMT, rửa tiền thẻ ăn cắp, Điều 57 NĐ 147 cấm mua bán vật phẩm ảo giữa người chơi).
- Mount +50 % tốc giữ giá vàng (bán ruby = P2W).
- Ruby miễn phí ít (quest, event, điểm danh), ledger tách ruby nạp / miễn phí.
- Tỉ giá 100 đ = 1 ruby. Gói: 20k=200 | 50k=500+25 | 100k=1000+100 | 200k=2000+300 | 500k=5000+1000; lần nạp đầu mỗi gói x2. Apple bậc giá cố định có thể lệch.
- Shop đầu: 4 skin premium 990 ruby (~99k đ) mỗi cái, combo 3.290. Gà + hươu 50.000 G (cần cân lại theo tốc độ kiếm vàng).

## Nền tảng / thanh toán
- Google/Apple: đồ số trong app bắt buộc billing store, phí 15 % (dưới 1 triệu USD/năm) rồi 30 %, cấm dẫn ra thanh toán ngoài (trừ vài thị trường).
- PC/web: SePay/VietQR (phí thấp, webhook, dễ nhất), PayOS/VNPay/MoMo/ZaloPay 1-3 % (hợp đồng doanh nghiệp), Stripe/2C2P thẻ quốc tế; Steam 30 %.
- Server verify mọi giao dịch (Google Play Developer API + RTDN/Voided; Apple App Store Server API + Notifications V2; webhook có chữ ký). Unique orderId chống cộng đôi; hoàn tiền thu hồi ruby; giới hạn nạp tài khoản mới.
- Dưới 18 tuổi giới hạn giờ chơi (báo chí: 60 phút/game/ngày, chưa kiểm văn bản gốc).

## Phase kỹ thuật
- P0: ruby + ruby_ledger (append-only) trên Mongo, ownedSkins, lệnh SkinBuy/SkinEquip theo mẫu PetBuy; đưa mount lên server.
- P1: hệ skin (data, art ChatGPT, chọn skin, đồng bộ snapshot) — test bằng ruby admin cấp.
- P2: thanh toán PC/web SePay trước, mobile Unity IAP sau, xử lý refund.
- P3: UI ruby trên HUD, tab Ruby, xác nhận mua, lịch sử nạp (art ChatGPT).
- P4: tool admin, đối soát, công khai tỉ lệ nếu bán gacha.

## Câu hỏi chưa giải quyết
1. "Skin pet" là pet đồng hành hay mount (pet cưỡi)? Gà/hươu là pet mới hay skin?
2. Gà/hươu thuộc 4 skin premium hay 4 + 2 = 6?
3. 50k vàng = 50.000 G trong game?
4. Phát hành: PC/web, Google Play, App Store? VN hay quốc tế?
5. Đã có pháp nhân / G1 hay qua nhà phát hành?
6. Có ruby miễn phí? 7. Sau này bán gacha bằng ruby? 8. Mount 150k G giữ giá vàng?

Nguồn: luatvietnam.vn (vật phẩm ảo từ 25/12/2024; G1), nhandan.vn (cấm mua bán vật phẩm ảo giữa người chơi), luatvietan.vn (giấy phép G1), vietnamnet.vn, vnreview.vn.
