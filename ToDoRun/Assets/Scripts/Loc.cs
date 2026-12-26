using System.Collections.Generic;
using UnityEngine;

namespace ToDoRun
{
    /// <summary>
    /// Локализация. Файлы Resources/Loc/{lang}.txt, строки вида «ключ = значение».
    /// «\n» в значении — перевод строки. Строки, начинающиеся с #, — комментарии.
    /// </summary>
    public static class Loc
    {
        public static readonly string[] Languages = { "ru", "en", "th" };
        public static string Lang { get; private set; } = "en";
        static Dictionary<string, string> _cur = new Dictionary<string, string>();
        static Dictionary<string, string> _fallback;

        public static void Init(string saved)
        {
            string lang = saved;
            if (string.IsNullOrEmpty(lang) || System.Array.IndexOf(Languages, lang) < 0)
            {
                switch (Application.systemLanguage)
                {
                    case SystemLanguage.Russian: lang = "ru"; break;
                    case SystemLanguage.Thai: lang = "th"; break;
                    default: lang = "en"; break;
                }
            }
            _fallback = LoadFile("en");
            SetLang(lang);
        }

        public static void SetLang(string lang)
        {
            Lang = lang;
            _cur = LoadFile(lang);
        }

        public static string NextLang()
        {
            int i = System.Array.IndexOf(Languages, Lang);
            return Languages[(i + 1) % Languages.Length];
        }

        static Dictionary<string, string> LoadFile(string lang)
        {
            var d = new Dictionary<string, string>();
            var ta = Resources.Load<TextAsset>("Loc/" + lang);
            if (ta == null) return d;
            foreach (var raw in ta.text.Split('\n'))
            {
                string line = raw.TrimEnd('\r');
                if (line.Length == 0 || line.StartsWith("#")) continue;
                int eq = line.IndexOf('=');
                if (eq <= 0) continue;
                string k = line.Substring(0, eq).Trim();
                string v = line.Substring(eq + 1).Trim().Replace("\\n", "\n");
                d[k] = v;
            }
            return d;
        }

        public static string T(string key)
        {
            if (_cur.TryGetValue(key, out var v)) return v;
            if (_fallback != null && _fallback.TryGetValue(key, out v)) return v;
            return key;
        }

        public static string F(string key, params object[] args)
        {
            try { return string.Format(T(key), args); }
            catch { return T(key); }
        }
    }
}
