using UnityEngine;
using ZenoniaProto.Net;
using ZenoniaProto.Rpg;

namespace ZenoniaProto
{
    /// <summary>
    /// What happens after a hero dies, and the two Cleric effects that touch it (19/12/2026):
    ///  - A PLAYER hero stays down (lying where it fell) until its player asks to return to town (button / R key -> Respawn(): start of the map,
    ///    -10 % EXP, full HP / MP) or an ally's Divine Ascension stands it up (ReviveByAlly: 50 % HP / MP, no EXP loss, 1500 ms invulnerable).
    ///    Online the request is NetOp.Revive; the server calls Respawn for the hero that sent it. Offline the local button calls it directly.
    ///  - AI / scripted / debug-party heroes keep the old 1400 ms auto respawn, so bots and capture runs never hang on the ground.
    ///  - Purification (Cleanse): every hero debuff off, then DebuffImmunity ignores new ones (TakeWantedSkillHit, PredictFreeze).
    /// </summary>
    public partial class HeroController
    {
        readonly DebuffImmunity debuffImmunity = new DebuffImmunity();
        float netImmuneEndMs; // client copy of the server's immunity (HeroStatus kind None): the server-clock instant it ends, for PredictFreeze

        /// <summary>A hero a person plays: the server's hero of a remote player (StepGate), the online predicted hero, the offline / host own hero. Not scripted (AiPressed) ones.</summary>
        bool ControlledByPlayer { get { return predicted || StepGate != null || (AiPressed == null && this == LocalPlayer.Hero); } }

        /// <summary>Dev test dummy (DevReviveKey, Shift+F11): a scripted ally that stays down until revived instead of getting up after 1400 ms.</summary>
        public bool DevHoldDeath;

        /// <summary>Dead and waiting for its player's choice (no auto respawn).</summary>
        public bool AwaitsReturnToTown { get { return dead && ControlledByPlayer; } }

        /// <summary>Ms this hero has been down (0 while alive).</summary>
        public float DeadForMs { get { return dead ? deathTimer : 0f; } }

        /// <summary>The "Return to town" button may show and the request is accepted.</summary>
        public bool CanReturnToTown { get { return AwaitsReturnToTown && deathTimer >= ReviveCleanseRules.ReturnMinDeadMs; } }

        /// <summary>Death step of StepOnce: counts the time down; AI heroes get up by themselves, a player's hero waits for ReturnToTown / an ally.</summary>
        void StepDead(float dtMs)
        {
            deathTimer += dtMs;
            if (!predicted && deathTimer >= RespawnMs && !ControlledByPlayer && !DevHoldDeath) Respawn(); // a predicting client waits for the server's respawn
        }

        /// <summary>The player chose "Return to town". Server / offline / host: respawns now; the online client sends the request and waits for the server's respawn. False when it is not allowed yet.</summary>
        public bool RequestReturnToTown()
        {
            if (!CanReturnToTown) return false;
            if (predicted) return NetClient.SendReturnToTown();
            Respawn();
            return true;
        }

        /// <summary>Server: the NetOp.Revive of this hero's player arrived (same rules as the button).</summary>
        public void OnReturnToTownRequest() { if (!predicted && !proxy) RequestReturnToTown(); }

        /// <summary>The player is leaving while dead (disconnect, quit): pays the penalty and saves the hero at the start of the map, not where it fell.</summary>
        public void ForceReturnToTown() { if (dead && !predicted && !proxy) Respawn(); }

        /// <summary>
        /// Divine Ascension (authority): stands this dead hero up where it lies, 50 % HP / MP, no EXP penalty, 1500 ms invulnerable; cooldowns, buffs and gear untouched.
        /// Everybody sees it through NetEventBus.HeroRespawned(this, reviver), which clients answer with ClericReviveFx.Play.
        /// </summary>
        public bool ReviveByAlly(HeroController reviver)
        {
            if (!dead || predicted || proxy) return false;
            dead = false;
            castLeft = 0f; afterCastLeft = 0f; castSkill = 0;
            hurt = 0f; dashLeft = 0f; stabLeft = 0f; moving = false; animTimer = 0f; deathTimer = 0f;
            ClearWantedFreeze();
            wantedStatus.Clear();
            combo.Reset();
            invuln = Mathf.Max(invuln, ReviveCleanseRules.ReviveInvulnMs);
            ReviveCleanseRules.ApplyAllyRevive(rpg);
            NetEventBus.HeroRespawned(this, reviver);
            if (reviver != null) NetEventBus.Toast(this, "Revived by " + (string.IsNullOrEmpty(reviver.PlayerName) ? "an ally" : reviver.PlayerName), new Color(0.75f, 1f, 0.7f));
            return true;
        }

        // ---- Purification ----

        /// <summary>True while a Purification keeps new debuffs off (authority clock; a client uses netImmuneEndMs in PredictFreeze).</summary>
        public bool DebuffImmune { get { return debuffImmunity.Blocks; } }

        /// <summary>Purification (authority): every debuff off (slow, chill, freeze, stun, burn, poison, mark, and the freeze timer), then `immuneMs` of immunity to new ones.</summary>
        public void Cleanse(float immuneMs)
        {
            if (dead) return;
            bool poisoned = wantedStatus.Has(StatusKind.Poison);
            wantedStatus.Clear();
            ClearWantedFreeze(); // frozenMs = 0 + the ice picture; the next snapshot's OwnerSim.FreezeLeft = 0 un-freezes the predicted copy too
            debuffImmunity.Grant(immuneMs);
            if (poisoned) NetEventBus.HeroStatus(this, StatusKind.Poison, 0f, false); // HUD poison icon / on-body effect off
            NetEventBus.HeroStatus(this, StatusKind.None, immuneMs, false); // kind None = debuff immunity: clients keep PredictFreeze from guessing a freeze during it
        }

        /// <summary>Client: a HeroStatus event of kind None = the server's immunity for `msLeft` more ms, played at server time `serverMs`.</summary>
        void ProxyImmunity(uint msLeft, double serverMs) { netImmuneEndMs = msLeft > 0 ? (float)serverMs + msLeft : 0f; }

        bool NetImmune { get { return netImmuneEndMs > 0f && netImmuneEndMs > NetClient.ServerNowMs; } }
    }
}
