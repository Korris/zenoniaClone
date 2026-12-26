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
