using UnityEngine;

namespace ToDoRun
{
    /// <summary>
    /// Дуга прыжка с пола на пол: одинарная (t2 &lt; 0) или со вторым тапом через t2 секунд после отрыва.
    /// </summary>
    public struct JumpArc
    {
        public float v, t2;
        public float clear0, clear1;  // когда ноги поднимаются выше блока и опускаются ниже него
        public float air, top;        // время в воздухе, высота вершины
        public bool Double => t2 >= 0f;
        public float D => v * air;
        public float Mid => v * (clear0 + clear1) * 0.5f;   // от отрыва до середины участка над блоком
        public float Clear => v * (clear1 - clear0);

        public float HeightAt(float t)
        {
            float vy = JumpMath.Vy(v);
            if (!Double || t <= t2) return JumpMath.Fly(0f, vy, t);
            float y = JumpMath.Fly(0f, vy, t2);
            return JumpMath.Fly(y, JumpMath.SecondVy(v, t2, y), t - t2);
        }
        public float HeightOverMid => HeightAt((clear0 + clear1) * 0.5f);
    }

    /// <summary>Формулы прыжка, способности, окна потолка и дофамина (спека, раздел 5).</summary>
    public static class JumpMath
    {
        static GameBalance B => Balance.B;

        public static float V0 => B.speedMin;
        public static float VMax => B.speedMax;
        public static float GUp => B.gravity;
        public static float GDown => B.gravity * Mathf.Max(1f, B.fallGravityMul);

        /// <summary>Гравитация для текущей вертикальной скорости: на падении — «тяжёлая».</summary>
        public static float Gravity(float vy) => vy > 0f ? GUp : GDown;

        /// <summary>Сила прыжка: линейно от скорости бега.</summary>
        public static float Vy(float v) => B.jumpVyMin + (v - V0) * (B.jumpVyMax - B.jumpVyMin) / (VMax - V0);

        public static float H(float v) => Vy(v) * Vy(v) / (2f * GUp);

        /// <summary>
        /// Вертикальная скорость после второго тапа. Быстрый: общая вершина всегда одна и та же, выше обычной.
        /// Поздний: прыжок послабее от той точки, где персонаж сейчас летит.
        /// </summary>
        public static float SecondVy(float v, float airT, float y)
        {
            float vy = Vy(v);
            if (airT > B.quickTapTime) return vy * B.airJumpMul;
            float q = vy * B.quickJumpMul;
            return Mathf.Sqrt(Mathf.Max(0f, q * q - 2f * GUp * y));
        }

        /// <summary>Высота через t секунд полёта с высоты y и скоростью вверх vy.</summary>
        public static float Fly(float y, float vy, float t)
        {
            float ta = vy / GUp;
            if (t <= ta) return y + vy * t - 0.5f * GUp * t * t;
            float d = t - ta;
            return y + vy * ta * 0.5f - 0.5f * GDown * d * d;
        }

        static float RiseTo(float y, float vy, float h) => (vy - Mathf.Sqrt(Mathf.Max(0f, vy * vy - 2f * GUp * (h - y)))) / GUp;
        static float FallTo(float y, float vy, float h) => vy / GUp + Mathf.Sqrt(2f * Mathf.Max(0f, y + vy * vy / (2f * GUp) - h) / GDown);

        public static JumpArc Single(float v) => Arc(v, -1f);

        /// <summary>overTop — высота, над которой считать участок «ноги выше блока» (0 — обычный блок на полу).</summary>
        public static JumpArc Arc(float v, float t2, float overTop = 0f)
        {
            float bh = overTop > 0f ? overTop : B.blockHeight, vy = Vy(v);
            var a = new JumpArc { v = v, t2 = t2, clear0 = RiseTo(0f, vy, bh) };
            float y = 0f, vv = vy, t = 0f;
            if (t2 >= 0f)
            {
                t = t2;
                y = Fly(0f, vy, t2);
                vv = SecondVy(v, t2, y);
                if (t2 < a.clear0) a.clear0 = t2 + RiseTo(y, vv, bh);
            }
            a.clear1 = t + FallTo(y, vv, bh);
            a.air = t + FallTo(y, vv, 0f);
            a.top = Mathf.Max(H(v) * (t2 >= 0f && t2 < vy / GUp ? 0f : 1f), y + vv * vv / (2f * GUp));
            return a;
        }

        /// <summary>Самый поздний разумный второй тап: на спуске, ноги ещё на lateTapHeight.</summary>
        public static float LateTap(float v) => FallTo(0f, Vy(v), B.lateTapHeight);

        /// <summary>Окно (с), остающееся на ошибку при прыжке через блок длины L.</summary>
        public static float Slack(in JumpArc a, float L) => (a.Clear - B.playerWidth - L) / Mathf.Max(0.01f, a.v);

        static int CapOf(in JumpArc a, float window) => Mathf.FloorToInt(a.Clear - B.playerWidth - window * a.v + 1e-3f);

        /// <summary>Максимальная задача одним тапом.</summary>
        public static int CapSingle(float v) => Mathf.Clamp(CapOf(Single(v), B.capWindowTime), 1, B.maxLength);

        /// <summary>Максимальная задача двумя тапами («эпик»). Второй тап — между вершиной и самым поздним.</summary>
        public static int CapDouble(float v)
        {
            float t = Mathf.Lerp(Vy(v) / GUp, LateTap(v), 0.5f);
            return Mathf.Clamp(CapOf(Arc(v, t), B.epicWindowTime), CapSingle(v) + 1, B.maxLength);
        }

        public static int Cap(float v, bool epic) => epic ? CapDouble(v) : CapSingle(v);

        /// <summary>
        /// Удобный прыжок через блок длины L под окном window: одинарный, если хватает, иначе быстрый двойной,
        /// иначе самый ранний второй тап, при котором остаётся запас.
        /// </summary>
        public static JumpArc Plan(float v, float L, float window = 99f)
        {
            var one = Single(v);
            if (Slack(one, L) >= B.capWindowTime - 1e-3f) return one;
            var quick = Arc(v, B.quickTapTime * 0.7f);
            if (quick.top < window && Slack(quick, L) >= B.capWindowTime + 0.05f) return quick;
            float from = B.quickTapTime + 0.05f, to = LateTap(v);
            for (int i = 0; i <= 24; i++)
            {
                var a = Arc(v, Mathf.Lerp(from, to, i / 24f));
                if (a.top < window && Slack(a, L) >= B.capWindowTime + 0.05f) return a;
            }
            return Arc(v, Mathf.Lerp(Vy(v) / GUp, to, 0.8f));
        }

        /// <summary>Прыжок поверх «вызова»: одинарный, если хватает высоты, иначе быстрый двойной.</summary>
        public static JumpArc PlanOver(float v)
        {
            var one = Arc(v, -1f, B.hangTop);
            return Slack(one, 1f) >= B.capWindowTime ? one : Arc(v, B.quickTapTime * 0.7f, B.hangTop);
        }

        /// <summary>Дофамин за «вызов».</summary>
        public static float ChallengeGain => B.gainMax * B.gainSingleMul * B.challengeGainMul;

        /// <summary>Дофамин премии за серию: как за задачу длины streakGainLength на этой скорости.</summary>
        public static float StreakGain(float v) => B.streakGainLength <= 0 ? 0f : Gain(B.streakGainLength, v, B.streakGainLength > CapSingle(v));

        /// <summary>Окно уровня потолка: сверху вниз равными шагами.</summary>
        public static float Window(int level)
        {
            if (level <= 0) return H(V0) - 0.3f;
            return B.windowTop - (B.ceilingLevels - level) * B.windowStep;
        }

        /// <summary>Скорость, выше которой даже одинарный прыжок бьёт в потолок.</summary>
        public static float VFit(int level) => VFit(level, 1f);

        /// <summary>То же для второго тапа у самой вершины — выше прыжка не бывает.</summary>
        public static float VFitApex(int level) => VFit(level, 1f + B.airJumpMul * B.airJumpMul);

        /// <summary>topMul — во сколько раз вершина выше, чем у одинарного прыжка.</summary>
        static float VFit(int level, float topMul)
        {
            if (level <= 0) return 0f;
            float vy = Mathf.Sqrt(2f * GUp * Window(level) / topMul);
            return V0 + (vy - B.jumpVyMin) * (VMax - V0) / (B.jumpVyMax - B.jumpVyMin);
        }

        /// <summary>Дофамин за задачу. Одинарная даёт меньше: полный прирост — только за эпик на пределе.</summary>
        public static float Gain(int L, float v, bool epic)
        {
            float r = (float)L / Cap(v, epic);
            float k = Mathf.Clamp01((r - B.gainR0) / (1f - B.gainR0));
            return B.gainMax * k * k * (epic ? 1f : B.gainSingleMul);
        }

        /// <summary>SP за задачу длины L: растут экспоненциально, поэтому выгодно бежать быстро.</summary>
        public static int Points(int L)
        {
            var p = B.taskPoints;
            return p == null || p.Length == 0 ? L : p[Mathf.Clamp(L, 1, p.Length) - 1];
        }

        public static float Mod(float a, float m)
        {
            float r = a % m;
            return r < 0 ? r + m : r;
        }

        public static float WrapSigned(float a, float m)
        {
            float r = Mod(a, m);
            return r > m * 0.5f ? r - m : r;
        }
    }
}
