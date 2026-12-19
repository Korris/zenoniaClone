// Generates game sound effects with ElevenLabs text-to-sound-effects (key: ELEVENLABS_API_KEY, see src/elevenlabs/elevenlabs-client.js).
// Each entry makes two variants (<name>-a, <name>-b; or its own `variants` list) so repeats do not sound robotic; GameSfx.PlayAny picks one at random.
//
//   inferno-crash-ignite / -whoosh / -forge-impact / -flame-cuts / -flare / -finale / -embers   Warrior Inferno Crash V2 beats (InfernoCrashSound.cs)
//   divine-aegis-shatter   Cleric Divine Aegis cast end: each of the 3 glass panes breaks with its own crack (ClericAegisGlassShatter.cs)
//   sunshore-gulls, sunshore-gull-flock   Sunshore Beach gull calls (SunshoreBirdCalls.cs)
//   divine-ascension-revive, purification-cleanse   Cleric revive (per revived ally) / cleanse (per cleansed ally)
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

const BIRDS = 'distant, airy, natural tropical island beach ambience, soft waves far behind, game sound effect, no music, no voice';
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
    const file = path.join(dir, `${name}-${variant}.mp3`);
    if (!force && await exists(file)) { console.log(`skip ${file} (exists, --force to redo)`); continue; }
    const buf = await toBuffer(await elevenlabs.textToSoundEffects.convert({
      text: fx.text, modelId: SFX_MODEL, durationSeconds: fx.seconds, promptInfluence: 0.6, outputFormat: 'mp3_44100_128',
    }));
    await writeFile(file, buf);
    console.log(`wrote ${file} (${buf.length} bytes)`);
  }
}

const args = parseArgs(process.argv.slice(2));
try {
  if (args.names.length === 0) throw new Error(`name an effect: ${Object.keys(EFFECTS).join(', ')}`);
  for (const name of args.names) await generate(name, args);
} catch (err) {
  console.error(`ElevenLabs error: ${err.statusCode ?? ''} ${err.message}`);
  process.exitCode = 1;
}
