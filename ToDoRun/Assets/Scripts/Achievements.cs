using System;
using System.Collections.Generic;
using UnityEngine;

namespace ToDoRun
{
    /// <summary>
    /// Ачивки (спека, 9.12). Механизм один: ачивки подписаны на события забега и игры,
    /// у каждой своё условие. Получение — один раз навсегда, сохраняется, показывается плашкой.
    /// Чтобы добавить ачивку: строка в All + ach_{id}_name / ach_{id}_desc в Loc/*.txt + условие ниже.
    /// id совпадают с будущими ачивками Google Play Games.
    /// </summary>
    public static class Achievements
    {
        public struct Def
        {
            public string id;
            public bool hidden;   // до получения показывается как «???»
            public Def(string id, bool hidden = false) { this.id = id; this.hidden = hidden; }
            public string Name => Loc.T("ach_" + id + "_name");
            public string Desc => Loc.T("ach_" + id + "_desc");
        }

        public static readonly Def[] All =
        {
            new Def("first_day"),
            new Def("burnout"),
            new Def("procrastinator"),
            new Def("self_invest"),
            new Def("stability"),
            new Def("eff_manager"),
            new Def("perfectionist"),
            new Def("big_fish"),
            new Def("not_my_zone"),
            new Def("overtime"),
            new Def("impostor", true),
            new Def("rainy_day", true),
            new Def("time_lost"),
            new Def("dolphin_silver"),
            new Def("veteran"),           // золотой дельфин
            new Def("dolphin_diamond"),
            new Def("all_skins"),
            new Def("mother_teresa"),
            new Def("moneybags"),
            new Def("workaholic"),
            new Def("creative"),
            new Def("kairos", true),
            new Def("assessment"),
            new Def("the_end", true),
        };

        public static event Action<Def> OnUnlocked;

        static RunSim sim;
        static GameBalance B => Balance.B;

        // счётчики текущего забега
        static int groundFailStreak, successStreak, hangingPassed, runStartBest;

        public static bool Has(string id) => Save.D.achievements.Contains(id);
        public static int Count => Save.D.achievements.Count;

        public static void Unlock(string id)
        {
            if (Has(id)) return;
            int i = Array.FindIndex(All, d => d.id == id);
            if (i < 0) { Debug.LogWarning("Unknown achievement " + id); return; }
            Save.D.achievements.Add(id);
            Save.Write();
            OnUnlocked?.Invoke(All[i]);
        }

        public static void Init(RunSim s)
        {
            sim = s;
            sim.OnSuccess += (o, gain) =>
            {
                groundFailStreak = 0;
                successStreak++;
                if (successStreak >= 50) Unlock("perfectionist");
                if (o.len >= 12) Unlock("big_fish");
                if (o.type == ObType.Hanging && ++hangingPassed >= 20) Unlock("not_my_zone");
                if (o.type == ObType.Growing) Unlock("creative");
                if (o.type == ObType.Retract && o.ranOver) Unlock("kairos");
                if (Save.D.totalScore + sim.score >= 10000) Unlock("workaholic");
            };
            sim.OnFailHit += o =>
            {
                successStreak = 0;
                if (o.type == ObType.Hanging) Unlock("mother_teresa");
                // «не прыгнул» — врезался в задачу, стоя на земле
                if (sim.grounded) { if (++groundFailStreak >= 5) Unlock("procrastinator"); }
                else groundFailStreak = 0;
            };
            sim.OnPersonHit += p => { if (p.kind == PersonKind.Dept) Unlock("assessment"); };
            sim.OnStreak += n => CheckWallet();
            sim.OnFinish += () => { Unlock("first_day"); Unlock("the_end"); };
            sim.OnRaise += () => { if (sim.raises >= 3) Unlock("self_invest"); };
            sim.OnCoinTaken += c => CheckWallet();
            sim.OnDeath += cause =>
            {
                Unlock("first_day");
                if (sim.Dopamine >= 0.95f) Unlock("burnout");
                if (Save.D.coins >= 100 && sim.raises == 0) Unlock("rainy_day");
                if (cause == DeathCause.Ceiling)
                {
                    Save.D.ceilingDeaths++;
                    if (Save.D.ceilingDeaths >= 10) Unlock("time_lost");
                }
            };
        }

        /// <summary>Начало забега: обнулить счётчики.</summary>
        public static void RunStarted()
        {
            groundFailStreak = successStreak = hangingPassed = 0;
            runStartBest = Save.D.bestScore;
        }

        /// <summary>Каждый кадр забега.</summary>
        public static void Tick()
        {
            if (sim == null || !sim.Playing) return;
            if (sim.time >= 120f) Unlock("overtime");
        }

        /// <summary>Забег закончен (смертью или выходом в меню), статистика уже обновлена.</summary>
        public static void RunFinished(int score)
        {
            var d = Save.D;
            if (score == runStartBest + 1 && runStartBest > 0) Unlock("impostor");
            d.recentScores.Add(score);
            while (d.recentScores.Count > 3) d.recentScores.RemoveAt(0);
            if (d.recentScores.Count == 3 && score > 0 && d.recentScores.TrueForAll(x => x == score)) Unlock("stability");
            if (d.games >= 25) Unlock("dolphin_silver");
            if (d.games >= 100) Unlock("veteran");
            if (d.games >= 300) Unlock("dolphin_diamond");
            if (d.totalScore >= 10000) Unlock("workaholic");
        }

        public static void SkinBought(string id)
        {
            if (id == "director") Unlock("eff_manager");
            bool all = true;
            foreach (var s in Skins.All) if (!Save.D.ownedSkins.Contains(s.id)) { all = false; break; }
            if (all) Unlock("all_skins");
        }

        public static void CheckWallet()
        {
            if (Save.D.coins >= 1000) Unlock("moneybags");
        }
    }
}
