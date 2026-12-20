using System.Collections.Generic;
using UnityEngine;
using ZenoniaProto.Rpg;

namespace ZenoniaProto
{
    /// <summary>
    /// Crowd steering, monster side (Rpg/MonsterCrowdRules.cs): once per zone frame the first monster to step snapshots every living monster of
    /// the zone (feet, body radius, target hero) and assigns attack slots round each hero; every monster then reads its own slot and separation.
    /// Authority only (offline sim and the zone server), so online clients just follow the snapshots. ~40 monsters: O(n) per monster per frame.
    /// </summary>
    public partial class Monster
    {
        /// <summary>One zone's snapshot (a server steps several zones, their monsters' Updates interleave).</summary>
        sealed class CrowdCache
        {
            public readonly List<CrowdAgent> Agents = new List<CrowdAgent>();
            public readonly List<HeroController> Heroes = new List<HeroController>();
            public float Stamp = -1f;
            public int Frame = -1;
        }
        static readonly Dictionary<Zone, CrowdCache> crowdByZone = new Dictionary<Zone, CrowdCache>();
        CrowdCache crowd;   // this monster's zone snapshot (null until it first steps)
        int crowdIndex = -1;
        float slotWaitMs; // time in reach while still walking to its slot (Think: strikes anyway after MaxSlotWaitMs)

        /// <summary>A monster in reach but not yet on its slot strikes anyway after this long (slot behind a wall, or the hero keeps moving).</summary>
        const float MaxSlotWaitMs = 1200f;
        bool holdingSlot;
        bool UsesSpacing => def.Ranged == null && !def.IsBoss && !def.UsesSkills;
        float StandOff => MonsterCrowdRules.StandOff(MeleeBody.width * .5f, HeroContact, def.AttackRange);

        /// <summary>Crowd radius from MonsterDef numbers (painted width x the map's drawing scale).</summary>
        public float CrowdRadius { get { return MonsterCrowdRules.CrowdRadius(def.HitW, def.BodyHeightUnits * def.RenderScale, MapUnitScale.Current); } }

        /// <summary>Takes an attack slot: a melee normal monster fighting a hero (ranged ones keep their own stand-off, bosses stand their ground).</summary>
        bool WantsSlot
        {
            get
            {
                if (!UsesSpacing || target == null || target.IsDead) return false;
                return state == State.Chase || state == State.Windup || state == State.Cooldown;
            }
        }

        /// <summary>Rebuilds the zone's crowd snapshot the first time any of its monsters steps in a frame.</summary>
        void RefreshCrowd()
        {
            if (homeZone == null) { crowd = null; crowdIndex = -1; return; }
            CrowdCache c;
            if (!crowdByZone.TryGetValue(homeZone, out c)) { c = new CrowdCache(); crowdByZone[homeZone] = c; }
            crowd = c;
            if (c.Stamp == homeZone.TimeMs && c.Frame == Time.frameCount) return;
            c.Stamp = homeZone.TimeMs; c.Frame = Time.frameCount;
            c.Agents.Clear(); c.Heroes.Clear();
            List<Monster> all = homeZone.Monsters;
            for (int i = 0; i < all.Count; i++)
            {
                Monster m = all[i];
                if (m == null) continue;
                m.crowd = c;
                if (m.IsDying || m.proxy) { m.crowdIndex = -1; continue; }
                CrowdAgent a = new CrowdAgent { X = m.x, Y = m.y, Radius = m.CrowdRadius, HitW = m.def.HitW, Heavy = m.def.IsBoss, Group = -1 };
                if (m.WantsSlot)
                {
                    int g = c.Heroes.IndexOf(m.target);
                    if (g < 0) { g = c.Heroes.Count; c.Heroes.Add(m.target); }
                    Vector2 h = m.target.SimPosition;
                    a.Group = g; a.HX = h.x; a.HY = h.y;
                    a.Ring = m.StandOff;
                }
                m.crowdIndex = c.Agents.Count;
                c.Agents.Add(a);
            }
            MonsterCrowdRules.AssignSlots(c.Agents);
        }

        /// <summary>This monster's attack slot this frame (false: none, chase the hero's feet as before).</summary>
        /// `seek`: where to walk this frame (the slot, or a point round the hero on the way to it: MonsterCrowdRules.SeekPoint).
        bool CrowdSlot(out Vector2 slot, out Vector2 seek)
        {
            slot = seek = default(Vector2);
            if (crowd == null || crowdIndex < 0 || crowdIndex >= crowd.Agents.Count) return false;
            CrowdAgent a = crowd.Agents[crowdIndex];
            if (!a.HasSlot) return false;
            slot = new Vector2(a.SlotX, a.SlotY);
            float tx, ty;
            MonsterCrowdRules.SeekPoint(a, out tx, out ty);
            seek = new Vector2(tx, ty);
            return true;
        }

        /// <summary>Separation velocity (units / s) from the monsters around it.</summary>
        Vector2 Separation()
        {
            if (crowd == null || crowdIndex < 0 || crowdIndex >= crowd.Agents.Count) return Vector2.zero;
            float vx, vy;
            MonsterCrowdRules.Separation(crowd.Agents, crowdIndex, out vx, out vy);
            return new Vector2(vx, vy);
        }
    }
}
