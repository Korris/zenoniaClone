using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>The element of a premium mount's aura (MountShopArt / HeroController.Mount pick it from the mount id).</summary>
    public enum MountAuraKind { Solar, Frost, Storm, Void }

    /// <summary>
    /// Premium shop mount auras (05/12 motes; 06/12 element shapes, user: "Imperius Leon: tàn lửa sắc, Frostfang: mảnh băng, Stormwing Drake:
    /// tia sét gấp khúc, Voidfang Kirin: vệt xoáy hư không"; ChatGPT concept: "Aura làm bằng VFX riêng trong Unity, không vẽ chết vào sprite").
    /// Particle System + line meshes only (docs/sprite-rules.md). Each element has its own particle SHAPE (MountAuraLook masks) and motion
    /// (HeroRenderer.MountAuraElements.cs): Solar = thin sharp ember needles rising from the paws; Frost = spinning ice shards + snow motes;
    /// Storm = jagged lightning bolts along the legs and spine + electric sparks; Void = rotating void crescents + wisps with ribbon trails.
    /// A burst at every new run frame (paw down) for the own hero. Placed in the mount's local space (TransformPoint) so 2D and the 2.5D
    /// billboard both work; particles live in world space and stay behind. Crowd (sprite-rules VFX rule 12): own hero 100 %, others 30 %, no bursts.
    /// </summary>
    public partial class HeroRenderer
    {
        ParticleSystem auraMain, auraSpark, auraTrail;
        MountAuraKind auraKind;
        bool auraBuilt;
        float auraNext;
        int auraFrame = -1;

        /// <summary>Emits this frame's aura for a ridden premium mount; `core` = bright colour, `tint` = body colour, `rate` = 1 own hero, 0.3 others.</summary>
        public void MountAura(MountSet set, int row, int frame, MountAuraKind kind, Color core, Color tint, bool moving, float rate, int orderBase, float alpha)
        {
            if (!riding || mountRoot == null || set == null || !FeelConfig.FxOn || !MountAuraLook.Ready || alpha < 0.5f) { HideAuraBolts(); return; }
            EnsureAura(kind);
            int order = orderBase + 14;
            SetOrder(auraMain, order); SetOrder(auraSpark, order); SetOrder(auraTrail, order);
            if (kind == MountAuraKind.Storm) TickBolts(order, tint, core);
            float half = set.ShadowWidth(row) * 0.5f, seatY = Mathf.Max(4f, set.Seat(row, frame).y);
            if (moving && frame != auraFrame && rate >= 1f) Footfall(kind, half, seatY, core, tint);
            auraFrame = moving ? frame : -1;
            float t = Time.time;
            if (t < auraNext) return;
            float perSec = (moving ? 18f : 6f) * Mathf.Clamp01(rate);
            if (perSec <= 0f) return;
            auraNext = t + Random.Range(0.75f, 1.25f) / perSec;
            Emit(kind, half, seatY, moving, core, tint);
        }

        /// <summary>(Re)builds the particle systems when the element changes (switching mounts).</summary>
        void EnsureAura(MountAuraKind kind)
        {
            if (auraBuilt && kind == auraKind) return;
            DestroyAura();
            auraBuilt = true; auraKind = kind;
            switch (kind)
            {
                case MountAuraKind.Solar:
                    auraMain = Needles(Make("AuraEmbers", MountAuraLook.Particle(MountAuraLook.Flame, 0.45f), 96)); // curved pointed flame licks (review: shards read as gold light, not fire)
                    auraSpark = Make("AuraGlow", MountAuraLook.Particle(MountAuraLook.Mote, 0.1f), 32);
                    break;
                case MountAuraKind.Frost:
                    auraMain = Needles(Make("AuraShards", MountAuraLook.Particle(MountAuraLook.Shard, 0.3f), 64));
                    auraSpark = Make("AuraSnow", MountAuraLook.Particle(MountAuraLook.Mote, 0.15f), 48);
                    break;
                case MountAuraKind.Storm:
                    auraMain = Needles(Make("AuraSparks", MountAuraLook.Particle(MountAuraLook.Streak, 0.6f), 64));
                    break;
                default:
                    auraMain = Make("AuraSwirls", MountAuraLook.Particle(MountAuraLook.Swirl, 0.2f), 32);
                    auraTrail = VoidWisps(Make("AuraWisps", MountAuraLook.Particle(MountAuraLook.Mote, 0.25f), 40));
                    break;
            }
        }

        ParticleSystem Make(string name, Material mat, int max)
        {
            return mat == null ? null : WantedFxParticles.Create(transform, "Mount" + name, mat, 0, max, 0f);
        }

        /// <summary>
        /// Needle particles: the quad takes the mask's tall aspect (startSize3D) so a shard / streak mask stays sharp and thin, and Spawn turns it
        /// along its flight (Stretched billboards were tried first: the diamond only ever showed as a small square, Sổ lỗi 06/12).
        /// </summary>
        static ParticleSystem Needles(ParticleSystem ps)
        {
            if (ps == null) return null;
            var main = ps.main;
            main.startSize3D = true;
            return ps;
        }

        void DestroyAura()
        {
            foreach (ParticleSystem ps in new[] { auraMain, auraSpark, auraTrail }) if (ps != null) Destroy(ps.gameObject);
            auraMain = auraSpark = auraTrail = null;
            DestroyBolts();
            auraBuilt = false;
        }

        static void SetOrder(ParticleSystem ps, int order)
        {
            if (ps == null) return;
            var r = ps.GetComponent<ParticleSystemRenderer>();
            if (r.sortingOrder != order) r.sortingOrder = order;
        }

        /// <summary>One particle with its own rotation (degrees) and spin (degrees / s); world position / velocity.</summary>
        static void Spawn(ParticleSystem ps, Vector3 pos, Vector3 vel, float size, Color c, float life, float rot = 0f, float spin = 0f)
        {
            if (ps == null) return;
            var p = new ParticleSystem.EmitParams
            {
                position = pos, velocity = vel, startSize = size, startColor = c, startLifetime = life,
                rotation = rot, angularVelocity = spin, applyShapeToPosition = false,
            };
            if (ps.main.startSize3D) p.startSize3D = new Vector3(size, size, size); // square unless SpawnNeedle says otherwise
            ps.Emit(p, 1);
        }

        /// <summary>A needle (Needles system): `len` long, `len x aspect` wide, pointing along `vel` on screen (+ `tilt` degrees).</summary>
        static void SpawnNeedle(ParticleSystem ps, Vector3 pos, Vector3 vel, float len, float aspect, Color c, float life, float tilt = 0f)
        {
            if (ps == null) return;
            float rot = Mathf.Atan2(vel.x, vel.y) * Mathf.Rad2Deg + tilt; // 0 = straight up; billboard rotation turns clockwise
            var p = new ParticleSystem.EmitParams
            {
                position = pos, velocity = vel, startSize3D = new Vector3(len * aspect, len, len), startColor = c, startLifetime = life,
                rotation = rot, applyShapeToPosition = false,
            };
            ps.Emit(p, 1);
        }

        /// <summary>World point of a spot in the mount's local space (x across / along the body, y up from the feet; units before the figure scale).</summary>
        Vector3 AuraAt(float x, float y) { return mountRoot.TransformPoint(new Vector3(x, y, 0f)); }
        Vector3 AuraVel(float x, float y) { return mountRoot.TransformVector(new Vector3(x, y, 0f)); }
        float AuraK { get { return mountRoot.lossyScale.y; } }
    }
}
