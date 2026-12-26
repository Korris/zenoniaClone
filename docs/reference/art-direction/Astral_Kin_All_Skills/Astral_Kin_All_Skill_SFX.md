# Astral Kin — Skill Audio / SFX Design V1.5

**Phạm vi:** 48 skill đã thiết kế (Mechanic Thỏ, Battlemage Mèo, Warrior Sư tử, Assassin Sói, Cleric Hươu & Archer Cáo). Đây là bộ prompt tiếng Anh có thể copy từng dòng vào ElevenLabs Sound Effects, kèm trigger Unity và duration gợi ý. Không chứa file audio đã tạo.

## Quy tắc sản xuất

- Tạo từng cue riêng; không gộp mọi pha thành một clip. Với các cue lặp nhiều lần, tạo 3–4 variation và dùng một cue cho mỗi lần hit.
- ElevenLabs Playground → Sound Effects → nhập prompt → đặt Duration theo bảng, chọn Looping chỉ với cue loop. Bắt đầu ở Prompt Influence mặc định 30%; thử tăng nếu âm lệch ý. Mỗi prompt trong bảng đã bao gồm yêu cầu không nhạc/giọng/ambient.
- Xuất WAV 48 kHz. Dùng tên file đề xuất, giữ mono nếu là âm thanh spatial tại actor/projectile; kiểm audition, trim silence và normalize nhất quán trước import. Loop phải test seam, không bị click. Các cue kéo dài có thể fade-out trong Unity.
- Các duration dưới đây là chiều dài clip đề xuất, **không phải timestamp animation**. Trigger theo Animation Event hoặc gameplay event tương ứng; một clip hit không nên xảy ra khi đòn miss. VFX và combat logic dùng chung sự kiện.
- Bản sắc: Mechanic = kim loại đồng, gear/ratchet, năng lượng cyan; Battlemage = pha lê amethyst, sắc thái tinh tú, hơi ma thuật và chuông tinh tế; Warrior = tiếng kiếm thép, va chạm giáp, bước chân nặng, hào quang vàng và lửa cho Inferno Crash; Assassin = lưỡi đao bạc sắc gọn, vải/da nhẹ, tiếng vút bóng tối và xung nguyệt đỏ tím. Cleric = tiếng chuông pha lê dịu, ánh sáng thiêng vàng ấm, sen thanh khiết, linh khí hươu và sinh mệnh mint; bảo vệ, hồi phục và thanh tẩy nhẹ nhàng phân biệt với đòn thánh quang mạnh. Archer dùng tiếng bật dây cung, lông vũ, gió và tiếng linh cáo. Không dùng ambience/melody nền trong SFX.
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

# Assassin

## AS01 — FANG FLURRY

| File WAV | Trigger Unity | Duration | Mode | Prompt ElevenLabs (copy nguyên văn) |
|---|---|---:|---|---|
| AK_SFX_AS01_ready_v01.wav | CastStart | 0.50s | one-shot | Soft leather armor shift and two tiny metallic dagger clicks, tight stealthy preparation. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |
| AK_SFX_AS01_first_slash_v01.wav | FirstHit | 0.50s | one-shot | Fast light dagger slash through air, crisp silver edge and compact magical hit. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |
| AK_SFX_AS01_flurry_v01.wav | EachFollowupHit | 0.50s | one-shot | Short razor-like fantasy dagger whoosh with a precise bright impact, distinct and repeatable. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |
| AK_SFX_AS01_fade_v01.wav | Recover | 0.60s | one-shot | Soft fabric settle and fading quiet metallic shimmer, subtle shadow dust. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |

## AS02 — PHANTOM STRIKE

| File WAV | Trigger Unity | Duration | Mode | Prompt ElevenLabs (copy nguyên văn) |
|---|---|---:|---|---|
| AK_SFX_AS02_lock_v01.wav | CastStart | 0.50s | one-shot | Short shadow sigil clicks into place with a low muted arcane tick. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |
| AK_SFX_AS02_vanish_v01.wav | BlinkOut | 0.50s | one-shot | Compact inward shadow whoosh, black velvet-like airy texture, vanishing quickly. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |
| AK_SFX_AS02_appear_v01.wav | BlinkIn | 0.50s | one-shot | Tight soft magical reappearance pop with violet shimmer and faint air rush. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |
| AK_SFX_AS02_hit_v01.wav | Hit | 0.60s | one-shot | Decisive twin dagger cross strike, sharp steel hiss and compact deep shadow impact. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |

## AS03 — VENOM FANG

| File WAV | Trigger Unity | Duration | Mode | Prompt ElevenLabs (copy nguyên văn) |
|---|---|---:|---|---|
| AK_SFX_AS03_imbue_v01.wav | CastStart | 0.60s | one-shot | Fantasy jade shadow mist curls around twin blades, fine soft hiss and quiet magical chime. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |
| AK_SFX_AS03_slash_v01.wav | Hit | 0.50s | one-shot | Fast light dagger sweep with green magical hiss and concise crystalline impact. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |
| AK_SFX_AS03_poison_tick_v01.wav | EachPoisonTick | 0.50s | one-shot | Subtle dark jade magical pulse, small muffled bubbling chime, restrained level for repeated ticks. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |
| AK_SFX_AS03_expire_v01.wav | DebuffEnd | 0.60s | one-shot | Soft jade magical mist dissipates in a short airy shimmer. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |

## AS04 — NIGHTBLADE THROW

| File WAV | Trigger Unity | Duration | Mode | Prompt ElevenLabs (copy nguyên văn) |
|---|---|---:|---|---|
| AK_SFX_AS04_conjure_v01.wav | CastStart | 0.50s | one-shot | A small spectral dagger forms with thin metallic violet shimmer and a quick magical tick. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |
| AK_SFX_AS04_throw_v01.wav | CastRelease | 0.50s | one-shot | Quick lightweight fantasy blade projectile whoosh, sharply focused air hiss. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |
| AK_SFX_AS04_impact_v01.wav | ProjectileHit | 0.50s | one-shot | Crisp spectral dagger contact, bright metallic ping and compact shadow pop. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |
| AK_SFX_AS04_return_v01.wav | ProjectileReturn | 0.65s | one-shot | Returning magical blade spins with a soft descending whirr, dissolves near caster. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |

## AS05 — SMOKE VEIL

| File WAV | Trigger Unity | Duration | Mode | Prompt ElevenLabs (copy nguyên văn) |
|---|---|---:|---|---|
| AK_SFX_AS05_cast_v01.wav | CastStart | 0.50s | one-shot | Low dark magical breath gathers, soft leather shift and muted shadow sigil click. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |
| AK_SFX_AS05_bloom_v01.wav | StealthStart | 0.65s | one-shot | Compact magical smoke puff expands with softly muffled air and violet shadow whisper. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |
| AK_SFX_AS05_veil_v01.wav | StealthActive | 1.50s | loop | Seamless faint magical shadow smoke texture, low soft airy hiss, extremely quiet and steady. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |
| AK_SFX_AS05_reveal_v01.wav | StealthEnd | 0.60s | one-shot | Smoke pulls away with a gentle airy reversal and soft crystalline reveal tick. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |

## AS06 — PREDATOR MARK

| File WAV | Trigger Unity | Duration | Mode | Prompt ElevenLabs (copy nguyên văn) |
|---|---|---:|---|---|
| AK_SFX_AS06_select_v01.wav | CastStart | 0.50s | one-shot | Quiet precise target-lock tick with a restrained low dark magical swell. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |
| AK_SFX_AS06_mark_v01.wav | MarkApply | 0.55s | one-shot | Wolf-fang sigil activates with a crisp muted chime and short burgundy shadow pulse. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |
| AK_SFX_AS06_trigger_v01.wav | MarkConsumed | 0.60s | one-shot | Sharp focused magical mark bursts, precise crystalline crack and controlled low impact. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |
| AK_SFX_AS06_fade_v01.wav | MarkEnd | 0.50s | one-shot | Small dark rune fragments vanish with a faint descending shimmer. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |

## AS07 — SHADOW PACK

| File WAV | Trigger Unity | Duration | Mode | Prompt ElevenLabs (copy nguyên văn) |
|---|---|---:|---|---|
| AK_SFX_AS07_split_v01.wav | CastStart | 0.65s | one-shot | Three magical shadow silhouettes separate, layered soft airy whispers and restrained dark resonance. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |
| AK_SFX_AS07_dash_v01.wav | EachCloneDash | 0.50s | one-shot | Fast phantom rush, narrow airy violet whoosh with a subtle metallic edge. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |
| AK_SFX_AS07_strike_v01.wav | EachCloneHit | 0.50s | one-shot | Compact ghost dagger strike, bright silver hiss and tight shadow impact, repeatable. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |
| AK_SFX_AS07_return_v01.wav | Recover | 0.70s | one-shot | Three phantom afterimages dissolve back into soft shadow particles, gentle fading whoosh. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |

## AS08 — CRIMSON MOON HUNT

| File WAV | Trigger Unity | Duration | Mode | Prompt ElevenLabs (copy nguyên văn) |
|---|---|---:|---|---|
| AK_SFX_AS08_moon_v01.wav | CastStart | 0.90s | one-shot | Deep dark lunar magic gathers, low cinematic swell and a sharp silver ritual chime. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |
| AK_SFX_AS08_dash_v01.wav | EachDash | 0.50s | one-shot | Swift phantom rush across stone, tight dark airy hiss and brief steel glimmer. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |
| AK_SFX_AS08_slash_v01.wav | EachHit | 0.50s | one-shot | Very crisp silver-shadow double dagger impact, controlled low punch and short slicing whoosh. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |
| AK_SFX_AS08_finisher_v01.wav | FinisherHit | 1.00s | one-shot | Powerful red moon magical shockwave blooms, deep restrained impact with broad shadow rush, fine silver sparks fade. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |

# Cleric

## CL01 — DAWN RAY

| File WAV | Trigger Unity | Duration | Mode | Prompt ElevenLabs (copy nguyên văn) |
|---|---|---:|---|---|
| AK_SFX_CL01_charge_v01.wav | CastStart | 0.55s | one-shot | Gentle rising warm sacred crystal resonance and tiny golden lotus chimes. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |
| AK_SFX_CL01_release_v01.wav | CastRelease | 0.50s | one-shot | Quick focused radiant light bolt, bright airy whoosh with a delicate golden shimmer. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |
| AK_SFX_CL01_impact_v01.wav | Hit | 0.55s | one-shot | Compact holy magical impact, clean bright chime and restrained light pulse. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |
| AK_SFX_CL01_fade_v01.wav | Recover | 0.65s | one-shot | Fading warm luminous shimmer and scattered delicate crystalline bells. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |

## CL02 — LOTUS MEND

| File WAV | Trigger Unity | Duration | Mode | Prompt ElevenLabs (copy nguyên văn) |
|---|---|---:|---|---|
| AK_SFX_CL02_summon_v01.wav | CastStart | 0.60s | one-shot | Soft warm lotus magic gathers with gentle crystal chimes and airy resonance. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |
| AK_SFX_CL02_target_v01.wav | HealTarget | 0.50s | one-shot | Delicate healing target chime, precise soft golden pulse. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |
| AK_SFX_CL02_mend_v01.wav | HealApply | 0.70s | one-shot | A soothing luminous lotus blooms, soft rising glass bells and warm rounded healing sound. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |
| AK_SFX_CL02_fade_v01.wav | Recover | 0.75s | one-shot | Gentle petals drift away with a delicate descending mint shimmer. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |

## CL03 — VERDANT SANCTUARY

| File WAV | Trigger Unity | Duration | Mode | Prompt ElevenLabs (copy nguyên văn) |
|---|---|---:|---|---|
| AK_SFX_CL03_place_v01.wav | FieldCast | 0.65s | one-shot | Warm sacred ground sigil opens, delicate wooden airy shimmer and golden chime. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |
| AK_SFX_CL03_bloom_v01.wav | FieldStart | 0.80s | one-shot | Magical lotus field blooms with rising soft mint energy and layered tiny crystal bells. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |
| AK_SFX_CL03_field_v01.wav | FieldActive | 2.00s | loop | Seamless quiet restorative field, gentle mint magical hum, faint airy leaves and soft shimmer, steady non-musical. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |
| AK_SFX_CL03_close_v01.wav | FieldEnd | 0.75s | one-shot | Lotus petals gently close, warm crystalline resonance recedes into silence. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |

## CL04 — DIVINE AEGIS

| File WAV | Trigger Unity | Duration | Mode | Prompt ElevenLabs (copy nguyên văn) |
|---|---|---:|---|---|
| AK_SFX_CL04_pray_v01.wav | CastStart | 0.60s | one-shot | Warm protective sacred resonance rises with a gentle golden bell. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |
| AK_SFX_CL04_shield_v01.wav | ShieldApply | 0.65s | one-shot | Transparent divine barrier forms with soft luminous swell and precise glass-like locking tone. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |
| AK_SFX_CL04_block_v01.wav | OnShieldHit | 0.50s | one-shot | Projectile hits holy barrier, compact resilient crystalline ping with damped low thump, no shattering. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |
| AK_SFX_CL04_end_v01.wav | ShieldEnd | 0.70s | one-shot | Divine shield softly dissolves into golden particles, descending delicate shimmer. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |

## CL05 — PURIFYING BLOOM

| File WAV | Trigger Unity | Duration | Mode | Prompt ElevenLabs (copy nguyên văn) |
|---|---|---:|---|---|
| AK_SFX_CL05_gather_v01.wav | CastStart | 0.60s | one-shot | Pure white sacred light gathers in a lotus staff, soft clear rising glass chime. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |
| AK_SFX_CL05_wave_v01.wav | CastRelease | 0.60s | one-shot | Clean expanding airy lotus wave with warm bright crystalline resonance. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |
| AK_SFX_CL05_cleanse_v01.wav | EachCleanse | 0.50s | one-shot | Tiny dark rune breaks and clears, crisp delicate crystalline crack followed by pristine chime. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |
| AK_SFX_CL05_fade_v01.wav | Recover | 0.65s | one-shot | Soft white petals and sparkling light dissolve with a quiet clean ending. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |

## CL06 — SPIRIT BOND

| File WAV | Trigger Unity | Duration | Mode | Prompt ElevenLabs (copy nguyên văn) |
|---|---|---:|---|---|
| AK_SFX_CL06_spirit_v01.wav | CastStart | 0.65s | one-shot | Small gentle deer spirit materializes, airy warm magical swell and a delicate bell. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |
| AK_SFX_CL06_link_v01.wav | BondStart | 0.60s | one-shot | Two sacred energy points connect, fine luminous string-like magical shimmer without music. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |
| AK_SFX_CL06_bond_v01.wav | BondActive | 2.00s | loop | Seamless low gentle sacred bond hum with subtle flowing resonance, steady and restrained. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |
| AK_SFX_CL06_end_v01.wav | BondEnd | 0.65s | one-shot | Thin magical light thread quietly dissolves with soft fading golden sparkle. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |

## CL07 — RADIANT JUDGMENT

| File WAV | Trigger Unity | Duration | Mode | Prompt ElevenLabs (copy nguyên văn) |
|---|---|---:|---|---|
| AK_SFX_CL07_mark_v01.wav | CastStart | 0.65s | one-shot | Sacred lotus target sigil opens with warm resonant chime and focused magical swell. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |
| AK_SFX_CL07_open_v01.wav | LightGather | 0.85s | one-shot | Luminous holy flower opens above ground, powerful rising white-gold airy energy. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |
| AK_SFX_CL07_impact_v01.wav | Hit | 0.85s | one-shot | Focused divine light pillar strikes, compact deep magical impact and brilliant crystalline burst. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |
| AK_SFX_CL07_fade_v01.wav | Recover | 0.80s | one-shot | Holy light recedes, warm golden petals and fine chimes fade cleanly. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |

## CL08 — SACRED REBIRTH

| File WAV | Trigger Unity | Duration | Mode | Prompt ElevenLabs (copy nguyên văn) |
|---|---|---:|---|---|
| AK_SFX_CL08_rite_v01.wav | CastStart | 0.90s | one-shot | Large sacred lotus rite begins, deep gentle golden warmth and rising delicate celestial bells. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |
| AK_SFX_CL08_deer_v01.wav | SpiritForm | 1.10s | one-shot | Majestic luminous deer spirit materializes, airy expanding radiant swell and soft resonant crystalline tone. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |
| AK_SFX_CL08_rebirth_v01.wav | ReviveApply | 1.00s | one-shot | Powerful tender revival burst, uplifting bright white-gold magical bloom and clear gentle bell, no melody. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |
| AK_SFX_CL08_blessing_v01.wav | HealApply | 1.20s | one-shot | Wide restorative blessing washes outward, warm soft mint shimmer and delicate falling golden lotus chimes. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |

# Archer

Mỗi kỹ năng có bốn cue. Thời lượng là độ dài clip. Dùng sự kiện trong game để đồng bộ với hình. AR02 phát EachHit trên mỗi đích trúng. AR05 chỉ phát TrapTriggered khi có quái bước vào. AR06 chỉ phát các lần nảy thực sự xảy ra. AR07 phát EachWave một lần mỗi đợt, tổng cộng ba lần khi thi triển trọn vẹn.

## AR01 — SWIFT SHOT · Tên chớp

MP 10 · Hồi chiêu 3s · Tầm 6m · 145% sát thương

1. Lắp tên — Rút một mũi tên.
2. Kéo dây — Ngắm một mục tiêu.
3. Bắn nhanh — Vệt gió lướt thẳng.
4. Trúng đích — Tia ngọc lóe lên.

| File WAV | Trigger Unity | Duration | Mode | Prompt ElevenLabs (copy nguyên văn) |
|---|---|---:|---|---|
| AK_SFX_AR01_nock_v01.wav | Nock | 0.50s | one-shot | One feathered arrow clicks softly onto a wooden bowstring. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |
| AK_SFX_AR01_draw_v01.wav | Draw | 0.50s | one-shot | Quick taut string pull with a dry wooden flex. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |
| AK_SFX_AR01_release_v01.wav | Release | 0.50s | one-shot | Snappy bow twang with a narrow gust of air. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |
| AK_SFX_AR01_hit_v01.wav | Hit | 0.50s | one-shot | Small sharp arrow hit with a bright glass tick. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |

## AR02 — FAN VOLLEY · Tên tỏa quạt

MP 18 · Hồi chiêu 6s · Tầm 5m · Góc 60° · 90% mỗi tên

1. Dàn tên — Xếp ba mũi lên dây.
2. Lấy góc — Mở vùng ngắm hình quạt.
3. Đồng loạt — Bắn ba hướng cùng lúc.
4. Trúng đích — Ba vệt gió cùng tan.

| File WAV | Trigger Unity | Duration | Mode | Prompt ElevenLabs (copy nguyên văn) |
|---|---|---:|---|---|
| AK_SFX_AR02_nock_v01.wav | Nock | 0.55s | one-shot | Three tiny shaft clicks in rapid succession. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |
| AK_SFX_AR02_draw_v01.wav | Draw | 0.60s | one-shot | Layered bow tension with fluttering feathers. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |
| AK_SFX_AR02_fan_v01.wav | Release | 0.65s | one-shot | One string snap splits into three spreading air whistles. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |
| AK_SFX_AR02_hit_v01.wav | EachHit | 0.50s | one-shot | Light dry arrow tap with a tiny leaf flick. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |

## AR03 — GALE PIERCE · Xuyên phong

MP 22 · Hồi chiêu 8s · Tầm 8m · 210% mỗi mục tiêu

1. Trụ chân — Hạ trọng tâm.
2. Tụ gió — Gió xoắn quanh đầu tên.
3. Xuyên phá — Một tên xuyên hàng quái.
4. Tan gió — Vệt xoắn mờ dần.

| File WAV | Trigger Unity | Duration | Mode | Prompt ElevenLabs (copy nguyên văn) |
|---|---|---:|---|---|
| AK_SFX_AR03_brace_v01.wav | Draw | 0.50s | one-shot | Leather grip tightens and a deep bow limb creaks. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |
| AK_SFX_AR03_charge_v01.wav | Charge | 0.80s | one-shot | Wind coils tightly into a rising compressed whistle. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |
| AK_SFX_AR03_pierce_v01.wav | Release | 0.75s | one-shot | Heavy string crack launches a drilling rush of air. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |
| AK_SFX_AR03_tail_v01.wav | TrailEnd | 0.60s | one-shot | Spiral wind trail unravels into a short breathy hiss. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |

## AR04 — FOXSTEP · Lướt bóng cáo

MP 16 · Hồi chiêu 7s · Lùi 3m · Phản kích 120%

1. Né đòn — Hạ người khi quái áp sát.
2. Lướt lùi — Bật về sau ba mét.
3. Phản kích — Bắn về phía trước trên không.
4. Tiếp đất — Hạ chân, giữ khoảng cách.

| File WAV | Trigger Unity | Duration | Mode | Prompt ElevenLabs (copy nguyên văn) |
|---|---|---:|---|---|
| AK_SFX_AR04_duck_v01.wav | DodgeStart | 0.50s | one-shot | Fast leather crouch and light boot scuff. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |
| AK_SFX_AR04_dash_v01.wav | DashStart | 0.55s | one-shot | Backward gust with a soft fluffy tail swish. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |
| AK_SFX_AR04_shot_v01.wav | AirRelease | 0.50s | one-shot | Bright bowstring snap above a passing air rush. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |
| AK_SFX_AR04_land_v01.wav | Land | 0.50s | one-shot | Two light boots settle on stone with soft cloth. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |

## AR05 — BRIAR SNARE · Bẫy gai

MP 20 · Hồi chiêu 12s · Bán kính 1,5m · Trói 2s

1. Gài bẫy — Bắn tên hạt xuống đất.
2. Ẩn mình — Dấu lá chờ quái bước vào.
3. Kích hoạt — Dây gai quấn chân quái.
4. Giải trói — Dây leo rụng thành lá.

| File WAV | Trigger Unity | Duration | Mode | Prompt ElevenLabs (copy nguyên văn) |
|---|---|---:|---|---|
| AK_SFX_AR05_plant_v01.wav | TrapPlace | 0.55s | one-shot | Seed arrow bites soil with a hollow wooden thunk. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |
| AK_SFX_AR05_arm_v01.wav | TrapArmed | 0.50s | one-shot | Tiny seed husk clicks open with a leaf rustle. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |
| AK_SFX_AR05_bind_v01.wav | TrapTriggered | 0.70s | one-shot | Thorny vines whip upward and cinch with a woody snap. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |
| AK_SFX_AR05_shed_v01.wav | RootEnd | 0.60s | one-shot | Thin twigs loosen and leaves scatter softly. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |

## AR06 — ECHO ARROW · Tên bật nảy

MP 24 · Hồi chiêu 10s · 2 lần nảy · 115% mỗi đích

1. Khóa đích — Chọn quái đầu tiên.
2. Chạm đích — Tên đổi hướng lần một.
3. Bật nảy — Từ quái thứ hai sang thứ ba.
4. Kết thúc — Vệt sáng gãy khúc tan đi.

| File WAV | Trigger Unity | Duration | Mode | Prompt ElevenLabs (copy nguyên văn) |
|---|---|---:|---|---|
| AK_SFX_AR06_lock_v01.wav | LockOn | 0.50s | one-shot | A precise wood click with a faint bright glint. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |
| AK_SFX_AR06_first_v01.wav | FirstHit | 0.50s | one-shot | Arrow strikes with a short springy ping. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |
| AK_SFX_AR06_bounce_v01.wav | SecondHit | 0.50s | one-shot | Higher angled ricochet with a quick sideways whistle. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |
| AK_SFX_AR06_last_v01.wav | ThirdHit | 0.60s | one-shot | Final firm arrow impact with a falling crystal tail. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |

## AR07 — EMERALD RAIN · Mưa tên lục bảo

MP 32 · Hồi chiêu 16s · Bán kính 3m · 3 đợt × 85%

1. Đánh dấu — Khoanh vùng dưới đàn quái.
2. Bắn cao — Hướng cung lên trời.
3. Mưa tên — Tên rơi thành ba đợt.
4. Kết thúc — Vòng ngắm và lông vũ tan.

| File WAV | Trigger Unity | Duration | Mode | Prompt ElevenLabs (copy nguyên văn) |
|---|---|---:|---|---|
| AK_SFX_AR07_mark_v01.wav | AreaMark | 0.50s | one-shot | A leaf seal opens with a soft airy pulse. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |
| AK_SFX_AR07_launch_v01.wav | Release | 0.65s | one-shot | Upward bow snap and fast climbing arrow whistle. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |
| AK_SFX_AR07_rain_v01.wav | EachWave | 0.80s | one-shot | One tight shower of falling arrows and staggered ground taps. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |
| AK_SFX_AR07_fade_v01.wav | AreaEnd | 0.70s | one-shot | Feathers drift through a fading soft breeze. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |

## AR08 — NINE-TAIL HUNT · Cửu Vĩ Truy Săn

MP 55 · Hồi chiêu 45s · Bán kính khóa mục tiêu 7m · 9 × 65% + 250% = 835% nếu trúng cùng một mục tiêu.

1. Bật nhảy — Archer bật lên, chín đuôi sáng xòe sau lưng.
2. Khóa mục tiêu — Chín đuôi hóa thành chín mũi tên linh hồn, khóa địch xung quanh. Nếu chỉ có một boss trong vùng, cả chín mũi tên cùng khóa boss.
3. Truy kích — Tên uốn cong từ nhiều hướng và đuổi theo từng địch. Phát SeekVolley một lần cho cả loạt.
4. Hồ ly giáng thế — Linh cáo vồ từ trên xuống. Phát PounceImpact đúng lúc chân chạm đất và lửa hồ ly bùng lên.

| File WAV | Trigger Unity | Duration | Mode | Prompt ElevenLabs (copy nguyên văn) |
|---|---|---:|---|---|
| AK_SFX_AR08_leap_v01.wav | LeapStart | 0.60s | one-shot | Light leap with a rising fan of silky tail swishes. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |
| AK_SFX_AR08_lock_v01.wav | TargetLock | 0.80s | one-shot | Nine tiny crystal ticks gather into one bright lock chime. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |
| AK_SFX_AR08_seek_v01.wav | SeekVolley | 1.10s | one-shot | Layered arrow whistles curl and weave through the air. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |
| AK_SFX_AR08_pounce_v01.wav | PounceImpact | 1.20s | one-shot | A spectral fox cry, deep paw impact and a burst of crackling foxfire. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |

## Hướng dẫn giao cho AI triển khai

Đính kèm concept board gốc của từng skill với mục tương ứng ở file này. Yêu cầu AI:

> Read the skill concept board and use the matching SFX table as the source of truth. Generate each listed sound effect individually in ElevenLabs Sound Effects using the English prompt and the specified duration and looping setting. Export 48 kHz WAV with the given filenames. Produce 3–4 variations for frequent repeated hits, projectiles and impacts, but do not generate background music or dialogue. Validate clean start/end and seamless loops. Bind each cue to the indicated Unity animation/gameplay trigger; do not play combat hit sounds on misses. Keep all near-field game SFX spatially coherent, with restrained volume. Return a list of files, durations, looping flags and trigger mapping for review.

## Kiểm tra khi duyệt audio

- Nghe riêng và nghe kèm concept animation: 1) phase rõ, 2) impact khớp frame, 3) bản sắc class, 4) không có tiếng nền/lời, 5) không clipping, 6) loop không giật, 7) các skill cùng class phân biệt được khi combat đông.
- Các thông số sound được đề xuất theo concept, cần chỉnh sau khi có thời gian animation chính thức. Không coi bản minh họa waveform là file âm thanh thật.


---

# Astral Kin • Các phương án bổ sung

Các prompt tiếng Anh dưới đây được soạn thêm theo hình. Mã ALT dùng để phân biệt với bản V1.5. Thời lượng tính bằng giây. Mỗi dòng tạo một hiệu ứng riêng.

## Mechanic • Overclock Field

| Trigger | Duration | Mode | Prompt ElevenLabs |
|---|---|---|---|
| Deploy | 0.55s | one-shot | Brass winged drone pops open with a spring click and a tiny propeller whirr. Isolated fantasy RPG SFX. No music, voice or ambience. |
| Activate | 0.65s | one-shot | Three rising electric relay clicks fan out into a bright cyan energy pulse. Isolated fantasy RPG SFX. No music, voice or ambience. |
| BoostLoop | 2s | loop | Seamless steady loop of gently accelerating paired brass gears and a subtle electric buzz, even volume. Isolated fantasy RPG SFX. No music, voice or ambience. |
| Recall | 0.55s | one-shot | Tiny rotor powers down and two folding metal wings lock with a soft click. Isolated fantasy RPG SFX. No music, voice or ambience. |

## Mechanic • Fortune Machine

| Trigger | Duration | Mode | Prompt ElevenLabs |
|---|---|---|---|
| Deploy | 0.5s | one-shot | Chunky brass arcade machine unfolds with a heavy spring clunk. Isolated fantasy RPG SFX. No music, voice or ambience. |
| SpinLoop | 1s | loop | Seamless loop of three spinning mechanical reels ticking rapidly out of phase. Isolated fantasy RPG SFX. No music, voice or ambience. |
| Result | 0.8s | one-shot | Three reel stops followed by a bright compact brass bell ping. Isolated fantasy RPG SFX. No music, voice or ambience. |
| Fire | 0.9s | one-shot | Compressed electric cannon releases a dense blue energy bolt with a sharp metallic recoil. Isolated fantasy RPG SFX. No music, voice or ambience. |

## Warrior • Twin Fang Rift

| Trigger | Duration | Mode | Prompt ElevenLabs |
|---|---|---|---|
| RiftCut | 0.5s | one-shot | Rising sword slash tears a narrow crack in space, faint glass resonance. Isolated fantasy RPG SFX. No music, voice or ambience. |
| CrossCut | 0.5s | one-shot | Fast reverse blade hiss ends with a sharp crystalline split. Isolated fantasy RPG SFX. No music, voice or ambience. |
| Shift | 0.4s | one-shot | Two sheets of strained glass slide apart with a tense low creak. Isolated fantasy RPG SFX. No music, voice or ambience. |
| SnapCut | 0.5s | one-shot | Rift snaps shut with four tightly stacked steel cuts and a short low impact. Isolated fantasy RPG SFX. No music, voice or ambience. |

## Warrior • Ember Shockwave

| Trigger | Duration | Mode | Prompt ElevenLabs |
|---|---|---|---|
| Leap | 0.5s | one-shot | Heavy armored launch with a short hot trail of crackling embers. Isolated fantasy RPG SFX. No music, voice or ambience. |
| Slash | 0.55s | one-shot | Broad steel sweep and a fast curved rush of flame. Isolated fantasy RPG SFX. No music, voice or ambience. |
| Impact | 0.65s | one-shot | Descending sword strikes frozen stone, brittle ice and sparks burst outward. Isolated fantasy RPG SFX. No music, voice or ambience. |
| Shockwave | 1.2s | one-shot | Expanding circular wall of fire rolls outward with a deep pressure wave, fading into steam and fine embers. Isolated fantasy RPG SFX. No music, voice or ambience. |

## Archer • Bản lưu từ V1.4

## AR08 — CELESTIAL VIXEN · Thiên hồ phá trận

MP 55 · Hồi chiêu 45s · Tầm 9m · 420% sát thương

1. Tụ linh — Cung sáng màu hổ phách.
2. Hiện thân — Linh cáo chín đuôi sau lưng.
3. Phá trận — Linh cáo lao xuyên hàng quái.
4. Dư ảnh — Chín đuôi tan thành đốm lửa.

| File WAV | Trigger Unity | Duration | Mode | Prompt ElevenLabs (copy nguyên văn) |
|---|---|---:|---|---|
| AK_SFX_AR08_gather_v01.wav | CastStart | 0.80s | one-shot | Deep bow resonance gathers with a rising wind spiral. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |
| AK_SFX_AR08_fox_v01.wav | SpiritForm | 1.00s | one-shot | Ethereal fox call with nine overlapping silky tail swishes. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |
| AK_SFX_AR08_rush_v01.wav | Release | 0.90s | one-shot | Powerful string thunder and a broad rushing spirit charge. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |
| AK_SFX_AR08_embers_v01.wav | SpiritEnd | 0.90s | one-shot | Soft ember crackles dissolve into an airy sparkling tail. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise. |

