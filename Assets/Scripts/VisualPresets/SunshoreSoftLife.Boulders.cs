using UnityEngine;

namespace ZenoniaProto
{
    internal sealed partial class SunshoreSoftLife
    {
        readonly Sprite[] stones = new Sprite[6];

        // Anchors on the painted map at 6 px/tile, measured at the base of each face.
        // The original map owns collision. Never scatter rocks over arbitrary solid
        // cells, since the same flag also covers the wreck, temple and pier.
        void BuildBoulders()
        {
            if (beach == null) return;
            for (int i = 0; i < stones.Length; i++)
            {
                var tex = Resources.Load<Texture2D>("Sprites/village/sunshore-painted/boulder" + i);
                if (!tex) { Debug.LogWarning("Missing Sunshore boulder " + i); continue; }
                stones[i] = Sprite.Create(tex, new Rect(0,0,tex.width,tex.height), new Vector2(.5f,0), 1, 0, SpriteMeshType.FullRect);
                owned.Add(stones[i]);
            }
            int count = 0;
            void PlaceStone(int x, int bottom, int w, int h, int variant)
            {
                var sprite = stones[variant];
                if (!sprite || beach.CharAt(x/6,(bottom-h/2)/6) != 'R') return;
                const float k = T / 6f;
                var foot = new Vector2(x*k, GameConfig.MapH-bottom*k);
                var sr = Add("Sunshore boulder",sprite,GameConfig.OrderBase(foot.y)+1, softOnly: true);
                paintedRocks.Add(sr,sr.sharedMaterial);
                sr.transform.position = foot;
                sr.transform.localScale = new Vector3(w*k/sprite.bounds.size.x,h*k/sprite.bounds.size.y,1);
                sr.flipX = (x & 1) != 0;
                count++;
            }
            if (beach.Id == SunshoreBeachMap.Beach1Id)
            {
                PlaceStone(140,57,18,13,4);
                PlaceStone(181,53,17,13,3);
                PlaceStone(257,74,18,15,2);
                PlaceStone(270,79,14,11,5);
                PlaceStone(353,135,19,16,1);
                PlaceStone(337,140,15,11,3);
                PlaceStone(324,151,12,12,0);
                PlaceStone(310,169,24,19,3);
                PlaceStone(300,172,14,12,1);
                PlaceStone(340,214,13,11,3);
                PlaceStone(356,217,19,14,4);
                PlaceStone(374,223,19,15,1);
                PlaceStone(389,227,22,16,3);
                PlaceStone(404,232,20,15,4);
                PlaceStone(391,241,19,17,2);
                PlaceStone(377,246,14,11,3);
                PlaceStone(362,299,21,17,2);
                PlaceStone(274,306,16,13,1);
                PlaceStone(263,310,15,12,4);
                PlaceStone(393,349,20,17,1);
                PlaceStone(414,355,22,19,2);
                PlaceStone(430,353,20,22,0);
                PlaceStone(449,349,22,17,3);
                PlaceStone(467,349,25,21,1);
                PlaceStone(457,361,22,16,4);
                PlaceStone(310,378,22,19,2);
                PlaceStone(294,384,18,15,1);
                PlaceStone(280,387,14,10,3);
                PlaceStone(515,398,20,17,2);
                PlaceStone(336,436,18,13,4);
                PlaceStone(351,442,19,15,1);
                PlaceStone(466,429,23,16,3);
                PlaceStone(483,437,23,19,1);
                PlaceStone(496,445,21,19,2);
                PlaceStone(314,484,16,13,3);
                PlaceStone(465,495,25,21,0);
                PlaceStone(480,498,22,18,1);
                PlaceStone(446,509,21,22,2);
                PlaceStone(431,505,16,14,1);
            }
            else
            {
                PlaceStone(96,45,20,16,2);
                PlaceStone(292,139,17,13,4);
                PlaceStone(385,142,19,15,3);
                PlaceStone(477,141,17,12,3);
                PlaceStone(516,192,19,14,4);
                PlaceStone(454,224,19,14,2);
                PlaceStone(439,231,16,14,3);
                PlaceStone(505,256,21,16,3);
                PlaceStone(584,165,21,17,2);
                PlaceStone(601,171,21,23,0);
                PlaceStone(618,175,22,23,1);
                PlaceStone(91,368,18,13,4);
                PlaceStone(111,370,23,19,2);
                PlaceStone(128,375,20,18,1);
                PlaceStone(146,384,24,19,3);
                PlaceStone(163,391,22,18,1);
                PlaceStone(184,394,22,20,2);
                PlaceStone(203,383,20,19,0);
                PlaceStone(226,379,21,15,4);
                PlaceStone(139,403,23,20,2);
                PlaceStone(515,359,20,18,1);
                PlaceStone(552,353,21,19,3);
                PlaceStone(598,345,25,28,2);
                PlaceStone(623,350,20,18,1);
                PlaceStone(586,385,21,18,3);
                PlaceStone(610,394,21,19,1);
                PlaceStone(628,428,19,18,2);
                PlaceStone(91,510,26,17,3);
                PlaceStone(71,512,17,12,4);
                PlaceStone(298,506,21,18,2);
            }
            Debug.Log("[Sunshore] Prepared painted rock faces: " + count);
        }
    }
}
