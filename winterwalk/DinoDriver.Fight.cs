// Winter Walk: the monster and Mothra fight to the death (the user, 2026-12-09: "if it encounters godzilla, they fight to
// the death with breathtaking animations").
//
// Only the host decides, as for everything the two do. When both are about, he is ashore on his feet (not in the sea, not
// flying, not leaving, not breathing fire), she is not leaving or throwing her scales, and they come within FightRange of
// each other, the host stops his own planning (MonsterHost skips while her orders say fight) and plays the fight through
// the two monsters' ordinary orders:
//  - she flies to a ring round him (FightRadius out, FightHeight over the ground) and he stands and turns to face her;
//  - blow by blow, his first: he draws breath (plates alight) and breathes fire at where she hovers; or she dives at his
//    chest (wings swept back, legs forward) and climbs away to the far side of the ring; or she flies round the ring and
//    throws her scales at him;
//  - each blow lands when it arrives (the host applies it then, from a list: hitAt is never in the future): she tumbles
//    and burns, he staggers with his jaw open;
//  - the winner is chosen at the start, weighted by their lives (FightTestWinner overrides), and has the last blow; each
//    blow takes what it must for the loser to have nothing left after the last, and the winner loses up to 45 % of their
//    life. Players' shots count too, whoever they hit;
//  - the loser dies as they always do (he keels over and sinks; she falls burning, lies and sinks); the winner goes on.
// A watchdog ends a fight that runs past FightLongest by taking the loser's life. Every PC draws it from the orders: his
// fire at her, her dives and scales at him, and in MonsterShow his turning to her, his arms raised as she comes near and
// his stagger when struck. It is not filmed (the user, 2026-12-09).
// Tests (host): FightTest (now: him ashore by the plaza, her over him), FightTestWinner (1 him, 2 her, 0 by chance);
// FightState, FightLast.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace WinterWalk
{
    public partial class DinoDriver
    {
        public static string FightState = "none", FightLast = "";
        public static bool FightTest;
        public static int FightTestWinner;
        public static float FightRange = 220f, FightRadius = 62f, FightHeight = 42f, FightLongest = 150f;

        bool fOn, fGodWins; double fStart, fNext, fCool; int fRound, fRounds, fStep, fHerBlows; float fGodDmg, fMothDmg, fAngle;
        readonly List<(double at, bool her, float dmg)> fHits = new List<(double, bool, float)>();

        // (any PC, from her orders)
        bool FightOn => moth != null && moth.fight == 1 && moth.phase == 1 && moth.root != null && moth.root.gameObject.activeSelf;

        static Vector2 Dir(float a) => new Vector2(Mathf.Cos(a), Mathf.Sin(a));

        void FightHost(double now)
        {
            Kaiju g = kaiju; Moth m = moth;
            if (g == null || m == null) return;
            if (FightTest)
            {
                FightTest = false;
                MonsterTestAshore = true; MothTestHere = true; fCool = 0;
                FightLast = "a test fight: both brought to the plaza";
                return;
            }
            if (!fOn)
            {
                FightState = "none" + (now < fCool ? "; not again for " + (fCool - now).ToString("0") + " s" : "");
                if (now < fCool || g.phase != 1 || m.phase != 1 || m.fight == 1) return;
                if (kRoute < Approach.Length - 1 || g.mode != 0 || kLeaving || mLeaving) return;
                Vector2 gp = KPos(g, now);
                if (SnowClimate.ElevAt(gp.x, gp.y) < 2f) return;
                if (g.fireAt > 0 && now < g.fireAt + KBurn + 0.5) return;
                if (m.atkAt > 0 && now < m.atkAt + MStorm + 0.5) return;
                if ((MPos(m, now) - gp).magnitude > FightRange) return;
                Begin(g, m, now, gp);
                return;
            }
            // the blows that have landed
            for (int i = fHits.Count - 1; i >= 0; i--)
            {
                if (now < fHits[i].at) continue;
                if (fHits[i].her) { if (m.phase == 1) { m.hp -= fHits[i].dmg; m.hitAt = now; mDirty = true; } }
                else if (g.phase == 1) { g.hp -= fHits[i].dmg; g.hitAt = now; kDirty = true; }
                fHits.RemoveAt(i);
            }
            if (g.phase != 1 || m.phase != 1) { End(g, m, now, g.phase != 1 ? "the monster has fallen; Mothra flies on" : "Mothra has fallen; the monster goes on"); return; }
            if (now - fStart > FightLongest)
            {
                if (fGodWins) { m.hp = 0f; mDirty = true; } else { g.hp = 0f; kDirty = true; }
                FightLast = "the fight ran too long: " + (fGodWins ? "Mothra" : "the monster") + " falls";
                Diag.Event(FightLast);
                return;
            }
            FightState = "blow " + Math.Min(fRound + 1, fRounds) + " of " + fRounds + "; the monster " + g.hp.ToString("0") + ", Mothra " + m.hp.ToString("0") + "; " + fHits.Count + " blows in the air; " + (fGodWins ? "he" : "she") + " is to win";
            if (now < fNext) return;
            Step(g, m, now);
        }

        void Begin(Kaiju g, Moth m, double now, Vector2 gp)
        {
            fOn = true; fStart = now; fRound = 0; fStep = 0; fHerBlows = 0; fHits.Clear();
            float gh = Mathf.Max(1f, g.hp), mh = Mathf.Max(1f, m.hp);
            fGodWins = FightTestWinner == 1 || (FightTestWinner != 2 && kRandom.NextDouble() < gh / (gh + mh * 1.1f));
            fRounds = fGodWins ? (kRandom.Next(2) == 0 ? 7 : 9) : 8;      // (he strikes first, so the winner has the last blow)
            int his = (fRounds + 1) / 2, hers = fRounds / 2;
            if (fGodWins) { fMothDmg = mh / his + 1f; fGodDmg = gh * 0.45f / Math.Max(1, hers); }
            else { fGodDmg = gh / hers + 1f; fMothDmg = mh * 0.45f / his; }
            m.fight = 1; m.atkAt = 0; mDirty = true;
            g.fireAt = 0; KStand(g, now, gp, 600f);
            Vector2 mp = MPos(m, now), away = mp - gp;
            fAngle = away.sqrMagnitude > 1f ? Mathf.Atan2(away.y, away.x) : 0f;
            MFlyTo(m, now, mp, gp + Dir(fAngle) * FightRadius, MAgl(m, now), FightHeight, MFly * 1.3f);
            fNext = m.t0 + m.dur + 0.6;
            FightLast = "the monster and Mothra meet at " + gp.x.ToString("0") + ", " + gp.y.ToString("0") + " and fight to the death (" + fRounds + " blows; " + (fGodWins ? "he" : "she") + " is to win)";
            Plugin.L.LogInfo("Winter Walk: " + FightLast);
            Diag.Event(FightLast);
        }

        void Step(Kaiju g, Moth m, double now)
        {
            Vector2 gp = KPos(g, now), mp = MPos(m, now);
            float agl = MAgl(m, now);
            if (fStep == 1)
            {
                // a dive's second half: she climbs away to the far side of the ring
                fAngle += Mathf.PI;
                MFlyTo(m, now, mp, gp + Dir(fAngle) * FightRadius, agl, FightHeight, MFly * 1.5f);
                fNext = m.t0 + m.dur + 0.8; fStep = 0; fRound++;
                return;
            }
            if (fStep == 2)
            {
                // round the ring: now she throws her scales at him
                MStand(m, now, mp, MCharge + MStorm + 0.8f, agl);
                m.atkAt = now + MCharge; m.atkTo = new Vector3(gp.x, g.y + 26f, gp.y); mDirty = true;
                Vector3 from = new Vector3(mp.x, MUnder(mp) + agl, mp.y);
                fHits.Add((m.atkAt + (m.atkTo - from).magnitude / MScaleSpeed + 1.2, false, fGodDmg));
                fNext = m.atkAt + MStorm + 1.0; fStep = 0; fRound++;
                FightLast = "Mothra throws her scales at the monster";
                Diag.Event(FightLast);
                return;
            }
            if (fRound >= fRounds)
            {
                // every blow has landed and the loser stands yet (a heal, a shot gone astray): the end
                if (fGodWins) { m.hp = 0f; mDirty = true; } else { g.hp = 0f; kDirty = true; }
                fNext = now + 5.0;
                return;
            }
            if (fRound % 2 == 0)
            {
                // his blow: she hovers where she is; he draws breath and breathes fire at her
                MStand(m, now, mp, KCharge + KBurn + 1.5f, agl);
                Vector3 at = new Vector3(mp.x, MUnder(mp) + agl, mp.y);
                KStand(g, now, gp, 600f);
                g.fireAt = now + KCharge; g.fireTo = at; g.sweep = new Vector2(1.5f, 0f); kDirty = true;
                fHits.Add((g.fireAt + KFlight(new Vector3(gp.x, g.y + 37f, gp.y), at) + 0.4, true, fMothDmg));
                fNext = g.fireAt + KBurn + 1.2; fRound++;
                FightLast = "the monster breathes fire at Mothra";
                Diag.Event(FightLast);
                return;
            }
            if (fHerBlows++ % 2 == 0)
            {
                // her blow: a dive at his chest (about 31 m up), and away
                Vector2 toHer = (mp - gp).sqrMagnitude > 1f ? (mp - gp).normalized : Vector2.right;
                MFlyTo(m, now, mp, gp + toHer * 7f, agl, 31f, MDive, true);
                fHits.Add((m.t0 + m.dur, false, fGodDmg));
                fNext = m.t0 + m.dur + 0.15; fStep = 1;
                FightLast = "Mothra dives at the monster";
                Diag.Event(FightLast);
                return;
            }
            // her other blow: first round the ring, then her scales (fStep 2)
            fAngle += 1.1f;
            MFlyTo(m, now, mp, gp + Dir(fAngle) * FightRadius, agl, FightHeight, MFly * 1.3f);
            fNext = m.t0 + m.dur + 0.2; fStep = 2;
        }

        void End(Kaiju g, Moth m, double now, string why)
        {
            fOn = false; fCool = now + 90.0; fHits.Clear();
            m.fight = 0; mDirty = true;
            if (g.phase == 1) { g.fireAt = 0; KStand(g, now, KPos(g, now), 2f); kNextFire = now + 8.0; kGoalSteps = 0; }
            if (m.phase == 1) { m.atkAt = 0; MStand(m, now, MPos(m, now), 1.5f, Mathf.Max(40f, MAgl(m, now))); mNextAtk = now + 10.0; }
            FightLast = "the fight is over: " + why;
            FightState = "none";
            Plugin.L.LogInfo("Winter Walk: " + FightLast);
            Diag.Event(FightLast);
        }
    }
}
