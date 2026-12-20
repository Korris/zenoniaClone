using System;
using System.Collections.Generic;

namespace ZenoniaProto.Rpg
{
    /// <summary>One monster as the crowd rules see it (rebuilt once per zone frame by Monster.Crowd.cs, or by a test).</summary>
    public struct CrowdAgent
    {
        public float X, Y;        // feet, world units
        public float Radius;      // crowd radius: half the gap it keeps to a neighbour (MonsterCrowdRules.CrowdRadius)
        public float HitW;        // hit box width (keeps the old minimum spacing of small monsters)
        public bool Heavy;        // a boss: never pushed by normal monsters
        public int Group;         // attack-slot group (the target hero), -1 = no slot (idle, ranged, boss)
        public float HX, HY;      // that hero's feet
        public float Ring;        // radius of its first slot ring round the hero (inside its reach)
        public bool HasSlot;      // AssignSlots output
        public float SlotX, SlotY;
    }

    /// <summary>
    /// Crowd steering (16/12/2026, user: "sửa AI để quái ko dồn cục"; Sweet Citadel 2: ten Sugar Knights piled into one blob on the hero, ChatGPT
    /// v5-map2-rpg-critique: separation steering + attack slots round the hero + per-monster body radius). Two parts:
    /// - Separation: every pair keeps its feet at least Radius(a) + Radius(b) apart (painted body width, so big monsters spread wider); the push
    ///   grows with the overlap and beats a chase step, so they never stack fully.
    /// - Attack slots: melee monsters fighting the same hero take spots on rings round it. The nearest fill the inner ring (inside their reach);
    ///   the rest wait on the next ring out. Slots skip a wedge south of the hero (in front of it on screen) so a tall monster never covers it.
    /// Engine-free: the offline sim, the zone server (authority, --mode server) and the tests run the same code.
    /// </summary>
    public static class MonsterCrowdRules
    {
        /// <summary>Crowd radius = this share of the painted half width (LockTargetRules.BodyHalfWidth is 0.35 x height, a generous box).</summary>
        public const float BodyShare = 0.75f;
        /// <summary>Push speed (units / s) at full overlap, falling linearly to 0 at the wanted gap. A chase step is ~15-40 units / s.</summary>
        public const float MaxPush = 80f;
        /// <summary>Half of the wedge south of the hero left free of slots (radians, 45 degrees each side).</summary>
        public const float SouthGap = 45f * (float)Math.PI / 180f;
        /// <summary>Separation counts a vertical offset at this weight: tall sprites one above the other still cover each other on screen
        /// (first in-game run: golems 1 gap apart north-south read as one wall), so they keep ~1.4 gaps apart vertically.</summary>
        public const float ScreenYWeight = 0.7f;
        /// <summary>A monster closer than this to its slot stops walking.</summary>
        public const float SlotArrive = 2.5f;
        /// <summary>From this many monsters on one ring they spread over the whole free arc; fewer attack from the side they came from.</summary>
        public const int SurroundCount = 3;
        // Keep an ordinary melee monster about one sword reach from its painted
        // edge. A locked Warrior can still answer without chasing it backwards.
        public static float StandOff(float halfWidth, float contact, float attackRange)
        {
            return Math.Max(Math.Max(contact + 2f, attackRange - 1f), 15.5f + halfWidth);
        }

        public const float HoldSlack = 2f;
        public const float StrikeSlack = 4f;
        public static bool CanSettle(float distance, float ring, bool holding)
        {
            return distance >= ring - (holding ? 3f : .5f) && distance <= ring + (holding ? HoldSlack : .5f);
        }
        const float TwoPi = (float)(Math.PI * 2.0);

        /// <summary>Crowd radius from MonsterDef numbers: painted half width x BodyShare x the map's drawing scale (Vivid maps draw units 1.5x).</summary>
        public static float CrowdRadius(float hitW, float drawnHeight, float unitScale)
        {
            float r = LockTargetRules.BodyHalfWidth(hitW, drawnHeight) * BodyShare * unitScale;
            return r < 4f ? 4f : r;
        }

        /// <summary>Wanted feet distance between two monsters (the old floor 10 / 0.3 x both hit widths still holds for small ones).</summary>
        public static float PairGap(in CrowdAgent a, in CrowdAgent b)
        {
            float old = Math.Max(10f, 0.3f * (a.HitW + b.HitW));
            return Math.Max(old, a.Radius + b.Radius);
        }

        /// <summary>First slot ring radius: inside the melee reach, outside the hero's feet, and far enough that a wide body does not cover the hero
        /// (1.6 x the crowd radius ~ the painted half width; first in-game run: Royal Cake Golems at 0.85 x reach hid the hero completely).
        /// Never past the reach: a monster on its slot must be able to strike.</summary>
        public static float RingRadius(float attackRange, float heroContact, float crowdRadius = 0f)
        {
            float r = Math.Max(Math.Max(attackRange * 0.85f, heroContact + 2f), crowdRadius * 1.6f);
            return Math.Min(r, Math.Max(attackRange - 1f, heroContact + 2f));
        }

        /// <summary>Separation velocity of agent `self` (units / s). Exactly on top of each other: a fixed per-index direction, so two never lock together.</summary>
        public static void Separation(IReadOnlyList<CrowdAgent> agents, int self, out float vx, out float vy)
        {
            vx = vy = 0f;
            CrowdAgent me = agents[self];
            for (int i = 0; i < agents.Count; i++)
            {
                if (i == self) continue;
                CrowdAgent o = agents[i];
                if (me.Heavy && !o.Heavy) continue;
                float gap = PairGap(me, o);
                float dx = me.X - o.X, dy = (me.Y - o.Y) * ScreenYWeight;
                float d2 = dx * dx + dy * dy;
                if (d2 >= gap * gap) continue;
                float d = (float)Math.Sqrt(d2), nx, ny;
                if (d < 0.01f)
                {
                    float a = (self < i ? self : i) * 2.39996f + (self < i ? 0f : (float)Math.PI); // per-pair golden-angle heading, the two go opposite ways
                    nx = (float)Math.Cos(a); ny = (float)Math.Sin(a); d = 0f;
                }
                else { nx = dx / d; ny = dy / d; }
                float k = (1f - d / gap) * MaxPush;
                vx += nx * k; vy += ny * k;
            }
        }

        /// <summary>Bearing round the hero measured from due south, counter-clockwise, in [0, 2 pi): east = pi / 2, north = pi, west = 3 pi / 2.</summary>
        public static float Bearing(float dx, float dy)
        {
            float a = (float)Math.Atan2(dy, dx) + (float)(Math.PI / 2.0);
            a %= TwoPi;
            return a < 0f ? a + TwoPi : a;
        }

        /// <summary>Angle (radians) past which a monster walks round the hero to its slot instead of straight through (it would push into the
        /// hero's feet and the monsters already on the ring and stick there: first in-game run, Golems that came from the south stayed in front).</summary>
        public const float OrbitAngle = 0.6f;

        /// <summary>Where a slotted agent walks this frame: its slot, or, when the slot lies round the hero, a point a little further round the
        /// circle one body outside the slot ring, the short way round.</summary>
        public static void SeekPoint(in CrowdAgent a, out float tx, out float ty)
        {
            tx = a.SlotX; ty = a.SlotY;
            float dx = a.X - a.HX, dy = a.Y - a.HY;
            float sx = a.SlotX - a.HX, sy = a.SlotY - a.HY;
            float d = (float)Math.Sqrt(dx * dx + dy * dy), slotR = (float)Math.Sqrt(sx * sx + sy * sy);
            if (d < 0.01f || d > slotR * 2.5f + 4f * a.Radius) return; // far away: head straight for it, the hero is not in the way yet
            float bMe = Bearing(dx, dy);
            float diff = Bearing(sx, sy) - bMe;
            if (diff > Math.PI) diff -= TwoPi; else if (diff < -Math.PI) diff += TwoPi;
            if (Math.Abs(diff) < OrbitAngle) return;
            float r = Math.Max(d, slotR + 2f * a.Radius); // round the OUTSIDE of the ring: the inner ring is full of monsters already fighting
            float ang = bMe + Math.Sign(diff) * OrbitAngle - (float)(Math.PI / 2.0);
            tx = a.HX + r * (float)Math.Cos(ang);
            ty = a.HY + r * (float)Math.Sin(ang);
        }

        /// <summary>True when a point (offset from the hero) lies in the free wedge south of the hero, in front of it on screen.</summary>
        public static bool InFrontWedge(float dx, float dy)
        {
            float b = Bearing(dx, dy);
            return b < SouthGap || b > TwoPi - SouthGap;
        }

        static readonly List<int> scratchGroup = new List<int>();
        static readonly List<int> scratchRing = new List<int>();

        /// <summary>Gives every agent with a Group >= 0 its slot (HasSlot / SlotX / SlotY). O(n log n) per group; call once per frame.</summary>
        public static void AssignSlots(List<CrowdAgent> agents)
        {
            for (int i = 0; i < agents.Count; i++) { CrowdAgent a = agents[i]; a.HasSlot = false; agents[i] = a; }
            for (int i = 0; i < agents.Count; i++)
            {
                if (agents[i].Group < 0 || agents[i].HasSlot) continue;
                int g = agents[i].Group;
                scratchGroup.Clear();
                float ring = 0f, inner = float.MaxValue, radius = 0f;
                for (int j = i; j < agents.Count; j++)
                {
                    if (agents[j].Group != g) continue;
                    scratchGroup.Add(j);
                    ring = Math.Max(ring, agents[j].Ring);
                    inner = Math.Min(inner, agents[j].Ring);
                    radius = Math.Max(radius, agents[j].Radius);
                }
                float hx = agents[i].HX, hy = agents[i].HY;
                // the nearest take the inner ring (ties by index, so the order is stable)
                scratchGroup.Sort((p, q) =>
                {
                    float dp = Dist2(agents[p], hx, hy), dq = Dist2(agents[q], hx, hy);
                    return dp != dq ? dp.CompareTo(dq) : p.CompareTo(q);
                });
                float spacing = Math.Max(2f * radius, 10f);
                int next = 0;
                for (int k = 0; next < scratchGroup.Count; k++)
                {
                    // Size inner capacity for the shortest reach. Outer rings wait
                    // beyond even the largest attacker in this mixed group.
                    float r = k == 0 ? inner : ring + k * spacing / ScreenYWeight;
                    // a slot in front must sit far enough sideways that the body clears the hero; on a small ring (short reach: Macaron Hopper,
                    // first in-game run) that widens the free wedge, up to the hero's sides
                    float gap = Math.Max(SouthGap, (float)Math.Asin(Math.Min(1f, (radius + 4f) / r)));
                    int cap = Math.Max(1, (int)(r * (TwoPi - 2f * gap) / spacing));
                    int take = Math.Min(cap, scratchGroup.Count - next);
                    scratchRing.Clear();
                    for (int t = 0; t < take; t++) scratchRing.Add(scratchGroup[next + t]);
                    next += take;
                    PlaceRing(agents, scratchRing, hx, hy, r, spacing, gap, k == 0);
                }
            }
        }

        static float Dist2(in CrowdAgent a, float hx, float hy) { float dx = a.X - hx, dy = a.Y - hy; return dx * dx + dy * dy; }

        /// <summary>Spreads one ring's members `spacing` apart, centred on their mean bearing (so a lone monster attacks from where it came; three or
        /// more spread over the whole free arc),
        /// clamped out of the south wedge; members keep their bearing order, so nobody crosses another to reach its spot.</summary>
        static void PlaceRing(List<CrowdAgent> agents, List<int> members, float hx, float hy, float r, float spacing, float gap, bool inner)
        {
            int m = members.Count;
            float lo = gap, hi = TwoPi - gap;
            float step = spacing / r;
            float span = step * (m - 1);
            // three or more on a ring surround the hero: spread over the whole free arc (first in-game run: ten knights centred on the side
            // they came from formed a wall on the hero's west side, 16/12/2026)
            if (m >= SurroundCount || span > hi - lo) { span = hi - lo; step = m > 1 ? span / (m - 1) : 0f; }
            double sx = 0, sy = 0;
            for (int t = 0; t < m; t++)
            {
                CrowdAgent a = agents[members[t]];
                float b = Bearing(a.X - hx, a.Y - hy);
                sx += Math.Cos(b); sy += Math.Sin(b);
            }
            float centre = (sx * sx + sy * sy) < 1e-8 ? (float)Math.PI : Bearing((float)sy, -(float)sx); // circular mean, back to the south-based bearing
            centre = Math.Min(Math.Max(centre, lo + span * 0.5f), hi - span * 0.5f);
            members.Sort((p, q) =>
            {
                float bp = Bearing(agents[p].X - hx, agents[p].Y - hy), bq = Bearing(agents[q].X - hx, agents[q].Y - hy);
                return bp != bq ? bp.CompareTo(bq) : p.CompareTo(q);
            });
            float start = centre - span * 0.5f;
            for (int t = 0; t < m; t++)
            {
                float b = start + step * t;
                float ang = b - (float)(Math.PI / 2.0); // back to the usual angle (0 = east)
                CrowdAgent a = agents[members[t]];
                a.HasSlot = true;
                float distance = inner ? a.Ring : r;
                a.SlotX = hx + distance * (float)Math.Cos(ang);
                a.SlotY = hy + distance * (float)Math.Sin(ang);
                agents[members[t]] = a;
            }
        }
    }
}
