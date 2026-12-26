using UnityEngine;
using Pose = ZenoniaProto.WarriorSkewerTimeline.Pose;

namespace ZenoniaProto
{
    /// <summary>
    /// Drives the Warrior camp puppet every frame on unscaled time (ChatGPT plan section 5): layer 1 = life (four-phase breath, head nod, blink,
    /// hair / tail / cape soft motion with chain delays, random ear twitches), layer 2 = the skewer action (WarriorSkewerTimeline, 1.5-4 s rest
    /// between rounds, +-5 % speed per round), layer 3 = the pick reaction (lift the skewer, look up, smile; blended from the current pose, no reset).
    /// Log, sword and legs never move. Numbers: master px (2x the plan's display px) and degrees.
    /// </summary>
    public sealed class WarriorCampPuppet : MonoBehaviour
    {
        const float ReactSeconds = 1.2f;
        static readonly Pose ReactPose = new Pose(8f, -3f, 10f, 3f); // ears now come from WarriorExpression (P4d)
        const float WristLag = 0.08f; // the skewer turn trails the arm by 80 ms (ChatGPT P4: 70-90 ms)

        CampPuppetRig rig;
        WarriorBackArm backArm; // left glove on the far knee (P4c)
        CampPuppetRig.Part torso, head, hair, earL, earR, eyes, mouth, blush, upper, fore, hand, tail, cape, collar;
        float clock, actionAt, speed = 1f, react = -1f, blinkAt, blinkStart = -9f, twitchAt, twitchStart = -9f;
        bool doubleBlink, twitchLeft;

        public static WarriorCampPuppet On(CampPuppetRig rig, float phase)
        {
            var m = rig.Root.gameObject.AddComponent<WarriorCampPuppet>();
            m.rig = rig;
            m.torso = rig["Torso"]; m.head = rig["Head"]; m.hair = rig["Hair"]; m.earL = rig["EarL"]; m.earR = rig["EarR"];
            m.eyes = rig["Eyes"]; m.mouth = rig["Mouth"]; m.blush = rig["Blush"];
            if (m.blush != null) m.blush.Image.color = new Color(1f, 1f, 1f, 0f); // blush off until the face asks (P4d) m.upper = rig["UpperArm"]; m.fore = rig["Forearm"]; m.hand = rig["Hand"];
            m.backArm = new WarriorBackArm(rig, rig.GroundX, rig.GroundY);
            m.tail = rig["Tail"]; m.cape = rig["Cape"]; m.collar = rig["Collar"];
            m.clock = phase * 10f; // heroes open at different phases (plan section 13)
            m.actionAt = m.clock + 0.6f + phase * 3f;
            m.blinkAt = m.clock + Random.Range(1f, 4f);
            m.twitchAt = m.clock + Random.Range(5f, 10f);
            return m;
        }

        /// <summary>The player picked the Warrior (plan section 14).</summary>
        public void React() { react = 0f; }

        void Update()
        {
            if (rig == null) return;
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            clock += dt;
            float t = clock;

            // layer 2: the skewer round (its clock pauses during the pick reaction, ChatGPT P4d)
            if (react >= 0f) actionAt += dt / speed;
            float at = (t - actionAt) * speed;
            if (at > WarriorSkewerTimeline.Length) { actionAt = t + Random.Range(1.5f, 4f); speed = Random.Range(0.95f, 1.05f); at = -1f; }
            Pose pose = WarriorSkewerTimeline.Sample(at);
            pose.Skewer = WarriorSkewerTimeline.Sample(at - WristLag * speed).Skewer;
            float roll = WarriorSkewerTimeline.Roll(at);
            WarriorExpression.Face face = WarriorExpression.Round(at);
            bool locked = WarriorExpression.Locked(at) || react >= 0f;

            // layer 3: the pick reaction, blended over whatever pose the action is in
            if (react >= 0f)
            {
                react += dt;
                                // ChatGPT P4: get ready 0.10 s (small dip), lift 0.25 s (small overshoot), hold the smile 0.45 s, back to the action pose 0.40 s
                float r = react, w;
                if (r < 0.10f) w = -0.06f * Mathf.Sin(r / 0.10f * Mathf.PI);
                else if (r < 0.35f) { float k = (r - 0.10f) / 0.25f; w = CampMotionMath.Apply(CampMotionMath.Ease.OutCubic, k) + 0.07f * Mathf.Sin(k * Mathf.PI); }
                else if (r < 0.80f) w = 1f;
                else w = 1f - CampMotionMath.Apply(CampMotionMath.Ease.Sine, (r - 0.80f) / 0.40f);
                pose = Pose.Lerp(pose, ReactPose, w);
                roll *= 1f - Mathf.Clamp01(w);
                face = WarriorExpression.Pick(r, face);
                if (r >= ReactSeconds) react = -1f;
            }

            Life(t, locked);
            Arm(pose, roll);
            backArm.Apply(at, react);
            if (head != null) head.Angle += pose.Head;
            if (earL != null) earL.Angle += face.EarL;
            if (earR != null) earR.Angle += face.EarR;
            int blink = Blink(t);
            if (eyes != null) eyes.Frame(!locked && face.Eyes == 0 ? blink : face.Eyes);
            if (mouth != null) mouth.Frame(face.Mouth);
            if (blush != null) blush.Image.color = new Color(1f, 1f, 1f, face.Blush);
            rig.Solve();
        }

        /// <summary>Layer 1: breath on the torso only (never scale the hero, plan 11.3), every soft part a little later than its parent (11.1).</summary>
        void Life(float t, bool locked)
        {
            float lift = 3.2f;
            float b = CampMotionMath.Breath(t / 3.5f);
            if (torso != null) { torso.Offset = new Vector2(0f, b * lift); torso.Angle = Mathf.Sin(t * Mathf.PI * 2f / 3.5f + 0.7f) * 0.6f; }
            float late = CampMotionMath.Breath((t - 0.11f) / 3.5f);
            if (collar != null) collar.Offset = new Vector2(0f, (late - b) * lift); // trails the shoulders by 0.11 s
            if (head != null) head.Angle = Mathf.Sin((t - 0.07f) * Mathf.PI * 2f / 4.2f) * 1.5f;
            if (hair != null)
            {
                float s = Mathf.Sin((t - 0.13f) * Mathf.PI * 2f / 3.8f);
                hair.Image.Deform(s * 1.2f, Mathf.Sin((t - 0.19f) * Mathf.PI * 2f / 3.8f) * 0.8f, new Vector2(s * 4f, (late - b) * 2f));
            }
            if (tail != null)
            {
                tail.Angle = Mathf.Sin(t * Mathf.PI * 2f / 4.6f) * 4f;
                tail.Image.Deform(Mathf.Sin((t - 0.25f) * Mathf.PI * 2f / 4.6f) * 4f, Mathf.Sin((t - 0.45f) * Mathf.PI * 2f / 4.6f) * 4f, Vector2.zero);
            }
            if (cape != null)
            {
                // the cape itself stays on the log (no parent): its shoulders are pulled up with the chest a little late, the free hem sways
                // 3 px, the part cut around the sword hilt is pinned (ChatGPT: never turn the whole cape)
                float shoulders = CampMotionMath.Breath((t - 0.05f) / 3.5f) * lift;
                cape.Image.Deform(0f, 0f, new Vector2(Mathf.Sin((t - 0.22f) * Mathf.PI * 2f / 5.2f) * 3f, 0f), new Vector2(0f, shoulders));
            }
            float tw = CampMotionMath.Twitch(t - twitchStart);
            if (locked) { tw = 0f; if (twitchAt < t + 1f) twitchAt = t + 1f; } // no random twitch over the acted face
            if (t >= twitchAt) { twitchStart = t; twitchLeft = Random.value < 0.5f; twitchAt = t + Random.Range(5f, 10f); }
            float amp = 5.5f;
            if (earL != null) { earL.Angle = twitchLeft ? tw * amp : tw * amp * 0.35f; earL.Image.Deform(Mathf.Sin((t - 0.1f) * 2.1f) * 1.5f, 0f, Vector2.zero); }
            if (earR != null) { earR.Angle = -(twitchLeft ? tw * amp * 0.35f : tw * amp); earR.Image.Deform(Mathf.Sin((t - 0.15f) * 2.1f) * 1.5f, 0f, Vector2.zero); }
        }

        /// <summary>Wrist follows the pose target by two-bone IK; the skewer is a child of the hand, so it never slides out of the grip.</summary>
        void Arm(Pose pose, float roll)
        {
            if (upper == null || fore == null || hand == null) return;
            Vector2 reach = hand.RestPivot - upper.RestPivot;
            Vector2 target = upper.RestPivot + CampPuppetRig.Rotate(reach, pose.Swing) * ((reach.magnitude + pose.Reach) / reach.magnitude);
            float u, f;
            CampMotionMath.ArmIK(upper.RestPivot, fore.RestPivot, hand.RestPivot, target, out u, out f);
            upper.Angle = u;
            fore.Angle = f;
            hand.Angle = pose.Skewer + roll - u - f;
        }

        /// <summary>Normal blink (plan 11.4): open, half at 45 ms, shut at 80, half at 125, open at 180; every 2.8-7 s, 10 % blink twice.</summary>
        int Blink(float t)
        {
            if (t >= blinkAt)
            {
                blinkStart = t;
                doubleBlink = !doubleBlink && Random.value < 0.1f;
                blinkAt = t + (doubleBlink ? 0.26f : Random.Range(2.8f, 7f));
            }
            float ms = (t - blinkStart) * 1000f;
            if (ms < 0f || ms >= 180f) return 0;
            return ms < 45f ? 0 : ms < 80f ? 1 : ms < 125f ? 2 : 1;
        }
    }
}
