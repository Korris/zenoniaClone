using UnityEngine;
using ZenoniaProto.Rpg;

namespace ZenoniaProto
{
    /// <summary>
    /// A quest giver's quest side: the bobbing marker above his TownNpc body ("?" = quest available, "!" = ready to turn in) and Talk(), which picks
    /// the dialogue for the quest state and chains into the quest offer / reward. Online and offline: the state comes from the hero's QuestLog; the body, shadow and
    /// talk range belong to TownNpc.
    /// </summary>
    public sealed class ElderNpc : MonoBehaviour
    {
        const float BodyHeight = 24f;

        string npcId;
        Transform markerAvailable, markerReady;

        /// <summary>Adds the quest markers to a villager that gives quests.</summary>
        public static void Attach(TownNpc npc) { npc.gameObject.AddComponent<ElderNpc>().Build(npc.Def.Id); }

        void Build(string id)
        {
            npcId = id;
            int order = GameConfig.OrderBase(transform.position.y);
            markerAvailable = BuildMarker("MarkerAvailable", true, order + 5);
            markerReady = BuildMarker("MarkerReady", false, order + 5);
        }

        /// <summary>"!" = the win-quest-icon ring; "?" = a navy disc with a gold rim + a pixel "?" glyph, since the art only has the "!".</summary>
        Transform BuildMarker(string name, bool question, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            if (!question)
            {
                var tex = Resources.Load<Texture2D>("Sprites/ui/win-quest-icon");
                if (tex == null) return go.transform;
                Sprite s = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), tex.width / 10f, 0, SpriteMeshType.FullRect);
                ProceduralSprites.Child(go.transform, "Icon", s).sortingOrder = order;
                return go.transform;
            }
            SpriteRenderer rim = ProceduralSprites.Child(go.transform, "Rim", UiSprites.Circle());
            rim.color = new Color(1f, 0.8f, 0.3f); rim.sortingOrder = order; rim.transform.localScale = Vector3.one * 8.4f;
            SpriteRenderer disc = ProceduralSprites.Child(go.transform, "Disc", UiSprites.Circle());
            disc.color = new Color(0.04f, 0.08f, 0.17f); disc.sortingOrder = order + 1; disc.transform.localScale = Vector3.one * 7.2f;
            SpriteRenderer glyph = ProceduralSprites.Child(go.transform, "Glyph", QuestionMarkGlyph());
            glyph.color = new Color(1f, 0.85f, 0.35f); glyph.sortingOrder = order + 2;
            return go.transform;
        }

        static Sprite questionMark;

        /// <summary>7 x 9 pixel "?" (the quest-icon art only has the "!"), point filtered, about 5.5 world units tall.</summary>
        static Sprite QuestionMarkGlyph()
        {
            if (questionMark != null) return questionMark;
            string[] rows = { ".#####.", "##...##", "##...##", "....##.", "...##..", "...##..", ".......", "...##..", "...##.." };
            var tex = new Texture2D(7, 9, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < 9; y++)
                for (int x = 0; x < 7; x++) tex.SetPixel(x, 8 - y, rows[y][x] == '#' ? Color.white : Color.clear);
            tex.Apply(false, true);
            questionMark = Sprite.Create(tex, new Rect(0, 0, 7, 9), new Vector2(0.5f, 0.5f), 9f / 5.5f, 0, SpriteMeshType.FullRect);
            return questionMark;
        }

        /// <summary>Starts the conversation that fits the quest state. False = this villager has no quest to talk about (or no hero yet).</summary>
        public static bool Talk(string npcId)
        {
            QuestLog log = QuestTracker.Log;
            QuestDef q = log != null ? log.TalkAbout(npcId) : null;
            if (q == null) return false;
            if (log.StateOf(q) == QuestState.Done && GearShops.IsSeller(npcId)) return false; // a finished smith quest: the shop is what he is for
            switch (log.StateOf(q))
            {
                case QuestState.Available:
                    NpcDialogueBox.Open(q.GiverName, Portrait(npcId), q.OfferLines, () => QuestOfferWindow.Open(q, () => QuestTracker.Accept(q)));
                    break;
                case QuestState.Active:
                    var lines = (string[])q.ActiveLines.Clone();
                    lines[lines.Length - 1] += "\n(" + q.MonsterName + "  " + log.ProgressOf(q) + " / " + q.Count + ")";
                    NpcDialogueBox.Open(q.GiverName, Portrait(npcId), lines, null);
                    break;
                case QuestState.ReadyToTurnIn:
                    NpcDialogueBox.Open(q.GiverName, Portrait(npcId), q.ReadyLines, () => QuestTracker.TurnIn(q));
                    break;
                default:
                    NpcDialogueBox.Open(q.GiverName, Portrait(npcId), q.DoneLines, null);
                    break;
            }
            return true;
        }

        /// <summary>The giver's own face (Sprites/village/npcs/<art>_face), or the old elder portrait when he has none.</summary>
        static Sprite Portrait(string npcId)
        {
            NpcDef def = NpcDefs.Get(npcId);
            Sprite face = def != null ? TownNpc.Portrait(def.Art) : null;
            return face != null ? face : UiArt.Win("portrait-elder");
        }

        void Update()
        {
            float bob = Mathf.Sin(Time.time * 3f) * 1.2f;
            markerAvailable.localPosition = new Vector3(0f, BodyHeight + 9f + bob, 0f);
            markerReady.localPosition = markerAvailable.localPosition;
            QuestLog log = QuestTracker.Log;
            QuestMarker marker = log != null ? log.MarkerFor(npcId) : QuestMarker.None;
            markerAvailable.gameObject.SetActive(marker == QuestMarker.Available);
            markerReady.gameObject.SetActive(marker == QuestMarker.Ready);
        }
    }
}
