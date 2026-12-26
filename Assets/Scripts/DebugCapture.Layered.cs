using System.Collections;
using System.IO;
using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// Shared capture helper: one named PNG in the shot folder at the end of the frame. (The `--record-layered` synthetic test-set capture
    /// that used to live here was removed with the human test sets, 22/12/2026.)
    /// </summary>
    public partial class DebugCapture
    {
        IEnumerator Shot(string name)
        {
            yield return new WaitForEndOfFrame();
            Save(Path.Combine(shotPath, name + ".png"));
            Debug.Log("[ZenoniaProto] layered shot " + name);
        }
    }
}
