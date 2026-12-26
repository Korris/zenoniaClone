// Generates looping background music with ElevenLabs Music (key: ELEVENLABS_API_KEY, see src/elevenlabs/elevenlabs-client.js).
// The prompt of each track is ChatGPT's own text, kept in docs/reference (the block between the two markers below).
//
//   character-camp   Create Character camp screen (CharacterCampScreen), prompt: docs/reference/character-camp/camp-music-prompt-chatgpt.txt
//
// Usage (from server-api/):
//   node scripts/generate-music.mjs character-camp            -> Assets/ArtLibrary/music/<name>-raw.mp3 (skips existing)
//   node scripts/generate-music.mjs character-camp --force    redo
// The raw take is not loop-clean: Tools/make-music-loop.py crossfades its tail into its head -> Assets/Resources/Audio/music/<name>.ogg (what GameMusic plays).
import { readFile, writeFile, access, mkdir } from 'node:fs/promises';
import { fileURLToPath } from 'node:url';
import path from 'node:path';
import { elevenlabs } from '../src/elevenlabs/elevenlabs-client.js';

const ROOT = fileURLToPath(new URL('../../', import.meta.url));
const RAW = path.join(ROOT, 'Assets/ArtLibrary/music');   // raw takes stay out of Resources (not shipped)

const TRACKS = {
  'character-camp': {
    promptFile: 'docs/reference/character-camp/camp-music-prompt-chatgpt.txt',
    from: 'Compose an original', to: '"Welcome home, little adventurer. Your story begins here."',
    seconds: 120,
  },
};

async function exists(file) { try { await access(file); return true; } catch { return false; } }

async function toBuffer(stream) {
  const chunks = [];
  for await (const c of stream) chunks.push(Buffer.from(c));
  return Buffer.concat(chunks);
}

async function promptOf(track) {
  const text = await readFile(path.join(ROOT, track.promptFile), 'utf8');
  const a = text.indexOf(track.from), b = text.indexOf(track.to);
  if (a < 0 || b < 0) throw new Error(`prompt markers not found in ${track.promptFile}`);
  return text.slice(a, b + track.to.length).replace(/\r/g, '').replace(/([^\n])\n(?=[^\n-])/g, '$1 ').trim();
}

async function generate(name, force) {
  const track = TRACKS[name];
  if (!track) throw new Error(`unknown track "${name}" (known: ${Object.keys(TRACKS).join(', ')})`);
  const file = path.join(RAW, `${name}-raw.mp3`);
  if (!force && await exists(file)) { console.log(`skip ${file} (exists, --force to redo)`); return; }
  const prompt = await promptOf(track);
  console.log(`${name}: prompt ${prompt.length} chars, ${track.seconds}s`);
  await mkdir(RAW, { recursive: true });
  const buf = await toBuffer(await elevenlabs.music.compose({
    prompt, musicLengthMs: track.seconds * 1000, forceInstrumental: true, outputFormat: 'mp3_44100_192',
  }));
  await writeFile(file, buf);
  console.log(`wrote ${file} (${buf.length} bytes)`);
}

const argv = process.argv.slice(2);
try {
  const names = argv.filter(a => !a.startsWith('--'));
  if (names.length === 0) throw new Error(`name a track: ${Object.keys(TRACKS).join(', ')}`);
  for (const n of names) await generate(n, argv.includes('--force'));
} catch (err) {
  console.error(`ElevenLabs error: ${err.statusCode ?? ''} ${err.message} ${JSON.stringify(err.body ?? '')}`);
  process.exitCode = 1;
}
