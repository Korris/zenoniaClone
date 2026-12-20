# Sweet Citadel 2 (Royal Sugar Palace) — báo cáo

## Đã làm
- Tool `Tools/build-sweet-citadel2-map.py` (mới): cắt canvas 3072x6144 thành 2x4 chunk 1536 px + minimap; rows từ canvas; prop từ `placements.csv` (số -> tên theo existing-props-sheet); thêm 676 bụi / hoa đọc mật độ từ overview (CSV thưa hơn concept: viền bụi dày + luống hoa); bãi quái = hộp quanh quái trong CSV, co lại tránh decor; flood fill; ảnh kiểm `Tools/data/sweet-citadel-v4/map2/game/{collision-overlay.png,composite-preview.jpg,report.json}`.
- Code: `SweetCitadel2Map.cs` (mới), `SweetCitadelMaps.cs` (mới: `ISweetCitadelMap`, `SweetCitadelMaps.Is`), `SweetCitadelPropData.cs` (`castleHook`, `group`), `SweetCitadelDecor.cs` (vẽ hook lâu đài, ẩn bản tạm), `SweetAmbientLife.cs` (vùng cánh hoa theo map), `SweetCitadelAmbience.cs`, `MapUnitScale.cs`, `FakeSun.cs`, `Monster.Ai.cs`, `MapRegistry.cs`, `MapSpawnTable.cs`, `SweetCitadel1Map.cs` (portal hành lang đông -> map 2).
- Data: `Resources/Data/maps/sweet-citadel2-props.json`, `Sprites/village/tiles/sweet-citadel2-ground-*`.
- Test: `SweetCitadel2MapTests.cs` (mới), `SweetCitadelMapTests.cs` (đếm portal).
- Chụp: `Tools/capture-sweet-citadel2.ps1`, ảnh `plans/reports/sweet-citadel2-v4/`.

## Số liệu
- 3.595 ô đi được, 0 ô cô lập. 24 prop chặn chân, 885 decor (CSV + ~680 bụi / hoa từ overview), lâu đài castle-v4 + 2 trụ hồng.
- Quái (hộp trong đa giác fields-from-art): Golem 8 (5,16,7x10), Macaron 8 (4,51,10x11), Knight 10 (29,53,12x11), Duchess (25,28).

## Kiểm tra
- ZenoniaNet 999/1003: 5 test map 2 đạt; 4 lỗi có từ trước (2 Taurus NPC; 2 test map 1 do `sweet-citadel1-props.json` đang sửa dở, chưa commit, bàn trà 87,44 vs test 65,44).
- ZenoniaSkills 883/883.
- Build `E:\zbuilds\sweet-citadel2\Zenonia.exe` qua (2 lần đầu Unity hết bộ nhớ khi nạp Resources).

## Cập nhật 23:40
- Đã nối castle-v4 (base / top, chân theo alpha, cầu thang x23-26 y13-17 xuống sân boss), trụ hồng P19/P20, cắt lại chunk theo canvas có đường đông, bãi theo fields-from-art.json. Build lại, chụp lại 17 ảnh.

## Còn dở
- Cổng đông Archbaker Chronos: đường mở tới mép (x47 hàng 39-41), chưa có portal.
- Zone server Linux chưa build: máy thiếu module Linux Dedicated Server.
- Map 1 vẫn V3: portal nối hành lang đông (116,39), không phải (68,70) của V4.
- Sân bàn cờ có mối nối / lệch pha trong canvas (lỗi nền).
