"""Build independent Sunshore F6 sheets from the F8 painted PNGs."""
from pathlib import Path
import re
import uuid
import hashlib
import numpy as np
import cv2

ROOT = Path(__file__).resolve().parents[1] / "Assets/Resources/Sprites/monsters"
SRC, OUT = ROOT / "sunshore-painted", ROOT / "sunshore-anime"


def ink(frame, saturation):
    # Keep coverage and pivots exact. Draw inside the edge of the opaque
    # silhouette so detached glints and translucent effect tails stay light.
    alpha = frame[:, :, 3]
    opaque = (alpha >= 128).astype(np.uint8)
    dist = cv2.distanceTransform(np.pad(opaque, 1), cv2.DIST_L2, 5)[1:-1, 1:-1]
    bgr = frame[:, :, :3].astype(np.float32)
    y = cv2.cvtColor(bgr, cv2.COLOR_BGR2GRAY)[..., None]
    # S-curve with a smooth rolloff near white.
    tone = np.interp(y, [0, 45, 90, 140, 184, 225, 255],
                        [0, 36, 77, 137, 191, 231, 255]).astype(np.float32)
    chroma = 1 + saturation * np.clip((242-y)/42, 0, 1)
    color = tone + (bgr-y)*chroma
    # About one screen pixel at normal zoom. Same physical width in attack sheets.
    width = 3.6 * len(frame)/384
    edge = np.clip((width+1.1-dist)/1.7, 0, 1)[..., None]
    solid = cv2.blur(opaque.astype(np.float32), (9,9))
    edge *= np.clip((solid[..., None]-.14)/.32, 0, 1)
    edge *= np.clip(alpha[..., None].astype(np.float32)/185, 0, 1)
    plum = np.array([65,38,77],np.float32)
    # Avoid lifting existing deep ink.
    color += (np.minimum(color, plum + color*.09)-color)*(.91*edge)
    visible = alpha > 0
    frame[:,:,:3][visible] = np.clip(color[visible].round(),0,255).astype(np.uint8)


def metadata(path, template=None):
    meta = Path(str(path)+'.meta')
    if meta.exists():
        return
    source = (Path(str(template)+'.meta').read_text() if template else
              'fileFormatVersion: 2\nguid: '+ '0'*32 +'\nfolderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n')
    meta.write_text(re.sub(r'(?m)^guid: [a-f0-9]{32}', 'guid: '+uuid.uuid4().hex, source, count=1))


def main():
    paths = sorted(SRC.glob('*/*.png'))
    assert len(paths)==25
    digest = lambda p: hashlib.sha256(p.read_bytes()).digest()
    before = {p:digest(p) for root in (SRC,ROOT/'sunshore') for p in root.glob('*/*.png')}
    OUT.mkdir(exist_ok=True)
    metadata(OUT)
    for p in paths:
        image = cv2.imread(str(p), -1)
        size = 512 if p.stem.endswith('-attack') else 384
        assert image.shape == (4*size,4*size,4)
        alpha = image[:,:,3].copy()
        boost = .15 if p.parent.name in ('sunTideJelly','sunMangoPuffer','sunReefShaman') else .12
        for row in np.vsplit(image,4):
            for frame in np.hsplit(row,4):
                ink(frame,boost)
        out = OUT/p.relative_to(SRC)
        out.parent.mkdir(exist_ok=True)
        metadata(out.parent)
        metadata(out,p)
        if not cv2.imwrite(str(out),image):
            raise IOError(out)
        assert np.array_equal(cv2.imread(str(out),-1)[:,:,3],alpha)
    assert all(digest(p)==v for p,v in before.items())
    print('400 frames, alpha unchanged, F7 and F8 source hashes verified')


if __name__=='__main__':
    main()
