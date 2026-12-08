# ChatGPT review 1 (Tan Pham, 05/12/2026) of the in-game status panel vs 02-hud.png

Chat: https://chatgpt.com/c/6b12f3fb-9a8c-83ec-918b-689775ffd55c (asset sheet I, then review of `status-mockup-before-after.png` + `after-1440-full.jpg`).

- Match: before ~63 %, after (build 2, Baloo 2 font, bars 13.6) ~85 %, expected after the fixes ~96 %. No new asset sheet needed.
- Most important: bars ~40-45 % thicker (keep the row pitch); labels / Lv / values: Baloo 2 too bubbly -> clean heavy sans, ~20 % lighter, value outline 40-50 % thinner, values 10-15 % bigger; label-bar gap +1 % of panel width.
- Smaller: portrait +4-6 %; ring band 10-15 % thinner, blue 15 % softer; plate 15-20 % less blue; HP ~#E95765, MP ~#2688ED, EXP ~#39C7CB; empty track 5-8 % darker; star OK.
- Rest of HUD: menu captions too heavy (outline -30 %); minimap ring 15-20 % too thick; chat bar too blue / transparent (blue-grey 65-75 %), "World" turquoise not green.

Acted on (build 3, NOT built: zu-copy disappeared, see pending-tasks): bars 16.5 / pitch 19.5, Nunito Bold + same-colour outline (faux ExtraBold) instead of Baloo, value rim 0.8 in the bar's dark shade, track 7 % darker, menu captions back to Nunito.
Not done: colour shifts of the fills, ring / plate saturation, portrait +5 %, minimap ring, chat bar colours.

# Minimap (05/12, same chat)
Sheet J `Assets/ArtLibrary/ui/ro-soft-hud/src/ro-hud-j-minimap-thin-chatgpt-1.png` (thin ring + hole mask, navy "+", white pill tray, navy / green pills, yellow arrow, pin, wifi). Review of the offline composite `minimap-mockup-before-after.png`: 88 %. Acted on: tray centred over the circle and overlapping the ring top by 8 units (~6 % D), tray height 26 (was 30), width >= D, pill padding 7-8, gap 2, wifi after the text, "+" 6 % further in, plain Nunito Bold (no faux bold). Result composite: `minimap-mockup-vs-after2-composite.png` (circle content there is a placeholder crop; old HUD bits of the background capture still show).
Not done: white rim around each pill (art; ChatGPT: remove, keep only the tray rim), ring a further 10-15 % thinner (art), channel green -> #328D60, map content (mockup shows painted POI icons: shop, house, warp).

# Round 3 (05/12, user approved all remaining critiques)
Sheet K `ro-hud-k-fixes-chatgpt-1.png` (plate less blue, pills without white outline, green #328D60, fills HP #E95765 / MP #2688ED / EXP #39C7CB, darker track, minimap icons shop / house / warp, grey-blue chat bar) + sheet L `ro-hud-l-rings-chatgpt-1.png` (rings redrawn: K's rings came out THICKER, ~7.5 %; L measures 3.7 % minimap / 4.5 % portrait). Cut: `Tools/ui-ro-soft-sheets/ro-hud-k-fixes.json` (rings skipped), `ro-hud-l-rings.json`.
Review of offline composite v4 (`hud-v4-*`): status 93 %, minimap 94 %, chat 95 %, overall 94 %; "artwork essentially finished". Acted on: bars 18.5 / pitch 21 (plate 77), Lv pill 84x24, value rim 0.65, tray overlap 12 units, pill font 12 / pad 6-7 / icon 11, "+" 30, arrow 16.5, chat bar 8 % darker. Result: `hud-v5-offline-composite-1440.jpg`, `hud-v5-status-crop.png`, `hud-v5-minimap-crop.png` (portrait face / map / background are placeholder crops). Font weights: ChatGPT recommends Bold 700 for most HUD text, ExtraBold 800 only for numbers if needed.
Not done: Nunito ExtraBold/Black TTF (download held: needs the user's own go-ahead in chat), tray is still ~115 % of the circle with "Offline" (longer than "Ch.1"), portrait zoom (placeholder in the composite only).
