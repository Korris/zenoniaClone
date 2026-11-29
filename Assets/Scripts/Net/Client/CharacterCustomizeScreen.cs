using UnityEngine;
using UnityEngine.UI;
using ZenoniaProto.Api;
using ZenoniaProto.Rpg;

namespace ZenoniaProto
{
    /// <summary>
    /// Character creation after the class pick, two steps on one screen (ChatGPT design 29/11, docs/reference/ui/character-creation-appearance/):
    /// 1. Customize Character: hair style + hair colour on the left, the live hero on its pedestal in the middle (turn arrows), face style + eye colour on
    ///    the right, Back / Random / Next. Every thumbnail is rendered from the real game layers (CharacterCustomizeScreen.Thumbs.cs), the choices are
    ///    read from the class's layered set at runtime (hair / face names, eye ramps), so new faces and hairstyles appear by themselves; a class whose set has
    ///    no face layers shows a note instead of the face and eye sections. Outfit colour is not offered (every layered body keeps its painted outfit).
    /// 2. Name & Create: the hero again, the name field (dice = random name), the name rule, the error line, Back / Create Character.
    /// All four picks go into one CharacterAppearanceData (hairStyle, hairColorIndex, faceStyle, eyeColorIndex).
    /// Online (AccountPage.Customize): the look goes with the create request (AccountFlow.PendingLook), server refusals show on the name step.
    /// Offline (OpenOffline + the empty slot): CREATE spawns the hero in that slot (GameSession.CreateInSlot), which its save keeps from then on.
    /// A dev host only picks the look: Next is CONFIRM and spawns it (GameSession.Spawn). Back on step 1 returns to the class choice on the same class.
    /// </summary>
    public sealed partial class CharacterCustomizeScreen : MonoBehaviour
    {
        const int NameMax = 16;
        const string NameHint = "3-16 letters, digits or _ (underscore)";

        static CharacterCustomizeScreen instance;
        static HeroClass? offlineClass;          // offline / host new hero: the class picked on the hero select; null = the online flow (or closed)
        static bool offlineOverGame;             // opened from the in-game change hero screen
        static CharacterAppearanceData offlineLook;
        static int offlineSlot = -1;             // offline: the save slot the new hero goes into
        static string offlineStatus = "";        // offline: why CREATE refused the name
        static readonly System.Random Dice = new System.Random();

        HeroPreviewStage preview;
        bool hintDirty = true;
        bool nameStep;                           // step 2 is up
        int previewDir;                          // Dir8 of the live hero (turn arrows)
        Choices choices = Choices.None;
        CharacterAppearanceData shown;

        public static bool IsShown { get { return instance != null && instance.root != null && instance.root.gameObject.activeSelf; } }
        /// <summary>The offline appearance step is up (the hero select hides meanwhile; class keys do nothing).</summary>
        public static bool OfflineOpen { get { return offlineClass.HasValue; } }

        public static CharacterCustomizeScreen Create(Transform parent)
        {
            var go = new GameObject("CharacterCustomizeScreen");
            go.transform.SetParent(parent, false);
            instance = go.AddComponent<CharacterCustomizeScreen>();
            return instance;
        }

        /// <summary>
        /// Offline / host: the look of a new hero of this class, before it spawns. overGame = from the change hero screen over a running game.
        /// slot = the empty save slot the offline hero goes into (-1 = the first free one); a dev host has no saves and is not named here.
        /// </summary>
        public static void OpenOffline(HeroClass id, bool overGame, int slot = -1)
        {
            offlineClass = id;
            offlineOverGame = overGame;
            offlineSlot = slot;
            offlineStatus = "";
            offlineLook = Choices.Of(id).Random(Dice);
        }

        // ---- capture scripts ----
        public static void TestSetName(string name) { if (instance != null && instance.input != null) instance.input.text = name ?? ""; }
        public static void TestPick(int hair, int outfit) { if (instance != null) instance.OnHairColor(hair); }
        public static HeroRenderer TestPreviewHero { get { return instance != null && instance.preview != null ? instance.preview.ViewIn(0) : null; } }
        public static HeroPreviewStage TestPreview { get { return instance != null ? instance.preview : null; } }
        public static void TestConfirm() { if (instance != null) instance.Submit(); }
        public static CharacterAppearanceData TestLook { get { return instance != null ? instance.Look : null; } }
        public static bool TestOutfitHidden { get { return true; } } // no outfit colour on this screen (every layered body keeps its painted outfit)
        public static int TestStyleCount { get { return instance != null ? instance.choices.HairStyles : 0; } }
        public static int TestFaceCount { get { return instance != null ? instance.choices.Faces : 0; } }
        public static int TestEyeCount { get { return instance != null ? instance.choices.EyeColors : 0; } }
        public static bool TestNameStep { get { return instance != null && instance.nameStep; } }

        public static string TestStatus { get { return instance != null && instance.status != null ? instance.status.text : null; } }
        public static string TestHint { get { return instance != null && instance.hint != null ? instance.hint.text : null; } }

        static bool IsNameChar(char c) { return HeroNameRules.IsNameChar(c); }

        bool Offline { get { return offlineClass.HasValue; } }
        /// <summary>The hero is named on this screen: online, and offline on this device (a dev host takes its name from the connect screen).</summary>
        bool Naming { get { return !Offline || NetMode.IsOffline; } }

        /// <summary>What is wrong with the typed name: the server's rules, offline also a name another hero on this device has.</summary>
        string NameProblem(string name) { return Offline ? OfflineCharacterRoster.NameProblem(name) : AccountFlow.NameProblem(name); }
        HeroClass Class { get { return Offline ? offlineClass.Value : AccountFlow.CustomizeClass; } }
        CharacterAppearanceData Look
        {
            get { return Offline ? offlineLook : AccountFlow.PendingLook; }
            set { if (Offline) offlineLook = value; else AccountFlow.PendingLook = value; }
        }

        void Update()
        {
            bool online = ConnectScreenGui.Visible && !ConnectScreenGui.DevPageOpen && GameSession.Hero == null && AccountFlow.Page == AccountPage.Customize;
            bool want = Offline || online;
            if (want != IsShown)
            {
                if (want) Open();
                else Close();
            }
            if (!want) return;
            FitStage();
            if (shown == null || Look == null || !shown.SameLook(Look)) Refresh();
            RefreshState();
            if (nameStep && Naming && input.isFocused && CharacterFlowKit.EnterPressed()) Submit();
        }

        void Open()
        {
            if (root == null) Build();
            root.SetAsLastSibling();
            root.gameObject.SetActive(true);
            HeroClass id = Class;
            choices = Choices.Of(id);
            if (Look == null || !AccountLookFits(Look)) Look = choices.Default(Dice); // 29/11: start from the class's designed look (Random button rolls)
            input.text = ""; // a fresh hero: the name is typed (or rolled) anew
            hintDirty = true;
            previewDir = 0;
            preview.SetActive(true);
            BuildThumbs();
            ShowStep(false);
            shown = null;
            Refresh();
        }

        /// <summary>A look made by an older path (AccountFlow.Customize's random pick: style 0, no face) is kept, but rolled anew when it has no face for a face class.</summary>
        bool AccountLookFits(CharacterAppearanceData look) { return look.stored && (choices.Faces == 0 || look.eyeColorIndex >= 0 || look.faceStyle > 0); }

        void Close()
        {
            if (root == null) return;
            root.gameObject.SetActive(false);
            preview.SetActive(false);
            SetThumbsActive(false);
        }

        /// <summary>Shows the current look: card highlights, thumbnails, the hero on the pedestal. Keeps the look inside what the class has.</summary>
        void Refresh()
        {
            CharacterAppearanceData look = choices.Clamp(Look);
            if (!look.SameLook(Look)) Look = look;
            shown = look.Clone();
            preview.Set(0, Class, look, "", 1f);
            preview.SetPose(0, previewDir);
            RefreshThumbs(look);
        }

        /// <summary>Every frame: buttons wait for a running call or join; the status line; the hint turns into the rule that is broken.</summary>
        void RefreshState()
        {
            NetClient client = NetClient.Active;
            bool connecting = !Offline && client != null && client.State == ClientState.Connecting;
            bool busy = !Offline && (AccountFlow.Busy || connecting);
            createButton.interactable = nameBackButton.interactable = backButton.interactable = nextButton.interactable = diceButton.interactable = input.interactable = randomButton.interactable = !busy;
            string s = Offline ? (offlineStatus == hint.text ? "" : offlineStatus) : connecting ? client.Status : AccountFlow.Status; // offline: the hint under the name already says it
            bool bad = Offline || (AccountFlow.StatusBad && !connecting);
            ShowStatus(s, bad);
            if (!hintDirty) return;
            hintDirty = false;
            string problem = input.text.Length > 0 ? NameProblem(input.text) : null;
            hint.text = problem ?? NameHint;
            hint.color = problem != null ? NameBad : NameInk;
            clearButton.gameObject.SetActive(input.text.Length > 0);
        }

        void Change(System.Action<CharacterAppearanceData> edit)
        {
            CharacterAppearanceData look = (Look ?? choices.Random(Dice)).Clone();
            edit(look);
            Look = look;
        }

        void OnHairStyle(int i) { Change(l => l.hairStyle = Mathf.Clamp(i, 0, choices.HairStyles - 1)); }
        void OnHairColor(int i) { Change(l => l.hairColorIndex = Mathf.Clamp(i, 0, choices.HairColors - 1)); }
        void OnFace(int i) { if (i >= 0 && i < choices.Faces) Change(l => l.faceStyle = choices.FaceIds[i]); } // card i -> face id
        void OnEyeColor(int i) { Change(l => l.eyeColorIndex = Mathf.Clamp(i, 0, Mathf.Max(0, choices.EyeColors - 1))); }
        void OnRandom() { Look = choices.Random(Dice); }
        void OnTurn(int step) { previewDir = ((previewDir + step) % 8 + 8) % 8; preview.SetPose(0, previewDir); }
        void OnDice()
        {
            string name = AccountFlow.RandomName();
            for (int i = 0; i < 10 && Offline && NameProblem(name) != null; i++) name = AccountFlow.RandomName(); // offline: one no hero on this device has
            input.text = name;
        }

        /// <summary>Step 1 Back: the class choice again (same class). Step 2 Back: step 1.</summary>
        void OnBack()
        {
            if (Offline)
            {
                HeroClass id = offlineClass.Value;
                offlineClass = null;
                if (NetMode.IsOffline) CharacterListScreen.CreateOffline(id); // the class step of the new hero again, on the same class (a dev host's hero select comes back by itself)
                return;
            }
            if (AccountFlow.Busy) return;
            ConnectScreenGui.CreateHero(AccountFlow.Characters, AccountFlow.CustomizeClass); // Choose Class again, on the same class
        }

        void OnNext()
        {
            if (!Naming) { Submit(); return; } // dev host: CONFIRM spawns with the look
            ShowStep(true);
        }

        void OnNameBack() { offlineStatus = ""; ShowStep(false); }

        void Submit()
        {
            CharacterAppearanceData look = Look;
            if (Offline)
            {
                if (GameSession.Instance == null) return;
                HeroClass id = offlineClass.Value;
                string name = input.text.Trim();
                int slot = SaveStore.IsSlot(offlineSlot) ? offlineSlot : SaveStore.FirstFreeSlot();
                if (Naming)
                {
                    string problem = NameProblem(name);
                    if (problem == null && SaveStore.Enabled && (slot < 0 || SaveStore.Load(slot) != null)) problem = "No free slot left: delete a hero first";
                    if (problem != null) { offlineStatus = problem; hintDirty = true; ShowStep(true); return; }
                }
                offlineClass = null;
                if (offlineOverGame) HeroChangeScreen.Close();
                if (Naming) GameSession.Instance.CreateInSlot(slot, id, look, name);
                else GameSession.Instance.Spawn(id, look); // dev host: no saves, no name here
                return;
            }
            if (AccountFlow.Busy) return;
            AccountFlow.Create(input.text.Trim(), AccountFlow.CustomizeClass, look);
        }

        void OnDestroy() { if (instance == this) instance = null; }
    }
}
