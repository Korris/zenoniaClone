import sys, importlib.util
spec=importlib.util.spec_from_file_location('t','Tools/soft-cel-monster-anim-transfer.py'); t=importlib.util.module_from_spec(spec); spec.loader.exec_module(t)
m=sys.argv[2]
t.transfer('Assets/Resources',m,sys.argv[1],ref='Assets/ArtLibrary/soft-cel-demo/monster-idle-down-repaint/%s-idle.png'%m)
