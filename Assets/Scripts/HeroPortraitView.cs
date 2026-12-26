using UnityEngine;
using UnityEngine.UI;
using ZenoniaProto.Rpg;

namespace ZenoniaProto
{
    /// <summary>
    /// The hero in the bag window: a live paper-doll HeroRenderer breathing in its idle row facing down (PortraitDir), wearing the real weapon and offhand with their enhance effect, filmed far off the map by its own camera.
    /// The texture clears to transparent and is shown premultiplied (UiPremultiplied), so the additive enhance layers still light up without a backdrop.
    /// </summary>
    public sealed class HeroPortraitView : MonoBehaviour
    {
        const int TextureW = 672, TextureH = 528;      // twice the 336 x 264 box: the art is 8 px per world unit, so it never gets softer than the game
        const float CameraHalfHeight = 16f, FeetAboveBottom = 7f, IdleFps = 6f; // the Warrior's sword tip hangs below his feet
        const float WarriorShiftX = 0f; // the box is wide enough for his body to stand in the middle with the sword beside him
        // Facing down (the user wants the hero facing the player here, 2026-11-03). The worn weapon shows only where the idle-down row is a paper doll:
        // Warrior and Assassin; the Wizard, Mechanic and Cleric rows are painted art with a fixed weapon (anchor fallback) until they get a doll too.
        const int PortraitDir = 0; // HeroRenderer.DirNames: down
        static readonly Vector3 Stage = new Vector3(-34000f, -30000f, 0f); // far outside every map, apart from HeroSelectPreview's stage

        readonly HeroRenderer[] views = new HeroRenderer[HeroClassDef.ById.Length];
        RenderTexture texture;
        Camera cam;
        HeroRenderer view;
        int frame;
        float clock;

        public void Init(RawImage image)
        {
            texture = new RenderTexture(TextureW, TextureH, 0, RenderTextureFormat.ARGB32) { filterMode = FilterMode.Bilinear };
            image.texture = texture;
            image.raycastTarget = false;
            Shader premultiplied = Resources.Load<Shader>("Shaders/UiPremultiplied");
            if (premultiplied != null)
            {
                image.material = new Material(premultiplied) { name = "Ui_HeroPortrait" };
                image.material.SetFloat("_Gain", PortraitGain);
            }
            var go = new GameObject("HeroPortraitCamera");
            go.transform.SetParent(transform, false);
            go.transform.position = Stage + new Vector3(0f, CameraHalfHeight - FeetAboveBottom, -10f);
            cam = go.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = CameraHalfHeight;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.clear;
            cam.targetTexture = texture;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 30f;
            cam.enabled = false;
            Camera.onPreRender += BeforeRender;
            Camera.onPostRender += AfterRender;
        }

        // 23/12/2026 user: "tại sao nhân vật bị tối trong profile": the map's unit grade (_UnitGrade, SunshoreHarmony: warm ambient multiply, saturation, contrast)
        // is made to sit the hero in the beach light; on the bright menu paper it only darkens him. This camera renders with the grade off.
        static readonly int GradeId = Shader.PropertyToID("_UnitGrade");
        /// <summary>The map camera adds bloom (BloomEffect) on top; the film has none, so the portrait is shown this much brighter to read the same.</summary>
        const float PortraitGain = 1.1f;
        Vector4 savedGrade;
        bool gradeOff;

        void BeforeRender(Camera c)
        {
            if (c != cam) return;
            savedGrade = Shader.GetGlobalVector(GradeId);
            Shader.SetGlobalVector(GradeId, new Vector4(savedGrade.x, savedGrade.y, savedGrade.z, 0f));
            gradeOff = true;
        }

        void AfterRender(Camera c)
        {
            if (c != cam || !gradeOff) return;
            Shader.SetGlobalVector(GradeId, savedGrade);
            gradeOff = false;
        }

        /// <summary>Dresses the hero of this class (built on first use) and starts filming.</summary>
        public void Show(HeroClassDef def, Item weapon, Item offhand, PlayerState worn = null)
        {
            // 23/12/2026 user: "con thỏ trong ô equipment tại sao là con thỏ cũ": on the map the Mechanic is drawn as the new rabbit (AstralKinDemo + AstralRabbitMechanic),
            // so the portrait shows that figure's idle-down still too (own material, ink outline), never the old paper doll. No ground shadow in the portrait.
            if (def.Id == HeroClass.Mechanic && AstralKinDemo.DrawsAnimal(GameSession.Hero) && ShowRabbit()) return;
            if (rabbitRoot != null) rabbitRoot.SetActive(false);
            if (def.Id == HeroClass.Cleric && AstralKinDemo.DrawsAnimal(GameSession.Hero) && ShowDeer()) return; // same for the deer (its own AstralDeer paint)
            if (deerRoot != null) deerRoot.SetActive(false);
            int i = (int)def.Id;
            if (views[i] == null)
            {
                var go = new GameObject("Portrait_" + def.Name);
                go.transform.SetParent(transform, false);
                go.transform.position = Stage;
                views[i] = go.AddComponent<HeroRenderer>();
                views[i].Init(def, HeldGearData.Load(def)); // the class's Astral Kin animal still (HeroRenderer)
            }
            if (view != null && view != views[i]) view.gameObject.SetActive(false);
            view = views[i];
            view.gameObject.SetActive(true);
            view.SetEquipmentGear(weapon, offhand);
            view.HideGroundShadow(); // user: no shadow under the hero in the menu
            cam.transform.position = Stage + new Vector3(def.Id == HeroClass.Warrior ? WarriorShiftX : 0f, CameraHalfHeight - FeetAboveBottom, -10f);
            view.Show("idle", PortraitDir, frame, 0, 1f);
            cam.enabled = true;
        }

        public void Stop()
        {
            cam.enabled = false;
            if (view != null) view.gameObject.SetActive(false);
            if (rabbitRoot != null) rabbitRoot.SetActive(false);
            if (deerRoot != null) deerRoot.SetActive(false);
        }

        // ---- the Cleric deer (still): pose 0 of its sheet, 309 px x 1.51 / 29 = ~16 units like the rabbit ----
        GameObject deerRoot;
        AstralDeerCleric deer;

        bool ShowDeer()
        {
            if (deerRoot == null)
            {
                Texture2D sheet = Resources.Load<Texture2D>("Sprites/astral-kin/cleric-deer");
                Shader shader = Resources.Load<Shader>("Shaders/AstralDeer");
                if (sheet == null || shader == null || !shader.isSupported) return false;
                deerRoot = new GameObject("Portrait_ClericDeer");
                deerRoot.transform.SetParent(transform, false);
                deerRoot.transform.position = Stage;
                var body = new GameObject("Body").AddComponent<SpriteRenderer>();
                body.transform.SetParent(deerRoot.transform, false);
                deer = new AstralDeerCleric(body, sheet, RabbitPpu, shader);
            }
            if (view != null) view.gameObject.SetActive(false);
            if (rabbitRoot != null) rabbitRoot.SetActive(false);
            deerRoot.SetActive(true);
            deer.ShowStill();
            cam.transform.position = Stage + new Vector3(0f, CameraHalfHeight - FeetAboveBottom, -10f);
            cam.enabled = true;
            view = null;
            return true;
        }

        // ---- the new Mechanic rabbit (still) ----
        // Its idle frame is 398 px tall at size 1.16: ppu 29 makes it ~16 units, the height the paper doll has in this 32-unit-tall shot (StarJournalSpread.HeroBox).
        const float RabbitPpu = 29f;
        GameObject rabbitRoot;
        AstralRabbitMechanic rabbit;

        bool ShowRabbit()
        {
            if (rabbitRoot == null)
            {
                rabbitRoot = new GameObject("Portrait_MechanicRabbit");
                rabbitRoot.transform.SetParent(transform, false);
                rabbitRoot.transform.position = Stage;
                var body = new GameObject("Body").AddComponent<SpriteRenderer>();
                body.transform.SetParent(rabbitRoot.transform, false);
                rabbit = AstralRabbitMechanic.Create(body, RabbitPpu);
                if (rabbit == null) { Destroy(rabbitRoot); rabbitRoot = null; return false; }
            }
            if (view != null) view.gameObject.SetActive(false);
            if (deerRoot != null) deerRoot.SetActive(false);
            rabbitRoot.SetActive(true);
            rabbit.ShowStill();
            cam.transform.position = Stage + new Vector3(0f, CameraHalfHeight - FeetAboveBottom, -10f);
            cam.enabled = true;
            view = null; // Tick has no idle row to step for the still
            return true;
        }

        /// <summary>Hidden-window review captures cannot rely on Unity's automatic camera rendering.</summary>
        public void RenderForCapture() { if (cam != null && cam.enabled) cam.Render(); }

        public void Tick(float dt)
        {
            if (view == null || !cam.enabled) return;
            clock += dt;
            float each = 1f / IdleFps;
            if (clock < each) return;
            clock -= each;
            int count = view.FrameCount("idle", PortraitDir);
            frame = count > 0 ? (frame + 1) % count : 0;
            view.Show("idle", PortraitDir, frame, 0, 1f);
        }

        void OnDestroy()
        {
            Camera.onPreRender -= BeforeRender;
            Camera.onPostRender -= AfterRender;
            if (texture != null) texture.Release();
        }
    }
}
