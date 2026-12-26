using UnityEngine;
using UnityEngine.UI;
using ZenoniaProto.Api;

namespace ZenoniaProto
{
    /// <summary>
    /// What the beach Select Character screen shows: the six cards (hero = class portrait, name, class · Lv; picked = teal card + tick; empty = Create New),
    /// the picked hero's standing picture + name plate, the Play button; every frame the buttons, status line and ChatGPT's small motions
    /// (spec "17": breathing 0.6 % / 3.6 s on the feet, ring pulse 2.5 % / 2.4 s, sparkles, crab bursts, card / tick pop, 0.16 s hero fade).
    /// Delete = hold the red button 2 s (ChatGPT "13"): the ring fills, the plate says what is about to go; letting go cancels.
    /// </summary>
    public sealed partial class CharacterListScreen
    {
        const float BreathPeriod = 3.6f, BreathAmp = 0.006f, RingPeriod = 2.4f, RingAmp = 0.025f, PopTime = 0.22f, HeroFade = 0.16f;

        string shownHeroId;
        float heroChangedAt = -9f, pickedAt = -9f, crabNext;
        int crabFrame = -1;

        void RedrawBeach()
        {
            dirty = false;
            builtVersion = ListVersion;
            PlaceBySlot();
            if (Selected() == null) { CharacterSummary first = bySlot.Find(c => c != null); selectedId = first != null ? first.id : null; } // deleted or unknown: the first one
            page = 0; // ChatGPT's journal holds the account's six slots: no pages
            for (int r = 0; r < Rows; r++) ShowBeachCard(r);
            countText.text = Heroes.Count + "/" + AccountFlow.MaxCharacters;
            ShowBeachHero(Selected());
        }

        void ShowBeachCard(int r)
        {
            Card c = cards[r];
            CharacterSummary hero = r < bySlot.Count ? bySlot[r] : null;
            bool empty = hero == null;
            bool picked = !empty && hero.id == selectedId;
            c.Face.sprite = UiPiece(empty ? "select-card-empty" : picked ? "select-card-selected" : "select-card-normal");
            c.Plus.gameObject.SetActive(empty);
            c.Create.gameObject.SetActive(empty);
            foreach (Graphic g in new Graphic[] { c.Portrait, c.Name, c.Info, c.Divider }) g.gameObject.SetActive(!empty);
            c.Tick.gameObject.SetActive(picked);
            if (empty) return;
            HeroClass id;
            bool known = KnownClass(hero, out id);
            c.Portrait.sprite = known ? SelectCharacterArt.Portrait(id) : null;
            c.Portrait.enabled = c.Portrait.sprite != null;
            Rect name = BeachUi.Scale(picked ? CardNamePicked : CardName, SlotCardW / CardArtW); // a long name never runs under the tick
            c.NameBox.sizeDelta = new Vector2(name.width, name.height);
            c.Name.text = hero.name;
            string badge = Playing(hero) ? "Playing" : hero.online ? "In game" : "";
            c.Info.text = badge.Length > 0 ? ClassName(hero) + " · " + badge : ClassName(hero) + " · Lv. " + hero.level;
            c.Info.color = badge.Length > 0 ? Teal : PaperInkSoft;
        }

        void ShowBeachHero(CharacterSummary hero)
        {
            HeroClass id;
            bool known = KnownClass(hero, out id);
            Sprite art = known ? SelectCharacterArt.Hero(id) : null;
            heroPic.sprite = art;
            heroPic.enabled = art != null;
            ringSoft.gameObject.SetActive(hero != null);
            ringCore.gameObject.SetActive(hero != null);
            foreach (Image s in sparkles) s.gameObject.SetActive(hero != null);
            plateGear.gameObject.SetActive(hero != null);
            plateDivider.gameObject.SetActive(hero != null);
            string id0 = hero != null ? hero.id : null;
            if (id0 != shownHeroId) { shownHeroId = id0; heroChangedAt = pickedAt = Time.unscaledTime; }
            PlateText(hero, 0f);
        }

        /// <summary>Name plate lines: the hero (name; class · level), the delete count-down while the red button is held, or the empty-account line.</summary>
        void PlateText(CharacterSummary hero, float holding)
        {
            if (hero == null)
            {
                bool loading = mode == Mode.Online && AccountFlow.Busy;
                plateName.text = loading ? "Loading ..." : "Your adventure begins here!";
                plateClass.text = loading ? "" : "Create your first hero";
                plateName.color = PaperInk;
                return;
            }
            if (holding > 0f)
            {
                plateName.text = "Delete " + hero.name + "?";
                plateClass.text = holding < 0.12f ? "Hold to delete" : "Release to cancel · " + Mathf.Max(0f, DeleteHoldSeconds * (1f - holding)).ToString("0.0") + " s";
                plateName.color = plateClass.color = Warn;
                return;
            }
            plateName.text = hero.name;
            plateClass.text = ClassName(hero) + " · Lv. " + hero.level;
            plateName.color = PaperInk;
            plateClass.color = PaperInkSoft;
        }

        /// <summary>Every frame: buttons that wait for a running call, the back / corner buttons of the mode, the status line, the small motions.</summary>
        void RefreshBeach()
        {
            NetClient client = NetClient.Active;
            bool online = mode == Mode.Online;
            bool connecting = online && client != null && client.State == ClientState.Connecting;
            bool busy = online && (AccountFlow.Busy || connecting);
            CharacterSummary hero = Selected();
            bool playing = hero != null && Playing(hero);
            float holding = beachHold.Progress;
            bool none = Heroes.Count == 0;
            beachPlay.interactable = !busy && holding <= 0f && (none || (hero != null && !playing));
            playText.text = none ? "Create Character" : playing ? "Playing" : "Play";
            playText.fontSize = none ? PlaySize * 3 / 4 : PlaySize;
            bool canDelete = hero != null && !busy && !playing;
            beachHold.Interactable = canDelete;
            deleteIcon.gameObject.SetActive(hero != null && !playing);
            deleteRing.gameObject.SetActive(hero != null && !playing);
            beachHold.gameObject.SetActive(hero != null && !playing);
            foreach (Card c in cards) c.Button.interactable = !busy && holding <= 0f; // the hero being deleted stays picked (ChatGPT: lock the id while held)
            beachBack.interactable = !busy;
            PlateText(hero, holding);

            string text = online ? (connecting ? client.Status : AccountFlow.Status) : offlineStatus;
            beachStatus.text = text;
            statusBox.SetActive(!string.IsNullOrEmpty(text));
            beachStatus.color = online && AccountFlow.StatusBad && !connecting ? RoSoftTheme.BadText : RoSoftTheme.Ink;
            beachOffline.gameObject.SetActive(online);
            beachDirect.gameObject.SetActive(online && ConnectScreenGui.DevPageAvailable);
            if (CharacterFlowKit.EnterPressed() && beachPlay.interactable) OnBeachPlay();
            AnimateBeach();
        }

        void AnimateBeach()
        {
            float t = Time.unscaledTime;
            // hero: breathes on its feet; a new hero fades in and pops slightly
            float pop = Pop(t - heroChangedAt, 0.025f);
            float breath = 1f + BreathAmp * (0.5f - 0.5f * Mathf.Cos(t * Mathf.PI * 2f / BreathPeriod));
            heroPic.rectTransform.localScale = new Vector3(pop, pop * breath, 1f);
            heroPic.color = new Color(1f, 1f, 1f, Mathf.Clamp01((t - heroChangedAt) / HeroFade));
            // ring: core pulses, soft halo 4 % wider and faint; brightens for 0.2 s on a change
            float wave = 0.5f - 0.5f * Mathf.Cos(t * Mathf.PI * 2f / RingPeriod);
            float flash = Mathf.Clamp01(1f - (t - heroChangedAt) / 0.2f);
            float rs = 1f + RingAmp * wave;
            ringCore.rectTransform.localScale = new Vector3(rs, rs, 1f);
            ringSoft.rectTransform.localScale = new Vector3(rs * 1.04f, rs * 1.04f, 1f);
            ringCore.color = new Color(1f, 1f, 1f, 0.88f + 0.12f * Mathf.Max(wave, flash));
            ringSoft.color = new Color(1f, 1f, 1f, 0.2f + 0.12f * Mathf.Max(wave, flash));
            // sparkles: twinkle at fixed spots on the ring's ellipse, each on its own phase
            for (int i = 0; i < sparkles.Length; i++)
            {
                float a = (i + 0.35f) / sparkles.Length * Mathf.PI * 2f + 0.4f * i;
                float life = Mathf.Repeat(t / (1.6f + 0.23f * i) + i * 0.37f, 1f);
                float glow = Mathf.Sin(life * Mathf.PI);
                RectTransform s = sparkles[i].rectTransform;
                s.anchoredPosition = new Vector2(RingZone.center.x + Mathf.Cos(a) * RingZone.width * 0.47f, -(RingZone.center.y + Mathf.Sin(a) * RingZone.height * 0.42f) + life * 26f);
                float size = (8f + 14f * ((i * 7) % 5) / 4f) * (0.6f + 0.4f * glow);
                s.sizeDelta = new Vector2(size, size);
                sparkles[i].color = new Color(1f, 1f, 1f, glow);
            }
            // the picked card and its tick pop when picked
            foreach (Card c in cards)
            {
                bool picked = c.Tick.gameObject.activeSelf;
                float s = picked ? Pop(t - pickedAt, 0.025f) : 1f;
                c.Rt.localScale = new Vector3(s, s, 1f);
                if (picked) { float k = TickPop(t - pickedAt); c.Tick.rectTransform.localScale = new Vector3(k, k, 1f); }
            }
            // crab: one pass of its 8 frames at 6 fps, then a 2-4 s rest
            if (crabFrames == null || crabFrames.Length < 2) return;
            if (crabFrame < 0 && t >= crabNext) { crabFrame = 0; crabNext = t; }
            if (crabFrame >= 0)
            {
                int f = (int)((t - crabNext) * 6f);
                if (f >= crabFrames.Length) { crabFrame = -1; crabNext = t + Random.Range(2f, 4f); f = 0; }
                else crabFrame = f;
                crabPic.sprite = crabFrames[f];
            }
        }

        /// <summary>1 -> 1 + amp -> 1 over PopTime (after a change), else 1.</summary>
        static float Pop(float since, float amp) { return since < 0f || since > PopTime ? 1f : 1f + amp * Mathf.Sin(since / PopTime * Mathf.PI); }

        /// <summary>0.7 -> 1.1 -> 1 (ChatGPT's tick pop).</summary>
        static float TickPop(float since)
        {
            if (since < 0f || since > PopTime) return 1f;
            float u = since / PopTime;
            return u < 0.6f ? Mathf.Lerp(0.7f, 1.1f, u / 0.6f) : Mathf.Lerp(1.1f, 1f, (u - 0.6f) / 0.4f);
        }

        /// <summary>Play: enter the picked hero; with no hero yet the button reads Create Character and opens the camp.</summary>
        void OnBeachPlay()
        {
            if (Heroes.Count == 0) { OnCreate(); return; }
            OnEnter();
        }

        /// <summary>Back arrow: online = switch account (log out), over the game = back to it, offline at start = the online connect screen.</summary>
        void OnBeachBack()
        {
            if (mode == Mode.Online) OnLogout();
            else if (GameSession.Hero != null) OnBackToGame();
            else OnPlayOnline();
        }

        /// <summary>The red button was held for the full two seconds: delete the picked hero (same path as the old confirm card).</summary>
        void OnBeachDeleteHeld()
        {
            CharacterSummary hero = Selected();
            if (hero == null || Playing(hero)) return;
            deletingId = hero.id;
            OnConfirmDelete();
        }
    }
}
