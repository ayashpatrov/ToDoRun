using System;
using UnityEngine;

namespace ToDoRun
{
    /// <summary>
    /// Пляж, в который исподволь превращается фон на высоком дофамине (спека, раздел 10).
    /// Слои проявляются по очереди, поэтому момента «переключения» нет.
    /// </summary>
    public class Beach
    {
        class Layer
        {
            public SpriteRenderer sr;
            public float y;          // низ слоя над землёй, клеток
            public float follow;     // 1 — стоит на экране (бесконечно далеко), 0 — едет вместе с задачами
            public float drift;      // собственное движение, клеток/с
            public float from, to;   // на каком отрезке проявления слой появляется
            public bool sky;         // небо и облака: гасятся сильнее
        }

        const float Px = 1f / World.PPU;
        const float HorizonY = 50 * Px;

        readonly Layer[] layers;
        readonly Layer foam;
        readonly SpriteRenderer sun, glint;
        readonly SpriteRenderer[] gulls = new SpriteRenderer[3];
        readonly Sprite[] glintFrames, gullFrames;
        float shown;     // 0 — пустота, 1 — пляж целиком
        float t;
        bool visible = true;

        /// <summary>Насколько пляж проявлен, 0..1.</summary>
        public float Shown => shown;

        public Beach(Func<string, string, int, bool, SpriteDrawMode, SpriteRenderer> make, int order)
        {
            Layer L(string sprite, int ord, float yPx, float follow, float drift, float from, float to) => new Layer
            {
                sr = make(sprite, "tile_beach_" + sprite, order + ord, true, SpriteDrawMode.Tiled),
                y = yPx * Px, follow = follow, drift = drift, from = from, to = to,
                sky = sprite == "sky" || sprite == "clouds",
            };
            layers = new[]
            {
                L("sky", 0, 0, 1f, 0f, 0f, 0.5f),
                L("clouds", 2, 90, 0.98f, -0.08f, 0.5f, 1f),
                // море: чем ближе полоса к берегу, тем быстрее едет — из этого и получается глубина
                L("sea0", 3, 44, 0.97f, 0.05f, 0f, 0.5f),
                L("sea1", 3, 36, 0.95f, -0.08f, 0f, 0.5f),
                L("sea2", 3, 26, 0.92f, 0.12f, 0f, 0.5f),
                L("sea3", 3, 4, 0.88f, -0.16f, 0f, 0.5f),
                L("sand", 5, 0, 0.84f, 0f, 0.25f, 0.75f),
                foam = L("foam", 6, 5, 0.84f, 0f, 0.25f, 0.75f),
                L("palms", 7, 2, 0.84f, 0f, 0.4f, 0.9f),
            };
            sun = make("beachSun", "beach_sun", order + 1, true, SpriteDrawMode.Simple);
            glint = make("beachGlint", "beach_glint0", order + 4, true, SpriteDrawMode.Simple);
            glintFrames = new[] { Art.Sprite("beach_glint0"), Art.Sprite("beach_glint1") };
            gullFrames = new[] { Art.Sprite("beach_gull0"), Art.Sprite("beach_gull1") };
            for (int i = 0; i < gulls.Length; i++) gulls[i] = make("beachGull", "beach_gull0", order + 8, true, SpriteDrawMode.Simple);
            Show(false);
        }

        void Show(bool on)
        {
            if (visible == on) return;
            visible = on;
            foreach (var l in layers) l.sr.enabled = on;
            foreach (var g in gulls) g.enabled = on;
            sun.enabled = glint.enabled = on;
        }

        static float Snap(float v) => Mathf.Round(v * World.PPU) / World.PPU;

        float Part(float from, float to) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, to, shown));

        /// <summary>
        /// Сумерки: фон приглушён, чтобы экран не вспыхивал и задачи оставались ярче всего.
        /// Вода, песок и солнце и так нарисованы тёмными или мелкие, их гасим слабее неба.
        /// </summary>
        static void Paint(SpriteRenderer sr, float a, bool sky)
        {
            float b = Mathf.Clamp01(Balance.B.beachBrightness);
            if (!sky) b = Mathf.Sqrt(b);
            sr.color = new Color(b, b, b, a);
        }

        public void Tick(float dt, float dopamine, float camX, float left, float w)
        {
            var B = Balance.B;
            float goal = Mathf.InverseLerp(B.beachFrom, B.beachFull, dopamine);
            shown = Mathf.MoveTowards(shown, goal, dt / Mathf.Max(0.01f, goal > shown ? B.beachRiseTime : B.beachFallTime));
            Show(shown > 0f);
            if (!visible) return;
            t += dt;

            foreach (var l in layers)
            {
                var size = l.sr.sprite.rect.size * Px;
                float y = l.y;
                if (l == foam) y += Snap(Mathf.Sin(t * 1.3f) * 1.5f * Px);     // прибой
                float x = left - JumpMath.Mod(left - camX * l.follow - l.drift * t, size.x);
                l.sr.transform.position = new Vector3(Snap(x), y, 0f);
                l.sr.size = new Vector2((Mathf.Ceil(w / size.x) + 1f) * size.x, size.y);
                Paint(l.sr, Part(l.from, l.to), l.sky);
            }

            // солнце встаёт из-за горизонта: его нижний край прячет море
            float sunX = Snap(left + w * 0.7f);
            sun.transform.position = new Vector3(sunX, Snap(HorizonY + Mathf.Lerp(-1f, 1.9f, Part(0.35f, 1f))), 0f);
            Paint(sun, Part(0.3f, 0.6f), false);
            glint.sprite = glintFrames[(int)(t * 2.5f) % 2];
            glint.transform.position = new Vector3(sunX, HorizonY - 18 * Px, 0f);
            Paint(glint, Part(0.5f, 1f), false);

            // чайки медленно пересекают экран и машут вразнобой
            float span = w + 6f;
            float flock = left + w + 1f - JumpMath.Mod(t * 0.7f + w * 0.3f, span);
            for (int i = 0; i < gulls.Length; i++)
            {
                float gy = 6.4f + (i == 1 ? 0.45f : i * -0.1f) + Mathf.Sin(t * 0.8f + i * 2f) * 0.15f;
                gulls[i].sprite = gullFrames[(int)(t * 3f + i * 0.7f) % 2];
                gulls[i].transform.position = new Vector3(Snap(flock + i * 1.1f), Snap(gy), 0f);
                Paint(gulls[i], Part(0.8f, 1f), true);
            }
        }
    }
}
