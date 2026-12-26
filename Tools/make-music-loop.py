"""Make an AI music take loop seamlessly on a bar line: the loop length L is a whole number of bars (BPM, 4/4) at least
MIN_FADE shorter than the take; the head of the loop is crossfaded (equal-power) with what follows bar L, so the loop end flows
into its start in the same beat phase. GameMusic loops the clip with AudioSource.loop.

Input : Assets/ArtLibrary/music/<name>-raw.mp3   (server-api/scripts/generate-music.mjs)
Output: Assets/Resources/Audio/music/<name>.ogg  (a whole number of bars)

Usage: python Tools/make-music-loop.py character-camp [BPM=96] [MIN_FADE_SECONDS=2]
Needs: numpy, imageio_ffmpeg (bundled ffmpeg).
"""
import subprocess
import sys
from pathlib import Path

import imageio_ffmpeg
import numpy as np

ROOT = Path(__file__).resolve().parent.parent
RATE = 44100


def decode(path):
    raw = subprocess.run([imageio_ffmpeg.get_ffmpeg_exe(), "-v", "error", "-i", str(path), "-f", "f32le", "-ac", "2", "-ar", str(RATE), "-"],
                         check=True, capture_output=True).stdout
    return np.frombuffer(raw, dtype=np.float32).reshape(-1, 2).copy()


def trim_silence(a, floor=1e-3):
    loud = np.nonzero(np.abs(a).max(axis=1) > floor)[0]
    return a[loud[0]:loud[-1] + 1] if len(loud) else a


def main():
    name = sys.argv[1]
    bpm = float(sys.argv[2]) if len(sys.argv) > 2 else 96.0
    min_fade = float(sys.argv[3]) if len(sys.argv) > 3 else 2.0
    a = trim_silence(decode(ROOT / f"Assets/ArtLibrary/music/{name}-raw.mp3"))
    bar = 4 * 60.0 / bpm
    loop = int((len(a) / RATE - min_fade) // bar * bar * RATE)
    n = len(a) - loop                                      # crossfade length
    fade = n / RATE
    t = np.linspace(0, np.pi / 2, n, dtype=np.float32)[:, None]
    body = a[:loop].copy()
    body[:n] = a[loop:] * np.cos(t) + a[:n] * np.sin(t)   # what follows bar L fades out while the true head fades in
    out = ROOT / f"Assets/Resources/Audio/music/{name}.ogg"
    subprocess.run([imageio_ffmpeg.get_ffmpeg_exe(), "-v", "error", "-y", "-f", "f32le", "-ac", "2", "-ar", str(RATE), "-i", "-",
                    "-c:a", "libvorbis", "-q:a", "6", str(out)], input=np.clip(body, -1, 1).astype(np.float32).tobytes(), check=True)
    print(f"{name}: raw {len(a) / RATE:.1f}s -> loop {len(body) / RATE:.1f}s (fade {fade}s) -> {out.relative_to(ROOT)}")


if __name__ == "__main__":
    main()
