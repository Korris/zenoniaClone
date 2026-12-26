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

## Hướng dẫn giao cho AI triển khai

Đính kèm concept board gốc của từng skill với mục tương ứng ở file này. Yêu cầu AI:

> Read the skill concept board and use the matching SFX table as the source of truth. Generate each listed sound effect individually in ElevenLabs Sound Effects using the English prompt and the specified duration and looping setting. Export 48 kHz WAV with the given filenames. Produce 3–4 variations for frequent repeated hits, projectiles and impacts, but do not generate background music or dialogue. Validate clean start/end and seamless loops. Bind each cue to the indicated Unity animation/gameplay trigger; do not play combat hit sounds on misses. Keep all near-field game SFX spatially coherent, with restrained volume. Return a list of files, durations, looping flags and trigger mapping for review.

## Kiểm tra khi duyệt audio

- Nghe riêng và nghe kèm concept animation: 1) phase rõ, 2) impact khớp frame, 3) bản sắc class, 4) không có tiếng nền/lời, 5) không clipping, 6) loop không giật, 7) các skill cùng class phân biệt được khi combat đông.
- Các thông số sound được đề xuất theo concept, cần chỉnh sau khi có thời gian animation chính thức. Không coi bản minh họa waveform là file âm thanh thật.
