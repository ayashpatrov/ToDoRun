using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ToDoRun
{
    /// <summary>
    /// Помощники интерфейса. Холст — та же пиксельная сетка, что и мир: 1 единица = 1 пиксель мира
    /// (высота 180). Шрифт Unifont нарисован на сетке 16 px, поэтому размеры текста — только 8, 16, 32, 64:
    /// так пиксели букв совпадают с пикселями графики (8 — «полупиксель» для подписей).
    /// </summary>
    public static class UIKit
    {
        public const int F8 = 8, F16 = 16, F32 = 32, F64 = 64;
        public static Font Font;
        public static readonly Color Cream = new Color(0.91f, 0.88f, 0.82f);
        public static readonly Color Dim = new Color(0.62f, 0.58f, 0.68f);
        public static readonly Color Gold = new Color(1f, 0.82f, 0.25f);
        public static readonly Color Red = new Color(1f, 0.3f, 0.3f);
        public static Action OnClick;

        public static RectTransform Rect(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = 5;
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            return rt;
        }

        public static RectTransform Place(this RectTransform rt, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return rt;
        }

        /// <summary>Привязка к верхнему краю родителя: y — отступ сверху (вниз положительный).</summary>
        public static RectTransform Top(this RectTransform rt, float x, float y, float w, float h)
            => rt.Place(new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(x, -y), new Vector2(w, h));

        public static RectTransform Stretch(this RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            return rt;
        }

        public static Image Img(Transform parent, string name, string sprite, Color c, bool sliced = false, bool raycast = false)
        {
            var rt = Rect(parent, name);
            var im = rt.gameObject.AddComponent<Image>();
            if (sprite != null) im.sprite = Art.Sprite(sprite);
            im.color = c;
            im.type = sliced ? Image.Type.Sliced : Image.Type.Simple;
            im.raycastTarget = raycast;
            return im;
        }

        public static Text Txt(Transform parent, string name, string text, int size, TextAnchor align, Color c, bool wrap = true, bool shadow = false)
        {
            var rt = Rect(parent, name);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = Font;
            t.fontSize = size;
            t.alignment = align;
            t.color = c;
            t.text = text;
            t.raycastTarget = false;
            t.supportRichText = false;
            t.horizontalOverflow = wrap ? HorizontalWrapMode.Wrap : HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.lineSpacing = 1f;
            if (shadow && size >= F16) // у мелкого (полупиксельного) текста тень даёт грязь
            {
                var sh = rt.gameObject.AddComponent<Shadow>();
                sh.effectColor = new Color(0, 0, 0, 0.9f);
                float d = size / 16f;
                sh.effectDistance = new Vector2(d, -d);
            }
            return t;
        }

        /// <summary>Если текст не влезает в рамку крупным шрифтом — уменьшить до мелкого (16 → 8).</summary>
        public static void Fit(Text t, int big, int small, float maxLines = 1)
        {
            t.fontSize = big;
            bool tooBig = t.horizontalOverflow == HorizontalWrapMode.Overflow
                ? t.preferredWidth > t.rectTransform.rect.width + 0.5f      // одна строка — по ширине
                : t.preferredHeight > big * maxLines + 0.5f;                 // с переносом — по числу строк
            if (tooBig) t.fontSize = small;
        }

        /// <summary>Пиксельная кнопка: обычная или главная (дофаминовая), при нажатии текст проседает на пиксель.</summary>
        public static Button Btn(Transform parent, string name, string text, Vector2 size, Action click, out Text label, bool primary = false, int font = F16)
        {
            string k = primary ? "ui_button_p" : "ui_button";
            var im = Img(parent, name, k, Color.white, true, true);
            im.rectTransform.sizeDelta = size;
            var b = im.gameObject.AddComponent<Button>();
            b.targetGraphic = im;
            b.transition = Selectable.Transition.SpriteSwap;
            b.spriteState = new SpriteState
            {
                pressedSprite = Art.Sprite(k + "_down"),
                highlightedSprite = Art.Sprite(k + "_hover"),
                selectedSprite = Art.Sprite(k),
                disabledSprite = Art.Sprite("ui_button_off"),
            };
            var nav = b.navigation; nav.mode = Navigation.Mode.None; b.navigation = nav;
            b.onClick.AddListener(() => { OnClick?.Invoke(); click?.Invoke(); });
            label = Txt(im.transform, "label", text, font, TextAnchor.MiddleCenter, Cream, false);
            label.rectTransform.Stretch();
            // в Unifont над буквами 4 px пустоты, под ними 2, а снизу у кнопки ещё тень: поднимаем надпись к центру
            label.rectTransform.offsetMin = new Vector2(2, 2);
            label.rectTransform.offsetMax = new Vector2(-2, 0);
            im.gameObject.AddComponent<PressShift>().label = label.rectTransform;
            return b;
        }

        public static Button Btn(Transform parent, string name, string text, Vector2 size, Action click, bool primary = false)
            => Btn(parent, name, text, size, click, out _, primary);

        public static Image Panel(Transform parent, string name, Vector2 size, string sprite = "ui_panel")
        {
            var im = Img(parent, name, sprite, Color.white, true, true);
            im.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, size);
            return im;
        }

        public static Image Blocker(Transform parent, float alpha)
        {
            var im = Img(parent, "blocker", "ui_white", new Color(0, 0, 0, alpha), false, true);
            im.rectTransform.Stretch();
            return im;
        }

        /// <summary>Плитка статистики: крупное значение и мелкая подпись под ним.</summary>
        public static Text Tile(Transform parent, string name, string caption, Vector2 topPos, float w)
        {
            var rt = Rect(parent, name).Top(topPos.x, topPos.y, w, 26);
            var v = Txt(rt, "value", "", F16, TextAnchor.UpperCenter, Cream, false);
            v.rectTransform.Top(0, 0, w, 16);
            var c = Txt(rt, "caption", caption, F8, TextAnchor.UpperCenter, Dim, true);
            c.rectTransform.Top(0, 17, w, 8);
            return v;
        }
    }

    /// <summary>Нажатая кнопка «утоплена»: текст сдвигается на пиксель вниз.</summary>
    public class PressShift : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        public RectTransform label;
        bool down;
        void Set(bool d)
        {
            if (label == null || d == down) return;
            down = d;
            label.anchoredPosition += new Vector2(0, d ? -1 : 1);
        }
        public void OnPointerDown(PointerEventData e) { var b = GetComponent<Button>(); if (b == null || b.interactable) Set(true); }
        public void OnPointerUp(PointerEventData e) => Set(false);
        public void OnPointerExit(PointerEventData e) => Set(false);
        void OnDisable() => Set(false);
    }

    public struct EpitaphInfo
    {
        public string title, here, quote, coins, best;
        public int score, tasks, fails, maxTask, peak;
        public bool record;
    }

    public enum UIScreen { None, Menu, Options, Stats, Shop, Hud, Pause, Dialog, Countdown, Epitaph, Credits, Achievements, Final }

    /// <summary>Все экраны игры (спека, раздел 9). Строится кодом, перестраивается при смене языка.</summary>
    public class UIRoot : MonoBehaviour
    {
        public const float RefW = 320f, RefH = 180f;

        Game game;
        RectTransform root;
        Canvas canvas;
        CanvasScaler scaler;
        readonly Dictionary<UIScreen, GameObject> screens = new Dictionary<UIScreen, GameObject>();
        UIScreen current = UIScreen.None;

        Text recordLabel;
        readonly Text[] personLabels = new Text[4];
        float recordX = -1;
        Text menuWallet, hudScore, hudCoins, priceTag, countdownText, dialogText, dialogYesLabel, toastText, floatText, closedText;
        Image toastBg, barFill, barOver, barMarker, priceBg;
        RectTransform barRect;
        Text epiScore, epiBest, epiQuote, epiCoins;
        static readonly Color TombInk = new Color(0.25f, 0.25f, 0.28f);   // «выдолбленный» тёмно-серый
        Text shopName, shopDesc, shopPrice, shopActionLabel, shopWallet;
        Text[] statTiles;
        Image shopPreview;
        Button shopAction;
        Text optMusic, optSfx, optVib, optLang;
        readonly Queue<KeyValuePair<string, Color>> toasts = new Queue<KeyValuePair<string, Color>>();
        Text achTitle;
        Text[] achNames, achDescs;
        Image[] achChecks;
        RectTransform achContent;
        ScrollRect achScroll;
        float toastT, floatT, closedT, closedDur;
        bool toastUrgent;
        Vector3 floatWorld;
        int shopIndex;
        float previewT;

        const float BarW = 120f;
        static readonly Vector2 BtnSize = new Vector2(116, 20);
        static readonly Vector2 BtnMain = new Vector2(116, 26);

        public void Init(Game g)
        {
            game = g;
            UIKit.Font = Resources.Load<Font>("Fonts/unifont");
            Font.textureRebuilt += f => { if (f == UIKit.Font && f.material != null && f.material.mainTexture != null) f.material.mainTexture.filterMode = FilterMode.Point; };

            var cgo = new GameObject("UI", typeof(RectTransform));
            cgo.transform.SetParent(transform, false);
            canvas = cgo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.pixelPerfect = false;
            scaler = cgo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(RefW, RefH);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 1f;
            scaler.referencePixelsPerUnit = 16f;
            cgo.AddComponent<GraphicRaycaster>();
            root = (RectTransform)cgo.transform;

            if (FindAnyObjectByType<EventSystem>() == null)
            {
                var es = new GameObject("EventSystem");
                es.transform.SetParent(transform, false);
                es.AddComponent<EventSystem>();
                es.AddComponent<StandaloneInputModule>();
            }
            Build();
        }

        public void Rebuild()
        {
            var cur = current;
            foreach (Transform c in root) Destroy(c.gameObject);
            screens.Clear();
            Build();
            current = UIScreen.None;
            Show(cur);
        }

        GameObject Screen(UIScreen s)
        {
            var rt = UIKit.Rect(root, s.ToString()).Stretch();
            screens[s] = rt.gameObject;
            rt.gameObject.SetActive(false);
            return rt.gameObject;
        }

        void Build()
        {
            BuildHud();
            BuildMenu();
            BuildOptions();
            BuildCredits();
            BuildStats();
            BuildAchievements();
            BuildShop();
            BuildPause();
            BuildDialog();
            BuildCountdown();
            BuildEpitaph();
            BuildFinal();
            BuildOverlay();
            BuildAchBanner();
        }

        /// <summary>Колонка у правого края экрана (под большой палец правой руки).</summary>
        static RectTransform RightColumn(Transform parent, float w, float h, float margin = 8)
            => UIKit.Rect(parent, "column").Place(new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-margin, 0), new Vector2(w, h));

        static Image RightPanel(Transform parent, Vector2 size)
        {
            var p = UIKit.Panel(parent, "panel", size);
            p.rectTransform.Place(new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-6, 0), size);
            return p;
        }

        static void PanelTitle(Transform p, string text)
        {
            var t = UIKit.Txt(p, "title", text, UIKit.F16, TextAnchor.UpperCenter, UIKit.Cream, false);
            t.rectTransform.Top(0, 7, 280, 16);
        }

        /// <summary>Кнопка внизу панели по центру.</summary>
        static Button BottomBtn(Transform p, string name, string text, Vector2 size, Action click, float x = 0, bool primary = false)
        {
            var b = UIKit.Btn(p, name, text, size, click, primary);
            ((RectTransform)b.transform).Place(new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(x, 7), size);
            return b;
        }

        // ---------------- меню ----------------

        void BuildMenu()
        {
            var s = Screen(UIScreen.Menu).transform;
            // слева — название (под ним бежит персонаж в текущем скине), справа — кнопки
            var title = UIKit.Txt(s, "title", Loc.T("title"), UIKit.F32, TextAnchor.UpperLeft, UIKit.Cream, false, true);
            title.rectTransform.Place(new Vector2(0, 1), new Vector2(0, 1), new Vector2(12, -34), new Vector2(190, 64));
            var sub = UIKit.Txt(s, "subtitle", Loc.T("subtitle"), UIKit.F16, TextAnchor.UpperLeft, UIKit.Dim, true, true);
            sub.rectTransform.Place(new Vector2(0, 1), new Vector2(0, 1), new Vector2(12, -100), new Vector2(180, 32));

            // стикер планёрки в левом верхнем углу: прогресс дня, тап — сразу в забег
            dailyBtn = UIKit.Rect(s, "daily").Place(new Vector2(0, 1), new Vector2(0, 1), new Vector2(6, -4), new Vector2(150, 26));
            var hit = dailyBtn.gameObject.AddComponent<Image>(); hit.color = new Color(0, 0, 0, 0);
            var db = dailyBtn.gameObject.AddComponent<Button>();
            db.targetGraphic = hit;
            db.onClick.AddListener(() => { UIKit.OnClick?.Invoke(); game.NewGame(); });
            dailyBtn.gameObject.AddComponent<PressShift>();
            dailyIcon = UIKit.Img(dailyBtn, "icon", "ui_daily", Color.white);
            dailyIcon.rectTransform.Place(new Vector2(0, 1), new Vector2(0.5f, 0.5f), new Vector2(8, -9), new Vector2(16, 16));
            dailyProgress = UIKit.Txt(dailyBtn, "progress", "", UIKit.F16, TextAnchor.UpperLeft, UIKit.Cream, false, true);
            dailyProgress.rectTransform.Place(new Vector2(0, 1), new Vector2(0, 1), new Vector2(20, -1), new Vector2(128, 16));
            dailyCaption = UIKit.Txt(dailyBtn, "caption", "", UIKit.F8, TextAnchor.UpperLeft, UIKit.Dim, false);
            dailyCaption.rectTransform.Place(new Vector2(0, 1), new Vector2(0, 1), new Vector2(20, -17), new Vector2(150, 8));

            var col = RightColumn(s, BtnMain.x, 150);
            float y = 0;
            void Add(string name, string text, Action a, bool main = false)
            {
                var sz = main ? BtnMain : BtnSize;
                var b = UIKit.Btn(col, name, text, sz, a, main);
                ((RectTransform)b.transform).Top(0, y, sz.x, sz.y);
                y += sz.y + 3;
            }
            Add("new", Loc.T("menu_new"), game.NewGame, true);
            Add("shop", Loc.T("menu_shop"), () => game.OpenScreen(UIScreen.Shop));
            Add("stats", Loc.T("menu_stats"), () => game.OpenScreen(UIScreen.Stats));
            Add("ach", Loc.T("menu_ach"), () => game.OpenScreen(UIScreen.Achievements));
            Add("options", Loc.T("menu_options"), () => game.OpenScreen(UIScreen.Options));
            if (Game.ExitSupported) Add("exit", Loc.T("menu_exit"), game.Exit);
            y -= 3;
            col.sizeDelta = new Vector2(BtnMain.x, y);
            col.anchoredPosition = new Vector2(-8, -9);

            menuWallet = UIKit.Txt(s, "wallet", "", UIKit.F16, TextAnchor.UpperRight, UIKit.Gold, false, true);
            menuWallet.rectTransform.Place(new Vector2(1, 1), new Vector2(1, 1), new Vector2(-8, -5), new Vector2(120, 16));
        }

        void BuildOptions()
        {
            var s = Screen(UIScreen.Options).transform;
            UIKit.Blocker(s, 0.6f);
            var p = RightPanel(s, new Vector2(156, 172)).transform;
            PanelTitle(p, Loc.T("opt_title"));
            float y = 28;
            void Add(string name, Action a, out Text label, string text = "")
            {
                var b = UIKit.Btn(p, name, text, new Vector2(140, 20), a, out label);
                ((RectTransform)b.transform).Top(0, y, 140, 20);
                y += 23;
            }
            Add("music", game.ToggleMusic, out optMusic);
            Add("sfx", game.ToggleSfx, out optSfx);
            optVib = null;
            if (Haptics.Supported) Add("vib", game.ToggleVibration, out optVib);
            Add("lang", game.CycleLanguage, out optLang);
            Add("credits", () => Show(UIScreen.Credits), out _, Loc.T("opt_credits"));
            BottomBtn(p, "back", Loc.T("back"), new Vector2(140, 20), game.Back);
        }

        void BuildCredits()
        {
            var s = Screen(UIScreen.Credits).transform;
            UIKit.Blocker(s, 0.7f);
            var p = UIKit.Panel(s, "panel", new Vector2(304, 172)).transform;
            PanelTitle(p, Loc.T("credits_title"));
            var body = UIKit.Txt(p, "body", Loc.T("credits_body"), UIKit.F8, TextAnchor.UpperLeft, UIKit.Cream, true);
            body.rectTransform.Top(0, 28, 284, 110);
            BottomBtn(p, "back", Loc.T("back"), new Vector2(116, 20), () => Show(UIScreen.Options));
        }

        void BuildStats()
        {
            var s = Screen(UIScreen.Stats).transform;
            UIKit.Blocker(s, 0.6f);
            var p = UIKit.Panel(s, "panel", new Vector2(304, 172)).transform;
            PanelTitle(p, Loc.T("stats_title"));
            string[] caps = { "st_games", "st_best", "st_total", "st_longest", "st_done", "st_failed", "st_earned", "st_ceiling", "st_skins" };
            statTiles = new Text[caps.Length];
            for (int i = 0; i < caps.Length; i++)
            {
                int cx = i % 3, cy = i / 3;
                statTiles[i] = UIKit.Tile(p, caps[i], Loc.T(caps[i]), new Vector2((cx - 1) * 96, 30 + cy * 34), 92);
            }
            BottomBtn(p, "back", Loc.T("back"), new Vector2(116, 20), game.Back);
        }

        void BuildAchievements()
        {
            var s = Screen(UIScreen.Achievements).transform;
            UIKit.Blocker(s, 0.6f);
            var p = UIKit.Panel(s, "panel", new Vector2(312, 174)).transform;
            // шапка: заголовок слева, «Назад» справа (под большой палец)
            achTitle = UIKit.Txt(p, "title", "", UIKit.F16, TextAnchor.MiddleLeft, UIKit.Cream, false);
            achTitle.rectTransform.Place(new Vector2(0, 1), new Vector2(0, 1), new Vector2(10, -6), new Vector2(200, 20));
            var back = UIKit.Btn(p, "back", Loc.T("back"), new Vector2(84, 20), game.Back);
            ((RectTransform)back.transform).Place(new Vector2(1, 1), new Vector2(1, 1), new Vector2(-6, -6), new Vector2(84, 20));

            // прокручиваемый список: тащить пальцем/мышью или колесом
            var view = UIKit.Rect(p, "view").Place(new Vector2(0, 0), new Vector2(0, 0), new Vector2(6, 6), new Vector2(292, 136));
            view.gameObject.AddComponent<RectMask2D>();
            var hit = view.gameObject.AddComponent<Image>(); hit.color = new Color(0, 0, 0, 0); // ловить перетаскивание
            achContent = UIKit.Rect(view, "content").Place(new Vector2(0, 1), new Vector2(0, 1), Vector2.zero, new Vector2(292, 0));
            achScroll = view.gameObject.AddComponent<ScrollRect>();
            achScroll.content = achContent;
            achScroll.viewport = view;
            achScroll.horizontal = false;
            achScroll.movementType = ScrollRect.MovementType.Clamped;
            achScroll.scrollSensitivity = 18f;
            achScroll.decelerationRate = 0.1f;

            // пиксельная полоса прокрутки
            var bar = UIKit.Img(p, "scrollbar", "ui_white", new Color(0.23f, 0.19f, 0.27f));
            bar.rectTransform.Place(new Vector2(1, 0), new Vector2(1, 0), new Vector2(-6, 6), new Vector2(4, 136));
            var handle = UIKit.Img(bar.transform, "handle", "ui_white", new Color(0.79f, 0.75f, 0.68f), false, true);
            handle.rectTransform.Stretch();
            var sb = bar.gameObject.AddComponent<Scrollbar>();
            sb.direction = Scrollbar.Direction.BottomToTop;
            sb.handleRect = handle.rectTransform;
            sb.targetGraphic = handle;
            var nav = sb.navigation; nav.mode = Navigation.Mode.None; sb.navigation = nav;
            achScroll.verticalScrollbar = sb;
            achScroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.Permanent;

            var all = Achievements.All;
            achNames = new Text[all.Length];
            achDescs = new Text[all.Length];
            achChecks = new Image[all.Length];
            const float RowH = 38, LineH = 16;
            float rowY = 0;
            for (int i = 0; i < all.Length; i++)
            {
                // ачивка как задача: чекбокс, название (жирное), описание — один размер шрифта
                var row = UIKit.Rect(achContent, "a" + i).Place(new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, -rowY), new Vector2(284, RowH));
                int extra = all[i].hidden ? 0 : all[i].Desc.Split('\n').Length - 1;   // длинное описание — в две строки
                rowY += RowH + extra * LineH;
                achChecks[i] = UIKit.Img(row, "chk", "chk_empty", Color.white);
                achChecks[i].rectTransform.Place(new Vector2(0, 1), new Vector2(0, 1), new Vector2(2, -2), new Vector2(16, 16));
                achNames[i] = UIKit.Txt(row, "name", "", UIKit.F16, TextAnchor.UpperLeft, UIKit.Cream, false);
                achNames[i].rectTransform.Place(new Vector2(0, 1), new Vector2(0, 1), new Vector2(22, -2), new Vector2(262, 16));
                var bold = achNames[i].gameObject.AddComponent<Shadow>();   // пиксельный жирный: та же буква со сдвигом на 1 px
                bold.effectDistance = new Vector2(1, 0);
                bold.useGraphicAlpha = true;
                achDescs[i] = UIKit.Txt(row, "desc", "", UIKit.F16, TextAnchor.UpperLeft, UIKit.Dim, false);
                achDescs[i].rectTransform.Place(new Vector2(0, 1), new Vector2(0, 1), new Vector2(22, -19), new Vector2(262, LineH * (1 + extra)));
            }
            achContent.sizeDelta = new Vector2(292, rowY);
        }

        public void DebugScrollAchievements(float pos) { if (achScroll != null) achScroll.verticalNormalizedPosition = pos; }

        void RefreshAchievements()
        {
            var all = Achievements.All;
            achTitle.text = Loc.F("ach_title", Achievements.Count, all.Length);
            for (int i = 0; i < all.Length; i++)
            {
                var d = all[i];
                bool got = Achievements.Has(d.id);
                bool secret = d.hidden && !got;
                achChecks[i].sprite = Art.Sprite(got ? "chk_ok" : "chk_empty");
                achNames[i].text = secret ? "???" : d.Name;
                achNames[i].color = got ? new Color(1f, 0.97f, 0.9f) : UIKit.Dim;
                var bold = achNames[i].GetComponent<Shadow>();
                bold.effectColor = achNames[i].color;
                achDescs[i].text = secret ? Loc.T("ach_secret") : d.Desc;
                achDescs[i].color = got ? UIKit.Cream * 0.85f + new Color(0, 0, 0, 0.15f) : new Color(0.45f, 0.42f, 0.5f);
                UIKit.Fit(achDescs[i], UIKit.F16, UIKit.F8);   // запасной вариант для длинных переводов
            }
        }

        void BuildShop()
        {
            var s = Screen(UIScreen.Shop).transform;
            UIKit.Blocker(s, 0.6f);
            var p = UIKit.Panel(s, "panel", new Vector2(304, 172)).transform;

            // слева — витрина
            var left = UIKit.Rect(p, "left").Place(new Vector2(0, 1), new Vector2(0, 1), new Vector2(6, -6), new Vector2(188, 160));
            var t = UIKit.Txt(left, "title", Loc.T("shop_title"), UIKit.F16, TextAnchor.UpperCenter, UIKit.Cream, false);
            t.rectTransform.Top(0, 2, 188, 16);
            shopPreview = UIKit.Img(left, "preview", null, Color.white);
            shopPreview.preserveAspect = true;
            shopPreview.rectTransform.Top(0, 20, 64, 64);
            shopName = UIKit.Txt(left, "name", "", UIKit.F16, TextAnchor.UpperCenter, UIKit.Cream, false);
            shopName.rectTransform.Top(0, 88, 188, 16);
            shopDesc = UIKit.Txt(left, "desc", "", UIKit.F16, TextAnchor.UpperCenter, UIKit.Dim, true);
            shopDesc.rectTransform.Top(0, 108, 180, 48);

            // справа — кошелёк, цена и кнопки (под большой палец)
            var right = UIKit.Rect(p, "right").Place(new Vector2(1, 0), new Vector2(1, 0), new Vector2(-8, 7), new Vector2(100, 158));
            shopWallet = UIKit.Txt(right, "wallet", "", UIKit.F16, TextAnchor.UpperRight, UIKit.Gold, false);
            shopWallet.rectTransform.Top(0, 0, 100, 16);
            shopPrice = UIKit.Txt(right, "price", "", UIKit.F16, TextAnchor.UpperCenter, UIKit.Gold, false);
            shopPrice.rectTransform.Top(0, 34, 100, 16);
            shopAction = UIKit.Btn(right, "action", "", new Vector2(100, 24), ShopAction, out shopActionLabel, true);
            ((RectTransform)shopAction.transform).Top(0, 54, 100, 24);
            var prev = UIKit.Btn(right, "prev", "<", new Vector2(48, 20), () => ShopStep(-1));
            ((RectTransform)prev.transform).Top(-26, 84, 48, 20);
            var next = UIKit.Btn(right, "next", ">", new Vector2(48, 20), () => ShopStep(1));
            ((RectTransform)next.transform).Top(26, 84, 48, 20);
            var back = UIKit.Btn(right, "back", Loc.T("back"), new Vector2(100, 20), game.Back);
            ((RectTransform)back.transform).Place(new Vector2(0.5f, 0), new Vector2(0.5f, 0), Vector2.zero, new Vector2(100, 20));
        }

        // ---------------- игра ----------------

        void BuildHud()
        {
            var s = Screen(UIScreen.Hud).transform;
            hudScore = UIKit.Txt(s, "score", "0", UIKit.F16, TextAnchor.UpperLeft, UIKit.Cream, false, true);
            hudScore.rectTransform.Place(new Vector2(0, 1), new Vector2(0, 1), new Vector2(6, -5), new Vector2(120, 16));

            var pauseIm = UIKit.Img(s, "pause", "ui_button", Color.white, true, true);
            pauseIm.rectTransform.Place(new Vector2(1, 1), new Vector2(1, 1), new Vector2(-4, -3), new Vector2(20, 20));
            var pb = pauseIm.gameObject.AddComponent<Button>();
            pb.targetGraphic = pauseIm;
            pb.transition = Selectable.Transition.SpriteSwap;
            pb.spriteState = new SpriteState { pressedSprite = Art.Sprite("ui_button_down"), highlightedSprite = Art.Sprite("ui_button_hover") };
            pb.onClick.AddListener(() => { UIKit.OnClick?.Invoke(); game.Pause(); });
            var icon = UIKit.Img(pauseIm.transform, "icon", "ui_pause", Color.white);
            icon.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 1), new Vector2(10, 10));

            hudCoins = UIKit.Txt(s, "coins", "", UIKit.F16, TextAnchor.UpperRight, UIKit.Gold, false, true);
            hudCoins.rectTransform.Place(new Vector2(1, 1), new Vector2(1, 1), new Vector2(-30, -5), new Vector2(100, 16));

            var bar = UIKit.Img(s, "bar", "ui_bar_bg", Color.white, true);
            barRect = bar.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -7), new Vector2(BarW + 4, 10));
            barFill = UIKit.Img(bar.transform, "fill", "ui_white", Color.white);
            barFill.rectTransform.Place(new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(2, 0), new Vector2(0, 6));
            barOver = UIKit.Img(bar.transform, "over", "ui_white", UIKit.Red);
            barOver.rectTransform.Place(new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(2, 0), new Vector2(0, 6));
            barMarker = UIKit.Img(bar.transform, "marker", "ui_white", Color.white);
            barMarker.rectTransform.Place(new Vector2(0, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(2, 0), new Vector2(1, 14));
            var cap = UIKit.Txt(s, "barcap", Loc.T("hud_dopamine"), UIKit.F8, TextAnchor.UpperCenter, UIKit.Dim, false, true);
            cap.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -19), new Vector2(160, 8));

            // надпись на полу под надгробием прошлого рекорда
            for (int i = 0; i < personLabels.Length; i++)
            {
                personLabels[i] = UIKit.Txt(s, "person" + i, "", UIKit.F16, TextAnchor.LowerCenter, UIKit.Cream, true);
                personLabels[i].rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0), Vector2.zero, new Vector2(120, 16));
            }
            recordLabel = UIKit.Txt(s, "record", "", UIKit.F16, TextAnchor.MiddleCenter, new Color(0.62f, 0.58f, 0.68f, 0.85f), false);
            recordLabel.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(120, 16));

            priceBg = UIKit.Img(s, "priceBg", "ui_white", new Color(0, 0, 0, 0.55f));
            priceBg.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(60, 18));
            priceTag = UIKit.Txt(priceBg.transform, "price", "", UIKit.F16, TextAnchor.MiddleCenter, UIKit.Gold, false, true);
            priceTag.rectTransform.Stretch();
        }

        void BuildPause()
        {
            var s = Screen(UIScreen.Pause).transform;
            UIKit.Blocker(s, 0.6f);
            var p = RightPanel(s, new Vector2(156, 111)).transform;
            PanelTitle(p, Loc.T("pause_title"));
            var r = UIKit.Btn(p, "resume", Loc.T("pause_resume"), new Vector2(140, 26), game.Resume, true);
            ((RectTransform)r.transform).Top(0, 28, 140, 26);
            var again = UIKit.Btn(p, "restart", Loc.T("pause_restart"), new Vector2(140, 20), game.NewGame);
            ((RectTransform)again.transform).Top(0, 59, 140, 20);
            BottomBtn(p, "menu", Loc.T("pause_menu"), new Vector2(140, 20), game.QuitToMenu);
        }

        void BuildDialog()
        {
            var s = Screen(UIScreen.Dialog).transform;
            UIKit.Blocker(s, 0.6f);
            var p = UIKit.Panel(s, "panel", new Vector2(288, 92)).transform;
            dialogText = UIKit.Txt(p, "text", Loc.T("dialog_raise"), UIKit.F16, TextAnchor.UpperCenter, UIKit.Cream, true);
            dialogText.rectTransform.Top(0, 10, 268, 40);
            // «Да» справа — под правый палец, «Нет» слева
            BottomBtn(p, "no", Loc.T("dialog_no"), new Vector2(110, 20), game.CancelRaise, -66);
            var yes = BottomBtn(p, "yes", "", new Vector2(126, 24), game.ConfirmRaise, 62, true);
            dialogYesLabel = yes.GetComponentInChildren<Text>();
        }

        void BuildCountdown()
        {
            var s = Screen(UIScreen.Countdown).transform;
            countdownText = UIKit.Txt(s, "num", "3", UIKit.F64, TextAnchor.MiddleCenter, UIKit.Cream, false, true);
            countdownText.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 10), new Vector2(200, 64));
        }

        void BuildEpitaph()
        {
            var s = Screen(UIScreen.Epitaph).transform;
            UIKit.Blocker(s, 0.5f);
            // надгробие слева стоит на полу; это обычный png (Art/epitaph_tomb.png), его можно перерисовать.
            // Размер берётся из картинки, текст раскладывается в долях её высоты.
            var tomb = UIKit.Img(s, "tomb", "epitaph_tomb", Color.white);
            var sp = tomb.sprite;
            Vector2 ts = sp != null ? sp.rect.size : new Vector2(160, 144);
            if (ts.y > 156) ts *= 156f / ts.y;
            tomb.rectTransform.Place(new Vector2(0, 0), new Vector2(0, 0), new Vector2(14, 21), ts);
            var p = tomb.transform;
            float W = ts.x * 0.78f;
            // выдолбленные буквы: тёмно-серые с чёрной тенью
            Text Carve(string name, float yFrac, float h, Color c)
            {
                var t = UIKit.Txt(p, name, "", UIKit.F16, TextAnchor.UpperCenter, c, true);
                t.rectTransform.Top(0, Mathf.Round(ts.y * yFrac), W, h);
                var sh = t.gameObject.AddComponent<Shadow>();
                sh.effectColor = Color.black;
                sh.effectDistance = new Vector2(1, -1);
                return t;
            }
            epiQuote = Carve("quote", 0.18f, 64, TombInk);
            epiQuote.alignment = TextAnchor.MiddleCenter;
            epiScore = Carve("closed", 0.63f, 16, TombInk);
            epiBest = Carve("best", 0.63f + 17f / ts.y, 16, TombInk);
            epiCoins = Carve("coins", 1f - 16f / ts.y, 16, UIKit.Gold);    // поверх постамента

            // карточка планёрки над кнопками
            var card = UIKit.Img(s, "daily", "ui_panel", Color.white, true);
            card.rectTransform.Place(new Vector2(1, 0.5f), new Vector2(1, 0), new Vector2(-8, 29), new Vector2(78, 36));
            epiDailyIcon = UIKit.Img(card.transform, "icon", "ui_daily", Color.white);
            epiDailyIcon.rectTransform.Place(new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(5, 0), new Vector2(16, 16));
            epiDailyCaption = UIKit.Txt(card.transform, "caption", Loc.T("daily_name"), UIKit.F8, TextAnchor.UpperLeft, UIKit.Dim, false);
            epiDailyCaption.rectTransform.Place(new Vector2(0, 1), new Vector2(0, 1), new Vector2(25, -5), new Vector2(52, 8));
            epiDailyValue = UIKit.Txt(card.transform, "value", "", UIKit.F16, TextAnchor.UpperLeft, UIKit.Cream, false, true);
            epiDailyValue.rectTransform.Place(new Vector2(0, 1), new Vector2(0, 1), new Vector2(25, -15), new Vector2(52, 16));

            var col = RightColumn(s, 78, 50);
            var again = UIKit.Btn(col, "again", Loc.T("epi_again"), new Vector2(78, 26), game.NewGame, true);
            ((RectTransform)again.transform).Top(0, 0, 78, 26);
            var menu = UIKit.Btn(col, "menu", Loc.T("epi_menu"), new Vector2(78, 20), game.ToMenu);
            ((RectTransform)menu.transform).Top(0, 30, 78, 20);
        }

        Text finScore, finCoins;

        /// <summary>Игра пройдена (спека, 9.14).</summary>
        void BuildFinal()
        {
            var s = Screen(UIScreen.Final).transform;
            UIKit.Blocker(s, 0.5f);
            var c = new Vector2(0.5f, 1);
            Text Line(string name, string text, int size, Color col, float y, float h)
            {
                var t = UIKit.Txt(s, name, text, size, TextAnchor.UpperCenter, col, false, true);
                t.rectTransform.Place(c, c, new Vector2(0, -y), new Vector2(310, h));
                return t;
            }
            Line("title", Loc.T("fin_title"), UIKit.F32, UIKit.Gold, 18, 32);
            Line("sub", Loc.T("fin_sub"), UIKit.F16, UIKit.Cream, 54, 16);
            finScore = Line("score", "", UIKit.F16, UIKit.Cream, 76, 32);
            finCoins = Line("coins", "", UIKit.F16, UIKit.Gold, 110, 16);
            var b = new Vector2(0.5f, 0);
            var again = UIKit.Btn(s, "again", Loc.T("fin_again"), new Vector2(128, 26), game.NewGame, true);
            ((RectTransform)again.transform).Place(b, b, new Vector2(-46, 10), new Vector2(128, 26));
            var menu = UIKit.Btn(s, "menu", Loc.T("epi_menu"), new Vector2(78, 26), game.ToMenu);
            ((RectTransform)menu.transform).Place(b, b, new Vector2(63, 10), new Vector2(78, 26));
        }

        public void ShowFinal(string score, string coins)
        {
            Show(UIScreen.Final);
            finScore.text = score;
            finCoins.text = coins;
        }

        void BuildOverlay()
        {
            toastBg = UIKit.Img(root, "toast", "ui_white", new Color(0, 0, 0, 0.7f));
            toastBg.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -34), new Vector2(288, 38));
            toastText = UIKit.Txt(toastBg.transform, "text", "", UIKit.F16, TextAnchor.MiddleCenter, UIKit.Cream, true);
            toastText.rectTransform.Stretch();
            toastText.rectTransform.offsetMin = new Vector2(4, 2);
            toastText.rectTransform.offsetMax = new Vector2(-4, -2);
            toastBg.gameObject.SetActive(false);

            floatText = UIKit.Txt(root, "float", "", UIKit.F16, TextAnchor.LowerCenter, UIKit.Cream, true, true);
            floatText.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0), Vector2.zero, new Vector2(220, 16));
            floatText.gameObject.SetActive(false);

            closedText = UIKit.Txt(root, "closed", "", UIKit.F8, TextAnchor.MiddleCenter, Color.white);
            closedText.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(220, 16));
            closedText.gameObject.SetActive(false);
        }

        // ---------------- показ ----------------

        public void Show(UIScreen s)
        {
            current = s;
            foreach (var kv in screens)
            {
                bool on = kv.Key == s || (kv.Key == UIScreen.Hud && (s == UIScreen.Hud || s == UIScreen.Pause || s == UIScreen.Dialog || s == UIScreen.Countdown));
                kv.Value.SetActive(on);
            }
            switch (s)
            {
                case UIScreen.Menu: RefreshDaily(); break;
                case UIScreen.Options: RefreshOptions(); break;
                case UIScreen.Stats: RefreshStats(); break;
                case UIScreen.Achievements:
                    RefreshAchievements();
                    achScroll.verticalNormalizedPosition = 1f;
                    achScroll.velocity = Vector2.zero;
                    break;
                case UIScreen.Shop: shopIndex = Skins.IndexOf(Save.D.skin); RefreshShop(); break;
                case UIScreen.Dialog:
                    dialogYesLabel.text = Loc.F("dialog_yes", game.Sim.RaisePrice);
                    break;
            }
            if (s == UIScreen.Menu || s == UIScreen.Shop) floatText.gameObject.SetActive(false);
            if (!screens[UIScreen.Hud].activeSelf) { closedT = 0; closedText.gameObject.SetActive(false); }
        }

        public UIScreen Current => current;

        public void RefreshOptions()
        {
            string on = Loc.T("on"), off = Loc.T("off");
            optMusic.text = Loc.T("opt_music") + ": " + (Save.D.music ? on : off);
            optSfx.text = Loc.T("opt_sfx") + ": " + (Save.D.sfx ? on : off);
            if (optVib != null) optVib.text = Loc.T("opt_vibration") + ": " + (Save.D.vibration ? on : off);
            optLang.text = Loc.T("opt_language") + ": " + Loc.T("lang_name");
        }

        void RefreshStats()
        {
            var d = Save.D;
            string[] v =
            {
                d.games.ToString(), d.bestScore.ToString(), d.totalScore.ToString(),
                Game.FormatTime(d.longestRun), d.tasksDone.ToString(), d.tasksFailed.ToString(),
                d.coinsEarned.ToString(), d.spentCeiling.ToString(), d.spentSkins.ToString(),
            };
            for (int i = 0; i < statTiles.Length && i < v.Length; i++) statTiles[i].text = v[i];
        }

        void ShopStep(int dir)
        {
            int n = Skins.All.Count;
            shopIndex = (shopIndex + dir + n) % n;
            RefreshShop();
        }

        public void RefreshShop()
        {
            var sk = Skins.All[shopIndex];
            shopName.text = sk.Name;
            shopDesc.text = sk.Desc;
            shopWallet.text = "⦿ " + Save.D.coins;
            bool owned = Save.D.ownedSkins.Contains(sk.id);
            bool worn = Save.D.skin == sk.id;
            if (worn) { shopActionLabel.text = Loc.T("shop_worn"); shopAction.interactable = false; shopPrice.text = Loc.T("shop_owned"); shopPrice.color = UIKit.Dim; }
            else if (owned) { shopActionLabel.text = Loc.T("shop_wear"); shopAction.interactable = true; shopPrice.text = Loc.T("shop_owned"); shopPrice.color = UIKit.Dim; }
            else
            {
                shopActionLabel.text = Loc.T("shop_buy");
                shopAction.interactable = Save.D.coins >= sk.price;
                shopPrice.text = "⦿ " + sk.price;
                shopPrice.color = Save.D.coins >= sk.price ? UIKit.Gold : UIKit.Red;
            }
            shopActionLabel.color = shopAction.interactable ? UIKit.Cream : UIKit.Dim;
        }

        void ShopAction()
        {
            var sk = Skins.All[shopIndex];
            game.ShopAction(sk);
            RefreshShop();
        }

        public void ShowEpitaph(EpitaphInfo e)
        {
            Show(UIScreen.Epitaph);
            epiQuote.text = e.quote ?? "";
            UIKit.Fit(epiQuote, UIKit.F16, UIKit.F8, 4);
            epiScore.text = Loc.F("epi_closed", e.score);
            epiBest.text = e.record ? Loc.T("epi_record") : e.best;
            epiBest.color = e.record ? UIKit.Gold : TombInk;
            epiCoins.text = e.coins;

            bool done = Daily.Done;
            epiDailyIcon.sprite = Art.Sprite(done ? "ui_daily_ok" : "ui_daily");
            if (Daily.CompletedThisRun) { epiDailyValue.text = "+" + Daily.Reward + " ⦿"; epiDailyValue.color = UIKit.Gold; }
            else if (done) { epiDailyValue.text = "✓"; epiDailyValue.color = UIKit.Dim; }
            else { epiDailyValue.text = Daily.Progress + "/" + Daily.Target; epiDailyValue.color = UIKit.Cream; }
        }

        // ---------------- планёрка ----------------

        RectTransform dailyBtn;
        Image dailyIcon, epiDailyIcon;
        Text dailyProgress, dailyCaption, epiDailyCaption, epiDailyValue;
        float coinRoll;           // сколько монет ещё «докрутить» на счётчике HUD
        int coinRollShown = -1;

        public void RefreshDaily()
        {
            if (dailyBtn == null) return;
            bool done = Daily.Done;
            dailyIcon.sprite = Art.Sprite(done ? "ui_daily_ok" : "ui_daily");
            dailyProgress.text = done ? Loc.T("daily_name") + " ✓" : Loc.T("daily_name") + " " + Daily.Progress + "/" + Daily.Target;
            dailyProgress.color = done ? UIKit.Dim : UIKit.Cream;
            dailyCaption.text = done ? Loc.T("daily_tomorrow") : Loc.F("daily_task", Daily.Target, Daily.Reward);
            dailyIcon.rectTransform.localRotation = Quaternion.identity;
        }

        /// <summary>Планёрка закрыта в забеге: плашка и прокрутка счётчика монет.</summary>
        public void DailyCompleted()
        {
            achQueue.Enqueue(Loc.F("daily_done", Daily.Reward));
            coinRoll = Daily.Reward;
            coinRollShown = -1;
        }

        public void SetCountdown(string s) { countdownText.text = s; }

        public void SetRecordMarker(float x, int score)
        {
            recordX = x;
            if (recordLabel != null) recordLabel.text = Loc.F("record_marker", score);
        }

        /// <summary>Подсказка, которая нужна прямо сейчас: показать вместо текущей. Прерванную обычную — вернуть в очередь, прерванная срочная уже устарела.</summary>
        public void ToastNow(string msg)
        {
            if (toastT > 1.5f && !toastUrgent) toasts.Enqueue(new KeyValuePair<string, Color>(toastText.text, toastText.color));
            toastText.text = msg;
            toastText.color = UIKit.Cream;
            toastBg.gameObject.SetActive(true);
            toastT = 3.2f;
            toastUrgent = true;
        }

        public void Toast(string msg)
        {
            if (string.IsNullOrEmpty(msg)) return;
            toasts.Enqueue(new KeyValuePair<string, Color>(msg, UIKit.Cream));
        }

        // ---- плашка ачивки: отдельно от подсказок, в свободном месте экрана ----
        Image achBanner;
        Text achBannerText;
        readonly Queue<string> achQueue = new Queue<string>();
        float achT;

        void BuildAchBanner()
        {
            achBanner = UIKit.Img(root, "achBanner", "ui_panel", Color.white, true);
            achBannerText = UIKit.Txt(achBanner.transform, "text", "", UIKit.F16, TextAnchor.MiddleCenter, UIKit.Gold, true);
            achBannerText.rectTransform.Stretch();
            achBannerText.rectTransform.offsetMin = new Vector2(5, 3);
            achBannerText.rectTransform.offsetMax = new Vector2(-5, -3);
            achBanner.gameObject.SetActive(false);
        }

        void LayoutAchBanner()
        {
            var rt = achBanner.rectTransform;
            if (current == UIScreen.Epitaph)
            {
                // справа под кнопками «Ещё раз» / «Меню»
                rt.Place(new Vector2(1, 0.5f), new Vector2(1, 1), new Vector2(-8, -34), new Vector2(78, 40));
                achBannerText.fontSize = UIKit.F8;
                achBannerText.horizontalOverflow = HorizontalWrapMode.Wrap;
            }
            else
            {
                // слева внизу, на полосе пола — там ничего нет ни в игре, ни в меню
                achBannerText.fontSize = UIKit.F16;
                achBannerText.horizontalOverflow = HorizontalWrapMode.Overflow;   // одной строкой
                float w = Mathf.Min(achBannerText.preferredWidth + 14, 300);
                var size = new Vector2(Mathf.Max(w, 60), 22);
                if (current == UIScreen.Final)   // внизу кнопки — плашка над заголовком
                    rt.Place(new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -1), size);
                else rt.Place(new Vector2(0, 0), new Vector2(0, 0), new Vector2(6, 4), size);
            }
        }

        public void AchievementToast(Achievements.Def d)
        {
            achQueue.Enqueue("✓ " + Loc.F("ach_unlocked", d.Name));
        }

        public void FloatLine(string msg, Vector3 world, Color? color = null)
        {
            if (string.IsNullOrEmpty(msg)) return;
            floatText.text = msg;
            floatText.color = color ?? UIKit.Cream;
            floatText.gameObject.SetActive(true);
            floatT = Balance.B.lineDuration;
            floatWorld = world;
        }

        /// <summary>Задача закрыта: «+N SP» над головой персонажа. Реплики — ещё выше, не мешают.</summary>
        public void ClosedPop(string msg, float duration)
        {
            closedText.text = msg;
            closedText.gameObject.SetActive(true);
            closedT = closedDur = duration;
        }

        public void SetMenuWallet(int coins) { if (menuWallet != null) menuWallet.text = "⦿ " + coins; }

        Vector2 WorldToCanvas(Vector3 world)
        {
            Vector2 sp = game.World.cam.WorldToScreenPoint(world);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(root, sp, null, out var local);
            return local;
        }

        public void Tick(float dt)
        {
            var sim = game.Sim;
            // уже 16:9 (4:3, квадратные окна) — подгоняем по ширине, чтобы панели не вылезали
            if (scaler != null) scaler.matchWidthOrHeight = UnityEngine.Screen.height > 0 && (float)UnityEngine.Screen.width / UnityEngine.Screen.height < RefW / RefH - 0.01f ? 0f : 1f;
            if (screens.TryGetValue(UIScreen.Hud, out var hud) && hud.activeSelf)
            {
                hudScore.text = Loc.F("hud_score", sim.score);
                recordLabel.enabled = recordX >= 0 && !sim.idle;
                if (recordLabel.enabled) recordLabel.rectTransform.anchoredPosition = WorldToCanvas(new Vector3(recordX, -0.75f, 0));
                for (int i = 0; i < personLabels.Length; i++)
                {
                    var who = i < sim.people.Count ? sim.people[i] : null;
                    var lb = personLabels[i];
                    lb.enabled = who != null && !who.touched && !who.passed && who.X(sim.px) < sim.viewRight + 3f;
                    if (!lb.enabled) continue;
                    lb.text = Loc.T("who_" + who.kind.ToString().ToLowerInvariant());
                    lb.color = who.kind == PersonKind.Dept ? new Color(1f, 0.45f, 0.45f) : UIKit.Cream;
                    lb.rectTransform.anchoredPosition = WorldToCanvas(new Vector3(who.X(sim.px), 1.05f, 0));
                }
                int shown = Save.D.coins;
                if (coinRoll > 0)
                {
                    coinRoll = Mathf.Max(0, coinRoll - dt * 14f);     // +25 прощёлкивает примерно за 2 с
                    shown = Save.D.coins - Mathf.CeilToInt(coinRoll);
                    if (shown != coinRollShown) { if (coinRollShown >= 0) game.Sfx("coin", 0.35f, 1.3f); coinRollShown = shown; }
                }
                hudCoins.text = "⦿ " + shown;
                hudCoins.color = coinRoll > 0 ? Color.white : UIKit.Gold;
                float d = sim.Dopamine;
                float fit = sim.DopamineOf(sim.VFit);
                bool showMarker = sim.VFit < sim.vMax;
                float fillW = BarW * d;
                if (sim.overheated && showMarker)
                {
                    barFill.rectTransform.sizeDelta = new Vector2(BarW * fit, 6);
                    barOver.rectTransform.anchoredPosition = new Vector2(2 + BarW * fit, 0);
                    barOver.rectTransform.sizeDelta = new Vector2(Mathf.Max(0, fillW - BarW * fit), 6);
                    barOver.enabled = true;
                }
                else
                {
                    barFill.rectTransform.sizeDelta = new Vector2(fillW, 6);
                    barOver.enabled = false;
                }
                barFill.color = Color.Lerp(new Color(0.55f, 0.5f, 0.45f), new Color(1f, 0.35f, 0.75f), d);
                barMarker.enabled = showMarker && sim.Playing;
                barMarker.rectTransform.anchoredPosition = new Vector2(2 + BarW * fit, 0);

                bool showPrice = sim.Playing && sim.level < Balance.B.ceilingLevels;
                priceBg.gameObject.SetActive(showPrice);
                if (showPrice)
                {
                    int price = sim.RaisePrice;
                    bool can = Save.D.coins >= price;
                    priceTag.text = "⬆ " + price + " ⦿";
                    bool blink = can && (sim.overheated || sim.level <= 2);
                    float a = blink ? (0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 10f)) : 1f;
                    priceTag.color = can ? new Color(UIKit.Gold.r, UIKit.Gold.g, UIKit.Gold.b, 0.3f + 0.7f * a) : new Color(0.6f, 0.6f, 0.6f, 0.8f);
                    priceBg.rectTransform.anchoredPosition = WorldToCanvas(game.World.WallCenterWorld);
                }
            }

            if (shopPreview != null && current == UIScreen.Shop)
            {
                previewT += dt;
                var sk = Skins.All[shopIndex];
                shopPreview.sprite = sk.run[(int)(previewT * 8f) % 4];
            }

            // тосты обучения и ачивок; на паузе и в диалоге ждут, чтобы не лезть поверх панели
            bool toastHold = current == UIScreen.Pause || current == UIScreen.Dialog;
            if (toastT > 0) toastBg.gameObject.SetActive(!toastHold);
            if (!toastHold && toastT > 0)
            {
                toastT -= dt;
                if (toastT <= 0) toastBg.gameObject.SetActive(false);
            }
            else if (!toastHold && toastT <= 0 && toasts.Count > 0)
            {
                var tq = toasts.Dequeue();
                toastText.text = tq.Key;
                toastText.color = tq.Value;
                toastBg.gameObject.SetActive(true);
                toastT = 3.2f;
                toastUrgent = false;
            }

            // список ачивок: в покое прижать к целому пикселю, чтобы шрифт не мылился
            if (achScroll != null && current == UIScreen.Achievements && achScroll.velocity.sqrMagnitude < 1f)
            {
                var ap = achContent.anchoredPosition;
                float ry = Mathf.Round(ap.y);
                if (Mathf.Abs(ry - ap.y) > 0.001f) achContent.anchoredPosition = new Vector2(ap.x, ry);
            }

            // стикер планёрки покачивается, пока не закрыта
            if (dailyBtn != null && current == UIScreen.Menu && !Save.D.dailyDone)
            {
                float ph = Time.unscaledTime % 3f;
                float ang = ph < 0.6f ? Mathf.Sin(ph / 0.6f * Mathf.PI * 3f) * 12f * (1f - ph / 0.6f) : 0f;
                dailyIcon.rectTransform.localRotation = Quaternion.Euler(0, 0, Mathf.Round(ang / 6f) * 6f);
            }

            // плашка ачивки
            if (achT > 0)
            {
                bool hold = current == UIScreen.Pause || current == UIScreen.Dialog;
                achBanner.gameObject.SetActive(!hold);
                if (!hold) { LayoutAchBanner(); achT -= dt; }
                if (achT <= 0) achBanner.gameObject.SetActive(false);
            }
            else if (achQueue.Count > 0)
            {
                achBannerText.text = achQueue.Dequeue();
                LayoutAchBanner();
                achBanner.gameObject.SetActive(true);
                achT = 3.2f;
            }

            // «задача закрыта» над головой, под репликой
            if (closedT > 0)
            {
                closedT -= dt;
                float k = 1f - closedT / closedDur;
                Vector2 cp = WorldToCanvas(new Vector3(sim.px, sim.py + 1.25f + k * 0.2f, 0));
                cp.x = Mathf.Max(cp.x, (closedText.preferredWidth - root.rect.width) * 0.5f + 4f);
                closedText.rectTransform.anchoredPosition = cp;
                var c = closedText.color; c.a = Mathf.Clamp01(closedT / 0.25f); closedText.color = c;
                if (closedT <= 0) closedText.gameObject.SetActive(false);
            }

            // реплика над персонажем
            if (floatT > 0)
            {
                floatT -= dt;
                float k = 1f - floatT / Balance.B.lineDuration;
                var pos = new Vector3(sim.px, sim.py + 1.8f + k * 0.8f, 0);
                Vector2 fp = WorldToCanvas(pos);
                // не вылезать за края экрана: персонаж стоит у левого края
                float half = root.rect.width * 0.5f - floatText.rectTransform.sizeDelta.x * 0.5f - 4f;
                fp.x = Mathf.Clamp(fp.x, -half, half);
                floatText.rectTransform.anchoredPosition = fp;
                var c = floatText.color; c.a = Mathf.Clamp01(floatT / 0.4f); floatText.color = c;
                if (floatT <= 0) floatText.gameObject.SetActive(false);
            }
        }

        public bool PointerOverUI(int pointerId)
        {
            var es = EventSystem.current;
            if (es == null) return false;
            return pointerId < 0 ? es.IsPointerOverGameObject() : es.IsPointerOverGameObject(pointerId);
        }
    }
}
