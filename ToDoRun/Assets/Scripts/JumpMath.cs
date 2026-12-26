using UnityEngine;

namespace ToDoRun
{
    /// <summary>Формулы прыжка, способности, окна потолка и дофамина (спека, раздел 5).</summary>
    public static class JumpMath
    {
        static GameBalance B => Balance.B;

        public static float Vy(float v) => B.jumpK * v;
        public static float GUp => B.gravity;
        public static float GDown => B.gravity * Mathf.Max(1f, B.fallGravityMul);

        /// <summary>Гравитация для текущей вертикальной скорости: на падении — «тяжёлая».</summary>
        public static float Gravity(float vy) => vy > 0f ? GUp : GDown;

        /// <summary>Время подъёма до вершины.</summary>
        public static float TApex(float v) => Vy(v) / GUp;

        /// <summary>Полное время в воздухе (прыжок с пола на пол).</summary>
        public static float AirTime(float v) => TApex(v) + Mathf.Sqrt(2f * H(v) / GDown);

        /// <summary>Дальность прыжка с пола на пол.</summary>
        public static float D(float v) => v * AirTime(v);

        /// <summary>Высота ног через t секунд после отрыва.</summary>
        public static float HeightAt(float v, float t)
        {
            float ta = TApex(v);
            if (t <= ta) return Vy(v) * t - 0.5f * GUp * t * t;
            float d = t - ta;
            return Mathf.Max(0f, H(v) - 0.5f * GDown * d * d);
        }

        /// <summary>
        /// Расстояние от точки отрыва до середины участка, где ноги выше блока.
        /// Дуга несимметрична, поэтому это не D/2.
        /// </summary>
        public static float MidOffset(float v)
        {
            if (!Times(v, B.blockHeight, out float t1, out float t2)) return D(v) * 0.5f;
            return v * (t1 + t2) * 0.5f;
        }

        /// <summary>Высота ног над серединой блока при идеальном прыжке (для монеток).</summary>
        public static float HeightOverMid(float v)
        {
            if (!Times(v, B.blockHeight, out float t1, out float t2)) return H(v);
            return HeightAt(v, (t1 + t2) * 0.5f);
        }

        public static float H(float v)
        {
            float vy = Vy(v);
            return vy * vy / (2f * B.gravity);
        }

        /// <summary>Моменты, когда ноги поднимаются выше h и опускаются ниже h.</summary>
        public static bool Times(float v, float h, out float t1, out float t2)
        {
            float vy = Vy(v);
            float disc = vy * vy - 2f * GUp * h;
            if (disc <= 0f)
            {
                t1 = t2 = vy / GUp;
                return false;
            }
            t1 = (vy - Mathf.Sqrt(disc)) / GUp;
            t2 = TApex(v) + Mathf.Sqrt(2f * (H(v) - h) / GDown);
            return true;
        }

        /// <summary>Горизонтальная дистанция, на которой ноги выше блока.</summary>
        public static float EffectiveDistance(float v)
        {
            if (!Times(v, B.blockHeight, out float t1, out float t2)) return 0f;
            return v * (t2 - t1);
        }

        /// <summary>Максимальная длина блока, перепрыгиваемая с окном отрыва ≥ capWindowTime.</summary>
        public static int Lcap(float v)
        {
            float x = EffectiveDistance(v) - B.playerWidth - B.capWindowTime * v;
            int l = Mathf.FloorToInt(x + 1e-4f);
            return Mathf.Clamp(l, 0, B.maxLength);
        }

        /// <summary>Окно отрыва (с) для блока длины L на скорости v.</summary>
        public static float TakeoffWindow(float v, float L)
        {
            return (EffectiveDistance(v) - B.playerWidth - L) / Mathf.Max(0.01f, v);
        }

        public static float SpeedForLcap(int L)
        {
            float lo = 0.5f, hi = 40f;
            for (int i = 0; i < 60; i++)
            {
                float m = (lo + hi) * 0.5f;
                if (Lcap(m) >= L) hi = m; else lo = m;
            }
            return hi + 1e-3f;
        }

        static float[] _levelSpeed;

        /// <summary>Скорость, с которой берётся задача длины L (= уровень потолка L).</summary>
        public static float LevelSpeed(int L)
        {
            if (_levelSpeed == null || _levelSpeed.Length != B.maxLength + 1)
            {
                _levelSpeed = new float[B.maxLength + 1];
                for (int i = 1; i <= B.maxLength; i++) _levelSpeed[i] = SpeedForLcap(i);
            }
            return _levelSpeed[Mathf.Clamp(L, 1, B.maxLength)];
        }

        static float _v0 = -1f;

        /// <summary>Стартовая скорость: берёт задачу длины 1 с комфортным окном, но не больше.</summary>
        public static float V0
        {
            get
            {
                if (_v0 > 0) return _v0;
                _v0 = Mathf.Max(SpeedForLcap(1), SpeedForWindow(1, B.startWindowTime));
                if (Lcap(_v0) > 1) _v0 = SpeedForLcap(1);
                return _v0;
            }
        }

        public static float VMax => LevelSpeed(B.maxLength);

        /// <summary>
        /// Окно уровня потолка: ровно хватает на прыжок, которым берётся задача длины = уровню.
        /// Уровень 0 — меньше, чем нужно для задачи длины 1.
        /// </summary>
        public static float Window(int level)
        {
            if (level <= 0) return H(V0) - 0.3f;
            return H(Mathf.Max(LevelSpeed(level), V0)) + B.windowMargin;
        }

        /// <summary>Минимальная скорость, при которой окно отрыва для длины L не меньше t.</summary>
        public static float SpeedForWindow(int L, float t)
        {
            float lo = 0.5f, hi = 40f;
            for (int i = 0; i < 60; i++)
            {
                float m = (lo + hi) * 0.5f;
                if (TakeoffWindow(m, L) >= t) hi = m; else lo = m;
            }
            return hi + 1e-3f;
        }

        public static float VFit(int level)
        {
            if (level <= 0) return 0f;
            return Mathf.Sqrt(2f * B.gravity * Window(level)) / B.jumpK;
        }

        public static float Gain(int L, float v)
        {
            int cap = Mathf.Max(1, Lcap(v));
            float r = (float)L / cap;
            float k = Mathf.Clamp01((r - B.gainR0) / (1f - B.gainR0));
            return B.gainMax * k * k;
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
