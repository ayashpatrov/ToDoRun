using System.Collections.Generic;
using UnityEngine;

namespace ToDoRun
{
    /// <summary>Кэш спрайтов и звуков из Resources.</summary>
    public static class Art
    {
        static readonly Dictionary<string, Sprite> _sprites = new Dictionary<string, Sprite>();
        static readonly Dictionary<string, AudioClip> _clips = new Dictionary<string, AudioClip>();
        static Sprite _fallback;
        static Material _worldMat;

        public static Sprite Sprite(string name)
        {
            if (_sprites.TryGetValue(name, out var s)) return s;
            s = Resources.Load<Sprite>("Art/" + name);
            if (s == null)
            {
                Debug.LogWarning("Missing sprite: " + name);
                s = Fallback();
            }
            _sprites[name] = s;
            return s;
        }

        static Sprite Fallback()
        {
            if (_fallback != null) return _fallback;
            var t = new Texture2D(2, 2) { filterMode = FilterMode.Point };
            var px = new Color32[4];
            for (int i = 0; i < 4; i++) px[i] = new Color32(255, 0, 255, 255);
            t.SetPixels32(px);
            t.Apply();
            _fallback = UnityEngine.Sprite.Create(t, new Rect(0, 0, 2, 2), new Vector2(0.5f, 0.5f), 16f);
            return _fallback;
        }

        public static AudioClip Clip(string name)
        {
            if (_clips.TryGetValue(name, out var c)) return c;
            c = Resources.Load<AudioClip>("Audio/" + name);
            if (c == null) Debug.LogWarning("Missing audio: " + name);
            _clips[name] = c;
            return c;
        }

        /// <summary>Материал мира с насыщенностью от дофамина (шейдер ToDoRun/Sprite).</summary>
        public static Material WorldMaterial
        {
            get
            {
                if (_worldMat != null) return _worldMat;
                var sh = Resources.Load<Shader>("Shaders/ToDoSprite");
                if (sh == null) sh = Shader.Find("Sprites/Default");
                _worldMat = new Material(sh);
                return _worldMat;
            }
        }
    }
}
