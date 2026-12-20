// Generates the Battlemage (female ice brawler, wizard skin) combo audio with ElevenLabs.
// Combo = 4 gauntlet punches (Assets/Scripts/ComboConfigs.cs): hits 1-3 launch an ice blast, hit 4 "Glacial Breakwave" sends one piercing ice wave.
// Design (user 18/12/2026): no voice on hits 1-3 (spammed, tiring in a crowd), only sound effects; one short shout on hit 4.
//   launch-<a|b>        punch whoosh + ice blast leaving the fist, shared by hits 1-3   (text-to-sound-effects)
//   hit-<a|b>           punch thud + ice crackle when a blast lands                     (text-to-sound-effects)
//   breakwave-<a|b>     hit 4 ice wave rushing forward                                  (text-to-sound-effects)
//   shout4[-voice]-<a|b> hit 4 battle cry, Japanese anime voice                          (text-to-speech)
// Two variants of everything so repeats do not sound robotic.
//
// Usage (from server-api/):
//   node scripts/generate-battlemage-combo-voice.mjs --out <dir> --voices itsuki,irohauta   audition: shouts of both voices side by side
//   node scripts/generate-battlemage-combo-voice.mjs --voices itsuki                         final clips into Assets/Resources/Audio/sfx/wizard/battlemage/
//   node scripts/generate-battlemage-combo-voice.mjs --force --only hit                       redo one group (launch, hit, breakwave, shout4)
//   node scripts/generate-battlemage-combo-voice.mjs --list-voices                            premade voices (no credits used)
import { mkdir, writeFile, access } from 'node:fs/promises';
import { fileURLToPath } from 'node:url';
import path from 'node:path';
import { elevenlabs } from '../src/elevenlabs/elevenlabs-client.js';

const DEFAULT_OUT = fileURLToPath(new URL('../../Assets/Resources/Audio/sfx/wizard/battlemage/', import.meta.url));
const TTS_MODEL = 'eleven_v4';
const SFX_MODEL = 'eleven_text_to_sound_v3';

// Voice Library voices (Japanese anime girls, chosen 18/12/2026). Library voices must be added to the account before TTS can use them.
const VOICES = {
  itsuki: { id: 'oAlEJuW30knHWhA6cF0e', search: 'itsuki' },
  irohauta: { id: 'uYwU1hsbnP5viqq9qhob', search: 'Irohauta' },
};

const STYLE = 'anime action game, crisp, punchy, no music, no voice';
const SFX = {
  // hits 1-3 share one launch sound (user 18/12/2026)
  launch: { seconds: 0.6, text: `Fast punch whoosh with a brighter icy burst as a frost blast shoots forward, slightly heavier, ${STYLE}` },
  hit: { seconds: 0.5, text: `Solid punch impact thud with ice shattering and frost crackle on hit, short, ${STYLE}` },
  breakwave: { seconds: 1.4, text: `Massive ice wave surging forward along the ground, rumbling cracking glacier rush with shattering ice, epic finisher, ${STYLE}` },
};

// Hit 4 cries in Japanese ("Kudakero!" = shatter!, "Kōre!" = freeze!), audio tags steer the delivery.
// Kana, not kanji, for "kōre": 凍れ was misread as "kogore" and said twice (STT check 18/12/2026).
const SHOUTS = ['[fierce battle shout] はぁっ！砕けろ！', '[fierce battle shout] こおれっ！'];

function parseArgs(argv) {
  const get = (flag) => { const i = argv.indexOf(flag); return i >= 0 ? argv[i + 1] : undefined; };
  return {
    listVoices: argv.includes('--list-voices'),
    force: argv.includes('--force'),
    only: get('--only') ?? null,
    out: get('--out') ?? DEFAULT_OUT,
    voices: (get('--voices') ?? 'itsuki').split(',').map((v) => v.trim().toLowerCase()).filter(Boolean),
  };
}

/** Collects a web ReadableStream or a Node Readable into a Buffer (both are async iterable). */
async function toBuffer(stream) {
  const chunks = [];
  for await (const c of stream) chunks.push(Buffer.from(c));
  return Buffer.concat(chunks);
}

async function exists(file) { try { await access(file); return true; } catch { return false; } }

/** Makes sure a Voice Library voice is in the account (free to add); returns the voice id to use. */
async function ensureVoice(name) {
  const v = VOICES[name];
  if (!v) throw new Error(`unknown voice "${name}" (known: ${Object.keys(VOICES).join(', ')})`);
  try { await elevenlabs.voices.get(v.id); return v.id; } catch { /* not in the account yet */ }
  const res = await elevenlabs.voices.getShared({ search: v.search, pageSize: 30 });
  const shared = res.voices.find((x) => x.voiceId === v.id);
  if (!shared) throw new Error(`voice ${name} (${v.id}) not found in the Voice Library`);
  try {
    const added = await elevenlabs.voices.share(shared.publicOwnerId, v.id, { newName: `Battlemage ${name}` });
    console.log(`added ${name} to the account`);
    return added.voiceId ?? v.id;
  } catch (err) {
    // The onboarding key has no voices_write: try the library id directly; if TTS refuses it, add the voice on the website ("Add to My Voices").
    console.log(`could not add ${name} (${err.statusCode ?? err.message}), trying the library voice id directly`);
    return v.id;
  }
}

async function save(file, makeStream, label) {
  const buf = await toBuffer(await makeStream());
  await writeFile(file, buf);
  console.log(`wrote ${path.basename(file)} (${buf.length} bytes) ${label}`);
}

async function generate({ force, only, out, voices }) {
  await mkdir(out, { recursive: true });
  const want = (group) => !only || only === group;
  const skip = async (file) => { if (!force && await exists(file)) { console.log(`skip ${path.basename(file)} (exists, --force to redo)`); return true; } return false; };

  for (const [group, sfx] of Object.entries(SFX)) {
    if (!want(group)) continue;
    for (const variant of ['a', 'b']) {
      const file = path.join(out, `${group}-${variant}.mp3`);
      if (await skip(file)) continue;
      await save(file, () => elevenlabs.textToSoundEffects.convert({
        text: sfx.text, modelId: SFX_MODEL, durationSeconds: sfx.seconds, promptInfluence: 0.6, outputFormat: 'mp3_44100_128',
      }), `sfx ${group}`);
    }
  }

  if (!want('shout4')) return;
  for (const name of voices) {
    const voiceId = await ensureVoice(name);
    const suffix = voices.length > 1 ? `-${name}` : ''; // several voices = audition, keep them apart
    for (let i = 0; i < SHOUTS.length; i++) {
      const file = path.join(out, `shout4${suffix}-${'ab'[i]}.mp3`);
      if (await skip(file)) continue;
      await save(file, () => elevenlabs.textToSpeech.convert(voiceId, {
        text: SHOUTS[i], modelId: TTS_MODEL, languageCode: 'ja', outputFormat: 'mp3_44100_128',
        voiceSettings: { stability: 0.35, similarityBoost: 0.75 }, // low stability = more emotional, punchier shout
      }), `${name} "${SHOUTS[i]}"`);
    }
  }
}

async function listVoices() {
  const res = await elevenlabs.voices.getAll();
  for (const v of res.voices) console.log(`${v.voiceId}  ${v.name}  ${v.category}  ${JSON.stringify(v.labels ?? {})}`);
}

const args = parseArgs(process.argv.slice(2));
try {
  if (args.listVoices) await listVoices();
  else await generate(args);
} catch (err) {
  console.error(`ElevenLabs error: ${err.statusCode ?? ''} ${err.message}`);
  process.exitCode = 1;
}
