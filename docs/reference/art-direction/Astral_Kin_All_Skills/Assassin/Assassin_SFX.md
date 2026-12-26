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

## Hướng dẫn giao cho AI triển khai

Đính kèm concept board gốc của từng skill với mục tương ứng ở file này. Yêu cầu AI:

> Read the skill concept board and use the matching SFX table as the source of truth. Generate each listed sound effect individually in ElevenLabs Sound Effects using the English prompt and the specified duration and looping setting. Export 48 kHz WAV with the given filenames. Produce 3–4 variations for frequent repeated hits, projectiles and impacts, but do not generate background music or dialogue. Validate clean start/end and seamless loops. Bind each cue to the indicated Unity animation/gameplay trigger; do not play combat hit sounds on misses. Keep all near-field game SFX spatially coherent, with restrained volume. Return a list of files, durations, looping flags and trigger mapping for review.

## Kiểm tra khi duyệt audio

- Nghe riêng và nghe kèm concept animation: 1) phase rõ, 2) impact khớp frame, 3) bản sắc class, 4) không có tiếng nền/lời, 5) không clipping, 6) loop không giật, 7) các skill cùng class phân biệt được khi combat đông.
- Các thông số sound được đề xuất theo concept, cần chỉnh sau khi có thời gian animation chính thức. Không coi bản minh họa waveform là file âm thanh thật.
