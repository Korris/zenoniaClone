using UnityEngine;
using L = ZenoniaProto.EnhanceSparkLooks;

namespace ZenoniaProto
{
    /// <summary>
    /// Per-band particles and swing trail on top of the glow (EnhanceSparkLooks, ChatGPT 09/12/2026): HeldEnhanceSparks idles around the blade,
    /// HeldEnhanceTrail follows the tip while the hero swings or casts. Both live under the world-space holder and are made on first use.
    /// Only items with extras (share &gt; 0: main weapon 1, offhand 0.5) get them; the offhand runs half a cycle late and 70 % of the reach.
    /// Budget: the owner sets Own (local hero / previews = true); own hero 24 live particles across both hands, others 8 (EnhanceSparkLooks caps).
    /// </summary>
    public sealed partial class HeldEnhanceFx
    {
        HeldEnhanceSparks sparks;
        HeldEnhanceTrail trail;
        Vector3 lastTip;
        bool lastMirror, tipKnown;

        /// <summary>True for the local hero and preview stages (full particle budget); false for other players (light LOD).</summary>
        public bool Own = true;

        /// <summary>Layered weapons flip with SpriteRenderer.flipX (mirrored about the grip): the baked layers follow by a negative x scale.</summary>
        public void SetMirror(bool mirror)
        {
            if (!pivoted) return;
            float x = mirror ? -spaceK : spaceK;
            if (space.localScale.x != x) space.localScale = new Vector3(x, spaceK, 1f);
        }

        void DrawSparks(int band, int motion, int order, float alpha, Color glow, float dt, float now)
        {
            if (share <= 0f || baked.TipDir == Vector2.zero || alpha < 0.05f) { HideSparks(); return; }
            Transform plane = Holder(); // hero space: x / y = the picture plane (a 2.5D map tilts it toward the camera), so all 2D math happens here
            Vector3 grip = plane.InverseTransformPoint(space.position), tip = plane.InverseTransformPoint(space.TransformPoint(baked.Tip));
            Vector2 d = tip - grip;
            float len = d.magnitude;
            if (len < 0.5f) { HideSparks(); return; }
            d /= len;
            bool offhand = share < 1f;
            if (sparks == null)
            {
                sparks = new HeldEnhanceSparks(plane, phase + (offhand ? 0.4f : 0f)); // offhand half a cycle behind the main hand (ChatGPT)
                trail = new HeldEnhanceTrail(plane);
            }
            Color body = L.Body(glow);
            body.a = alpha;
            float reach = offhand ? L.OffhandReach : 1f;
            int ownMain = L.OwnCap - L.OwnCap / 3, otherMain = L.OtherCap - 2;
            int cap = Own ? (offhand ? L.OwnCap / 3 : ownMain) : (offhand ? 2 : otherMain);
            float tipSpeed = tipKnown && dt > 0f ? (tip - lastTip).magnitude / dt : 0f;
            sparks.Tick(band, plane, grip, grip.z, d, len, reach, motion, body, order + 1, order - 1, dt, cap, Own, tipSpeed, Mathf.Abs(plane.lossyScale.y));

            Vector3 ls = space.lossyScale;
            bool mirror = ls.x * ls.y < 0f;
            trail.Tick(band, tip, motion == 2, mirror != lastMirror, reach, body, order - 1, now); // ChatGPT: drop the trail history on a facing flip
            lastMirror = mirror;
            lastTip = tip;
            tipKnown = true;
        }

        void HideSparks()
        {
            tipKnown = false;
            if (sparks != null) sparks.Clear();
            if (trail != null) trail.Hide();
        }
    }
}
