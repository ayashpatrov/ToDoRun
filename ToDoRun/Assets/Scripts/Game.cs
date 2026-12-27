using UnityEngine;

namespace ToDoRun
{
    /// <summary>
    /// Точка входа. Создаётся автоматически после загрузки сцены, строит мир, звук и UI,
    /// управляет состояниями: меню, забег, пауза, диалог, отсчёт, смерть, эпитафия.
    /// </summary>
    public class Game : MonoBehaviour
    {
        public static Game I { get; private set; }

        enum State { Menu, Playing, Paused, Dialog, Countdown, Dying, Epitaph }

        public RunSim Sim { get; private set; }
        public World World { get; private set; }
        public UIRoot UI { get; private set; }
        AudioManager audioMgr;
        GameBalance B => Balance.B;

        State state;
        float acc;
        const float FixedDt = 1f / 120f;
        float countdownT;
        float lineCooldown;
        float beepT;
        bool runFinalized;
        int track = 1;
        DebugBot bot;
        float recordX = -1;
        bool recordPassed;
        int recordScore;

        public static bool ExitSupported =>
            Application.platform != RuntimePlatform.WebGLPlayer &&
            Application.platform != RuntimePlatform.IPhonePlayer;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (I != null) return;
            var go = new GameObject("Game");
            DontDestroyOnLoad(go);
            go.AddComponent<Game>();
        }

        void Awake()
        {
            I = this;
            Application.targetFrameRate = 60;
            QualitySettings.vSyncCount = 0;
            Input.simulateMouseWithTouches = false;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;

            bot = DebugBot.FromArgs();
            if (bot.enabled) { Save.KeySuffix = "_bot"; Application.runInBackground = true; }
            string saveKey = Arg("-savekey");               // отдельное сохранение для тестов
            if (saveKey != null) Save.KeySuffix = "_" + saveKey;
            Save.Load();
            bot = DebugBot.FromArgs();
            string argLang = Arg("-lang");
            Loc.Init(argLang ?? Save.D.lang);
            Lines.Load(Loc.Lang);
            Haptics.Enabled = Save.D.vibration;

            Sim = new RunSim();
            audioMgr = gameObject.AddComponent<AudioManager>();
            audioMgr.MusicOn = Save.D.music;
            audioMgr.SfxOn = Save.D.sfx;

            World = new GameObject("World").AddComponent<World>();
            World.transform.SetParent(transform, false);
            World.Init(Sim);

            UIKit.OnClick = () => audioMgr.Play("click", 0.6f);
            UI = gameObject.AddComponent<UIRoot>();
            UI.Init(this);

            HookEvents();
            Achievements.Init(Sim);
            Achievements.OnUnlocked += def =>
            {
                audioMgr.Play("raise", 0.6f);
                UI.AchievementToast(def);
                if (bot.enabled) Debug.Log($"[ACH] {def.id} at t={Sim.time:F1} score={Sim.score}");
            };
            Achievements.CheckWallet();
            Daily.Init(Sim);
            Daily.OnCompleted += () =>
            {
                audioMgr.Play("raise", 0.7f);
                UI.DailyCompleted();
                Achievements.CheckWallet();
                if (bot.enabled) Debug.Log($"[DAILY] done at t={Sim.time:F1} tasks={Sim.tasksDone} coins={Save.D.coins}");
            };
            Daily.Refresh();
            Notifications.Reschedule();
            ToMenu();
            if (bot.enabled) NewGame();
            DebugScreen(Arg("-debugscreen"));
        }

        void HookEvents()
        {
            Sim.OnJump += () => audioMgr.Play("jump", 0.7f, 0.9f + Sim.Dopamine * 0.4f);
            Sim.OnAirJump += quick => audioMgr.Play("jump", 0.7f, (quick ? 1.25f : 1.45f) + Sim.Dopamine * 0.4f);
            Sim.OnSuccess += (o, gain) =>
            {
                audioMgr.Play("tick", 0.5f);
                if (Save.D.closedHints < 3)
                {
                    Save.D.closedHints++;
                    UI.ClosedPop(Loc.F("t_closed", o.len), 1.4f);
                }
                else UI.ClosedPop($"+{o.len} SP", 0.7f);
                if (o.type == ObType.Hanging) TryLine("hanging_pass");
                else if (o.type == ObType.Challenge)
                {
                    audioMgr.Play("coin", 0.6f, 1.4f);
                    TryLine("challenge_pass", true);
                }
                else if (o.type == ObType.Retract && o.ranOver) TryLine("retract_pass");
                else
                {
                    float r = (float)o.len / JumpMath.Cap(Sim.v, o.epic);
                    if (!o.epic && r <= B.gainR0 + 1e-3f) TryLine("task_boring");
                    else if (gain >= B.gainMax * 0.99f) TryLine("task_hard");
                    else if (o.epic) TryLine("epic");
                }
                if (Sim.tasksDone == 10) Tutorial("t_land");
            };
            Sim.OnFailHit += o =>
            {
                audioMgr.Play("fail", 0.8f);
                if (o.type == ObType.Challenge) TryLine("challenge_fail", true);
                if (bot.enabled && bot.sigma <= 0f)   // безошибочный бот ошибся — возможно, место непроходимо
                {
                    var prev = Sim.obstacles.FindLast(q => q.x < o.x);
                    var who = Sim.people.Find(q => Mathf.Abs(q.meet - o.x) < 20f);
                    Debug.Log($"[FAIL] {o.type} len={o.len}/{o.lenMax} epic={o.epic} v={Sim.v + B.failSpeedPenalty:F2} capS={JumpMath.CapSingle(Sim.v + B.failSpeedPenalty)} dx={Sim.px - o.x:F2} py={Sim.py:F2} airT={Sim.airT:F2} air2={Sim.airJumped} level={Sim.level} n={Sim.tasksDone} prev={prev?.type} {prev?.len} epic={prev?.epic} prevEnd={(prev != null ? prev.End - o.x : 0):F1} person={(who != null ? who.meet - o.x : 0):F1}");
                }
                Haptics.Vibrate(B.failVibrateMs);
            };
            Sim.OnChallengeSkipped += o => TryLine("challenge_skip", true);
            Sim.OnShrinkDone += () =>
            {
                audioMgr.Play("grind", 0.35f);
                TryLine("task_shrink");
            };
            Sim.OnFail += (o, wasOh) =>
            {
                audioMgr.Play("grind", 0.6f);
                if (!Sim.alive) return;
                Tutorial("t_land");
                Tutorial("t_ceiling");
                if (Save.D.coins >= Sim.RaisePrice) Tutorial("t_raise");
                if (wasOh && !Sim.overheated) TryLine("overheat_fail");
                else if (Sim.level == 2) TryLine("low_window");
                else TryLine("fail");
                UpdateMusicLayers();
            };
            Sim.OnCoinTaken += c =>
            {
                audioMgr.Play("coin", 0.7f);
                Save.D.coins++;
                Save.D.coinsEarned++;
            };
            Sim.OnOverheat += on =>
            {
                if (!on) return;
                beepT = 0;
                TryLine("overheat", true);
                Tutorial("t_overheat");
            };
            Sim.OnMaxDopamine += () => TryLine("max_dopamine", true);
            Sim.OnRaise += () =>
            {
                audioMgr.Play("raise", 0.8f);
                TryLine("ceiling_raise", true);
                UpdateMusicLayers();
            };
            Sim.OnPersonHit += p =>
            {
                Save.D.personHit = true;
                bool dept = p.kind == PersonKind.Dept;
                audioMgr.Play("fail", 0.8f, dept ? 0.6f : 0.8f);
                if (dept) audioMgr.Play("boom", 0.6f);
                Haptics.Vibrate(B.failVibrateMs);
                TryLine("hit_" + p.kind.ToString().ToLowerInvariant(), true);
            };
            Sim.OnPersonPassed += p =>
            {
                Save.D.personHit = false;
                TryLine("person_pass");
            };
            Sim.OnStreak += reward =>
            {
                audioMgr.Play("coin", 0.9f, 1.2f);
                Save.D.coins += reward;
                Save.D.coinsEarned += reward;
                var line = Lines.Get("bonus") ?? "+{0} ⦿";
                UI.FloatLine(line.Replace("{0}", reward.ToString()), new Vector3(Sim.px, Sim.py + 1.6f, 0), UIKit.Gold);
                lineCooldown = B.lineCooldown;
            };
            Sim.OnFinish += () =>
            {
                state = State.Dying;
                audioMgr.Play("raise", 1f);
                audioMgr.StopMusic();
            };
            Sim.OnDeath += cause =>
            {
                state = State.Dying;
                if (cause == DeathCause.Ceiling)
                {
                    audioMgr.Play("boom", 1f);
                    Haptics.Vibrate(B.deathVibrateMs);
                }
                else audioMgr.Play("grind", 0.9f, 0.8f);
                audioMgr.StopMusic();
            };
            Sim.OnDeathFinished += () =>
            {
                if (bot.enabled)
                {
                    bool more = bot.OnRunEnded(Sim);
                    if (Sim.score > Save.D.bestScore) Save.D.bestScore = Sim.score;
                    FinalizeRun();
                    if (more) NewGame(); else ToMenu();
                    return;
                }
                if (Sim.cause == DeathCause.Finish) { ShowFinal(); return; }
                audioMgr.Play("gameover", 0.8f);
                ShowEpitaph();
            };
        }

        // ---------------- состояния ----------------

        public void ToMenu()
        {
            FinalizeRun();
            Sim.SetIdle();
            recordX = -1;
            World.SetRecordMarker(-1f, false);
            UI.SetRecordMarker(-1f, 0);
            World.SetSkin(Save.D.skin);
            state = State.Menu;
            UI.SetMenuWallet(Save.D.coins);
            UI.RefreshDaily();
            UI.Show(UIScreen.Menu);
            audioMgr.PlayTrack(1, 1);
        }

        public void NewGame()
        {
            FinalizeRun();
            World.SetSkin(Save.D.skin);
            Sim.StartRun(Random.Range(int.MinValue, int.MaxValue));
            runFinalized = false;
            Achievements.RunStarted();
            Daily.RunStarted();
            // надгробие там, где закончился забег с лучшим KPI
            // надгробие рекорда ставится по ходу забега (UpdateRecordMarker)
            recordScore = Save.D.bestScore;
            recordX = -1f;
            recordPassed = false;
            World.SetRecordMarker(-1f, false);
            UI.SetRecordMarker(-1f, recordScore);
            lineCooldown = 0;
            state = State.Playing;
            UI.Show(UIScreen.Hud);
            track = Random.value < 0.5f ? 1 : 2;
            audioMgr.PlayTrack(track, 1);
            Tutorial("t_jump");
        }

        public void Sfx(string name, float volume = 1f, float pitch = 1f) => audioMgr.Play(name, volume, pitch);

        public void OpenScreen(UIScreen s)
        {
            if (state != State.Menu) return;
            UI.Show(s);
        }

        public void Back()
        {
            if (state == State.Menu)
            {
                if (UI.Current == UIScreen.Credits) { UI.Show(UIScreen.Options); return; }
                UI.SetMenuWallet(Save.D.coins);
                UI.RefreshDaily();
                UI.Show(UIScreen.Menu);
            }
        }

        public void Pause()
        {
            if (state != State.Playing && state != State.Countdown) return;
            state = State.Paused;
            UI.Show(UIScreen.Pause);
        }

        public void Resume()
        {
            if (state != State.Paused) return;
            StartCountdown();
        }

        public void QuitToMenu()
        {
            ToMenu();
        }

        void StartCountdown()
        {
            state = State.Countdown;
            countdownT = B.countdownStep * 3f;
            UI.Show(UIScreen.Countdown);
            UI.SetCountdown("3");
        }

        public void ConfirmRaise()
        {
            if (state != State.Dialog) return;
            int price = Sim.RaisePrice;
            if (Save.D.coins >= price && Sim.level < B.ceilingLevels)
            {
                Save.D.coins -= price;
                Save.D.spentCeiling += price;
                Sim.Raise();
                Save.Write();
            }
            StartCountdown();
        }

        public void CancelRaise()
        {
            if (state != State.Dialog) return;
            StartCountdown();
        }

        public void BotRaise()
        {
            int price = Sim.RaisePrice;
            Save.D.coins -= price;
            Save.D.spentCeiling += price;
            Sim.Raise();
        }

        public void Exit()
        {
            Save.Write();
            Application.Quit();
        }

        // ---------------- опции и магазин ----------------

        public void ToggleMusic()
        {
            Save.D.music = !Save.D.music;
            audioMgr.MusicOn = Save.D.music;
            Save.Write();
            UI.RefreshOptions();
        }

        public void ToggleSfx()
        {
            Save.D.sfx = !Save.D.sfx;
            audioMgr.SfxOn = Save.D.sfx;
            Save.Write();
            UI.RefreshOptions();
        }

        public void ToggleVibration()
        {
            Save.D.vibration = !Save.D.vibration;
            Haptics.Enabled = Save.D.vibration;
            if (Save.D.vibration) Haptics.Vibrate(60);
            Save.Write();
            UI.RefreshOptions();
        }

        public void CycleLanguage()
        {
            string next = Loc.NextLang();
            Loc.SetLang(next);
            Lines.Load(next);
            Save.D.lang = next;
            Save.Write();
            UI.Rebuild();
        }

        public void ShopAction(SkinDef sk)
        {
            var d = Save.D;
            if (d.skin == sk.id) return;
            if (!d.ownedSkins.Contains(sk.id))
            {
                if (d.coins < sk.price) return;
                d.coins -= sk.price;
                d.spentSkins += sk.price;
                d.ownedSkins.Add(sk.id);
                Achievements.SkinBought(sk.id);
                audioMgr.Play("raise", 0.6f);
                var line = Lines.Get("skin_buy");
                if (line != null) UI.Toast(line);
            }
            d.skin = sk.id;
            World.SetSkin(sk.id);
            Save.Write();
        }

        // ---------------- цикл ----------------

        void Update()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            HandleInput();

            if (state == State.Playing || state == State.Dying || state == State.Menu || state == State.Epitaph)
            {
                acc += dt * bot.simSpeed;
                int guard = 0;
                while (acc >= FixedDt && guard++ < 120 * bot.simSpeed)
                {
                    bot.Think(Sim, this);
                    float x0 = Sim.px;
                    Sim.Step(FixedDt);
                    // край экрана едет вместе с персонажем и внутри кадра: на ускорении бота трасса не отстаёт
                    Sim.viewLeft += Sim.px - x0;
                    Sim.viewRight += Sim.px - x0;
                    acc -= FixedDt;
                }
            }
            else acc = 0;

            if (state == State.Playing && Sim.alive) { UpdateRecordMarker(); Achievements.Tick(); }

            if (state == State.Countdown)
            {
                countdownT -= dt;
                int n = Mathf.CeilToInt(countdownT / B.countdownStep);
                UI.SetCountdown(n.ToString());
                if (countdownT <= 0)
                {
                    state = State.Playing;
                    UI.Show(UIScreen.Hud);
                }
            }

            if (state == State.Playing)
            {
                if (lineCooldown > 0) lineCooldown -= dt;
                if (Sim.overheated)
                {
                    beepT -= dt;
                    if (beepT <= 0)
                    {
                        audioMgr.Play("beep", 0.35f);
                        beepT = B.overheatBeepInterval;
                    }
                }
                AnnounceObstacles();
                AnnouncePeople();
            }

            World.Tick(dt);
            UI.Tick(dt);
        }

        void HandleInput()
        {
            bool back = Input.GetKeyDown(KeyCode.Escape);
            switch (state)
            {
                case State.Playing:
                    if (back) { Pause(); return; }
                    if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W))
                        Sim.PressJump();
                    if (Input.touchCount > 0)
                    {
                        for (int i = 0; i < Input.touchCount; i++)
                        {
                            var t = Input.GetTouch(i);
                            if (t.phase == TouchPhase.Began) Pointer(t.position, t.fingerId);
                        }
                    }
                    else if (Input.GetMouseButtonDown(0)) Pointer(Input.mousePosition, -1);
                    break;
                case State.Paused:
                    if (back) Resume();
                    break;
                case State.Dialog:
                    if (back) CancelRaise();
                    break;
                case State.Menu:
                    if (back)
                    {
                        if (UI.Current != UIScreen.Menu) Back();
                        else if (ExitSupported && Application.platform == RuntimePlatform.Android) Exit();
                    }
                    break;
                case State.Epitaph:
                    if (back) ToMenu();
                    else if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return)) NewGame();
                    break;
            }
        }

        void Pointer(Vector2 pos, int id)
        {
            if (UI.PointerOverUI(id)) return;
            if (Sim.CanRaise(Save.D.coins) && World.IsOnWall(pos))
            {
                state = State.Dialog;
                UI.Show(UIScreen.Dialog);
                return;
            }
            Sim.PressJump();
        }

        void AnnounceObstacles()
        {
            foreach (var o in Sim.obstacles)
            {
                if (o.announced || o.x > Sim.viewRight - 2f) continue;
                o.announced = true;
                if (o.epic && o.type == ObType.Normal) Tutorial("t_epic", true);
                if (o.type == ObType.Hanging) Tutorial("t_hanging", true);
                else if (o.type == ObType.Challenge) Tutorial("t_challenge", true);
                else if (o.type == ObType.Retract) Tutorial("t_retract", true);
            }
        }

        void AnnouncePeople()
        {
            foreach (var p in Sim.people)
            {
                if (p.announced || p.X(Sim.px) > Sim.viewRight - 1f) continue;
                p.announced = true;
                // в первый раз и каждый раз, когда предыдущий человек поймал игрока
                string key = p.kind == PersonKind.Dept ? "t_dept" : "t_people";
                bool first = !Save.D.tutorials.Contains(key);
                if (first) Save.D.tutorials.Add(key);
                if (first || Save.D.personHit) UI.ToastNow(Loc.T(key));
            }
        }

        void UpdateMusicLayers()
        {
            int lv = Sim.level;
            int layers = lv >= 6 ? 1 : lv >= 3 ? 2 : 3;
            audioMgr.SetLayers(layers);
        }

        void OnApplicationPause(bool paused)
        {
            if (paused)
            {
                if (state == State.Playing || state == State.Countdown) Pause();
                Save.Write();
                Notifications.Reschedule();
            }
            else
            {
                Daily.Refresh();               // вернулись на следующий день — новая планёрка
                if (state == State.Menu) UI.RefreshDaily();
            }
        }

        void OnApplicationFocus(bool focus)
        {
            if (!focus && !bot.enabled && (state == State.Playing || state == State.Countdown)) Pause();
        }

        void OnApplicationQuit()
        {
            FinalizeRun();
            Save.Write();
        }

        // ---------------- обучение и реплики ----------------

        /// <summary>now — подсказка про то, что уже на экране: в очереди она опоздает.</summary>
        void Tutorial(string key, bool now = false)
        {
            if (Save.D.tutorials.Contains(key)) return;
            Save.D.tutorials.Add(key);
            if (now) UI.ToastNow(Loc.T(key));
            else UI.Toast(Loc.T(key));
        }

        void TryLine(string key, bool important = false)
        {
            if (lineCooldown > 0 && !important) return;
            if (Random.value > Lines.ChanceOf(key)) return;
            var line = Lines.Get(key);
            if (line == null) return;
            UI.FloatLine(line, new Vector3(Sim.px, Sim.py + 1.6f, 0));
            lineCooldown = B.lineCooldown;
        }

        // ---------------- конец забега ----------------

        void FinalizeRun()
        {
            if (runFinalized || Sim.idle) { runFinalized = true; return; }
            runFinalized = true;
            var d = Save.D;
            d.games++;
            d.bestScore = Mathf.Max(d.bestScore, Sim.score);
            d.totalScore += Sim.score;
            d.tasksDone += Sim.tasksDone;
            d.tasksFailed += Sim.tasksFailed;
            d.longestRun = Mathf.Max(d.longestRun, Sim.time);
            Ads.Service.OnRunFinished(d.games);
            Achievements.RunFinished(Sim.score);
            Save.Write();
        }

        void ShowFinal()
        {
            bool record = Sim.score > Save.D.bestScore;
            FinalizeRun();
            state = State.Epitaph;
            UI.ShowFinal(Loc.F("epi_closed", Sim.score) + (record ? "\n" + Loc.T("epi_record") : ""),
                Loc.F("epi_earned", Sim.coinsRun + (Daily.CompletedThisRun ? Daily.Reward : 0)));
        }

        void ShowEpitaph()
        {
            var d = Save.D;
            int prevBest = d.bestScore;
            bool record = Sim.score > d.bestScore;
            if (record) d.bestScore = Sim.score;
            FinalizeRun();
            state = State.Epitaph;

            bool ceiling = Sim.cause == DeathCause.Ceiling;
            string quote = Lines.Get(ceiling ? "epitaph_ceiling" : "epitaph_window");
            if (quote == null) quote = Loc.T(ceiling ? "epi_title_ceiling" : "epi_title_window");
            UI.ShowEpitaph(new EpitaphInfo
            {
                title = Loc.T(ceiling ? "epi_title_ceiling" : "epi_title_window"),
                score = Sim.score,
                record = record,
                best = Loc.F("epi_best", prevBest),
                tasks = Sim.tasksDone,
                fails = Sim.tasksFailed,
                maxTask = Sim.maxTask,
                peak = Mathf.RoundToInt(Sim.DopamineOf(Sim.peakV) * 100f),
                quote = quote,
                coins = Loc.F("epi_earned", Sim.coinsRun + (Daily.CompletedThisRun ? Daily.Reward : 0)),
            });
            Notifications.AskPermissionIfNeeded();
        }

        /// <summary>
        /// Надгробие прошлого рекорда стоит за той задачей, после которой рекорд будет побит,
        /// если взять все задачи до неё. Провал отодвигает его дальше: рекорд «убегает».
        /// </summary>
        void UpdateRecordMarker()
        {
            if (recordScore <= 0 || recordPassed) return;
            float hw = B.playerWidth * 0.5f;
            if (recordX >= 0 && Sim.px - hw > recordX && Sim.score > recordScore)
            {
                recordPassed = true;
                if (bot.enabled) Debug.Log($"[REC] passed: score={Sim.score} record={recordScore} px={Sim.px:F1}");
                audioMgr.Play("tick", 0.7f);
                TryLine("pass_record", true);
                return;
            }
            int cum = Sim.score;
            float target = -1f;
            if (cum > recordScore)
            {
                if (recordX >= 0) return;                  // рекорд побит, надгробие впереди — просто добегаем
                target = Sim.px + 2f;                      // побит, а надгробия ещё не было — ставим перед носом
            }
            else
            {
                foreach (var o in Sim.obstacles)
                {
                    if (o.state != ObState.Pending || o.type == ObType.Challenge) continue;
                    cum += Mathf.Max(o.len, o.lenMax);
                    if (cum > recordScore) { target = o.x + Mathf.Max(o.len, o.lenMax) + 0.7f; break; }
                }
            }
            if (target < 0) return;                        // задачи до рекорда ещё не сгенерированы
            if (recordX < 0 || target > recordX + 0.01f)
            {
                bool visible = recordX >= 0 && recordX < World.ViewRight + 1f;
                recordX = target;
                World.SetRecordMarker(recordX, visible);
                UI.SetRecordMarker(recordX, recordScore);
            }
        }

        static string Arg(string name)
        {
            var a = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < a.Length - 1; i++) if (a[i] == name) return a[i + 1];
            return null;
        }

        /// <summary>Отладка: сразу показать экран (-debugscreen shop|stats|options|epitaph|dialog).</summary>
        void DebugScreen(string s)
        {
            if (string.IsNullOrEmpty(s)) return;
            switch (s)
            {
                case "shop": OpenScreen(UIScreen.Shop); break;
                case "stats": OpenScreen(UIScreen.Stats); break;
                case "options": OpenScreen(UIScreen.Options); break;
                case "credits": OpenScreen(UIScreen.Credits); break;
                case "achievements": OpenScreen(UIScreen.Achievements); break;
                case "achbottom": OpenScreen(UIScreen.Achievements); UI.DebugScrollAchievements(0f); break;
                case "achmid": OpenScreen(UIScreen.Achievements); UI.DebugScrollAchievements(0.42f); break;
                case "achtoast": UI.AchievementToast(Achievements.All[1]); break;
                case "daily": Save.D.dailyTasks = 12; UI.RefreshDaily(); break;
                case "dailydone": Save.D.dailyTasks = 50; Save.D.dailyDone = true; UI.RefreshDaily(); break;
                case "dailyhud": NewGame(); Save.D.dailyTasks = Daily.Target - 1; break;
                case "dailyepi": Save.D.dailyTasks = 38; DebugScreen("epitaph"); break;
                case "dailyepidone": NewGame(); Save.D.dailyTasks = Daily.Target - 1; Daily.DebugTask(); DebugScreen("epitaph"); break;
                case "achepi": DebugScreen("epitaph"); UI.AchievementToast(Achievements.All[1]); break;
                case "tomb": // надгробие рекорда чуть впереди (сохранение не трогаем)
                    NewGame();
                    recordScore = 6;
                    UI.SetRecordMarker(-1f, recordScore);
                    break;
                case "epitaph":
                    Sim.StartRun(1);
                    Sim.score = 512; Sim.tasksDone = 143; Sim.tasksFailed = 8; Sim.maxTask = 7;
                    Sim.time = 192f; Sim.peakV = Sim.vMax * 0.9f; Sim.coinsRun = 11;
                    Sim.cause = DeathCause.Ceiling;
                    Sim.alive = false; Sim.phase = DeathPhase.Done;
                    runFinalized = true;
                    ShowEpitaph();
                    break;
                case "people": B.unlockPeople = 0; B.unlockDept = 0; B.peopleMinTasks = 1; B.peopleChance = 1f; NewGame(); break;
                case "epic": B.unlockEpic = 0; B.epicChance = 1f; NewGame(); Sim.v = Sim.vMax * 0.95f; break;
                case "pause": NewGame(); Pause(); break;
                case "dept": // Департамент на высоком дофамине, без прыжка — столкновение
                    B.firstObstacleDistance = 40f; NewGame(); Sim.v = Sim.vMax * 0.95f;
                    Sim.AddPerson(new Person { kind = PersonKind.Dept, meet = 30f });
                    break;
                case "grow": B.unlockGrowing = 0; B.weightNormal = 0; NewGame(); Sim.v = Sim.vMax * 0.9f; break;
                case "final": B.finishTime = 1.5f; NewGame(); break;
                case "dialog":
                    NewGame();
                    state = State.Dialog;
                    UI.Show(UIScreen.Dialog);
                    break;
            }
        }

        public static string FormatTime(float t)
        {
            int s = Mathf.FloorToInt(t);
            return $"{s / 60}:{s % 60:00}";
        }
    }
}
