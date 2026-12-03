# Ảnh không dùng trong thay đổi chưa commit (03/12/2026 22:29)

Chỉ phân tích, CHƯA xoá / chuyển gì. Nhánh `ro-soft-adventure`. Nguồn: `git status --porcelain -uall`, ảnh png/jpg/gif/webp.
Cách tìm: chỉ mục tên file trong mọi file chữ của repo (bỏ `.git`, `.claude/worktrees`, Build, Temp) + `D:/temp/zu-copy/Assets/{Resources,Scripts}` + `Tools`; mẫu `{a,b}` / `<cls>` / `%s` / `*` trong Tools và docs; `sources.json` của từng thư mục walk; bảng `VERSION*` trong `build-male-v62-anims.py`, `WALK_SRC` trong `warrior_v62_walk.py`, `ATTACK_SRC` / `HEADLESS` của warrior v6.

## Tổng

| Nhóm | Số ảnh | MB | Ý nghĩa |
|---|---|---|---|
| A | 89 | 25.6 | game dùng (Assets/Resources, có trong class.json / body.json / heads.json) |
| B | 812 | 1036.6 | pipeline dùng (sources.json, bảng tool, ref/kit, ảnh gốc ChatGPT của art đã duyệt) |
| C | 135 | 454.8 | tài liệu (docs/plans .md/.txt trỏ tới theo tên hoặc mẫu tên + thư mục) |
| D | 202 | 377.2 | KHÔNG DÙNG, chắc chắn: bị bác / bị thay bằng bản -N sau / backup cũ / trùng / ảnh docs không ai trỏ |
| D2 | 38 | 46.9 | KHÔNG DÙNG, tuỳ chọn: ảnh trung gian (hlm, stack, raw), ref unity của bản V6.3 đã thay |
| E | 208 | 297.1 | không chắc / việc trước phiên này / đang dở: KHÔNG đề nghị xoá |
| DEL | 115 | 0.0 | đã bị xoá sẵn trong working tree (status D) |
| Tổng | 1599 | 2238.2 | |

`.meta`: không ảnh D / D2 nào có `.meta` (Unity chưa import các thư mục ArtLibrary mới này), thư mục cũng không có `.meta` => danh sách xoá chỉ có ảnh.

## Nhóm D (đề nghị xoá)

- `Assets/ArtLibrary/classes/archer/trickster-v6/attack/src/` (2, 3.2 MB): superseded: build-male-v62-anims.py VERSION uses -2.  
  v62atk-arch-hl-d1.png v62atk-arch-whole-d3.png
- `Assets/ArtLibrary/classes/archer/trickster-v6/headless/src/` (1, 1.6 MB): rejected: pending-tasks 01/12 says left4-2 NOT used (ChatGPT 47 px off).  
  v62-arch-hl-left4-2.png
- `Assets/ArtLibrary/classes/archer/trickster-v6/walk/rejected-same-leg/` (13, 23.6 MB): rejected walk sheets (same leg leading); folder kept only as failure record (named in sprite-rules / v62-male-walk-design txt).  
  v62walk-arch-hl-a-1.png v62walk-arch-hl-b-1.png v62walk-arch-hl-c-1.png v62walk-arch-hl-c-2.png v62walk-arch-hl-d-1.png v62walk-arch-hl-g-1.png v62walk-arch-whole-a-1.png v62walk-arch-whole-a-2.png v62walk-arch-whole-b-1.png v62walk-arch-whole-c-1.png v62walk-arch-whole-d-1.png v62walk-arch-whole-g-1.png v62walk-arch-whole-k-1.png
- `Assets/ArtLibrary/classes/assassin/trickster-v6/walk/src/` (7, 14.4 MB): rejected (sources.json note lists them as rejected).  
  v62walk-marker-a-1.png v62walk-marker-c-1.png v62walk-marker-e-1.png v62walk-marker-e-2.png v62walk-marker-f-1.png v62walk-marker-f-2.png v62walk-marker-x-1.png
- `Assets/ArtLibrary/classes/cleric/trickster-v6/old-left4/` (4, 6.5 MB): backup of replaced left4 layers (old-left4/), no reference.  
  back-left4.png body-left4.png head-left4.png left4.png
- `Assets/ArtLibrary/classes/cleric/trickster-v6/walk-v64/src/` (3, 5.5 MB): superseded: walk-v64/src/sources.json lists right-3 / upright-2.  
  v64walk-cleric-right-1.png v64walk-cleric-right-2.png v64walk-cleric-upright-1.png
- `Assets/ArtLibrary/classes/cleric/trickster-v6/walk/src/` (4, 6.4 MB): not in walk/src/sources.json (V6.2 tries replaced by stack-* / marker-b/d/x).  
  v62walk-marker-c-1.png v62walk-marker-d1-1.png v62walk-marker-e-1.png v62walk-marker-f-1.png
- `Assets/ArtLibrary/classes/cleric/trickster-v6/walk/src/` (1, 2.1 MB): rejected (sources.json note).  
  v62walk-marker-d-2.png
- `Assets/ArtLibrary/classes/mechanic/trickster-v6/attack/src/` (3, 5.1 MB): superseded: VERSION uses whole-d5-4.  
  v62atk-mech-whole-d5-2.png v62atk-mech-whole-d5-3.png v62atk-mech-whole-d5.png
- `Assets/ArtLibrary/classes/mechanic/trickster-v6/walk-v64/src/` (3, 5.5 MB): superseded: VERSION_SET uses -2.  
  v64walk-mech-whole-d0.png v64walk-mech-whole-d4.png v64walk-mech-whole-d7.png
- `Assets/ArtLibrary/classes/mechanic/trickster-v6/walk/rejected-same-leg/` (14, 25.2 MB): rejected walk sheets (same leg leading); folder kept only as failure record (named in sprite-rules / v62-male-walk-design txt).  
  v62walk-mech-hl-a-1.png v62walk-mech-hl-b-1.png v62walk-mech-hl-c-1.png v62walk-mech-hl-d-1.png v62walk-mech-hl-e-1.png v62walk-mech-test-h.png v62walk-mech-whole-a-1.png v62walk-mech-whole-a-2.png v62walk-mech-whole-b-1.png v62walk-mech-whole-c-1.png v62walk-mech-whole-d-1.png v62walk-mech-whole-e-1.png v62walk-mech-whole-h-1.png v62walk-mech-whole-h-2.png
- `Assets/ArtLibrary/classes/mechanic/trickster-v6/walk/src/` (2, 3.4 MB): superseded: VERSION uses -2.  
  v62walk-mech-whole-d0.png v62walk-mech-whole-d4.png
- `Assets/ArtLibrary/classes/warrior/trickster-v6/attack/src/` (1, 2.0 MB): superseded: warrior_v6_layered_cells.py uses upleft-up-2.  
  wv6atk-upleft-up-1.png
- `Assets/ArtLibrary/classes/warrior/trickster-v6/headless/src/` (1, 1.6 MB): superseded: warrior_v6_head_layer.py uses upleft-up-2.  
  wv6hl-atk-upleft-up-1.png
- `Assets/ArtLibrary/classes/warrior/trickster-v6/walk-v64/src/` (13, 22.7 MB): superseded: walk-v64/src/sources.json lists a later -N for this dir.  
  v64walk-warrior-down-1.png v64walk-warrior-down-2.png v64walk-warrior-downleft-1.png v64walk-warrior-downright-1.png v64walk-warrior-left-1.png v64walk-warrior-left-2.png v64walk-warrior-left-3.png v64walk-warrior-left-hl-1.png v64walk-warrior-left-hl-3.png v64walk-warrior-right-1.png v64walk-warrior-right-2.png v64walk-warrior-right-3.png v64walk-warrior-right-hl-1.png
- `Assets/ArtLibrary/classes/warrior/trickster-v6/walk/src/` (5, 8.3 MB): intermediate/backup of c3 sheets; tool only reads v62walk-c3-{whole,hl}-<g>-1.png.  
  v62walk-c3-whole-c-1-v1.png v62walk-c3-whole-d-1-orig.png v62walk-c3-whole-d-1-row1.png v62walk-c3-whole-d7-redraw.png v62walk-c3-whole-f-1-unchanged.png
- `Assets/ArtLibrary/classes/warrior/trickster-v6/walk/src/` (5, 8.6 MB): old V6 walk tries, replaced by V6.2 walk; no tool/doc reference.  
  wv6walk-back-1.png wv6walk-down-1.png wv6walk-left-1.png wv6walk-right-1.png wv6walk-upright-1.png
- `Assets/ArtLibrary/classes/warrior/trickster-v6/walk/src/` (3, 5.7 MB): rejected by user 02/12 (warrior_v62_walk.py comment: carry V2 sw-* not used).  
  v62walk-sw-hl-a-1.png v62walk-sw-whole-a-1.png v62walk-sw-whole-b-1.png
- `Assets/ArtLibrary/classes/warrior/trickster-v6/walk/src/` (2, 3.7 MB): superseded: warrior_v62_walk.py WALK_SRC uses whole-a-2 / hl-f-2.  
  v62walk-hl-f-1.png v62walk-whole-a-1.png
- `Assets/ArtLibrary/classes/wizard/trickster-v6/old-1/` (2, 3.8 MB): backup of replaced idle (old-1/), no reference.  
  down.png right3.png
- `Assets/ArtLibrary/classes/wizard/trickster-v6/src/` (4, 8.9 MB): byte-identical duplicate of docs/reference/character-trickster-style/v62-wizard-hair-options{,-2,-3,-3b}.png (docs copy kept).  
  v62-wizard-hair-options-1.png v62-wizard-hair-options-2.png v62-wizard-hair-options-3.png v62-wizard-hair-options-3b.png
- `Assets/ArtLibrary/classes/wizard/trickster-v6/walk-v63/src/` (4, 6.9 MB): superseded/rejected: not in walk-v63/src/sources.json (note: right-1 rejected).  
  v63walk-wizard-down-hl-1.png v63walk-wizard-right-1.png v63walk-wizard-upright-1.png v63walk-wizard-upright-2.png
- `Assets/ArtLibrary/classes/wizard/trickster-v6/walk-v64/src/` (2, 3.6 MB): superseded: not in walk-v64/src/sources.json (right-1 = first try, head too big).  
  v64walk-wizard-downleft-1.png v64walk-wizard-right-1.png
- `Assets/ArtLibrary/classes/wizard/trickster-v6/walk-v65/src/` (6, 10.1 MB): not in walk-v65/src/sources.json (copies of V6.4 art replaced by v65 dirs 2/6, or superseded tries).  
  v64walk-wizard-downleft-1.png v64walk-wizard-left-1.png v64walk-wizard-left-hl-1.png v64walk-wizard-right-1.png v64walk-wizard-right-2.png v64walk-wizard-right-hl-1.png
- `Assets/ArtLibrary/classes/wizard/trickster-v6/walk/src/` (8, 14.3 MB): not in walk/src/sources.json (V6.2 tries replaced by stack-d1c / stack-ef).  
  v62walk-marker-c-1.png v62walk-marker-c-2.png v62walk-marker-c-3.png v62walk-marker-d1-1.png v62walk-marker-e-row-1.png v62walk-marker-ef-1.png v62walk-marker-ef-3.png v62walk-marker-f-1.png
- `Assets/ArtLibrary/classes/wizard/trickster-v6/walk/src/` (5, 10.1 MB): rejected (sources.json note: same leg leading).  
  v62walk-whole-a-1.png v62walk-whole-a-2.png v62walk-whole-a-3.png v62walk-whole-a-s2-1.png v62walk-whole-d1-s2-1.png
- `docs/reference/character-trickster-style/` (30, 97.4 MB): docs/plans image not linked by any .md/.txt.  
  chibi-head-size-options.png lineup-v5-proportion-chatgpt.png lineup2-vs-lineup-v5-proportion.png v6-cleric-staff-d6-d7-ingame.png v6-select-character-sizes.png v6-select-screen-sizes.png v6-warrior-attack-8dir-offline.png v6-warrior-attack-neck-fix-ingame.png v6-warrior-hair-swap-ingame.png v6-warrior-idle-8dir-ingame.png v6-warrior-vs-female-form.png v6-warrior-walk-8dir-offline.png v6-warrior-wizard-partial.png v6-weapon-under-head.png v61-face-normalise-ingame.png v61-face-normalise.png v61-vs-darklord-proportions.png v62-all-classes-idle-male-hair.png v62-assassin-walk-neck.png v62-cleric-walk-neck.png v62-f6-archer-switch.png v62-male-eye-colour-ingame.png v62-mechanic-archer-idle-hair.png v62-warrior-walk-fix3.png v62-warrior-walk-sword-ingame.png v62-wizard-hair-concept-chatgpt.png v62-wizard-hair-options-2.png v62-wizard-hair-options-3.png v62-wizard-hair-options-3b.png v62-wizard-new-hair.png
- `docs/reference/character-trickster-style/classes-baked-female/` (5, 6.9 MB): docs/plans image not linked by any .md/.txt.  
  ingame-wizard-v3-chibi-whole-down.png ingame-wizard-v4-whole-down.png wizard-down-old-v2-v3-chibi.png wizard-down-old-v2-v3-v4.png wizard-down-v3-v4-v5.png
- `docs/reference/character-trickster-style/heads-shared/` (3, 12.1 MB): docs/plans image not linked by any .md/.txt.  
  ingame-archer-head-8dir-4looks.png ingame-mechanic-head-8dir-4looks.png ingame-warrior-head-8dir-4looks.png
- `docs/reference/character-trickster-style/unity-hold/` (7, 4.0 MB): docs/plans image not linked by any .md/.txt.  
  assassin-review.jpg cleric-review.jpg mechanic-review.jpg warrior-review.jpg wizard-review.jpg wizard-walk-unity.jpg wizard-walk-v62-now.jpg
- `docs/reference/character-trickster-style/v63-walk/` (32, 34.5 MB): docs/plans image not linked by any .md/.txt.  
  unity-wizard-walk-left-30fps-strip.jpg unity-wizard-walk-right-30fps-strip.jpg v64-wizard-idle-walk4-unity-vs-new.jpg v64-wizard-walk-left-30fps-strip.jpg v64-wizard-walk-right-30fps-strip.jpg v64-wizard-walk8-unity-vs-new-a.jpg v64-wizard-walk8-unity-vs-new-b.jpg v65-wizard-idle-walk4-unity-vs-new.jpg v65-wizard-walk-left-30fps-strip-clean.jpg v65-wizard-walk-left-30fps-strip.jpg v65-wizard-walk-right-30fps-strip-clean.jpg v65-wizard-walk-right-30fps-strip.jpg v65-wizard-walk8-unity-vs-new-a.jpg v65-wizard-walk8-unity-vs-new-b.jpg v66-wizard-walk-left-30fps-strip-clean.jpg v66-wizard-walk-right-30fps-strip-clean.jpg wizard-walk-down-left-unity-vs-v64wiz.gif wizard-walk-down-left-unity-vs-v65wiz.gif wizard-walk-down-right-unity-vs-v64wiz.gif wizard-walk-down-right-unity-vs-v65wiz.gif wizard-walk-down-unity-vs-v64wiz.gif wizard-walk-down-unity-vs-v65wiz.gif wizard-walk-left-unity-vs-v64wiz.gif wizard-walk-left-unity-vs-v65wiz.gif wizard-walk-right-unity-vs-v64wiz.gif wizard-walk-right-unity-vs-v65wiz.gif wizard-walk-up-left-unity-vs-v64wiz.gif wizard-walk-up-left-unity-vs-v65wiz.gif wizard-walk-up-right-unity-vs-v64wiz.gif wizard-walk-up-right-unity-vs-v65wiz.gif wizard-walk-up-unity-vs-v64wiz.gif wizard-walk-up-unity-vs-v65wiz.gif
- `docs/reference/character-trickster-style/v64-walk-warrior/` (3, 4.9 MB): docs/plans image not linked by any .md/.txt.  
  v64-game-8dirs.png v64-neck-8dirs.png warrior-walk-unity-vs-v64-b.jpg
- `docs/reference/character-trickster-style/weapon-sets-ref/` (2, 1.0 MB): docs/plans image not linked by any .md/.txt.  
  ref1-warrior-v62-8dir.png ref2-current-sword-shield-x3.png
- `plans/261130-collision-shapes/visuals/` (2, 3.5 MB): docs/plans image not linked by any .md/.txt.  
  fh-shapes-suggested.png tau-ellipses-suggested.png

## Nhóm D2 (trung gian, xoá tuỳ chọn)

- `Assets/ArtLibrary/classes/assassin/trickster-v6/walk-v64/src/` (3, 4.8 MB): intermediate edit (headless keeping leg markers), only used for leg check; final -hl- is in sources.json.  
  v64walk-assassin-down-hlm-1.png v64walk-assassin-downleft-hlm-1.png v64walk-assassin-downright-hlm-1.png
- `Assets/ArtLibrary/classes/assassin/trickster-v6/walk/src/` (4, 7.2 MB): intermediate (stacked input / raw edit) not in sources.json.  
  v62walk-hl-bc-1-raw.png v62walk-stack-a-1.png v62walk-stack-bc-1.png v62walk-stack-ef-1.png
- `Assets/ArtLibrary/classes/cleric/trickster-v6/walk-v64/src/` (3, 4.8 MB): intermediate edit (headless keeping leg markers), only used for leg check; final -hl- is in sources.json.  
  v64walk-cleric-down-hlm-1.png v64walk-cleric-downleft-hlm-1.png v64walk-cleric-downright-hlm-1.png
- `Assets/ArtLibrary/classes/cleric/trickster-v6/walk/src/` (6, 9.5 MB): intermediate edit (headless keeping leg markers), only used for leg check; final -hl- is in sources.json.  
  v62walk-hlm-b-1.png v62walk-hlm-d-1.png v62walk-hlm-d1c-1.png v62walk-hlm-ef-1.png v62walk-hlm-stack-xb-1.png v62walk-hlm-xb-1.png
- `Assets/ArtLibrary/classes/cleric/trickster-v6/walk/src/` (1, 1.7 MB): intermediate stack not in sources.json.  
  v62walk-stack-xb-1.png
- `Assets/ArtLibrary/classes/warrior/trickster-v6/walk-v64/src/` (1, 1.6 MB): intermediate edit (headless keeping leg markers), only used for leg check; final -hl- is in sources.json.  
  v64walk-warrior-down-hlm-3.png
- `Assets/ArtLibrary/classes/wizard/trickster-v6/walk-v63/ref/unity-sheet/` (10, 2.0 MB): unity-branch refs cut for the superseded V6.3 try; unreferenced, regenerable from git 1bc7ffb0.  
  male-body-idle.png male-body-walk.png unity-walk4-5rows.png unity-walk4-down-right.png unity-walk4-down.png unity-walk4-left-labeled.png unity-walk4-right-labeled.png unity-walk4-right.png unity-walk4-up-right.png unity-walk4-up.png
- `Assets/ArtLibrary/classes/wizard/trickster-v6/walk-v63/src/` (4, 6.2 MB): intermediate edit (headless keeping leg markers), only used for leg check; final -hl- is in sources.json.  
  v63walk-wizard-down-hlm-1.png v63walk-wizard-downleft-hlm-1.png v63walk-wizard-downright-hlm-1.png v63walk-wizard-upright-hlm-1.png
- `Assets/ArtLibrary/classes/wizard/trickster-v6/walk-v64/src/` (3, 4.6 MB): intermediate edit (headless keeping leg markers), only used for leg check; final -hl- is in sources.json.  
  v64walk-wizard-down-hlm-1.png v64walk-wizard-downleft-hlm-1.png v64walk-wizard-downright-hlm-1.png
- `Assets/ArtLibrary/classes/wizard/trickster-v6/walk-v65/src/` (3, 4.6 MB): intermediate edit (headless keeping leg markers), only used for leg check; final -hl- is in sources.json.  
  v64walk-wizard-down-hlm-1.png v64walk-wizard-downleft-hlm-1.png v64walk-wizard-downright-hlm-1.png

## Nhóm E (không chắc / trước phiên / đang dở; KHÔNG đề nghị xoá)

- `Assets/ArtLibrary/classes/archer/trickster-baked/src/` (7, 11.8 MB): ArtLibrary original with no tool/doc reference.  
  arch-bow-1.png arch-down-1.png arch-hdown-1.png arch-hleft4-1.png arch-hright3-1.png arch-left4-1.png arch-right3-1.png
- `Assets/ArtLibrary/classes/archer/trickster-v6/guide/` (6, 5.0 MB): ArtLibrary original with no tool/doc reference.  
  khuon-down.png khuon-left4.png khuon-right3.png over-down.png over-left4.png over-right3.png
- `Assets/ArtLibrary/classes/archer/trickster-v6/src/` (1, 1.9 MB): ArtLibrary original with no tool/doc reference.  
  v6-archer-left4-2.png
- `Assets/ArtLibrary/classes/archer/trickster-v6/walk-v64/src/` (1, 1.9 MB): archer V6.4 walk in progress; d2-2 not registered in VERSION_SET (redraw?).  
  v64walk-arch-whole-d2-2.png
- `Assets/ArtLibrary/classes/assassin/trickster-baked/src/` (16, 26.2 MB): ArtLibrary original with no tool/doc reference.  
  f-weapons-1.png fa-assassin-acc-1.png fa-assassin-back-down-1.png fa-assassin-back-left4-1.png fa-assassin-back-right3-1.png fa-assassin-body-down-1.png fa-assassin-body-left4-1.png fa-assassin-body-right3-1.png fa-assassin-down-1.png fa-assassin-head-down-1.png fa-assassin-head-left4-1.png fa-assassin-head-right-2.png fa-assassin-head-right3-1.png fa-assassin-head-upright-1.png fa-assassin-left4-1.png fa-assassin-right3-1.png
- `Assets/ArtLibrary/classes/assassin/trickster-v6/src/` (1, 1.8 MB): ArtLibrary original with no tool/doc reference.  
  v6s-assassin-body-right3-2.png
- `Assets/ArtLibrary/classes/assassin/trickster-v6/walk-v64/src/` (1, 1.9 MB): pending: whole without headless yet.  
  v64walk-assassin-upright-1.png
- `Assets/ArtLibrary/classes/assassin/trickster-v6/walk/src/` (1, 1.8 MB): unlisted redraw of hl-bc (sources.json uses hl-bc-1); unclear if intended.  
  v62walk-hl-bc-2.png
- `Assets/ArtLibrary/classes/cleric/trickster-baked/src/` (17, 28.4 MB): ArtLibrary original with no tool/doc reference.  
  f-weapons-1.png fc-cleric-acc-1.png fc-cleric-acc-2.png fc-cleric-back-down-1.png fc-cleric-back-left4-1.png fc-cleric-back-right3-1.png fc-cleric-body-down-1.png fc-cleric-body-left4-1.png fc-cleric-body-right3-1.png fc-cleric-down-1.png fc-cleric-down-2.png fc-cleric-head-down-1.png fc-cleric-head-left4-1.png fc-cleric-head-right-2.png fc-cleric-head-right3-1.png fc-cleric-left4-1.png fc-cleric-right3-1.png
- `Assets/ArtLibrary/classes/cleric/trickster-v6/src/` (1, 1.7 MB): ArtLibrary original with no tool/doc reference.  
  v6s-cleric-body-left4-guided-1.png
- `Assets/ArtLibrary/classes/mechanic/trickster-baked/src/` (7, 12.0 MB): ArtLibrary original with no tool/doc reference.  
  mech-cannon-1.png mech-down-1.png mech-hdown-1.png mech-hleft4-1.png mech-hright3-1.png mech-left4-1.png mech-right3-1.png
- `Assets/ArtLibrary/classes/mechanic/trickster-v6/guide/` (6, 5.2 MB): ArtLibrary original with no tool/doc reference.  
  khuon-down.png khuon-left4.png khuon-right3.png over-down.png over-left4.png over-right3.png
- `Assets/ArtLibrary/classes/warrior/trickster-baked/attack/ref/` (8, 4.1 MB): ArtLibrary original with no tool/doc reference.  
  idle-bald-0-down.png idle-bald-1-down-right.png idle-bald-2-right.png idle-bald-3-up-right.png idle-bald-4-up.png idle-bald-5-up-left.png idle-bald-6-left.png idle-bald-7-down-left.png
- `Assets/ArtLibrary/classes/warrior/trickster-baked/face1/src/` (5, 8.3 MB): ArtLibrary original with no tool/doc reference.  
  f1-down.png f1-left4.png f1-right3.png f1-up-left.png f1-up-right.png
- `Assets/ArtLibrary/classes/warrior/trickster-baked/hair1/grey/src/` (4, 7.2 MB): ArtLibrary original with no tool/doc reference.  
  wh1g-left4.png wh1g-right3.png wh1g-up-left-greyfirst.png wh1g-up-right.png
- `Assets/ArtLibrary/classes/warrior/trickster-baked/heads-src/` (20, 36.3 MB): ArtLibrary original with no tool/doc reference.  
  f0h0-down.png f0h0-left4.png f0h0-right3.png f0h0-up-left.png f0h0-up-right.png f0h1-down.png f0h1-left4.png f0h1-right3.png f0h1-up-left.png f0h1-up-right.png f1h0-down.png f1h0-left4.png f1h0-right3.png f1h0-up-left.png f1h0-up-right.png f1h1-down.png f1h1-left4.png f1h1-right3.png f1h1-up-left.png f1h1-up-right.png
- `Assets/ArtLibrary/classes/warrior/trickster-baked/nobandage-chatgpt/` (4, 7.0 MB): ArtLibrary original with no tool/doc reference.  
  nb-h0-down.png nb-h0-up-left.png nb-h1-down.png nb-h1-up-left.png
- `Assets/ArtLibrary/classes/warrior/trickster-baked/template-body/src/` (5, 8.0 MB): ArtLibrary original with no tool/doc reference.  
  b-down.png b-left4.png b-right3.png b-up-left.png b-up-right.png
- `Assets/ArtLibrary/classes/warrior/trickster-baked/template-face0/src/` (8, 13.3 MB): ArtLibrary original with no tool/doc reference.  
  f0-down-nobandage.png f0-down.png f0-left4-nobandage.png f0-left4.png f0-right3.png f0-up-left-nobandage.png f0-up-left.png f0-up-right.png
- `Assets/ArtLibrary/classes/warrior/trickster-baked/template-face1/src/` (4, 6.8 MB): ArtLibrary original with no tool/doc reference.  
  f1n-down.png f1n-left4.png f1n-right3.png f1n-up-right.png
- `Assets/ArtLibrary/classes/warrior/trickster-baked/template-hair0/src/` (5, 9.0 MB): ArtLibrary original with no tool/doc reference.  
  h0-down.png h0-left4.png h0-right3.png h0-up-left.png h0-up-right.png
- `Assets/ArtLibrary/classes/warrior/trickster-baked/template-hair1/src/` (5, 9.0 MB): ArtLibrary original with no tool/doc reference.  
  h1-down.png h1-left4.png h1-right3.png h1-up-left.png h1-up-right.png
- `Assets/ArtLibrary/classes/warrior/trickster-baked/template/src/` (5, 8.2 MB): ArtLibrary original with no tool/doc reference.  
  t-down.png t-left4.png t-right3.png t-up-left.png t-up-right.png
- `Assets/ArtLibrary/classes/warrior/trickster-v6/walk-v64/ref/` (1, 0.1 MB): ArtLibrary original with no tool/doc reference.  
  unity-male-body-idle-sheet.png
- `Assets/ArtLibrary/classes/warrior/trickster-v6/walk-v64/src/` (1, 1.7 MB): pending: whole for dir 7, headless not drawn yet (pending-tasks 03/12 18:45).  
  v64walk-warrior-downleft-2.png
- `Assets/ArtLibrary/classes/warrior/weapons-tiers/src/ref/` (4, 3.0 MB): ArtLibrary original with no tool/doc reference.  
  baked-warrior-down.png contact-sheet-half-v1.png contact-sheet-half-v2.png t0-baked-sword-upright-cut.png
- `Assets/ArtLibrary/classes/wizard/trickster-baked/src/` (29, 49.9 MB): ArtLibrary original with no tool/doc reference.  
  f-weapons-1.png fw-wizard-acc-1.png fw-wizard-back-down-2.png fw-wizard-back-left4-1.png fw-wizard-back-right3-1.png fw-wizard-body-down-1.png fw-wizard-body-left4-1.png fw-wizard-body-right3-1.png fw-wizard-chibi-back-down-1.png fw-wizard-chibi-body-down-1.png fw-wizard-chibi-head-down-1.png fw-wizard-front-down-1.png fw-wizard-head-down-1.png fw-wizard-head-left4-1.png fw-wizard-head-right-2.png fw-wizard-head-right3-1.png fw-wizard-left4-1.png fw-wizard-prop-body-down-1.png fw-wizard-prop-body-down-2.png fw-wizard-prop-body-left4-1.png fw-wizard-prop-body-right3-1.png fw-wizard-prop-down-1.png fw-wizard-prop-down-2.png fw-wizard-prop-left4-1.png fw-wizard-prop-right3-1.png fw-wizard-v4-down-1-keep.png fw-wizard-v4-down-1.png fw-wizard-v4-down-2.png fw-wizard-v5-down-1.png
- `Assets/ArtLibrary/classes/wizard/trickster-v6/src/` (4, 7.6 MB): ArtLibrary original with no tool/doc reference.  
  v62-wizard-hair-concept-1.png v6b-wizard-down-1.png v6b-wizard-left4-1.png v6b-wizard-right3-1.png
- `Assets/ArtLibrary/classes/wizard/trickster-v6/walk-v63/ref/` (19, 8.5 MB): ArtLibrary original with no tool/doc reference.  
  assassin-idle-down.png assassin-idle-left4.png assassin-idle-right3.png cleric-idle-down.png cleric-idle-left4.png cleric-idle-right3.png head-compare-downleft-v64.png head-compare-right-2.png unity-walk-down-8.jpg unity-walk-down-right-8.jpg unity-walk-left-8.jpg unity-walk-right-8.jpg unity-walk-up-8.jpg unity-walk-up-right-8.jpg wizard-idle-down.png wizard-idle-left4.png wizard-idle-right-x2.png wizard-idle-right3.png wizard-walk-unity.jpg
- `Assets/ArtLibrary/heroes/heads/female-v1/ref/` (9, 3.9 MB): ArtLibrary original with no tool/doc reference.  
  lineup-v6-archer-x3.png lineup-v6-assassin-x3.png lineup-v6-cleric-x3.png lineup-v6-mechanic-x3.png lineup-v6-warrior-x3.png lineup-v6-wizard-x3.png lineup2-assassin-x3-full.png lineup2-cleric-x3-full.png lineup2-wizard-x3-full.png
- `Assets/ArtLibrary/heroes/heads/female-v1/src/` (3, 5.7 MB): ArtLibrary original with no tool/doc reference.  
  fh-long-down-1.png fh-long-left4-1.png fh-long-right3-1.png

Ghi chú E:
- `trickster-baked/*` (29/11 - 01/12, Warrior đầu / mặt / tóc / template, 3 nữ fw-/fa-/fc-, nam arch-/mech-): ảnh gốc ChatGPT của bộ test skin `trickster-baked`; phần lớn file đã xử lý (heads/, template*/, body/, head/...) được tool đọc nên là B; file `src/` gốc không ai trỏ tên. Đây là việc trước phiên, giữ.
- `wizard/trickster-baked/{whole,body,head,back}-{old,v1..v5}`: được `Tools/build-wizard-version-exe.sh` + `wizard-whole-test-skin.py` (`whole-old/down.png`) đọc => xếp B, dù là bản thử tỉ lệ 01/12 đã bỏ (V6.2 thay). Muốn dọn thì phải dọn cả script đó.
- Đang dở (không xoá): `v64walk-warrior-downleft-2.png` (chờ bản không đầu), `v64walk-assassin-upright-1.png` (chờ bản không đầu), `v64walk-arch-whole-d2-2.png` (vẽ lại d2 nhưng chưa ghi vào `VERSION_SET`; Archer V6.4 đang dở).

## Ảnh đã xoá sẵn (115, status D)

- `Assets/Resources/Sprites/classes/warrior/body/trickster-baked/` (4): head-0/1 (+mask) cũ của skin Warrior baked; class.json đã chuyển sang `Sprites/heroes/heads/male-v1/head-*` => không còn tham chiếu, OK.  
  head-0-mask.png head-0.png head-1-mask.png head-1.png
- `docs/reference/3d-topdown-concept/` (13): concept 3D top-down 16/11. `docs/pending-tasks.md` dòng ~1225 vẫn nhắc `compare.png` + thư mục.  
  compare.png concept-2-5d-frost-hollow-chatgpt-2.png concept-3d-amber-dunes-chatgpt-4.png concept-3d-frost-hollow-chatgpt-1.png concept-3d-frost-hollow-overhead-chatgpt-6.png concept-3d-frost-hollow-user-angle-chatgpt-5.png concept-3d-frost-hollow-volam-angle-chatgpt-7.png concept-3d-tilted-frost-hollow-chatgpt-3.png ingame-amber-dunes-wizard.png ingame-frost-hollow-warrior.png ingame-scorpion-gorge-assassin.png ingame-thatchwick-village-cleric.png user-reference-camera-angle.png
- `docs/reference/character-trickster-style/` (4): gif mẫu Trickster (buffalo/cat/lion/sheep); không còn ai trỏ.  
  trickster-sprite-buffalo.gif trickster-sprite-cat.gif trickster-sprite-lion.gif trickster-sprite-sheep.gif
- `docs/reference/cleric-fx-ro3/` (6): ảnh chụp FX Cleric 20/11 (kèm 3 file .md cũng bị xoá). CÒN THAM CHIẾU (xem dưới).  
  basic-attack-strip.jpg crowd-40-party-blessed.jpg divine-light-strip.jpg heal-strip.jpg spirit-blessing-strip.jpg willowbrook-meadows-ingame-cleric.jpg
- `docs/reference/hero-layered-ingame/` (9): ảnh bước B nhân vật nhiều lớp 19/11; `docs/sprite-rules.md` dòng ~103 nhắc thư mục.  
  layered-attack-2.png layered-attack-4.png layered-idle-dirs.png layered-idle-same.png layered-walk-2.png online-layered-test-crowd-ring-green-name-1.png online-layered-test-crowd-ring-green-name-2.png online-own-ring-and-green-name-3x.png warrior-regression-before-vs-new.png
- `docs/reference/hero-layered-real/` (32): ảnh bước D 19/11; `docs/sprite-rules.md` dòng ~104 nhắc `headgear-on-heads.png`, `weapons-sizes.png`; `Tools/hero_layered_compose_check.py` ghi ra đây (output).  
  assassin-attack1.png assassin-attack2.png assassin-attack3.png assassin-hats.png assassin-idle.png assassin-walk.png cleric-attack1.png cleric-attack2.png cleric-attack3.png cleric-hats.png cleric-idle.png cleric-walk.png headgear-on-heads.png mechanic-attack1.png mechanic-attack2.png mechanic-attack3.png mechanic-hats.png mechanic-idle.png mechanic-walk.png warrior-attack1.png warrior-attack2.png warrior-attack3.png warrior-hats.png warrior-idle.png warrior-walk.png weapons-sizes.png wizard-attack1.png wizard-attack2.png wizard-attack3.png wizard-hats.png wizard-idle.png wizard-walk.png
- `docs/reference/hero-layered-real/ingame/` (5): chụp trong game 19/11.  
  assassin-crowd-idle-hats.png assassin-crowd-walk-right-hats.png mechanic-crowd-attack-hats.png rosoft-style-same-scene-for-comparison.png warrior-crowd-idle-own-ring-green-name.png
- `docs/reference/hero-layered-weapons/` (35): ảnh cầm vũ khí 19/11; `Tools/build-hero-layered-grips.py` ghi ra đây (output); sprite-rules dòng ~105 nhắc.  
  assassin-attack1.png assassin-attack2.png assassin-attack3.png assassin-idle.png assassin-walk.png cleric-attack1.png cleric-attack2.png cleric-attack3.png cleric-idle.png cleric-walk.png fists-female-attack1.png fists-female-attack2.png fists-female-attack3.png fists-female-idle.png fists-female-walk.png fists-male-attack1.png fists-male-attack2.png fists-male-attack3.png fists-male-idle.png fists-male-walk.png mechanic-attack1.png mechanic-attack2.png mechanic-attack3.png mechanic-idle.png mechanic-walk.png warrior-attack1.png warrior-attack2.png warrior-attack3.png warrior-idle.png warrior-walk.png wizard-attack1.png wizard-attack2.png wizard-attack3.png wizard-idle.png wizard-walk.png
- `docs/reference/hero-layered-weapons/ingame/` (7): chụp trong game 19/11.  
  mechanic-crowd-attack-dirs.jpg mechanic-crowd-attack-left.jpg mechanic-crowd-idle-dirs.jpg warrior-crowd-attack-left-right.jpg warrior-crowd-attack3-left.jpg warrior-crowd-idle-dirs.jpg warrior-crowd-walk-right.jpg

## Tham chiếu gãy (do ảnh đã xoá sẵn)

1. **`Tools/build-soft-fantasy-skill-icons.py` dòng 22** `BG_SHOT = docs/reference/cleric-fx-ro3/willowbrook-meadows-ingame-cleric.jpg` => tool này sẽ lỗi nếu chạy lại. Đây là gãy thật duy nhất trong code / tool.
2. Docs (chỉ là link chết): `docs/pending-tasks.md` (mục Cleric FX 20/11 dòng ~808-815 nhắc `docs/reference/cleric-fx-ro3/`; mục 3D concept ~1225 nhắc `compare.png`), `docs/reference/cleric-buff-status-concept/midgard-fx-map-rings-shadows-chatgpt.md` (trỏ `../cleric-fx-ro3/willowbrook-meadows-ingame-cleric.jpg`), `docs/sprite-rules.md` dòng ~103-105 (thư mục hero-layered-*), `plans/reports/hero-layered-step-d-261119.md`.
3. Không có ảnh nào trong nhóm D / D2 được code game hay dữ liệu Resources (repo và zu-copy) trỏ tới.

## Rủi ro / lưu ý

- D gồm 118 ảnh ArtLibrary (~213 MB) + 84 ảnh docs/plans (~164 MB). Ảnh docs D gồm ảnh so sánh / dải review hôm nay (`v63-walk/` v64-v66 wizard, `unity-hold/`, `v64-walk-warrior/v64-*-8dirs`) nằm cạnh file review `.txt` nhưng không file nào ghi tên ảnh. Nếu muốn giữ bằng chứng review cho ChatGPT thì loại các thư mục này khỏi danh sách.
- `v63-walk/v66-*-30fps-strip-clean.jpg` + `v66-review-round4.txt`: có review V6.6 Wizard nhưng repo KHÔNG có `walk-v66/` => art V6.6 (nếu đã cài) có thể chỉ nằm ở bản sao `D:/temp/zu-copy`. Không liên quan việc xoá, nhưng cần kiểm trước khi commit.
- `rejected-same-leg/` (Archer + Mechanic, 27 ảnh): sprite-rules / `v62-male-walk-design-chatgpt.txt` nhắc thư mục như bằng chứng lỗi; xoá thì dòng đó thành link chết (vô hại).
- `body/old/` (Wizard + Cleric) GIỮ (B): Sổ lỗi 03/12 ghi là "nguồn cũ" và đã dùng làm khung cắt ảnh sửa.
- Nhiều file D là ảnh 1,5-2 MB: tổng D + D2 ~424 MB / 240 ảnh.
- Danh sách xoá: `plans/reports/unused-images-261203-2229-delete-list.txt` (D + D2), `...-delete-list-d2-only.txt` (chỉ D2, để bỏ ra nếu muốn giữ trung gian). Xoá ảnh untracked thì không lấy lại bằng git được: nên chép ra ổ khác trước.

## Câu hỏi còn mở

- Có giữ ảnh so sánh / review hôm nay trong `docs/reference/character-trickster-style/{v63-walk,unity-hold,v64-walk-warrior}` không?
- Có xoá trung gian D2 (hlm / stack / unity-sheet) không?
- Có dọn luôn bộ thử tỉ lệ Wizard `trickster-baked/*-{old,v1..v5}` (đang B vì script so sánh còn trỏ)?
- Sửa `Tools/build-soft-fantasy-skill-icons.py` hay khôi phục `willowbrook-meadows-ingame-cleric.jpg` (`git checkout -- <file>`)?
