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

## Hướng dẫn giao cho AI triển khai

Đính kèm concept board gốc của từng skill với mục tương ứng ở file này. Yêu cầu AI:

> Read the skill concept board and use the matching SFX table as the source of truth. Generate each listed sound effect individually in ElevenLabs Sound Effects using the English prompt and the specified duration and looping setting. Export 48 kHz WAV with the given filenames. Produce 3–4 variations for frequent repeated hits, projectiles and impacts, but do not generate background music or dialogue. Validate clean start/end and seamless loops. Bind each cue to the indicated Unity animation/gameplay trigger; do not play combat hit sounds on misses. Keep all near-field game SFX spatially coherent, with restrained volume. Return a list of files, durations, looping flags and trigger mapping for review.

## Kiểm tra khi duyệt audio

- Nghe riêng và nghe kèm concept animation: 1) phase rõ, 2) impact khớp frame, 3) bản sắc class, 4) không có tiếng nền/lời, 5) không clipping, 6) loop không giật, 7) các skill cùng class phân biệt được khi combat đông.
- Các thông số sound được đề xuất theo concept, cần chỉnh sau khi có thời gian animation chính thức. Không coi bản minh họa waveform là file âm thanh thật.
