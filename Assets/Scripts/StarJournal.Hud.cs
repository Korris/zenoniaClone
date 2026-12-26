using System.Collections.Generic;
using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// While the journal is open the book is the only thing on the map (ChatGPT review R1, G01): every other root canvas is switched off
    /// and every other child of the shared UI canvas is faded out with a CanvasGroup (their windows keep their own open state), then all
    /// of it comes back exactly as it was when the book closes. The dev FPS line is IMGUI and stays (not in release builds).
    /// </summary>
    public sealed partial class StarJournal
    {
        readonly List<Canvas> hiddenCanvases = new List<Canvas>();
        readonly List<CanvasGroup> fadedGroups = new List<CanvasGroup>();
        readonly List<float> fadedAlpha = new List<float>();
        readonly List<bool> fadedBlocks = new List<bool>();

        void HideHud()
        {
            ShowHud();
            if (AstralJournalArt.UsesE) return; // music box / portrait notebook: the HUD and the map stay in view around it (the overlay blocks taps, sorts above every HUD canvas)
            Canvas shared = overlay.parent != null ? overlay.parent.GetComponentInParent<Canvas>() : null;
            foreach (Canvas c in FindObjectsByType<Canvas>(FindObjectsSortMode.None))
                if (c.isRootCanvas && c != shared && c.enabled) { c.enabled = false; hiddenCanvases.Add(c); }
            if (shared == null) return;
            foreach (Transform child in shared.transform)
            {
                if (child == overlay || !child.gameObject.activeSelf) continue;
                CanvasGroup g = child.GetComponent<CanvasGroup>() ?? child.gameObject.AddComponent<CanvasGroup>();
                fadedGroups.Add(g); fadedAlpha.Add(g.alpha); fadedBlocks.Add(g.blocksRaycasts);
                g.alpha = 0f; g.blocksRaycasts = false;
            }
        }

        void ShowHud()
        {
            foreach (Canvas c in hiddenCanvases) if (c != null) c.enabled = true;
            hiddenCanvases.Clear();
            for (int i = 0; i < fadedGroups.Count; i++)
                if (fadedGroups[i] != null) { fadedGroups[i].alpha = fadedAlpha[i]; fadedGroups[i].blocksRaycasts = fadedBlocks[i]; }
            fadedGroups.Clear(); fadedAlpha.Clear(); fadedBlocks.Clear();
        }
    }
}
