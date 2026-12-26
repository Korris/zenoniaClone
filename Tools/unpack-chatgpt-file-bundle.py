"""Unpack a JSON bundle {filename: data-url} saved from a ChatGPT chat (see docs/sprite-rules.md Sổ lỗi 21/12/2026: Chrome blocks a
second download in a tab, so every file card blob is read into one JSON and downloaded once).

Usage: python -I Tools/unpack-chatgpt-file-bundle.py <bundle.json> <out-dir> [prefix]
Writes <out-dir>/<prefix><name lower-case, _ -> -> for each entry.
"""
import base64
import json
import os
import sys


def main():
    src, out = sys.argv[1], sys.argv[2]
    prefix = sys.argv[3] if len(sys.argv) > 3 else ""
    os.makedirs(out, exist_ok=True)
    data = json.load(open(src, encoding="utf-8"))
    for name, url in data.items():
        raw = base64.b64decode(url.split(",", 1)[1])
        path = os.path.join(out, prefix + name.lower().replace("_", "-"))
        with open(path, "wb") as fh:
            fh.write(raw)
        print(path, len(raw))


if __name__ == "__main__":
    main()
