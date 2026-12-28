using System;
using System.Collections.Generic;
using UnityEngine;

namespace ToDoRun
{
    public enum DeathCause { None, Window, Ceiling, Finish }
    public enum DeathPhase { None, Hit, Fall, Descend, Done, Finish, FinishDone }

    /// <summary>
    /// Детерминированная симуляция забега: персонаж, задачи, потолок, монетки.
    /// Ничего не знает о графике — сообщает о событиях через event'ы.
    /// </summary>
    public class RunSim
    {
        GameBalance B => Balance.B;

        public readonly float v0, vMax;

        public float px, py, vy, v;
        public bool grounded = true;
        public float airT;            // секунд с отрыва
        public bool airJumped;        // второй тап уже потрачен
        public int level;
        public float invuln, buffer, stumble, brake;
        public int pendingDrops;      // провалы в воздухе: потолок опустится при приземлении

        public int score, tasksDone, tasksFailed, maxTask, coinsRun;
        public float time, peakV;
        public int raises, streak;
        public bool alive, overheated, reachedMax, idle = true;

        public DeathCause cause;
        public DeathPhase phase;
        public float phaseT, deathCeilFrom, deathCeilY;

        public readonly List<Obstacle> obstacles = new List<Obstacle>();
        public readonly List<Coin> coins = new List<Coin>();
        public readonly List<Person> people = new List<Person>();
        public int peopleHit;
        public readonly Generator gen;

        public float viewLeft, viewRight;

        public event Action<bool> OnAirJump;           // второй тап; bool: быстрый
        public event Action OnJump, OnLand, OnRaise, OnMaxDopamine, OnDeathFinished, OnFinish;
        public event Action<int> OnStreak;             // серия без провала кратна streakLength; int — премия
        public event Action<Obstacle, float> OnSuccess;
        public event Action<Obstacle, bool> OnFail;     // потолок опустился; bool: был ли перегрев до провала
        public event Action<Obstacle> OnGrey, OnObstacleAdded, OnObstacleRemoved, OnFailHit;
        public event Action<Obstacle, int> OnShrink;   // задача укорочена; int — прежняя длина
        public event Action OnShrinkDone;
        public event Action<Obstacle> OnChallengeSkipped;   // пробежал под вызовом
        public event Action<Person> OnPersonAdded, OnPersonRemoved, OnPersonHit, OnPersonPassed;
        public event Action<Coin> OnCoinAdded, OnCoinTaken, OnCoinRemoved;
        public event Action<bool> OnOverheat;
        public event Action<DeathCause> OnDeath;

        public RunSim()
        {
            v0 = JumpMath.V0;
            vMax = JumpMath.VMax;
            gen = new Generator(this);
            v = v0;
            level = B.ceilingLevels;
        }

        public float HalfW => B.playerWidth * 0.5f;
        public float CeilY => B.playerHeight + JumpMath.Window(Mathf.Max(level, 0));
        public float InitCeilY => B.playerHeight + JumpMath.Window(B.ceilingLevels);
        public float Dopamine => Mathf.Clamp01((v - v0) / (vMax - v0));
        public float DopamineOf(float speed) => Mathf.Clamp01((speed - v0) / (vMax - v0));
        /// <summary>
        /// С какой скоростью персонаж бежит прямо сейчас. Сразу после провала — рывок торможения,
        /// на сам дофамин (v) он не влияет и кончается раньше неуязвимости.
        /// </summary>
        public float RunV => brake <= 0f ? v
            : v * Mathf.Lerp(1f, B.brakeMul, brake / Mathf.Max(0.01f, B.brakeRecover));
        public float VFit => JumpMath.VFit(level);
        public int RaisePrice => B.raiseBasePrice * Mathf.RoundToInt(Mathf.Pow(B.raisePriceMultiplier, raises));
        public bool Playing => !idle && alive;

        public bool CanRaise(int wallet) => Playing && level < B.ceilingLevels && wallet >= RaisePrice;

        public float PlannedSpeed()
        {
            float s = v;
            int st = streak;
            foreach (var o in obstacles)
            {
                if (o.state != ObState.Pending) continue;
                s = Mathf.Min(vMax, s + o.plannedGain);
                s = PlanStreak(o, ref st, s);
            }
            return s;
        }

        /// <summary>Скорость после премии, если на этой задаче она придёт. Вызов в серию не идёт.</summary>
        float PlanStreak(Obstacle o, ref int st, float s)
        {
            if (o.type == ObType.Challenge || B.streakLength <= 0 || ++st % B.streakLength != 0) return s;
            return Mathf.Min(vMax, s + JumpMath.StreakGain(s));
        }

        public void Clear()
        {
            foreach (var o in obstacles) OnObstacleRemoved?.Invoke(o);
            obstacles.Clear();
            foreach (var c in coins) OnCoinRemoved?.Invoke(c);
            coins.Clear();
            foreach (var p in people) OnPersonRemoved?.Invoke(p);
            people.Clear();
        }

        public void SetIdle()
        {
            Clear();
            idle = true;
            alive = true;
            px = 0; py = 0; vy = 0; v = v0;
            grounded = true;
            level = B.ceilingLevels;
            overheated = false;
            phase = DeathPhase.None;
            invuln = stumble = buffer = brake = 0;
        }

        public void StartRun(int seed)
        {
            Clear();
            idle = false;
            alive = true;
            px = 0; py = 0; vy = 0; v = Mathf.Lerp(v0, vMax, B.startDopamine);
            grounded = true;
            level = B.ceilingLevels;
            invuln = buffer = stumble = brake = 0;
            pendingDrops = 0;
            score = tasksDone = tasksFailed = maxTask = coinsRun = 0;
            time = 0; peakV = v;
            raises = 0; streak = 0; peopleHit = 0;
            overheated = false; reachedMax = false;
            cause = DeathCause.None;
            phase = DeathPhase.None;
            gen.Reset(px, seed);
        }

        public void AddObstacle(Obstacle o)
        {
            obstacles.Add(o);
            OnObstacleAdded?.Invoke(o);
        }

        public void AddPerson(Person p)
        {
            people.Add(p);
            OnPersonAdded?.Invoke(p);
        }

        public void AddCoin(float x, float y)
        {
            var c = new Coin { x = x, y = y };
            coins.Add(c);
            OnCoinAdded?.Invoke(c);
        }

        public void PressJump()
        {
            if (Playing) buffer = B.jumpBuffer;
        }

        public void Raise()
        {
            level = B.ceilingLevels;
            raises++;
            OnRaise?.Invoke();
            CheckOverheat();
        }

        void Jump()
        {
            vy = JumpMath.Vy(v);
            grounded = false;
            airT = 0;
            airJumped = false;
            buffer = 0;
            OnJump?.Invoke();
        }

        /// <summary>Второй тап в полёте. У самого пола тап считается прыжком после приземления (буфер).</summary>
        void AirJump()
        {
            if (vy < 0f && py < B.blockHeight) return;
            bool quick = airT <= B.quickTapTime;
            vy = JumpMath.SecondVy(v, airT, py);
            airJumped = true;
            buffer = 0;
            OnAirJump?.Invoke(quick);
        }

        public void Step(float dt)
        {
            if (idle) { time += dt; return; }
            if (!alive) { StepDeath(dt); return; }

            time += dt;
            if (invuln > 0) invuln -= dt;
            if (buffer > 0) buffer -= dt;
            if (stumble > 0) stumble -= dt;
            if (brake > 0) brake -= dt;

            if (grounded && buffer > 0) Jump();
            else if (!grounded && !airJumped && buffer > 0) AirJump();
            if (!grounded) airT += dt;

            px += RunV * dt;
            if (!grounded)
            {
                vy -= JumpMath.Gravity(vy) * dt;
                py += vy * dt;
                if (py <= 0f)
                {
                    py = 0f; vy = 0f; grounded = true;
                    OnLand?.Invoke();
                    if (pendingDrops > 0)
                    {
                        ApplyDrops();
                        if (!alive) return;
                    }
                    if (buffer > 0) Jump();
                }
            }

            // касание потолка — смерть
            if (py + B.playerHeight >= CeilY)
            {
                py = CeilY - B.playerHeight;
                Die(DeathCause.Ceiling);
                return;
            }

            float l = px - HalfW, r = px + HalfW, b = py, t = py + B.playerHeight;
            for (int i = 0; i < obstacles.Count; i++)
            {
                var o = obstacles[i];
                o.Update(dt, this);
                if (o.state != ObState.Pending) continue;
                if (o.type == ObType.Retract && grounded && o.height <= 0.001f && l < o.End && r > o.x) o.ranOver = true;
                if (o.Overlaps(l, r, b, t))
                {
                    o.touched = true;
                    if (invuln > 0) { o.state = ObState.Grey; OnGrey?.Invoke(o); }
                    else
                    {
                        Fail(o);
                        if (!alive) return;
                    }
                    continue;
                }
                if (o.type == ObType.Challenge && l < o.End && r > o.x) o.jumpedOver = b >= B.hangTop;
                if (l > o.End)
                {
                    // вызов не взят: пробежал мимо — ничего не потерял
                    if (invuln > 0 || (o.type == ObType.Challenge && !o.jumpedOver))
                    {
                        o.state = ObState.Grey;
                        OnGrey?.Invoke(o);
                        if (invuln <= 0 && o.type == ObType.Challenge) OnChallengeSkipped?.Invoke(o);
                    }
                    else Success(o);
                }
            }

            float pw = B.peopleWidth * 0.5f;
            foreach (var p in people)
            {
                if (p.passed) continue;
                float x = p.X(px);
                if (!p.touched && l < x + pw && r > x - pw && b < B.peopleHeight)
                {
                    p.touched = true;
                    if (invuln <= 0) HitPerson(p);
                }
                if (l > x + pw)
                {
                    p.passed = true;
                    if (!p.touched) OnPersonPassed?.Invoke(p);
                }
            }

            float cs = B.coinSize * 0.5f;
            foreach (var c in coins)
            {
                if (c.taken) continue;
                if (l < c.x + cs && r > c.x - cs && b < c.y + cs && t > c.y - cs)
                {
                    c.taken = true;
                    coinsRun++;
                    OnCoinTaken?.Invoke(c);
                }
            }

            if (B.finishTime > 0 && time >= B.finishTime && grounded && pendingDrops == 0) { Finish(); return; }

            CheckOverheat();

            gen.Fill(viewRight + B.spawnAheadScreens * (viewRight - viewLeft));

            for (int i = obstacles.Count - 1; i >= 0; i--)
            {
                var o = obstacles[i];
                if (o.state != ObState.Pending && o.End < viewLeft - 3f)
                {
                    OnObstacleRemoved?.Invoke(o);
                    obstacles.RemoveAt(i);
                }
            }
            for (int i = people.Count - 1; i >= 0; i--)
            {
                if (people[i].X(px) < viewLeft - 3f)
                {
                    OnPersonRemoved?.Invoke(people[i]);
                    people.RemoveAt(i);
                }
            }
            for (int i = coins.Count - 1; i >= 0; i--)
            {
                if (coins[i].x < viewLeft - 3f)
                {
                    OnCoinRemoved?.Invoke(coins[i]);
                    coins.RemoveAt(i);
                }
            }
        }

        void CheckOverheat()
        {
            bool oh = alive && !idle && v > VFit + 1e-4f;
            if (oh != overheated)
            {
                overheated = oh;
                OnOverheat?.Invoke(oh);
            }
        }

        /// <summary>Игра пройдена: персонаж останавливается, все задачи на трассе закрыты.</summary>
        void Finish()
        {
            alive = false;
            cause = DeathCause.Finish;
            phase = DeathPhase.Finish;
            phaseT = 0;
            if (overheated) { overheated = false; OnOverheat?.Invoke(false); }
            foreach (var o in obstacles) if (o.state == ObState.Pending) o.state = ObState.Done;
            OnFinish?.Invoke();
        }

        void Success(Obstacle o)
        {
            o.state = ObState.Done;
            tasksDone++;
            score += JumpMath.Points(o.len);
            maxTask = Mathf.Max(maxTask, o.len);
            float gain = o.type == ObType.Hanging ? 0f : o.type == ObType.Challenge ? JumpMath.ChallengeGain : JumpMath.Gain(o.len, v, o.epic);
            v = Mathf.Min(vMax, v + gain);
            peakV = Mathf.Max(peakV, v);
            OnSuccess?.Invoke(o, gain);
            if (o.type != ObType.Challenge && B.streakLength > 0 && ++streak % B.streakLength == 0)
            {
                v = Mathf.Min(vMax, v + JumpMath.StreakGain(v));
                peakV = Mathf.Max(peakV, v);
                coinsRun += B.streakReward;
                OnStreak?.Invoke(B.streakReward);
            }
            if (!reachedMax && v >= vMax - 1e-3f)
            {
                reachedMax = true;
                OnMaxDopamine?.Invoke();
            }
        }

        void Fail(Obstacle o)
        {
            bool wasOh = overheated;
            lastFailed = o;
            lastFailWasOh = wasOh;
            o.state = ObState.Failed;
            tasksFailed++;
            streak = 0;
            v = Mathf.Max(v0, v - B.failSpeedPenalty);
            invuln = B.invulnTime;
            brake = B.brakeTime + B.brakeRecover;
            stumble = B.stumbleTime;
            pendingDrops++;
            OnFailHit?.Invoke(o);
            ShrinkAhead();
            if (grounded) ApplyDrops(o, wasOh);
        }

        /// <summary>
        /// Столкнулся с человеком: дофамин падает (Департамент — в ноль), потолок и серия не меняются.
        /// В перегреве это заодно и остужает.
        /// </summary>
        void HitPerson(Person p)
        {
            peopleHit++;
            v = p.kind == PersonKind.Dept ? v0 : v0 + (v - v0) * (1f - B.peopleDopamineLoss);
            stumble = B.stumbleTime;
            OnPersonHit?.Invoke(p);
            ShrinkAhead();
        }

        Obstacle lastFailed;
        bool lastFailWasOh;

        /// <summary>
        /// После провала скорость падает, и задачи, уже поставленные впереди под старую скорость,
        /// стали бы непроходимыми. Укорачиваем их (с дальнего края) под новую способность:
        /// «задачу упростили». Позиции не трогаем — промежутки при меньшей скорости только растут.
        /// </summary>
        void ShrinkAhead()
        {
            float hw = HalfW;
            float vp = v;
            float front = px + hw + 0.05f;
            bool any = false;
            int st = streak;
            foreach (var o in obstacles)
            {
                if (o.state != ObState.Pending || o.x < front) continue;
                int cap = JumpMath.Cap(vp, o.epic);
                int oldLen = o.len, oldMax = o.lenMax;
                switch (o.type)
                {
                    case ObType.Normal:
                        if (o.len > cap) o.len = o.lenMax = cap;
                        break;
                    case ObType.Growing:
                        if (o.lenMax > cap) o.lenMax = cap;
                        if (o.len > o.lenMax) o.len = o.lenMax;
                        break;
                    case ObType.Retract:
                        if (!o.synced)
                        {
                            if (o.len > cap) o.len = o.lenMax = cap;
                        }
                        else
                        {
                            // по выдвижному бегут, пока он задвинут: при меньшей скорости нужно дольше
                            float tDown = Mathf.Max(B.retractDownMin, (o.len + B.playerWidth) / vp + B.retractDownMargin);
                            if (tDown > o.tDown)
                            {
                                float phase = o.tau / o.cycle;
                                o.tDown = tDown;
                                o.cycle = B.retractUp + 2f * B.retractMove + tDown;
                                o.tau = phase * o.cycle;
                            }
                        }
                        break;
                }
                if (o.len != oldLen || o.lenMax != oldMax)
                {
                    any = true;
                    OnShrink?.Invoke(o, Mathf.Max(oldLen, oldMax));
                }
                if (o.type == ObType.Challenge)
                {
                    // монетка — на высоту прыжка при новой скорости
                    foreach (var c in coins)
                        if (!c.taken && c.x > o.x && c.x < o.End) c.y = Mathf.Min(c.y, JumpMath.PlanOver(vp).HeightOverMid + B.playerHeight * 0.5f);
                }
                if (o.type == ObType.Normal || o.type == ObType.Growing || (o.type == ObType.Retract && !o.synced))
                {
                    // монетка над задачей — на высоту новой дуги
                    float cx0 = o.x - 0.01f, cx1 = o.x + Mathf.Max(oldLen, oldMax) + 0.01f;
                    foreach (var c in coins)
                    {
                        if (c.taken || c.x < cx0 || c.x > cx1 || c.y < 1.2f) continue;
                        c.x = o.x + o.lenMax * 0.5f;
                        c.y = Mathf.Min(c.y, JumpMath.Plan(vp, o.lenMax).HeightOverMid + B.playerHeight * 0.5f);
                    }
                }
                o.atCap = o.type == ObType.Normal && o.len >= cap;
                o.plannedGain = o.IsAir ? 0f : JumpMath.Gain(o.lenMax, vp, o.epic);
                vp = Mathf.Min(vMax, vp + o.plannedGain);
                vp = PlanStreak(o, ref st, vp);
            }
            if (any) OnShrinkDone?.Invoke();
        }

        void ApplyDrops(Obstacle o = null, bool wasOh = false)
        {
            if (o == null) { o = lastFailed; wasOh = lastFailWasOh; }
            level -= pendingDrops;
            pendingDrops = 0;
            OnFail?.Invoke(o, wasOh);
            if (level <= 0)
            {
                level = 0;
                Die(DeathCause.Window);
                return;
            }
            CheckOverheat();
        }

        void Die(DeathCause c)
        {
            if (!alive) return;
            alive = false;
            cause = c;
            phaseT = 0;
            if (overheated) { overheated = false; OnOverheat?.Invoke(false); }
            if (c == DeathCause.Ceiling)
            {
                phase = DeathPhase.Hit;
                vy = 0;
            }
            else
            {
                phase = DeathPhase.Descend;
                deathCeilFrom = B.playerHeight + JumpMath.Window(1);
                deathCeilY = deathCeilFrom;
            }
            OnDeath?.Invoke(c);
        }

        void StepDeath(float dt)
        {
            phaseT += dt;
            switch (phase)
            {
                case DeathPhase.Finish:
                    if (phaseT >= B.finishPause)
                    {
                        phase = DeathPhase.FinishDone;
                        OnDeathFinished?.Invoke();
                    }
                    break;
                case DeathPhase.Hit:
                    deathCeilY = CeilY;
                    if (phaseT >= B.deathHitFreeze) { phase = DeathPhase.Fall; phaseT = 0; }
                    break;
                case DeathPhase.Fall:
                    deathCeilY = CeilY;
                    vy -= JumpMath.GDown * dt;
                    py += vy * dt;
                    if (py <= 0)
                    {
                        py = 0; vy = 0; grounded = true;
                        phase = DeathPhase.Descend;
                        phaseT = 0;
                        deathCeilFrom = CeilY;
                    }
                    break;
                case DeathPhase.Descend:
                    float k = Mathf.Clamp01(phaseT / B.deathDescendTime);
                    k = k * k * (3f - 2f * k);
                    deathCeilY = Mathf.Lerp(deathCeilFrom, B.playerHeight + 0.05f, k);
                    if (phaseT >= B.deathDescendTime)
                    {
                        phase = DeathPhase.Done;
                        OnDeathFinished?.Invoke();
                    }
                    break;
            }
        }
    }
}
