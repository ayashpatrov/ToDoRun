using UnityEngine;

namespace ToDoRun
{
    public enum ObType { Normal, Hanging, Retract, Growing }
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
        public bool announced;        // для обучения: впервые показан на экране
        public bool ranOver;          // выдвижной: по нему пробежали, пока он был в полу (ачивка «Кайрос»)

        // выдвижной
        public float tau, cycle, tDown;
        public bool synced;
        public float height = 1f;     // текущая высота выдвижного (0..1)

        // растущий
        public bool growStarted, growLocked;
        public float growTimer;

        public float End => x + len;
        public bool IsGround => type != ObType.Hanging;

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
                if (!growStarted && x < sim.viewRight) growStarted = true;
                if (growStarted && !growLocked)
                {
                    growTimer += dt;
                    while (growTimer >= B.growInterval && len < lenMax)
                    {
                        len++;
                        growTimer -= B.growInterval;
                    }
                    if (len >= lenMax || x - (sim.px + hw) < B.growLockDistance) growLocked = true;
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
                    y0 = B.hangBottom; y1 = B.hangTop;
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

    public class Coin
    {
        public float x, y;
        public bool taken;
    }
}
