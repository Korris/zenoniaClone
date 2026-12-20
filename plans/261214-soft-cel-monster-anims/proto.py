import sys, importlib.util, os
from PIL import Image
spec=importlib.util.spec_from_file_location('t','Tools/soft-cel-monster-anim-transfer.py'); t=importlib.util.module_from_spec(spec); spec.loader.exec_module(t)
OUT=sys.argv[1]
R='Assets/Resources'
for m in ['sunSandyPuffle','sunHermitBouncer','sunCoralHopper','sunTideJelly']:
    t.transfer(R,m,OUT)
