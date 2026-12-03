#!/usr/bin/env bash
# Build a test exe for one Wizard art version (01/12/2026, comparing proportion redraws in game).
#   bash Tools/build-wizard-version-exe.sh <old|v1|v2|v3> <out exe | ->
# Copies Assets/ArtLibrary/classes/wizard/trickster-baked/{whole,body,head,back}-<ver>/ (head / back: the version's own folder when it
# exists, else head-old / back-old) into whole/ body/ head/ back/, rebuilds the shared head 0 (twin tails, from the Wizard drawings) and the
# Wizard skin, then build-from-copy (D:\temp\zu-copy). Leaves that version installed: run "old -" (no build) to restore the repo.
# v3 = chibi proportions researched by ChatGPT (docs/reference/character-trickster-style/prompt-chibi-proportion-v3.txt), DOWN dir only
# (the other dirs are the old art: look test).
set -e
VER="$1"; EXE="$2"
cd "$(dirname "$0")/.."
A=Assets/ArtLibrary/classes/wizard/trickster-baked
rm -f "$A/head/"*.png "$A/back/"*.png
cp "$A/whole-$VER/"*.png "$A/whole/"
cp "$A/body-$VER/"*.png "$A/body/"
if [ -d "$A/head-$VER" ]; then cp "$A/head-$VER/"*.png "$A/head/"; else cp "$A/head-old/"*.png "$A/head/"; fi
if [ -d "$A/back-$VER" ]; then cp "$A/back-$VER/"*.png "$A/back/"; else cp "$A/back-old/"*.png "$A/back/"; fi
HEADS_ONLY=0 python Tools/build-female-baked-skins.py heads | tail -1
python Tools/build-female-baked-skins.py write wizard | cut -c1-60
if [ "$EXE" != "-" ]; then
  powershell.exe -NoProfile -Command "& '$(cygpath -w "$PWD/Tools/build-from-copy.ps1")' -CopyDir D:\\temp\\zu-copy -OutExe '$EXE' 2>&1 | Select-Object -Last 2"
fi
