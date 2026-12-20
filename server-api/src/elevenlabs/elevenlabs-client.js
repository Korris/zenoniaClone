// ElevenLabs SDK client (server-side only: the key must never reach the Unity client).
// The SDK reads ELEVENLABS_API_KEY from the environment. `onboard init` wrote it to the repo-root .env,
// while server.js only loads server-api/.env, so load the root file here when the key is not set yet.
// Real environment variables win (process.loadEnvFile never overrides them).
import { fileURLToPath } from 'node:url';
import { ElevenLabsClient } from '@elevenlabs/elevenlabs-js';

if (!process.env.ELEVENLABS_API_KEY) {
  try {
    process.loadEnvFile(fileURLToPath(new URL('../../../.env', import.meta.url)));
  } catch { /* no root .env: rely on the process environment */ }
}

export const elevenlabs = new ElevenLabsClient();
