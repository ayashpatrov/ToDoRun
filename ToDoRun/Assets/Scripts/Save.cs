using System;
using System.Collections.Generic;
using UnityEngine;

namespace ToDoRun
{
    [Serializable]
    public class SaveData
    {
        public int coins;
        public bool music = true;
        public bool sfx = true;
        public bool vibration = true;
        public string lang = "";
        public List<string> tutorials = new List<string>();
        public bool personHit;        // последний встреченный человек поймал: перед следующим напомним
        public int closedHints;       // сколько раз показано «Задача закрыта!» (первые три, дальше просто +SP)
        public List<string> ownedSkins = new List<string> { "office" };
        public string skin = "office";

        // статистика
        public int games;
        public int bestScore;
        public int totalScore;
        public int tasksDone;
        public int tasksFailed;
        public int coinsEarned;
        public int spentCeiling;
        public int spentSkins;
        public float longestRun;
        public int ceilingDeaths;     // смерти от удара о потолок (ачивка «Время упущено»)

        // ачивки
        public List<string> achievements = new List<string>();
        public List<int> recentScores = new List<int>();   // SP трёх последних забегов (ачивка «Стабильность»)

        // ежедневная планёрка (спека, 9.13)
        public string dailyDate = "";      // день прогресса, yyyy-MM-dd по местному времени
        public int dailyTasks;             // закрыто задач за этот день
        public bool dailyDone;             // награда за этот день получена
        public int dailyTotal;             // сколько планёрок закрыто за всё время
        public bool notifAsked;            // разрешение на уведомления уже спрашивали
    }

    public static class Save
    {
        public static string KeySuffix = "";
        static string Key => "todorun_save_v1" + KeySuffix;
        public static SaveData D { get; private set; }

        public static void Load()
        {
            string json = PlayerPrefs.GetString(Key, "");
            SaveData d = null;
            if (!string.IsNullOrEmpty(json))
            {
                try { d = JsonUtility.FromJson<SaveData>(json); }
                catch (Exception e) { Debug.LogWarning("Save corrupted: " + e.Message); }
            }
            D = d ?? new SaveData();
            if (D.tutorials == null) D.tutorials = new List<string>();
            if (D.ownedSkins == null) D.ownedSkins = new List<string>();
            if (D.achievements == null) D.achievements = new List<string>();
            if (D.recentScores == null) D.recentScores = new List<int>();
            if (!D.ownedSkins.Contains("office")) D.ownedSkins.Add("office");
            if (string.IsNullOrEmpty(D.skin)) D.skin = "office";
        }

        public static void Write()
        {
            if (D == null) return;
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(D));
            PlayerPrefs.Save();
        }
    }
}
