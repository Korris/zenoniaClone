#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
using UnityEngine.InputSystem;
#endif
using UnityEngine;
using UnityEngine.UI;

namespace ZenoniaProto
{
    /// <summary>
    /// The camp itself: background, the six heroes at their concept spots (each loops its activity, cells cross-fading into each
    /// other so the redrawn frames don't pop, plus a soft breath by CampIdleMotion), hearth + flame flipbook,
    /// the crab, generous invisible tap boxes over the heroes and the bobbing gold arrow over the chosen one. Keys: Left / Right (or A / D) cycle
    /// the class when the name field is not typed in, Enter creates, Escape goes back.
    /// </summary>
    public sealed partial class CharacterCampScreen
    {
        /// <summary>One hero at camp. Positions in concept px: ground point (x, y) = the cell's pivot (0.5, 0.1); Figure = height of the drawn hero above
        /// the ground point on the concept (the cut sheet's figure height is scaled to it); Head = where the arrow's tip points; Tap = tap box (x, y, w, h).</summary>
        sealed class CampHero
        {
            public HeroClass Id;
            public string Art, Role;
            public int Cols, Rows, Count;
            public float Fps, Phase;              // activity loop; cells cross-fade into each other (CampFlipbook.Blend)
            public float Breath = 0.01f, Period = 3.4f, Sway = 0.4f;   // breathing on top (CampIdleMotion)
            public Vector2 Ground, Head;
            public float Figure;
            public Rect Tap;
            public Image Image;
            public RectTransform Rt;
            public CampIdleMotion Motion;
            /// <summary>Hybrid 2D Puppet instead of the sheet (Warrior pilot, ChatGPT plan camp-smooth-motion-plan-chatgpt.txt); null = sheet.</summary>
            public WarriorCampPuppet Puppet;
        }

        // Order = drawing order (back row first). Spots read off concept-c5-chatgpt.jpg and tuned with Tools/preview-character-camp-layout.py (the
        // Archer at ChatGPT's own placement, so the crab sync lines up).
        static readonly CampHero[] Heroes =
        {
            new CampHero { Id = HeroClass.Wizard, Art = "battlemage", Role = "Frost Magic & Brawling", Cols = 4, Rows = 3, Count = 12, Fps = 4f, Period = 3.6f, Phase = 0.10f, Ground = new Vector2(180f, 406f), Figure = 266f, Head = new Vector2(205f, 150f), Tap = new Rect(75f, 135f, 300f, 285f) },
            new CampHero { Id = HeroClass.Mechanic, Art = "mechanic", Role = "Gadgets & Turrets", Cols = 4, Rows = 2, Count = 8, Fps = 4f, Period = 3.1f, Phase = 0.55f, Ground = new Vector2(473f, 392f), Figure = 246f, Head = new Vector2(468f, 135f), Tap = new Rect(385f, 120f, 245f, 280f) },
            new CampHero { Id = HeroClass.Assassin, Art = "assassin", Role = "Speed & Critical Strikes", Cols = 4, Rows = 2, Count = 8, Fps = 3f, Period = 4.8f, Breath = 0.015f, Sway = 0f, Phase = 0.35f, Ground = new Vector2(795f, 420f), Figure = 250f, Head = new Vector2(840f, 200f), Tap = new Rect(640f, 180f, 330f, 245f) },
            new CampHero { Id = HeroClass.Warrior, Art = "warrior", Role = "Melee & Defense", Cols = 4, Rows = 2, Count = 8, Fps = 3.5f, Period = 3.3f, Phase = 0.70f, Ground = new Vector2(112f, 745f), Figure = 362f, Head = new Vector2(170f, 410f), Tap = new Rect(30f, 400f, 300f, 350f) },
            new CampHero { Id = HeroClass.Archer, Art = "archer", Role = "Ranged & Precision", Cols = 4, Rows = 3, Count = 12, Fps = 4f, Period = 2.9f, Phase = 0.25f, Ground = new Vector2(864f, 713f), Figure = 287f, Head = new Vector2(780f, 425f), Tap = new Rect(700f, 415f, 290f, 300f) },
            new CampHero { Id = HeroClass.Cleric, Art = "cleric", Role = "Healing & Support", Cols = 4, Rows = 3, Count = 12, Fps = 4f, Period = 3.8f, Phase = 0.00f, Ground = new Vector2(420f, 784f), Figure = 342f, Head = new Vector2(405f, 465f), Tap = new Rect(270f, 455f, 330f, 345f) },
        };

        // hearth + flame (concept px, ground point and drawn height), crab, arrow
        static readonly Vector2 HearthGround = new Vector2(576f, 644f), CrabGround = new Vector2(680f, 684f);
        const float HearthH = 247f, FlameH = 78f, FlameRise = 69f, CrabH = 74f, ArrowSize = 58f, ArrowBob = 9f, ArrowGap = 6f;

        HeroClass shownClass = (HeroClass)(-1);
        RectTransform arrow;

        static CampHero HeroOf(HeroClass id)
        {
            foreach (CampHero h in Heroes) if (h.Id == id) return h;
            return null;
        }

        void BuildScene(RectTransform parent)
        {
            Pic(parent, "Beach", CharacterCampArt.One(CharacterCampArt.ScenePath, "beach"), 0f, 0f, ConceptW, ConceptH);
            bool hearthDone = false;
            foreach (CampHero h in Heroes)
            {
                if (!hearthDone && h.Ground.y > HearthGround.y) { BuildHearth(parent); hearthDone = true; }
                if (h.Id == HeroClass.Warrior && BuildPuppet(parent, h)) continue;
                Sprite[] frames = CharacterCampArt.Frames(CharacterCampArt.ScenePath, "hero-" + h.Art, h.Cols, h.Rows, h.Count);
                h.Image = Sheet(parent, "Hero-" + h.Art, frames, h.Ground, h.Figure, h.Fps, h.Phase);
                CampFlipbook book = h.Image.GetComponent<CampFlipbook>();
                if (book != null) book.EnableBlend();
                h.Rt = h.Image.rectTransform;
                h.Motion = CampIdleMotion.On(h.Rt, h.Period, h.Breath, h.Sway, h.Phase);
                if (h.Id == HeroClass.Archer) BuildCrab(parent, h.Image); // the crab sits in front of the archer's hand
            }
            if (!hearthDone) BuildHearth(parent);
            foreach (CampHero h in Heroes)
            {
                CampHero hero = h;
                CharacterFlowKit.HitArea(parent, "Tap-" + h.Art, h.Tap.x, h.Tap.y, h.Tap.width, h.Tap.height, () => Pick(hero.Id));
            }
            arrow = Pic(parent, "Arrow", CharacterCampArt.One(CharacterCampArt.UiPath, "arrow"), 0f, 0f, ArrowSize, ArrowSize).rectTransform;
            arrow.GetComponent<Image>().preserveAspect = true;
            arrow.pivot = new Vector2(0.5f, 0f); // the tip
        }

        /// <summary>The Warrior as a layered puppet (one master painting, parts moved at display rate) on the same ground point and height as its
        /// sheet. False when the puppet art is missing: the sheet is used.</summary>
        static bool BuildPuppet(RectTransform parent, CampHero h)
        {
            CampPuppetRig rig = CampPuppetRig.Build(parent, "Hero-" + h.Art, CharacterCampArt.ScenePath + "puppet-" + h.Art + "/", h.Ground, h.Figure);
            if (rig == null) return false;
            h.Rt = rig.Root;
            h.Puppet = WarriorCampPuppet.On(rig, h.Phase);
            return true;
        }

        void BuildHearth(RectTransform parent)
        {
            Sheet(parent, "Hearth", new[] { CharacterCampArt.One(CharacterCampArt.ScenePath, "hearth") }, HearthGround, HearthH, 0f, 0f);
            Sprite[] flame = CharacterCampArt.Frames(CharacterCampArt.ScenePath, "flame", 4, 3, 12);
            Sheet(parent, "Flame", flame, HearthGround - new Vector2(0f, FlameRise), FlameH, 12f, 0f);
        }

        /// <summary>The crab follows the Archer's frame (ChatGPT sync table: Archer 08 = crab 05 reaching for the cake; it waits on frame 01 otherwise).</summary>
        static readonly int[] CrabByArcherFrame = { 0, 0, 0, 0, 1, 2, 3, 4, 5, 6, 7, 0 };

        void BuildCrab(RectTransform parent, Image archer)
        {
            Image crab = Sheet(parent, "Crab", CharacterCampArt.Frames(CharacterCampArt.ScenePath, "crab", 4, 2, 8), CrabGround, CrabH, 6f, 0f);
            CampFlipbook follow = crab.GetComponent<CampFlipbook>(), lead = archer != null ? archer.GetComponent<CampFlipbook>() : null;
            if (follow != null && lead != null) { follow.Leader = lead; follow.Map = CrabByArcherFrame; }
        }

        /// <summary>
        /// A looping sheet whose cell pivot (0.5, 0.1) sits on the ground point; figure = concept px the drawn shape stands above the ground. The cut
        /// cells hold the shape's full height at 90 % of the cell (Tools/build-character-camp-art.py), so the cell is figure / 0.9 tall.
        /// </summary>
        static Image Sheet(RectTransform parent, string name, Sprite[] frames, Vector2 ground, float figure, float fps, float phase)
        {
            Sprite first = frames.Length > 0 ? frames[0] : null;
            float h = figure / 0.9f, w = first != null ? h * first.rect.width / first.rect.height : h;
            Image img = Pic(parent, name, first, ground.x, ground.y, w, h);
            img.rectTransform.pivot = new Vector2(0.5f, 0.1f);
            img.rectTransform.anchoredPosition = new Vector2(ground.x, -ground.y);
            if (frames.Length > 1 && fps > 0f) CampFlipbook.On(img, frames, fps, phase);
            return img;
        }

        void PlaceArrow()
        {
            CampHero h = HeroOf(shownClass);
            if (arrow == null) return;
            arrow.gameObject.SetActive(h != null);
            if (h != null) arrow.SetAsLastSibling();
        }

        /// <summary>The arrow bobs over the chosen hero's head (UI tween, ChatGPT: no sprite frames for it).</summary>
        void Animate()
        {
            CampHero h = HeroOf(shownClass);
            if (h == null || arrow == null) return;
            float bob = (Mathf.Sin(Time.unscaledTime * 4.2f) * 0.5f + 0.5f) * ArrowBob;
            arrow.anchoredPosition = new Vector2(h.Head.x, -(h.Head.y - ArrowGap - bob));
        }

        Vector2 HeroScreenPoint(HeroClass id)
        {
            CampHero h = HeroOf(id);
            if (h == null || camp == null) return Vector2.zero;
            Vector3 local = new Vector3(h.Tap.center.x - ConceptW * 0.5f, ConceptH * 0.5f - h.Tap.center.y, 0f);
            return RectTransformUtility.WorldToScreenPoint(null, camp.TransformPoint(local));
        }

        void ReadKeys()
        {
            if (input.isFocused)
            {
                if (CharacterFlowKit.EnterPressed()) Submit();
                return;
            }
            if (CharacterFlowKit.EnterPressed()) Submit();
            else if (Down(KeyName.Escape)) OnBack();
            else if (Down(KeyName.Left)) Step(-1);
            else if (Down(KeyName.Right)) Step(1);
        }

        void Step(int d)
        {
            int i = System.Array.FindIndex(Heroes, x => x.Id == Class);
            Pick(Heroes[((i + d) % Heroes.Length + Heroes.Length) % Heroes.Length].Id);
        }

        enum KeyName { Escape, Left, Right }

        static bool Down(KeyName k)
        {
#if ENABLE_LEGACY_INPUT_MANAGER
            switch (k)
            {
                case KeyName.Escape: return Input.GetKeyDown(KeyCode.Escape);
                case KeyName.Left: return Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A);
                default: return Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D);
            }
#elif ENABLE_INPUT_SYSTEM
            Keyboard kb = Keyboard.current;
            if (kb == null) return false;
            switch (k)
            {
                case KeyName.Escape: return kb.escapeKey.wasPressedThisFrame;
                case KeyName.Left: return kb.leftArrowKey.wasPressedThisFrame || kb.aKey.wasPressedThisFrame;
                default: return kb.rightArrowKey.wasPressedThisFrame || kb.dKey.wasPressedThisFrame;
            }
#else
            return false;
#endif
        }
    }
}
