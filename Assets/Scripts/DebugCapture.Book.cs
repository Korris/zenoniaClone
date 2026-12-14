using System;
using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// Capture flags of the Asteria Star Journal (StarJournal, book menu). After spawning:
    ///   --book profile|bag|skills|pet|quests|settings   open the book on that chapter (--open-inventory = bag, as B)
    ///   --book-bag "item:3,worn:helmet,sort,filter:1,page,discard"   Bag page states, in order
    ///   --book-skill "select:1,learn:0,assign,slot:2,respec,drag:3"  Skills page steps, in order (drag = icon held over the tray)
    ///   --book-flip skills@180     start a turn to that chapter and HOLD it at that time in ms (mid-turn frames of the 320 ms turn)
    ///   --book-flip skills         start a turn and let it play (time it with --shots)
    ///   --book-delay S             do all of the above S seconds after spawn (lets the hero portrait and the map settle)
    /// Use with --map sunshoreBeach1 --shots T --shot-path P. --ui-book off brings back the old bag / skill windows.
    /// </summary>
    public partial class DebugCapture
    {
        void DebugBook()
        {
            string[] a = Environment.GetCommandLineArgs();
            if (Arg(a, "--book") == null && Arg(a, "--book-flip") == null) return;
            string delay = Arg(a, "--book-delay");
            float wait = delay != null ? float.Parse(delay, System.Globalization.CultureInfo.InvariantCulture) : 0.5f;
            StartCoroutine(BookAfter(wait, a));
        }

        System.Collections.IEnumerator BookAfter(float wait, string[] a)
        {
            float until = Time.realtimeSinceStartup + wait;
            while (Time.realtimeSinceStartup < until) yield return null;
            JournalTab tab;
            string page = Arg(a, "--book");
            if (page != null && Enum.TryParse(page, true, out tab)) StarJournal.Open(tab);
            yield return null;
            string bag = Arg(a, "--book-bag");
            if (bag != null) foreach (string s in bag.Split(',')) Try(() => StarJournal.TestBag(s.Trim()), "--book-bag " + s);
            string skill = Arg(a, "--book-skill");
            if (skill != null) foreach (string s in skill.Split(',')) Try(() => StarJournal.TestSkill(s.Trim()), "--book-skill " + s);
            yield return null;
            string flip = Arg(a, "--book-flip");
            if (flip == null) yield break;
            string[] f = flip.Split('@');
            if (!Enum.TryParse(f[0], true, out tab)) yield break;
            if (!StarJournal.IsOpen) { StarJournal.Open(JournalTab.Bag); yield return null; }
            StarJournal.TestFlip(tab, f.Length > 1 ? float.Parse(f[1], System.Globalization.CultureInfo.InvariantCulture) : -1f);
        }

        static void Try(Action act, string what)
        {
            try { act(); }
            catch (Exception e) { Debug.LogError("[ZenoniaProto] " + what + " failed: " + e.Message); }
        }
    }
}
