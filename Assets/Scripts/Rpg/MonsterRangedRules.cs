using System;

namespace ZenoniaProto.Rpg
{
    /// <summary>
    /// Optional ranged attack of a normal monster (MonsterDef.Ranged; null = melee). The monster stops once its target is within Range with a
    /// clear line, plays its ordinary windup and, when the windup ends, fires one straight projectile at where the target stands at that moment.
    /// Damage is the monster's normal Atk. Shared by client and server: changing a number means shipping both.
    /// </summary>
    public sealed class MonsterRangedProfile
    {
        /// <summary>Stops and shoots when the target is this close (world units, 16 = one tile).</summary>
        public float Range;
        /// <summary>Projectile speed, units per second.</summary>
        public float ProjectileSpeed;
        /// <summary>The projectile expires after flying this far (longer than Range, so backing straight away does not dodge it).</summary>
        public float MaxTravel;
        /// <summary>Side of the square hit box centred on the projectile.</summary>
        public float HitSize;
        /// <summary>0xRRGGBB tint of the projectile picture.</summary>
        public uint ColorRgb;
        /// <summary>Painted art, Resources/Sprites/fx/monster-shots/&lt;Sprite&gt;.png, drawn flying to screen-right; while the file is missing a small procedural quill is drawn.</summary>
        public string Sprite;

        /// <summary>Cliff Harpy (Lv 18): about 6 tiles of reach, a feather slow enough to sidestep (the hero walks about 60 units / s).</summary>
        public static readonly MonsterRangedProfile CliffHarpyFeather = new MonsterRangedProfile
            { Range = 100f, ProjectileSpeed = 130f, MaxTravel = 150f, HitSize = 6f, ColorRgb = 0xF2E3B0, Sprite = "cliff-harpy-feather" };

        /// <summary>Sand Wraith (Lv 27): throws a sand orb with a turquoise core (its art, cut from the attack sheet); a little slower and heavier than the feather.</summary>
        public static readonly MonsterRangedProfile SandWraithOrb = new MonsterRangedProfile
            { Range = 100f, ProjectileSpeed = 115f, MaxTravel = 150f, HitSize = 8f, ColorRgb = 0xE8C77A, Sprite = "sand-wraith-orb" };

        /// <summary>Taurus Moss Mushroom (Lv 5, C05): a pale green spore, slow enough to step aside (the hero walks about 60 units / s), 4 tiles of reach, a single bolt that leaves nothing on the ground.
        /// Sprite null = drawn as a particle comet (MonsterShotParticles), no painted picture (CLAUDE.md: skill / attack FX are particles, not sprites).</summary>
        public static readonly MonsterRangedProfile SporeShot = new MonsterRangedProfile
            { Range = 60f, ProjectileSpeed = 85f, MaxTravel = 96f, HitSize = 6f, ColorRgb = 0xB8E6A0, Sprite = null };

        /// <summary>Taurus Thorn Sprite (Lv 9, C09): a bright thorn seed, straight, not homing; a little faster than the spore and a longer reach (5 tiles).</summary>
        public static readonly MonsterRangedProfile ThornSeed = new MonsterRangedProfile
            { Range = 84f, ProjectileSpeed = 120f, MaxTravel = 124f, HitSize = 6f, ColorRgb = 0xC8F07A, Sprite = null };

        /// <summary>Taurus Amber Sporeling (Lv 9, Ancient Root Shrine Area 02): a pale gold glowing spore (part2 II: "bào tử phát sáng màu vàng nhạt"), straight, slow enough to sidestep, 4.5 tiles of reach.
        /// Sprite null = particle comet (MonsterShotParticles).</summary>
        public static readonly MonsterRangedProfile AmberSpore = new MonsterRangedProfile
            { Range = 72f, ProjectileSpeed = 95f, MaxTravel = 110f, HitSize = 6f, ColorRgb = 0xF6DE8A, Sprite = null };

        /// <summary>Libra Rogue Automaton (Lv 46, Clockwork Outskirts, 05/12/2026): a cyan energy orb from its arm cannon (ChatGPT design "bắn cầu năng lượng từ tay pháo"),
        /// straight, not homing, 5 tiles of reach, about as fast as the thorn seed so it can still be sidestepped.</summary>
        public static readonly MonsterRangedProfile CogCannonOrb = new MonsterRangedProfile
            { Range = 84f, ProjectileSpeed = 115f, MaxTravel = 124f, HitSize = 7f, ColorRgb = 0x8FE3F0, Sprite = null };

        /// <summary>Libra Veilbound Justicar (Lv 48, Hall of Judgement, 05/12/2026): "Soul Verdict", a purple magic blade (ChatGPT design "phóng một lưỡi ma thuật tím"), straight, not homing,
        /// 5.5 tiles of reach (she keeps her distance), as fast as the cog orb so it can still be sidestepped. Particle comet (Sprite null).</summary>
        public static readonly MonsterRangedProfile SoulVerdictBlade = new MonsterRangedProfile
            { Range = 88f, ProjectileSpeed = 115f, MaxTravel = 128f, HitSize = 7f, ColorRgb = 0xB98CF5, Sprite = null };

        /// <summary>Sagittarius Windveil Huntress (Lv 53, Galecrest Frontier, 05/12/2026): "Crescent Windshot", a wide hollow crescent blade of wind (ChatGPT design, its own look:
        /// HuntressWindshotFx), straight, not homing, 6 tiles of reach (she keeps her distance), a little faster than the seal but still sidestepped at the hero's walk; a wide hit box (the blade spans ~0.7 H).</summary>
        public static readonly MonsterRangedProfile CrescentWindshot = new MonsterRangedProfile
            { Range = 96f, ProjectileSpeed = 125f, MaxTravel = 140f, HitSize = 9f, ColorRgb = 0x50DCC0, Sprite = null };

        /// <summary>Sagittarius Astral Quillkeeper (Lv 55, Celestial Archery Grounds, 05/12/2026): "Astral Needle", a long thin metal needle with a copper-orange core (ChatGPT design, its own look:
        /// AstralNeedleShotFx), dead straight, no spin, the fastest monster shot so far but thin (small hit box), 7 tiles of reach (it keeps its distance).</summary>
        public static readonly MonsterRangedProfile AstralNeedle = new MonsterRangedProfile
            { Range = 108f, ProjectileSpeed = 150f, MaxTravel = 156f, HitSize = 6f, ColorRgb = 0xF09A4A, Sprite = null };

        /// <summary>Sagittarius boss Asterion, the Celestial Ballista (Lv 57, Celestial Archery Grounds, 05/12/2026): its plain attack, one heavy ballista bolt (metal head, V tail; AsterionBoltShotFx),
        /// straight, a wide hit box, 7.5 tiles of reach from its post in the court, still slow enough to sidestep at a walk.</summary>
        public static readonly MonsterRangedProfile AsterionBolt = new MonsterRangedProfile
            { Range = 120f, ProjectileSpeed = 130f, MaxTravel = 176f, HitSize = 10f, ColorRgb = 0xE7B65C, Sprite = null };

        /// <summary>Cancer Moon Eel (Lv 25, Lunar Reef Temple, 05/12/2026): "Pearl Pulse", a chain of three HOLLOW elliptical water-pressure rings, no solid core (ChatGPT design, its own look:
        /// PearlPulseShotFx), straight, the rings breathe as they fly, 6 tiles / s, 7 tiles of reach; the cluster is ~1.2 tiles long, so a wider hit box than a bolt.</summary>
        public static readonly MonsterRangedProfile PearlPulse = new MonsterRangedProfile
            { Range = 112f, ProjectileSpeed = 96f, MaxTravel = 150f, HitSize = 9f, ColorRgb = 0xF5E6CB, Sprite = null };

        /// <summary>XIII Memory Devourer (Lv 90, Ruins of the First World, 06/12/2026): "Memory Shard", a solid distorted rhombus of mirror glass ~0.65 H long that spins as it flies and
        /// shatters into 5-7 mirror chips on a hit (ChatGPT design: a reflective solid object, not an orb / beam / arrow; MemoryShardShotFx), straight, 7 tiles of reach, 9 tiles / s.</summary>
        public static readonly MonsterRangedProfile MemoryShard = new MonsterRangedProfile
            { Range = 112f, ProjectileSpeed = 144f, MaxTravel = 156f, HitSize = 8f, ColorRgb = 0xD6CFD4, Sprite = null };

        /// <summary>XIII Chronicle Guardian (Lv 90, Nullstar Wastes, 06/12/2026): "Erased Scripture", a glowing strip of glyphs 1.1 H long, 0.35 H wide; the glyphs at its tail vanish one by one
        /// as the head flies on, a hit breaks three glyphs loose and erases them from the middle out (ChatGPT design: no spiral tail / orb / arrow / laser; ErasedScriptureShotFx), straight,
        /// 8 tiles of reach, 7 tiles / s (slower than the shard, a long hit box).</summary>
        public static readonly MonsterRangedProfile ErasedScripture = new MonsterRangedProfile
            { Range = 124f, ProjectileSpeed = 112f, MaxTravel = 170f, HitSize = 10f, ColorRgb = 0xC28592, Sprite = null };

        /// <summary>Aries Pyrewing Moth (Lv 70, Embermaw Caldera, 07/12/2026): "Ember Clot", a SOLID lumpy clot of glowing coal ~0.42 H (dark crust, orange cracks) that tumbles as it
        /// flies with a short black smoke tail, breaking into embers on a hit (ChatGPT design: hot matter, not magic energy; EmberClotShotFx), straight, 6 tiles / s, 6.5 tiles of reach.</summary>
        public static readonly MonsterRangedProfile EmberClot = new MonsterRangedProfile
            { Range = 104f, ProjectileSpeed = 96f, MaxTravel = 144f, HitSize = 8f, ColorRgb = 0xF08A3A, Sprite = null };
    }

    public enum MonsterShotEnd { Flying, Hit, Wall, Expired }

    /// <summary>Engine-free rules of a monster's ranged attack: when to stop and shoot, and how its projectile flies (dotnet-tested).</summary>
    public static class MonsterRangedRules
    {
        /// <summary>Sampling step of the line of sight and of the flight (a tile is 16 units, a hero box 10 x 8).</summary>
        public const float StepUnits = 2f;

        /// <summary>True when the shooter at (ax, ay) should stop and wind up: the target (bx, by) is within range and no solid tile lies between
        /// them (otherwise it keeps walking closer, like a melee monster, instead of shooting a wall).</summary>
        public static bool ShouldShoot(MonsterRangedProfile p, float ax, float ay, float bx, float by, Func<float, float, bool> solidAt)
        {
            float dx = bx - ax, dy = by - ay;
            return dx * dx + dy * dy <= p.Range * p.Range && ClearLine(ax, ay, bx, by, solidAt);
        }

        public static bool ClearLine(float ax, float ay, float bx, float by, Func<float, float, bool> solidAt)
        {
            float dx = bx - ax, dy = by - ay;
            float dist = (float)Math.Sqrt(dx * dx + dy * dy);
            int steps = Math.Max(1, (int)Math.Ceiling(dist / StepUnits));
            for (int i = 1; i <= steps; i++)
                if (solidAt(ax + dx * i / steps, ay + dy * i / steps)) return false;
            return true;
        }

        /// <summary>
        /// Flies the projectile `dist` further along (dirX, dirY) (unit vector) in sub-steps, so a slow tick cannot carry it through a hero or a
        /// thin wall. Stops at the first thing met, in this order per sub-step: a solid tile, a target (`hitAt`), the end of MaxTravel.
        /// </summary>
        public static MonsterShotEnd Advance(ref float x, ref float y, float dirX, float dirY, float dist, ref float travelled, float maxTravel,
            Func<float, float, bool> solidAt, Func<float, float, bool> hitAt)
        {
            int steps = Math.Max(1, (int)Math.Ceiling(dist / StepUnits));
            float step = dist / steps;
            for (int i = 0; i < steps; i++)
            {
                x += dirX * step; y += dirY * step; travelled += step;
                if (solidAt(x, y)) return MonsterShotEnd.Wall;
                if (hitAt != null && hitAt(x, y)) return MonsterShotEnd.Hit;
                if (travelled >= maxTravel) return MonsterShotEnd.Expired;
            }
            return MonsterShotEnd.Flying;
        }

        /// <summary>The projectile's square (side `size`, centred on px, py) overlaps a y-up box (bottom-left boxX, boxY).</summary>
        public static bool Touches(float px, float py, float size, float boxX, float boxY, float boxW, float boxH)
        {
            float h = size * 0.5f;
            return px + h > boxX && px - h < boxX + boxW && py + h > boxY && py - h < boxY + boxH;
        }
    }
}
