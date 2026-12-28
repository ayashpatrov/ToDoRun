using System;
using System.Text;
using UnityEngine;

namespace ToDoRun
{
    /// <summary>
    /// Отладочный бот для проверки баланса. Включается аргументами командной строки:
    ///   -autoplay          бот играет сам
    ///   -botskill 0.05     разброс момента прыжка, с (0 — идеально)
    ///   -botraise          бот поднимает потолок, когда может
    ///   -simspeed 10       ускорение симуляции
    ///   -botspam apex      всегда жать второй тап (quick|apex|late)
    ///   -set имя=число,…   подменить числа GameBalance
    ///   -runs 50           сыграть N забегов, записать итоги в лог и выйти
    ///   -botskip           бот пробегает под «вызовами»
    ///   -wallet 100        стартовый кошелёк (только для теста)
    /// В обычной игре ничего не делает.
    /// </summary>
    public class DebugBot
    {
        public bool enabled;
        public float sigma = 0.05f;
        public bool raise;
        public int simSpeed = 1;
        public int runs;
        int played;
        float targetX = float.NaN;
        Obstacle targetOb;
        Person targetPerson;
        float personX;
        int peopleHits;
        float tapAt = -1f;            // когда жать второй тап, с после отрыва
        public bool skipChallenge;    // пробегать под «вызовами»
        public string spam;           // quick|apex|late: жать второй тап всегда, даже когда не нужно
        readonly System.Random rng = new System.Random(1);
        readonly StringBuilder report = new StringBuilder();
        int sumFailed, sumScore, sumTasks, sumCoins, ceilingDeaths, raisesUsed, finishes;
        float sumTime;

        public static DebugBot FromArgs()
        {
            var bot = new DebugBot();
            var a = Environment.GetCommandLineArgs();
            for (int i = 0; i < a.Length; i++)
            {
                string next = i + 1 < a.Length ? a[i + 1] : "";
                switch (a[i])
                {
                    case "-autoplay": bot.enabled = true; break;
                    case "-botskill": float.TryParse(next, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out bot.sigma); break;
                    case "-set":   // подмена баланса без пересборки: -set airJumpMul=0.75,epicChance=0.5
                        foreach (var kv in next.Split(','))
                        {
                            var p = kv.Split('=');
                            var f = typeof(GameBalance).GetField(p[0]);
                            if (f == null || p.Length < 2) { Debug.LogError("-set: " + kv); continue; }
                            f.SetValue(Balance.B, Convert.ChangeType(p[1], f.FieldType, System.Globalization.CultureInfo.InvariantCulture));
                        }
                        break;
                    case "-botspam": bot.spam = next; break;
                    case "-botskip": bot.skipChallenge = true; break;
                    case "-botraise": bot.raise = true; break;
                    case "-simspeed": int.TryParse(next, out bot.simSpeed); break;
                    case "-runs": int.TryParse(next, out bot.runs); break;
                    case "-wallet": if (Save.D != null && int.TryParse(next, out int w)) Save.D.coins = w; break;
                }
            }
            bot.simSpeed = Mathf.Max(1, bot.simSpeed);
            return bot;
        }

        float Gauss()
        {
            double u1 = 1.0 - rng.NextDouble(), u2 = rng.NextDouble();
            return (float)(Math.Sqrt(-2.0 * Math.Log(u1)) * Math.Sin(2.0 * Math.PI * u2));
        }

        /// <summary>Вызывается перед каждым шагом симуляции.</summary>
        public void Think(RunSim sim, Game game)
        {
            if (!enabled || !sim.Playing) return;
            var B = Balance.B;
            if (raise && sim.level <= 4 && sim.CanRaise(Save.D.coins))
            {
                game.RaiseCeiling();
                raisesUsed++;
            }
            if (!sim.grounded)
            {
                targetOb = null;
                if (tapAt >= 0f && !sim.airJumped && sim.airT >= tapAt) { sim.PressJump(); tapAt = -1f; }
                return;
            }
            if (sim.overheated) return; // остываем: сознательно не прыгаем

            float hw = sim.HalfW;
            Obstacle next = null;
            foreach (var o in sim.obstacles)
            {
                if (o.state != ObState.Pending || o.End < sim.px - hw) continue;
                if (o.type == ObType.Challenge && (skipChallenge || JumpMath.PlanOver(sim.v).top > sim.CeilY - B.playerHeight - 0.1f - sigma * 12f)) continue;
                if (next == null || o.x < next.x) next = o;
            }
            // человек навстречу раньше ближайшей задачи — перепрыгиваем его
            Person who = null;
            foreach (var p in sim.people)
                if (!p.passed && !p.touched && (who == null || p.meet < who.meet)) who = p;
            if (who != null && (next == null || who.meet < next.x))
            {
                if (targetPerson != who)
                {
                    targetPerson = who;
                    targetOb = null;
                    personX = who.meet - JumpMath.Single(sim.v).Mid + Gauss() * sigma * sim.v;
                }
                if (sim.px >= personX) { sim.PressJump(); personX = float.MaxValue; tapAt = SpamTap(sim); }
                return;
            }
            if (next == null) return;
            if (next.type == ObType.Hanging) return;
            int cap = JumpMath.CapSingle(sim.v);
            if (next.type == ObType.Retract && next.len > cap) return;

            if (targetOb != next)
            {
                targetOb = next;
                arc = next.type == ObType.Challenge ? JumpMath.PlanOver(sim.v) : JumpMath.Plan(sim.v, next.lenMax, sim.CeilY - B.playerHeight - 0.1f - sigma * 12f);   // чем хуже чувство ритма, тем дальше держится от потолка
                float xtMid = next.x + next.lenMax * 0.5f - arc.Mid;
                targetX = xtMid + Gauss() * sigma * sim.v;
            }
            if (sim.px >= targetX) { sim.PressJump(); targetOb = null; targetX = float.MaxValue;
                tapAt = arc.Double ? Mathf.Clamp(arc.t2 + Gauss() * sigma, 0.03f, JumpMath.LateTap(sim.v)) : SpamTap(sim);
            }
        }

        JumpArc arc;

        /// <summary>Бот-спамер: второй тап там, где он не нужен (если не убьёт об потолок).</summary>
        float SpamTap(RunSim sim)
        {
            if (string.IsNullOrEmpty(spam)) return -1f;
            float t = spam == "quick" ? 0.1f : spam == "apex" ? JumpMath.Vy(sim.v) / JumpMath.GUp : JumpMath.LateTap(sim.v);
            return JumpMath.Arc(sim.v, t).top < sim.CeilY - Balance.B.playerHeight - 0.1f ? t : -1f;
        }

        public bool OnRunEnded(RunSim sim)
        {
            if (!enabled || runs <= 0) return false;
            played++;
            sumFailed += sim.tasksFailed; sumScore += sim.score; sumTasks += sim.tasksDone; sumCoins += sim.coinsRun; sumTime += sim.time;
            peopleHits += sim.peopleHit;
            if (sim.cause == DeathCause.Ceiling) ceilingDeaths++;
            if (sim.cause == DeathCause.Finish) finishes++;
            report.AppendLine($"[BOT] run {played}: score={sim.score} tasks={sim.tasksDone} failed={sim.tasksFailed} time={sim.time:F1}s coins={sim.coinsRun} peak={sim.DopamineOf(sim.peakV) * 100:F0}% maxTask={sim.maxTask} people={sim.peopleHit} cause={sim.cause} raises={sim.raises}");
            if (played >= runs)
            {
                report.AppendLine($"[BOT] SUMMARY sigma={sigma} spam={spam} runs={played} avgScore={sumScore / (float)played:F1} avgTasks={sumTasks / (float)played:F1} avgTime={sumTime / played:F1}s avgCoins={sumCoins / (float)played:F2} avgFailed={sumFailed / (float)played:F1} ceilingDeaths={ceilingDeaths} raises={raisesUsed} finishes={finishes} avgPeopleHit={peopleHits / (float)played:F1}");
                Debug.Log(report.ToString());
                Application.Quit();
                return false;
            }
            return true;
        }
    }
}
