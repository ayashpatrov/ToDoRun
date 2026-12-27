using System.Collections.Generic;
using UnityEngine;

namespace ToDoRun
{
    /// <summary>
    /// Ироничные реплики. Файлы Resources/Lines/{lang}.txt:
    ///   [ключ_события]
    ///   реплика
    ///   реплика
    /// Нет файла, секции или строк — ничего не показывается.
    /// </summary>
    public static class Lines
    {
        static Dictionary<string, List<string>> _lines = new Dictionary<string, List<string>>();

        public static readonly Dictionary<string, float> Chance = new Dictionary<string, float>
        {
            { "task_boring", 0.10f },
            { "task_hard", 0.10f },
            { "fail", 0.50f },
            { "overheat", 1f },
            { "overheat_fail", 0.50f },
            { "ceiling_raise", 1f },
            { "hanging_pass", 0.15f },
            { "retract_pass", 0.50f },
            { "task_shrink", 0.35f },
            { "pass_record", 1f },
            { "bonus", 1f },
            { "epic", 0.15f },
            { "challenge_pass", 1f },
            { "challenge_skip", 1f },
            { "challenge_fail", 1f },
            { "person_pass", 0.30f },
            { "hit_manager", 1f },
            { "hit_product", 1f },
            { "hit_business", 1f },
            { "hit_director", 1f },
            { "hit_dept", 1f },
            { "low_window", 1f },
            { "max_dopamine", 1f },
            { "epitaph_window", 1f },
            { "epitaph_ceiling", 1f },
            { "skin_buy", 1f },
        };

        public static void Load(string lang)
        {
            _lines = new Dictionary<string, List<string>>();
            var ta = Resources.Load<TextAsset>("Lines/" + lang);
            if (ta == null) return;
            List<string> cur = null;
            foreach (var raw in ta.text.Split('\n'))
            {
                string line = raw.Trim();
                if (line.Length == 0 || line.StartsWith("#")) continue;
                if (line.StartsWith("[") && line.EndsWith("]"))
                {
                    string key = line.Substring(1, line.Length - 2).Trim();
                    if (!_lines.TryGetValue(key, out cur))
                    {
                        cur = new List<string>();
                        _lines[key] = cur;
                    }
                    continue;
                }
                cur?.Add(line.Replace("\\n", "\n"));
            }
        }

        /// <summary>Случайная реплика события или null.</summary>
        public static string Get(string key)
        {
            if (!_lines.TryGetValue(key, out var list) || list.Count == 0) return null;
            return list[Random.Range(0, list.Count)];
        }

        public static float ChanceOf(string key) => Chance.TryGetValue(key, out var c) ? c : 1f;
    }
}
