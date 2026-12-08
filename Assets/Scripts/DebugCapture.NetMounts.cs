using System.Collections;
using System.Globalization;
using UnityEngine;
using ZenoniaProto.Net;
using ZenoniaProto.Rpg;

namespace ZenoniaProto
{
    /// <summary>
    /// Scripted client rounds for Tools/net-mount-gems-test.ps1 (account mounts + Star Gem, plans/261206-1545-star-gem-premium-currency-mount-shop): the same InvOps the Mount Shop sends,
    /// answered by the real zone and server-api. Judged by what the script reads back from the API (account mounts, wallet, ledger); the PASS / FAIL lines here are the client's view.
    /// </summary>
    public partial class DebugCapture
    {
        static string MountLine()
        {
            AccountState a = Me.Account;
            return "gold=" + Me.Gold + " gems=" + (a != null ? a.Gems : -1) + " free=" + (a != null ? a.gemFree : -1) + " paid=" + (a != null ? a.gemPaid : -1) + " mounts=[" + (a != null ? string.Join(",", a.mounts) : "-") + "] pick=" + Me.MountPick;
        }

        /// <summary>Gold mount twice, a premium mount for gold, then Star Gem: Leon (enough), Kirin (too few gems left).</summary>
        IEnumerator MountBuyRound()
        {
            yield return TUntil(() => Me.Account != null && Me.Account.Gems > 0, 15f, "the wallet from the account push");
            P("start " + MountLine());
            int gold = Me.Gold, gems = Me.Account.Gems, gale = MountRules.IndexOf("galebeak"), leon = MountRules.IndexOf("leon"), kirin = MountRules.IndexOf("kirin");
            NetClient.SendInvAction(InvOp.MountBuy, "", (byte)gale);
            yield return AnsweredState();
            P((Me.OwnsMount("galebeak") && Me.Gold == gold - 50000 && Me.MountPick == "galebeak" ? "PASS" : "FAIL") + " Galebeak bought for 50,000 G: " + MountLine());
            gold = Me.Gold;
            NetClient.SendInvAction(InvOp.MountBuy, "", (byte)gale);
            yield return AnsweredState();
            P((Me.Gold == gold ? "PASS" : "FAIL") + " a second Galebeak is refused, gold unchanged");
            NetClient.SendInvAction(InvOp.MountBuy, "", (byte)leon);
            yield return AnsweredState();
            P((!Me.OwnsMount("leon") && Me.Gold == gold ? "PASS" : "FAIL") + " a premium mount cannot be bought with gold");
            NetClient.SendInvAction(InvOp.GemShopBuy, "", (byte)leon);
            yield return AnsweredState();
            P((Me.OwnsMount("leon") && Me.Account.Gems == gems - 990 && Me.Gold == gold && Me.MountPick == "leon" ? "PASS" : "FAIL") + " Leon bought for 990 Star Gem: " + MountLine());
            gems = Me.Account.Gems;
            NetClient.SendInvAction(InvOp.GemShopBuy, "", (byte)kirin);
            yield return AnsweredState();
            P((!Me.OwnsMount("kirin") && Me.Account.Gems == gems ? "PASS" : "FAIL") + " Kirin refused for lack of gems, wallet unchanged");
            NetClient.SendInvAction(InvOp.MountPick, "", (byte)gale);
            yield return AnsweredState();
            P((Me.MountPick == "galebeak" ? "PASS" : "FAIL") + " equipping an owned mount");
            NetClient.SendInvAction(InvOp.MountPick, "", (byte)kirin);
            yield return AnsweredState();
            P((Me.MountPick == "galebeak" ? "PASS" : "FAIL") + " equipping a mount the account does not own is refused");
            NetClient.SendInvAction(InvOp.MountPick, "", (byte)leon);
            yield return AnsweredState();
            P("bought " + MountLine());
            yield return new WaitForSeconds(1.5f);
            Application.Quit();
        }

        /// <summary>A fresh join: what the account and the hero remember.</summary>
        IEnumerator MountShowRound()
        {
            yield return TUntil(() => Me.Account != null, 15f, "the account push");
            yield return new WaitForSeconds(1f);
            P("mounts-final " + MountLine() + " speedMul=" + MountRules.SpeedMul(Me.PickedMount).ToString("0.00", System.Globalization.CultureInfo.InvariantCulture));
            Application.Quit();
        }

        /// <summary>Walks right for `seconds` and returns the path speed (units / s) of this hero, as the client predicts it.</summary>
        IEnumerator WalkSpeed(HeroController hero, float seconds, System.Action<float> done)
        {
            Vector2 last = hero.Position;
            float dist = 0f, t = 0f;
            bool right = true;
            while (t < seconds)
            {
                bool goRight = right;
                InputAdapter.BotHeld = k => goRight ? k == GameKey.Right : k == GameKey.Left;
                yield return null;
                Vector2 now = hero.Position;
                dist += Vector2.Distance(now, last); last = now; t += Time.deltaTime;
                if ((int)(t * 1.2f) % 2 == 1) right = false; else right = true; // turn around every ~0.8 s: never into a wall for long
            }
            InputAdapter.BotHeld = null;
            done(dist / Mathf.Max(0.01f, t));
        }

        /// <summary>A: walks on foot, then asks to ride (the C key's effect: MountWanted) and walks again; the speed must be 1.40x, the server must agree (client B's view, no reconcile storm).</summary>
        IEnumerator MountRideRound(string partner)
        {
            yield return TUntil(() => GameSession.Hero != null && Me.Account != null && HeroNamed(partner) != null, 60f, "the zone and " + partner);
            HeroController hero = GameSession.Hero;
            yield return new WaitForSeconds(2f);
            float foot = 0f, ride = 0f;
            yield return WalkSpeed(hero, 2.5f, v => foot = v);
            int fixes = (int)NetStats.Current.Get("reconcilesCorrected");
            hero.MountWanted = true; // what the C key does online
            yield return TUntil(() => hero.Riding != null, 5f, "riding after the Mounted bit");
            P((hero.Riding != null && hero.Riding.Id == Me.MountPick ? "PASS" : "FAIL") + " riding " + (hero.Riding != null ? hero.Riding.Name : "nothing"));
            yield return new WaitForSeconds(1.2f); // B sees the mount, the zone has the bit
            yield return WalkSpeed(hero, 3f, v => ride = v);
            int fixesRiding = (int)NetStats.Current.Get("reconcilesCorrected") - fixes;
            P("speeds foot=" + foot.ToString("F1", CultureInfo.InvariantCulture) + " ride=" + ride.ToString("F1", CultureInfo.InvariantCulture) + " ratio=" + (ride / Mathf.Max(0.01f, foot)).ToString("F2", CultureInfo.InvariantCulture) + " corrections=" + fixesRiding);
            float ratio = ride / Mathf.Max(0.01f, foot);
            P((ratio > 1.3f && ratio < 1.5f ? "PASS" : "FAIL") + " the predicted speed on a mount is 1.40x the foot speed");
            P((fixesRiding <= 4 ? "PASS" : "FAIL") + " the zone agrees with the predicted speed (few corrections while riding)");
            yield return new WaitForSeconds(3f);
            hero.MountWanted = false;
            yield return TUntil(() => hero.Riding == null, 5f, "getting off");
            P((hero.Riding == null ? "PASS" : "FAIL") + " got off");
            yield return new WaitForSeconds(4f); // B sees it
            Application.Quit();
        }

        /// <summary>B: watches A. The mount must show on the proxy (name), and the zone-driven speed on the mount must be 1.40x the foot speed.</summary>
        IEnumerator MountSeeRound(string partner)
        {
            yield return TUntil(() => HeroNamed(partner) != null, 60f, "see " + partner);
            HeroController other = HeroNamed(partner);
            float footDist = 0f, footTime = 0f, rideDist = 0f, rideTime = 0f;
            bool sawRide = false, sawOff = false;
            Vector2 last = other.Position;
            float start = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - start < 45f && !(sawRide && sawOff))
            {
                yield return null;
                Vector2 now = other.Position;
                float d = Vector2.Distance(now, last); last = now;
                bool riding = other.Riding != null;
                if (riding) sawRide = true; else if (sawRide) sawOff = true;
                if (d > 0.02f && d < 20f) { if (riding) { rideDist += d; rideTime += Time.deltaTime; } else if (!sawRide) { footDist += d; footTime += Time.deltaTime; } }
            }
            float foot = footDist / Mathf.Max(0.01f, footTime), ride = rideDist / Mathf.Max(0.01f, rideTime), ratio = ride / Mathf.Max(0.01f, foot);
            P((sawRide ? "PASS" : "FAIL") + " sees " + partner + " mounted");
            P((sawOff ? "PASS" : "FAIL") + " sees " + partner + " get off");
            P("seen speeds foot=" + foot.ToString("F1", CultureInfo.InvariantCulture) + " ride=" + ride.ToString("F1", CultureInfo.InvariantCulture) + " ratio=" + ratio.ToString("F2", CultureInfo.InvariantCulture));
            P((ratio > 1.25f && ratio < 1.55f ? "PASS" : "FAIL") + " server-side speed on the mount is about 1.40x (what the zone replicated)");
            Application.Quit();
        }

        /// <summary>Joined and waiting: when the script has granted gems and made the signal file, asks the zone for a wallet refresh (what the Mount Shop does when it opens).</summary>
        IEnumerator MountRefreshRound()
        {
            string signal = NetLaunchArgs.Arg(System.Environment.GetCommandLineArgs(), "--signal-file");
            yield return TUntil(() => Me.Account != null, 15f, "the account push");
            int before = Me.Account.Gems;
            P("gems-before " + before);
            float start = Time.realtimeSinceStartup;
            while (!System.IO.File.Exists(signal) && Time.realtimeSinceStartup - start < 60f) yield return null;
            NetClient.SendInvAction(InvOp.GemShopBuy, "", PlayerRpg.RefreshSlot);
            yield return AnsweredState();
            P((Me.Account.Gems == before + 300 ? "PASS" : "FAIL") + " the refresh shows the 300 gems granted while online: " + before + " -> " + Me.Account.Gems);
            Application.Quit();
        }
    }
}
