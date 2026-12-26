// Generates game sound effects with ElevenLabs text-to-sound-effects (key: ELEVENLABS_API_KEY, see src/elevenlabs/elevenlabs-client.js).
// Each entry makes two variants (<name>-a, <name>-b; or its own `variants` list) so repeats do not sound robotic; GameSfx.PlayAny picks one at random.
//
//   inferno-crash-ignite / -whoosh / -forge-impact / -flame-cuts / -flare / -finale / -embers   Warrior Inferno Crash V2 beats (InfernoCrashSound.cs)
//   twin-fang-rift-cut / -cross-cut / -shift / -snap-cut   Warrior Twin Fang V3 beats (WarriorTwinFang.cs)
//   divine-aegis-shatter   Cleric Divine Aegis cast end: each of the 3 glass panes breaks with its own crack (ClericAegisGlassShatter.cs)
//   sunshore-gulls, sunshore-gull-flock   Sunshore Beach gull calls (SunshoreBirdCalls.cs)
//   divine-ascension-revive, purification-cleanse   Cleric revive (per revived ally) / cleanse (per cleansed ally)
//   camp-waves / -fire / -wind (loops), camp-pick-<class> (musical stings)   Create Character camp screen (CharacterCampAudio.cs)
//   divine-ascension-phoenix, purification-chain-break   Divine Ascension phoenix spreading its wings (0.88 s) / Purification chain snapping (0.3 s)
//
// Usage (from server-api/):
//   node scripts/generate-sound-effects.mjs divine-aegis-shatter              into its Assets/Resources/Audio/sfx/... folder, skips existing
//   node scripts/generate-sound-effects.mjs divine-aegis-shatter --force      redo
//   node scripts/generate-sound-effects.mjs divine-aegis-shatter --out <dir>  audition elsewhere
import { mkdir, writeFile, access } from 'node:fs/promises';
import { fileURLToPath } from 'node:url';
import path from 'node:path';
import { elevenlabs } from '../src/elevenlabs/elevenlabs-client.js';

const SFX_MODEL = 'eleven_text_to_sound_v3';
const AUDIO = fileURLToPath(new URL('../../Assets/Resources/Audio/sfx/', import.meta.url));

// Astral Kin Battlemage BM01-BM08 (BattlemageSfx.cs): prompts and durations copied verbatim from
// docs/reference/art-direction/Astral_Kin_All_Skills/Battlemage/Battlemage_SFX.md (the shared tail is AK_TAIL). Written as 48 kHz mono WAV
// AK_SFX_<cue>_vNN.wav with the leading silence trimmed (loops untouched); cues repeated in one cast get 3 takes.
//   node scripts/generate-sound-effects.mjs battlemage-ak            all 34 cues (42 files), skips existing
const AK_TAIL = ' Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise.';
const AK_BATTLEMAGE = [
  ['BM01_cast', 0.6, 'Rising amethyst crystal hum with soft tiny star chimes, delicate arcane resonance gathering to a concise peak.'],
  ['BM01_swing', 0.5, 'Fast airy magical crescent whoosh, bright crystalline edge slicing through air, elegant violet energy, crisp directional motion.'],
  ['BM01_impact', 0.6, 'Sharp crystalline magical strike with compact low magical thump and a brief sparkling star impact, clean transient.'],
  ['BM01_fade', 0.8, 'Fading violet shimmer and scattered tiny star bells, smooth descending magical tail resolving into silence.'],
  ['BM02_condense', 0.7, 'Amethyst crystal energy condenses into a focused spear, rising narrow harmonic hum and tiny sparkling crystal ticks.'],
  ['BM02_launch', 0.5, 'Fast piercing astral projectile launching, brilliant short rising whistle and clean magical beam rush, sharp directional transient.'],
  ['BM02_pierce', 0.5, 'Precise piercing crystalline magical impact with quick bell-like crack and compact low thump, reusable for successive targets.', { takes: 3 }],
  ['BM02_trail', 0.65, 'Narrow luminous magical trail dissolves into fine violet star particles with soft fading hiss.'],
  ['BM03_charge', 0.7, 'Cold magical frost gathers around a crystal staff, soft icy wind and rising icy glass shimmer, delicate high frequency texture.'],
  ['BM03_nova', 0.8, 'Wide circular frost nova bursts outward, compact low magical thump, crisp crackling ice and a broad cold air rush.'],
  ['BM03_freeze', 0.55, 'Ice rapidly crystallizes around a magical target, crisp frost crackle and delicate crystalline locking snap.', { takes: 3 }],
  ['BM03_thaw', 0.7, 'Small translucent ice crystals fracture into glittering chips and gentle dissipating cold mist.'],
  ['BM04_mark', 0.65, 'A lunar rune is drawn across stone, quiet mystical violet hum and small golden celestial chimes.'],
  ['BM04_rise', 0.85, 'Four elegant crescent energy pillars rise and link into a lunar cage, widening airy shimmer, bright crystalline locking chime.'],
  ['BM04_hold', 1.5, 'Seamless restrained magical containment field, soft vibrating amethyst resonance and faint celestial shimmer, stable and repeatable, no melody.', { loop: true }],
  ['BM04_release', 0.65, 'Lunar magical barrier quietly fractures into delicate crystal shards and twinkling star particles, fast fade.'],
  ['BM05_open', 0.55, 'Two small astral portals open with quick rising violet shimmer and a pair of delicate crystalline chimes.'],
  ['BM05_vanish', 0.5, 'Magical teleportation vanish, soft inward implosion whoosh and tiny sparkling star particles, short and weightless.'],
  ['BM05_reappear', 0.55, 'Bright magical reappearance pop with crisp compact amethyst sparkle, light airy expansion and star chime.'],
  ['BM05_fade', 0.6, 'Two portal runes softly close, descending shimmering tone and tiny fading star particles.'],
  ['BM06_rune', 0.65, 'Three crystalline arcane runes rotate around a caster, smooth ascending magical hum with three soft bright chimes.'],
  ['BM06_shield_up', 0.7, 'Transparent amethyst energy shield forms, elegant rounded magical swell and crisp glass-like activation tone.'],
  ['BM06_blocked_hit', 0.5, 'Energy projectile hits a magical crystal shield, tight resilient glassy ping with compact muted bass, bright surface ripple, no shattering.'],
  ['BM06_shield_loop', 2.0, 'Seamless faint protective magical shield hum, soft stable violet crystal resonance, very restrained and repeatable, no melody.', { loop: true }],
  ['BM06_release', 0.75, 'Magical crystal shield disperses into a quick expanding soft-energy pulse, little star chimes with controlled fading tail.'],
  ['BM07_mark', 0.6, 'Celestial target sigils appear with five light sparkling ticks and a delicate ascending arcane shimmer.'],
  ['BM07_summon', 0.9, 'Several luminous stars crystallize above a battlefield, layered delicate star bells and rising cosmic resonance, restrained magical tension.'],
  ['BM07_fall', 0.5, 'Small celestial star projectile falls rapidly through air, sharp shimmering downward whistle and bright magical rushing trail.', { takes: 3 }],
  ['BM07_impact', 0.6, 'Small brilliant star strikes stone, crisp magical impact with crystalline sparkle and compact low thud, short decay for repeated impacts.', { takes: 3 }],
  ['BM07_fade', 0.8, 'Several tiny celestial sparkles drift away and dissolve, softly falling chimes and smooth fading air.'],
  ['BM08_seal', 0.9, 'Large celestial rune opens with deep mystical pulse and rising amethyst resonance, tiny golden star chimes, ominous but beautiful.'],
  ['BM08_eclipse', 1.2, 'Massive dark violet celestial orb materializes, deep cosmic resonant swell with a slowly widening bright golden corona shimmer, intense anticipation.'],
  ['BM08_beam_impact', 1.15, 'Gigantic pillar of astral magic descends with powerful low impact, roaring cosmic energy, crystalline violet crack and broad golden starburst, controlled dramatic decay.'],
  ['BM08_afterglow', 1.2, 'Cosmic shockwave disperses, deep resonance quickly recedes into gentle amethyst and golden star shimmer, fades cleanly to silence.'],
];
/** Names that expand to a set of effects. */
const GROUPS = { 'battlemage-ak': AK_BATTLEMAGE.map(([cue]) => `AK_SFX_${cue}`) };

/** ElevenLabs pcm_48000 for sound effects is 16-bit STEREO interleaved (measured 22/12/2026: a 0.6 s cue = 115200 bytes): averaged to mono. */
function stereoToMono(pcm) {
  const frames = Math.floor(pcm.length / 4), out = Buffer.alloc(frames * 2);
  for (let i = 0; i < frames; i++) out.writeInt16LE(Math.round((pcm.readInt16LE(i * 4) + pcm.readInt16LE(i * 4 + 2)) / 2), i * 2);
  return out;
}

/** 16-bit mono PCM (48 kHz) -> WAV, leading silence cut to a 4 ms pre-roll unless `keepHead` (loops). */
function pcmToWav(pcm, { rate = 48000, keepHead = false } = {}) {
  let start = 0;
  if (!keepHead) {
    const threshold = 0.012 * 32768, n = Math.floor(pcm.length / 2);
    let first = 0;
    while (first < n && Math.abs(pcm.readInt16LE(first * 2)) < threshold) first++;
    start = first >= n ? 0 : Math.max(0, first - Math.round(rate * 0.004)) * 2;
  }
  const data = Buffer.from(pcm.subarray(start, start + (Math.floor((pcm.length - start) / 2) * 2)));
  // consistent level: peak -> 0.85 (loops 0.5), gain capped at 6x; one-shots get a 3 ms fade-in / 10 ms fade-out (no click at the cut)
  const n = data.length / 2;
  let peak = 1;
  for (let i = 0; i < n; i++) peak = Math.max(peak, Math.abs(data.readInt16LE(i * 2)));
  const gain = Math.min(6, ((keepHead ? 0.5 : 0.85) * 32767) / peak), fin = keepHead ? 0 : Math.round(rate * 0.003), fout = keepHead ? 0 : Math.round(rate * 0.01);
  for (let i = 0; i < n; i++) {
    let k = gain;
    if (i < fin) k *= i / fin;
    if (n - 1 - i < fout) k *= (n - 1 - i) / fout;
    data.writeInt16LE(Math.max(-32768, Math.min(32767, Math.round(data.readInt16LE(i * 2) * k))), i * 2);
  }
  const h = Buffer.alloc(44);
  h.write('RIFF', 0); h.writeUInt32LE(36 + data.length, 4); h.write('WAVE', 8);
  h.write('fmt ', 12); h.writeUInt32LE(16, 16); h.writeUInt16LE(1, 20); h.writeUInt16LE(1, 22);
  h.writeUInt32LE(rate, 24); h.writeUInt32LE(rate * 2, 28); h.writeUInt16LE(2, 32); h.writeUInt16LE(16, 34);
  h.write('data', 36); h.writeUInt32LE(data.length, 40);
  return { wav: Buffer.concat([h, data]), trimmedMs: Math.round(start / 2 / rate * 1000) };
}

const BIRDS ='distant, airy, natural tropical island beach ambience, soft waves far behind, game sound effect, no music, no voice';
const EFFECTS = {
  // Warrior Inferno Crash V2 (InfernoCrashSound.cs, spec beats): ignite 0-100 ms, air whoosh 100-399, forge impact 400, flame cuts 450-870, forge flare 940, finale 1100, ember decay 1200-1650
  'inferno-crash-ignite': {
    dir: 'skills/warrior', seconds: 0.8,
    text: 'A greatsword igniting: a quick hot fire whoosh catching along a steel blade with a short clink of heavy armour shifting, fantasy RPG game sound effect, short, warm, clean, no music, no voice',
  },
  'inferno-crash-whoosh': {
    dir: 'skills/warrior', seconds: 0.9,
    text: 'A heavy greatsword dragging the air in a high leap: one long airy whoosh, pitch rising slightly then falling, a faint crackle of flame in it, fantasy RPG game sound effect, clean, no music, no voice',
  },
  'inferno-crash-forge-impact': {
    dir: 'skills/warrior', seconds: 1.2,
    text: 'A massive flaming greatsword slammed into the ground: a deep heavy thud with a low metallic forge-anvil ring and a burst of fire, fantasy RPG game sound effect, weighty, solid, no gunshot, no music, no voice',
  },
  'inferno-crash-flame-cuts': {
    dir: 'skills/warrior', seconds: 0.5,
    text: 'A rapid chain of short flaming sword slashes: about a dozen quick fire swishes and crackles in a fast rising run, building up, fantasy RPG game sound effect, tight, 0.45 seconds, no music, no voice',
  },
  'inferno-crash-flare': {
    dir: 'skills/warrior', seconds: 0.9,
    text: 'A medium magical forge flame flaring up from the ground: a sharp fiery whump with a bright crackle, sharper than a sword hit, fantasy RPG game sound effect, no explosion boom, no music, no voice',
  },
  'inferno-crash-finale': {
    dir: 'skills/warrior', seconds: 2.0,
    text: 'An infernal fantasy fire eruption finale: a warm deep bass boom, a ring of fire bursting outward and one metallic anvil accent, rich and thick, then fading, '
      + 'fantasy RPG game sound effect, no modern explosion, no EDM, no gunshot, no music, no voice',
  },
  'inferno-crash-embers': {
    dir: 'skills/warrior', seconds: 1.6,
    text: 'Fading fire embers: small soft crackles and pops of dying flames, gentle ash falling, quiet and fading into the background, fantasy RPG game sound effect, no music, no voice',
  },
  // Warrior Twin Fang V3 "Song Trảm Xé Không Gian" (WarriorTwinFang.cs): rift cut A, cross cut B, space shift, snap cut on the whole pack.
  // Prompts from the user's concept board docs/reference/warrior-twin-fang/twin-fang-v3-concept-user.png (V4 mechanic, 21/12/2026).
  'twin-fang-rift-cut': {
    dir: 'skills/warrior', seconds: 0.5,
    text: 'Rising steel slash tearing open a thin crack in space. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise.',
  },
  'twin-fang-cross-cut': {
    dir: 'skills/warrior', seconds: 0.5,
    text: 'Reverse sword hiss with a sharp crystalline split. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise.',
  },
  'twin-fang-shift': {
    dir: 'skills/warrior', seconds: 0.5,
    text: 'Tense glass creak as two cut surfaces slide apart. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise.',
  },
  'twin-fang-snap-cut': {
    dir: 'skills/warrior', seconds: 0.5,
    text: 'Sharp steel snap with simultaneous layered slicing hits. Isolated polished fantasy RPG game SFX. No music, speech, background ambience or environmental noise.',
  },
  // Divine Ascension: one dead ally stands up again (ClericReviveFx.cs), gold light falls, soul motes gather, life returns
  'divine-ascension-revive': {
    dir: 'skills/cleric', seconds: 2.0,
    text: 'Holy resurrection: a soft angelic choir swell with a descending shimmer of bells, a warm rising whoosh of light and a gentle bright chime as life returns, '
      + 'fantasy RPG game sound effect, warm, uplifting, clean, no music melody, no voice words',
  },
  // Purification: debuffs lifted from one ally (cleanse + 3 s immunity)
  'purification-cleanse': {
    dir: 'skills/cleric', seconds: 1.0,
    text: 'Magical cleansing: a clear crystal chime and a soft airy sparkle sweep, like dark mist dispelled by pure light, fantasy RPG game sound effect, short, clean, no music, no voice',
  },
  // Divine Ascension 880 ms: the holy phoenix behind the Cleric spreads its wings (PhoenixRebirth.cs)
  'divine-ascension-phoenix': {
    dir: 'skills/cleric', seconds: 1.6,
    text: 'A great luminous phoenix spreading its wings: one big soft feathered wing whoosh with a warm golden shimmer and a distant gentle melodic bird call, '
      + 'fantasy RPG game sound effect, majestic, warm, airy, clean, no music, no voice',
  },
  // Purification 300 ms: a cursed chain on an afflicted ally snaps and crumbles into light (HolyBellRite.cs)
  'purification-chain-break': {
    dir: 'skills/cleric', seconds: 1.0,
    text: 'A magical cursed chain snapping apart: one crisp metallic link crack, the two halves clinking away, then a soft sparkling dissolve, '
      + 'fantasy RPG game sound effect, short, clean, not harsh, no music, no voice',
  },
  // Sunshore Beach gull shadows calling as they cross the view (SunshoreBirdCalls.cs)
  'sunshore-gulls': {
    dir: 'ambience/sunshore', seconds: 2.5, variants: ['a', 'b', 'c'],
    text: `A few seagulls calling overhead as they glide past, two or three short cries, ${BIRDS}`,
  },
  'sunshore-gull-flock': {
    dir: 'ambience/sunshore', seconds: 3.5,
    text: `A flock of seagulls flying over, many overlapping cries and soft wing flutters passing by and fading away, ${BIRDS}`,
  },
  // Create Character camp screen (CharacterCampAudio.cs, plan: docs/reference/character-camp/camp-music-prompt-chatgpt.txt). Loops = one variant.
  'camp-waves': {
    dir: 'ambience/character-camp', seconds: 20, loop: true, variants: ['a'],
    text: 'Gentle calm tropical sea waves lapping softly on a sandy beach, steady and peaceful, seamless ambience loop, no music, no voice, no birds',
  },
  'camp-fire': {
    dir: 'ambience/character-camp', seconds: 15, loop: true, variants: ['a'],
    text: 'Small cosy campfire crackling softly, gentle wood pops, warm and quiet, seamless ambience loop, no music, no voice',
  },
  'camp-wind': {
    dir: 'ambience/character-camp', seconds: 20, loop: true, variants: ['a'],
    text: 'Soft warm sea breeze rustling through palm leaves, airy and calm, seamless ambience loop, no music, no voice, no waves',
  },
  // Explorer's Flipbook (StarJournal.Anim.cs): notebook lands on the table, cover lifts, sheet turns up on a chapter change
  'journal-drop': {
    dir: 'ui/journal', seconds: 0.6, variants: ['a'],
    text: 'A thick leather notebook set down on a wooden table: one soft muffled leather thump with a tiny paper rustle, fantasy RPG UI sound effect, short, clean, no music, no voice',
  },
  'journal-cover-flip': {
    dir: 'ui/journal', seconds: 0.6, variants: ['a'],
    text: 'A stiff leather notebook cover lifting open on its top hinge: soft creak of leather and brass, a quick flap and a gentle paper settle, fantasy RPG UI sound effect, short, clean, no music, no voice',
  },
  'journal-page-flip': {
    dir: 'ui/journal', seconds: 0.5, variants: ['a'],
    text: 'One sheet of thick paper flipping up over a notebook clip: a single crisp papery swish, fantasy RPG UI sound effect, very short, clean, no music, no voice',
  },
  // Celestial Music Box menu (ChatGPT design 23/12/2026, docs/reference/ui/hud-redesign-261223/musicbox-sound-buttons-chatgpt.txt).
  // The 7 chapter notes are ONE pluck (mbox-pluck, played at C5) pitch-shifted in Unity, so they share one timbre (ChatGPT: ElevenLabs can't hit exact pitches).
  'mbox-open': {
    dir: 'ui/musicbox', seconds: 0.6, variants: ['a'],
    text: 'Warm antique mechanical music box opening, soft brass latch click, tiny clockwork gears, four delicate ascending music box notes, whimsical fantasy RPG UI, short, dry clean sound, no background music',
  },
  'mbox-open-quick': {
    dir: 'ui/musicbox', seconds: 0.5, variants: ['a'],
    text: 'Tiny brass latch click followed by two warm delicate music box notes, fast cozy fantasy game interface sound, very short, clean and dry',
  },
  'mbox-close': {
    dir: 'ui/musicbox', seconds: 0.5, variants: ['a'],
    text: 'Antique wooden music box closing gently, three soft descending music box notes, cushioned wooden lid and subtle brass latch click, short, no ambience',
  },
  'mbox-pluck': {
    dir: 'ui/musicbox', seconds: 0.5, variants: ['a'],
    text: 'One single clean music box comb tine pluck, middle C pitch, with a very soft mechanical key click, cozy fantasy UI tab selection, very short, dry, no reverb, no music',
  },
  'mbox-gear': {
    dir: 'ui/musicbox', seconds: 0.5, variants: ['a'],
    text: 'Miniature brass gear turning one notch with a tiny detent click and a soft wooden cylinder rotation, cozy fantasy clockwork UI, very short, dry',
  },
  'mbox-item': {
    dir: 'ui/musicbox', seconds: 0.5, variants: ['a'],
    text: 'Tiny soft wooden tap, tactile fantasy inventory item selection, extremely short, no tonal ring, no reverb',
  },
  'mbox-equip': {
    dir: 'ui/musicbox', seconds: 0.5, variants: ['a'],
    text: 'Small antique brass buckle locking into place followed by a soft music box pluck, satisfying equipment equip sound, short',
  },
  'mbox-confirm': {
    dir: 'ui/musicbox', seconds: 0.5, variants: ['a'],
    text: 'Two gentle ascending music box notes with a tiny mechanical click, satisfying fantasy UI confirmation, short',
  },
  'mbox-invalid': {
    dir: 'ui/musicbox', seconds: 0.5, variants: ['a'],
    text: 'Tiny blocked mechanical latch with a muted double tick, gentle invalid action feedback, short, not harsh or alarming',
  },
  ...Object.fromEntries([
    ['warrior', 'warm fingerpicked nylon acoustic guitar, a confident friendly rising phrase'],
    ['battlemage', 'sparkling magical celesta and crystal chimes, a mysterious shimmering rising phrase'],
    ['archer', 'playful wooden flute, a light cheerful skipping phrase'],
    ['assassin', 'soft dreamy legato strings, a calm cool sliding phrase'],
    ['cleric', 'gentle harp glissando with tiny soft bells, a tender healing phrase'],
    ['mechanic', 'bouncy marimba with pizzicato and a tiny clockwork gear tick, a curious inventive phrase'],
  ].map(([c, sound]) => [`camp-pick-${c}`, {
    dir: 'ui/character-camp', seconds: 1.3, variants: ['a'],
    text: `Short cozy fantasy RPG character select musical sting: ${sound}, 3 to 5 notes in D major, bright and warm, clean ending, no voice, no drums`,
  }])),
  ...Object.fromEntries(AK_BATTLEMAGE.map(([cue, seconds, text, o = {}]) => [`AK_SFX_${cue}`, {
    dir: 'skills/wizard', seconds, text: text + AK_TAIL, loop: o.loop ?? false, ak: true,
    variants: Array.from({ length: o.takes ?? 1 }, (_, i) => `v${String(i + 1).padStart(2, '0')}`),
  }])),
  'divine-aegis-shatter': {
    dir: 'skills/cleric',
    seconds: 1.2,
    variants: ['a', 'b', 'c'],
    text: 'Magical glass barrier shattering: a bright crystalline crack, then delicate glass shards tinkling and scattering, '
      + 'with a soft holy chime shimmer fading out, fantasy RPG game sound effect, clean, no music, no voice',
  },
};

function parseArgs(argv) {
  const get = (flag) => { const i = argv.indexOf(flag); return i >= 0 ? argv[i + 1] : undefined; };
  return { names: argv.filter((a, i) => !a.startsWith('--') && argv[i - 1] !== '--out'), force: argv.includes('--force'), out: get('--out') };
}

async function exists(file) { try { await access(file); return true; } catch { return false; } }

async function toBuffer(stream) {
  const chunks = [];
  for await (const c of stream) chunks.push(Buffer.from(c));
  return Buffer.concat(chunks);
}

async function generate(name, { force, out }) {
  const fx = EFFECTS[name];
  if (!fx) throw new Error(`unknown effect "${name}" (known: ${Object.keys(EFFECTS).join(', ')})`);
  const dir = out ?? path.join(AUDIO, fx.dir);
  await mkdir(dir, { recursive: true });
  for (const variant of fx.variants ?? ['a', 'b']) {
    const file = path.join(dir, fx.ak ? `${name}_${variant}.wav` : `${name}-${variant}.mp3`);
    if (!force && await exists(file)) { console.log(`skip ${file} (exists, --force to redo)`); continue; }
    const buf = await toBuffer(await elevenlabs.textToSoundEffects.convert({
      text: fx.text, modelId: SFX_MODEL, durationSeconds: fx.seconds, promptInfluence: fx.ak ? 0.3 : 0.6, // AK sheet: start at the default 30 %
      outputFormat: fx.ak ? 'pcm_48000' : 'mp3_44100_128', loop: fx.loop ?? false,
    }));
    if (fx.ak) {
      const { wav, trimmedMs } = pcmToWav(stereoToMono(buf), { keepHead: fx.loop });
      await writeFile(file, wav);
      console.log(`wrote ${file} (${wav.length} bytes, ${((wav.length - 44) / 96000).toFixed(2)} s, lead trimmed ${trimmedMs} ms${fx.loop ? ', loop' : ''})`);
      continue;
    }
    await writeFile(file, buf);
    console.log(`wrote ${file} (${buf.length} bytes)`);
  }
}

const args = parseArgs(process.argv.slice(2));
try {
  if (args.names.length === 0) throw new Error(`name an effect: ${Object.keys(EFFECTS).join(', ')}`);
  for (const name of args.names.flatMap((n) => GROUPS[n] ?? [n])) await generate(name, args);
} catch (err) {
  console.error(`ElevenLabs error: ${err.statusCode ?? ''} ${err.message}`);
  process.exitCode = 1;
}
