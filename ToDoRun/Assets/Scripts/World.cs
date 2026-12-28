using System.Collections.Generic;
using UnityEngine;

namespace ToDoRun
{
    /// <summary>Отрисовка мира по состоянию RunSim (спека, разделы 4 и 10).</summary>
    public class World : MonoBehaviour
    {
        public const float ScreenHeightPx = 180f;   // общая пиксельная сетка мира и интерфейса
        public const float PPU = 16f;
        public const float FloorDepth = 1.75f; // клеток пола под нулём

        // порядок отрисовки
        const int OrdBg1 = -100, OrdBg2 = -90, OrdChain = -20, OrdBlock = 0, OrdChk = 1, OrdCoin = 5,
            OrdPlayer = 10, OrdFx = 15, OrdFloor = 20, OrdWall = 30, OrdEdge = 31, OrdVignette = 40;

        public Camera cam;
        RunSim sim;
        GameBalance B => Balance.B;

        SpriteRenderer floorTop, floorFill, wall, wallEdge, initLine, bg1, bg2, vignette, player, bang;
        readonly Dictionary<Obstacle, ObView> obViews = new Dictionary<Obstacle, ObView>();
        readonly Dictionary<Coin, SpriteRenderer> coinViews = new Dictionary<Coin, SpriteRenderer>();
        readonly Stack<ObView> obPool = new Stack<ObView>();
        readonly Stack<SpriteRenderer> coinPool = new Stack<SpriteRenderer>();
        readonly Dictionary<Person, SpriteRenderer> personViews = new Dictionary<Person, SpriteRenderer>();
        readonly Stack<SpriteRenderer> personPool = new Stack<SpriteRenderer>();
        Fx fx;
        Beach beach;
        readonly SpriteRenderer[] outline = new SpriteRenderer[4];   // тёмный контур персонажа на фоне светлого неба
        static readonly Vector3[] OutlineDirs = { Vector3.left / PPU, Vector3.right / PPU, Vector3.up / PPU, Vector3.down / PPU };
        SkinDef skin;

        float ceilVisual, ceilFrom, ceilTo, ceilT = 1f;
        int lastLevel;
        float animT;
        Sprite[] coinFrames;
        Sprite chkEmpty, chkOk, chkFail, chkGrey;

        public float ViewW => cam.orthographicSize * 2f * cam.aspect;
        public float ViewH => cam.orthographicSize * 2f;
        public float CamX => cam.transform.position.x;
        public float ViewLeft => CamX - ViewW * 0.5f;
        public float ViewRight => CamX + ViewW * 0.5f;
        public float CeilVisual => ceilVisual;

        class ObView
        {
            public GameObject go;
            public SpriteRenderer body, chk, chainL, chainR, arrow;
            public float flash;
            public float chkFall;
            public bool collapsed;
        }

        public void Init(RunSim s)
        {
            sim = s;
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = ScreenHeightPx / PPU * 0.5f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cam.nearClipPlane = -50; cam.farClipPlane = 50;
            camGo.AddComponent<AudioListener>();

            Shader.SetGlobalFloat("_ToDoSat", 1f);
            Shader.SetGlobalColor("_ToDoLowTint", new Color(0.78f, 0.70f, 0.62f, 1f));

            bg1 = MakeSR("bg1", "tile_bg1", OrdBg1, true, SpriteDrawMode.Tiled);
            bg2 = MakeSR("bg2", "tile_bg2", OrdBg2, true, SpriteDrawMode.Tiled);
            beach = new Beach(MakeSR, OrdBg2 + 1);
            floorTop = MakeSR("floorTop", "tile_floor_top", OrdFloor, true, SpriteDrawMode.Tiled);
            floorFill = MakeSR("floorFill", "tile_floor_fill", OrdFloor, true, SpriteDrawMode.Tiled);
            wall = MakeSR("wall", "tile_wall", OrdWall, false, SpriteDrawMode.Tiled);
            wallEdge = MakeSR("wallEdge", "tile_wall_edge", OrdEdge, false, SpriteDrawMode.Tiled);
            initLine = MakeSR("initLine", "fx_px", OrdEdge, false, SpriteDrawMode.Simple);
            initLine.color = new Color(0.13f, 0.13f, 0.16f, 1f);
            vignette = MakeSR("vignette", "vignette", OrdVignette, false, SpriteDrawMode.Simple);
            vignette.transform.SetParent(cam.transform, false);
            player = MakeSR("player", "char_office_run0", OrdPlayer, true, SpriteDrawMode.Simple);
            for (int i = 0; i < outline.Length; i++) outline[i] = MakeSR("outline", "char_office_run0", OrdPlayer - 1, true, SpriteDrawMode.Simple);
            bang = MakeSR("bang", "fx_bang", OrdPlayer + 1, false, SpriteDrawMode.Simple);

            coinFrames = new[] { Art.Sprite("coin_0"), Art.Sprite("coin_1"), Art.Sprite("coin_2"), Art.Sprite("coin_3") };
            chkEmpty = Art.Sprite("chk_empty"); chkOk = Art.Sprite("chk_ok");
            chkFail = Art.Sprite("chk_fail"); chkGrey = Art.Sprite("chk_grey");

            fx = new GameObject("Fx").AddComponent<Fx>();
            fx.Init(OrdFx);

            sim.OnObstacleAdded += AddOb;
            sim.OnObstacleRemoved += RemoveOb;
            sim.OnCoinAdded += AddCoin;
            sim.OnCoinRemoved += RemoveCoin;
            sim.OnPersonAdded += p =>
            {
                var sr = personPool.Count > 0 ? personPool.Pop() : MakeSR("Person", "char_npc_manager_0", OrdPlayer - 1, true, SpriteDrawMode.Simple);
                sr.gameObject.SetActive(true);
                personViews[p] = sr;
            };
            sim.OnPersonRemoved += p =>
            {
                if (!personViews.TryGetValue(p, out var sr)) return;
                personViews.Remove(p);
                sr.gameObject.SetActive(false);
                personPool.Push(sr);
            };
            sim.OnPersonHit += p =>   // дофамин вылетает розовыми брызгами
                fx.Burst(new Vector2(sim.px, sim.py + 0.6f), new Color(1f, 0.35f, 0.75f), p.kind == PersonKind.Dept ? 40 : 16, 5f, true);
            sim.OnCoinTaken += c =>
            {
                fx.Burst(new Vector2(c.x, c.y), new Color(1f, 0.85f, 0.25f), 10, 4f, true);
                if (coinViews.TryGetValue(c, out var sr)) sr.enabled = false;
            };
            sim.OnSuccess += (o, g) =>
            {
                if (obViews.TryGetValue(o, out var v)) v.flash = 0.15f;
                if (o.type == ObType.Challenge) fx.Burst(new Vector2(sim.px, sim.py + 0.5f), new Color(1f, 0.85f, 0.25f), 24, 5f, true);
            };
            sim.OnFailHit += o => Collapse(o, true);
            sim.OnShrink += (o, oldLen) =>
            {
                // отрезанная часть задачи рассыпается серой пылью
                float y0 = o.type == ObType.Retract ? o.height - 1f : 0f;
                for (int i = o.lenMax; i < oldLen; i++)
                    fx.Burst(new Vector2(o.x + i + 0.5f, y0 + 0.5f), new Color(0.55f, 0.55f, 0.58f), 10, 3f, true);
            };
            sim.OnGrey += o => { if (o.touched) Collapse(o, false); };
            sim.OnRaise += () => DustLine(true);
            sim.OnAirJump += quick => fx.Burst(new Vector2(sim.px, sim.py), new Color(0.85f, 0.85f, 0.95f), 8, 2.5f, true);

            SetSkin(Save.D.skin);
            lastLevel = sim.level;
            ceilVisual = ceilFrom = ceilTo = sim.CeilY;
            UpdateCamera();
        }

        public void SetSkin(string id) { skin = Skins.Get(id); }

        static readonly string[] PersonSprites =
            { "char_npc_manager_", "char_npc_product_", "char_npc_business_", "char_npc_director_", "char_npc_dept_" };

        SpriteRenderer recordTomb;

        /// <summary>Надгробие прошлого рекорда на трассе (x &lt; 0 — скрыть). puff — оно «убежало» на глазах: пыль на старом месте.</summary>
        public void SetRecordMarker(float x, bool puff)
        {
            if (recordTomb == null) recordTomb = MakeSR("RecordTomb", "deco_tomb", OrdChain + 5, true, SpriteDrawMode.Simple);
            if (puff && recordTomb.enabled)
                fx.Burst((Vector2)recordTomb.transform.position + new Vector2(0, 0.4f), new Color(0.5f, 0.5f, 0.55f), 10, 2.5f, true);
            recordTomb.enabled = x >= 0;
            if (x >= 0) recordTomb.transform.position = new Vector3(x, 0f, 0f);
        }

        SpriteRenderer MakeSR(string name, string sprite, int order, bool worldMat, SpriteDrawMode mode)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = Art.Sprite(sprite);
            sr.sortingOrder = order;
            sr.drawMode = mode;
            if (worldMat) sr.sharedMaterial = Art.WorldMaterial;
            return sr;
        }

        // ---------- задачи ----------

        void AddOb(Obstacle o)
        {
            var v = obPool.Count > 0 ? obPool.Pop() : CreateObView();
            v.go.SetActive(true);
            v.collapsed = false;
            v.flash = 0; v.chkFall = 0;
            string spr = o.type switch
            {
                ObType.Hanging => "blk_hanging",
                ObType.Challenge => "blk_challenge",
                ObType.Retract => "blk_retract",
                ObType.Growing => "blk_growing",
                _ => o.epic ? "blk_epic" : "blk_normal",
            };
            v.body.sprite = Art.Sprite(spr);
            v.body.enabled = true;
            v.body.color = Color.white;
            v.chk.enabled = true;
            v.chk.color = Color.white;
            v.chk.sprite = chkEmpty;
            bool hang = o.type == ObType.Hanging;
            v.chainL.enabled = v.chainR.enabled = hang;
            v.arrow.enabled = o.type == ObType.Growing;
            obViews[o] = v;
        }

        ObView CreateObView()
        {
            var v = new ObView { go = new GameObject("Task") };
            v.go.transform.SetParent(transform, false);
            v.body = Child(v.go, "body", OrdBlock, SpriteDrawMode.Sliced);
            v.chk = Child(v.go, "chk", OrdChk, SpriteDrawMode.Simple);
            v.chainL = Child(v.go, "chainL", OrdChain, SpriteDrawMode.Tiled);
            v.chainR = Child(v.go, "chainR", OrdChain, SpriteDrawMode.Tiled);
            v.chainL.sprite = v.chainR.sprite = Art.Sprite("tile_chain");
            v.arrow = Child(v.go, "arrow", OrdChk, SpriteDrawMode.Simple);
            v.arrow.sprite = Art.Sprite("fx_grow");
            return v;
        }

        SpriteRenderer Child(GameObject parent, string name, int order, SpriteDrawMode mode)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent.transform, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sortingOrder = order;
            sr.drawMode = mode;
            sr.sharedMaterial = Art.WorldMaterial;
            return sr;
        }

        void RemoveOb(Obstacle o)
        {
            if (!obViews.TryGetValue(o, out var v)) return;
            obViews.Remove(o);
            v.go.SetActive(false);
            obPool.Push(v);
        }

        void Collapse(Obstacle o, bool red)
        {
            if (!obViews.TryGetValue(o, out var v) || v.collapsed) return;
            v.collapsed = true;
            v.body.enabled = false;
            v.chainL.enabled = v.chainR.enabled = false;
            v.arrow.enabled = false;
            float y0 = o.IsAir ? B.hangBottom : 0f;
            float h = o.type == ObType.Retract ? o.height : 1f;
            Color c = o.type switch
            {
                ObType.Hanging => new Color(0.95f, 0.75f, 0.85f),
                ObType.Challenge => new Color(1f, 0.88f, 0.54f),
                ObType.Retract => new Color(0.74f, 0.92f, 0.95f),
                ObType.Growing => new Color(0.97f, 0.84f, 0.66f),
                _ => o.epic ? new Color(0.80f, 0.68f, 0.98f) : new Color(0.93f, 0.90f, 0.84f),
            };
            for (int i = 0; i < o.len; i++)
                fx.Burst(new Vector2(o.x + i + 0.5f, y0 + h * 0.5f), c, 8, 3.5f, true);
            v.chkFall = 0.0001f;
        }

        // ---------- монетки ----------

        void AddCoin(Coin c)
        {
            SpriteRenderer sr;
            if (coinPool.Count > 0) sr = coinPool.Pop();
            else
            {
                var go = new GameObject("Coin");
                go.transform.SetParent(transform, false);
                sr = go.AddComponent<SpriteRenderer>();
                sr.sortingOrder = OrdCoin;
                sr.sharedMaterial = Art.WorldMaterial;
            }
            sr.gameObject.SetActive(true);
            sr.enabled = true;
            sr.transform.position = new Vector3(c.x, c.y, 0);
            coinViews[c] = sr;
        }

        void RemoveCoin(Coin c)
        {
            if (!coinViews.TryGetValue(c, out var sr)) return;
            coinViews.Remove(c);
            sr.gameObject.SetActive(false);
            coinPool.Push(sr);
        }

        // ---------- кадр ----------

        void UpdateCamera()
        {
            float camX = sim.px + ViewW * 0.38f;   // персонаж на 12% ширины: больше видно вперёд
            camX = Mathf.Round(camX * PPU) / PPU;
            float camY = -FloorDepth + cam.orthographicSize;
            cam.transform.position = new Vector3(camX, camY, -10f);
        }

        public void Tick(float dt)
        {
            animT += dt;
            UpdateCamera();
            sim.viewLeft = ViewLeft;
            sim.viewRight = ViewRight;
            float left = ViewLeft, w = ViewW;

            // дофамин -> насыщенность
            float sat = Mathf.Lerp(B.saturationLow, B.saturationHigh, sim.Dopamine);
            Shader.SetGlobalFloat("_ToDoSat", sat);

            // фон с параллаксом
            PlaceParallax(bg1, 0.15f, left, w);
            PlaceParallax(bg2, 0.4f, left, w);

            // пол
            float fx0 = Mathf.Floor(left) - 1f;
            floorTop.transform.position = new Vector3(fx0, -1f, 0);
            floorTop.size = new Vector2(Mathf.Ceil(w) + 3f, 1f);
            floorFill.transform.position = new Vector3(fx0, -FloorDepth - 1f, 0);
            floorFill.size = new Vector2(Mathf.Ceil(w) + 3f, FloorDepth);

            beach.Tick(dt, sim.Dopamine, CamX, left, w);

            UpdateCeiling(dt, left, w);
            UpdatePlayer(dt);
            UpdateObstacles(dt);

            foreach (var kv in personViews)
            {
                float x = kv.Key.X(sim.px);
                int step = JumpMath.Mod(x, 0.8f) < 0.4f ? 0 : 1;      // шаг привязан к пройденному пути
                kv.Value.sprite = Art.Sprite(PersonSprites[(int)kv.Key.kind] + step);
                kv.Value.transform.position = new Vector3(Mathf.Round(x * PPU) / PPU, 0f, 0f);
            }

            int cf = (int)(animT * 8f) % 4;
            foreach (var kv in coinViews) kv.Value.sprite = coinFrames[cf];

            // виньетка
            float lv = Mathf.Clamp01((B.ceilingLevels - Mathf.Max(sim.level, 0)) / (float)(B.ceilingLevels - 1));
            var vs = vignette.sprite;
            vignette.transform.localPosition = new Vector3(0, 0, 10f);
            vignette.transform.localScale = new Vector3(w / (vs.rect.width / PPU), ViewH / (vs.rect.height / PPU), 1f);
            vignette.color = new Color(1, 1, 1, lv * B.vignetteMax);
            vignette.enabled = !sim.idle;
        }

        void PlaceParallax(SpriteRenderer sr, float f, float left, float w)
        {
            float tile = sr.sprite.rect.width / PPU;
            float camX = CamX;
            float x = left - JumpMath.Mod(left - camX * f, tile) - tile;
            float bottom = cam.transform.position.y - cam.orthographicSize;
            sr.transform.position = new Vector3(x, bottom, 0);
            sr.size = new Vector2(Mathf.Ceil((w + 2 * tile) / tile) * tile, Mathf.Ceil(ViewH / tile) * tile + tile);
        }

        void UpdateCeiling(float dt, float left, float w)
        {
            float target;
            if (!sim.alive && !sim.idle && (sim.phase == DeathPhase.Descend || sim.phase == DeathPhase.Done))
            {
                ceilVisual = sim.deathCeilY;
                ceilT = 1f;
                lastLevel = sim.level;
            }
            else
            {
                if (sim.level != lastLevel)
                {
                    bool down = sim.level < lastLevel;
                    lastLevel = sim.level;
                    target = sim.alive ? sim.CeilY : B.playerHeight + JumpMath.Window(1);
                    ceilFrom = ceilVisual;
                    ceilTo = target;
                    ceilT = 0f;
                    if (down) DustLine(false);
                }
                if (ceilT < 1f)
                {
                    ceilT = Mathf.Min(1f, ceilT + dt / B.ceilingAnimTime);
                    float k = 1f - (1f - ceilT) * (1f - ceilT);
                    ceilVisual = Mathf.Lerp(ceilFrom, ceilTo, k);
                }
                else if (sim.alive) ceilVisual = sim.CeilY;
            }

            float init = sim.InitCeilY;
            float h = init - ceilVisual;
            float shake = ceilT < 1f ? Mathf.Sin(animT * 90f) * 0.04f * (1f - ceilT) : 0f;
            float x0 = Mathf.Floor(left / 2f) * 2f - 2f;
            bool show = h > 0.01f;
            wall.enabled = wallEdge.enabled = show;
            if (show)
            {
                wall.transform.position = new Vector3(x0 + shake, ceilVisual, 0);
                wall.size = new Vector2(Mathf.Ceil(w) + 4f, h);
                wallEdge.transform.position = new Vector3(x0 + shake, ceilVisual - 0.25f, 0);
                wallEdge.size = new Vector2(Mathf.Ceil(w) + 4f, 0.25f);
                if (sim.overheated)
                {
                    float p = 0.5f + 0.5f * Mathf.Sin(animT * 12f);
                    wallEdge.color = Color.Lerp(Color.white, new Color(1f, 0.15f, 0.15f), p);
                }
                else wallEdge.color = Color.white;
            }
            initLine.enabled = !sim.idle;
            initLine.transform.position = new Vector3(left - 1f + (w + 2f) * 0.5f, init + 0.5f / PPU, 0);
            initLine.transform.localScale = new Vector3((w + 2f) * PPU, 1f, 1f);
        }

        void DustLine(bool up)
        {
            float left = ViewLeft, w = ViewW;
            for (float x = left; x < left + w; x += 1.5f)
                fx.Burst(new Vector2(x + Random.value, ceilVisual), new Color(0.6f, 0.6f, 0.62f), 2, 1.5f, true);
        }

        public Vector2 WallCenterWorld => new Vector2(CamX, (ceilVisual + sim.InitCeilY) * 0.5f);

        void UpdatePlayer(float dt)
        {
            Sprite s;
            int rf = (int)(animT * Mathf.Max(6f, sim.RunV * 1.8f)) % 4;
            if (sim.idle) s = skin.run[(int)(animT * 8f) % 4];
            else if (!sim.alive)
            {
                if (sim.cause == DeathCause.Ceiling) s = skin.dead;
                else if (sim.cause == DeathCause.Finish) s = skin.run[1];   // наконец-то стоит
                else s = skin.run[(int)(animT * 8f) % 4];
            }
            else if (sim.stumble > 0) s = skin.stumble;
            else if (!sim.grounded) s = sim.vy > 0 ? skin.jump : skin.fall;
            else s = skin.run[rf];
            player.sprite = s;
            player.transform.position = new Vector3(Mathf.Round(sim.px * PPU) / PPU, Mathf.Round(sim.py * PPU) / PPU, 0);
            bool blink = sim.alive && sim.invuln > 0 && ((int)(sim.invuln / 0.08f) % 2 == 0);
            player.color = new Color(1, 1, 1, blink ? 0.25f : 1f);
            float edge = blink ? 0f : Mathf.Clamp01(beach.Shown * 2f);
            for (int i = 0; i < outline.Length; i++)
            {
                outline[i].enabled = edge > 0f;
                outline[i].sprite = s;
                outline[i].transform.position = player.transform.position + OutlineDirs[i];
                outline[i].color = new Color(0.03f, 0.04f, 0.10f, edge);
            }

            bool showBang = sim.alive && sim.overheated && ((int)(animT * 8f) % 2 == 0);
            bang.enabled = showBang;
            bang.transform.position = player.transform.position + new Vector3(0, 1.45f, 0);
        }

        void UpdateObstacles(float dt)
        {
            float init = sim.InitCeilY;
            foreach (var kv in obViews)
            {
                var o = kv.Key;
                var v = kv.Value;
                float yBase = o.IsAir ? B.hangBottom : (o.type == ObType.Retract ? o.height - 1f : 0f);
                v.go.transform.position = Vector3.zero;
                if (!v.collapsed)
                {
                    v.body.transform.position = new Vector3(o.x, yBase, 0);
                    v.body.size = new Vector2(o.len, 1f);
                    if (v.flash > 0)
                    {
                        v.flash -= dt;
                        v.body.color = Color.Lerp(Color.white, new Color(0.7f, 1f, 0.7f), v.flash / 0.15f);
                    }
                    else v.body.color = Color.white;
                }
                if (o.type == ObType.Hanging && !v.collapsed)
                {
                    float top = B.hangTop;
                    v.chainL.transform.position = new Vector3(o.x + 0.25f, top, 0);
                    v.chainR.transform.position = new Vector3(o.x + o.len - 0.5f, top, 0);
                    v.chainL.size = v.chainR.size = new Vector2(0.25f, Mathf.Max(0.01f, init - top));
                }
                if (o.type == ObType.Growing && !v.collapsed)
                {
                    v.arrow.enabled = !o.growLocked && ((int)(animT * 6f) % 2 == 0);
                    v.arrow.transform.position = new Vector3(o.x + o.len + 0.3f, 0.5f, 0);
                }

                v.chk.sprite = o.state switch
                {
                    ObState.Done => chkOk,
                    ObState.Failed => chkFail,
                    ObState.Grey => chkGrey,
                    _ => chkEmpty,
                };
                float cy = yBase + 0.5f;
                if (v.chkFall > 0)
                {
                    v.chkFall += dt;
                    cy += 0.6f * v.chkFall;
                    v.chk.color = new Color(1, 1, 1, Mathf.Clamp01(1f - v.chkFall / 0.8f));
                }
                // чекбокс длинной задачи не прячется за краями экрана: видно и цель, и галочку
                float cx = Mathf.Clamp(Mathf.Clamp(o.x + o.len * 0.5f, ViewLeft + 0.75f, ViewRight - 0.75f), o.x + 0.5f, o.End - 0.5f);
                v.chk.transform.position = new Vector3(Mathf.Round(cx * PPU) / PPU, cy, 0);
            }
        }
    }

    /// <summary>Простейшие пиксельные частицы.</summary>
    public class Fx : MonoBehaviour
    {
        class P
        {
            public SpriteRenderer sr;
            public Vector2 pos, vel;
            public float life, max;
            public bool gravity;
        }

        readonly List<P> live = new List<P>();
        readonly Stack<P> pool = new Stack<P>();
        int order;
        Sprite px;

        public void Init(int sortingOrder)
        {
            order = sortingOrder;
            px = Art.Sprite("fx_px");
        }

        public void Burst(Vector2 at, Color c, int count, float speed, bool gravity)
        {
            for (int i = 0; i < count; i++)
            {
                P p = pool.Count > 0 ? pool.Pop() : New();
                p.sr.gameObject.SetActive(true);
                p.sr.color = c;
                p.pos = at + Random.insideUnitCircle * 0.3f;
                p.vel = Random.insideUnitCircle * speed + Vector2.up * speed * 0.5f;
                p.max = p.life = Random.Range(0.4f, 0.8f);
                p.gravity = gravity;
                float s = Random.value < 0.5f ? 1f : 2f;
                p.sr.transform.localScale = new Vector3(s, s, 1);
                live.Add(p);
            }
        }

        P New()
        {
            var go = new GameObject("p");
            go.transform.SetParent(transform, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = px;
            sr.sortingOrder = order;
            sr.sharedMaterial = Art.WorldMaterial;
            return new P { sr = sr };
        }

        void Update()
        {
            float dt = Time.deltaTime;
            for (int i = live.Count - 1; i >= 0; i--)
            {
                var p = live[i];
                p.life -= dt;
                if (p.life <= 0)
                {
                    p.sr.gameObject.SetActive(false);
                    pool.Push(p);
                    live.RemoveAt(i);
                    continue;
                }
                if (p.gravity) p.vel.y -= 20f * dt;
                p.pos += p.vel * dt;
                if (p.pos.y < 0 && p.gravity) { p.pos.y = 0; p.vel = new Vector2(p.vel.x * 0.5f, -p.vel.y * 0.3f); }
                p.sr.transform.position = new Vector3(Mathf.Round(p.pos.x * 16f) / 16f, Mathf.Round(p.pos.y * 16f) / 16f, 0);
                var col = p.sr.color;
                col.a = Mathf.Clamp01(p.life / p.max * 1.5f);
                p.sr.color = col;
            }
        }
    }
}
