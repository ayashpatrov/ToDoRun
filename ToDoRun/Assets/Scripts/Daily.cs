using System;
using UnityEngine;

namespace ToDoRun
{
    /// <summary>
    /// Ежедневная планёрка (спека, 9.13): «Закрой 50 задач» за день, по всем забегам.
    /// Награда 25 монет сразу в момент 50-й задачи. Сброс в местную полночь.
    /// </summary>
    public static class Daily
    {
        public const int Target = 50;
        public const int Reward = 25;

        /// <summary>Планёрка закрыта (монеты уже начислены).</summary>
        public static event Action OnCompleted;

        /// <summary>Закрыта в текущем забеге — для экрана смерти.</summary>
        public static bool CompletedThisRun { get; private set; }

        public static string Today => DateTime.Now.ToString("yyyy-MM-dd");
        public static int Progress { get { Refresh(); return Mathf.Min(Save.D.dailyTasks, Target); } }
        public static bool Done { get { Refresh(); return Save.D.dailyDone; } }

        /// <summary>Новый день — новая планёрка.</summary>
        public static void Refresh()
        {
            var d = Save.D;
            string t = Today;
            if (d.dailyDate == t) return;
            d.dailyDate = t;
            d.dailyTasks = 0;
            d.dailyDone = false;
        }

        public static void Init(RunSim sim)
        {
            sim.OnSuccess += (o, gain) => TaskDone();
        }

        public static void RunStarted() { CompletedThisRun = false; Refresh(); }

        public static void DebugTask() => TaskDone();

        static void TaskDone()
        {
            Refresh();
            var d = Save.D;
            if (d.dailyDone) return;
            d.dailyTasks++;
            if (d.dailyTasks < Target) return;
            d.dailyDone = true;
            d.dailyTotal++;
            d.coins += Reward;
            d.coinsEarned += Reward;
            CompletedThisRun = true;
            Save.Write();
            OnCompleted?.Invoke();
            Notifications.Reschedule();
        }
    }
}
