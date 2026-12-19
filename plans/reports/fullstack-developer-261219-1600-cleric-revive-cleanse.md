# Cleric revive / cleanse + manual return to town (19/12/2026)

Status: code done, not committed. Unity compile NOT verified in Unity (see "Compile / tests").

## Files

New
- Assets/Scripts/Rpg/Skills/ReviveCleanseRules.cs: engine-free constants (50% HP/MP, 1500 ms invuln, 3000 ms immunity, return-to-town timings), `ApplyAllyRevive`, `InReviveRange`, `DebuffImmunity` timer.
- Assets/Scripts/Skills/SkillReviveCleanse.cs: the Revive / Cleanse effect handlers.
- Assets/Scripts/HeroController.Death.cs: manual-respawn rule, `RequestReturnToTown`, `ReviveByAlly`, `Cleanse`, immunity.
- Assets/Scripts/ReturnToTownPrompt.cs: the button.
- Assets/Scripts/ClericReviveFx.cs: VFX hook (empty).
- Tests/dotnet/ZenoniaSkills.Tests/ReviveCleanseTests.cs.

Edited
- Rpg/Skills: SkillEnums (EffectKind + Revive=9, Cleanse=10), SkillTable (ReviveFx / CleanseFx builders), SkillTable.Cleric (idx 6, 7), SkillDescribe (2 sentences), SkillHitSplit (dropped both cleric rows).
- Skills/SkillEffects.cs (dispatch).
- HeroController.cs (StepDead, immunity tick, Respawn event arg, R-key guard while dead), HeroController.WantedStatus.cs (immunity checks, ProxyStatus kind None, PredictFreeze).
- Net: NetEventBus.HeroRespawned(h, reviver), NetEventTypes (HeroRespawned carries `Other`), NetOpcodes (protocol 43), NetClient.SendReturnToTown, NetEventPlayer (HeroRespawned case), ZoneServer (NetOp.Revive handler + disconnect).
- WindowsHost (creates the prompt), RpgSession (quit/pause while dead), AutoBattle.Brain (skips Revive/Cleanse skills).
- ClericAscensionLightFx / ClericPurifyLightFx / ClericLightSkills (comment): no longer read the Strike; monster hit flashes + hit-stop removed.
- Assets/Editor/SkillExecutorCheck.cs (cleric no longer has an around-self strike).
- Tests: SkillScheduleTests (cases for new kinds), SkillHitSplitTests (ascension line), MessageRoundTripTests (protocol 43, HeroRespawned.Other).

## Task 1: death stays death
- `ControlledByPlayer` = online predicted hero, server hero of a remote player (StepGate set), or offline/host own hero with no AiPressed. Those stay dead. Everything else (AiPressed bots, debug party, Swarm-free tests) keeps the 1400 ms auto respawn.
- Return to town = existing `Respawn()` unchanged (start of the current map, -10% EXP, full HP/MP, 1500 ms invuln). Not literally a town: GameConfig.HeroStart is the map's PlayerStart, as before.
- Online: client sends existing `NetOp.Revive` (no payload, reliable) via `NetClient.SendReturnToTown()`; `ZoneServer` calls `hero.OnReturnToTownRequest()`. Server ignores it unless dead for >= 800 ms. Offline/host: button calls `Respawn()` directly.
- UI: `ReturnToTownPrompt` (caption "You have fallen" + `btn-gold` art button via UiWinKit.ArtButton, RoSoftSkin.Light, centre of screen, 220x48, centred text). Appears 1000 ms after death for the local hero only. Key: R (GameKey.Enhance; debug look toggle is skipped while dead). Online it hides 1.2 s after sending so it is not sent twice.
- Side effects: monsters already skip dead heroes (NearestAlive, Monster.Ai, TakeDamage guard); corpse stays where it fell. Spawner `AnyWithin` still counts a corpse (respawns stay away from it). Disconnect while dead: server calls `ForceReturnToTown()` before saving (penalty + saved at map start). Offline quit/pause while dead: same (RpgSession). Zone transfer: portals already refuse dead heroes. Autosave is skipped while dead (already was).
- Existing "You were defeated: -N EXP" toast now fires on the return-to-town, not on the fall. No death screen existed besides it.

## Task 2: Revive
- `EffectKind.Revive` (appended). `SkillReviveCleanse.Revive`: authority only; dead heroes of `PartyAllies.Are` within Radius of `SkillAim.PlacedCentre` (caster feet). `HeroController.ReviveByAlly(caster)`: stand up where it lies, 50% HP/MP (rounded, min 1 HP), no EXP loss, invuln 1500 ms, cooldowns/buffs kept, statuses cleared, toast "Revived by NAME" to the target.
- Broadcast: `NetEventType.HeroRespawned` now carries `Other` = reviver NetId (0 = town respawn). Wire change, protocol 43 (pinned test updated). Position X/Y was already in it.
- Order in Divine Ascension: Heal first, Revive second (both 0 ms): heal skips the dead, so the revived keep exactly 50%.

## VFX hook (for you)
`ClericReviveFx.Play(HeroController revived, HeroController caster)` in Assets/Scripts/ClericReviveFx.cs (body = "VFX pending").
- Offline / host (authority that renders): called from `SkillReviveCleanse.Revive` at the Revive step = 0 ms after the cast starts; hero is already alive.
- Online client: called from `NetEventPlayer` on `HeroRespawned` with Other != 0 = server tick of the cast (0 ms) + client render delay (~150 ms interp) + latency/2. The revived proxy flips dead -> standing with the snapshots around then. `caster` may be null if it left the map.
- Never on a dedicated server. Not called for a plain return to town.

## Task 3: Divine Ascension
`Fx(HealFx(450f, radius 5), ReviveFx(5f))`, lockMs 900, 550% strike removed. SkillDescribe now: "Heal you and allies within 5 tiles for 450% ATK. Revive fallen allies within 5 tiles at 50% HP and MP, no EXP lost, invulnerable 1.5s." (pane limit 140 chars is tested). No localisation json holds skill text. ClericAscensionLightFx takes the radius from the first effect with a radius and no longer flashes monsters (hit-stop dropped, shake 0.2 kept). SkillHitSplit row removed.

## Task 4: Purification
`Fx(CleanseFx(3f))`, lockMs 450, 350% strike and the "no-op" comment removed. `SkillReviveCleanse.Cleanse`: `SkillSupport.Collect` (living allies in circle incl. caster) -> `HeroController.Cleanse(3000)`: `wantedStatus.Clear()` (slow, chill, freeze, stun, burn, poison, mark), `ClearWantedFreeze()` (frozenMs, ice picture), grants `DebuffImmunity` 3000 ms. While immune `TakeWantedSkillHit` still deals damage but applies no status / freeze / knockback, and `DebugPoison` is ignored.
Prediction: Cleanse sends `HeroStatus(Poison, 0)` (clears icon) and `HeroStatus(None, 3000)` = immunity (no new wire shape: kind 0 was unused). `ProxyStatus` stores the end time; `PredictFreeze` returns early while immune, so the local hero is not frozen by a guess. After a Cleanse, `OwnerSim.FreezeLeft` is 0 so the next snapshot un-freezes the predicted copy (Discrete state includes the frozen bit, forces a reconcile). Immunity ends on the authority via the same timer; Respawn clears it.
Tooltip: "Remove every debuff from you and allies within 3 tiles, then block new debuffs for 3s." Rank lines: "Ranks only raise the MP cost".
Auto-battle no longer casts either skill (no damage; it would burn the long cooldown).

## Server rebuild (not done)
Zone server = Unity dedicated Linux build from a copy: `Tools/build-linux-server.ps1 -CopyDir <copy> -OutFile <...>/ZenoniaServer.x86_64`, then `Tools/package-server.ps1` (archive, then `bash start.sh` on the box, docs/deploy.md); deploy/zone/Dockerfile+entrypoint.sh for the docker path. The skill table is in Assets, so the rebuild picks it up. Protocol 43 means old clients are refused (version mismatch) - both sides must update together.

## Compile / tests
- Editor.log: last write 16:09, before most of my edits; newest compile in it shows only an old CastBar.cs CS0165 (already fixed on disk). Unity had not recompiled my changes when I stopped, so "error CS" for my files is unchecked. Please let Unity recompile and read Editor.log.
- Tests: machine only has SDK 9, `dotnet test` on the repo projects fails (net10). I ran both suites from scratch csprojs targeting net9.0 over the same sources: ZenoniaSkills 883 pass, 14 fail - all 14 are file-path tests (Taurus specs, palettes, headgear json, server-api catalogs) that locate the repo from the test binary dir, which was the scratch dir; none touch this change. My 10 new tests, SkillHitSplit, SkillSchedule, SkillDescribe tests pass. ZenoniaNet MessageRoundTrip + DuelMessage: 28/28 pass.
- Not run: ZenoniaSwarm (standalone protocol bot, does not reply with Revive; if a bot dies it stays dead - add a NetOp.Revive send when its snapshot entry has HeroFlags.Dead if you run long swarms).

## Unresolved questions
1. "Town": respawn point is still the current map's start (old behaviour), not a town map. Want a real town warp?
2. Protocol bumped 42 -> 43 although both are "unreleased"; ok?
3. Persistent corpse blocks the spawner's near-player check; fine or should dead heroes be ignored there?
4. A periodic server save while dead stores hp 0 + the death spot; reload gives full HP at that spot with no penalty (loader's "never load a dead hero"). Only a crash while dead hits it; leave?
5. Key R conflicts with nothing while dead, but Enter stays chat. OK?
