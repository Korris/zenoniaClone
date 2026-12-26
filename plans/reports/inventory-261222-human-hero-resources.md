# Inventory 22/12/2026 – tài nguyên hero NGƯỜI (human) – đề xuất xoá

CHỈ KIỂM KÊ, chưa xoá gì.

## Tóm tắt (tiếng Việt)

- Mọi thư mục ứng viên đều **đã commit trong git và không có sửa đổi chưa commit**, nên xoá vẫn lấy lại được bằng `git checkout`. Ngoại lệ: `Sprites/character-camp` và `ArtLibrary/character-camp` chưa track, nhưng đó là art **thú** (sư tử…), không phải người, nên KHÔNG xoá.
- **Nhóm A, xoá ngay được** (game không load lúc chạy): ảnh gốc người trong `Assets/ArtLibrary`, script Tools chỉ dùng để dựng art người, ảnh tham khảo người trong `docs/reference`. Khoảng **4.400 file, ~4,3 GB**.
- **Nhóm B, xoá kèm dọn code nhẹ**: các skin thử chỉ hiện khi bật cờ dev hoặc đặt dev-start (`pixel`, `trickster`, `trickster-modular`, `hybrid-test`, `greatsword-soft-cel`, `modern-v1`, bộ layered `test` / `common`, đầu `male-v1` / `female-v1`, tóc `Sprites/hair`). Khoảng **280 file, ~105 MB**. Xoá asset không gây lỗi biên dịch: code chỉ cảnh báo rồi vẽ kiểu thường. Phần dọn code là tuỳ chọn.
- **Nhóm C, KHÔNG xoá / cần anh quyết** (~1.000 file Resources, ~420 MB, chưa tính UI / NPC / docs). Lý do:
  1. Chỉ **hero của chính mình** được vẽ bằng thú (`AstralKinDemo.DrawsAnimal`: `hero == GameSession.Hero`). **Người chơi khác khi online, preview chọn / tạo nhân vật, chân dung túi đồ và HUD vẫn vẽ bằng art người.** Xoá thì những chỗ đó tàng hình hoặc trống.
  2. **Sư tử Warrior cần bộ layered người "greatsword"**: `UsesLionStance` cần `View.UsesGreatsword`, tức là set có anim `cyclone`, và `View.AnimalBlade` lấy từ `Sprites/classes/warrior/weapons/greatsword`. Xoá `body/greatsword` / `greatsword-palette-test` / `test-skins/greatsword` là **sư tử mất kiếm và mất thế đánh**.
  3. Bản release (dev-start tắt) dùng `hero-layered/ro-fantasy` làm dáng mặc định.
  4. NPC dân làng là người nhưng không phải hero: giữ, trừ khi anh muốn xoá luôn.

## Cách hero đang được vẽ (đã kiểm)

| Ai | Vẽ bằng gì | Nguồn |
|---|---|---|
| Hero local (mặc định) | Thú (AstralKin*), renderer người vẫn chạy nhưng bị ẩn | `AstralKinDemo.PlaceHeroFigure`, `hiddenRenderers` |
| Hero local `--classic-hero` / F10 (Warrior, bản không release) | Người | `AstralKinDemo.HumanKey` |
| Người chơi khác (online proxy) | Người, bộ layered | `HeroController.Look.SetupLook` → `HeroRenderer.LayeredSetFor` |
| LayeredSetFor theo dev-start hiện tại | warrior=`greatsword`, wizard=`battlemage-v1`, còn lại=`trickster-baked` | `Data/dev-start.json` |
| LayeredSetFor khi release / tắt dev-start | `Data/hero-layered/ro-fantasy/<class>` | `HeroRenderer.Layered.cs` |
| Fallback khi không có layered | Paper doll cổ điển `classes/<c>/body/{armed,bare,hand,headless}` + `heads/` + `set-tN` | `HeroClassDef`, `HeroRenderer.cs`, `HeroHeadLayer`, `ArmorLooks` |
| Chọn hero / tạo nhân vật / chân dung túi đồ / HUD | Người (HeroPreviewStage, HeroSelectPreview, HeroPortraitView, RoHudPortraits, HairPreviewSprites) | 55 file .cs tham chiếu HeroRenderer |
| Màn camp chọn nhân vật | Thú (`Sprites/character-camp`, puppet sư tử) | CharacterCamp*.cs |

dotnet tests (ZenoniaSkills / ZenoniaNet / Swarm) và server headless không load art hero, nên không ảnh hưởng. Editor scripts không tham chiếu.

---

## A) Xoá ngay được (không có gì load lúc chạy). Tất cả đã track, sạch.

### A1. ArtLibrary theo class (ảnh gốc người)
Thư mục, trong `Assets/ArtLibrary/classes/<class>/`:

| Class | Thư mục | File | MB |
|---|---|---|---|
| warrior | anim, body, greatsword (src body người + palette-test), heads, hero-src, hybrid-test, idle-down-src, new-style, outfits, overlays, ro-soft-8dir, trickster-baked, trickster-modular, trickster-test, trickster-v6 | 1052 | 1136 |
| wizard | attack-board, attack-northwind-20261109, body, head-redesign-20261114, heads, new-style, outfits, overlays, redesign, ro-soft-8dir, trickster-baked, trickster-modular, trickster-v6, walk-board | 796 | 710 |
| mechanic | attack-board, body, heads, new-style, outfits, overlays, ro-soft-8dir, trickster-baked, trickster-modular, trickster-v6 | 478 | 445 |
| assassin | anim, attack-board, body, heads, new-style, outfits, overlays, ro-soft-8dir, trickster-baked, trickster-modular, trickster-v6 | 427 | 351 |
| cleric | attack-board, body, heads, new-style, outfits, overlays, ro-soft-8dir, trickster-baked, trickster-modular, trickster-v6 | 447 | 348 |
| archer | ro-fantasy-v3, trickster-baked, trickster-modular, trickster-v6 | 117 | 124 |
| **Tổng** | | **3317** | **~3114** |

Giữ trong ArtLibrary/classes (không phải người hoặc chưa rõ): `skill-vfx*`, `vfx`, `fx-src`, `frames-src`, `skill-icons-src`, `gear-icons-src`, `companion*`, `turret-src`, `sword-src`, `shield-src`, `sword-thin`, `weapons-tiers`, `armor-src`, `astral-kin-v11`, `astral-kin-v20`, `warrior/frames`, `assassin/frames`, `cleric/frames` (frame skill, có thể có thân người, xem C7).

### A2. ArtLibrary dùng chung
| Đường dẫn | File | MB |
|---|---|---|
| Assets/ArtLibrary/ro-fantasy-heroes | 359 | 459 |
| Assets/ArtLibrary/hero-layered | 68 | 73 |
| Assets/ArtLibrary/hair | 44 | 45 |
| Assets/ArtLibrary/custom/idle-down-set | 18 | 13 |
| Assets/ArtLibrary/anim (`_pending`, prompts) | 3 | 3 |
| **Tổng** | **492** | **~593** |

### A3. Tools chỉ dùng cho art người (~183 file, ~2 MB, đã track)
Gồm `trickster_*`, `baked_*`, `class_baked_*`, `female_*`, `female-*`, `head_layer_*`, `hero_layered_*`, `ro_fantasy_*`, `warrior_rig_*`, `warrior_greatsword_*`, `warrior_hybrid_*`, `warrior_v6_*`, `gender_hair*`, `v6*` / `v63*`, `build-{warrior,wizard,male,female,class,hero-layered,ro-fantasy,archer,assassin,cleric,mechanic}-*skin*` / `outfit*` / `hair*` / `rig*` / `idle-down*`, `retired-trickster-cut-diff/`. Danh sách đã lọc: tạo lại bằng regex trong `tools.sh` (scratchpad).
**PHẢI GIỮ:**
- `Tools/trickster_paperdoll_key.py`: `build-astral-kin-walk.py`, `build-astral-kin-figures.py`, `build-monster-softfinal-idle-sheet.py` import nó.
- `Tools/measure-sprite-proportions.py`: CLAUDE.md bắt buộc dùng.
- `sweet-citadel-v6-*`, `capture-sweet-citadel2-v6*`: script map, chỉ trùng tên do regex.

### A4. docs/reference ảnh hero người (đã track; xem nhanh theo tên, chưa mở từng ảnh)
| Thư mục | File | MB |
|---|---|---|
| character-v3 | 250 | 294 |
| ro-fantasy-heroes-ingame | 68 | 182 |
| ro-fantasy-heroes | 6 | 34 |
| modern-heroes | 11 | 18 |
| headgear-ingame | 13 | 18 |
| ro-soft-hero-ingame | 21 | 12 |
| hero-layered-{farm,pilot-combat,sheets} | 7 | 13 |
| ro-soft-fantasy-5-class-redesign | 3 | 6 |
| character-create-appearance | 22 | 5 |
| warrior-v2-adventure, warrior-soft-action-chibi-test, warrior-attack-8dir, hero-recolor-test | 19 | 12 |
| **Tổng** | **~420** | **~594** |

Comment trong code (Dir8Target, …) có trỏ tới vài ảnh này, nhưng chỉ là comment, không gây lỗi.

**Tổng A ≈ 4.410 file, ~4,3 GB.**

---

## B) Xoá kèm dọn code (asset chỉ dùng khi bật cờ dev hoặc giá trị dev-start khác hiện tại)
Xoá asset không gây lỗi biên dịch: `TestSkinSet` / `HeroLayeredSet.Load` trả null thì log warning và vẽ kiểu thường. Dọn code là để bỏ tuỳ chọn chết.

| Nhóm | Đường dẫn (Assets/Resources/…) | File | MB | Ai load | Code nên bỏ kèm |
|---|---|---|---|---|---|
| Warrior skin thử | Sprites/classes/warrior/body/{pixel-art-test, trickster-test, hybrid-test, greatsword-soft-cel}; weapons/{hybrid-test, greatsword-soft-cel}; Data/classes/warrior/test-skins/{pixel, trickster, hybrid-test, greatsword-soft-cel} | ~70 | ~70 | dev-start `warriorTestSkin`, `--soft-cel` (SoftCelDemo) | `SoftCelDemo.WarriorSkin` / nhánh `--soft-cel` trong `LayeredSetFor`; `walkDownTooSet` / `idleDownOnlySet` (HeroRenderer.Layered.cs:97-98), chú ý dòng 98 vẫn cần cho `greatsword-palette-test` |
| trickster-modular (6 class) | Sprites/classes/*/body/trickster-modular, */weapons/trickster-modular, Sprites/classes/warrior/faces (42), Sprites/hair/{male,female} (17), Data/classes/*/test-skins/trickster-modular | ~95 | ~4 | `classTestSkin` / `warriorTestSkin` = "trickster-modular" | `HeroRenderer.LayeredSkinHair.cs` (phím H đổi tóc / mặt), field `warriorTestHair*` / `Face*` / `Eye*` trong DevStartConfig, `DebugCapture.CharacterCreateFace.cs` |
| Archer modern-v1 | Sprites/classes/archer/body/modern-v1, Data/classes/archer/test-skins/modern-v1 | 27 | 19 | `archerTestSkin` | không bắt buộc |
| Đầu chung cũ | Sprites/heroes/heads/{male-v1, female-v1} | 28 | 8 | không JSON nào trỏ tới (chỉ Tools) | – |
| Layered `test` | Sprites/hero-layered/test, Data/hero-layered/test | 15 | ~0 | `--layered-test` | `LayeredTestSet` / `LayeredTestEnabled`, DebugCapture.Layered* |
| Layered `common` | Sprites/hero-layered/{male, female, hair}, Data/hero-layered/{male, female, warrior, wizard, mechanic, assassin, cleric} | ~43 | ~4 | `--hero-style layered-common` (fallback khi thiếu ro-fantasy) | `RoFantasyStyleEnabled` / nhánh return cuối của `LayeredSetFor` |
| **Tổng B** | | **~280** | **~105** | | |

---

## C) KHÔNG xoá / cần anh quyết

| # | Nhóm | Đường dẫn | File | MB | Xoá thì hỏng gì |
|---|---|---|---|---|---|
| C1 | **Bộ layered người đang chạy** (dev-start hiện tại) | warrior body/greatsword (29/30), **body/greatsword-palette-test (32/35, hardcode cho `cyclone` ở HeroLayeredSet.cs:153)**, **weapons/greatsword (10)**; wizard body/battlemage-v1 (28/40); body/trickster-baked ×6 class (89/106); weapons/trickster-baked ×6 (68); Sprites/heroes/heads/{male-v62, female-v6} (45/7); Data test-skins tương ứng (18) | ~320 | ~220 | **Sư tử mất greatsword và thế đánh** (UsesLionStance, AnimalBlade). Người chơi online khác, preview, chân dung rơi về ro-fantasy hoặc paper doll |
| C2 | Dáng mặc định bản release | Sprites/hero-layered/ro-fantasy (97/30), Data/hero-layered/ro-fantasy (14), Sprites/hero-layered/headgear (19, mũ: HeadgearArt), Data/hero-layered/{palettes, headgear, weapons}.json | ~135 | ~31 | Bản release: người chơi khác không có hình. `palettes.json` dùng cho màu tóc trong CharacterAppearanceData / HeroPalettes |
| C2b | Vũ khí layered | Sprites/hero-layered/weapons (12) | 12 | ~0 | `archer-arrow` dùng cho mũi tên (ArrowBoltRig.cs:13). **Luôn giữ** |
| C3 | Paper doll cổ điển + neo | Sprites/classes/*/body/{armed, bare, hand, headless, bald, over-hair, set-t0..t9, soft}, */heads (171), wizard body/held-anchors.json, Data/classes/*/{hair-dyes, head-anchors, hair-anchors, soft-sheet}.json | ~590 | ~170 | Hardcode trong HeroClassDef (SheetFolder / BareFolder / HandFolder), ArmorLooks, HeroHeadLayer, HairPreviewSprites (bảng chọn tóc ở màn tạo nhân vật), HeroRenderer.Soft. Renderer vẫn load khi khởi tạo nên có nguy cơ null hoặc hình trống. Xoá cần viết lại HeroRenderer |
| C4 | UI có mặt người | Sprites/ui/faces (5, chân dung HUD RpgHud), ui/hero-select (portrait-/hero-*.png), ui/hero-select-ro (portrait-/class-*.png), ui/char-create(-fantasy), ArtLibrary/custom/{hero-select, character-flow} | ~100 | ~90 | HeroSelectScreen vẫn được gọi (Bootstrap.cs:156, CharacterListScreen.cs:67, ConnectScreenGui.cs:67). Xoá thì màn chọn class có ô trống. Nên vẽ lại bản thú trước |
| C5 | NPC dân làng (người, KHÔNG phải hero) | Sprites/village/npcs (10 MB), ArtLibrary/npcs, Sprites/harbor*-people/residents*.png | – | ~15+ | TownNpc / ElderNpc / CardMasterTalk mất hình |
| C6 | Chuẩn thiết kế đang được viện dẫn | docs/reference/character-trickster-style (311/659: khuôn V6.2 `v6-direction-guide-template.png`, `lineup-v6-*`, CLAUDE.md và sprite-rules bắt buộc), docs/reference/art-direction (`six-heroes-compare`, `hybrid-heroes-idle`: CLAUDE.md gọi là thiết kế hero gốc của anh) | – | ~1.250 | Luật vẽ trong CLAUDE.md trỏ vào. Phải sửa luật trước nếu muốn xoá |
| C7 | ArtLibrary chưa rõ (frame skill, vũ khí, giáp) | classes/*/frames, armor-src, sword-src, shield-src, weapons-tiers, sword-thin | – | ~400 | Không load lúc chạy, nhưng có thể là nguồn vũ khí / FX tái dùng. Cần xem từng thư mục |

Muốn xoá **toàn bộ** C1–C3 (bỏ hẳn hero người) phải làm trước:
1. Vẽ người chơi khác (proxy) bằng thú: hiện `DrawsAnimal` chỉ áp cho `GameSession.Hero`.
2. Tách `AnimalBlade` / `UsesGreatsword` / `AnimalSeat` / `RigPhase` của sư tử khỏi HeroLayeredView.
3. Thay preview ở HeroSelect, CharacterCustomize, Armory, HUD bằng thú.
4. Bỏ hoặc rút gọn HeroRenderer*, HeroLayered*, HeroHeadLayer*, HeroHairLayers, HairPreviewSprites, ArmorLooks, HeroRig* / HeroMeshRig*, RoSoftSkin, DebugCapture.Layered* / Face8 / Appearance*, `--classic-hero`, F10, `--hero-style`.

Đây là việc refactor lớn: 55 file tham chiếu HeroRenderer.

---

## Tổng
| Nhóm | File | Dung lượng |
|---|---|---|
| A (xoá ngay) | ~4.410 | ~4,3 GB |
| B (xoá + dọn code nhẹ) | ~280 | ~105 MB |
| C1–C3 (hero người còn đang chạy) | ~1.045 | ~420 MB |
| C4–C7 (UI / NPC / docs chuẩn / chưa rõ) | – | ~1,7 GB+ |

## Câu hỏi cho anh
1. Xoá ngay nhóm A (~4,3 GB, lấy lại được bằng git) được không?
2. Nhóm B: xoá luôn và bỏ các tuỳ chọn test skin / phím H đổi tóc / `--layered-test` / `--soft-cel`?
3. Người chơi khác khi online hiện vẫn là người. Anh muốn (a) giữ tạm art người cho họ, hay (b) làm cho mọi hero đều vẽ bằng thú rồi mới xoá C1–C3 (refactor lớn)?
4. Sư tử Warrior đang mượn kiếm và thế đánh từ bộ người "greatsword". Đồng ý giữ `body/greatsword*` + `weapons/greatsword` cho tới khi tách xong?
5. Màn chọn class (HeroSelectScreen) và màn tạo nhân vật (chọn tóc / mặt) còn dùng mặt người. Vẽ lại bản thú, hay bỏ hẳn bước chọn tóc / mặt?
6. NPC dân làng là người: giữ? (đề xuất: giữ)
7. Khuôn tỉ lệ V6.2 và ảnh hero gốc trong `docs/reference` đang được CLAUDE.md và sprite-rules viện dẫn: giữ, hay sửa luật rồi xoá?
8. Thêm `--classic-hero` / F10 (bật lại hero người để so sánh): bỏ luôn?
