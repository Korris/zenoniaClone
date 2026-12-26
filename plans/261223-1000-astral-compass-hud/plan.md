# Astral Compass HUD + Star Journal rebuild (23/12/2026)

User: "kêu nó design 1 HUD mới hoàn toàn theo ý nó" → then "sau khi design bạn làm giúp tui tất cả". Design = ChatGPT pham tan (full authority),
chat https://chatgpt.com/c/6b2b2835-4ba4-83ec-9da9-54f31553c59d. Approved mockups (docs/reference/ui/hud-redesign-261223/):
- `hud-final-pc-chatgpt.png` PC HUD (9.6), `hud-final-mobile-chatgpt.png` Mobile HUD (9.5)
- `journal/journal-ch01..07-chatgpt.png` the 7 Star Journal chapters + `journal/journal-chapters-plan-pham-tan.txt`
- `hud-final-menu-settings-pham-tan.txt` (decisions below), `sheets/hud-sheet-list-pham-tan.txt` (UI Sprite Production Bible: 20 sheets, piece list)

## Decisions (ChatGPT)
- No 6-button menu row, no Settings gear on the HUD: ONE "Star Journal" button bottom-centre (PC label + key B; T / P / N still open
  Skills / Pet / Quests pages straight; Esc with nothing open = Settings page). Red dot on the button when skill points free / quest ready.
- Journal chapters (7, right-side tabs, active tab gold, others navy): 01 Profile, 02 Bag & Equipment, 03 Skills, 04 Pets, 05 Mounts,
  06 Quests, 07 Settings. Mounts becomes a chapter (was a window). No "More".
- PC HUD: top-left portrait ring + Lv plaque + HP / MP / EXP bars; top-right gold (+), Star Gem (+); compass minimap with + / - zoom and a
  world-map button, region name plaque under it; bottom-left chat input bar; bottom: HP (Q) / MP (E) potion slots with counts, Star Journal
  button, AUTO ON / OFF button (V), 8 skills (2 x 4, keys 1-8). NO attack button (mouse click attacks), NO joystick, no skill 9.
- Mobile HUD: same top; left joystick; chat = bubble button; bottom centre Star Journal button (word "Star Journal", no key);
  right "Dual Arc Combat": big attack button bottom-right, 8 skills on two arcs round it (all 8 visible, no paging), potions + AUTO next to it,
  no key labels. Touch targets >= 44 canvas units.
- Wanted boss card / Online-Offline / Dash: not on the mockups; keep the functions (Wanted card restyled with sheet 20, small, top-right
  under the minimap; dash K on PC keyboard only, mobile dash button small above the attack button) — lead's call, keeps gameplay.

## Art
- Pieces: `Assets/Resources/Sprites/ui/astral-compass/sNN-KK.png` (sheet NN, piece KK). Look at `docs/reference/ui/hud-redesign-261223/sheets/_index-sNN.jpg`
  (numbers drawn on each piece) to pick ids. Loader: `Assets/Scripts/UI/AstralCompass/AstralCompassArt.cs` (Get, Sliced(frac), Image) — shared, lead owns.
- Sheets: s01 frames, s02 buttons, s03 toggles / sliders / checkbox / dropdown, s04 status (portrait ring, plaques, bars),
  s05 currency + arrows + dots, s06 minimap, s07 skill rings / attack / arcs / hotbar plate / cooldown disc, s08 joystick / potions / auto,
  s09 journal launcher + chat, s10 book covers / spine, s11 pages, s12 tabs + tab icons + ribbons, s13 item slots, s14 equip / filter icons,
  s15 stat icons, s16 skill constellation, s17 pet / mount, s18 quest, s19 settings icons, s20 boss / wanted.
- No text baked in art: all labels / numbers are TMP / uGUI Text (existing fonts).

## Phases (parallel, own files only)
| Phase | Owner | Files |
|---|---|---|
| A HUD PC + mobile | agent hud | `RoHud*.cs`, `TouchControls.RoSoft.cs`, `Minimap.RoRound.cs`, `RoHudChat*.cs`, new `Assets/Scripts/UI/AstralCompass/AstralHud*.cs` |
| B Star Journal 7 chapters | agent journal | `StarJournal*.cs`, `UiScreens.cs` routing, new `Assets/Scripts/UI/AstralCompass/AstralJournal*.cs` |
| C build, capture, review, fix | lead | build + screenshots vs mockups |

Old look stays selectable: `--hud-style ro` (old RO Soft HUD), `--journal-style old` (old journal art). New = default.

## Rules for agents
- Read `docs/ui-layout-rules.md` (all) and `docs/world-art-direction-rules.md` first (CLAUDE.md). Box model: padding / gap / centring as constants.
- DO NOT run Unity / builds; write compile-clean C# 9 (Unity 6, uGUI). No git commits. Shared files you need changed: tell the lead.
- Reuse all existing logic (actions map: `plans/reports/explore-261223-current-hud-and-journal-code-map.md`); only visuals + layout change.
- Report: files, flags, what is not done / unsure.
