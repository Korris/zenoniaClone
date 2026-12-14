namespace ZenoniaProto
{
    /// <summary>The six chapters, built the first time they are shown (or turned to).</summary>
    public sealed partial class StarJournal
    {
        readonly StarJournalSpread[] spreads = new StarJournalSpread[6];

        internal StarJournalSpread Spread(JournalTab t, bool create = false)
        {
            int i = (int)t;
            if (spreads[i] == null && create)
            {
                spreads[i] = New(t);
                spreads[i].Create(pagesHost, t.ToString());
            }
            return spreads[i];
        }

        static StarJournalSpread New(JournalTab t)
        {
            switch (t)
            {
                case JournalTab.Profile: return new StarJournalProfileSpread();
                case JournalTab.Bag: return new StarJournalBagSpread();
                case JournalTab.Skills: return new StarJournalSkillSpread();
                case JournalTab.Pet: return new StarJournalPetSpread();
                case JournalTab.Quests: return new StarJournalQuestSpread();
                default: return new StarJournalSettingsSpread();
            }
        }
    }
}
