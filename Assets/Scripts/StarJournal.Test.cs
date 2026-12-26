namespace ZenoniaProto
{
    /// <summary>Capture / smoke-test entry points of the journal (DebugCapture.Book.cs): page states and held page-turn frames.</summary>
    public sealed partial class StarJournal
    {
        /// <summary>"item:N" (bag item N), "worn:SLOT", "sort", "filter:N", "page", "discard".</summary>
        public static void TestBag(string step)
        {
            if (instance == null) return;
            var bag = instance.Spread(JournalTab.Bag, true) as StarJournalBagSpread;
            if (AstralJournalArt.Explorer) instance.SetSubNow(bag, step.StartsWith("worn:") ? 0 : 1); // portrait notebook: the page that shows what the step touches
            if (step.StartsWith("item:")) bag.TestSelectBagItem(int.Parse(step.Substring(5)));
            else if (step.StartsWith("worn:")) bag.TestSelectWorn(step.Substring(5));
            else bag.TestUi(step);
        }

        /// <summary>Skills page steps: "select:N", "learn[:N]", "assign", "slot:N", "respec", "drag:N".</summary>
        public static void TestSkill(string step)
        {
            if (instance == null) return;
            var skills = instance.Spread(JournalTab.Skills, true) as StarJournalSkillSpread;
            skills.Refresh();
            skills.TestStep(step);
            if (AstralJournalArt.Explorer) instance.SetSubNow(skills, 1); // every step reads or edits the details page
        }

        /// <summary>Starts a turn to `t`; `holdMs` &gt;= 0 freezes it at that time of the 320 ms timeline.</summary>
        public static void TestFlip(JournalTab t, float holdMs)
        {
            if (instance == null) return;
            StarJournalFlip.HoldAt = holdMs >= 0f ? holdMs / 1000f : -1f;
            instance.TurnTo(t);
        }
    }
}
