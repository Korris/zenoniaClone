using System;
using System.Collections.Generic;
using UnityEngine;
using ZenoniaProto.Rpg;

namespace ZenoniaProto
{
    /// <summary>
    /// A monster's ranged shot (Monster.Ranged.cs; Cliff Harpy feather): flies straight, ends on the first solid tile, the first living hero it
    /// touches, or after MaxTravel. The authority deals the monster's normal attack damage on touch (HeroController.TakeDamage, which also
    /// sends the HeroHit event); on a client the same flight is only a picture started by the MonsterShot event. Flight rules: MonsterRangedRules.
    /// </summary>
    public class MonsterProjectile : MonoBehaviour
    {
        const float VisualLift = 6f;      // drawn at chest height above the ground line it flies on
        const string ArtFolder = "Sprites/fx/monster-shots/";
        static readonly List<MonsterProjectile> Live = new List<MonsterProjectile>();
        static Sprite quill;

        MonsterRangedProfile profile;
        Zone homeZone;
        float x, y, dirX, dirY, travelled, atk;
        Func<float, float, bool> hitAt;
        HeroController touched;
        SpriteRenderer body, shadow;
        MonsterShotParticles comet;
        JusticarSealShotFx seal; // Veilbound Justicar's own look (each ranged monster has its own, sprite-rules 05/12)
        HuntressWindshotFx windshot; // Windveil Huntress's crescent wind blade (Galecrest Frontier, 05/12)
        CelestialShotFx celestial;   // Astral Quillkeeper's needle / Asterion's ballista bolt (Celestial Archery Grounds, 05/12)
        PearlPulseShotFx pulse;      // Moon Eel's chain of hollow pressure rings (Lunar Reef Temple, 05/12)
        MemoryShardShotFx shard;     // Memory Devourer's spinning mirror rhombus (XIII Ruins of the First World, 06/12)
        ErasedScriptureShotFx script; // Chronicle Guardian's strip of vanishing glyphs (XIII Nullstar Wastes, 06/12)
        EmberClotShotFx clot;        // Pyrewing Moth's tumbling clot of glowing coal (Aries Embermaw Caldera, 07/12)

        public static void Fire(Transform parent, Zone zone, MonsterRangedProfile profile, Vector2 from, float angleDeg, float atk)
        {
            var go = new GameObject("MonsterShot");
            go.transform.SetParent(parent, false);
            var p = go.AddComponent<MonsterProjectile>();
            float rad = angleDeg * Mathf.Deg2Rad;
            p.profile = profile; p.homeZone = zone; p.atk = atk;
            p.x = from.x; p.y = from.y; p.dirX = Mathf.Cos(rad); p.dirY = Mathf.Sin(rad);
            p.hitAt = p.TouchesHero;
            Live.Add(p);
            if (!NetMode.RendersFx) return; // headless server: a moving hit box only
            Color32 c = new Color32((byte)(profile.ColorRgb >> 16), (byte)(profile.ColorRgb >> 8), (byte)profile.ColorRgb, 255);
            bool painted = profile.Sprite != null && SpriteSheet.TryLoad(ArtFolder + profile.Sprite) != null;
            p.shadow = ProceduralSprites.Child(go.transform, "Shadow", ProceduralSprites.Shadow());
            p.shadow.transform.localScale = new Vector3(6f, 6f, 1f);
            p.shadow.color = new Color(1f, 1f, 1f, 0.3f);
            if (JusticarSealShotFx.For(profile))
            {
                p.seal = JusticarSealShotFx.Create(go, profile, from, angleDeg);
                if (p.seal != null) { p.Place(); return; }
            }
            if (HuntressWindshotFx.For(profile))
            {
                p.windshot = HuntressWindshotFx.Create(go, profile, from, angleDeg);
                if (p.windshot != null) { p.Place(); return; }
            }
            if (CelestialShotFx.For(profile))
            {
                p.celestial = CelestialShotFx.Create(go, profile, from, angleDeg);
                if (p.celestial != null) { p.Place(); return; }
            }
            if (MemoryShardShotFx.For(profile))
            {
                p.shard = MemoryShardShotFx.Create(go, profile, from, angleDeg);
                if (p.shard != null) { p.Place(); return; }
            }
            if (ErasedScriptureShotFx.For(profile))
            {
                p.script = ErasedScriptureShotFx.Create(go, profile, from, angleDeg);
                if (p.script != null) { p.Place(); return; }
            }
            if (EmberClotShotFx.For(profile))
            {
                p.clot = EmberClotShotFx.Create(go, profile, from, angleDeg);
                if (p.clot != null) { p.Place(); return; }
            }
            if (PearlPulseShotFx.For(profile))
            {
                p.pulse = PearlPulseShotFx.Create(go, profile, from, angleDeg);
                if (p.pulse != null) { p.Place(); return; }
            }
            if (profile.Sprite == null) // no painted picture (Taurus spore / thorn seed): a particle comet, the quill only when the light toolkit is unusable
            {
                p.comet = MonsterShotParticles.Create(go, profile, angleDeg, GameConfig.OrderBase(from.y) + 4);
                if (p.comet != null) { p.Place(); return; }
            }
            p.body = ProceduralSprites.Child(go.transform, "Body", painted ? SpriteSheet.Whole(ArtFolder + profile.Sprite, GameConfig.FramePpu, new Vector2(0.5f, 0.5f)) : Quill());
            p.body.color = painted ? Color.white : (Color)c; // painted art carries its own colours
            p.body.transform.localPosition = new Vector3(0f, VisualLift, 0f);
            p.body.transform.localRotation = Quaternion.Euler(0f, 0f, angleDeg); // drawn flying to screen-right
            p.Place();
        }

        /// <summary>Map change (offline transfer, client arriving on another map): every shot in flight belongs to the old map.</summary>
        public static void ClearAll()
        {
            for (int i = Live.Count - 1; i >= 0; i--) if (Live[i] != null) Destroy(Live[i].gameObject);
            Live.Clear();
        }

        void OnDestroy() { Live.Remove(this); }

        void Update()
        {
            Zone.Enter(homeZone);
            float dt = GameClock.Dt;
            if (dt <= 0f) return; // hit-stop
            touched = null;
            MonsterShotEnd end = MonsterRangedRules.Advance(ref x, ref y, dirX, dirY, profile.ProjectileSpeed * dt, ref travelled, profile.MaxTravel, Monster.SolidAt, hitAt);
            if (end == MonsterShotEnd.Flying) { Place(); return; }
            if (end == MonsterShotEnd.Hit && NetMode.IsAuthority && touched != null) touched.TakeDamage(CombatMath.Damage(atk, 1f, touched.DefStat)); // a client's shot is a picture: the server decides the hit
            if (seal != null) seal.End(end, new Vector2(x, y)); // shatter / dissolve on the same frame as the hit
            if (windshot != null) windshot.End(end, new Vector2(x, y));
            if (celestial != null) celestial.End(end, new Vector2(x, y));
            if (pulse != null) pulse.End(end, new Vector2(x, y));
            if (shard != null) shard.End(end, new Vector2(x, y));
            if (script != null) script.End(end, new Vector2(x, y));
            if (clot != null) clot.End(end, new Vector2(x, y));
            Destroy(gameObject);
        }

        /// <summary>First living hero of this zone whose body box the shot overlaps at (px, py).</summary>
        bool TouchesHero(float px, float py)
        {
            if (homeZone == null) return false;
            IReadOnlyList<HeroController> heroes = homeZone.Heroes.All;
            for (int i = 0; i < heroes.Count; i++)
            {
                HeroController h = heroes[i];
                if (h == null || h.IsDead) continue;
                Rect b = h.Box;
                if (!MonsterRangedRules.Touches(px, py, profile.HitSize, b.x, b.y, b.width, b.height)) continue;
                touched = h;
                return true;
            }
            return false;
        }

        void Place()
        {
            transform.position = new Vector3(x, y, 0f);
            int order = GameConfig.OrderBase(y);
            if (comet != null) { comet.SetOrder(order + 4); shadow.sortingOrder = order; return; }
            if (seal != null || windshot != null || celestial != null || pulse != null) { shadow.sortingOrder = order; return; }
            if (body == null) return;
            body.sortingOrder = order + 4;
            shadow.sortingOrder = order;
        }

        /// <summary>Placeholder art until a painted feather exists: a white quill, 10 x 3.5 units, pointing right, with a dark rim so it reads on
        /// bright grass and on snow; the profile's colour tints it.</summary>
        static Sprite Quill()
        {
            if (quill != null) return quill;
            const int w = 20, h = 7;
            var px = new Color32[w * h];
            for (int ix = 0; ix < w; ix++)
            {
                float t = (ix + 0.5f) / w;
                float half = 3.4f * Mathf.Sin(Mathf.PI * Mathf.Pow(t, 0.7f)); // blunt tail, long pointed tip
                for (int iy = 0; iy < h; iy++)
                {
                    float d = Mathf.Abs(iy - (h - 1) * 0.5f);
                    if (d > half) continue;
                    bool rim = d > half - 1f || ix == 0;
                    byte v = (byte)(iy == h / 2 ? 190 : rim ? 95 : 255); // shaft, rim, vane
                    px[iy * w + ix] = new Color32(v, v, v, 255);
                }
            }
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.SetPixels32(px);
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.Apply(false, true);
            quill = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 2f, 0, SpriteMeshType.FullRect);
            return quill;
        }
    }
}
