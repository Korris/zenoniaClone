using System;
using System.Collections.Generic;
using UnityEngine;

namespace ZenoniaProto
{
    // Hand light and party streams. Each wearer plays the arrival on their own aura.
    public static class ClericBlessingLightFx
    {
        public const float CastMs = 2850f, RaiseMs = 110f, StreamFromMs = 1060f, StreamToMs = 1340f, HandLift = 25f, ChestLift = 9f;
        public const int MaxStreams = 8;

        public static void Cast(HeroController caster, List<HeroController> targets, float buffMs)
        {
            if (caster == null || !ClericBuffStatusLook.Ready) return;
            ClericLightLook.Pal p = ClericLightLook.Holy;
            var fx = ClericLightFx.Create("Blessing", caster.Position, caster, CastMs, ClericLightFx.DimFor(caster, null));
            fx.Upright(ClericLightLook.M(ClericLightLook.Core, p, ClericLightLook.Role.Flash), ClericLightFx.Band.Over, false, RaiseMs, 480f, 4f, 8f, 4f, 8f, 0.65f, new Vector2(0f, HandLift));
            LaunchAll(fx, caster, targets, true);
        }

        /// <summary>Streams to every ally (the caster receives at StreamFromMs), each target's receive burst + maintained status. Shared with Divine Aegis.</summary>
        public static void LaunchAll(ClericLightFx fx, HeroController caster, List<HeroController> targets, bool atk)
        {
            ClericCrestFx.Attach(fx, atk, targets);
            if (atk)
            {
                foreach (var hero in targets)
                {
                    if (hero == null) continue;
                    float dim = ClericLightFx.DimFor(caster, hero);
                    ClericBuffStatusFx.Ensure(hero, 1220f);
                    fx.At(1220f, f => ClericBuffReceiveFx.Receive(hero, true, dim));
                }
                return;
            }
            ClericBuffStatusLook.Set look = atk ? ClericBuffStatusLook.Atk : ClericBuffStatusLook.Def;
            int streams = 0;
            foreach (HeroController t in targets)
            {
                if (t == null) continue;
                float dimT = ClericLightFx.DimFor(caster, t);
                if (t == caster) { fx.At(StreamFromMs, f => ClericBuffReceiveFx.Receive(t, atk, dimT)); ClericBuffStatusFx.Ensure(t, ClericBuffStatusFx.HoldForCastMs); continue; }
                if (streams++ >= MaxStreams) { ClericBuffStatusFx.Ensure(t, StreamToMs); continue; } // crowd: no stream / burst past 8, only the status
                bool left = streams % 2 == 0;
                fx.At(StreamFromMs, f => Stream.Launch(caster, t, left, dimT, StreamToMs - StreamFromMs, look, h => ClericBuffReceiveFx.Receive(h, atk, dimT)));
                ClericBuffStatusFx.Ensure(t, ClericBuffStatusFx.HoldForCastMs);
            }
        }

        /// <summary>`n` sparks rising beside the body (left / right of the silhouette, never across the face). Also used by Heal, Guardian Spirit.</summary>
        public static void SideSparks(ClericLightFx f, int n, Color c, float life)
        {
            n = f.Count(n);
            for (int i = 0; i < n; i++)
            {
                float side = i % 2 == 0 ? 1f : -1f;
                Vector2 at = f.Anchor + new Vector2(side * UnityEngine.Random.Range(6f, 10f), UnityEngine.Random.Range(1f, 14f));
                f.Emit(true, at, new Vector2(side * UnityEngine.Random.Range(0f, 3f), UnityEngine.Random.Range(16f, 26f)), UnityEngine.Random.Range(1.5f, 2.3f),
                    new Color(c.r, c.g, c.b, 0.95f), life * UnityEngine.Random.Range(0.8f, 1.15f));
            }
        }

        /// <summary>One light stream from the caster's raised hand to an ally's chest: arcing light head + short ribbon in the buff's colours, `onLand` when it arrives.</summary>
        public sealed class Stream : MonoBehaviour
        {
            HeroController from, to;
            float age, side, flightMs;
            MeshRenderer head;
            TrailRenderer trail;
            Action<HeroController> onLand;

            public static void Launch(HeroController from, HeroController to, bool left, float dim, float flightMs, ClericBuffStatusLook.Set look, Action<HeroController> onLand)
            {
                if (from == null || to == null || Zone.Main == null) return;
                var go = new GameObject("ClericBuffStream");
                go.transform.SetParent(Zone.Main.Root, false);
                var s = go.AddComponent<Stream>();
                s.from = from; s.to = to; s.side = left ? 1f : -1f; s.flightMs = Mathf.Max(1f, flightMs); s.onLand = onLand;
                go.transform.position = s.At(0f);
                s.head = LightSkillAssets.Quad(go.transform, "Head", look.Head, false, FeelConfig.FxOrder - 12);
                s.head.transform.localScale = new Vector3(5f, 5f, 1f);
                bool own = ClericLightFx.TierOf(dim) == FxTier.Own;
                LightSkillAssets.Set(s.head, own ? 1f : 0.6f);
                s.trail = ClericAttackLightFx.MakeTrail(go.transform, own ? 2.4f : 1.3f, 0.15f, own ? 1f : 0.5f, look.P); // 0.06-0.12 H, 0.15 s tail (rule 9)
            }

            Vector3 At(float t)
            {
                Vector2 a = from.Position + new Vector2(0f, HandLift), b = to.Position + new Vector2(0f, ChestLift + 2f), d = b - a;
                Vector2 n = new Vector2(-d.y, d.x).normalized * side;
                Vector2 p = Vector2.Lerp(a, b, t) + n * Mathf.Sin(t * Mathf.PI) * Mathf.Min(14f, d.magnitude * 0.25f) + new Vector2(0f, Mathf.Sin(t * Mathf.PI) * 8f);
                return new Vector3(p.x, p.y, 0f);
            }

            void Update()
            {
                if (from == null || to == null) { Destroy(gameObject); return; }
                age += GameClock.Dt * 1000f;
                float t = Mathf.Clamp01(age / flightMs);
                if (t < 1f) { transform.position = At(t * t * (3f - 2f * t)); return; }
                if (head.enabled) { head.enabled = false; trail.emitting = false; transform.position = At(1f); if (onLand != null) onLand(to); }
                if (age > flightMs + 200f) Destroy(gameObject);
            }
        }
    }
}
