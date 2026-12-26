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

## Hướng dẫn giao cho AI triển khai

Đính kèm concept board gốc của từng skill với mục tương ứng ở file này. Yêu cầu AI:

> Read the skill concept board and use the matching SFX table as the source of truth. Generate each listed sound effect individually in ElevenLabs Sound Effects using the English prompt and the specified duration and looping setting. Export 48 kHz WAV with the given filenames. Produce 3–4 variations for frequent repeated hits, projectiles and impacts, but do not generate background music or dialogue. Validate clean start/end and seamless loops. Bind each cue to the indicated Unity animation/gameplay trigger; do not play combat hit sounds on misses. Keep all near-field game SFX spatially coherent, with restrained volume. Return a list of files, durations, looping flags and trigger mapping for review.

## Kiểm tra khi duyệt audio

- Nghe riêng và nghe kèm concept animation: 1) phase rõ, 2) impact khớp frame, 3) bản sắc class, 4) không có tiếng nền/lời, 5) không clipping, 6) loop không giật, 7) các skill cùng class phân biệt được khi combat đông.
- Các thông số sound được đề xuất theo concept, cần chỉnh sau khi có thời gian animation chính thức. Không coi bản minh họa waveform là file âm thanh thật.
