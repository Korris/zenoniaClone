using UnityEngine;
using UnityEngine.UI;
using ZenoniaProto.Rpg;
using U = ZenoniaProto.StarJournalUi;

namespace ZenoniaProto
{
    /// <summary>
    /// Skills chapter of the Star Journal (mockup 3 + spec 3.5). Left page: "&lt;Class&gt; Skills", Lv and Skill Points pills, the 8 skills
    /// on a zodiac ring (2 x 4 nodes) linked by the REAL prerequisites of SkillTable (gold when met, grey-brown when not), Respec.
    /// Right page: Skill Details of the selected skill (icon, name, tier, Rank N/10 -> next or MAX, description, MP / cooldown / range /
    /// damage / final hit, status line or the reason it is locked), Learn / Rank up and Assign Key, the 8-slot hotbar (1-8; Dash stays
    /// outside). Assign: Assign Key then tap a slot, or drag a learned skill (node or slot) onto a slot; a slot dropped off the tray is
    /// cleared. Every change goes through ISkillTreeActions (offline local + save, online server request), redraw on state change.
    /// Partial: .Tree (left), .Detail (right), .Hotbar (tray + drag).
    /// </summary>
    public sealed partial class StarJournalSkillSpread : StarJournalSpread
    {
        int selected, signature = -1;
        string shownClass;
        bool assignMode, respecArmed;
        float messageUntil;

        public override int FirstPage { get { return 5; } }
        static readonly string[] SubCaptions = { "Skill Tree", "Details" };
        public override string[] SubNames { get { return SubCaptions; } }

        protected override void Build(RectTransform left, RectTransform right)
        {
            if (AstralJournalArt.MusicBox) { BuildMusic(left, right); return; } // Celestial Music Box: StarJournalSkillSpread.MusicBox.cs
            BuildTree(left);
            BuildDetail(right);
            BuildHotbar(right);
        }

        public override void OnHidden()
        {
            assignMode = respecArmed = false;
            CancelDrag();
        }

        public override void Tick()
        {
            PlayerState p = RpgSession.Player;
            if (p == null) return;
            if (extra != null && sayUntilActive && Time.unscaledTime > messageUntil) { sayUntilActive = false; Refresh(); }
            if (Signature(p) != signature) Refresh();
            PulseTree(Time.unscaledTime);
            PulseHotbar(Time.unscaledTime);
        }

        static int Signature(PlayerState p)
        {
            int h = p.Level * 31 + p.Gold;
            for (int i = 0; i < SkillDef.PerClass; i++) h = h * 17 + p.Skills[i] * 5 + p.Loadout[i] + 1;
            return h ^ p.ClassId.GetHashCode();
        }

        public override void Refresh()
        {
            PlayerState p = RpgSession.Player;
            HeroController hero = GameSession.Hero;
            if (p == null || hero == null) return;
            signature = Signature(p);
            if (p.ClassId != shownClass) { shownClass = p.ClassId; selected = 0; BuildLinks(p.ClassId); }
            RefreshTree(p, hero);
            RefreshDetail(p);
            RefreshHotbar(p, hero);
        }

        // ---- input ----

        string sayText;
        bool sayOk, sayUntilActive;

        /// <summary>A short result line in the Extra effect row for 2.5 s (Learned, Assigned, the reason something failed).</summary>
        void Say(ActionResult r)
        {
            sayText = r.Text ?? "";
            sayOk = r.Ok;
            sayUntilActive = sayText.Length > 0;
            messageUntil = Time.unscaledTime + 2.5f;
        }

        void OnNode(int i) { selected = i; assignMode = respecArmed = false; Refresh(); }

        void OnLearn()
        {
            Say(SkillTreeActions.Current.Learn(selected));
            respecArmed = false;
            Refresh();
        }

        void OnAssign()
        {
            PlayerState p = RpgSession.Player;
            if (p == null || p.Skills[selected] <= 0) { Say(ActionResult.Fail("Learn the skill first")); Refresh(); return; }
            assignMode = !assignMode;
            respecArmed = false;
            Refresh();
        }

        /// <summary>Hotbar slot 0-7: in assign mode places the selected skill there; otherwise selects the skill in it.</summary>
        void OnSlot(int slot)
        {
            PlayerState p = RpgSession.Player;
            if (p == null) return;
            if (assignMode) { assignMode = false; Say(SkillTreeActions.Current.Assign(slot, selected)); FlashSlot(slot); }
            else if (p.Loadout[slot] >= 0) selected = p.Loadout[slot];
            Refresh();
        }

        void OnRespec()
        {
            if (!respecArmed) { respecArmed = true; assignMode = false; Say(ActionResult.Fail("Reset all skills? Tap Respec again.")); Refresh(); return; }
            respecArmed = false;
            Say(SkillTreeActions.Current.Respec());
            Refresh();
        }

        // ---- capture hooks (DebugCapture.Book.cs) ----

        public void TestStep(string step)
        {
            string[] a = step.Split(':');
            switch (a[0])
            {
                case "select": OnNode(int.Parse(a[1])); break;
                case "learn": if (a.Length > 1) selected = int.Parse(a[1]); OnLearn(); break;
                case "assign": OnAssign(); break;
                case "slot": OnSlot(int.Parse(a[1])); break;
                case "respec": OnRespec(); break;
                case "drag": TestDragDemo(int.Parse(a[1])); break;
            }
        }
    }
}
