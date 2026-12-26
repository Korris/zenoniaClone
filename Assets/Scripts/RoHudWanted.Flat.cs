using UnityEngine;
using UnityEngine.UI;

namespace ZenoniaProto
{
    /// <summary>
    /// RoHudWanted, flat PC kit (mockup hud-flat-pc-r3-chatgpt.png): a slim cream bar (e09-25, "^" painted at its left end) under the offline pill:
    /// the boss face and "WANTED". The painted "^" is the fold button (slides the bar off to the right, same fold as the other looks: .CollapseTab.cs,
    /// remembered in PlayerPrefs "flat-hud-wanted-folded"; shown by default), a tap on the bar opens the Wanted board, the "Respawns" pill hangs
    /// under it while the boss is down. The boss name / level / map the other looks print are not on the mockup: kept as hidden texts so Tick
    /// stays shared (the Wanted board has them).
    /// </summary>
    public sealed partial class RoHudWanted
    {
        const float FW = AstralHudFlat.WantedW, FH = AstralHudFlat.WantedH, FTabW = 96f, FTabH = 19f;

        void BuildFlat(RectTransform safe)
        {
            root = RoHud.Box(safe, "RoHudWanted", RoHud.TopRight, -(AstralHudFlat.RightGap + FW * 0.5f), -(RoHud.WantedTop + FH * 0.5f), FW, FH);
            body = UiKit.Fill(root, "Body");
            bodyGroup = body.gameObject.AddComponent<CanvasGroup>();
            Image bar = AstralHud.Fill(body, "WantedBar", AstralHudArt.FlatWantedBar);
            bar.raycastTarget = true;
            PaperHudPress.Tap(bar.gameObject, WantedBoardWindow.Open);

            face = AstralHud.Put(body, "Face", AstralHudArt.FlatWantedBar, RoHud.Mid, -27f, 0f, 27f, 27f);
            face.sprite = null; face.enabled = false;
            AstralHud.Txt(RoHud.Box(body, "Tag", RoHud.Mid, 31f, 0f, 84f, 22f), "WANTED", 16, AstralHudFlat.Ink, TextAnchor.MiddleCenter, true, false);

            RectTransform info = RoHud.Box(body, "Info", RoHud.Mid, 0f, 0f, 1f, 1f); // hidden: Tick still writes the name / level / map here
            bossName = AstralHud.Txt(RoHud.Box(info, "Name", RoHud.Mid, 0f, 0f, 1f, 1f), "", 10, AstralHudFlat.Ink, TextAnchor.MiddleCenter, true, false);
            level = AstralHud.Txt(RoHud.Box(info, "Level", RoHud.Mid, 0f, 0f, 1f, 1f), "", 10, Coral, TextAnchor.MiddleCenter, true, false);
            mapName = AstralHud.Txt(RoHud.Box(info, "Map", RoHud.Mid, 0f, 0f, 1f, 1f), "", 9, AstralHudFlat.Ink, TextAnchor.MiddleCenter, false, false);
            info.gameObject.SetActive(false);

            RectTransform pill = RoHud.Box(body, "Respawn", new Vector2(0.5f, 0f), 0f, -14f, 124f, 24f);
            AstralHud.Slice(pill, AstralHudArt.RespawnPill, 0.45f, 12f);
            respawn = AstralHud.Txt(UiKit.Fill(pill, "Text", 8f), "Respawns 00:00", 11, AstralHudFlat.Ink, TextAnchor.MiddleCenter, true, false);
            respawnPill = pill.gameObject;
            respawnPill.SetActive(false);

            RectTransform hit = RoHud.Box(body, "WantedArrow", new Vector2(0f, 0.5f), 16f, 0f, 32f, 32f); // over the painted "^"
            TouchControls.Img(hit, null, Color.clear, true); // a real button: the tap never reaches the bar under it
            PaperHudPress.Tap(hit.gameObject, () => SetCollapsed(true));
            NameTags.Occlude(body);

            tab = RoHud.Box(root, "WantedTab", RoHud.TopRight, 0f, 0f, FTabW, FTabH);
            tab.pivot = Vector2.one;
            tab.anchoredPosition = Vector2.zero;
            tabGroup = tab.gameObject.AddComponent<CanvasGroup>();
            AstralHud.Fill(tab, "Art", AstralHudArt.FlatWantedBar).raycastTarget = true;
            PaperHudPress.Tap(tab.gameObject, () => SetCollapsed(false));
            tabFace = AstralHud.Put(tab, "Face", AstralHudArt.FlatWantedBar, RoHud.Mid, -14f, 0f, 15f, 15f);
            tabFace.sprite = null; tabFace.enabled = false;
            AstralHud.Txt(RoHud.Box(tab, "Tag", RoHud.Mid, 15f, 0f, 50f, 14f), "WANTED", 10, AstralHudFlat.Ink, TextAnchor.MiddleCenter, true, false);
            NameTags.Occlude(tab);
            Collapsed = LoadFolded();
            root.gameObject.SetActive(false);
        }
    }
}
