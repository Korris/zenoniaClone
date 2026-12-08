# Phase 00: Mount lên server + ví Star Gem + ledger

## Context
- `server-api/src/services/account-service.js` (write: rev + reqId + `findAccountTamper` + ledger), `src/rpg/account-validation.js` (zod AccountState), `src/rpg/item-validation.js` (SaveData, strip), `src/routes/internal-routes.js`, `src/db/indexes.js`.
- `Assets/Scripts/Net/Server/ZoneAccountQueue.cs`, `ZoneApiHttp.cs`, `ServerInventoryActions.cs`, `World/PlayerRpg.Account.cs`, `Rpg/Account/AccountPets.cs`, `Rpg/Account/AccountState.cs`.
- `Rpg/MountRules.cs`, `Rpg/PlayerState.Mounts.cs`, `Rpg/SaveSerializer.cs`, `HeroController.Mount.cs`, `Net/Protocol/NetOpcodes.cs`, `NetEventTypes.cs` (NetAppearance).

## Overview
Priority P1 (nền cho mọi phase). **Status: DONE 06/12 gồm cưỡi online (InputBits.Mounted, StepMount, NetAppearance.MountId, Version 41).** Đưa sở hữu + cưỡi thú lên server, thêm ví Star Gem server-authoritative, ledger append-only, script cấp gem dev. Test được hết KHÔNG cần tiền thật.

## Key insights
- Zone ghi nguyên `state` => ví KHÔNG được nằm trong `state` (zone sẽ ghi đè / cộng gian). Đặt `wallet` ở gốc doc `accounts`.
- Mua premium cần trừ ví + thêm thú nguyên tử: làm ở server-api trong transaction, tăng `rev`; zone đã biết xử lý rev mới (adopt từ response, hoặc 409 -> tải lại).
- Hàng đợi `ZoneAccountQueue` chạy 1 job/lần: job gem-buy phải đi qua chính hàng đợi này để không đua với account/write.
- Server cũng chạy `HeroController` => tốc độ cưỡi phải áp ở zone, không chỉ client.

## Requirements
- Chức năng: `AccountState.mounts` (id list, không gồm `boar`), `SaveData.mountPick` qua server-api; `wallet {paid, free}`; `gem_ledger`; lệnh InvOp `MountBuy` (vàng), `MountPick`, `MountRide` (cưỡi/xuống), `GemShopBuy`; NetAppearance thêm `MountId` (0 = đi bộ) để người khác thấy.
- Phi chức năng: không cộng đôi (opId unique), không âm khi tiêu (guard `$gte`), mọi thay đổi ví có dòng ledger, idempotent theo reqId.

## Architecture
```
Client --InvOp GemShopBuy(slot)--> Zone --(ZoneAccountQueue job)--> POST /internal/characters/:id/gem-shop/buy {sessionId, reqId, sku}
server-api txn: catalog price -> wallet.free+paid >= price -> sku chưa có -> trừ (free trước) -> $push state.mounts, $inc rev
               -> insert gem_ledger {opId:"spend:"+reqId}  => {rev, state, wallet}
Zone adopt rev/state, push AccountJson + wallet cho client.
Gold mount: InvOp MountBuy -> AccountLink.Run (compute AccountMounts.Buy, goldDelta) như PetBuy.
```
- `gem_ledger` doc: `{opId, userId, kind: grant|purchase|spend|refund|adjust, paid, free (delta), after:{paid,free}, sku?, platform?, orderId?, actor, reason?, at}`. Index unique `opId`, `{userId:1, at:-1}`.
- `findAccountTamper`: thú trong `mounts` không được mất; zone account/write KHÔNG được thêm id premium (chỉ endpoint gem-shop).
- Catalog: `server-api/src/rpg/gem-shop-catalog.json` `[{sku:"mount.leon", mountId:"leon", price:990}, ...]`; C# đọc cùng file (copy vào `Assets/Resources/Data/gem-shop-catalog.json` + test so sánh, như `card-ids.json`).

## Related code files
Sửa:
- `server-api/src/rpg/account-validation.js` (mounts, tamper), `item-validation.js` (`mountPick`), `services/account-service.js` (wallet trong getOrCreate/redeem/account-get, gemBuy), `routes/internal-routes.js`, `schemas.js`, `db/indexes.js`.
- `Assets/Scripts/Rpg/Account/AccountState.cs` (+`mounts`), `Rpg/PlayerState.Mounts.cs` (đọc sở hữu từ account, giữ `mountPick` theo nhân vật), `Rpg/SaveSerializer.cs` (bỏ `mounts` nhân vật; save cũ offline chưa phát hành: bỏ qua), `World/PlayerRpg.Account.cs`, `Net/Protocol/NetOpcodes.cs` (InvOp mới, `IsAccountOp`, Version 40), `NetEventTypes.cs` (MountId), `Net/Server/ServerInventoryActions.cs`, `ZoneAccountQueue.cs` (job remote), `ZoneApiHttp.cs` (GemShopBuy), `HeroController.Mount.cs` (server áp tốc độ + luật xuống), `Net/Client/ClientRpgMirror.cs` (wallet), renderer người khác cưỡi.
Tạo:
- `server-api/src/services/wallet-service.js` (credit/debit/grant trong txn, ledger), `server-api/src/rpg/gem-shop-catalog.json`, `server-api/scripts/dev-grant-gems.mjs`, `server-api/test/wallet.test.js`, `server-api/test/gem-shop-buy.test.js`.
- `Assets/Scripts/Rpg/Account/AccountMounts.cs` (Buy bằng vàng, Owns, Sanitize; engine-free), `Assets/Scripts/Rpg/StarGemCatalog.cs`.
- Test: `Tests/dotnet/ZenoniaSkills.Tests/AccountMountsTests.cs`, `Tests/dotnet/ZenoniaNet.Tests/GemShopQueueTests.cs` (fake API như `WagerFakeApi.cs`).

## Implementation steps
1. server-api: `wallet-service.js` với `grant(userId, {free|paid}, opId, actor, reason)`, `debitForSku(...)`; mọi hàm = `withTransaction` + insert ledger trước (trùng opId -> trả kết quả cũ, không cộng lại).
2. `accounts` doc: `wallet` mặc định `{paid:0, free:0}` (thiếu = 0, không migration). Trả `wallet` trong redeem + account/get.
3. Route `POST /internal/characters/:id/gem-shop/buy` (service key + session lock + reqId idempotent qua `recentOps`).
4. AccountState `mounts` + tamper guard + test vitest.
5. Script `dev-grant-gems.mjs <username> <amount> [free|paid] --reason` (dev/staging; ghi ledger actor `cli`).
6. C#: `AccountMounts`, InvOp mới, zone xử lý: MountBuy (account op, vàng), MountPick (lưu `mountPick` nhân vật), MountRide (server set riding; BreaksRide giữ), GemShopBuy (job remote).
7. NetAppearance `MountId` + riding; client vẽ người khác cưỡi (aura 30 % đã có).
8. Offline: `AccountLink` offline từ chối GemShopBuy "Online only" (Câu hỏi 2); cheat dev `dev-start.json` `starGems` chỉ offline-dev.
9. Build zone + client từ bản sao (`Tools/build-from-copy.ps1`), test 2 client: mua, cưỡi, người kia thấy, relog vẫn còn.

## Todo
- [x] wallet-service + ledger + indexes (`gem_ledger` opId unique)
- [x] gem-shop/buy route + catalog (`gem-shop-catalog.json`; C# = `StarGemCatalog`, test so khớp)
- [x] AccountState.mounts + tamper
- [x] dev-grant-gems script
- [x] C# AccountMounts + InvOps (MountBuy 37 / GemShopBuy 38 / MountPick 39) + Version 40
- [x] zone áp tốc độ cưỡi + MountId replicate (e2e: 1,40x, 0 correction, B thấy A cưỡi)
- [x] tests dotnet + vitest (Skills 861, Net 818/820 = 2 lỗi Taurus cũ, vitest 287)
- [x] build từ bản sao + e2e `Tools/net-mount-gems-test.ps1` 17/17 (33/33 gồm 2 client nhìn nhau cưỡi + làm mới ví)

## Tests
- vitest: grant cộng + ledger; grant trùng opId không cộng đôi; mua đủ gem -> thú + rev+1; thiếu gem 409/422 không đổi gì; mua thú đã có bị từ chối; 2 lệnh mua song song không âm ví; reqId lặp trả kết quả cũ; zone write thêm premium -> 422; zone write bỏ thú -> 422; account/write không đụng wallet.
- dotnet Skills: AccountMounts.Buy (vàng, thiếu vàng, đã có, premium không mua bằng vàng), pick chỉ thú đã có, Sanitize.
- dotnet Net: round trip InvOp mới + NetAppearance MountId; ZoneAccountQueue job remote adopt rev, 409 rồi retry.

## Success criteria
Gem cấp bằng script hiện ở client; mua premium bằng gem online, relog / đổi nhân vật cùng tài khoản vẫn có; người khác thấy đang cưỡi; tốc độ server = client (không giật lùi); mọi biến động ví có ledger; tất cả test xanh.

## Risks
- Dự đoán client lệch tốc độ server khi cưỡi -> giật: dùng chung `MountRules.SpeedMul` hai bên, test trên 2 client.
- Đua rev giữa gem-buy và account/write: bắt buộc đi qua `ZoneAccountQueue`.
- Đổi save offline cũ (`mounts` nhân vật): chưa phát hành nên bỏ; ghi rõ trong code.

## Security
Route internal dùng service key + session lock; giá chỉ từ catalog server; client không bao giờ gửi giá/số gem; ledger không có API xoá/sửa.

## Next
Phase 01 dùng `AccountMounts` + catalog; Phase 02 dùng `wallet-service.credit` cho IAP.
