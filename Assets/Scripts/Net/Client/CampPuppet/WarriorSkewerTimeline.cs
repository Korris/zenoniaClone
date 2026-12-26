using UnityEngine;
using E = ZenoniaProto.CampMotionMath.Ease;

namespace ZenoniaProto
{
    /// <summary>
    /// The Warrior's camp action (ChatGPT plan 5.3, 6.4 s): hold the skewer up, lower it to the fire, turn it, lean in, pull it back up, sniff
    /// with eyes closed, smile, return. Poses are offsets from the master painting (master px, y up, +x = towards the fire).
    /// Display px of the plan x 2 = master px (the master is drawn at 2x the shown size). The painted arm is already nearly straight (wrist
    /// 110 of 118 px reach), so "reach out 28 px" is done as a swing of the whole arm around the shoulder plus a little extension: the elbow
    /// keeps close to its painted bend (ChatGPT drew the joint overlaps for small turns: forearm +-6 deg, hand +-3 deg; near straight,
    /// 1 px of reach = ~3 deg of elbow, so Reach stays within +-3 px).
    /// </summary>
    public static class WarriorSkewerTimeline
    {
        public struct Pose
        {
            /// <summary>Swing = whole arm turn around the shoulder (deg, + = up), Reach = wrist further from the shoulder (master px, - = elbow
            /// bends more); skewer / head / ear turn in degrees (+ = counter-clockwise; the hero faces right, so - = down towards the fire).</summary>
            public float Swing, Reach, Skewer, Head, Ear;

            public Pose(float swing, float reach, float skewer, float head, float ear = 0f) { Swing = swing; Reach = reach; Skewer = skewer; Head = head; Ear = ear; }

            public static Pose Lerp(Pose a, Pose b, float t)
            {
                return new Pose(Mathf.LerpUnclamped(a.Swing, b.Swing, t), Mathf.LerpUnclamped(a.Reach, b.Reach, t), Mathf.LerpUnclamped(a.Skewer, b.Skewer, t),
                    Mathf.LerpUnclamped(a.Head, b.Head, t), Mathf.LerpUnclamped(a.Ear, b.Ear, t));
            }
        }

        struct Key { public float T; public Pose P; public E Ease; public Key(float t, Pose p, E e) { T = t; P = p; Ease = e; } }

        public const float Length = 6.4f;

        // Rest skewer = 28 deg up (the master). Numbers after ChatGPT's P4 review (docs/reference/character-camp/puppet-warrior-p4-review-chatgpt.txt):
        // arm -13.5 deg / skewer -19 at the fire, raise +5.5 deg / pull in 4 px / skewer +5, the wrist overshoots 1.5 deg and settles in 0.18 s.
        static readonly Key[] Keys =
        {
            new Key(0.00f, new Pose(0f, 0f, 0f, 0f), E.Linear),
            new Key(0.80f, new Pose(0f, 0f, 0f, 0f), E.Linear),            // looking at the food
            new Key(0.92f, new Pose(1.5f, -2f, 1f, 0f), E.Smooth),         // anticipation: pull back 2 px in 0.12 s (plan 11.2)
            new Key(1.65f, new Pose(-13.5f, 2f, -20.5f, -1f), E.Cubic),    // reach down to the fire, skewer about level (wrist overshoot)
            new Key(1.83f, new Pose(-13.5f, 2f, -19f, -1f), E.Smooth),     // wrist settles
            new Key(2.70f, new Pose(-13.5f, 2f, -19f, -1f), E.Linear),     // hold, wrist turning (Roll)
            new Key(3.40f, new Pose(-14.5f, 2.5f, -20f, -3f), E.Sine),     // a bit closer, head down 3 deg
            new Key(4.30f, new Pose(5.5f, -4f, 6.5f, -1f), E.OutCubic),    // pull back, skewer up to 33 deg (wrist overshoot)
            new Key(4.48f, new Pose(5.5f, -4f, 5f, -1f), E.Smooth),        // wrist settles
            new Key(4.85f, new Pose(5.5f, -4f, 5f, -4f), E.Sine),          // eyes shut, head tips to the food (sniff)
            new Key(5.45f, new Pose(5.5f, -4f, 5f, -2f), E.Smooth),        // smile (face + ears: WarriorExpression)
            new Key(6.40f, new Pose(0f, 0f, 0f, 0f), E.Sine),              // back to rest
        };

        /// <summary>Pose at time t of the action (0..Length); outside it = rest.</summary>
        public static Pose Sample(float t)
        {
            if (t <= 0f || t >= Length) return default(Pose);
            for (int i = 1; i < Keys.Length; i++)
            {
                if (t > Keys[i].T) continue;
                Key a = Keys[i - 1], b = Keys[i];
                float u = CampMotionMath.Apply(b.Ease, (t - a.T) / Mathf.Max(1e-4f, b.T - a.T));
                return Pose.Lerp(a.P, b.P, u);
            }
            return default(Pose);
        }

        /// <summary>Wrist turning the skewer over the fire, 1.65-2.70 s: +-5 deg, eased in and out so it starts and stops at zero.</summary>
        public static float Roll(float t)
        {
            if (t < 1.65f || t > 2.70f) return 0f;
            float u = (t - 1.65f) / 1.05f;
            return Mathf.Sin(u * Mathf.PI * 4f) * 4f * Mathf.Sin(u * Mathf.PI);
        }
    }
}
