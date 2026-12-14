p='D:/zenoniaClone/Assets/Scripts/Sunshore/SunshoreGroundCover.cs'
s=open(p,encoding='utf-8').read()
a='''            float w = s.W / PpuProp * p.Scale, h = s.H / PpuProp * p.Scale;
            float u0 = (float)s.X / tex.width, u1 = (float)(s.X + s.W) / tex.width, v0 = (float)s.Y / tex.height, v1 = (float)(s.Y + s.H) / tex.height;'''
assert a in s
s=s.replace(a,'''            // Sand Scatter V2.1: ~30 % of the shells / pebbles lose their bottom 1-2 px under the sand (Sort = px on D lines; palm-foot rows use it otherwise)
            float sink = p.Type.StartsWith("ssd", System.StringComparison.Ordinal) ? Mathf.Clamp(p.Sort, 0f, s.H * 0.3f) : 0f;
            float w = s.W / PpuProp * p.Scale, h = (s.H - sink) / PpuProp * p.Scale;
            float u0 = (float)s.X / tex.width, u1 = (float)(s.X + s.W) / tex.width, v0 = (s.Y + sink) / tex.height, v1 = (float)(s.Y + s.H) / tex.height;''')
open(p,'w',encoding='utf-8').write(s)
print('ok')
