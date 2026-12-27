using UnityEngine;

namespace ToDoRun
{
    public enum ObType { Normal, Hanging, Retract, Growing, Challenge }
    public enum ObState { Pending, Done, Failed, Grey }

    /// <summary>Задача на трассе. x — левый край, len — длина в клетках.</summary>
    public class Obstacle
    {
        public ObType type;
        public float x;
        public int len;
        public int lenMax;
        public ObState state = ObState.Pending;
        public bool touched;          // касание (для анимации обрушения)
        public float plannedGain;
        public bool atCap;
        public bool epic;             // одним тапом не взять: нужен второй
        public bool announced;        // для обучения: впервые показан на экране
        public bool jumpedOver;       // вызов: ноги прошли выше блока
        public bool ranOver;          // выдвижной: по нему пробежали, пока он был в полу (ачивка «Кайрос»)

        // выдвижной
        public float tau, cycle, tDown;
        public bool synced;
        public float height = 1f;     // текущая высота выдвижного (0..1)

        // растущий
        public bool growStarted, growLocked;
        public float growTimer, growStep;

        public float End => x + len;
        public bool IsAir => type == ObType.Hanging || type == ObType.Challenge;

        static GameBalance B => Balance.B;

        public float DownStart => B.retractUp + B.retractMove;

        public float RetractHeight(float t)
        {
            float u = B.retractUp, m = B.retractMove;
            t = JumpMath.Mod(t, cycle);
            if (t < u) return 1f;
            t -= u;
            if (t < m) return 1f - t / m;
            t -= m;
            if (t < tDown) return 0f;
            t -= tDown;
            return Mathf.Clamp01(t / m);
        }

        public void Update(float dt, RunSim sim)
        {
            float hw = B.playerWidth * 0.5f;
            if (type == ObType.Retract)
            {
                float rate = 1f;
                float front = sim.px + hw;
                if (synced && state == ObState.Pending && front < x - 0.01f)
                {
                    float tRem = (x - front) / Mathf.Max(0.1f, sim.v);
                    float target = JumpMath.Mod(DownStart + B.retractDownMargin * 0.5f - tRem, cycle);
                    float diff = JumpMath.WrapSigned(target - tau, cycle);
                    rate = Mathf.Clamp(1f + diff * 1.5f, 0.6f, 1.4f);
                }
                tau = JumpMath.Mod(tau + dt * rate, cycle);
                height = RetractHeight(tau);
            }
            else if (type == ObType.Growing)
            {
                if (state != ObState.Pending) return;
                float dist = x - (sim.px + hw);
                if (!growStarted && dist < B.growStartDistance)
                {
                    // растёт перед самым носом: целиком — за время, пока игрок пробегает эти клетки.
                    // Дальний край всегда впереди игрока, поэтому прыжок вплотную берёт блок и во время роста
                    growStarted = true;
                    growStep = Mathf.Max(0.01f, dist / Mathf.Max(0.1f, sim.v) / Mathf.Max(1, lenMax - len));
                }
                if (growStarted && !growLocked)
                {
                    growTimer += dt;
                    while (growTimer >= growStep && len < lenMax)
                    {
                        len++;
                        growTimer -= growStep;
                    }
                    if (len >= lenMax) growLocked = true;
                }
            }
        }

        /// <summary>Касается ли хитбокс персонажа этой задачи.</summary>
        public bool Overlaps(float l, float r, float b, float t)
        {
            float y0, y1;
            switch (type)
            {
                case ObType.Hanging:
                    y0 = B.hangBottom; y1 = 99f;   // цепи тоже чужие: сверху не перелететь
                    break;
                case ObType.Challenge:
                    y0 = B.hangBottom; y1 = B.hangTop;   // без цепей: сверху можно
                    break;
                case ObType.Retract:
                    if (height <= 0.001f) return false;
                    y0 = 0f; y1 = B.blockHeight * height;
                    break;
                default:
                    y0 = 0f; y1 = B.blockHeight;
                    break;
            }
            return l < x + len && r > x && b < y1 && t > y0;
        }
    }

    public enum PersonKind { Manager, Product, Business, Director, Dept }

    /// <summary>
    /// Человек навстречу (спека, 6.6). Его место — функция положения игрока, поэтому они всегда
    /// встречаются ровно в точке meet, на любой скорости: проходимость гарантирует генератор.
    /// </summary>
    public class Person
    {
        public PersonKind kind;
        public float meet;
        public bool touched, passed, announced;

        static GameBalance B => Balance.B;
        public float X(float px) => meet + B.peopleWalkRatio * Mathf.Min(meet - px, B.peopleWalkFrom);
    }

    public class Coin
    {
        public float x, y;
        public bool taken;
    }
}
