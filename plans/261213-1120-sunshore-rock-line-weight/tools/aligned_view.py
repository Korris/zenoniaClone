import importlib.util, sys, numpy as np
from PIL import Image
spec=importlib.util.spec_from_file_location('h','D:/zenoniaClone/Tools/build-sunshore-hires-ground.py'); h=importlib.util.module_from_spec(spec); spec.loader.exec_module(h)
rc=sys.argv[1]; H=h.HI
g=np.asarray(Image.open(H+'/guide-%s.png'%rc).convert('RGB'),np.float32); p=np.asarray(Image.open(H+'/win-%s.png'%rc).convert('RGB'),np.float32)
a,cc=h.align(p,g)
s=np.concatenate([g, a, g*0.5+a*0.5],axis=1).astype(np.uint8)
Image.fromarray(s).resize((2304,512)).save('D:/zenoniaClone/plans/261213-1120-sunshore-rock-line-weight/review/aligned-%s.jpg'%rc,quality=88); print(rc, cc)
