"""Gender hair sets (29/11/2026): 6 male (Warrior / Archer / Mechanic / Fighter) + 6 female (Wizard / Assassin / Cleric) hairstyles,
Asteria Paper Doll V3 (ChatGPT draws only the grey wig over the shared head master; Tools/gender_hair_styles.py has the style list).

usage: python Tools/build-gender-hair.py refs              (geometry / master sheets sent to ChatGPT: Assets/ArtLibrary/hair/ref/)
       python Tools/build-gender-hair.py write             (Sprites/hair/<gender>/<id>/front.png (+ back.png) + Data/hair/hair-styles.json)
       python Tools/build-gender-hair.py preview OUT_DIR [gender/slug ...]  (composites on the bald body, dyes, keyed cells; optional subset)
"""
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import gender_hair_styles as gh  # noqa: E402

if __name__ == "__main__":
    cmd = sys.argv[1] if len(sys.argv) > 1 else "write"
    if cmd == "refs":
        gh.write_refs()
    elif cmd in ("write", "preview"):
        log = []
        only = set(sys.argv[3:]) if cmd == "preview" and len(sys.argv) > 3 else None
        built = gh.build(log=log, only=only)
        for r in log:
            if "error" in r or r.get("small_components") or r.get("key_hue_left") or "fit_outlier_replaced_by_median" in r:
                print(r)
        if cmd == "write":
            gh.write(built)
        else:
            gh.preview(built, sys.argv[2])
    else:
        raise SystemExit(__doc__)
