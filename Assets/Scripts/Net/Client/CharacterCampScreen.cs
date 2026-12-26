using UnityEngine;
using UnityEngine.UI;
using ZenoniaProto.Api;
using ZenoniaProto.Rpg;

namespace ZenoniaProto
{
    /// <summary>
    /// Create Character "camp" screen (ChatGPT concept docs/reference/character-camp/concept-c5-chatgpt.jpg, asset spec
    /// create-character-asset-spec-chatgpt.txt): the six heroes sit around a beach camp, each doing its own thing (lion Warrior grills a skewer,
    /// cat Battlemage reads, rabbit Mechanic fixes a gear, wolf Assassin sleeps in the hammock, deer Cleric weaves a flower crown, fox Archer feeds the crab).
    /// Tapping a hero picks its class: only the gold arrow over it and the journal page on the right change (class art, name, role).
    /// The journal holds the name field + dice (random name) and Create Character. One screen replaces the old class step (HeroSelectScreen create mode)
    /// and the old look / name steps (removed 22/12/2026 with the human heroes).
    /// Offline (OpenOffline, from the character list's empty slot): CREATE spawns the hero in that save slot. Online (AccountPage.Customize, opened by
    /// ConnectScreenGui.CreateHero): CREATE sends the create request; refusals show on the hint line. The create logic itself is NewHeroCreation.
    /// </summary>
    public sealed partial class CharacterCampScreen : MonoBehaviour
    {
        /// <summary>The camp replaces the old class + look / name steps (false = the old two screens come back).</summary>
        public const bool Enabled = true;

        const int NameMax = 16;
        const string Hint = "Tap a hero at camp to choose a class.";

        static CharacterCampScreen instance;
        CharacterCampAudio audio;
        static bool offlineOpen, offlineOverGame;
        static int offlineSlot = -1;
        static HeroClass offlineClass = HeroClass.Warrior;
        static string offlineStatus = "";

        public static bool IsShown { get { return instance != null && instance.root != null && instance.root.gameObject.activeSelf; } }
        /// <summary>The offline camp is up (the character list hides meanwhile).</summary>
        public static bool OfflineOpen { get { return offlineOpen; } }

        public static CharacterCampScreen Create(Transform parent)
        {
            var go = new GameObject("CharacterCampScreen");
            go.transform.SetParent(parent, false);
            instance = go.AddComponent<CharacterCampScreen>();
            instance.audio = go.AddComponent<CharacterCampAudio>();
            return instance;
        }

        /// <summary>Offline: a new hero for this empty save slot (-1 = the first free one). overGame = from Settings > Change hero over a running game.</summary>
        public static void OpenOffline(int slot, bool overGame, HeroClass? start = null)
        {
            offlineOpen = true;
            offlineOverGame = overGame;
            offlineSlot = slot;
            offlineStatus = "";
            offlineClass = start ?? HeroClass.Warrior;
        }

        /// <summary>Online: the account's create page on this class (the list's empty slot was stored in AccountFlow.PendingSlot).</summary>
        public static void OpenOnline(HeroClass? start = null)
        {
            HeroClass id = start ?? HeroClass.Warrior;
            AccountFlow.ShowCustomize(id);
        }

        // ---- capture scripts ----
        public static void TestSelect(HeroClass id) { if (instance != null) instance.Pick(id); }
        public static void TestSetName(string name) { if (instance != null && instance.input != null) instance.input.text = name ?? ""; }
        public static void TestCreate() { if (instance != null) instance.Submit(); }
        public static void TestDice() { if (instance != null) instance.OnDice(); }
        public static HeroClass TestClass { get { return instance != null ? instance.Class : HeroClass.Warrior; } }
        public static string TestName { get { return instance != null && instance.input != null ? instance.input.text : null; } }
        public static string TestHint { get { return instance != null && instance.hint != null ? instance.hint.text : null; } }
        /// <summary>Screen point (pixels, origin bottom-left) of a hero's tap box centre: capture scripts click there.</summary>
        public static Vector2 TestHeroPoint(HeroClass id) { return instance != null ? instance.HeroScreenPoint(id) : Vector2.zero; }

        bool Offline { get { return offlineOpen; } }
        HeroClass Class { get { return Offline ? offlineClass : AccountFlow.CustomizeClass; } }

        static bool OnlineWanted()
        {
            return Enabled && ConnectScreenGui.Visible && !ConnectScreenGui.DevPageOpen && GameSession.Hero == null && AccountFlow.Page == AccountPage.Customize;
        }

        void Update()
        {
            bool want = Offline || OnlineWanted();
            if (want != IsShown)
            {
                if (want) Open();
                else Close();
            }
            if (!want) return;
            Fit();
            if (shownClass != Class) ShowClass();
            Animate();
            RefreshState();
            ReadKeys();
        }

        void Open()
        {
            if (root == null) Build();
            root.SetAsLastSibling();
            root.gameObject.SetActive(true);
            input.text = "";
            shownClass = (HeroClass)(-1);
            audio.Begin();
        }

        void Close()
        {
            if (root == null) return;
            root.gameObject.SetActive(false);
            audio.End();
        }

        /// <summary>A hero was tapped: its class becomes the one being made (offline: kept here; online: AccountFlow's create page).</summary>
        void Pick(HeroClass id)
        {
            if (id == Class) return;
            CharacterCampAudio.Sting(id);
            CampHero picked = HeroOf(id);
            if (picked != null && picked.Motion != null) picked.Motion.Pop();
            if (picked != null && picked.Puppet != null) picked.Puppet.React();
            if (Offline) { offlineClass = id; offlineStatus = ""; }
            else if (!AccountFlow.Busy) OpenOnline(id);
        }

        /// <summary>Every frame: buttons wait for a running call, the hint line turns into the name rule that is broken or the server's answer.</summary>
        void RefreshState()
        {
            NetClient client = NetClient.Active;
            bool connecting = !Offline && client != null && client.State == ClientState.Connecting;
            bool busy = !Offline && (AccountFlow.Busy || connecting);
            createButton.interactable = backButton.interactable = diceButton.interactable = input.interactable = !busy;
            string status = Offline ? offlineStatus : connecting ? client.Status : AccountFlow.Status;
            bool bad = Offline || (AccountFlow.StatusBad && !connecting);
            string problem = input.text.Length > 0 ? NewHeroCreation.NameProblem(Offline, input.text) : null;
            string line = !string.IsNullOrEmpty(status) ? status : problem ?? Hint;
            bool red = (!string.IsNullOrEmpty(status) && bad) || (string.IsNullOrEmpty(status) && problem != null);
            if (hint.text != line) hint.text = line;
            hint.color = red ? HintBad : HintInk;
            hint.fontStyle = red ? FontStyle.Bold : FontStyle.Italic;
        }

        void OnDice() { input.text = NewHeroCreation.RandomName(Offline); }

        void OnBack()
        {
            if (Offline) { offlineOpen = false; return; } // the character list comes back by itself
            if (AccountFlow.Busy) return;
            AccountFlow.ShowCharacters();
        }

        void Submit()
        {
            HeroClass id = Class;
            if (!Offline) { NewHeroCreation.CreateOnline(input.text, id); return; }
            bool named = NetMode.IsOffline; // a dev host takes its name from the connect screen
            offlineOpen = false; // closed before the spawn (the list must not reopen over the new hero)
            string problem = NewHeroCreation.CreateOffline(offlineSlot, id, input.text, named, offlineOverGame);
            if (problem != null) { offlineOpen = true; offlineStatus = problem; }
        }

        void OnDestroy() { if (instance == this) instance = null; }
    }
}
