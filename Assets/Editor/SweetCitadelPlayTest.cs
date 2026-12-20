#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace ZenoniaProto.EditorTools
{
    /// <summary>One-click Editor Play Mode entry for the Sweet Citadel Warrior lion visual test.</summary>
    [InitializeOnLoad]
    public static class SweetCitadelPlayTest
    {
        const string PendingKey = "Zenonia.PlayTest.SweetCitadelWarriorLion";

        static SweetCitadelPlayTest()
        {
            EditorApplication.playModeStateChanged += state =>
            {
                if (state == PlayModeStateChange.EnteredEditMode) EditorPrefs.DeleteKey(PendingKey);
            };
        }

        [MenuItem("Zenonia/Play Test/Sweet Citadel 1 - Warrior Lion")]
        static void PlaySweetCitadelWarriorLion()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("[ZenoniaProto] Stop Play Mode before starting the Sweet Citadel test.");
                return;
            }
            EditorPrefs.SetBool(PendingKey, true);
            EditorApplication.isPlaying = true;
        }
    }
}
#endif
