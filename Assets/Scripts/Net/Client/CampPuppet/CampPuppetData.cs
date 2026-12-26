using System;
using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// The cut of a camp puppet, written by Tools/build-camp-puppet-warrior.py next to the part PNGs
    /// (Resources/Sprites/character-camp/puppet-&lt;hero&gt;/rig.json). All coordinates are master-painting px, origin top-left, y down
    /// (the master is CCP_WAR_Master.png, 768 x 768). Parts are listed in drawing order, back to front.
    /// </summary>
    [Serializable]
    public sealed class CampPuppetData
    {
        /// <summary>Ground point (the hero's 0.5, 0.1 spot in the old sheet) and the height of the painted hero above it.</summary>
        public float groundX, groundY, figure;
        public CampPuppetPartData[] parts;

        public static CampPuppetData Load(string folder)
        {
            TextAsset json = Resources.Load<TextAsset>(folder + "rig");
            if (json == null) return null;
            try { return JsonUtility.FromJson<CampPuppetData>(json.text); }
            catch (Exception e) { Debug.LogWarning("[ZenoniaProto] bad puppet rig " + folder + ": " + e.Message); return null; }
        }
    }

    [Serializable]
    public sealed class CampPuppetPartData
    {
        public string name, file, parent;
        /// <summary>Box of one frame in the master (top-left x, y, size w, h) and the joint the part turns around.</summary>
        public float x, y, w, h, pivotX, pivotY;
        /// <summary>Soft parts: where the tip is (master px) and the bend grid; rigid parts leave cols = rows = 1.</summary>
        public float tipX, tipY;
        public int cols = 1, rows = 1;
        /// <summary>Optional box (master px) the bend must not move (pinX1 &lt;= pinX0 = none).</summary>
        public float pinX0, pinY0, pinX1, pinY1;
        /// <summary>State strips (eyes, mouth): number of equal frames side by side in the PNG.</summary>
        public int frames = 1;
    }
}
