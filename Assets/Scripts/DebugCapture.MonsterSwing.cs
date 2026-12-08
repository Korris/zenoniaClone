using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace ZenoniaProto
{
    public partial class DebugCapture
    {
        /// <summary>
        /// --record-frames SECONDS [--record-every N] (with the usual --class / --map / --tp / --dummies / --dummy-types / --god, --shot-path FOLDER): fixed
        /// 60 fps game time, every Nth frame (default 2 = 30 fps) to FOLDER/frame_00000.png, then quit. Each saved frame logs the nearest monster's state so a
        /// swing can be read frame by frame (05/12/2026, monster swing trail check). Add --monster-swing-legacy for the old pacing (before / after).
        /// </summary>
        static bool RecordFramesRequested() { return Array.IndexOf(Environment.GetCommandLineArgs(), "--record-frames") >= 0; }

        IEnumerator RecordFrames()
        {
            string[] a = Environment.GetCommandLineArgs();
            float seconds; if (!float.TryParse(Arg(a, "--record-frames"), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out seconds)) seconds = 4f;
            int every; if (!int.TryParse(Arg(a, "--record-every") ?? "2", out every) || every < 1) every = 2;
            Directory.CreateDirectory(shotPath);
            Time.captureFramerate = 60;
            int total = Mathf.CeilToInt(seconds * 60f), saved = 0;
            for (int frame = 0; frame < total; frame++)
            {
                yield return new WaitForEndOfFrame();
                if (frame % every != 0) continue;
                Save(Path.Combine(shotPath, "frame_" + saved.ToString("00000") + ".png"));
                Monster m = NearestMonster();
                Debug.Log("[ZenoniaProto] recframe " + saved + " t=" + (frame / 60f).ToString("F3") + (m != null ? " monster=" + m.Type + " state=" + m.NetStateCode + " snap=" + (m.ToSnap().AttackBits & 7) : ""));
                saved++;
            }
            Time.captureFramerate = 0;
            Application.Quit();
        }

        static Monster NearestMonster()
        {
            HeroController h = GameSession.Hero;
            Monster best = null; float bd = float.MaxValue;
            foreach (Monster m in Monster.All)
            {
                if (m == null || m.IsDying) continue;
                float d = h != null ? Vector2.Distance(m.Feet, h.Position) : 0f;
                if (d < bd) { bd = d; best = m; }
            }
            return best;
        }
    }
}
