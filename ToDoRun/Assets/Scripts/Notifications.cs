using System;
using UnityEngine;
#if UNITY_ANDROID && !UNITY_EDITOR
using Unity.Notifications.Android;
#endif

namespace ToDoRun
{
    /// <summary>
    /// Локальное уведомление о планёрке (спека, 9.13): каждый день в 9:30, если планёрка ещё не закрыта.
    /// Без сервера: на неделю вперёд ставятся разовые уведомления, при каждом запуске и сворачивании
    /// расписание пересобирается. Работает только на Android; на остальных платформах — пусто.
    /// </summary>
    public static class Notifications
    {
        public const int Hour = 9, Minute = 30;
        const int DaysAhead = 7;
        const string Channel = "daily";

#if UNITY_ANDROID && !UNITY_EDITOR
        static bool inited;

        static void Init()
        {
            if (inited) return;
            inited = true;
            try
            {
                AndroidNotificationCenter.Initialize();
                AndroidNotificationCenter.RegisterNotificationChannel(new AndroidNotificationChannel
                {
                    Id = Channel,
                    Name = Loc.T("notif_channel"),
                    Description = Loc.T("notif_channel_desc"),
                    Importance = Importance.Default,
                });
            }
            catch (Exception e) { Debug.LogWarning("Notifications init: " + e.Message); }
        }

        static bool Allowed => AndroidNotificationCenter.UserPermissionToPost == PermissionStatus.Allowed;
#endif

        /// <summary>Спросить разрешение (Android 13+) — один раз, после первой закрытой планёрки.</summary>
        public static void AskPermissionIfNeeded()
        {
            var d = Save.D;
            if (d.notifAsked || d.dailyTotal < 1) return;
            d.notifAsked = true;
            Save.Write();
#if UNITY_ANDROID && !UNITY_EDITOR
            Init();
            try
            {
                var req = new PermissionRequest();
                Game.I.StartCoroutine(WaitPermission(req));
            }
            catch (Exception e) { Debug.LogWarning("Notifications permission: " + e.Message); }
#endif
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        static System.Collections.IEnumerator WaitPermission(PermissionRequest req)
        {
            while (req.Status == PermissionStatus.RequestPending) yield return null;
            Reschedule();
        }
#endif

        /// <summary>Пересобрать расписание: ближайшие 9:30, кроме сегодняшней, если планёрка уже закрыта или 9:30 прошло.</summary>
        public static void Reschedule()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (!Save.D.notifAsked) return;      // до первого разрешения ничего не ставим
            Init();
            try
            {
                AndroidNotificationCenter.CancelAllScheduledNotifications();
                if (!Allowed) return;
                var now = DateTime.Now;
                bool doneToday = Daily.Done;
                for (int i = 0; i <= DaysAhead; i++)
                {
                    var t = now.Date.AddDays(i).AddHours(Hour).AddMinutes(Minute);
                    if (t <= now) continue;
                    if (i == 0 && doneToday) continue;
                    var n = new AndroidNotification
                    {
                        Title = Loc.T("notif_title"),
                        Text = Loc.F("notif_text_" + (i % 3), Daily.Target, Daily.Reward),
                        FireTime = t,
                        SmallIcon = "notif_small",
                        LargeIcon = "notif_large",
                    };
                    AndroidNotificationCenter.SendNotification(n, Channel);
                }
            }
            catch (Exception e) { Debug.LogWarning("Notifications schedule: " + e.Message); }
#endif
        }
    }
}
