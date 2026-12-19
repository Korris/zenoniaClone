using System.Collections.Generic;
using UnityEngine;
using static ZenoniaProto.ClericRiteArt;

namespace ZenoniaProto
{
    /// <summary>
    /// HolyBellRite on the allies. Afflicted: the cursed chain (its two painted halves, joined at the crack) round the chest strains and
    /// trembles with lilac specks circling, snaps at the strike (0.3 s): the halves fly apart, tumble, fall and crumble into white-teal
    /// light, the specks scatter and fade. Cleansed (3 s immunity): 3 crystal seals orbit the ally (dimmer behind them) over a faint ring.
    /// Positions follow the heroes every frame.
    /// </summary>
    public sealed partial class HolyBellRite
    {
        static readonly Vector4 ChainLeftUv = new Vector4(.3428f, .6230f, .6562f, .8770f), ChainRightUv = new Vector4(.6758f, .5566f, .9893f, .9443f),
            SealUv = new Vector4(.0332f, .0098f, .2988f, .4902f);
        // Halves of the 573 x 401 px chain (Tools/build-cleric-rite-atlas.py): size and centre in chain widths, crack point
        static readonly Vector2 LeftSize = new Vector2(320f, 259f) / 573f, RightSize = new Vector2(241f, 298f) / 573f,
            LeftAt = new Vector2(-.21f, -.113f), RightAt = new Vector2(.279f, .079f), Crack = new Vector2(.069f, 0f);
        const int PerChain = 11, Specks = 8, Seals = 3, Beam = 2; // Beam: the cleanse pillar + its sparkle on every cleansed ally (19/12 "nhìn ko rõ")
        const float SealAspect = 327f / 592f, ChainW = .9f;
        static readonly string[] SnapSounds = { "skills/cleric/purification-chain-break-a", "skills/cleric/purification-chain-break-b" };

        HeroController[] chained, warded;
        ClericRiteQuads front, floor;
        bool snapped;

        void BuildAllies(List<HeroController> afflicted, List<HeroController> cleansed)
        {
            chained = afflicted.ToArray();
            warded = clock.Lod == FxTier.Far ? new HeroController[0] : cleansed.ToArray();
            front = new ClericRiteQuads(transform, mat, Mathf.Max(1, chained.Length * PerChain + warded.Length * (Seals + Beam)), FeelConfig.FxOrder - 24);
            for (int k = 0; k < chained.Length; k++)
            {
                int b = k * PerChain;
                front.Tile(b, Painted, ChainLeftUv);
                front.Tile(b + 1, Painted, ChainRightUv);
                front.Tile(b + 2, Sparkle);
                for (int j = 0; j < Specks; j++) front.Tile(b + 3 + j, Mote);
            }
            for (int m = 0; m < warded.Length * Seals; m++) front.Tile(chained.Length * PerChain + m, Painted, SealUv);
            for (int m = 0; m < warded.Length; m++)
            {
                int b = BeamBase + m * Beam;
                front.Tile(b, Mote);
                front.Tile(b + 1, Sparkle);
            }
            front.Seal();
            floor = new ClericRiteQuads(transform, mat, Mathf.Max(1, warded.Length * 2), UltimateFx.GroundFxOrder + 3);
            for (int m = 0; m < warded.Length * 2; m++) floor.Tile(m, Ring);
            floor.Seal();
        }

        void Allies(float t, float hit, float dim)
        {
            if (!snapped && hit >= 0f)
            {
                snapped = true;
                if (chained.Length > 0 && clock.Lod != FxTier.Far) GameSfx.PlayAny(SnapSounds, clock.Own ? .75f : .4f);
            }
            float strain = Ease(t / Strike), flash = Mathf.Exp(-hit * hit * 80f);
            for (int k = 0; k < chained.Length; k++)
            {
                int b = k * PerChain;
                HeroController h = chained[k];
                if (h == null || h.IsDead) { for (int j = 0; j < PerChain; j++) front.Hide(b + j); continue; }
                float wc = ChainW * H, a = dim * Ease(t / .1f);
                Vector2 chest = h.Position + Vector2.up * (.4f * H);
                Vector2 shake = hit < 0f ? new Vector2(.03f * H * Mathf.Sin(t * 70f + k), .018f * H * Mathf.Cos(t * 55f)) * strain : Vector2.zero;
                float u = hit > 0f ? Out(hit / .5f) : 0f, drop = hit > 0f ? hit * hit * H * 1.4f : 0f;
                float melt = Mathf.Clamp01((hit - .06f) / .45f), glow = hit < 0f ? .12f * strain * (.5f + .5f * Mathf.Sin(t * 30f)) : .4f * flash; // r1: .4 turned the lilac chain grey
                front.Draw(b, chest + LeftAt * wc + shake + new Vector2(-.6f, .3f) * (H * u) + Vector2.down * drop,
                    LeftSize.x * wc, LeftSize.y * wc, -1.1f * u, a, melt, glow, 1f);
                front.Draw(b + 1, chest + RightAt * wc + shake + new Vector2(.6f, .22f) * (H * u) + Vector2.down * drop,
                    RightSize.x * wc, RightSize.y * wc, 1.25f * u, a, melt, glow, 1f);
                float glint = H * (.18f + .35f * strain) * (1f + .8f * flash);
                front.Draw(b + 2, chest + Crack * wc + shake, glint, glint, t * 2f, dim * strain * (1f - Ease(hit / .25f)), 0f, 0f, .5f);
                for (int j = 0; j < Specks; j++)
                {
                    float ang = j * .785f + t * 3f + k, burst = hit > 0f ? Out(hit / .6f) : 0f;
                    Vector2 orbit = new Vector2(Mathf.Cos(ang), .55f * Mathf.Sin(ang)) * (H * (.5f + 1f * burst));
                    Vector2 p = chest + orbit + Vector2.up * (H * (.6f * Mathf.Max(0f, hit) + .08f * Mathf.Sin(t * 6f + j)));
                    float s = H * (.1f + .04f * (j % 3));
                    front.Draw(b + 3 + j, p, s, s, 0f, dim * Ease(t / .15f) * (1f - Ease((hit - .1f) / .4f)), 0f, 0f, 1f);
                }
            }
            Pillars(t, hit, dim);
            float life = Ease((t - Strike) / .2f) * (1f - Ease((t - 3.05f) / .3f));
            for (int m = 0; m < warded.Length; m++)
            {
                HeroController h = warded[m];
                int b = chained.Length * PerChain + m * Seals;
                if (h == null || h.IsDead || life <= 0f)
                {
                    floor.Hide(m);
                    for (int j = 0; j < Seals; j++) front.Hide(b + j);
                    continue;
                }
                Vector2 feet = h.Position;
                float ringW = 1.3f * H * (1f + .04f * Mathf.Sin(t * 4f));
                floor.Draw(m, feet, ringW, ringW * Squash, 0f, dim * life * (.75f + .25f * Mathf.Sin(t * 3f)), 0f, 0f, .5f);
                float open = Out((t - Strike) / .3f);
                for (int j = 0; j < Seals; j++)
                {
                    float ang = t * 2.2f + j * 2.0944f + m;
                    bool behind = Mathf.Sin(ang) > 0f;
                    Vector2 p = feet + new Vector2(Mathf.Cos(ang) * .52f * H * open, (.5f + .05f * Mathf.Sin(t * 3f + j)) * H + Mathf.Sin(ang) * .16f * H * open);
                    float sh = .55f * H * (.5f + .5f * open);
                    front.Draw(b + j, p, sh * SealAspect, sh, .15f * Mathf.Cos(ang), dim * life * (behind ? .45f : 1f), 0f, .3f * flash, 0f);
                }
            }
            front.Upload();
            floor.Upload();
        }

        int BeamBase { get { return chained.Length * PerChain + warded.Length * Seals; } }

        /// <summary>
        /// The cleanse made visible on every ally in the circle, afflicted or not: at the strike a white-teal pillar of light drops onto them
        /// (tall soft column, 0.3-1.0 s), a star flashes at the chest and a ring flashes out at the feet.
        /// </summary>
        void Pillars(float t, float hit, float dim)
        {
            for (int m = 0; m < warded.Length; m++)
            {
                HeroController h = warded[m];
                int b = BeamBase + m * Beam, ring = warded.Length + m;
                float d = hit - .04f * m;
                if (h == null || h.IsDead || d < 0f || d > .75f)
                {
                    front.Hide(b); front.Hide(b + 1); floor.Hide(ring);
                    continue;
                }
                Vector2 feet = h.Position;
                float fall = Out(d / .12f), fade = 1f - Ease((d - .3f) / .45f);
                float bw = H * (.95f - .35f * Ease(d / .6f)), bh = H * 3.4f * fall;
                front.Draw(b, feet + Vector2.up * (H * 3.4f - bh * .5f), bw, bh, 0f, dim * .85f * fade, 0f, 0f, .5f);
                float star = H * (1.1f * Mathf.Exp(-d * 5f) + .3f);
                front.Draw(b + 1, feet + Vector2.up * (.55f * H), star, star, d * 2f, dim * (1f - Ease((d - .1f) / .4f)), 0f, 0f, .5f);
                float rw = H * (.6f + 2.2f * Out(d / .5f));
                floor.Draw(ring, feet, rw, rw * Squash, 0f, dim * (1f - Ease(d / .6f)), 0f, 0f, .5f);
            }
        }
    }
}
