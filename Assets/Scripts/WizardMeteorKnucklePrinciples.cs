using System;
using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// Meteor Knuckle V4 animation principles (12/2026, user: "làm lại skill meteor knuckle" + Anticipation / Squash &amp; Stretch / Follow-through /
    /// Timing). Each principle has a live switch so they can be compared in game. TEST BUILDS ONLY (never in release: all on, no keys, no label):
    ///   Insert = Anticipation, Delete = Squash &amp; Stretch, End = Follow-through, Backslash = Hit-stop (F1-F12 are all taken).
    ///   Command line: --mk-anticip 0|1 --mk-squash 0|1 --mk-follow 0|1 --mk-hitstop 0|1 (captures), --mk-hud shows the label from the start.
    /// A tiny ON / OFF label (top-left) shows once a key / flag was used.
    /// </summary>
    public sealed class WizardMeteorKnucklePrinciples : MonoBehaviour
    {
        public static bool Anticipation = true, SquashStretch = true, FollowThrough = true, HitStop = true;
        static bool hud;
        static GUIStyle style;

        /// <summary>Last Meteor Knuckle hit-stop (Time.unscaledTime): no second freeze within 0.5 s (spamming must not stutter).</summary>
        static float lastStopAt = -99f;
        const float HitStopMs = 75f, HitStopGapS = 0.5f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            ReadArgs();
            if (ReleaseBuild.IsRelease || NetMode.IsHeadless) return;
            var go = new GameObject("MeteorKnucklePrinciples");
            go.hideFlags = HideFlags.HideInHierarchy;
            DontDestroyOnLoad(go);
            go.AddComponent<WizardMeteorKnucklePrinciples>();
        }

        static void ReadArgs()
        {
            if (ReleaseBuild.IsRelease) return;
            string[] a = Environment.GetCommandLineArgs();
            for (int i = 0; i < a.Length; i++)
            {
                bool next = i + 1 < a.Length, on = next && a[i + 1] != "0";
                switch (a[i])
                {
                    case "--mk-anticip": if (next) Anticipation = on; hud = true; break;
                    case "--mk-squash": if (next) SquashStretch = on; hud = true; break;
                    case "--mk-follow": if (next) FollowThrough = on; hud = true; break;
                    case "--mk-hitstop": if (next) HitStop = on; hud = true; break;
                    case "--mk-hud": hud = true; break;
                }
            }
        }

        void Update()
        {
            if (Input.GetKeyDown(KeyCode.Insert)) { Anticipation = !Anticipation; hud = true; }
            if (Input.GetKeyDown(KeyCode.Delete)) { SquashStretch = !SquashStretch; hud = true; }
            if (Input.GetKeyDown(KeyCode.End)) { FollowThrough = !FollowThrough; hud = true; }
            if (Input.GetKeyDown(KeyCode.Backslash)) { HitStop = !HitStop; hud = true; }
        }

        void OnGUI()
        {
            if (!hud) return;
            if (style == null) style = new GUIStyle(GUI.skin.label) { fontSize = 12, richText = true };
            string text = "<b>Meteor Knuckle</b>  " + Item("Ins", "Anticip", Anticipation) + "  " + Item("Del", "Squash", SquashStretch) + "  "
                          + Item("End", "Follow", FollowThrough) + "  " + Item("\\", "HitStop", HitStop);
            GUI.color = new Color(0f, 0f, 0f, 0.55f);
            GUI.DrawTexture(new Rect(6f, 46f, 470f, 20f), Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.Label(new Rect(10f, 47f, 470f, 20f), text, style);
        }

        static string Item(string key, string name, bool on)
        {
            return key + " " + name + " <color=" + (on ? "#9BE37A>ON" : "#FF8A7A>OFF") + "</color>";
        }

        /// <summary>Timing: a 75 ms freeze on the Meteor Knuckle impact (own cast, offline: GameClock.HitStop), never twice within 0.5 s.</summary>
        public static void TryHitStop(bool local)
        {
            if (!HitStop || !local || !FeelConfig.FxOn) return;
            float now = Time.unscaledTime;
            if (now - lastStopAt < HitStopGapS) { lastStopAt = now; return; }   // spamming: the gap restarts, no stutter
            lastStopAt = now;
            GameClock.HitStop(AutoBattle.On ? HitStopMs * 0.7f : HitStopMs);
        }
    }
}
