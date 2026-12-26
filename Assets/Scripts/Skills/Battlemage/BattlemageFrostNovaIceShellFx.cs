using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// BM03 Frost Nova, the frozen monster (board phase 3 "Tinh thể băng mọc quanh quái" / phase 4 "băng vụn biến mất"): a faceted ice crystal
    /// shell (mask bm-frost-nova/ice-crystal-shell, Tools/battlemage-frost-nova-moon-prison-masks.py) grows round the monster for the freeze time,
    /// the monster stays visible through it; frost pool + small shards at its feet; at the thaw the shell dissolves and shatters into glittering
    /// chips. Sized from the monster's hit box, y-sorted just over that monster (a hero in front of it still covers it). Vanishes at once when the
    /// monster dies inside it. Bosses are only slowed (StatusRules.ForBoss): a short frost puff instead (Chill).
    /// </summary>
    public static class BattlemageFrostNovaIceShellFx
    {
        public const int MaxShells = 8;
        const string ShellMask = "bm-frost-nova/ice-crystal-shell";
        const float ShatterMs = 260f;

        /// <summary>Ice shell on `m` from `t0` (ms after the burst) until `freezeMs` after the burst, then the shatter.</summary>
        public static void Encase(Monster m, float t0, float freezeMs, float dim)
        {
            float H = BattlemageLook.H;
            Rect box = m.Box;
            float w = Mathf.Max(box.width * 1.5f, 0.75f * H), h = Mathf.Max(box.height * 1.35f, w * 1.1f), end = freezeMs;
            ClericLightLook.Pal ice = BattlemageFrostNovaFx.Ice;
            Vector2 feet = m.Feet;
            var fx = ClericLightFx.Create("BmNovaShell", feet, null, end + ShatterMs, dim).OverAt(GameConfig.OrderBase(feet.y) + 12);
            Material shell = SkillLightMaterials.M(ShellMask, ice, ClericLightLook.Role.Glyph), shard = BattlemageLook.Glyph(ElementLightLook.IceShard, ice);
            fx.Ground(BattlemageLook.Fill(ice), t0, end, 0.6f * w, 1.3f * w, 0.9f).Env(80f, 150f).Kind(LayerKind.Glow)
              .Ground(BattlemageLook.M(ElementLightLook.Snowflake, ice, ClericLightLook.Role.Glyph), t0, end, 0.4f * w, 0.9f * w, 0.4f, ClericLightFx.Squash, 15f, 2).Env(80f, 150f).Kind(LayerKind.Detail)
              .Upright(shell, ClericLightFx.Band.Over, true, t0, end, 0.4f * w, w, 0.3f * h, h, 0.85f, new Vector2(0f, -1f), 0).Pop(160f).DissolveOut(150f)
              .Upright(BattlemageLook.Flash(ice), ClericLightFx.Band.Over, false, t0, t0 + 220f, 0.3f * w, 1.1f * w, 0.3f * w, 1.1f * w, 0.7f, new Vector2(0f, 0.45f * h), 2);
            for (int k = 0; k < 2; k++)                                     // two small shards leaning out at the shell's foot
            {
                float side = k == 0 ? -1f : 1f;
                fx.Upright(shard, ClericLightFx.Band.Over, true, t0 + 30f + 20f * k, end, 0.08f * w, 0.16f * w, 0.1f * h, 0.38f * h, 0.9f, new Vector2(side * 0.48f * w, -1.5f), 1)
                  .Turn(-side * 24f).Pop(120f).DissolveOut(150f).Kind(LayerKind.Detail);
            }
            for (int k = 0; k < 5; k++)                                     // shatter: chips fly off the shell
            {
                Vector2 dir = BattlemageLook.Dir(25f + k * 32f + Random.Range(-8f, 8f));
                fx.Upright(shard, ClericLightFx.Band.Over, false, end, end + ShatterMs, 0.1f * w, 0.08f * w, 0.22f * h, 0.15f * h, 0.9f, new Vector2(0f, 0.5f * h), 3)
                  .Turn(Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 90f).Move(dir * 0.9f * w).Env(0f, 180f);
            }
            Color chip = ice.Light, glitter = BattlemageLook.A(BattlemageFrostNovaFx.Arcane.Light, 0.9f);
            fx.At(t0, f => f.Puff(true, feet + new Vector2(0f, 0.4f * h), 5, 0.45f * w, 6f, 1.5f, 2.5f, chip, 0.45f))
              .At(end, f => f.Ring(true, feet + new Vector2(0f, 0.45f * h), 9, 1.5f * w, 1.5f, 3f, chip, 0.4f))
              .At(end, f => f.Puff(true, feet + new Vector2(0f, 0.3f * h), 6, 0.5f * w, 14f, 1.2f, 2.2f, glitter, 0.6f));
            for (float ms = t0 + 100f; ms < end; ms += 100f)                // the monster died inside the shell: the shell goes with it
                fx.At(ms, f => { if (f != null && (m == null || m.IsDying)) Object.Destroy(f.gameObject); });
        }

        /// <summary>A boss caught by the nova is slowed, not frozen: a short frost pool + snow puff at its feet.</summary>
        public static void Chill(Monster m, float dim)
        {
            float H = BattlemageLook.H;
            Vector2 feet = m.Feet;
            float w = Mathf.Max(m.Box.width * 1.4f, H);
            ClericLightLook.Pal ice = BattlemageFrostNovaFx.Ice;
            var fx = ClericLightFx.Create("BmNovaChill", feet, null, 700f, dim);
            fx.Ground(BattlemageLook.Fill(ice), 60f, 700f, 0.6f * w, 1.2f * w, 0.9f).Env(60f, 300f).Kind(LayerKind.Glow)
              .Ground(BattlemageLook.M(ElementLightLook.Snowflake, ice, ClericLightLook.Role.Glyph), 60f, 700f, 0.4f * w, 0.9f * w, 0.5f, ClericLightFx.Squash, 30f, 2).Env(60f, 300f)
              .At(60f, f => f.Puff(true, feet + new Vector2(0f, 0.5f * H), 8, 0.5f * w, 8f, 1.5f, 2.5f, ice.Light, 0.5f));
        }
    }
}
