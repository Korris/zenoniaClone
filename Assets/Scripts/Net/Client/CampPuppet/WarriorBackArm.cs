using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// The Warrior's left arm resting on the far knee (ChatGPT P4c, zip-v2 README + BackArmMotion.csv). The shoulder rides 65 % of the chest
    /// (breath / tilt) plus a small keyed offset; the fingertips stay locked on the knee at F = (518, 414) master px, so the wrist target is
    /// F - R(glove) * (33, 36) and a two-bone IK bends the elbow (elbow kept on its painted side). The glove's absolute turn = the keyed angle.
    /// Master px, y up in rig space; image px in the keys (dx right, dy down).
    /// </summary>
    public sealed class WarriorBackArm
    {
        static readonly Vector2 Fingertip = new Vector2(518f, 414f), GloveToTip = new Vector2(33f, 36f);
        const float ChestShare = 0.65f;

        // time, shoulder dx, dy (image px), glove deg (+ = counter-clockwise): ChatGPT's BackArmMotion.csv
        static readonly float[,] Idle =
        {
            { 0f, 0f, 0f, 0f }, { 0.8f, 0f, 0f, 0f }, { 1.65f, 0.6f, 0.7f, -0.35f }, { 2.7f, 0.4f, 0.5f, -0.2f }, { 3.4f, 0.9f, 1f, -0.55f },
            { 4.3f, -0.3f, -0.6f, 0.3f }, { 4.85f, -0.4f, -0.8f, 0.45f }, { 5.45f, 0f, 0.25f, -0.15f }, { 6.4f, 0f, 0f, 0f },
        };
        static readonly float[,] React =
        {
            { 0f, 0f, 0f, 0f }, { 0.14f, 0.3f, 0.5f, -0.3f }, { 0.36f, -0.5f, -1.4f, 0.8f }, { 0.62f, -0.25f, -0.7f, 0.4f },
            { 0.82f, 0.15f, 0.35f, -0.2f }, { 1.2f, 0f, 0f, 0f },
        };

        readonly CampPuppetRig.Part torso, shoulder, fore, hand;
        readonly Vector2 tip;

        public WarriorBackArm(CampPuppetRig rig, float groundX, float groundY)
        {
            torso = rig["Torso"]; shoulder = rig["ArmBack"]; fore = rig["ForearmBack"]; hand = rig["HandBack"];
            tip = new Vector2(Fingertip.x - groundX, groundY - Fingertip.y);
        }

        public bool Ready { get { return torso != null && shoulder != null && fore != null && hand != null; } }

        /// <summary>actionT = time in the skewer round (outside 0..6.4 = rest), reactT = time in the pick reaction (&lt; 0 = none).</summary>
        public void Apply(float actionT, float reactT)
        {
            if (!Ready) return;
            Vector4 k = Sample(Idle, actionT);
            if (reactT >= 0f) k += Sample(React, reactT);
            // the shoulder (child of the torso) follows only 65 % of the chest: take back 35 % of the torso's lift, add the keyed offset
            shoulder.Offset = -torso.Offset * (1f - ChestShare) + new Vector2(k.x, -k.y);
            // wrist target in the torso's rest frame (the IK works on rest positions)
            Vector2 wristWorld = tip - CampPuppetRig.Rotate(new Vector2(GloveToTip.x, -GloveToTip.y), k.z);
            Vector2 torsoPos = torso.RestPivot + torso.Offset;
            Vector2 target = torso.RestPivot + CampPuppetRig.Rotate(wristWorld - torsoPos, -torso.Angle);
            Vector2 off = shoulder.Offset;
            float u, f;
            CampMotionMath.ArmIK(shoulder.RestPivot + off, fore.RestPivot + off, hand.RestPivot + off, target, out u, out f);
            shoulder.Angle = u;
            fore.Angle = f;
            hand.Angle = k.z - torso.Angle - u - f; // the glove keeps its own absolute turn
        }

        /// <summary>Smoothstep between keys (ChatGPT: "nội suy smoothstep"); x, y = shoulder px, z = glove deg.</summary>
        static Vector4 Sample(float[,] keys, float t)
        {
            int n = keys.GetLength(0);
            if (t <= keys[0, 0] || t >= keys[n - 1, 0]) return Vector4.zero;
            for (int i = 1; i < n; i++)
            {
                if (t > keys[i, 0]) continue;
                float s = CampMotionMath.Apply(CampMotionMath.Ease.Smooth, (t - keys[i - 1, 0]) / (keys[i, 0] - keys[i - 1, 0]));
                return new Vector4(Mathf.Lerp(keys[i - 1, 1], keys[i, 1], s), Mathf.Lerp(keys[i - 1, 2], keys[i, 2], s), Mathf.Lerp(keys[i - 1, 3], keys[i, 3], s), 0f);
            }
            return Vector4.zero;
        }
    }
}
