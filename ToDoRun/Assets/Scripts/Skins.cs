using System.Collections.Generic;
using UnityEngine;

namespace ToDoRun
{
    public class SkinDef
    {
        public string id;
        public int price;
        public Sprite[] run = new Sprite[4];
        public Sprite jump, fall, stumble, dead;
        public string Name => Loc.T("skin_" + id + "_name");
        public string Desc => Loc.T("skin_" + id + "_desc");
    }

    /// <summary>
    /// Каталог скинов: Resources/skins.txt, строки «id | цена».
    /// Спрайты: Resources/Art/char_{id}_{run0..run3|jump|fall|stumble|dead}.png.
    /// Новый скин = строка в файле + PNG-кадры + строки skin_{id}_name/desc в Loc.
    /// </summary>
    public static class Skins
    {
        static List<SkinDef> _all;

        public static List<SkinDef> All
        {
            get
            {
                if (_all == null) Load();
                return _all;
            }
        }

        static void Load()
        {
            _all = new List<SkinDef>();
            var ta = Resources.Load<TextAsset>("skins");
            string text = ta != null ? ta.text : "office | 0";
            foreach (var raw in text.Split('\n'))
            {
                string line = raw.Trim();
                if (line.Length == 0 || line.StartsWith("#")) continue;
                var parts = line.Split('|');
                var s = new SkinDef { id = parts[0].Trim() };
                if (parts.Length > 1) int.TryParse(parts[1].Trim(), out s.price);
                for (int i = 0; i < 4; i++) s.run[i] = Art.Sprite($"char_{s.id}_run{i}");
                s.jump = Art.Sprite($"char_{s.id}_jump");
                s.fall = Art.Sprite($"char_{s.id}_fall");
                s.stumble = Art.Sprite($"char_{s.id}_stumble");
                s.dead = Art.Sprite($"char_{s.id}_dead");
                _all.Add(s);
            }
        }

        public static SkinDef Get(string id)
        {
            foreach (var s in All) if (s.id == id) return s;
            return All[0];
        }

        public static int IndexOf(string id)
        {
            for (int i = 0; i < All.Count; i++) if (All[i].id == id) return i;
            return 0;
        }
    }
}
