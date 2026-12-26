"""Give new PNGs the same Unity import settings as an existing texture: copies <template>.meta to <png>.meta with a fresh guid
(skips a PNG that already has a .meta). Usage: python -I Tools/copy-texture-meta-with-new-guid.py <template.png> <new.png>...
"""
import os
import sys
import uuid


def main():
    tpl = open(sys.argv[1] + ".meta", encoding="utf-8").read()
    old = [l for l in tpl.splitlines() if l.startswith("guid:")][0]
    for png in sys.argv[2:]:
        meta = png + ".meta"
        if os.path.exists(meta):
            print("keep", meta)
            continue
        open(meta, "w", encoding="utf-8", newline="\n").write(tpl.replace(old, "guid: " + uuid.uuid4().hex))
        print("wrote", meta)


if __name__ == "__main__":
    main()
