using System.Collections.Generic;
using UnityEngine;

namespace ToDoRun
{
    /// <summary>
    /// Генератор трассы (спека, раздел 7). Планирует задачи впереди так, чтобы
    /// каждая была проходима при скорости, которую игрок будет иметь, если не ошибётся.
    /// </summary>
    public class Generator
    {
        struct PlanItem
        {
            public ObType type;
            public int len;
            public int lenMax;
            public bool combo;
            public bool antiphase;
        }

        readonly RunSim sim;
        System.Random rng;
        GameBalance B => Balance.B;

        public int n;
        int sinceCap;
        int lastPerson;
        int lastChallenge, firstHanging;
        PersonKind lastKind;
        float minNext;                // раньше этой точки задачу не ставить: там стоит человек
        float prevMid, prevMax;
        public float lastEnd;
        readonly Queue<PlanItem> queue = new Queue<PlanItem>();
        Obstacle lastRetract;

        public Generator(RunSim s) { sim = s; }

        public void Reset(float startX, int seed)
        {
            rng = new System.Random(seed);
            n = 0;
            sinceCap = 0;
            lastPerson = 0;
            lastChallenge = 0;
            firstHanging = RI(B.firstHangingFrom, B.firstHangingTo) - 1;
            minNext = startX;
            prevMid = prevMax = startX + B.firstObstacleDistance;
            lastEnd = startX;
            queue.Clear();
            lastRetract = null;
        }

        /// <summary>Доля задач на пределе: растёт по ходу забега, чтобы игра не кончалась на разгоне.</summary>
        float AtCap => Mathf.Lerp(B.atCapChance, B.lateAtCapChance, (float)n / Mathf.Max(1, B.lateAtCapTask));

        float R() => (float)rng.NextDouble();
        int RI(int a, int b) => a >= b ? a : rng.Next(a, b + 1);

        public void Fill(float untilX)
        {
            int guard = 0;
            while (lastEnd < untilX && guard++ < 32) PlanNext();
        }

        /// <summary>Пауза на земле между задачами: чем больше дофамина, тем она короче.</summary>
        float GapTime(bool combo, float vp) =>
            BaseGap(combo) * Mathf.Lerp(B.gapSlowMul, B.gapFastMul, sim.DopamineOf(vp));

        float BaseGap(bool combo)
        {
            var g = B.gapTimes;
            if (g == null || g.Length == 0) return 0.3f;
            if (combo) return g[g.Length - 1];
            int i = n < B.unlockHanging ? 0 : n < B.unlockRetract ? 1 : n < B.unlockGrowing ? 2 : n < B.unlockCombos ? 3 : 4;
            return g[Mathf.Min(i, g.Length - 1)];
        }

        void PlanNext()
        {
            float vp = sim.PlannedSpeed();
            int cap = JumpMath.CapSingle(vp);
            if (queue.Count == 0 && n >= B.unlockPeople && n - lastPerson >= B.peopleMinTasks && R() < B.peopleChance) PlacePerson(vp);
            else if (queue.Count == 0 && n >= B.unlockChallenge && n - lastChallenge >= B.challengeMinTasks && R() < B.challengeChance) PlaceChallenge(vp);
            if (queue.Count == 0 && n >= B.unlockCombos && R() < B.comboChance) EnqueueCombo(cap, JumpMath.CapDouble(vp));
            PlanItem it = queue.Count > 0 ? queue.Dequeue()
                : n == firstHanging ? new PlanItem { type = ObType.Hanging, len = RI(B.hangMinLen, B.hangMaxLen) }
                : RandomItem(cap, JumpMath.CapDouble(vp));
            Place(it, vp, cap);
            n++;
        }

        /// <summary>Длина обычной задачи. Когда эпики открыты, гарантия «на пределе» — это эпик.</summary>
        int GroundLen(int cap, int capD)
        {
            sinceCap++;
            int L;
            if (n >= B.unlockEpic)
            {
                if (sinceCap >= B.atCapGuarantee || R() < B.epicChance)
                {
                    sinceCap = 0;
                    return R() < AtCap ? capD : RI(cap + 1, capD);
                }
                return R() < AtCap ? cap : Mathf.Max(1, RI(cap - 2, cap));
            }
            if (sinceCap >= B.atCapGuarantee || R() < B.atCapChance) L = cap;
            else L = Mathf.Max(1, RI(cap - 2, cap - 1));
            if (L >= cap) sinceCap = 0;
            return L;
        }

        PlanItem RandomItem(int cap, int capD)
        {
            float wN = B.weightNormal;
            float wH = n >= B.unlockHanging ? B.weightHanging : 0f;
            float wR = n >= B.unlockRetract ? B.weightRetract : 0f;
            float wG = n >= B.unlockGrowing ? B.weightGrowing : 0f;
            float r = R() * (wN + wH + wR + wG);
            var it = new PlanItem();
            if ((r -= wN) < 0) it.type = ObType.Normal;
            else if ((r -= wH) < 0) it.type = ObType.Hanging;
            else if ((r -= wR) < 0) it.type = ObType.Retract;
            else it.type = ObType.Growing;

            switch (it.type)
            {
                case ObType.Normal:
                    it.len = GroundLen(cap, capD);
                    break;
                case ObType.Hanging:
                    it.len = RI(B.hangMinLen, B.hangMaxLen);
                    break;
                case ObType.Retract:
                    it.len = RI(Mathf.Max(1, cap - 2), Mathf.Min(cap + B.retractOverCap, B.retractMaxLength));
                    if (it.len >= cap) sinceCap = 0;
                    break;
                case ObType.Growing:
                    it.lenMax = RI(cap, Mathf.Min(cap + 2, capD));   // иногда вырастает до эпика: спасает второй тап
                    it.len = 1;
                    sinceCap = 0;
                    break;
            }
            if (it.lenMax < it.len) it.lenMax = it.len;
            return it;
        }

        void EnqueueCombo(int cap, int capD)
        {
            void Add(ObType t, int len, int lenMax = 0, bool anti = false)
            {
                queue.Enqueue(new PlanItem { type = t, len = len, lenMax = Mathf.Max(len, lenMax), combo = true, antiphase = anti });
            }
            switch (RI(0, 5))
            {
                case 0: // рутина
                    Add(ObType.Normal, 1); Add(ObType.Normal, 1); Add(ObType.Normal, 1);
                    break;
                case 1: // прыгнул, приземлился, не прыгай
                    Add(ObType.Normal, Mathf.Max(1, cap - 1)); Add(ObType.Hanging, 2);
                    break;
                case 2: // два выдвижных в противофазе
                    int l = RI(Mathf.Max(1, cap - 1), cap);
                    Add(ObType.Retract, l); Add(ObType.Retract, l, 0, true);
                    break;
                case 3: // висящий, затем длинный
                    Add(ObType.Hanging, 3); Add(ObType.Normal, capD);
                    break;
                case 4: // эпик, а сразу за ним чужая задача: лишний раз не тапай
                    Add(ObType.Normal, RI(cap + 1, capD)); Add(ObType.Hanging, 3);
                    break;
                default: // растущий, затем выдвижной
                    Add(ObType.Growing, 1, cap); Add(ObType.Retract, Mathf.Max(1, cap - 1));
                    break;
            }
        }

        /// <summary>Левый край препятствия длины L, которое надо перепрыгнуть, и точки приземления после него.</summary>
        float JumpSpot(float L, float tg, float vp, out float newMid, out float newMax)
        {
            float hw = B.playerWidth * 0.5f;
            var arc = JumpMath.Plan(vp, L);
            float mid = arc.Mid;                  // дуга несимметрична: середина окна над блоком не в D/2
            float a1 = prevMid + tg * vp - L * 0.5f + mid;     // tGap от приземления до середины окна
            float a2 = prevMax - L - hw + vp * arc.clear1 + 0.05f;          // всё окно отрыва после самого позднего приземления
            float a3 = prevMax + hw + 0.15f;                         // не приземлиться на блок
            float a = Mathf.Max(Mathf.Max(a1, minNext), Mathf.Max(a2, a3));
            newMid = a + L * 0.5f - mid + arc.D;
            newMax = a - hw - vp * arc.clear0 + arc.D;
            if (arc.Double)   // под низким потолком эпик берут поздним вторым тапом — приземляются дальше
                newMax = Mathf.Max(newMax, a + L * 0.5f - mid + JumpMath.Arc(vp, JumpMath.LateTap(vp)).D);
            return a;
        }

        /// <summary>Человек навстречу: место под него как под задачу длины 1. Задачей не считается.</summary>
        void PlacePerson(float vp)
        {
            lastPerson = n;
            int kinds = n >= B.unlockDept ? 5 : 4;
            var kind = (PersonKind)RI(0, kinds - 1);
            if (kind == lastKind) kind = (PersonKind)(((int)kind + 1) % kinds);   // не один и тот же дважды подряд
            lastKind = kind;
            float a = JumpSpot(1f, GapTime(false, vp), vp, out prevMid, out prevMax);
            var p = new Person { kind = kind, meet = a + 0.5f };
            minNext = p.meet + B.peopleWalkRatio * B.peopleWalkFrom + 0.8f;       // стоит до выхода, не внутри блока
            lastEnd = Mathf.Max(prevMax, minNext);
            sim.AddPerson(p);
        }

        /// <summary>
        /// Вызов: одна клетка в воздухе, без цепей. Места хватает и перелететь сверху, и пробежать под ним.
        /// Необязателен, поэтому задачей не считается, и его дофамин в план скорости не входит.
        /// </summary>
        void PlaceChallenge(float vp)
        {
            lastChallenge = n;
            float hw = B.playerWidth * 0.5f;
            var arc = JumpMath.PlanOver(vp);
            float a = Mathf.Max(prevMid + GapTime(false, vp) * vp - 0.5f + arc.Mid, prevMax - 1f - hw + vp * arc.clear1 + 0.05f);
            a = Mathf.Max(a, Mathf.Max(minNext, prevMax + hw + 0.25f));
            sim.AddObstacle(new Obstacle { type = ObType.Challenge, len = 1, lenMax = 1, x = a });
            sim.AddCoin(a + 0.5f, arc.HeightOverMid + B.playerHeight * 0.5f);   // монетка всегда
            prevMid = a + 0.5f - arc.Mid + arc.D;
            prevMax = Mathf.Max(a - hw - vp * arc.clear0 + arc.D, a + 1f + hw + 0.05f);
            lastEnd = prevMax;
        }

        void Place(PlanItem it, float vp, int cap)
        {
            float tg = GapTime(it.combo, vp);
            float hw = B.playerWidth * 0.5f;

            var ob = new Obstacle { type = it.type, len = it.len, lenMax = Mathf.Max(it.len, it.lenMax) };
            bool groundRun = it.type == ObType.Hanging || (it.type == ObType.Retract && it.len > cap);
            float a, newMid, newMax;

            if (!groundRun)
            {
                a = JumpSpot(ob.lenMax, tg, vp, out newMid, out newMax);
                if (it.type == ObType.Retract) newMax = Mathf.Max(newMax, a + ob.lenMax + hw + 0.05f);
            }
            else
            {
                a = Mathf.Max(minNext, Mathf.Max(prevMax + hw + 0.25f, prevMid + tg * vp * 0.5f + hw));
                newMid = newMax = a + ob.len + hw + 0.05f;
            }
            ob.x = a;
            ob.epic = it.type != ObType.Hanging && ob.lenMax > cap;
            ob.plannedGain = it.type == ObType.Hanging ? 0f : JumpMath.Gain(ob.lenMax, vp, ob.epic);
            ob.atCap = it.type == ObType.Normal && ob.len >= JumpMath.Cap(vp, ob.epic || n >= B.unlockEpic);

            if (it.type == ObType.Retract)
            {
                ob.tDown = Mathf.Max(B.retractDownMin, (ob.len + B.playerWidth) / vp + B.retractDownMargin);
                ob.cycle = B.retractUp + 2f * B.retractMove + ob.tDown;
                ob.synced = ob.len > cap;
                if (ob.synced)
                {
                    float vAvg = Mathf.Max(0.1f, (sim.v + vp) * 0.5f);
                    float tArr = (a - hw - sim.px) / vAvg;
                    ob.tau = JumpMath.Mod(ob.DownStart + B.retractDownMargin * 0.5f - tArr, ob.cycle);
                }
                else if (it.antiphase && lastRetract != null)
                {
                    ob.tau = JumpMath.Mod(lastRetract.tau + ob.cycle * 0.5f, ob.cycle);
                }
                else ob.tau = R() * ob.cycle;
                ob.height = ob.RetractHeight(ob.tau);
                lastRetract = ob;
            }

            if (it.type == ObType.Normal && R() < (ob.atCap ? B.coinChanceAtCap : ob.epic || ob.len == cap - 1 ? B.coinChanceNearCap : 0f))
                sim.AddCoin(a + ob.len * 0.5f, JumpMath.Plan(vp, ob.len).HeightOverMid + B.playerHeight * 0.5f);
            if (it.type == ObType.Hanging && R() < B.coinChanceHanging)
                sim.AddCoin(a + ob.len * 0.5f, 0.5f);

            sim.AddObstacle(ob);
            prevMid = newMid;
            prevMax = newMax;
            lastEnd = Mathf.Max(newMax, a + ob.lenMax);
        }
    }
}
