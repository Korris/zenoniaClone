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
