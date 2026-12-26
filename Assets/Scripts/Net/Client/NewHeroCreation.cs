using ZenoniaProto.Api;
using ZenoniaProto.Rpg;

namespace ZenoniaProto
{
    /// <summary>
    /// Creating a new hero, shared by every creation screen (the camp screen CharacterCampScreen):
    /// the name rules, the dice name, the offline save slot + spawn, and the online create request. Screens only gather class and name and call these.
    /// </summary>
    public static class NewHeroCreation
    {
        /// <summary>What is wrong with the typed name: the server's rules, offline also a name another hero on this device has. null = fine.</summary>
        public static string NameProblem(bool offline, string name) { return offline ? OfflineCharacterRoster.NameProblem(name) : AccountFlow.NameProblem(name); }

        /// <summary>A random pronounceable name; offline one no hero on this device has.</summary>
        public static string RandomName(bool offline)
        {
            string name = AccountFlow.RandomName();
            for (int i = 0; i < 10 && offline && NameProblem(true, name) != null; i++) name = AccountFlow.RandomName();
            return name;
        }

        /// <summary>
        /// Offline: checks the name and the save slot (wantedSlot, or the first free one), then spawns the hero in that slot (GameSession.CreateInSlot), which
        /// its save keeps from then on. named = false (a dev host) skips name and slot and just spawns. Returns why it refused (nothing was spawned), or null.
        /// overGame = opened from Settings > Change hero over a running game: that screen closes first.
        /// </summary>
        public static string CreateOffline(int wantedSlot, HeroClass id, string name, bool named, bool overGame)
        {
            if (GameSession.Instance == null) return "The game is not ready yet.";
            name = (name ?? "").Trim();
            int slot = SaveStore.IsSlot(wantedSlot) ? wantedSlot : SaveStore.FirstFreeSlot();
            if (named)
            {
                string problem = NameProblem(true, name);
                if (problem == null && SaveStore.Enabled && (slot < 0 || SaveStore.Load(slot) != null)) problem = "No free slot left: delete a hero first";
                if (problem != null) return problem;
            }
            if (overGame) HeroChangeScreen.Close();
            if (named) GameSession.Instance.CreateInSlot(slot, id, name);
            else GameSession.Instance.Spawn(id); // dev host: no saves, no name here
            if (named) IntroCutscene.Play(null); // new hero offline: the anime intro plays over the first map (skippable)
            return null;
        }

        /// <summary>Online: the create request. Refusals arrive as AccountFlow.Status.</summary>
        public static void CreateOnline(string name, HeroClass id)
        {
            if (AccountFlow.Busy) return;
            AccountFlow.Create((name ?? "").Trim(), id);
        }
    }
}
