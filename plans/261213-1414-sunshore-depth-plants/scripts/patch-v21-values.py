import re
p='D:/zenoniaClone/Assets/Scripts/Shadows/SunshoreShadowProfile.cs'
s=open(p,encoding='utf-8').read()
rep = [
 ('new Spec(0.52f, 0.42f, 0.48f)', 'new Spec(0.52f, 0.46f, 0.55f)'),
 ('new Spec(0.48f, 0.40f, 0.45f)', 'new Spec(0.48f, 0.43f, 0.50f)'),
 ('new Spec(0.48f, 0.38f, 0.35f)', 'new Spec(0.48f, 0.41f, 0.40f)'),
 ('new Spec(0.38f, 0.18f, 0.42f, true)', 'new Spec(0.35f, 0.12f, 0.33f, true)'),
 ('new Spec(0.40f, 0.20f, 0.50f, true)', 'new Spec(0.35f, 0.12f, 0.33f, true)'),
 ('new Spec(0.43f, 0.24f, 0.70f, true)', 'new Spec(0.40f, 0.18f, 0.56f, true)'),
 ('new Spec(0.36f, 0.16f, 0.33f, true)', 'new Spec(0.30f, 0.08f, 0.22f, true)'),
 ('new Spec(0.41f, 0.21f, 0.50f, true)', 'new Spec(0.38f, 0.15f, 0.42f, true)'),
]
for a,b in rep:
    assert a in s, a
    s=s.replace(a,b)
s=s.replace('/// Sunshore Beach "Shadow &amp; Grounding V2.0" (ChatGPT in-game review 13/12/2026,', '/// Sunshore Beach "Shadow &amp; Grounding V2.1" (ChatGPT in-game reviews 13/12/2026, round 2 values; round-1 file')
open(p,'w',encoding='utf-8').write(s)
p='D:/zenoniaClone/Assets/Scripts/Shadows/FakeSun.cs'
s=open(p,encoding='utf-8').read()
a='''        /// <summary>Sunshore (ChatGPT in-game review 13/12 "Shadow & Grounding V2.0", like tong-mau): shadows go screen-right and 15 deg UP.</summary>
        static readonly Vector2 SunshoreDirection = new Vector2(0.966f, 0.259f).normalized;'''
assert a in s
s=s.replace(a,'''        /// <summary>Sunshore (ChatGPT in-game reviews 13/12, V2.1): shadows go screen-right and 8 deg UP (round 1 said 15 deg; round 2 moved it to
        /// match the shadows painted into the 80 px/tile repaint, which run right, close to horizontal; +-12 deg tolerated).</summary>
        static readonly Vector2 SunshoreDirection = new Vector2(0.990f, 0.139f).normalized;''')
s=s.replace("public static float UnitCastAlpha { get { return Sunshore ? 0.37f : 0f; } }   // V2.0: hero 0.37 / monster 0.36 cast","public static float UnitCastAlpha { get { return Sunshore ? 0.39f : 0f; } }   // V2.1: hero / monster cast 0.39")
s=s.replace("public static float UnitCastLength { get { return Sunshore ? 0.40f : 0.50f; } }   // V2.0: L/H 0.40 (hero) / 0.38 (monster)","public static float UnitCastLength { get { return Sunshore ? 0.42f : 0.50f; } }   // V2.1: L/H 0.42")
open(p,'w',encoding='utf-8').write(s)
print('ok')
