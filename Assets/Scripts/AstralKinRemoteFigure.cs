using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// The animated Astral Kin figure for a hero that is NOT the local player (other online players, the sparring bot of --bot battlemage-duel).
    /// 26/12/2026, user: "sao con battlemage nó nhỏ hơn mechanic dữ vậy": only the local hero got the animated figure (AstralKinDemo); every
    /// other hero showed HeroRenderer's static still at an old ppu, about two thirds the size. This draws the same figure classes the local hero
    /// uses (rabbit / cat / fox / deer / wolf / lion walk rig) with the same ppu and root scale, driven by the hero's replicated state.
    /// Owned by HeroRenderer (created on the first Show of a non-local hero, released with it). Riding and death fall back to the still.
    /// </summary>
    public sealed class AstralKinRemoteFigure
    {
        readonly Transform root;
        readonly SpriteRenderer body, shadow;
        AstralRabbitMechanic rabbit;
        AstralCatBattlemage cat;
        AstralFoxArcher fox;
        AstralWolfAssassin wolf;
        AstralDeerCleric deer;
        AstralKinWalkFigure walk;
        Vector2 lastFeet;
        bool hasLast;

        public static AstralKinRemoteFigure TryCreate(HeroClassDef cls, Transform parent)
        {
            string figure = AstralKinDemo.FigureFor(cls);
            Texture2D tex = Resources.Load<Texture2D>("Sprites/astral-kin/" + figure);
            if (tex == null) return null;
            var f = new AstralKinRemoteFigure(figure, tex, parent);
            if (f.rabbit == null && f.cat == null && f.fox == null && f.wolf == null && f.deer == null && f.walk == null) { f.Release(); return null; }
            return f;
        }

        AstralKinRemoteFigure(string figure, Texture2D tex, Transform parent)
        {
            float ppu = AstralKinDemo.FigurePpu;
            var go = new GameObject("AstralKinRemote_" + figure);
            root = go.transform;
            root.SetParent(parent, false);
            shadow = ProceduralSprites.Child(root, "Shadow", ProceduralSprites.Shadow());
            shadow.transform.localScale = new Vector3(10f, 10f, 1f);
            shadow.color = new Color(0f, 0f, 0f, 0.3f);
            body = ProceduralSprites.Child(root, "Body", figure == "cleric-deer" ? null : Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0f), ppu));
            if (figure == "cleric-deer") deer = new AstralDeerCleric(body, tex, ppu, Resources.Load<Shader>("Shaders/AstralDeer"));
            else if (figure == "mechanic-rabbit") rabbit = AstralRabbitMechanic.Create(body, ppu);
            else if (figure == "archer-fox") fox = AstralFoxArcher.Create(body, ppu);
            else if (figure == "battlemage-cat") cat = AstralCatBattlemage.Create(body, ppu);
            else if (figure == "assassin-wolf") wolf = AstralWolfAssassin.Create(body, ppu);
            else if ((walk = AstralKinWalkFigure.TryCreate(figure, ppu, body.sprite)) != null) walk.Attach(body);
            GroundShadowBlobs.Attach(shadow, ShadowKind.Hero, null, 0.3f, null, deer != null ? 444f / ppu : tex.height / ppu, go.GetComponentsInChildren<SpriteRenderer>(true));
        }

        /// <summary>Shows / hides the whole figure (riding and death use HeroRenderer's still instead).</summary>
        public void SetVisible(bool on)
        {
            if (root.gameObject.activeSelf != on) root.gameObject.SetActive(on);
            if (!on) hasLast = false;
        }

        /// <summary>One frame for `hero` at its feet. orderBase = GameConfig.OrderBase(feetY); hurt = red tint.</summary>
        public void Draw(HeroController hero, int orderBase, bool hurt, float alpha)
        {
            SetVisible(true);
            Vector2 feet = hero.Position;
            bool moving = hasLast && (feet - lastFeet).sqrMagnitude > 0.0001f;
            lastFeet = feet; hasLast = true;
            float s = AstralKinDemo.FigureRootScale;
            Vector3 parentScale = root.parent != null ? root.parent.lossyScale : Vector3.one;
            root.position = new Vector3(feet.x, feet.y, root.position.z);
            root.localScale = new Vector3(s / Mathf.Max(0.001f, Mathf.Abs(parentScale.x)), s / Mathf.Max(0.001f, Mathf.Abs(parentScale.y)), 1f);
            shadow.sortingOrder = orderBase;
            if (walk != null) { walk.Update(hero, moving, false, orderBase); return; }
            if (deer != null) deer.Draw(hero, moving);
            else if (rabbit != null) rabbit.Draw(hero, moving);
            else if (fox != null) fox.Draw(hero, moving);
            else if (cat != null) cat.Draw(hero, moving);
            else if (wolf != null) wolf.Draw(hero, moving);
            body.sortingOrder = orderBase + 3;
            Color c = hurt ? new Color(1f, 0.72f, 0.72f, alpha) : new Color(1f, 1f, 1f, alpha);
            body.color = c;
        }

        public void Release()
        {
            walk?.ClearBeachArt();
            walk?.ReleaseBladePalette();
            rabbit?.Release(); cat?.Release(); fox?.Release(); wolf?.Release(); deer?.Release();
            if (root != null) Object.Destroy(root.gameObject);
        }
    }
}
