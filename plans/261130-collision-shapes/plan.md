# Collision theo hình vật (prop shapes) thay ô vuông — 30/11/2026

Người dùng: "collision đang là các ô vuông chứ không uốn tròn theo sprite... đồ vật hình tròn nhưng lại bị cấm đi cả 1 ô vuông".

## Trước đây
- `TileMapBase`: lưới `solid[]` từ rows + `BlockTiles` cho footprint prop (`PropDef FootW x FootH`) và NPC. `RectBlocked` (hộp chân hero 10 x 8) và `Move` (quét từng trục 1 đơn vị) chỉ xét ô.
- Client (dự đoán `LocalHeroPredictor`) và zone server (Unity headless) chạy CÙNG `HeroController` / `Monster` / `TileMapBase`, nên đổi va chạm ở `TileMapBase` là đổi cả hai. server-api (node) không có va chạm.
- Nav: `TileNav` BFS 4 hướng trên `IsSolidTile` + `ClearPath` bằng `RectBlocked`; quái đuổi thẳng bằng `Move`; spawn / save / portal kiểm `RectBlocked` / `IsSolidTile`.

## Thiết kế (đã làm)
1. Địa hình (vách, nước, tường, NPC) giữ lưới ô.
2. Prop có shape riêng theo loại: `PropShapeDef` ellipse (vật tròn: thân cây, đá, pha lê, bia, cột, đèn, thùng, giếng, lửa trại, tháp đổ...) hoặc box (tường, rào, nhà, lều, vách, cầu thang, thùng gỗ vuông...). Đơn vị ô, gốc = giữa footprint, đáy hàng footprint.
   - Gợi ý tự động: `Tools/suggest-prop-collision-shapes.py` đọc alpha > 0,7 ở dải đáy 0,4 ô của PNG (cây: hàng hẹp = thân; vật khác: thân rộng), ellipse sâu 0,55 x rộng; ghi `PropCollisionShapesGenerated.cs`.
   - Chỉnh tay: `PropCollisionShapeOverrides.cs` (thắng bảng sinh). Đã chỉnh fhFence (thanh rào mảnh), fhTent, fhCampfire.
   - Mọi shape nằm TRONG footprint cũ => không chặn thêm ô nào (đường, cầu thang, cầu vẫn trống; test `NoMapBlocksMoreThanItsOldTileFootprints`).
3. `MapCollisionShapes`: shape theo toạ độ thế giới, spatial hash theo ô (CSR), rect-vs-ellipse (co trục y thành hình tròn), rect-vs-box, pháp tuyến bề mặt.
4. `Move` (TileMapBase.Move.cs): bước bị shape chặn (không phải địa hình) thì trượt theo tiếp tuyến cùng độ dài, phía vẫn đi theo hướng bấm; nếu còn vướng (góc hộp) thì nhích ngang 1 đơn vị ra khỏi shape. Đẩy thẳng vào tâm (|tiếp tuyến . hướng| < 0,05) thì dừng. Địa hình giữ như cũ.
5. Nav: `IsSolidTile` = địa hình, hoặc hộp chân hero đặt giữa ô chạm shape. BFS / click-to-move / bot vẫn đi vòng prop; ô góc tán cây / quanh thùng thành đi được.
6. Map vẽ liền (làng Willowbrook V8, Aurelith, không có MapProp): `RoundIsolatedSolids("T", 3, 3)` biến các đảo ô `T` nhỏ đứng riêng (cột đèn, cây, bồn hoa) thành ellipse ở hàng chân; các ô phía trên thành đi được.
7. Overlay: F9 / `--solids` vẽ ô địa hình đỏ, shape xanh lơ, ô chỉ nav chặn cam nhạt (8 px / ô).

Chưa làm polygon xoay (YAGNI: ellipse + box đủ cho prop hiện có).

## File
- Mới: `Assets/Scripts/Maps/{PropShapeDef,PropCollisionShapeOverrides,PropCollisionShapesGenerated,MapCollisionShapes,TileMapBase.Move,TileMapBase.PaintedSolids}.cs`, `Tools/suggest-prop-collision-shapes.py`, `Tests/dotnet/ZenoniaNet.Tests/PropCollisionShapeTests.cs`.
- Sửa: `TileMapBase.cs`, 11 map dùng `BlockPropFootprints`, `TauWillowbrookVillageMap.cs`, `AurelithCapitalMap.cs`, `WorldBuilder.cs` (overlay).

## Trạng thái
- [x] Engine + dữ liệu + test (Net 673/675, 2 TaurusMap cũ; Skills 819/819; Swarm build OK)
- [x] Build + ảnh Frost Hollow (xem pending-tasks)
- [ ] Người dùng test online: PHẢI deploy lại zone server cùng client (client cũ + server mới / ngược lại sẽ giật vị trí gần prop).
- [x] 01/12: bo tròn góc lồi địa hình (1/4 hình tròn bán kính nửa ô, `TileMapBase.RoundedCorners.cs`, tự tính từ lưới ô; Move trượt quanh góc; nav không đổi; test `RoundedTerrainCornerTests`; ảnh `visuals/fh-corners-*`).
