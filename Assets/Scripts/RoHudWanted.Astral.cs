using UnityEngine;
using UnityEngine.UI;

namespace ZenoniaProto
{
    /// <summary>
    /// RoHudWanted, Astral Compass look: a small parchment poster (s20-00: red ribbon + crown, boss silhouette, wax seal) under the
    /// region plaque, centred under the minimap; the boss face over the silhouette, name + level below it, the "Respawns" pill under
    /// the card. The cream arrow (s05-06) on its left edge folds it into the small bar tab (s20-02, same slide as the classic card:
    /// RoHudWanted.CollapseTab.cs, remembered in PlayerPrefs); a tap on the tab unfolds, a tap on the card opens the Wanted board.
    /// Folded by default on PC and mobile (the unfolded card overlaps the top skill arc on mobile).
    /// </summary>
    public sealed partial class RoHudWanted
    {
        const float AW = 104f, AH = 124f, ATabW = 88f, ATabH = 42f;

        void BuildAstral(RectTransform safe)
        {
            if (AstralHudFlat.On) { BuildFlat(safe); return; } // flat PC kit: RoHudWanted.Flat.cs
            float cx = RoHud.MinimapRight + AstralHud.MapBox * 0.5f;
            root = RoHud.Box(safe, "RoHudWanted", RoHud.TopRight, -cx, -(RoHud.WantedTop + AH * 0.5f), AW, AH);
            body = UiKit.Fill(root, "Body");
            bodyGroup = body.gameObject.AddComponent<CanvasGroup>();
            Image card = AstralHud.Fill(body, "WantedCard", AstralHudArt.WantedCard);
            card.raycastTarget = true;
            PaperHudPress.Tap(card.gameObject, WantedBoardWindow.Open);

            AstralHud.Txt(RoHud.Box(body, "Tag", RoHud.Mid, 0f, AH * 0.5f - 24f, AW - 30f, 14f), "WANTED", 11, Color.white, TextAnchor.MiddleCenter);
            face = AstralHud.Put(body, "Face", AstralHudArt.WantedCard, RoHud.Mid, 0f, 4f, 56f, 56f);
            face.sprite = null; face.enabled = false;
            bossName = AstralHud.Txt(RoHud.Box(body, "Name", RoHud.Mid, -8f, -AH * 0.5f + 33f, 78f, 14f), "", 11, AstralHud.Ink, TextAnchor.MiddleCenter, true, false);
            bossName.resizeTextForBestFit = true; bossName.resizeTextMinSize = 8; bossName.resizeTextMaxSize = 11;
            level = AstralHud.Txt(RoHud.Box(body, "Level", RoHud.Mid, -8f, -AH * 0.5f + 21f, 78f, 12f), "", 10, Coral, TextAnchor.MiddleCenter, true, false);
            level.resizeTextForBestFit = true; level.resizeTextMinSize = 7; level.resizeTextMaxSize = 10;
            mapName = AstralHud.Txt(RoHud.Box(body, "Map", RoHud.Mid, -8f, -AH * 0.5f + 10f, 78f, 11f), "", 9, AstralHud.Ink, TextAnchor.MiddleCenter, false, false);
            mapName.resizeTextForBestFit = true; mapName.resizeTextMinSize = 6; mapName.resizeTextMaxSize = 9;

            RectTransform pill = RoHud.Box(body, "Respawn", new Vector2(0.5f, 0f), 0f, -14f, 124f, 24f);
            AstralHud.Slice(pill, AstralHudArt.RespawnPill, 0.45f, 12f);
            respawn = AstralHud.Txt(UiKit.Fill(pill, "Text", 8f), "Respawns 00:00", 11, AstralHud.Ink, TextAnchor.MiddleCenter, true, false);
            respawnPill = pill.gameObject;
            respawnPill.SetActive(false);

            RectTransform hit = RoHud.Box(body, "WantedArrow", new Vector2(0f, 0.5f), -10f, 0f, 40f, 40f);
            TouchControls.Img(hit, null, Color.clear, true); // a real button: the tap never reaches the card under it
            AstralHud.Put(hit, "Art", AstralHudArt.ArrowRight, RoHud.Mid, 0f, 0f, 24f, 24f);
            PaperHudPress.Tap(hit.gameObject, () => SetCollapsed(true));
            NameTags.Occlude(body);

            tab = RoHud.Box(root, "WantedTab", RoHud.TopRight, 0f, 0f, ATabW, ATabH);
            tab.pivot = Vector2.one;
            tab.anchoredPosition = Vector2.zero;
            tabGroup = tab.gameObject.AddComponent<CanvasGroup>();
            AstralHud.Fill(tab, "Art", AstralHudArt.WantedTab).raycastTarget = true;
            PaperHudPress.Tap(tab.gameObject, () => SetCollapsed(false));
            tabFace = AstralHud.Put(tab, "Face", AstralHudArt.WantedCard, RoHud.Mid, -16f, -3f, 26f, 26f);
            tabFace.sprite = null; tabFace.enabled = false;
            NameTags.Occlude(tab);
            Collapsed = LoadFolded();
            root.gameObject.SetActive(false);
        }
    }
}
