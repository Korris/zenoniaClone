# Astral Kin — Skill Audio / SFX Design V1.1

**Phạm vi:** 24 skill đã thiết kế (Mechanic Thỏ, Battlemage Mèo & Warrior Sư tử). Đây là bộ prompt tiếng Anh có thể copy từng dòng vào ElevenLabs Sound Effects, kèm trigger Unity và duration gợi ý. Không chứa file audio đã tạo.

## Quy tắc sản xuất

- Tạo từng cue riêng; không gộp mọi pha thành một clip. Với các cue lặp nhiều lần, tạo 3–4 variation và dùng một cue cho mỗi lần hit.
- ElevenLabs Playground → Sound Effects → nhập prompt → đặt Duration theo bảng, chọn Looping chỉ với cue loop. Bắt đầu ở Prompt Influence mặc định 30%; thử tăng nếu âm lệch ý. Mỗi prompt trong bảng đã bao gồm yêu cầu không nhạc/giọng/ambient.
- Xuất WAV 48 kHz. Dùng tên file đề xuất, giữ mono nếu là âm thanh spatial tại actor/projectile; kiểm audition, trim silence và normalize nhất quán trước import. Loop phải test seam, không bị click. Các cue kéo dài có thể fade-out trong Unity.
- Các duration dưới đây là chiều dài clip đề xuất, **không phải timestamp animation**. Trigger theo Animation Event hoặc gameplay event tương ứng; một clip hit không nên xảy ra khi đòn miss. VFX và combat logic dùng chung sự kiện.
- Bản sắc: Mechanic = kim loại đồng, gear/ratchet, năng lượng cyan; Battlemage = pha lê amethyst, sắc thái tinh tú, hơi ma thuật và chuông tinh tế; Warrior = tiếng kiếm thép, va chạm giáp, bước chân nặng, hào quang vàng và lửa cho Inferno Crash. Không dùng ambience/melody nền trong SFX.
- Tên file `AK_SFX_<SkillID>_<Cue>_v01.wav`, tăng v02/v03 khi tạo variation. Các cue Loop start/stop theo thời gian tồn tại skill hoặc shield, không phải chiều dài file.

Nguồn tham khảo ElevenLabs: [Sound Effects guide](https://elevenlabs.io/docs/eleven-creative/playground/sound-effects) | [Prompting recommendations](https://elevenlabs.io/docs/help-center/product/core-capabilities/sound-effects/how-do-i-prompt-for-sound-effects).

# Mechanic

## MC01 — Gearbreaker

| File WAV | Trigger Unity | Duration | Mode | Prompt ElevenLabs (copy nguyên văn) |
|---|---|---:|---|---|
| AK_SFX_MC01_charge_v01.wav | CastStart | 0.65s | one-shot | Small brass cog mechanism winds up with fast ratchet clicks, a rising cyan arcane electric hum, crisp close-miked detail, compact build-up. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |
| AK_SFX_MC01_swing_v01.wav | CastRelease | 0.50s | one-shot | Heavy short handled clockwork hammer swinging in a fast arc, metallic air whoosh with a brief golden gear whirr, strong directional motion. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |
| AK_SFX_MC01_impact_v01.wav | Hit | 0.75s | one-shot | Powerful magical hammer strikes stone, hard metallic hit, compact sub-bass thud, cyan electric crackle and scattered tiny stone chips, tight powerful transient. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |
| AK_SFX_MC01_aftershock_v01.wav | Recover | 0.90s | one-shot | Low circular mechanical shockwave quickly dissipating, little brass rattles and fading electric sparks, soft crisp tail. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |

## MC02 — Arc Coil

| File WAV | Trigger Unity | Duration | Mode | Prompt ElevenLabs (copy nguyên văn) |
|---|---|---:|---|---|
| AK_SFX_MC02_charge_v01.wav | CastStart | 0.65s | one-shot | Portable magical brass coil charges with pulsing electrical buzz rising in pitch, tiny gear clicks, bright clean cyan energy. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |
| AK_SFX_MC02_fire_v01.wav | CastRelease | 0.50s | one-shot | Short focused arcane electric bolt launches with sharp zap and very fast energized airy hiss, distinct attack. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |
| AK_SFX_MC02_chain_hit_v01.wav | EachTargetHit | 0.50s | one-shot | Tight electric crack across a magical target, bright snapping zap with small metal resonance, quick clean ending, reusable on successive targets. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |
| AK_SFX_MC02_fade_v01.wav | Recover | 0.65s | one-shot | Electrical hum breaks into tiny intermittent sparks, soft falling pitch, dissipates into silence. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |

## MC03 — Clockwork Sentry

| File WAV | Trigger Unity | Duration | Mode | Prompt ElevenLabs (copy nguyên văn) |
|---|---|---:|---|---|
| AK_SFX_MC03_deploy_v01.wav | Deploy | 0.60s | one-shot | Compact brass clockwork cube lands on stone, satisfying metallic clunk with tiny gear click. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |
| AK_SFX_MC03_unfold_v01.wav | DeployOpen | 0.90s | one-shot | Small charming clockwork turret unfolds, interlocking brass hinges, three spring loaded legs engage, final precise mechanical snap. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |
| AK_SFX_MC03_idle_v01.wav | TurretActive | 2.00s | loop | Seamless quiet brass clockwork turret idling, gentle gear rotation and low cyan energy motor hum, consistent level, no distinct start or stop. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |
| AK_SFX_MC03_fire_v01.wav | EachTurretShot | 0.50s | one-shot | Small fantasy brass turret discharges a clean cyan magical energy pulse, sharp pop with a tiny gear recoil click. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |
| AK_SFX_MC03_retract_v01.wav | TurretDespawn | 0.90s | one-shot | Tiny mechanical turret folds inward, rapid descending ratchet clicks and soft magical chime as the device vanishes. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |

## MC04 — Magnet Vortex

| File WAV | Trigger Unity | Duration | Mode | Prompt ElevenLabs (copy nguyên văn) |
|---|---|---:|---|---|
| AK_SFX_MC04_place_v01.wav | CastRelease | 0.50s | one-shot | A small bronze magnetic disc thrown through air and landing with a neat metallic ping on stone. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |
| AK_SFX_MC04_activate_v01.wav | FieldStart | 0.75s | one-shot | Electromagnetic fantasy coil powers on, circular rising synth-like magical whir with precise brass clicks and low pulse. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |
| AK_SFX_MC04_pull_v01.wav | FieldActive | 1.50s | loop | Seamless swirling magnetic vortex, oscillating bassy energy hum and thin electric whistling, subtle ticking brass ratchets, steady and repeatable. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |
| AK_SFX_MC04_pulse_v01.wav | FieldEnd | 0.70s | one-shot | Tight magnetic energy compression followed by a punchy cyan pulse outward, bright electrical snap and brief metallic resonance. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |

## MC05 — Rocket Dash

| File WAV | Trigger Unity | Duration | Mode | Prompt ElevenLabs (copy nguyên văn) |
|---|---|---:|---|---|
| AK_SFX_MC05_ready_v01.wav | CastStart | 0.50s | one-shot | Tiny clockwork boot boosters deploy with two crisp metallic clicks and a rapidly rising magical jet whine. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |
| AK_SFX_MC05_dash_v01.wav | DashStart | 0.55s | one-shot | Quick fantasy jet propulsion burst, bright rushing air, short golden electric fizz and low thrust, fast and clean. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |
| AK_SFX_MC05_brake_v01.wav | DashEnd | 0.50s | one-shot | Mechanical boots skid on stone, short gritty scraping sound with small metallic sparks and air deceleration. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |
| AK_SFX_MC05_recover_v01.wav | Recover | 0.50s | one-shot | Boot mechanism retracts with a tiny click and diminishing soft energy hum. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |

## MC06 — Triple Gear Mine

| File WAV | Trigger Unity | Duration | Mode | Prompt ElevenLabs (copy nguyên văn) |
|---|---|---:|---|---|
| AK_SFX_MC06_throw_v01.wav | EachMineDeploy | 0.50s | one-shot | Small brass cog disc spins through air and lands on stone with a light metal clink. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |
| AK_SFX_MC06_arm_v01.wav | MineArmed | 0.55s | one-shot | Compact mechanical trap engages with a ratcheting click, two crisp magical beeps and a soft electrical hum. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |
| AK_SFX_MC06_explode_v01.wav | EachMineDetonate | 0.65s | one-shot | Compact fantasy gear mine bursts with metallic clatter, controlled low thump and bright cyan electric crack, short explosive transient with minimal tail. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |
| AK_SFX_MC06_fade_v01.wav | MineDespawn | 0.60s | one-shot | Tiny scattered brass fragments and electric sparks dissolve into quiet metallic shimmer. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |

## MC07 — Repair Field

| File WAV | Trigger Unity | Duration | Mode | Prompt ElevenLabs (copy nguyên văn) |
|---|---|---:|---|---|
| AK_SFX_MC07_summon_v01.wav | CastStart | 0.75s | one-shot | Small brass winged healing drone unfolds with soft mechanical clicks, delicate bell chime and gentle warm energy swell. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |
| AK_SFX_MC07_project_v01.wav | FieldStart | 0.80s | one-shot | Healing drone projects a soft mint energy field, gentle upward airy magical swell, warm golden chimes. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |
| AK_SFX_MC07_heal_loop_v01.wav | FieldActive | 2.00s | loop | Seamless soothing magical healing drone field, soft smooth shimmering mint energy hum with delicate glass chimes, restrained, steady, not musical. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |
| AK_SFX_MC07_close_v01.wav | FieldEnd | 0.75s | one-shot | Healing aura gently fades, little drone folds its brass wings with two soft clicks and a tiny descending bell. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |

## MC08 — Astral Gear Press

| File WAV | Trigger Unity | Duration | Mode | Prompt ElevenLabs (copy nguyên văn) |
|---|---|---:|---|---|
| AK_SFX_MC08_overload_v01.wav | CastStart | 0.90s | one-shot | Deep magical industrial gear hammer charging, escalating brass ratchet turns and rising bright electrical resonance with controlled bass. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |
| AK_SFX_MC08_assemble_v01.wav | AssemblyStart | 1.10s | one-shot | Large summoned clockwork press assembles in midair, interlocking metal cogs, heavy piston slide, powerful satisfying mechanical lock, magical blue hum. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |
| AK_SFX_MC08_crush_v01.wav | Hit | 1.00s | one-shot | Massive fantasy brass piston press slams stone, deep powerful low impact, resonant metal crunch, brilliant arcane electric burst and fast scattering debris, short controlled decay. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |
| AK_SFX_MC08_aftermath_v01.wav | Recover | 1.10s | one-shot | Huge magical mechanism disassembles, diminishing metal rattles and airy cyan energy ripple, scattered tiny golden sparks fade out. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |

# Battlemage

## BM01 — Arcane Cleave

| File WAV | Trigger Unity | Duration | Mode | Prompt ElevenLabs (copy nguyên văn) |
|---|---|---:|---|---|
| AK_SFX_BM01_cast_v01.wav | CastStart | 0.60s | one-shot | Rising amethyst crystal hum with soft tiny star chimes, delicate arcane resonance gathering to a concise peak. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |
| AK_SFX_BM01_swing_v01.wav | CastRelease | 0.50s | one-shot | Fast airy magical crescent whoosh, bright crystalline edge slicing through air, elegant violet energy, crisp directional motion. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |
| AK_SFX_BM01_impact_v01.wav | Hit | 0.60s | one-shot | Sharp crystalline magical strike with compact low magical thump and a brief sparkling star impact, clean transient. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |
| AK_SFX_BM01_fade_v01.wav | Recover | 0.80s | one-shot | Fading violet shimmer and scattered tiny star bells, smooth descending magical tail resolving into silence. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |

## BM02 — Astral Lance

| File WAV | Trigger Unity | Duration | Mode | Prompt ElevenLabs (copy nguyên văn) |
|---|---|---:|---|---|
| AK_SFX_BM02_condense_v01.wav | CastStart | 0.70s | one-shot | Amethyst crystal energy condenses into a focused spear, rising narrow harmonic hum and tiny sparkling crystal ticks. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |
| AK_SFX_BM02_launch_v01.wav | CastRelease | 0.50s | one-shot | Fast piercing astral projectile launching, brilliant short rising whistle and clean magical beam rush, sharp directional transient. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |
| AK_SFX_BM02_pierce_v01.wav | EachTargetHit | 0.50s | one-shot | Precise piercing crystalline magical impact with quick bell-like crack and compact low thump, reusable for successive targets. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |
| AK_SFX_BM02_trail_v01.wav | ProjectileEnd | 0.65s | one-shot | Narrow luminous magical trail dissolves into fine violet star particles with soft fading hiss. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |

## BM03 — Frost Nova

| File WAV | Trigger Unity | Duration | Mode | Prompt ElevenLabs (copy nguyên văn) |
|---|---|---:|---|---|
| AK_SFX_BM03_charge_v01.wav | CastStart | 0.70s | one-shot | Cold magical frost gathers around a crystal staff, soft icy wind and rising icy glass shimmer, delicate high frequency texture. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |
| AK_SFX_BM03_nova_v01.wav | Hit | 0.80s | one-shot | Wide circular frost nova bursts outward, compact low magical thump, crisp crackling ice and a broad cold air rush. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |
| AK_SFX_BM03_freeze_v01.wav | EachTargetFrozen | 0.55s | one-shot | Ice rapidly crystallizes around a magical target, crisp frost crackle and delicate crystalline locking snap. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |
| AK_SFX_BM03_thaw_v01.wav | FreezeEnd | 0.70s | one-shot | Small translucent ice crystals fracture into glittering chips and gentle dissipating cold mist. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |

## BM04 — Moon Prison

| File WAV | Trigger Unity | Duration | Mode | Prompt ElevenLabs (copy nguyên văn) |
|---|---|---:|---|---|
| AK_SFX_BM04_mark_v01.wav | CastStart | 0.65s | one-shot | A lunar rune is drawn across stone, quiet mystical violet hum and small golden celestial chimes. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |
| AK_SFX_BM04_rise_v01.wav | FieldStart | 0.85s | one-shot | Four elegant crescent energy pillars rise and link into a lunar cage, widening airy shimmer, bright crystalline locking chime. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |
| AK_SFX_BM04_hold_v01.wav | FieldActive | 1.50s | loop | Seamless restrained magical containment field, soft vibrating amethyst resonance and faint celestial shimmer, stable and repeatable, no melody. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |
| AK_SFX_BM04_release_v01.wav | FieldEnd | 0.65s | one-shot | Lunar magical barrier quietly fractures into delicate crystal shards and twinkling star particles, fast fade. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |

## BM05 — Phase Step

| File WAV | Trigger Unity | Duration | Mode | Prompt ElevenLabs (copy nguyên văn) |
|---|---|---:|---|---|
| AK_SFX_BM05_open_v01.wav | CastStart | 0.55s | one-shot | Two small astral portals open with quick rising violet shimmer and a pair of delicate crystalline chimes. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |
| AK_SFX_BM05_vanish_v01.wav | BlinkOut | 0.50s | one-shot | Magical teleportation vanish, soft inward implosion whoosh and tiny sparkling star particles, short and weightless. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |
| AK_SFX_BM05_reappear_v01.wav | BlinkIn | 0.55s | one-shot | Bright magical reappearance pop with crisp compact amethyst sparkle, light airy expansion and star chime. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |
| AK_SFX_BM05_fade_v01.wav | Recover | 0.60s | one-shot | Two portal runes softly close, descending shimmering tone and tiny fading star particles. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |

## BM06 — Rune Ward

| File WAV | Trigger Unity | Duration | Mode | Prompt ElevenLabs (copy nguyên văn) |
|---|---|---:|---|---|
| AK_SFX_BM06_rune_v01.wav | CastStart | 0.65s | one-shot | Three crystalline arcane runes rotate around a caster, smooth ascending magical hum with three soft bright chimes. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |
| AK_SFX_BM06_shield_up_v01.wav | ShieldStart | 0.70s | one-shot | Transparent amethyst energy shield forms, elegant rounded magical swell and crisp glass-like activation tone. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |
| AK_SFX_BM06_blocked_hit_v01.wav | OnShieldHit | 0.50s | one-shot | Energy projectile hits a magical crystal shield, tight resilient glassy ping with compact muted bass, bright surface ripple, no shattering. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |
| AK_SFX_BM06_shield_loop_v01.wav | ShieldActive | 2.00s | loop | Seamless faint protective magical shield hum, soft stable violet crystal resonance, very restrained and repeatable, no melody. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |
| AK_SFX_BM06_release_v01.wav | ShieldEnd | 0.75s | one-shot | Magical crystal shield disperses into a quick expanding soft-energy pulse, little star chimes with controlled fading tail. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |

## BM07 — Celestial Barrage

| File WAV | Trigger Unity | Duration | Mode | Prompt ElevenLabs (copy nguyên văn) |
|---|---|---:|---|---|
| AK_SFX_BM07_mark_v01.wav | CastStart | 0.60s | one-shot | Celestial target sigils appear with five light sparkling ticks and a delicate ascending arcane shimmer. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |
| AK_SFX_BM07_summon_v01.wav | StarsReady | 0.90s | one-shot | Several luminous stars crystallize above a battlefield, layered delicate star bells and rising cosmic resonance, restrained magical tension. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |
| AK_SFX_BM07_fall_v01.wav | EachStarDrop | 0.50s | one-shot | Small celestial star projectile falls rapidly through air, sharp shimmering downward whistle and bright magical rushing trail. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |
| AK_SFX_BM07_impact_v01.wav | EachStarHit | 0.60s | one-shot | Small brilliant star strikes stone, crisp magical impact with crystalline sparkle and compact low thud, short decay for repeated impacts. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |
| AK_SFX_BM07_fade_v01.wav | Recover | 0.80s | one-shot | Several tiny celestial sparkles drift away and dissolve, softly falling chimes and smooth fading air. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |

## BM08 — Eclipse Cataclysm

| File WAV | Trigger Unity | Duration | Mode | Prompt ElevenLabs (copy nguyên văn) |
|---|---|---:|---|---|
| AK_SFX_BM08_seal_v01.wav | CastStart | 0.90s | one-shot | Large celestial rune opens with deep mystical pulse and rising amethyst resonance, tiny golden star chimes, ominous but beautiful. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |
| AK_SFX_BM08_eclipse_v01.wav | EclipseForm | 1.20s | one-shot | Massive dark violet celestial orb materializes, deep cosmic resonant swell with a slowly widening bright golden corona shimmer, intense anticipation. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |
| AK_SFX_BM08_beam_impact_v01.wav | Hit | 1.15s | one-shot | Gigantic pillar of astral magic descends with powerful low impact, roaring cosmic energy, crystalline violet crack and broad golden starburst, controlled dramatic decay. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |
| AK_SFX_BM08_afterglow_v01.wav | Recover | 1.20s | one-shot | Cosmic shockwave disperses, deep resonance quickly recedes into gentle amethyst and golden star shimmer, fades cleanly to silence. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |

# Warrior

## WR01 — Royal Cleave

| File WAV | Trigger Unity | Duration | Mode | Prompt ElevenLabs (copy nguyên văn) |
|---|---|---:|---|---|
| AK_SFX_WR01_charge_v01.wav | CastStart | 0.50s | one-shot | Leather grip tightens, armor shifts, restrained rising metallic energy. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |
| AK_SFX_WR01_swing_v01.wav | CastRelease | 0.50s | one-shot | Fast knight sword sweep, crisp steel hiss and elegant golden air rush. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |
| AK_SFX_WR01_hit_v01.wav | Hit | 0.60s | one-shot | Heavy clean sword impact, brief metallic strike and compact magical thump. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |
| AK_SFX_WR01_fade_v01.wav | Recover | 0.60s | one-shot | Fading sword resonance, soft golden spark shimmer. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |

## WR02 — Twin Fang

| File WAV | Trigger Unity | Duration | Mode | Prompt ElevenLabs (copy nguyên văn) |
|---|---|---:|---|---|
| AK_SFX_WR02_ready_v01.wav | CastStart | 0.50s | one-shot | Armor settles into low stance, sword drawn back, short tense steel ring. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |
| AK_SFX_WR02_slash_a_v01.wav | FirstHit | 0.50s | one-shot | Quick rising diagonal steel slash, warm sharp whoosh and compact impact. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |
| AK_SFX_WR02_slash_b_v01.wav | SecondHit | 0.50s | one-shot | Fast reverse sword cut, brighter cutting hiss and heavier precise impact. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |
| AK_SFX_WR02_fade_v01.wav | Recover | 0.65s | one-shot | Crossed sword trails dissipate with subtle metallic shimmer and dust. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |

## WR03 — Lion Charge

| File WAV | Trigger Unity | Duration | Mode | Prompt ElevenLabs (copy nguyên văn) |
|---|---|---:|---|---|
| AK_SFX_WR03_ready_v01.wav | CastStart | 0.50s | one-shot | Heavy boot braces stone, armor creak, rising short heroic tension. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |
| AK_SFX_WR03_rush_v01.wav | DashStart | 0.65s | one-shot | Fast armored sprint rush, two forceful footfalls and rushing wind. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |
| AK_SFX_WR03_impact_v01.wav | DashHit | 0.65s | one-shot | Solid sword and body momentum impact, compact low thud, bright steel clash. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |
| AK_SFX_WR03_brake_v01.wav | DashEnd | 0.50s | one-shot | Armored boots skid across stone, grit and tiny fading sparks. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |

## WR04 — Royal Riposte

| File WAV | Trigger Unity | Duration | Mode | Prompt ElevenLabs (copy nguyên văn) |
|---|---|---:|---|---|
| AK_SFX_WR04_guard_v01.wav | GuardStart | 0.50s | one-shot | Short metallic sword raise, armor movement, tense bright steel ring. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |
| AK_SFX_WR04_parry_v01.wav | GuardSuccess | 0.50s | one-shot | Loud precise steel parry clang, sharp bright spark and tight resonance. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |
| AK_SFX_WR04_counter_v01.wav | CounterHit | 0.65s | one-shot | Fast decisive sword riposte, slicing air and solid compact hit. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |
| AK_SFX_WR04_recover_v01.wav | Recover | 0.50s | one-shot | Subtle armor settle and short steel resonance fading. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |

## WR05 — Whirlwind Slash

| File WAV | Trigger Unity | Duration | Mode | Prompt ElevenLabs (copy nguyên văn) |
|---|---|---:|---|---|
| AK_SFX_WR05_windup_v01.wav | CastStart | 0.50s | one-shot | Armor shifts, heavy blade winds back with a brief rising steel whoosh. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |
| AK_SFX_WR05_spin_v01.wav | SpinActive | 1.20s | loop | Seamless repeating fast sword whirls, rhythmic airy steel swishes, no music. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |
| AK_SFX_WR05_each_hit_v01.wav | EachSpinHit | 0.50s | one-shot | Short bright metallic slash impact with compact thud and golden spark. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |
| AK_SFX_WR05_stop_v01.wav | SpinEnd | 0.65s | one-shot | Spinning blade decelerates, air rush diminishes, boots settle. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |

## WR06 — Lion'S Roar

| File WAV | Trigger Unity | Duration | Mode | Prompt ElevenLabs (copy nguyên văn) |
|---|---|---:|---|---|
| AK_SFX_WR06_charge_v01.wav | CastStart | 0.65s | one-shot | Regal martial energy gathers, low rising breathy resonance and subtle armor ring. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |
| AK_SFX_WR06_roar_v01.wav | BuffStart | 0.80s | one-shot | Short stylized powerful lion roar, warm heroic magical bass, no spoken words. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |
| AK_SFX_WR06_buff_v01.wav | EachAllyBuff | 0.65s | one-shot | Bright golden blessing pulse with a tiny heroic chime and warm resonance. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |
| AK_SFX_WR06_aura_v01.wav | BuffActive | 2.00s | loop | Seamless faint warm heroic energy shimmer, subtle steady golden hum, no melody. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |

## WR07 — Crown Splitter

| File WAV | Trigger Unity | Duration | Mode | Prompt ElevenLabs (copy nguyên văn) |
|---|---|---:|---|---|
| AK_SFX_WR07_raise_v01.wav | CastStart | 0.70s | one-shot | Heavy sword rises, deep restrained metallic resonance and gathering low tension. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |
| AK_SFX_WR07_slam_v01.wav | Hit | 0.70s | one-shot | Forceful sword slams stone, hard steel clang and deep compact ground impact. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |
| AK_SFX_WR07_fissure_v01.wav | ShockwaveTravel | 0.80s | one-shot | Fast forward rumble of stone cracking, bright golden energy surge and small debris. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |
| AK_SFX_WR07_settle_v01.wav | Recover | 0.85s | one-shot | Small rock chips settle on stone, fading low resonance and dust hiss. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |

## WR08 — Inferno Crash

| File WAV | Trigger Unity | Duration | Mode | Prompt ElevenLabs (copy nguyên văn) |
|---|---|---:|---|---|
| AK_SFX_WR08_leap_v01.wav | LeapStart | 0.70s | one-shot | Armored leap whoosh with tapering fiery sword trail, short ember crackle. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |
| AK_SFX_WR08_landing_v01.wav | LandingHit | 0.85s | one-shot | Heavy blazing sword lands on stone, deep punchy impact, hot fire burst and sparks. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |
| AK_SFX_WR08_slash_v01.wav | SweepHit | 0.65s | one-shot | Wide flaming sword crescent whoosh, fiery hiss and bright steel cutting edge. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |
| AK_SFX_WR08_ring_v01.wav | FinisherHit | 1.10s | one-shot | Royal fire ring expands, mighty warm flame roar and deep shockwave, ember crackle fades. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |

## Hướng dẫn giao cho AI triển khai

Đính kèm concept board gốc của từng skill với mục tương ứng ở file này. Yêu cầu AI:

> Read the skill concept board and use the matching SFX table as the source of truth. Generate each listed sound effect individually in ElevenLabs Sound Effects using the English prompt and the specified duration and looping setting. Export 48 kHz WAV with the given filenames. Produce 3–4 variations for frequent repeated hits, projectiles and impacts, but do not generate background music or dialogue. Validate clean start/end and seamless loops. Bind each cue to the indicated Unity animation/gameplay trigger; do not play combat hit sounds on misses. Keep all near-field game SFX spatially coherent, with restrained volume. Return a list of files, durations, looping flags and trigger mapping for review.

## Kiểm tra khi duyệt audio

- Nghe riêng và nghe kèm concept animation: 1) phase rõ, 2) impact khớp frame, 3) bản sắc class, 4) không có tiếng nền/lời, 5) không clipping, 6) loop không giật, 7) các skill cùng class phân biệt được khi combat đông.
- Các thông số sound được đề xuất theo concept, cần chỉnh sau khi có thời gian animation chính thức. Không coi bản minh họa waveform là file âm thanh thật.
