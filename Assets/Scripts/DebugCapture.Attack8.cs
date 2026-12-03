using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace ZenoniaProto
{
    public partial class DebugCapture
    {
        /// <summary>
        /// --record-attack8 (with --class CLS, --shot-path FOLDER, optional --zoom N): fixed 60 fps, the hero faces each of the 8 view
        /// directions in turn (FaceDir8), stands 20 frames, then presses attack once (no monster: the slash whiffs) and the next 40 frames are
        /// saved as d&lt;dir&gt;_f&lt;nn&gt;.png (nn = frames after the press), plus d&lt;dir&gt;_idle.png. Frame-exact attack sheets for checks
        /// (v6 Warrior layered test skin, 01/12/2026: Tools/build-warrior-v6-layered-skin.py).
        /// </summary>
        IEnumerator RecordAttack8()
        {
            Time.captureFramerate = 60;
            Directory.CreateDirectory(shotPath);
            HeroController hero = GameSession.Hero;
            hero.God = true;
            hero.Teleport(tpTile.x >= 0 ? FrostHollowMap.TileFeet(tpTile.x, tpTile.y, 2f) : FrostHollowMap.TileFeet(40, 30, 2f), 0);
            Camera.main.orthographicSize = zoom > 0f ? zoom : 30f;
            int pressAt = -1, frame = 0;
            InputAdapter.BotPressed = k => k == GameKey.Attack && frame == pressAt;
            for (int d = 0; d < 8; d++)
            {
                // nothing to lock on or turn towards, nothing in the shot (like DebugCapture.Compare.cs)
                foreach (Monster m in new System.Collections.Generic.List<Monster>(Monster.All)) Destroy(m.gameObject);
                for (int i = 0; i < 20; i++) { hero.FaceDir8(d); frame++; yield return new WaitForEndOfFrame(); }
                Save(Path.Combine(shotPath, "d" + d + "_idle.png"));
                pressAt = frame + 1;
                for (int i = 0; i < 40; i++)
                {
                    frame++;
                    if (i % 10 == 0) foreach (Monster m in new System.Collections.Generic.List<Monster>(Monster.All)) Destroy(m.gameObject);
                    yield return new WaitForEndOfFrame();
                    Save(Path.Combine(shotPath, "d" + d + "_f" + i.ToString("D2") + ".png"));
                }
            }
            Debug.Log("[ZenoniaProto] recorded attack8");
            Application.Quit();
        }

        static bool Attack8Requested() { return Array.IndexOf(Environment.GetCommandLineArgs(), "--record-attack8") >= 0; }
    }
}
