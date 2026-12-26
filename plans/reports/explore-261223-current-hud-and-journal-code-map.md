# Current HUD + Star Journal code map (23/12/2026, Explore agent)

Paths relative to `Assets/Scripts/` unless absolute.

## 1. RO Soft HUD (default)
- **Switches**
  - `RoHud.cs`: `RoHud.Active = UiStyle.Ro && !UiScreens.UseNew(UiScreen.Hud)`.
  - `RoHud.Pc = HudLayout.IsWeb`.
  - `RoHud.cs` also holds the layout constants and the builders (Piece, Art, Box, Label, Heavy, Pill, KeyCap, Masked, Bar).
- **PC vs mobile**: `HudLayout.IsWeb`.
  - Desktop counts as web; mobile counts as not web.
  - `--hud mobile|web` forces either one.
  - Web calls `InputAdapter.UseWebBindings()` (Q/E potions).
- **Canvas**: `UiKit.Canvas`.
  - One ScreenSpaceOverlay canvas, sortingOrder 10.
  - CanvasScaler reference 960x640, match height, so the canvas is always 640 tall.
  - Each piece sits under a safe-area root (`PaperLayout.CreateSafeArea`).
- **Entry**: `Bootstrap.cs` ~148-153.
  - Creates `Hud`, `RpgHud.Create`, `TouchControls.Create`, `Minimap.Create`, `WindowsHost.Create`.
  - `RpgHud.Update` builds `RoHudStatus` + `RoHudParty`.
  - `TouchControls.RoSoft.cs` `UseRo()` builds `new RoHudControls(layer)`.
- **`RoHudControls.cs`**
  - Builds `RoHudHotbar` on PC or `BuildMobileCluster` on mobile; then `RoHudMapPanel`, `RoHudWanted`, `RoHudBossBar`, `RoHudCurrency`, `RoHudMenu`.
  - Mobile cluster:
    - joystick (`TouchJoystick` → `TouchControls.SetHeld`)
    - 4-slot `RoHudSkillSlot` ring with swipe paging (`Cycle`)
    - Attack, Auto, Run
    - 2 `Potion()` buttons
- **PC hotbar** (`RoHudHotbar.cs`): [HP Q][MP E] | 8 slots + Fortune 9 | Attack | Auto | Run. Placement from `RoHud.PcBottomRow`.
- **Slots**: `RoHudSkillSlot.cs` and `.Hotbar.cs` (cooldown, MP, lock).
- **Menu**: `RoHudMenu.cs`.
  - Buttons: Mounts, Bag, Skills, Pet, Quest, More.
  - More opens Gacha, Cards, Mounts, Settings.
  - Badges: `NewItemFlags`, `HudBadges`, `SkillPointsFree`.
- **Map**
  - `RoHudMapPanel.cs`: name pill, connection pill, zoom (`Minimap.CycleZoom`), World Map (`WorldMapWindow.Toggle`).
  - `Minimap.RoRound.cs`: the round minimap.
- **Other**
  - `RoHudWanted(.CollapseTab).cs`, `RoHudBossBar.cs`.
  - `RoHudCurrency.cs` (gold + Star Gem).
  - Chat: `ChatWindow.cs` 90-94, using `RoHudChatBar` / `RoHudChatPanel`.

## 2. Actions → method

| Action | Key | Method |
|---|---|---|
| Bag | B | `UiScreens.Toggle(Bag)` (`RpgSession.cs:176`) |
| Skills | T | `UiScreens.Toggle(Skill)` (`WindowsHost.cs:105`) |
| Pet | P | `UiScreens.Toggle(Pet)` (`WindowsHost.cs:112`) |
| Gacha | G | (see `WindowsHost.cs`) |
| Quests | N | `QuestLogWindow.Open` (key handled in `RoHudControls.Tick`) |
| World map | M | `WorldMapWindow.PollKey` → `Toggle` |
| Auto | V | `AutoBattle.Toggle(hero)`; state in `AutoBattle.On` |
| Dash | K | `Press(GameKey.Dash)` → `HeroController:203` |
| Potions | Q / E | `PaperHudPress.Hold(go, HpPotion/MpPotion)` → `RpgSession:180` `Drink`; counts from `PlayerState.PotionCount` |
| Attack | J / Space | `PaperHudPress.Hold(Attack)` |
| Skill slots | 1-8 | tap `SkillMagazine.CastRequested(index)`; aim via `GroundAimInput.*`; digits via `RoLoadoutKeyPressed` |
| Fortune | 9 | `GameKey.Skill9` (mechanic only) |
| Settings | — | `SettingsWindow.Open()` |
| Mounts | — | `MountShopWindow.Open()` |
| Cards | — | `UiScreens.Toggle(Card)` |
| Close | Esc | `WindowsHost:115`, `UiWindows.CloseRegistered` |

## 3. Star Journal
- **`StarJournal.cs`**
  - `JournalTab { Profile, Bag, Skills, Pet, Quests, Settings }`.
  - API: `Open(t)` / `TurnTo` / `Toggle`.
  - 1280x720 frame, scaled by `Fit`, modal.
  - `--ui-book off` turns the journal off.
- **Routing**: only Bag and Skill go through the book (`UiScreens.cs:50`). Pet and Quest still open their own windows.
- **Other files**
  - `.Build.cs`.
  - `.Hud.cs` hides the HUD while the book is open.
  - `.Spreads.cs`.
  - `StarJournalTabs.cs`.
- **Pages** (base class `StarJournalSpread.cs`)
  - Profile: `StarJournalProfileSpread.cs`.
  - Pet: `StarJournalPetSpread`, same file (line 86).
  - Bag: `StarJournalBagSpread(.Grid/.Card/.Equip)`.
  - Skills: `StarJournalSkillSpread(.Tree/.Detail/.Hotbar)`.
  - Quests: `StarJournalQuestSpread.cs`.
  - Settings: `StarJournalSettingsSpread`, same file (line 73); it calls `SettingsWindow.Open`.
- **Helpers**: `StarJournalUi.cs` (Baloo2), `StarJournalCell.cs`, `StarJournalDecor.cs`, `StarJournalIconFit.cs`.
- **Page flip**: `StarJournalFlip.cs` (320 ms) and `StarJournalPageCurl.cs`.
- **Art**
  - `StarJournalArt.Get` loads from `Resources/Sprites/ui/star-journal/` (88 PNGs).
  - 9-slice borders in `Resources/Data/ui/star-journal-borders.json`.

## 4. Sprites and tools
- **HUD art**
  - `Resources/Sprites/ui/ro-soft/hud-*`, loaded by `RoSoftSprites.Named`.
  - Sources in `Assets/ArtLibrary/ui/ro-soft-hud/src`.
- **Cutter**: `Tools/cut-ui-paper-sheet.py` with one JSON per sheet.
  - `Tools/ui-ro-soft-sheets/ro-hud-a..m.json`.
  - `Tools/ui-star-journal-sheets/sj-*.json`.
  - `Tools/build-star-journal-art.py`.
- **9-slice export**
  - `RoSoftSprites.Borders.cs` is generated from `ro-soft-borders.json` by `Tools/export-ui-paper-borders-to-csharp.py`.
  - Do not regenerate the whole file; add lines by hand (Sổ lỗi 06/12).
- **Theme**: `RoSoftTheme.cs`, `RoSoftSkin.cs`.

## 5. Flags for old / new looks
- `--ui-style ro|classic` (`UiStyle.cs`).
- `UiScreens`:
  - `enum UiScreen { Bag, Skill, Pet, Gacha, Chat, Hud, Boss, Wanted, Card }`.
  - `--ui new|old`, `--ui-new list`.
  - A new HUD can follow the same pattern.
- `--ui-book off`, `--hud web|mobile`.
- Visibility gates: `Hud.Hidden`, `Hud.CaptureClean`, `UiWindows.ModalOpen`.

## Open questions
- `RoHudMenu` builds Mounts twice: once as a row button and once inside More.
- `HudEntryButtons*.cs`, `HudCompactParts.cs`, `TouchControls.Menu.cs` / `.WebHotbar.cs`: probably the classic / paper paths; not traced.
