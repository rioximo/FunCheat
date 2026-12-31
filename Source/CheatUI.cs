using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;

namespace OpenCodeCheats
{
    public static class CheatUI
    {
        // Geometry: airy three-column workspace on an 8px rhythm.
        public const float WinW = 1080f;
        public const float WinH = 672f;
        public const float HeaderH = 60f;
        public const float FooterH = 28f;
        public const float SidebarW = 192f;
        public const float InfoW = 232f;
        public const float Pad = 16f;
        public const float TabsH = 0f;

        internal const float Inset = 10f;
        private const float BtnH = 30f;
        private const float ScrollReserve = 14f;

        // "PineDebug": deep blue glass, sky-blue outlines, bright icon tiles and
        // one huge pixel title. Everything sits on a fullscreen overlay so the
        // game keeps showing through, just like the reference menu.
        public static readonly Color Surface = new Color(0.043f, 0.063f, 0.106f, 0.970f);
        public static readonly Color Raised = new Color(0.086f, 0.122f, 0.180f, 0.970f);
        public static readonly Color Sunken = new Color(0.024f, 0.039f, 0.070f, 0.940f);
        public static readonly Color Line = new Color(0.52f, 0.76f, 0.98f, 0.30f);
        public static readonly Color LineSoft = new Color(0.52f, 0.76f, 0.98f, 0.13f);
        public static readonly Color Ink = new Color(0.945f, 0.972f, 1f, 1f);
        public static readonly Color Muted = new Color(0.620f, 0.720f, 0.860f, 1f);
        public static readonly Color Faint = new Color(0.420f, 0.520f, 0.680f, 1f);
        public static readonly Color Hover = new Color(0.40f, 0.72f, 1f, 0.10f);
        public static readonly Color Danger = new Color(1f, 0.420f, 0.460f, 1f);
        public static readonly Color Success = new Color(0.400f, 0.880f, 0.620f, 1f);
        public static readonly Color Warning = new Color(1f, 0.780f, 0.340f, 1f);

        // Menu chrome: bright sky border for the launcher tiles.
        public static readonly Color Sky = new Color(0.440f, 0.780f, 1f, 1f);
        public static readonly Color TileFill = new Color(0.100f, 0.145f, 0.215f, 0.960f);
        public static readonly Color TileFillHover = new Color(0.150f, 0.210f, 0.300f, 0.980f);

        private static readonly Color SectionInk = new Color(0.620f, 0.840f, 1f, 1f);
        private static readonly Color SoftInk = new Color(0.820f, 0.880f, 0.960f, 1f);
        private static readonly Color ModalBg = new Color(0.055f, 0.078f, 0.125f, 1f);

        // Aliases kept for other plugins that may reference the old names
        public static readonly Color Bg = Surface;
        public static readonly Color Panel = Raised;
        public static readonly Color Panel2 = Raised;
        public static readonly Color PanelHover = Hover;
        public static readonly Color Border = Line;
        public static readonly Color Text = Ink;
        public static readonly Color Track = Line;

                                public static readonly string[] TabNames = new string[]
        {
            "Игрок", "Предметы", "NPC", "Мир", "Игра", "События", "Этажи", "Радар", "Мультиплеер", "Настройки"
        };

                                        private static readonly string[] TabDescriptions = new string[]
        {
            "Скорость, здоровье, прыжок и телепорт",
            "Инвентарь, выбор и создание предметов",
            "Управление персонажами и их спавн",
            "Освещение, карта, двери и ориентиры",
            "Жизни, таймер, тетради и статус уровня",
            "Случайные события и управление ими",
            "Переходы между этажами F1-F5 через лифт",
            "Живая мини-карта этажа с меткам и настройками",
            "Кооператив на 2 игрока: хост создаёт комнату, клиент подключается по коду",
            "Язык, оформление и пресеты"
        };

        // Vector icon set (Segoe MDL2 Assets / Segoe Fluent Icons). The old
        // 8x8 primitives stay below as a fallback for systems without them.
        private const int IcMark = 0;
        private const int IcPlayer = 1;
        private const int IcMove = 2;
        private const int IcTeleport = 3;
        private const int IcCoin = 4;
        private const int IcItems = 5;
        private const int IcSelected = 6;
        private const int IcList = 7;
        private const int IcNpc = 8;
        private const int IcMass = 9;
        private const int IcBaldi = 10;
        private const int IcActive = 11;
        private const int IcSpawn = 12;
        private const int IcWorld = 13;
        private const int IcMap = 14;
        private const int IcDoor = 15;
        private const int IcGame = 16;
        private const int IcLives = 17;
        private const int IcTime = 18;
        private const int IcLevel = 19;
        private const int IcStatus = 20;
        private const int IcEvents = 21;
        private const int IcStyle = 22;
        private const int IcPresets = 23;
        private const int IcPlugin = 24;
        private const int IcAi = 25;
        private const int IcGear = 26;
        private const int IcSearch = 27;
        private const int IcInfo = 28;
        private const int IcLog = 29;
        private const int IcFolder = 30;
        private const int IcAudio = 31;
        private const int IcLanguage = 32;
        private const int IcHelp = 33;
        private const int IcDiag = 34;
        private const int IcUp = 35;
        private const int IcRefresh = 36;
        private const int IcNote = 37;
        private const int IcClose = 38;

        private static readonly string[] IconGlyphs = new string[]
        {
            "\uE945", "\uE77B", "\uE805", "\uE8B0", "\uE735", "\uE7B8", "\uE8FB", "\uE8FD",
            "\uE716", "\uE80A", "\uE7BE", "\uE930", "\uE710", "\uE774", "\uE809", "\uE7FB",
            "\uE7FC", "\uE851", "\uE916", "\uE81E", "\uE9D9", "\uE945", "\uE790", "\uE734",
            "\uE950", "\uE950", "\uE713", "\uE721", "\uE783", "\uE8FD", "\uE8B7", "\uE8D6",
            "\uE8D2", "\uE9CE", "\uE90F", "\uE74A", "\uE72C", "\uE8F1", "\uE8BB"
        };

        private static readonly string[][] Glyphs = new string[][]
        {
            new string[] { "11110000", "10010000", "11110000", "10010000", "11110000", "10000000", "00000000", "00000000" },
            new string[] { "00111100", "01111110", "01111110", "00111100", "01111110", "11111111", "11111111", "00000000" },
            new string[] { "00011000", "00111100", "01111110", "00011000", "00011000", "00011000", "00011000", "00000000" },
            new string[] { "00111100", "01000010", "01011010", "01011010", "01000010", "00111100", "00000000", "00000000" },
            new string[] { "00111100", "01111110", "01100110", "01100110", "01111110", "00111100", "00000000", "00000000" },
            new string[] { "00000000", "01111110", "01000010", "01000010", "01000010", "01111110", "00000000", "00000000" },
            new string[] { "10000000", "11000000", "11100000", "11110000", "11111000", "11111100", "11111110", "00000000" },
            new string[] { "00000000", "11111110", "00000000", "11111110", "00000000", "11111110", "00000000", "00000000" },
            new string[] { "01001001", "11111111", "01001001", "00000000", "01001001", "11111111", "01001001", "00000000" },
            new string[] { "11011000", "11011000", "00000000", "11011000", "11011000", "00000000", "00000000", "00000000" },
            new string[] { "11111111", "10010010", "10010010", "10010010", "10010010", "11111111", "00000000", "00000000" },
            new string[] { "00000000", "00111100", "01000010", "01011010", "01000010", "00111100", "00000000", "00000000" },
            new string[] { "00011000", "00011000", "11111111", "11111111", "00011000", "00011000", "00000000", "00000000" },
            new string[] { "00111100", "01111110", "11111111", "11111111", "01111110", "00111100", "00000000", "00000000" },
            new string[] { "01111110", "01000001", "01111101", "01000001", "01111111", "00000000", "00000000", "00000000" },
            new string[] { "11111110", "10000010", "10000010", "10111110", "10000010", "11111111", "00000000", "00000000" },
            new string[] { "01111110", "10011001", "11111111", "10100101", "11111111", "01111110", "00000000", "00000000" },
            new string[] { "11000011", "11100111", "01111110", "00111100", "01111110", "11100111", "11000011", "00000000" },
            new string[] { "00111100", "01000010", "01011110", "01010100", "01000010", "00111100", "00000000", "00000000" },
            new string[] { "10000000", "10111110", "10000000", "10000000", "10000000", "10000000", "00000000", "00000000" },
            new string[] { "00000001", "00000011", "00000111", "00001111", "00011111", "00111111", "00111111", "00000000" },
            new string[] { "00011100", "00111000", "01110000", "11111110", "00111000", "00111000", "00000000", "00000000" },
            new string[] { "11111110", "01000000", "11111110", "00100000", "11111110", "00010000", "00000000", "00000000" },
            new string[] { "00111100", "01000010", "01111110", "01111110", "01011010", "01000010", "00111100", "00000000" },
            new string[] { "00111100", "01000010", "01000010", "01111110", "01000010", "01000010", "00111100", "00000000" },
            new string[] { "00111100", "01000010", "10100101", "10000001", "10111101", "10000001", "01000010", "00111100" },
            new string[] { "00100100", "01111110", "01111110", "11100111", "11100111", "01111110", "01111110", "00100100" }
        };

        public static int Tab;
        public static Rect WindowRect;
        public static bool WindowReady;
        public static bool Dragging;
        public static Vector2 DragOffset;
        public static float MenuAnim;
        public static string ItemSearch = "";
        public static ItemObject SelectedSpawnItem;
        public static Vector2[] Scrolls = new Vector2[TabNames.Length];
        private static Rect lastWorkspace;
        private static float[] lastContentH = new float[TabNames.Length];


        public static string HoverTip = "";
        public static Action PendingAction;
        public static string PendingText;

        public class Toast
        {
            public string Text;
            public float Time;
            public float MaxTime;
            public Color Color;
        }

        public static readonly List<Toast> Toasts = new List<Toast>();

        internal static float cw;
        private static float wideA;
        private static float wideB;
        private static float thirdA;
        private static float thirdB;
        private static float thirdC;

        private static Font textFont;
        private static Font semiboldFont;
        private static Font brandFont;
        private static Font iconFont;
        private static Texture2D whiteTex;
        private static Texture2D circleTex;
        private static readonly Dictionary<int, Texture2D> roundTexCache = new Dictionary<int, Texture2D>();
        private static readonly Dictionary<int, Texture2D> roundRingCache = new Dictionary<int, Texture2D>();
        private static bool stylesReady;
        private static int activeSliderId;
        private static int activeScrollbarId;
        private static float scrollbarGrabOffset;
        private static readonly Dictionary<int, float> toggleAnims = new Dictionary<int, float>();
        private static readonly CultureInfo CommaCulture = CultureInfo.GetCultureInfo("ru-RU");

        private static GUIStyle titleStyle;
        private static GUIStyle brandStyle;
        private static GUIStyle brandSubStyle;
        private static GUIStyle captionStyle;
        private static GUIStyle tabStyle;
        private static GUIStyle tabActiveStyle;
        private static GUIStyle navStyle;
        private static GUIStyle navActiveStyle;
        private static GUIStyle navIndexStyle;
        private static GUIStyle sectionStyle;
        private static GUIStyle bodyStyle;
        private static GUIStyle bodyWrapStyle;
        private static GUIStyle smallStyle;
        private static GUIStyle smallWrapStyle;
        private static GUIStyle tinyStyle;
        private static GUIStyle toggleHoverStyle;
        private static GUIStyle smallRightStyle;
        private static GUIStyle smallCenterStyle;
        private static GUIStyle valueStyle;
        private static GUIStyle statValueStyle;
        private static GUIStyle statLabelStyle;
        private static GUIStyle infoLabelStyle;
        private static GUIStyle infoValueStyle;
        private static GUIStyle infoParagraphStyle;
        private static GUIStyle buttonStyle;
        private static GUIStyle buttonAccentStyle;
        private static GUIStyle buttonDangerStyle;
        private static GUIStyle statusStyle;
        private static GUIStyle searchStyle;
        private static GUIStyle placeholderStyle;
        private static GUIStyle coordLabelStyle;
        private static GUIStyle chipStyle;
        private static GUIStyle kbdStyle;
        private static GUIStyle infoStyle;
        private static GUIStyle logStyle;
        private static GUIStyle itemNameStyle;
        private static GUIStyle itemTypeStyle;
        private static GUIStyle iconStyle;
        private static readonly Dictionary<int, GUIStyle> iconStyles = new Dictionary<int, GUIStyle>();
        private static GUIStyle toastStyle;
        private static GUIStyle closeStyle;
        private static GUIStyle modalTextStyle;
        private static GUIStyle tooltipStyle;
        private static GUIStyle pageTitleStyle;
        private static GUIStyle pageDescStyle;
        private static GUIStyle tileLabelStyle;
        private static GUIStyle tileLabelActiveStyle;
        private static GUIStyle tileKeyStyle;

        private static readonly Dictionary<string, Texture2D> pixelTexCache = new Dictionary<string, Texture2D>();

        public static readonly List<string> LogLines = new List<string>();

        public static Font TextFont
        {
            get { return textFont; }
        }

        public static void Init()
        {
            textFont = CreatePanelFont(14);
            semiboldFont = CreatePanelFont(15);
            brandFont = CreateBrandFont(26);
            iconFont = CreateIconFont(18);
            if (brandFont == null)
            {
                brandFont = semiboldFont;
            }
            if (textFont == null)
            {
                textFont = Font.CreateDynamicFontFromOSFont("Arial", 14);
            }
            if (semiboldFont == null)
            {
                semiboldFont = textFont;
            }

            whiteTex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            whiteTex.hideFlags = HideFlags.HideAndDontSave;
            whiteTex.SetPixel(0, 0, Color.white);
            whiteTex.Apply();
            whiteTex.filterMode = FilterMode.Point;

            circleTex = CreateCircleTexture(32);

            LogLines.Add(CheatLoc.T("> FunCheat готов к работе"));
        }

        // Выбирает первый реально установленный шрифт из списка предпочтений.
        // На Windows это Segoe UI/Georgia, на macOS — Helvetica/...Apple...,
        // на Linux — DejaVu/Liberation/Ubuntu/Noto. Если перечисление имён
        // недоступно (старый Unity), отдаём Unity весь список — он сам сделает
        // фолбэк через динамический шрифт.
        private static Font PickFont(string[] preferred, int size)
        {
            try
            {
                string[] installed = Font.GetOSInstalledFontNames();
                if (installed != null && installed.Length > 0)
                {
                    for (int i = 0; i < preferred.Length; i++)
                    {
                        for (int j = 0; j < installed.Length; j++)
                        {
                            if (string.Equals(installed[j], preferred[i],
                                StringComparison.OrdinalIgnoreCase))
                            {
                                Font found = Font.CreateDynamicFontFromOSFont(installed[j], size);
                                if (found != null) return found;
                            }
                        }
                    }
                }
            }
            catch
            {
                // GetOSInstalledFontNames отсутствует или упал — используем список как есть.
            }
            try
            {
                return Font.CreateDynamicFontFromOSFont(preferred, size);
            }
            catch
            {
                return null;
            }
        }

        private static Font CreateBrandFont(int size)
        {
            return PickFont(new string[]
            {
                "Georgia", "Cambria", "Times New Roman", "Times",
                "Liberation Serif", "DejaVu Serif", "Noto Serif",
                "Helvetica Neue", "Helvetica"
            }, size);
        }

        private static Font CreateIconFont(int size)
        {
            // Иконки чита используют PUA-символы Segoe; на Linux/macOS их нет,
            // поэтому добавляем символные шрифты этих ОС. Если ни одного нет,
            // Unity покажет квадратики только на иконках — текстовые подписи целы.
            return PickFont(new string[]
            {
                "Segoe Fluent Icons", "Segoe MDL2 Assets", "Segoe UI Symbol",
                "Apple Symbols", "Noto Sans Symbols 2", "Noto Sans Symbols",
                "Symbols Nerd Font", "DejaVu Sans"
            }, size);
        }

        public static void RebuildFonts()
        {
            // Init() creates the first font pair; later language changes may need
            // a CJK-capable family instead of Segoe UI.
            if (whiteTex == null)
            {
                return;
            }
            if (textFont != null)
            {
                UnityEngine.Object.Destroy(textFont);
            }
            if (semiboldFont != null && semiboldFont != textFont)
            {
                UnityEngine.Object.Destroy(semiboldFont);
            }
            if (brandFont != null && brandFont != textFont && brandFont != semiboldFont)
            {
                UnityEngine.Object.Destroy(brandFont);
            }
            textFont = CreatePanelFont(14);
            semiboldFont = CreatePanelFont(15);
            brandFont = CreateBrandFont(26);
            if (iconFont == null)
            {
                iconFont = CreateIconFont(18);
            }
            if (textFont == null)
            {
                textFont = Font.CreateDynamicFontFromOSFont("Arial", 14);
            }
            if (semiboldFont == null)
            {
                semiboldFont = textFont;
            }
            if (brandFont == null)
            {
                brandFont = semiboldFont;
            }
            stylesReady = false;
            // OnGUI calls EnsureStyles later. Never touch GUI.skin outside OnGUI.
        }

        private static Font CreatePanelFont(int size)
        {
            string[] names;
            if (CheatLoc.NeedsCjkFont)
            {
                string code = CheatLoc.Current.Code;
                if (code == "ja")
                {
                    names = new string[]
                    {
                        // Windows
                        "Yu Gothic UI", "Yu Gothic", "Meiryo UI", "Meiryo", "MS Gothic",
                        // macOS
                        "Hiragino Kaku Gothic ProN", "Hiragino Sans",
                        // Linux
                        "Noto Sans CJK JP", "Noto Sans JP", "TakaoPGothic", "IPAGothic", "VL Gothic",
                        // общие
                        "Arial Unicode MS", "Segoe UI", "Arial", "DejaVu Sans"
                    };
                }
                else if (code == "ko")
                {
                    names = new string[]
                    {
                        // Windows
                        "Malgun Gothic", "Gulim",
                        // macOS
                        "Apple SD Gothic Neo", "AppleGothic",
                        // Linux
                        "Noto Sans CJK KR", "Noto Sans KR", "NanumGothic", "Baekmuk Gulim",
                        // общие
                        "Arial Unicode MS", "Segoe UI", "Arial", "DejaVu Sans"
                    };
                }
                else
                {
                    names = new string[]
                    {
                        // Windows
                        "Microsoft YaHei UI", "Microsoft YaHei", "SimHei",
                        // macOS
                        "PingFang SC", "Heiti SC",
                        // Linux
                        "Noto Sans CJK SC", "Noto Sans SC", "WenQuanYi Micro Hei",
                        "WenQuanYi Zen Hei", "Droid Sans Fallback",
                        // общие
                        "Arial Unicode MS", "Segoe UI", "Arial", "DejaVu Sans"
                    };
                }
            }
            else
            {
                names = new string[]
                {
                    // Windows
                    "Segoe UI", "Tahoma", "Arial",
                    // Linux (GNOME/Ubuntu/Fedora)
                    "Ubuntu", "Cantarell", "DejaVu Sans", "Liberation Sans",
                    "Noto Sans", "Noto Sans UI",
                    // macOS
                    ".SF NS Text", "Helvetica Neue", "Helvetica",
                    // общий юникод
                    "Arial Unicode MS"
                };
            }
            return PickFont(names, size);
        }

        public static void ClearInput()
        {
            Dragging = false;
            activeSliderId = 0;
            activeScrollbarId = 0;
            GUIUtility.hotControl = 0;
            GUIUtility.keyboardControl = 0;
        }

        public static void ClearFocus()
        {
            GUIUtility.keyboardControl = 0;
        }

        public static void ResetAnim()
        {
            MenuAnim = 0f;
            ClearInput();
        }

        // ---------------------------------------------------------------- styles

        public static void EnsureStyles()
        {
            if (stylesReady) return;

            if (textFont == null) textFont = GUI.skin.font;
            if (semiboldFont == null) semiboldFont = textFont;
            if (brandFont == null) brandFont = semiboldFont;
            if (iconFont == null) iconFont = CreateIconFont(18);

            titleStyle = MakeLabel(22, FontStyle.Bold, Ink, TextAnchor.MiddleLeft, semiboldFont);
            brandStyle = MakeLabel(26, FontStyle.Bold, Ink, TextAnchor.MiddleLeft, brandFont);
            brandSubStyle = MakeLabel(10, FontStyle.Normal, Muted, TextAnchor.MiddleLeft, textFont);
            captionStyle = MakeLabel(11, FontStyle.Normal, Faint, TextAnchor.MiddleLeft, textFont);
            tabStyle = MakeLabel(14, FontStyle.Normal, Muted, TextAnchor.MiddleLeft, textFont);
            tabActiveStyle = MakeLabel(14, FontStyle.Bold, Ink, TextAnchor.MiddleLeft, semiboldFont);
            navStyle = MakeLabel(14, FontStyle.Normal, Muted, TextAnchor.MiddleLeft, textFont);
            navActiveStyle = MakeLabel(14, FontStyle.Bold, Ink, TextAnchor.MiddleLeft, semiboldFont);
            navIndexStyle = MakeLabel(10, FontStyle.Bold, Faint, TextAnchor.MiddleCenter, semiboldFont);
            sectionStyle = MakeLabel(12, FontStyle.Bold, SectionInk, TextAnchor.MiddleLeft, semiboldFont);
            bodyStyle = MakeLabel(14, FontStyle.Normal, Ink, TextAnchor.MiddleLeft, textFont);
            bodyWrapStyle = MakeLabel(13, FontStyle.Normal, Ink, TextAnchor.UpperLeft, textFont);
            bodyWrapStyle.wordWrap = true;
            smallStyle = MakeLabel(13, FontStyle.Normal, Muted, TextAnchor.MiddleLeft, textFont);
            smallWrapStyle = MakeLabel(12, FontStyle.Normal, Muted, TextAnchor.UpperLeft, textFont);
            smallWrapStyle.wordWrap = true;
            tinyStyle = MakeLabel(12, FontStyle.Normal, Faint, TextAnchor.MiddleLeft, textFont);
            toggleHoverStyle = MakeLabel(14, FontStyle.Normal, Ink, TextAnchor.MiddleLeft, textFont);
            smallRightStyle = MakeLabel(12, FontStyle.Normal, Muted, TextAnchor.MiddleRight, textFont);
            smallCenterStyle = MakeLabel(12, FontStyle.Normal, Muted, TextAnchor.MiddleCenter, textFont);
            valueStyle = MakeLabel(14, FontStyle.Bold, Ink, TextAnchor.MiddleRight, semiboldFont);
            statValueStyle = MakeLabel(13, FontStyle.Bold, Ink, TextAnchor.MiddleRight, semiboldFont);
            statLabelStyle = MakeLabel(13, FontStyle.Normal, Muted, TextAnchor.MiddleLeft, textFont);
            infoLabelStyle = MakeLabel(13, FontStyle.Normal, Muted, TextAnchor.MiddleLeft, textFont);
            infoValueStyle = MakeLabel(13, FontStyle.Normal, Ink, TextAnchor.MiddleRight, textFont);
            infoParagraphStyle = MakeLabel(12, FontStyle.Normal, SoftInk, TextAnchor.UpperLeft, textFont);
            infoParagraphStyle.wordWrap = true;
            infoStyle = MakeLabel(13, FontStyle.Normal, Ink, TextAnchor.MiddleLeft, textFont);
            buttonStyle = MakeLabel(13, FontStyle.Bold, Ink, TextAnchor.MiddleCenter, semiboldFont);
            buttonAccentStyle = MakeLabel(13, FontStyle.Bold, CheatState.Accent, TextAnchor.MiddleCenter, semiboldFont);
            buttonDangerStyle = MakeLabel(13, FontStyle.Bold, Danger, TextAnchor.MiddleCenter, semiboldFont);
            statusStyle = MakeLabel(11, FontStyle.Bold, Muted, TextAnchor.MiddleCenter, semiboldFont);
            chipStyle = MakeLabel(11, FontStyle.Bold, Muted, TextAnchor.MiddleLeft, semiboldFont);
            kbdStyle = MakeLabel(10, FontStyle.Bold, Muted, TextAnchor.MiddleCenter, semiboldFont);
            logStyle = MakeLabel(12, FontStyle.Normal, Muted, TextAnchor.MiddleLeft, textFont);
            itemNameStyle = MakeLabel(13, FontStyle.Normal, Ink, TextAnchor.MiddleLeft, textFont);
            itemTypeStyle = MakeLabel(11, FontStyle.Normal, Faint, TextAnchor.MiddleLeft, textFont);
            toastStyle = MakeLabel(13, FontStyle.Normal, Ink, TextAnchor.MiddleLeft, textFont);
            closeStyle = MakeLabel(18, FontStyle.Normal, Muted, TextAnchor.MiddleCenter, semiboldFont);
            modalTextStyle = MakeLabel(14, FontStyle.Normal, Ink, TextAnchor.UpperLeft, textFont);
            modalTextStyle.wordWrap = true;
            tooltipStyle = MakeLabel(13, FontStyle.Normal, Ink, TextAnchor.MiddleLeft, textFont);
            placeholderStyle = MakeLabel(14, FontStyle.Normal, Faint, TextAnchor.MiddleLeft, textFont);
            coordLabelStyle = MakeLabel(11, FontStyle.Bold, Muted, TextAnchor.MiddleCenter, semiboldFont);
            pageTitleStyle = MakeLabel(32, FontStyle.Bold, Ink, TextAnchor.MiddleCenter, semiboldFont);
            pageDescStyle = MakeLabel(13, FontStyle.Normal, Muted, TextAnchor.MiddleCenter, textFont);
            tileLabelStyle = MakeLabel(12, FontStyle.Normal, Muted, TextAnchor.MiddleCenter, textFont);
            tileLabelActiveStyle = MakeLabel(12, FontStyle.Bold, Ink, TextAnchor.MiddleCenter, semiboldFont);
            tileKeyStyle = MakeLabel(10, FontStyle.Bold, Faint, TextAnchor.MiddleCenter, semiboldFont);

            iconStyle = new GUIStyle();
            iconStyle.font = iconFont;
            iconStyle.fontSize = 16;
            iconStyle.fontStyle = FontStyle.Normal;
            iconStyle.normal.textColor = Ink;
            iconStyle.alignment = TextAnchor.MiddleCenter;
            iconStyle.wordWrap = false;
            iconStyle.clipping = TextClipping.Overflow;
            iconStyle.padding = new RectOffset(0, 0, 0, 0);
            iconStyle.margin = new RectOffset(0, 0, 0, 0);
            iconStyles.Clear();
            iconStyles[16] = iconStyle;

            searchStyle = new GUIStyle();
            searchStyle.font = textFont;
            searchStyle.fontSize = 14;
            searchStyle.normal.textColor = Ink;
            searchStyle.alignment = TextAnchor.MiddleLeft;
            searchStyle.clipping = TextClipping.Clip;
            searchStyle.padding = new RectOffset(0, 0, 0, 0);
            searchStyle.margin = new RectOffset(0, 0, 0, 0);
            searchStyle.border = new RectOffset(0, 0, 0, 0);
            searchStyle.normal.background = null;

            stylesReady = true;
        }

        private static GUIStyle MakeLabel(int size, FontStyle fs, Color color, TextAnchor anchor, Font font)
        {
            GUIStyle s = new GUIStyle();
            s.font = font;
            s.fontSize = size;
            s.fontStyle = fs;
            s.normal.textColor = color;
            s.alignment = anchor;
            s.wordWrap = false;
            s.clipping = TextClipping.Clip;
            s.padding = new RectOffset(0, 0, 0, 0);
            s.margin = new RectOffset(0, 0, 0, 0);
            return s;
        }

        // ---------------------------------------------------------------- frame

        public static void Draw()
        {
            EnsureStyles();
            // Dev Mode (F4): тот же чит, но со своими вкладками и контентом.
            // Рисуется только при открытом Dev Mode, иначе — ноль затрат.
            if (DevState.Enabled)
            {
                DrawDevMode();
                return;
            }
            if (Tab < 0 || Tab >= TabNames.Length) Tab = 0;
            // Handle the wheel before any ScrollView sees it. Doing it inside
            // the workspace made IMGUI abort the pass before the scroll offset
            // could be stored, so the menu ignored the mouse wheel entirely.
            if (Event.current != null && Event.current.type == EventType.ScrollWheel &&
                PendingAction == null && lastWorkspace.width > 0f &&
                lastWorkspace.Contains(Event.current.mousePosition))
            {
                Vector2 wheel = Scrolls[Tab];
                wheel.x = 0f;
                wheel.y = Mathf.Max(0f, wheel.y + Event.current.delta.y * 36f);
                Scrolls[Tab] = wheel;
                Event.current.Use();
                return;
            }
            buttonAccentStyle.normal.textColor = CheatState.Accent;
            valueStyle.normal.textColor = Ink;

            MenuAnim = Mathf.MoveTowards(MenuAnim, 1f, Time.unscaledDeltaTime * 9f);
            float w = Screen.width;
            float h = Screen.height;
            WindowRect = new Rect(0f, 0f, w, h);
            WindowReady = true;

            // PineDebug-style fullscreen overlay: the school stays visible
            // behind the tinted glass, with darker bands top and bottom.
            GUI.color = new Color(0.010f, 0.022f, 0.048f, 0.88f * MenuAnim);
            GUI.DrawTexture(new Rect(0f, 0f, w, h), whiteTex);
            GUI.color = Color.white;
            Fill(new Rect(0f, 0f, w, Mathf.Max(90f, h * 0.16f)), new Color(0.02f, 0.05f, 0.11f, 0.34f * MenuAnim));
            Fill(new Rect(0f, h - Mathf.Max(70f, h * 0.12f), w, Mathf.Max(70f, h * 0.12f)),
                new Color(0.02f, 0.05f, 0.11f, 0.30f * MenuAnim));
            HoverTip = "";

            if (PendingAction != null)
            {
                DrawModal();
                GUI.color = Color.white;
                return;
            }

            float s = UiScale();
            float headerH = 52f * s;
            Rect header = new Rect(0f, 14f * s, w, headerH);
            DrawHeader(header, s);

            float tile = Mathf.Round(92f * s);
            float gap = Mathf.Round(10f * s);
            float gridW = tile * 5f + gap * 4f;
            float gridTop = header.yMax + 10f * s;
            float gridH = tile * 2f + gap;
            DrawTabs(new Rect((w - gridW) * 0.5f, gridTop, gridW, gridH), tile, gap, s);

            float tight = Mathf.Clamp(s, 0.84f, 1f);
            float catTop = gridTop + gridH + 8f * tight;
            float catH = 54f * tight;
            DrawCategory(new Rect(0f, catTop, w, catH));

            float footerH = Mathf.Round(34f * Mathf.Max(0.9f, s));
            float contentTop = catTop + catH + 4f * tight;
            float contentBottom = h - footerH - 8f;
            float contentW = Mathf.Min(w - 40f, 1560f * Mathf.Max(0.95f, s));
            Rect content = new Rect((w - contentW) * 0.5f, contentTop, contentW,
                Mathf.Max(120f, contentBottom - contentTop));
            bool showInfo = content.width >= 1120f;
            float gap2 = 14f * tight;
            Rect info = showInfo
                ? new Rect(content.xMax - InfoW - gap2, content.y, InfoW, content.height)
                : new Rect(content.xMax, content.y, 0f, 0f);
            Rect main = new Rect(content.x, content.y,
                showInfo ? info.x - gap2 - content.x : content.width, content.height);
            Rect workspace = new Rect(main.x + 12f, main.y + 12f,
                Mathf.Max(60f, main.width - 24f), Mathf.Max(40f, main.height - 24f));

            RoundRect(new Rect(main.x + 2f, main.y + 4f, main.width, main.height), 16f, new Color(0f, 0f, 0f, 0.28f));
            RoundRect(main, 16f, new Color(Surface.r, Surface.g, Surface.b, 0.84f));
            RoundRectOutline(main, 16f, Line, 1f);

            DrawContent(workspace);
            if (showInfo) DrawInfoPanel(info);
            DrawFooter(new Rect(0f, h - footerH, w, footerH), s);
            DrawTooltip();

            GUI.color = Color.white;
        }

        // ============================ DEV MODE (F4) ============================
        // Полноэкранный экран в стиле меню чита: тонированный фон, пиксельный
        // заголовок, плитки вкладок, панель контента и футер. Отличие от меню F3
        // только в контенте — его рисует DevOverlay.
        private static Rect devWorkspace;

        private static void DrawDevMode()
        {
            Event e = Event.current;
            float w = Screen.width;
            float h = Screen.height;
            WindowRect = new Rect(0f, 0f, w, h);
            WindowReady = true;

            // Колесо мыши обрабатываем до ScrollView — как в обычном меню.
            if (e.type == EventType.ScrollWheel && devWorkspace.width > 0f &&
                devWorkspace.Contains(e.mousePosition))
            {
                Vector2 wheel = DevOverlay.Scroll;
                wheel.x = 0f;
                wheel.y = Mathf.Max(0f, wheel.y + e.delta.y * 36f);
                DevOverlay.Scroll = wheel;
                e.Use();
                return;
            }

            // Тот же «стеклянный» фон, что и в меню чита, но чуть прозрачнее:
            // Dev Mode открыт поверх живой сцены.
            GUI.color = new Color(0.010f, 0.022f, 0.048f, 0.80f);
            GUI.DrawTexture(new Rect(0f, 0f, w, h), whiteTex);
            GUI.color = Color.white;
            Fill(new Rect(0f, 0f, w, Mathf.Max(90f, h * 0.16f)), new Color(0.02f, 0.05f, 0.11f, 0.34f));
            Fill(new Rect(0f, h - Mathf.Max(70f, h * 0.12f), w, Mathf.Max(70f, h * 0.12f)),
                new Color(0.02f, 0.05f, 0.11f, 0.30f));
            HoverTip = "";

            float s = UiScale();
            float headerH = 52f * s;
            Rect header = new Rect(0f, 14f * s, w, headerH);

            int pscale = Mathf.Max(3, Mathf.RoundToInt(6f * s));
            PixelTitle(header, "DEV MODE", pscale,
                new Color(0.97f, 0.99f, 1f, 1f), new Color(0.36f, 0.72f, 1f, 0.96f));

            // Кнопка закрытия — ровно как в шапке чита.
            float closeS = Mathf.Round(32f * s);
            Rect close = new Rect(header.xMax - 16f - closeS,
                header.y + (header.height - closeS) * 0.5f, closeS, closeS);
            bool overClose = close.Contains(e.mousePosition);
            if (overClose)
            {
                RoundRect(close, 8f, Tint(Danger, 0.18f));
                RoundRectOutline(close, 8f, Tint(Danger, 0.55f), 1f);
            }
            Icon(new Rect(close.x + closeS * 0.22f, close.y + closeS * 0.22f,
                closeS * 0.56f, closeS * 0.56f), IcClose, overClose ? Danger : Muted,
                Mathf.Round(closeS * 0.44f));
            if (e.type == EventType.MouseDown && e.button == 0 && overClose)
            {
                ClearFocus();
                e.Use();
                DevState.CloseRequested = true;
            }

            // Чип слева — счётчик журнала, как чип «АКТИВНО» в меню.
            string logText = "LOG " + Num(DevState.Log.Count, "00");
            float chipH = 26f;
            Rect logChip = new Rect(20f, header.y + (header.height - chipH) * 0.5f,
                chipStyle.CalcSize(new GUIContent(logText)).x + 34f, chipH);
            bool hasLog = DevState.Log.Count > 0;
            RoundRect(logChip, 13f, hasLog ? Tint(Sky, 0.14f) : new Color(1f, 1f, 1f, 0.04f));
            RoundRectOutline(logChip, 13f, hasLog ? Tint(Sky, 0.55f) : Line, 1f);
            Circle(new Rect(logChip.x + 10f, logChip.y + 10f, 6f, 6f), hasLog ? Sky : Faint);
            chipStyle.normal.textColor = hasLog ? Sky : Muted;
            GUI.Label(new Rect(logChip.x + 22f, logChip.y, logChip.width - 30f, chipH),
                logText, chipStyle);
            chipStyle.normal.textColor = Muted;

            // Плитки вкладок — тот же стиль glossy-плиток, что и в меню чита.
            float tile = Mathf.Round(84f * s);
            float gap = Mathf.Round(10f * s);
            int tabCount = DevState.TabNames.Length;
            float gridW = tile * tabCount + gap * (tabCount - 1);
            float gridTop = header.yMax + 8f * s;
            DrawDevTabs(new Rect((w - gridW) * 0.5f, gridTop, gridW, tile), tile, gap);

            // Название вкладки и описание — как DrawCategory.
            float catTop = gridTop + tile + 8f;
            float catH = 46f;
            string title = Fit(DevState.TabNames[DevState.Tab], pageTitleStyle, w - 40f);
            Rect nameRect = new Rect(0f, catTop, w, Mathf.Max(20f, catH - 16f));
            Color oldColor = GUI.color;
            GUI.color = new Color(0.10f, 0.32f, 0.62f, 0.90f);
            GUI.Label(new Rect(nameRect.x + 2f, nameRect.y + 2f, nameRect.width, nameRect.height),
                title, pageTitleStyle);
            GUI.color = oldColor;
            GUI.Label(nameRect, title, pageTitleStyle);
            GUI.Label(new Rect(0f, catTop + nameRect.height - 2f, w, 18f),
                Fit(DevState.TabDesc[DevState.Tab], pageDescStyle, w - 40f), pageDescStyle);

            // Панель контента — как в меню чита.
            float footerH = Mathf.Round(34f * Mathf.Max(0.9f, s));
            float contentTop = catTop + catH + 4f;
            float contentBottom = h - footerH - 8f;
            float contentW = Mathf.Min(w - 40f, 1560f * Mathf.Max(0.95f, s));
            Rect main = new Rect((w - contentW) * 0.5f, contentTop, contentW,
                Mathf.Max(120f, contentBottom - contentTop));
            RoundRect(new Rect(main.x + 2f, main.y + 4f, main.width, main.height), 16f,
                new Color(0f, 0f, 0f, 0.28f));
            RoundRect(main, 16f, new Color(Surface.r, Surface.g, Surface.b, 0.84f));
            RoundRectOutline(main, 16f, Line, 1f);
            devWorkspace = new Rect(main.x + 12f, main.y + 12f,
                Mathf.Max(60f, main.width - 24f), Mathf.Max(40f, main.height - 24f));

            // Ширины контента для контролов — как в DrawContent.
            cw = Mathf.Max(120f, devWorkspace.width - ScrollReserve);
            float total2 = cw - Inset * 2f - 8f;
            wideA = total2 * 0.62f;
            wideB = total2 - wideA;
            float total3 = cw - Inset * 2f - 16f;
            thirdA = total3 * 0.42f;
            thirdB = total3 * 0.30f;
            thirdC = total3 - thirdA - thirdB;

            DevOverlay.DrawContent(devWorkspace);

            DrawDevFooter(new Rect(0f, h - footerH, w, footerH), s);
            DrawTooltip();
            GUI.color = Color.white;
        }

        private static void DrawDevTabs(Rect grid, float tile, float gap)
        {
            Event e = Event.current;
            Vector2 mouse = e.mousePosition;
            for (int i = 0; i < DevState.TabNames.Length; i++)
            {
                Rect r = new Rect(grid.x + i * (tile + gap), grid.y, tile, tile);
                bool selected = DevState.Tab == i;
                bool hover = r.Contains(mouse);
                if (selected)
                {
                    RoundRect(new Rect(r.x - 3f, r.y - 3f, r.width + 6f, r.height + 6f), 17f, Tint(Sky, 0.20f));
                    RoundRect(r, 14f, Tint(Sky, 0.22f));
                    RoundRectOutline(r, 14f, Sky, 2f);
                }
                else
                {
                    if (hover) RoundRect(new Rect(r.x - 2f, r.y - 2f, r.width + 4f, r.height + 4f), 16f, Tint(Sky, 0.12f));
                    RoundRect(r, 14f, hover ? TileFillHover : TileFill);
                    RoundRectOutline(r, 14f, hover ? Tint(Sky, 0.75f) : Line, hover ? 2f : 1f);
                }
                Fill(new Rect(r.x + 14f, r.y + 4f, r.width - 28f, 1f),
                    new Color(1f, 1f, 1f, selected || hover ? 0.22f : 0.10f));

                GUIStyle labelStyle = selected ? tileLabelActiveStyle : tileLabelStyle;
                GUI.Label(new Rect(r.x + 4f, r.y + (tile - 22f) * 0.5f, tile - 8f, 22f),
                    Fit(CheatLoc.T(DevState.TabNames[i]), labelStyle, tile - 12f), labelStyle);

                Rect key = new Rect(r.x + 6f, r.y + 6f, 18f, 16f);
                RoundRect(key, 5f, selected ? Tint(Sky, 0.30f) : new Color(0f, 0f, 0f, 0.22f));
                tileKeyStyle.normal.textColor = selected ? Ink : Faint;
                GUI.Label(key, Num(i + 1), tileKeyStyle);

                if (e.type == EventType.MouseDown && e.button == 0 && hover)
                {
                    ClearFocus();
                    DevState.Tab = i;
                    DevOverlay.Scroll = Vector2.zero;
                    e.Use();
                }
            }
        }

        private static void DrawDevFooter(Rect footer, float s)
        {
            float pad = 24f;
            Fill(new Rect(pad, footer.y, footer.width - pad * 2f, 1f), LineSoft);
            float mid = footer.y + (footer.height - 16f) * 0.5f;

            Circle(new Rect(footer.x + pad, footer.y + (footer.height - 6f) * 0.5f, 6f, 6f), Success);
            GUI.Label(new Rect(footer.x + pad + 12f, footer.y, 220f, footer.height),
                "DEV MODE", captionStyle);

            if (footer.width >= 760f)
            {
                string closeWord = "закрыть";
                string tabsWord = "вкладки";
                float w1 = kbdStyle.CalcSize(new GUIContent("F4")).x + 14f;
                float w2 = kbdStyle.CalcSize(new GUIContent("1-8")).x + 14f;
                float mw = captionStyle.CalcSize(new GUIContent(closeWord)).x;
                float tw = captionStyle.CalcSize(new GUIContent(tabsWord)).x;
                float total = w1 + 5f + mw + 14f + w2 + 5f + tw;
                float x = footer.x + (footer.width - total) * 0.5f;
                x = DrawKeyHint(x, mid, "F4", w1);
                x += 5f;
                GUI.Label(new Rect(x, footer.y, mw + 2f, footer.height), closeWord, captionStyle);
                x += mw + 14f;
                x = DrawKeyHint(x, mid, "1-8", w2);
                x += 5f;
                GUI.Label(new Rect(x, footer.y, tw + 2f, footer.height), tabsWord, captionStyle);
            }

            string right = "v" + CheatState.Version + "  //  DEV";
            TextAnchor oldAnchor = captionStyle.alignment;
            captionStyle.alignment = TextAnchor.MiddleRight;
            GUI.Label(new Rect(footer.xMax - pad - 300f, footer.y, 300f, footer.height),
                Fit(right, captionStyle, 300f), captionStyle);
            captionStyle.alignment = oldAnchor;
        }

        private static float UiScale()
        {
            return Mathf.Clamp(Mathf.Min(Screen.width / 1920f, Screen.height / 1080f), 0.70f, 1.25f);
        }

        // White pixel face over a blue outline and a hard offset shadow,
        // the same layered look as the PINEDEBUG title.
        private static void PixelTitle(Rect area, string text, int scale, Color fill, Color glow)
        {
            if (string.IsNullOrEmpty(text)) return;
            string key = text + "|" + scale;
            Texture2D tex;
            if (!pixelTexCache.TryGetValue(key, out tex) || tex == null)
            {
                int tw = Mathf.Max(1, PixelFont.Measure(text, scale));
                int th = 7 * scale;
                Color32[] px = new Color32[tw * th];
                PixelFont.Draw(px, tw, th, text, new Color32(255, 255, 255, 255), 0, 0, scale, false);
                tex = new Texture2D(tw, th, TextureFormat.RGBA32, false);
                tex.hideFlags = HideFlags.HideAndDontSave;
                tex.filterMode = FilterMode.Point;
                tex.wrapMode = TextureWrapMode.Clamp;
                tex.SetPixels32(px);
                tex.Apply();
                pixelTexCache[key] = tex;
            }
            float x = Mathf.Round(area.x + (area.width - tex.width) * 0.5f);
            float y = Mathf.Round(area.y + (area.height - tex.height) * 0.5f);
            float o = Mathf.Max(1f, Mathf.Round(scale * 0.5f));
            Color old = GUI.color;
            GUI.color = new Color(0.012f, 0.030f, 0.080f, 0.92f * fill.a);
            GUI.DrawTexture(new Rect(x + o * 2f, y + o * 3f, tex.width, tex.height), tex);
            GUI.color = glow;
            GUI.DrawTexture(new Rect(x - o, y, tex.width, tex.height), tex);
            GUI.DrawTexture(new Rect(x + o, y, tex.width, tex.height), tex);
            GUI.DrawTexture(new Rect(x, y - o, tex.width, tex.height), tex);
            GUI.DrawTexture(new Rect(x, y + o, tex.width, tex.height), tex);
            GUI.color = fill;
            GUI.DrawTexture(new Rect(x, y, tex.width, tex.height), tex);
            GUI.color = old;
        }

        private static void DrawHeader(Rect header, float s)
        {
            Event e = Event.current;
            Vector2 mouse = e.mousePosition;

            int pscale = Mathf.Max(3, Mathf.RoundToInt(6f * s));
            PixelTitle(header, "FUNCHEAT", pscale, new Color(0.97f, 0.99f, 1f, MenuAnim),
                new Color(0.36f, 0.72f, 1f, 0.96f * MenuAnim));

            float closeS = Mathf.Round(32f * s);
            Rect close = new Rect(header.xMax - 16f - closeS, header.y + (header.height - closeS) * 0.5f, closeS, closeS);
            bool overClose = close.Contains(mouse);
            if (overClose)
            {
                RoundRect(close, 8f, Tint(Danger, 0.18f));
                RoundRectOutline(close, 8f, Tint(Danger, 0.55f), 1f);
            }
            Icon(new Rect(close.x + closeS * 0.22f, close.y + closeS * 0.22f, closeS * 0.56f, closeS * 0.56f),
                IcClose, overClose ? Danger : Muted, Mathf.Round(closeS * 0.44f));

            // Active count on the left, echoing the status label in the corner
            // of the reference launcher.
            int active = CheatState.ActiveCheatCount();
            string activeText = CheatLoc.T("АКТИВНО ") + Num(active, "00");
            float chipH = 26f;
            Rect activeChip = new Rect(20f, header.y + (header.height - chipH) * 0.5f,
                chipStyle.CalcSize(new GUIContent(activeText)).x + 34f, chipH);
            RoundRect(activeChip, 13f, active > 0 ? Tint(Sky, 0.14f) : new Color(1f, 1f, 1f, 0.04f));
            RoundRectOutline(activeChip, 13f, active > 0 ? Tint(Sky, 0.55f) : Line, 1f);
            Circle(new Rect(activeChip.x + 10f, activeChip.y + 10f, 6f, 6f), active > 0 ? Sky : Faint);
            chipStyle.normal.textColor = active > 0 ? Sky : Muted;
            GUI.Label(new Rect(activeChip.x + 22f, activeChip.y, activeChip.width - 30f, chipH), activeText, chipStyle);
            chipStyle.normal.textColor = Muted;

            // Time scale reminder appears only while the game speed is altered.
            bool altered = Mathf.Abs(CheatState.TimeScale - 1f) > 0.001f;
            if (altered)
            {
                string timeText = CheatLoc.T("ВРЕМЯ") + " " + Num(CheatState.TimeScale, "0.00");
                Rect timeChip = new Rect(activeChip.xMax + 8f, activeChip.y,
                    chipStyle.CalcSize(new GUIContent(timeText)).x + 22f, chipH);
                RoundRect(timeChip, 13f, Tint(CheatState.Accent, 0.14f));
                RoundRectOutline(timeChip, 13f, Tint(CheatState.Accent, 0.55f), 1f);
                chipStyle.normal.textColor = CheatState.Accent;
                GUI.Label(new Rect(timeChip.x + 11f, timeChip.y, timeChip.width - 18f, chipH), timeText, chipStyle);
                chipStyle.normal.textColor = Muted;
            }

            if (e.type == EventType.MouseDown && e.button == 0 && overClose)
            {
                ClearFocus();
                e.Use();
                CheatState.CloseRequested = true;
            }
        }

        // 4x2 launcher grid of glossy tiles; the selected tile gets the bright
        // sky-blue frame from the reference mod menu.
        private static void DrawTabs(Rect grid, float tile, float gap, float s)
        {
            Event e = Event.current;
            Vector2 mouse = e.mousePosition;
            for (int i = 0; i < TabNames.Length; i++)
            {
                int col = i % 5;
                int row = i / 5;
                Rect r = new Rect(grid.x + col * (tile + gap), grid.y + row * (tile + gap), tile, tile);
                bool selected = Tab == i;
                bool hover = r.Contains(mouse);
                if (selected)
                {
                    RoundRect(new Rect(r.x - 3f, r.y - 3f, r.width + 6f, r.height + 6f), 17f, Tint(Sky, 0.20f));
                    RoundRect(r, 14f, Tint(Sky, 0.22f));
                    RoundRectOutline(r, 14f, Sky, 2f);
                }
                else
                {
                    if (hover) RoundRect(new Rect(r.x - 2f, r.y - 2f, r.width + 4f, r.height + 4f), 16f, Tint(Sky, 0.12f));
                    RoundRect(r, 14f, hover ? TileFillHover : TileFill);
                    RoundRectOutline(r, 14f, hover ? Tint(Sky, 0.75f) : Line, hover ? 2f : 1f);
                }
                // Thin glossy strip along the top of the tile.
                Fill(new Rect(r.x + 14f, r.y + 4f, r.width - 28f, 1f), new Color(1f, 1f, 1f, selected || hover ? 0.22f : 0.10f));

                float iconSize = Mathf.Round(tile * 0.42f);
                Rect iconRect = new Rect(r.x + (tile - iconSize) * 0.5f, r.y + tile * 0.17f, iconSize, iconSize);
                Icon(iconRect, TabIcon(i), selected ? Ink : (hover ? Sky : Muted), iconSize * 0.9f);

                GUIStyle labelStyle = selected ? tileLabelActiveStyle : tileLabelStyle;
                GUI.Label(new Rect(r.x + 4f, r.y + tile - 30f, tile - 8f, 22f),
                    Fit(CheatLoc.T(TabNames[i]), labelStyle, tile - 12f), labelStyle);

                Rect key = new Rect(r.x + 6f, r.y + 6f, 18f, 16f);
                RoundRect(key, 5f, selected ? Tint(Sky, 0.30f) : new Color(0f, 0f, 0f, 0.22f));
                tileKeyStyle.normal.textColor = selected ? Ink : Faint;
                GUI.Label(key, Num(i + 1), tileKeyStyle);

                if (e.type == EventType.MouseDown && e.button == 0 && hover)
                {
                    ClearFocus();
                    Tab = i;
                    e.Use();
                }
            }
        }

        private static void DrawCategory(Rect area)
        {
            string title = Fit(CheatLoc.T(TabNames[Tab]), pageTitleStyle, area.width - 24f);
            float nameH = Mathf.Max(20f, area.height - 18f);
            Rect nameRect = new Rect(area.x, area.y, area.width, nameH);
            Color old = GUI.color;
            GUI.color = new Color(0.10f, 0.32f, 0.62f, 0.90f);
            GUI.Label(new Rect(nameRect.x + 2f, nameRect.y + 2f, nameRect.width, nameRect.height), title, pageTitleStyle);
            GUI.color = old;
            GUI.Label(nameRect, title, pageTitleStyle);
            GUI.Label(new Rect(area.x, area.y + nameH - 2f, area.width, 18f),
                Fit(CheatLoc.T(TabDescriptions[Tab]), pageDescStyle, area.width - 24f), pageDescStyle);
        }

        private static string FitParagraph(string text, GUIStyle style, float width, float maxHeight)
        {
            if (string.IsNullOrEmpty(text)) return "";
            text = text.Replace("\r", "");
            if (style.CalcHeight(new GUIContent(text), width) <= maxHeight) return text;
            string ell = "\u2026";
            int lo = 0;
            int hi = text.Length;
            while (lo < hi)
            {
                int mid = (lo + hi + 1) / 2;
                string candidate = text.Substring(0, mid).TrimEnd();
                if (style.CalcHeight(new GUIContent(candidate + ell), width) <= maxHeight)
                {
                    lo = mid;
                }
                else
                {
                    hi = mid - 1;
                }
            }
            if (lo <= 0) return ell;
            int cut = lo;
            if (cut < text.Length)
            {
                int sp = text.LastIndexOf(' ', cut);
                if (sp > cut * 3 / 4) cut = sp;
            }
            string s = text.Substring(0, cut).TrimEnd();
            while (s.Length > 0)
            {
                char c = s[s.Length - 1];
                if (c == ',' || c == ';' || c == ':' || c == '-' || c == ' ' || c == '\n')
                {
                    s = s.Substring(0, s.Length - 1).TrimEnd();
                }
                else
                {
                    break;
                }
            }
            if (s.Length == 0) return ell;
            return s + ell;
        }

        private static void DrawInfoPanel(Rect info)
        {
            RoundRect(info, 14f, Raised);
            RoundRectOutline(info, 14f, LineSoft, 1f);
            Icon(new Rect(info.x + 16f, info.y + 15f, 16f, 16f), IcInfo, CheatState.Accent, 15f);
            GUI.Label(new Rect(info.x + 38f, info.y + 12f, info.width - 50f, 22f), CheatLoc.T("О ПРОГРАММЕ"), sectionStyle);
            Fill(new Rect(info.x + 16f, info.y + 40f, info.width - 32f, 1f), LineSoft);

            float y = info.y + 48f;
            InfoLine(info, ref y, "Игра", "Baldi's Basics Plus");
            InfoLine(info, ref y, "Версия игры", Compat.GameVersion);
            InfoLine(info, ref y, "Меню", CheatState.Version);
            InfoLine(info, ref y, "FPS", Num(CheatState.Fps, "0"));
            InfoLine(info, ref y, "Активных читов", Num(CheatState.ActiveCheatCount(), "00"));
            InfoLine(info, ref y, "Язык интерфейса", CheatLoc.Current.Native);
            if (info.height < 390f) return;

            float left = info.x + 16f;
            float textW = info.width - 32f;
            float logLineH = 17f;
            int logRows = 5;
            float logHeaderH = 22f;
            float logBlockH = logHeaderH + logRows * logLineH;
            float logY = info.yMax - 14f - logBlockH;

            Fill(new Rect(left, y + 3f, textW, 1f), LineSoft);
            float labelY = y + 12f;
            GUI.Label(new Rect(left, labelY, textW, 16f), CheatLoc.T("ОПИСАНИЕ"), brandSubStyle);
            float descY = labelY + 21f;
            float descBottom = logY - 15f;
            float descH = descBottom - descY;
            if (descH > 28f)
            {
                string desc = CheatLoc.T("FunCheat - читы и настройки для Baldi's Basics Plus. Десять вкладок: Игрок, Предметы, NPC, Мир, Игра, События, Этажи, Радар, Мультиплеер и Настройки. Меню открывается клавишей F3, вкладки переключаются клавишами 1-9, изменения применяются сразу. Вкладка «Этажи» ведёт между F1 и F5 через лифт. Во вкладке «Радар» включается живая мини-карта этажа с комнатами, дверями, тетрадями, предметами, NPC и лифтами. По мере игры по громкоговорителю звучат жуткие объявления школьного радио, дополняющие лор школы №19; радио можно выключить или стереть его архив в настройках. Язык меняет только интерфейс чита: тексты игры, постеры и озвучка остаются штатными. Полный гайд по каждой функции: вкладка «Настройки», раздел «Справка и функции».");
                string shown = FitParagraph(desc, infoParagraphStyle, textW, descH);
                GUI.Label(new Rect(left, descY, textW, descH), shown, infoParagraphStyle);
            }

            Fill(new Rect(left, logY - 10f, textW, 1f), LineSoft);
            Icon(new Rect(left, logY + 2f, 14f, 14f), IcLog, Muted, 12f);
            GUI.Label(new Rect(left + 20f, logY, textW - 20f, 16f), CheatLoc.T("ЖУРНАЛ"), brandSubStyle);
            float linesY = logY + logHeaderH;
            int start = Mathf.Max(0, LogLines.Count - logRows);
            if (LogLines.Count == 0)
            {
                GUI.Label(new Rect(left, linesY, textW, logLineH), CheatLoc.T("> ожидание команд"), logStyle);
            }
            else
            {
                for (int row = 0; row < logRows; row++)
                {
                    int idx = start + row;
                    if (idx >= LogLines.Count) break;
                    string line = CheatLoc.T(LogLines[idx]);
                    bool newest = idx == LogLines.Count - 1;
                    logStyle.normal.textColor = newest ? Muted : Faint;
                    GUI.Label(new Rect(left, linesY + row * logLineH, textW, logLineH),
                        Fit(line, logStyle, textW), logStyle);
                }
                logStyle.normal.textColor = Muted;
            }
        }

        private static void InfoLine(Rect info, ref float y, string label, string value)
        {
            float left = info.x + 16f;
            float w = info.width - 32f;
            string lab = CheatLoc.T(label);
            string val = CheatLoc.T(value);
            float labelWant = infoLabelStyle.CalcSize(new GUIContent(lab)).x;
            float valueWant = infoValueStyle.CalcSize(new GUIContent(val)).x;
            float labelW = Mathf.Clamp(labelWant + 2f, w * 0.30f, w * 0.62f);
            float valueW = w - labelW - 10f;
            if (valueWant > valueW)
            {
                float need = Mathf.Min(valueWant + 2f, w * 0.56f);
                labelW = Mathf.Max(w * 0.30f, w - 10f - need);
                valueW = w - labelW - 10f;
            }
            GUI.Label(new Rect(left, y, labelW, 20f), Fit(lab, infoLabelStyle, labelW), infoLabelStyle);
            GUI.Label(new Rect(left + labelW + 10f, y, valueW, 20f), Fit(val, infoValueStyle, valueW), infoValueStyle);
            y += 21f;
        }

        private static void DrawFooter(Rect footer, float s)
        {
            float pad = 24f;
            Fill(new Rect(pad, footer.y, footer.width - pad * 2f, 1f), LineSoft);
            float mid = footer.y + (footer.height - 16f) * 0.5f;

            Circle(new Rect(footer.x + pad, footer.y + (footer.height - 6f) * 0.5f, 6f, 6f), Success);
            GUI.Label(new Rect(footer.x + pad + 12f, footer.y, 200f, footer.height), "FUNCHEAT", captionStyle);

            if (footer.width >= 760f)
            {
                string menuWord = CheatLoc.T("МЕНЮ");
                string tabsWord = CheatLoc.T("ВКЛАДКИ");
                float w1 = kbdStyle.CalcSize(new GUIContent("F3")).x + 14f;
                float w2 = kbdStyle.CalcSize(new GUIContent("1-8")).x + 14f;
                float mw = captionStyle.CalcSize(new GUIContent(menuWord)).x;
                float tw = captionStyle.CalcSize(new GUIContent(tabsWord)).x;
                float total = w1 + 5f + mw + 14f + w2 + 5f + tw;
                float x = footer.x + (footer.width - total) * 0.5f;
                x = DrawKeyHint(x, mid, "F3", w1);
                x += 5f;
                GUI.Label(new Rect(x, footer.y, mw + 2f, footer.height), menuWord, captionStyle);
                x += mw + 14f;
                x = DrawKeyHint(x, mid, "1-9", w2);
                x += 5f;
                GUI.Label(new Rect(x, footer.y, tw + 2f, footer.height), tabsWord, captionStyle);
            }

            string right = "v" + CheatState.Version + "  //  " + CheatLoc.Current.Code.ToUpperInvariant();
            TextAnchor oldAnchor = captionStyle.alignment;
            captionStyle.alignment = TextAnchor.MiddleRight;
            GUI.Label(new Rect(footer.xMax - pad - 300f, footer.y, 300f, footer.height),
                Fit(right, captionStyle, 300f), captionStyle);
            captionStyle.alignment = oldAnchor;
        }

        private static float DrawKeyHint(float x, float y, string label, float w)
        {
            Rect r = new Rect(x, y, w, 16f);
            RoundRect(r, 4f, Tint(Sky, 0.10f));
            RoundRectOutline(r, 4f, Tint(Sky, 0.42f), 1f);
            GUI.Label(r, label, kbdStyle);
            return x + w;
        }
        private static void DrawTooltip()
        {
            if (string.IsNullOrEmpty(HoverTip) || !CheatState.ShowTooltips) return;
            string tip = CheatLoc.T(HoverTip);
            Vector2 size = tooltipStyle.CalcSize(new GUIContent(tip));
            float w = size.x + 20f;
            float h = 26f;
            Vector2 mouse = Event.current.mousePosition;
            Rect r = new Rect(
                Mathf.Clamp(mouse.x + 16f, 4f, Mathf.Max(4f, Screen.width - w - 4f)),
                Mathf.Clamp(mouse.y + 20f, 4f, Mathf.Max(4f, Screen.height - h - 4f)),
                w, h);
            RoundRect(new Rect(r.x + 1f, r.y + 3f, r.width, r.height), 8f, new Color(0f, 0f, 0f, 0.35f));
            RoundRect(r, 8f, ModalBg);
            RoundRectOutline(r, 8f, Line, 1f);
            GUI.Label(new Rect(r.x + 10f, r.y, r.width - 20f, r.height), tip, tooltipStyle);
        }

        private static void DrawContent(Rect workspace)
        {
            cw = Mathf.Max(120f, workspace.width - ScrollReserve);
            float total2 = cw - Inset * 2f - 8f;
            wideA = total2 * 0.62f;
            wideB = total2 - wideA;
            float total3 = cw - Inset * 2f - 16f;
            thirdA = total3 * 0.42f;
            thirdB = total3 * 0.30f;
            thirdC = total3 - thirdA - thirdB;

            GUILayout.BeginArea(workspace);
            Vector2 scroll = Scrolls[Tab];
            scroll.x = 0f;
            scroll = GUILayout.BeginScrollView(scroll, false, false, GUIStyle.none, GUIStyle.none);
            GUILayout.BeginVertical(GUILayout.Width(cw));
            Rect anchor = GUILayoutUtility.GetRect(1f, 0f, GUILayout.Width(cw), GUILayout.Height(0f));

switch (Tab)
            {
                case 0: DrawPlayerTab(); break;
                case 1: DrawItemsTab(); break;
                case 2: DrawNpcTab(); break;
                case 3: DrawWorldTab(); break;
                case 4: DrawGameTab(); break;
                case 5: DrawEventsTab(); break;
                case 6: DrawFloorsTab(); break;
                case 7: DrawRadarTab(); break;
                case 8: MultiplayerUI.DrawTab(); break;
                case 9: DrawSettingsTab(); break;
                default: DrawPlayerTab(); break;
            }

            GUILayout.Space(14f);
            Rect end = GUILayoutUtility.GetRect(1f, 1f, GUILayout.Width(cw), GUILayout.Height(1f));
            GUILayout.EndVertical();
            Scrolls[Tab] = scroll;
            GUILayout.EndScrollView();
            GUILayout.EndArea();

            float contentH = lastContentH[Tab];
            if (Event.current.type == EventType.Repaint)
            {
                contentH = end.yMax - anchor.y + Scrolls[Tab].y;
                lastContentH[Tab] = contentH;
            }
            lastWorkspace = workspace;
            DrawScrollbar(workspace, contentH, Tab);
        }

        private static void DrawScrollbar(Rect workspace, float contentH, int tab)
        {
            // On Layout (and mouse events) GUILayoutUtility returns placeholder
            // rects, so contentH is only meaningful on Repaint. Using the cached
            // value keeps the wheel, track clicks and thumb drags consistent.
            if (Event.current != null && Event.current.type == EventType.Layout) return;
            float viewH = workspace.height;
            if (viewH <= 1f) return;
            if (contentH <= viewH + 1f)
            {
                if (Scrolls[tab].y != 0f)
                {
                    Vector2 reset = Scrolls[tab];
                    reset.y = 0f;
                    Scrolls[tab] = reset;
                }
                return;
            }
            float maxScroll = Mathf.Max(0.001f, contentH - viewH);
            Vector2 sc = Scrolls[tab];
            sc.x = 0f;
            sc.y = Mathf.Clamp(sc.y, 0f, maxScroll);
            if (Scrolls[tab].y != sc.y) Scrolls[tab] = sc;

            float trackX = workspace.xMax - 7f;
            float trackY = workspace.y + 2f;
            float trackW = 5f;
            float trackH = viewH - 4f;
            Rect track = new Rect(trackX, trackY, trackW, trackH);
            float thumbH = Mathf.Clamp(viewH * (viewH / contentH), 30f, trackH);
            float t = Mathf.Clamp01(sc.y / maxScroll);
            float thumbY = trackY + (trackH - thumbH) * t;
            Rect thumb = new Rect(trackX, thumbY, trackW, thumbH);

            int id = GUIUtility.GetControlID(0x5C0A1, FocusType.Passive);
            Vector2 mouse = Event.current.mousePosition;
            bool hoverTrack = track.Contains(mouse);
            Event e = Event.current;
            if (e.type == EventType.MouseDown && e.button == 0 && hoverTrack)
            {
                ClearFocus();
                activeScrollbarId = id;
                GUIUtility.hotControl = id;
                if (thumb.Contains(mouse))
                {
                    scrollbarGrabOffset = mouse.y - thumbY;
                }
                else
                {
                    scrollbarGrabOffset = thumbH * 0.5f;
                }
                float nt = Mathf.Clamp01((mouse.y - scrollbarGrabOffset - trackY) / Mathf.Max(1f, trackH - thumbH));
                sc.y = nt * maxScroll;
                Scrolls[tab] = sc;
                thumbY = trackY + (trackH - thumbH) * nt;
                thumb = new Rect(trackX, thumbY, trackW, thumbH);
                e.Use();
            }
            else if (e.type == EventType.MouseDrag && GUIUtility.hotControl == id && activeScrollbarId == id)
            {
                float nt = Mathf.Clamp01((mouse.y - scrollbarGrabOffset - trackY) / Mathf.Max(1f, trackH - thumbH));
                sc.y = nt * maxScroll;
                Scrolls[tab] = sc;
                thumbY = trackY + (trackH - thumbH) * nt;
                thumb = new Rect(trackX, thumbY, trackW, thumbH);
                e.Use();
            }
            else if (e.type == EventType.MouseUp && GUIUtility.hotControl == id && activeScrollbarId == id)
            {
                GUIUtility.hotControl = 0;
                activeScrollbarId = 0;
                e.Use();
            }

            bool active = activeScrollbarId == id && GUIUtility.hotControl == id;
            RoundRect(track, 2.5f, new Color(1f, 1f, 1f, 0.065f));
            Color thumbColor = active
                ? Tint(CheatState.Accent, 0.92f)
                : (hoverTrack ? new Color(1f, 1f, 1f, 0.56f) : new Color(1f, 1f, 1f, 0.36f));
            RoundRect(thumb, 2.5f, thumbColor);
        }

        // ---------------------------------------------------------------- tabs

        private static void DrawPlayerTab()
        {
            GUILayout.Space(4f);
            Toggle("Бессмертие (Балди)", ref CheatState.GodMode);
            Toggle("Выносливость ∞", ref CheatState.InfiniteStamina);
            Slider("Лимит выносливости", ref CheatState.StaminaMax, 50f, 1000f, "0");
            Slider("Ходьба", ref CheatState.WalkSpeed, 2f, 30f, "0.0");
            Slider("Бег", ref CheatState.RunSpeed, 4f, 40f, "0.0");
            Row2("Восстановить", "Сброс", false, false, delegate { CheatActions.RefillStamina(); }, delegate { CheatActions.ResetSpeeds(); });

            Section("ДВИЖЕНИЕ");
            Toggle("Noclip", ref CheatState.Noclip);
            Toggle("Скрытый полёт", ref CheatState.NoclipInvisible);
            Slider("Скорость полёта", ref CheatState.NoclipSpeed, 10f, 120f, "0");
            Toggle("Прыжок везде", ref CheatState.JumpAnywhere);
            Slider("Высота прыжка", ref CheatState.JumpHeight, 1f, 10f, "0.0");
            Slider("Рост", ref CheatState.PlayerHeight, 3f, 15f, "0.0");
            Slider("Дальность", ref CheatState.Reach, 1f, 60f, "0");
            Toggle("Обзор мышью", ref CheatState.FreeLook);
            Toggle("Заморозка", ref CheatState.FreezePlayer);

            Section("ТЕЛЕПОРТ");
            Row2("К курсору", "Вперёд 12 м", false, true,
                delegate { CheatActions.TeleportToCrosshair(); }, delegate { CheatActions.TeleportForward(); });

            GUILayout.Space(2f);
            for (int slot = 0; slot < CheatState.QuickPositions.Length; slot++)
            {
                QuickPositionRow(slot);
            }

            GUILayout.Space(6f);
            CoordRow();
            GUILayout.Space(6f);
            Row2("К Baldi", "К лифту", false, false,
                delegate { CheatActions.TeleportToBaldi(); }, delegate { CheatActions.TeleportToElevator(); });
            Row2("Копировать", "Вставить", false, false,
                delegate { CheatActions.CopyPosition(); }, delegate { CheatActions.PastePosition(); });

            Section("YTP");
            PlayerManager pm = CheatState.Player;
            int points = CheatState.Core == null || pm == null ? 0 : CheatState.Core.GetPoints(pm.playerNumber);
            Stat("Баланс", Num(points));
            Toggle("Бесконечные", ref CheatState.InfiniteYtp);
            Row3("+1K", "+10K", "MAX", false, false, true,
                delegate { CheatActions.AddYtp(1000); },
                delegate { CheatActions.AddYtp(10000); },
                delegate { CheatActions.MaxYtp(); });
        }

        private static void QuickPositionRow(int slot)
        {
            Rect row = GUILayoutUtility.GetRect(cw, 34f, GUILayout.Width(cw), GUILayout.Height(34f));
            float left = row.x + Inset;
            float right = row.xMax - Inset;
            float btnW = 94f;
            float btnY = row.y + 2f;
            Rect b2 = new Rect(right - btnW, btnY, btnW, BtnH);
            Rect b1 = new Rect(b2.x - 8f - btnW, btnY, btnW, BtnH);
            GUI.Label(new Rect(left, row.y, 104f, 34f),
                Fit(CheatLoc.T("Точка " + (slot + 1)), bodyStyle, 104f), bodyStyle);

            Vector3 p = CheatState.QuickPositions[slot];
            bool has = CheatState.HasQuickPosition[slot];
            string coords = has
                ? Num(p.x, "0") + ", " + Num(p.y, "0") + ", " + Num(p.z, "0")
                : "-";
            Rect coordRect = new Rect(b1.x - 12f - 170f, row.y, 170f, 34f);
            statValueStyle.normal.textColor = has ? Ink : Faint;
            GUI.Label(coordRect, Fit(coords, statValueStyle, 170f), statValueStyle);
            statValueStyle.normal.textColor = Ink;

            if (ButtonRect(b1, "Сохранить", false, false)) CheatActions.SaveQuickPosition(slot);
            if (ButtonRect(b2, "Вернуться", false, has)) CheatActions.LoadQuickPosition(slot);
        }

        private static void CoordRow()
        {
            Rect row = GUILayoutUtility.GetRect(cw, 38f, GUILayout.Width(cw), GUILayout.Height(38f));
            float left = row.x + Inset;
            float right = row.xMax - Inset;
            float btnW = 100f;
            float y = row.y + 4f;
            Rect btn = new Rect(right - btnW, y, btnW, BtnH);
            float fieldsTotal = btn.x - 10f - left;
            float fieldW = Mathf.Max(36f, Mathf.Floor((fieldsTotal - 3f * 17f - 2f * 8f) / 3f));
            CoordField(left, y, fieldW, "X", 0x5101, ref CheatState.CoordX);
            CoordField(left + 17f + fieldW + 8f, y, fieldW, "Y", 0x5102, ref CheatState.CoordY);
            CoordField(left + 2f * (17f + fieldW + 8f), y, fieldW, "Z", 0x5103, ref CheatState.CoordZ);
            if (ButtonRect(btn, "Перейти", false, true))
            {
                CheatActions.TeleportToCoordinates(CheatState.CoordX, CheatState.CoordY, CheatState.CoordZ);
            }
        }

        private static void CoordField(float x, float y, float width, string label, int hint, ref string value)
        {
            GUI.Label(new Rect(x, y, 14f, BtnH), CheatLoc.T(label), coordLabelStyle);
            Rect box = new Rect(x + 17f, y, width, BtnH);
            string controlName = "oc_field_" + hint;
            bool focused = GUI.GetNameOfFocusedControl() == controlName;
            RoundRect(box, 7f, Sunken);
            RoundRectOutline(box, 7f, focused ? CheatState.Accent : LineSoft, 1f);
            GUI.SetNextControlName(controlName);
            value = GUI.TextField(new Rect(box.x + 9f, box.y + 4f, box.width - 18f, box.height - 8f),
                value ?? "", 64, searchStyle);
        }

        private static void DrawItemsTab()
        {
            GUILayout.Space(4f);
            Search("Поиск", ItemSearch, 0x5EAF21, delegate(string v) { ItemSearch = v; });
            Toggle("Бесконечные", ref CheatState.InfiniteItems);
            Slider("Инвентарь", ref CheatState.InventorySize, 1f, 9f, "0");
            Slider("Спавн ×", ref CheatState.SpawnCount, 1f, 12f, "0");
            Toggle("По типу", ref CheatState.SortItemsByType);
            ItemManager itm = CheatState.Items;
            Stat("Инвентарь", Num(itm == null ? 0 : itm.TotalItemsInInventory) + " / " + Num(itm == null ? CheatState.InventorySize : itm.maxItem + 1));
            Row2("Очистить", "Все", true, false,
                delegate { CheatUI.Confirm("Очистить?", CheatActions.ClearInventory); },
                delegate { CheatUI.Confirm("Выдать всё?", CheatActions.GiveAllItems); });
            Row3("Случайный", "Спавн", "К предмету", false, false, false,
                delegate { CheatActions.GiveRandomItem(); },
                delegate { CheatActions.SpawnRandomItem(); },
                delegate { CheatActions.TeleportToNearestItem(); });

            Section("ВЫБРАННЫЙ");
            Stat("Предмет", SelectedSpawnItem == null ? "-" : CheatActions.ItemName(SelectedSpawnItem));
            Row2("В инвентарь", "В мир", false, true,
                delegate { CheatActions.SpawnItemCount(SelectedSpawnItem, CheatState.SpawnCount); },
                delegate { CheatActions.SpawnItemAtCrosshair(SelectedSpawnItem); });

            Section("СПИСОК");
            List<ItemObject> all = CheatActions.GetItems();
            string query = ItemSearch == null ? "" : ItemSearch.Trim().ToLowerInvariant();
            List<ItemObject> filtered = new List<ItemObject>();
            for (int i = 0; i < all.Count; i++)
            {
                ItemObject item = all[i];
                if (item == null) continue;
                if (query.Length == 0 ||
                    CheatActions.ItemName(item).ToLowerInvariant().Contains(query) ||
                    ItemTypeLabel(item).ToLowerInvariant().Contains(query))
                {
                    filtered.Add(item);
                }
            }

            if (CheatState.SortItemsByType)
            {
                filtered.Sort(delegate(ItemObject a, ItemObject b)
                {
                    int byType = string.Compare(a.itemType.ToString(), b.itemType.ToString(), StringComparison.OrdinalIgnoreCase);
                    if (byType != 0) return byType;
                    return string.Compare(CheatActions.ItemName(a), CheatActions.ItemName(b), StringComparison.CurrentCultureIgnoreCase);
                });
            }

            if (filtered.Count == 0)
            {
                Small("Нет предметов");
                return;
            }

            int cols = cw >= 900f ? 4 : 3;
            float gap = 8f;
            float gridW = cw - Inset * 2f;
            float cardW = Mathf.Floor((gridW - gap * (cols - 1)) / cols);
            float cardH = 48f;
            for (int i = 0; i < filtered.Count; i += cols)
            {
                Rect row = GUILayoutUtility.GetRect(cw, cardH + gap, GUILayout.Width(cw), GUILayout.Height(cardH + gap));
                for (int c = 0; c < cols; c++)
                {
                    int idx = i + c;
                    if (idx >= filtered.Count) break;
                    Rect cr = new Rect(row.x + Inset + c * (cardW + gap), row.y, cardW, cardH);
                    ItemCard(cr, filtered[idx]);
                }
            }
        }

        private static void DrawNpcTab()
        {
            GUILayout.Space(4f);
            Section("ЗАХВАТ NPC");
            Toggle("Брать ЛКМ", ref CheatState.NpcDragEnabled, null, delegate(bool on)
            {
                if (!on) CheatNpcDrag.Cancel();
            });
            Small("Закройте меню (F3), наведите чёрную точку по центру на NPC и удерживайте ЛКМ. Отпустите кнопку — NPC останется на месте.");
            if (CheatState.NpcDragEnabled) Small("Курсор скрыт: цель — точка по центру, управление игроком мышью отключено.");

            Section("NPC");
            Toggle("Заморозка", ref CheatState.FreezeNpcs);
            Toggle("Бессмертие (Балди)", ref CheatState.GodMode);
            Search("Поиск", CheatState.NpcSearch, 0x5EAF22, delegate(string v) { CheatState.NpcSearch = v; });
            Row2("Все выкл", "Все вкл", true, false,
                delegate { CheatActions.DisableAllNpcs(); }, delegate { CheatActions.EnableAllNpcs(); });
            Row2("Все к игроку", "Собрать", false, false,
                delegate { CheatActions.TeleportNpcsToPlayer(); }, delegate { CheatActions.GatherNpcsAtPlayer(); });

            Section("МАССОВО");
            Row3("Заморозить", "Разморозить", "Ослепить", false, false, false,
                delegate { CheatActions.SetAllNpcsFrozen(true); },
                delegate { CheatActions.SetAllNpcsFrozen(false); },
                delegate { CheatActions.SetAllNpcsBlind(true); });
            Row3("Прозреть", "Показать", "Удалить моих", false, false, true,
                delegate { CheatActions.SetAllNpcsBlind(false); },
                delegate { CheatActions.SetAllNpcsVisible(true); },
                delegate { CheatActions.RemoveSpawnedNpcs(); });

            Section("BALDI");
            Slider("Злость", ref CheatState.BaldiAnger, 0.1f, 10f, "0.0");
            Row2("Применить", "Успокоить", false, false,
                delegate { CheatActions.ApplyBaldiAnger(); }, delegate { CheatActions.CalmBaldi(); });
            Row2("Сломать", "Яблоко", false, false,
                delegate { CheatActions.BreakRuler(); }, delegate { CheatActions.GiveApple(); });
            Row2("Шум", "+Злость", false, false,
                delegate { CheatActions.MakeNoise(); }, delegate { CheatActions.AddBaldiAnger(); });
            Row2("Очистить шум", "Линейка", false, false,
                delegate { CheatActions.ClearBaldiSounds(); }, delegate { CheatActions.RestoreRuler(); });

            Section("АКТИВНЫЕ");
            CheatActions.RefreshNpcCache();
            string query = CheatState.NpcSearch == null ? "" : CheatState.NpcSearch.Trim().ToLowerInvariant();
            int shown = 0;
            for (int i = 0; i < CheatState.NpcCache.Count; i++)
            {
                NPC npc = CheatState.NpcCache[i];
                if (npc == null) continue;
                if (query.Length > 0 && CheatActions.NpcName(npc).ToLowerInvariant().IndexOf(query, StringComparison.Ordinal) < 0) continue;
                NpcRow(npc);
                shown++;
            }
            if (shown == 0) Small("-");

            Section("СПАВН");
            List<NPC> prefabs = CheatActions.GetNpcPrefabs();
            for (int i = 0; i < prefabs.Count; i++)
            {
                NPC prefab = prefabs[i];
                if (prefab == null) continue;
                if (query.Length > 0 && CheatActions.NpcName(prefab).ToLowerInvariant().IndexOf(query, StringComparison.Ordinal) < 0) continue;
                if (WideBtn("+  " + CheatActions.NpcName(prefab), false, false))
                {
                    CheatActions.SpawnNpc(prefab);
                }
            }
        }

        private static void DrawWorldTab()
        {
            GUILayout.Space(4f);
            Toggle("Яркость", ref CheatState.LightEverywhere);
            if (CheatState.LightEverywhere) Slider("Свет", ref CheatState.LightIntensity, 0.2f, 8f, "0.0");
            Toggle("Без тумана", ref CheatState.NoFog);
            Slider("FOV", ref CheatState.Fov, 60f, 120f, "0");
            Toggle("Обзор мышью", ref CheatState.FreeLook);
            Toggle("Метки в мире", ref CheatState.MarkersEnabled);
            Toggle("Метки NPC", ref CheatState.NpcMarkers);
            Toggle("Метки предметов", ref CheatState.ItemMarkers);
            Toggle("Метки тетрадей", ref CheatState.NotebookMarkers);
            if (CheatState.MarkersEnabled &&
                (CheatState.NpcMarkers || CheatState.ItemMarkers || CheatState.NotebookMarkers))
            {
                Slider("Дальность меток", ref CheatState.MarkerRange, 10f, 150f, "0");
            }

            Section("КАРТА");
            Row2("Вся карта", "Сброс камеры", false, true,
                delegate { CheatActions.RevealMap(); }, delegate { CheatActions.ResetCamera(); });
            Row2("Открыть", "Закрыть", false, false,
                delegate { CheatActions.OpenMap(); }, delegate { CheatActions.CloseMap(); });

            Section("ДВЕРИ");
            Row2("Открыть", "Закрыть", false, false,
                delegate { CheatActions.OpenAllDoors(); }, delegate { CheatActions.CloseAllDoors(); });
            Row2("Запереть", "Отпереть", true, false,
                delegate { CheatActions.LockAllDoors(); }, delegate { CheatActions.UnlockAllDoors(); });

            Section("ТЕЛЕПОРТ");
            Row3("Случайная", "Лифт", "Baldi", false, false, false,
                delegate { CheatActions.TeleportRandomRoom(); },
                delegate { CheatActions.TeleportToElevator(); },
                delegate { CheatActions.TeleportToBaldi(); });
        }

        private static void DrawGameTab()
        {
            GUILayout.Space(4f);
            Toggle("Жизни ∞", ref CheatState.InfiniteLives);
            Toggle("Таймер ∞", ref CheatState.NoTimeLimit);
            Toggle("YTP ∞", ref CheatState.InfiniteYtp);
            Slider("Масштаб времени", ref CheatState.TimeScale, 0.1f, 4f, "0.00");
            Rect speedRow = GUILayoutUtility.GetRect(cw, BtnH + 6f, GUILayout.Width(cw), GUILayout.Height(BtnH + 6f));
            float sLeft = speedRow.x + Inset;
            float sRight = speedRow.xMax - Inset;
            float sGap = 8f;
            float sW = (sRight - sLeft - sGap * 3f) / 4f;
            if (ButtonRect(new Rect(sLeft, speedRow.y, sW, BtnH), "0.5×", false, CheatState.TimeScale < 0.75f)) CheatActions.SetTimeScale(0.5f);
            if (ButtonRect(new Rect(sLeft + (sW + sGap), speedRow.y, sW, BtnH), "1×", false, Mathf.Abs(CheatState.TimeScale - 1f) < 0.01f)) CheatActions.ResetTimeScale();
            if (ButtonRect(new Rect(sLeft + (sW + sGap) * 2f, speedRow.y, sW, BtnH), "2×", false, CheatState.TimeScale > 1.5f && CheatState.TimeScale < 2.5f)) CheatActions.SetTimeScale(2f);
            if (ButtonRect(new Rect(sLeft + (sW + sGap) * 3f, speedRow.y, sW, BtnH), "4×", false, CheatState.TimeScale >= 2.5f)) CheatActions.SetTimeScale(4f);

            Section("МУЗЫКА");
            Toggle("Своя музыка", ref CheatState.CustomMusicEnabled, null,
                delegate(bool v) { CheatMusic.OnToggled(v); });
            if (CheatState.CustomMusicEnabled)
            {
                string musicPath = CheatState.CustomMusicPath ?? "";
                string nextPath = WideField(musicPath, 0x5EAF30);
                if (nextPath != musicPath)
                {
                    CheatState.CustomMusicPath = nextPath;
                    CheatState.SettingsTouched = true;
                }
                Row2("Загрузить", "Остановить", false, true,
                    delegate { CheatMusic.LoadTrack(CheatState.CustomMusicPath); },
                    delegate { CheatMusic.Stop(); });
                Slider("Громкость музыки", ref CheatState.CustomMusicVolume, 0f, 1f, "0.00");
                Stat("Статус", CheatMusic.StatusText());
                string loadedName = CheatMusic.LoadedTrackName();
                if (!string.IsNullOrEmpty(loadedName))
                {
                    SmallRaw(CheatLoc.T("Файл: ") + loadedName);
                }
                if (WideBtn(CheatMusic.BrowseOpen ? "Скрыть обзор" : "Обзор файлов", false, false))
                {
                    CheatMusic.ToggleBrowse();
                }
                if (CheatMusic.BrowseOpen)
                {
                    DrawMusicBrowser();
                }
                Small("Трек играет после вступления и повторяется. WAV, OGG, MP3 или M4A.");
            }

            Section("ЖИЗНИ");
            Row3("+1", "+5", "99", false, false, true,
                delegate { CheatActions.AddLives(1); },
                delegate { CheatActions.AddLives(5); },
                delegate { CheatActions.SetLives(99); });

            Section("ВРЕМЯ");
            Row2("+1 мин", "+5 мин", false, false,
                delegate { CheatActions.AddTime(60); }, delegate { CheatActions.AddTime(300); });

            Section("ТЕТРАДИ");
            int collected = CheatActions.NotebookCount(true);
            int remaining = CheatActions.NotebookCount(false);
            Stat("Собрано", collected + " / " + (collected + remaining));
            if (WideBtn("Собрать все", false, false))
            {
                CheatUI.Confirm("Собрать все тетради?", CheatActions.CollectAllNotebooks);
            }

            Section("УРОВЕНЬ");
            Row2("Завершить", "Перезапустить", true, false,
                delegate { CheatUI.Confirm("Завершить?", CheatActions.FinishLevel); },
                delegate { CheatUI.Confirm("Заново?", CheatActions.RestartLevel); });

            Section("СИД УРОВНЯ");
            Stat("Текущий сид", CheatSeed.CurrentSeedText());
            Search("Введите сид", CheatState.SeedInput, 0x5EAF23,
                delegate(string v) { CheatState.SeedInput = v; });
            Row2("Применить", "Случайный", false, true,
                delegate { CheatSeed.ApplyNextFromInput(); },
                delegate { CheatSeed.RandomizeFromInput(); });
            Row2("Копировать", "Перегенерировать этаж", false, false,
                delegate { CheatSeed.CopyCurrent(); },
                delegate { CheatUI.Confirm("Перегенерировать этаж с этим сидом?", CheatSeed.RegenerateCurrentFromInput); });
            Small("«Применить» задаёт сид для следующего этажа. «Перегенерировать этаж» перезапускает текущий этаж с этим сидом.");

            Section("СТАТУС");
            PlayerManager pm = CheatState.Player;
            if (pm != null && CheatState.Core != null)
            {
                Vector3 p = pm.transform.position;
                Stat("XYZ", Num(p.x, "0") + ", " + Num(p.y, "0") + ", " + Num(p.z, "0"));
                Stat("Жизни", CheatState.Core.Lives + " / " + CheatState.Core.Attempts);
                if (CheatState.Ec != null) Stat("Таймер", Num(CheatState.Ec.RemainingTime, "0") + CheatLoc.T(" с"));
                if (CheatState.Core.sceneObject != null) Stat("Уровень", CheatState.Core.sceneObject.levelTitle);
            }
            else
            {
                Small("Нет уровня");
            }
        }

        private static void DrawMusicBrowser()
        {
            GUILayout.Space(4f);
            Rect nav = GUILayoutUtility.GetRect(cw, BtnH + 8f, GUILayout.Width(cw), GUILayout.Height(BtnH + 8f));
            float left = nav.x + Inset;
            float right = nav.xMax - Inset;
            Rect bUp = new Rect(right - 30f, nav.y, 30f, BtnH);
            Rect bRef = new Rect(bUp.x - 6f - 30f, nav.y, 30f, BtnH);
            Rect pathBox = new Rect(left, nav.y, bRef.x - 8f - left, BtnH);
            RoundRect(pathBox, 8f, Sunken);
            RoundRectOutline(pathBox, 8f, LineSoft, 1f);
            Icon(new Rect(pathBox.x + 8f, pathBox.y + 8f, 15f, 15f), IcFolder, Faint, 13f);
            string path = CheatMusic.BrowseDir ?? "";
            float pathW = pathBox.width - 34f;
            GUI.Label(new Rect(pathBox.x + 28f, pathBox.y, pathW, pathBox.height),
                Fit(path, smallStyle, pathW), smallStyle);
            if (bUp.Contains(Event.current.mousePosition)) HoverTip = "Вверх";
            if (bRef.Contains(Event.current.mousePosition)) HoverTip = "Обновить";
            if (IconButton(bUp, IcUp, false)) CheatMusic.BrowseUp();
            if (IconButton(bRef, IcRefresh, false)) CheatMusic.RefreshBrowse();

            List<string> dirs = CheatMusic.BrowseDirs;
            List<string> files = CheatMusic.BrowseFiles;
            int max = CheatMusic.MaxListed;
            if (dirs.Count > 0)
            {
                BrowserHeading("Папки");
                for (int i = 0; i < dirs.Count && i < max; i++)
                {
                    string dir = dirs[i];
                    string dirName = Path.GetFileName(dir);
                    if (string.IsNullOrEmpty(dirName))
                    {
                        dirName = dir;
                    }
                    // Имена файлов и папок - не текст интерфейса, их не переводим.
                    if (BrowserRow(IcFolder, dirName, false, false))
                    {
                        CheatMusic.SetBrowseDir(dir);
                    }
                }
            }
            if (files.Count > 0)
            {
                BrowserHeading("Аудиофайлы");
                for (int i = 0; i < files.Count && i < max; i++)
                {
                    string file = files[i];
                    if (BrowserRow(IcAudio, Path.GetFileName(file), true, CheatMusic.IsLoaded(file)))
                    {
                        CheatMusic.SelectFile(file);
                    }
                }
            }
            if (dirs.Count == 0 && files.Count == 0)
            {
                Small("Здесь нет папок и аудиофайлов.");
            }
        }

        private static bool IconButton(Rect r, int icon, bool danger)
        {
            bool hover = r.Contains(Event.current.mousePosition);
            bool pressed = hover && Event.current.type == EventType.MouseDown && Event.current.button == 0;
            Color tint = danger ? Danger : Ink;
            RoundRect(r, 8f, danger
                ? Tint(Danger, pressed ? 0.32f : hover ? 0.20f : 0.09f)
                : new Color(1f, 1f, 1f, pressed ? 0.13f : hover ? 0.085f : 0.042f));
            RoundRectOutline(r, 8f, danger
                ? Tint(Danger, hover ? 0.65f : 0.36f)
                : new Color(1f, 1f, 1f, hover ? 0.18f : 0.10f), 1f);
            Icon(new Rect(r.x + r.width * 0.5f - 8f, r.y + r.height * 0.5f - 8f, 16f, 16f),
                icon, hover ? tint : Muted, 14f);
            if (Event.current.type == EventType.MouseDown && Event.current.button == 0 && hover)
            {
                ClearFocus();
                Event.current.Use();
                return true;
            }
            return false;
        }

        private static void BrowserHeading(string text)
        {
            GUILayout.Space(8f);
            Rect r = GUILayoutUtility.GetRect(cw, 18f, GUILayout.Width(cw), GUILayout.Height(18f));
            GUI.Label(new Rect(r.x + Inset, r.y, r.width - Inset * 2f, 18f), CheatLoc.T(text), brandSubStyle);
            GUILayout.Space(2f);
        }

        private static bool BrowserRow(int icon, string text, bool audio, bool selected)
        {
            Rect r = GUILayoutUtility.GetRect(cw, 34f, GUILayout.Width(cw), GUILayout.Height(34f));
            float left = r.x + Inset;
            float right = r.xMax - Inset;
            Rect row = new Rect(left, r.y + 1f, right - left, 30f);
            bool hover = row.Contains(Event.current.mousePosition);
            RoundRect(row, 7f,
                selected ? Tint(CheatState.Accent, 0.12f) : hover ? new Color(1f, 1f, 1f, 0.055f) : new Color(1f, 1f, 1f, 0.018f));
            RoundRectOutline(row, 7f,
                selected ? Tint(CheatState.Accent, 0.38f) : (hover ? Line : LineSoft), 1f);
            Icon(new Rect(row.x + 9f, row.y + 7f, 16f, 16f), icon,
                selected ? CheatState.Accent : (hover ? Ink : Muted), 13f);
            float textW = row.width - (selected ? 66f : 44f);
            GUI.Label(new Rect(row.x + 31f, row.y, textW, row.height),
                Fit(text, selected ? bodyStyle : smallStyle, textW), selected ? bodyStyle : smallStyle);
            if (selected)
            {
                Icon(new Rect(row.xMax - 24f, row.y + 8f, 14f, 14f), IcAudio, CheatState.Accent, 12f);
            }
            if (Event.current.type == EventType.MouseDown && Event.current.button == 0 && hover)
            {
                ClearFocus();
                Event.current.Use();
                return true;
            }
            return false;
        }

        private static string ShortFileName(string name, int max)
        {
            if (string.IsNullOrEmpty(name) || name.Length <= max)
            {
                return name;
            }
            string ext = Path.GetExtension(name);
            int keep = max - ext.Length - 3;
            if (keep < 4)
            {
                return name.Substring(0, max - 3) + "...";
            }
            return name.Substring(0, keep) + "..." + ext;
        }

        internal static void SmallRaw(string text)
        {
            Paragraph(text, false);
        }

        private static string TrimLabel(string text, int max)
        {
            if (string.IsNullOrEmpty(text) || text.Length <= max)
            {
                return text;
            }
            return text.Substring(0, max - 3) + "...";
        }

        private static void DrawEventsTab()
        {
            GUILayout.Space(4f);
            Stat("Активно", Num(CheatEvents.ActiveCount()));
            Toggle("Блокировка", ref CheatState.BlockRandomEvents, null, delegate(bool v) { CheatEvents.SetBlockRandomEvents(v); });
            Toggle("Доступные", ref CheatState.EventsOnlyAvailable);
            Row3("Случайное", "Следующее", "Стоп все", false, false, true,
                delegate { CheatEvents.StartRandomEvent(); },
                delegate { CheatEvents.StartNextEvent(); },
                delegate { CheatEvents.StopAllEvents(); });

            Section("СПИСОК");
            List<CheatEvents.EventInfo> list = CheatEvents.GetEvents();
            for (int i = 0; i < list.Count; i++)
            {
                CheatEvents.EventInfo info = list[i];
                if (CheatState.EventsOnlyAvailable && !info.Available) continue;
                EventRow(info);
            }
        }

        private static void DrawFloorsTab()
        {
            GUILayout.Space(4f);
            int current = CheatFloors.CurrentFloor();
            string currentText = current <= 0 ? "-" : "F" + current;
            Stat("Текущий", currentText);
            Small("Переход работает через лифт: игрок окажется в кабине нужного этажа.");
            GUILayout.Space(8f);
            for (int floor = 1; floor <= CheatFloors.FloorCount; floor++)
            {
                int f = floor;
                bool here = floor == current;
                Rect row = GUILayoutUtility.GetRect(cw, 54f, GUILayout.Width(cw), GUILayout.Height(54f));
                float left = row.x + Inset;
                float right = row.xMax - Inset;
                Rect card = new Rect(left, row.y, right - left, 48f);
                bool hover = card.Contains(Event.current.mousePosition);
                RoundRect(card, 10f, here
                    ? Tint(CheatState.Accent, 0.12f)
                    : (hover ? new Color(1f, 1f, 1f, 0.065f) : Raised));
                RoundRectOutline(card, 10f, here
                    ? Tint(CheatState.Accent, 0.42f)
                    : (hover ? Line : LineSoft), 1f);

                Rect tile = new Rect(card.x + 10f, card.y + 9f, 30f, 30f);
                RoundRect(tile, 8f, here ? Tint(CheatState.Accent, 0.18f) : Sunken);
                RoundRectOutline(tile, 8f, here ? Tint(CheatState.Accent, 0.38f) : LineSoft, 1f);
                Icon(new Rect(tile.x + 7f, tile.y + 7f, 16f, 16f), IcLevel, here ? CheatState.Accent : Muted, 14f);
                GUI.Label(new Rect(tile.xMax + 12f, card.y, 140f, card.height),
                    "F" + floor, titleStyle);

                float btnW = 112f;
                Rect btn = new Rect(card.xMax - 10f - btnW, card.y + 9f, btnW, BtnH);
                if (here)
                {
                    RoundRect(btn, 8f, Tint(CheatState.Accent, 0.14f));
                    RoundRectOutline(btn, 8f, Tint(CheatState.Accent, 0.34f), 1f);
                    GUI.Label(btn, CheatLoc.T("Вы здесь"), buttonAccentStyle);
                }
                else if (ButtonRect(btn, "Перейти", false, false))
                {
                    CheatFloors.GoToFloor(f);
                }
            }
        }

        private static void DrawRadarTab()
        {
            Section("МИНИ-КАРТА");
            Toggle("Показывать мини-карту", ref CheatState.MinimapEnabled,
                "Живая карта этажа поверх игры: комнаты, стены, двери, лифты и метки. Скрывается в меню и при открытой игровой карте.", null);
            Small("Радар показывает весь этаж сверху: цвет пола зависит от комнаты, стены светлые, двери жёлтые (открытые — зелёные, запертые — красные). Стрелка — игрок, красные точки — NPC, золотые — тетради, голубые — предметы, фиолетовые квадраты — лифты.");

            Section("ПРЕВЬЮ");
            Rect preview = GUILayoutUtility.GetRect(cw, 240f, GUILayout.Width(cw), GUILayout.Height(240f));
            if (Event.current.type == EventType.Repaint)
            {
                Rect box = new Rect(preview.x + Inset, preview.y + 2f, preview.width - Inset * 2f, preview.height - 6f);
                CheatMinimap.DrawPreview(box);
            }

            Section("ВИД");
            Slider("Размер", ref CheatState.MinimapSize, 140f, 420f, "0");
            Slider("Прозрачность", ref CheatState.MinimapOpacity, 0.30f, 1f, "0.00");
            Small("Угол экрана");
            Rect cornerRow = GUILayoutUtility.GetRect(cw, BtnH + 6f, GUILayout.Width(cw), GUILayout.Height(BtnH + 6f));
            float cLeft = cornerRow.x + Inset;
            float cRight = cornerRow.xMax - Inset;
            float cGap = 8f;
            float cW = (cRight - cLeft - cGap * 3f) / 4f;
            string[] corners = new string[] { "Сверху справа", "Сверху слева", "Снизу справа", "Снизу слева" };
            for (int i = 0; i < 4; i++)
            {
                if (ButtonRect(new Rect(cLeft + (cW + cGap) * i, cornerRow.y, cW, BtnH), corners[i], false, CheatState.MinimapCorner == i))
                {
                    CheatState.MinimapCorner = i;
                }
            }

            Section("МЕТКИ");
            Toggle("NPC", ref CheatState.MinimapNpcs);
            Toggle("Тетради", ref CheatState.MinimapNotebooks);
            Toggle("Предметы", ref CheatState.MinimapItems);
            Toggle("Лифты", ref CheatState.MinimapElevators);
            Small("Мини-карта не перекрывает игровую карту и автоматически скрывается, когда открыто меню FunCheat. Настройки сохраняются между запусками.");
        }
        private static void DrawSettingsTab()
        {
            GUILayout.Space(4f);
            Section("ЯЗЫК");
            int pickedLanguage = -1;
            string autoLabel = CheatLoc.T("Авто (системный)");
            string autoText = autoLabel + ": " + CheatLoc.PickerName(CheatLoc.SystemLanguageIndex);
            if (WideBtn(autoText, false, CheatState.Language == CheatLoc.AutoIndex))
            {
                pickedLanguage = CheatLoc.AutoIndex;
            }
            Small("Авто определяется по языку системы и меняется вместе с ним.");
            Small("Язык меняется только в интерфейсе FunCheat. Тексты игры, постеры и озвучка не затрагиваются.");

            GUILayout.Space(4f);
            float langW = Mathf.Floor((cw - Inset * 2f - 8f) / 2f);
            for (int rowStart = 1; rowStart < CheatLoc.Languages.Length; rowStart += 2)
            {
                Rect rr = GUILayoutUtility.GetRect(cw, BtnH + 6f, GUILayout.Width(cw), GUILayout.Height(BtnH + 6f));
                for (int c = 0; c < 2; c++)
                {
                    int idx = rowStart + c;
                    if (idx >= CheatLoc.Languages.Length) break;
                    Rect br = new Rect(rr.x + Inset + c * (langW + 8f), rr.y, langW, BtnH);
                    if (ButtonRectRaw(br, CheatLoc.PickerName(idx), false, CheatState.Language == idx))
                    {
                        pickedLanguage = idx;
                    }
                }
            }
            if (pickedLanguage >= 0)
            {
                CheatActions.SetLanguage(pickedLanguage);
            }
            Stat("Текущий язык", CheatLoc.Current.Native);

            Section("ОФОРМЛЕНИЕ");
            Rect swatches = GUILayoutUtility.GetRect(cw, 42f, GUILayout.Width(cw), GUILayout.Height(42f));
            float swLeft = swatches.x + Inset;
            float swRight = swatches.xMax - Inset;
            GUI.Label(new Rect(swLeft, swatches.y, 120f, swatches.height), CheatLoc.T("Акцент"), bodyStyle);
            int accentCount = CheatState.Accents.Length;
            float slot = 28f;
            for (int i = 0; i < accentCount; i++)
            {
                Rect hit = new Rect(swRight - (accentCount - i) * slot, swatches.y + 5f, slot, 32f);
                Vector2 center = new Vector2(hit.x + slot * 0.5f, hit.y + hit.height * 0.5f);
                bool selected = CheatState.AccentIndex == i;
                bool hover = hit.Contains(Event.current.mousePosition);
                if (selected)
                {
                    Circle(new Rect(center.x - 12f, center.y - 12f, 24f, 24f), CheatState.Accents[i]);
                    Circle(new Rect(center.x - 9f, center.y - 9f, 18f, 18f), Surface);
                    Circle(new Rect(center.x - 7f, center.y - 7f, 14f, 14f), CheatState.Accents[i]);
                }
                else
                {
                    if (hover) Circle(new Rect(center.x - 10f, center.y - 10f, 20f, 20f), new Color(1f, 1f, 1f, 0.12f));
                    Circle(new Rect(center.x - 7f, center.y - 7f, 14f, 14f), CheatState.Accents[i]);
                }
                if (Event.current.type == EventType.MouseDown && Event.current.button == 0 && hover)
                {
                    ClearFocus();
                    CheatState.AccentIndex = i;
                    CheatState.SettingsTouched = true;
                    Event.current.Use();
                }
            }
            Toggle("Индикатор", ref CheatState.ShowWatermark);

            Section("ВРЕМЯ");
            Stat("Масштаб", Num(CheatState.TimeScale, "0.00") + "×");
            if (WideBtn("Скорость ×1", false, false))
            {
                CheatActions.ResetTimeScale();
            }
            Small("Масштаб времени меняется во вкладке «Игра».");

            Section("ПРЕСЕТЫ");
            for (int slotIdx = 1; slotIdx <= 3; slotIdx++)
            {
                int s = slotIdx;
                Rect r = GUILayoutUtility.GetRect(cw, BtnH + 8f, GUILayout.Width(cw), GUILayout.Height(BtnH + 8f));
                float left = r.x + Inset;
                float right = r.xMax - Inset;
                float bw = 116f;
                Rect b2 = new Rect(right - bw, r.y, bw, BtnH);
                Rect b1 = new Rect(b2.x - 8f - bw, r.y, bw, BtnH);
                float labelW = b1.x - 10f - left;
                GUI.Label(new Rect(left, r.y, labelW, BtnH),
                    Fit(CheatLoc.T("Слот ") + s, bodyStyle, labelW), bodyStyle);
                if (ButtonRect(b1, "Сохранить", false, false)) CheatActions.SavePreset(s);
                if (ButtonRect(b2, "Загрузить", false, false)) CheatActions.LoadPreset(s);
            }
            GUILayout.Space(3f);
            Row2("Копировать", "Вставить", false, false,
                delegate { CheatActions.CopySettings(); },
                delegate { CheatActions.PasteSettings(); });

            Section("ПЛАГИН");
            Stat("Версия", CheatState.Version);
            Stat("Игра", "BBP " + Compat.GameVersion);
            Stat("FPS", Num(CheatState.Fps, "0"));
            if (WideBtn("Выключить всё", true, false))
            {
                CheatActions.DisableAllCheats();
            }

            Section("СПРАВКА И ФУНКЦИИ");
            Small("Управление: F3 открывает и закрывает меню, клавиши 1-9 переключают вкладки, колесо мыши и полоса прокрутки листают содержимое.");
            Small("Игрок: бессмертие от Балди, бесконечная выносливость и её лимит, скорость ходьбы и бега, восстановление выносливости и сброс скоростей.");
            Small("Движение: noclip и скрытый полёт с настройкой скорости, прыжок в любом месте, высота прыжка, рост игрока, дальность взаимодействия, обзор мышью, заморозка игрока.");
            Small("Телепорт: к курсору, вперёд на 12 метров, к Baldi, к лифту, в случайную комнату, по координатам X, Y и Z, быстрые точки с сохранением и возвратом, копирование и вставка позиции.");
            Small("YTP: бесконечные очки, кнопки +1K, +10K и MAX.");
            Small("Предметы: поиск, бесконечные предметы, размер инвентаря, спавн нескольких предметов сразу, сортировка по типу, очистка инвентаря, выдача всех предметов, случайный предмет в инвентарь и в мир, телепорт к ближайшему предмету. Клик по карточке выдаёт предмет в инвентарь, правая кнопка выбирает его и спавнит. Выбранный предмет кнопками ниже можно выдать в инвентарь или поставить у курсора.");
            Small("NPC: захват персонажа мышью (закрыть меню, навести центральную точку на NPC и держать ЛКМ, отпустить - NPC останется на месте), заморозка и бессмертие Балди, выключить и включить всех, телепорт всех к игроку и сбор у игрока, массовая заморозка, ослепление и прозрение, показать скрытых, удалить своих заспавненных, поиск по активным персонажам и спавн новых из списка.");
            Small("Baldi: ползунок злости с применением и успокоением, сломать и восстановить линейку, дать яблоко, создать шум, добавить злость, очистить шумы Балди.");
            Small("Мир: яркость и сила света, без тумана, FOV, обзор мышью, метки NPC, предметов и тетрадей в мире с настройкой дальности, NPC на карте, открыть всю карту, сброс камеры, открыть и закрыть карту, все двери открыть, закрыть, запереть и отпереть.");
            Small("Игра: бесконечные жизни, таймер и YTP, масштаб времени ползунком и кнопками 0.5x, 1x, 2x и 4x, жизни +1, +5 и 99, время +1 и +5 минут, собрать все тетради, завершить или перезапустить уровень, статус уровня с позицией, жизнями и таймером.");
            Small("События: список всех событий с запуском любого по кнопке в строке, случайное событие, следующее событие, остановить все, блокировка случайных событий, фильтр «только доступные».");
            Small("Этажи: кнопки F1-F5. Переход идёт через лифт, игрок окажется в кабине нужного этажа.");
            Small("Радар: живая мини-карта этажа поверх игры. Видны комнаты по цветам, стены, двери (жёлтые — закрыты, зелёные — открыты, красные — заперты), лифты, NPC, тетради и предметы. Настраиваются размер, прозрачность, угол экрана и набор меток; есть превью во вкладке.");
            Small("Школьное радио: жуткие объявления по громкоговорителю, дополняющие лор школы №19. Его можно выключить или стереть в архиве ниже. Когда собраны все 8 записей, начинается охота Балди: защиты чита перестают действовать.");
            Small("Требования: Baldi's Basics Plus 0.14 и новее, BepInEx 5.4.23.6 и новее. Установка: распаковать архив в папку игры, чтобы появился файл BepInEx/plugins/FunCheat/FunCheat.dll, затем запустить игру и нажать F3.");
            Small("Автор: rioximo. Код и релизы: github.com/rioximo/FunCheat.");
            Section("АРХИВ РАДИОУЗЛА");
            Toggle("Школьное радио", ref CheatState.LoreEnabled,
                "Включить или выключить скрытые объявления школьного радио и финальную охоту Балди.", CheatLore.OnEnabledChanged);
            if (CheatState.LoreEnabled)
            {
                Stat("Найдено записей", CheatLore.UnlockedCount() + " / " + CheatLore.Count);
                Stat("Событие", CheatHunt.StatusText());
                for (int li = 0; li < CheatLore.Count; li++)
                {
                    string line = (li + 1) + ". " + (CheatLore.IsUnlocked(li)
                        ? CheatLoc.T(CheatLore.TextAt(li))
                        : CheatLoc.T("Запись не найдена"));
                    Paragraph(line, false);
                }
                if (WideBtn("Стереть архив", true, false))
                {
                    CheatUI.Confirm("Стереть все найденные записи и сбросить охоту?", CheatLore.EraseArchive);
                }
            }
            else
            {
                Small("Школьное радио выключено: объявления не звучат, записи не открываются.");
            }
            Section("ДИАГНОСТИКА");
            string[] missing = Compat.GetUnavailable();
            Stat("Патчи", missing.Length == 0 ? "все доступны" :
                string.Join(", ", missing));
            Stat("Версия Unity", Application.unityVersion);
            Stat("Поддержка", Compat.VersionSupported ? "да" : "нет");

            if (WideBtn("Сбросить", true, false))
            {
                CheatUI.Confirm("Сбросить?", CheatActions.ResetSettings);
            }
        }

        // ---------------------------------------------------------------- controls

        internal static void Section(string title)
        {
            int icon = SectionIcon(title);
            title = CheatLoc.T(title);
            GUILayout.Space(18f);
            Rect r = GUILayoutUtility.GetRect(cw, 22f, GUILayout.Width(cw), GUILayout.Height(22f));
            float left = r.x + Inset;
            Icon(new Rect(left, r.y + 3f, 16f, 16f), icon, CheatState.Accent, 14f);
            float tx = left + 23f;
            float tw = sectionStyle.CalcSize(new GUIContent(title)).x;
            float titleW = Mathf.Max(20f, Mathf.Min(tw + 4f, r.width - Inset * 2f - 23f));
            GUI.Label(new Rect(tx, r.y, titleW, 22f), title, sectionStyle);
            float ruleX = tx + Mathf.Min(tw, titleW) + 12f;
            float ruleRight = r.xMax - Inset;
            if (ruleX < ruleRight - 16f)
            {
                Fill(new Rect(ruleX, r.y + 11f, ruleRight - ruleX, 1f), LineSoft);
            }
            GUILayout.Space(6f);
        }

        internal static bool Toggle(string label, ref bool value)
        {
            return Toggle(label, ref value, null, null);
        }

        internal static bool Toggle(string label, ref bool value, string unused, Action<bool> changed)
        {
            label = CheatLoc.T(label);
            if (!string.IsNullOrEmpty(unused)) unused = CheatLoc.T(unused);
            Rect r = GUILayoutUtility.GetRect(cw, 38f, GUILayout.Width(cw), GUILayout.Height(38f));
            bool hover = r.Contains(Event.current.mousePosition);
            if (hover) RoundRect(new Rect(r.x, r.y + 1f, r.width, r.height - 3f), 8f, Hover);
            float left = r.x + Inset;
            float right = r.xMax - Inset;
            float labelW = right - left - 52f;
            GUI.Label(new Rect(left, r.y, labelW, r.height),
                Fit(label, hover ? toggleHoverStyle : bodyStyle, labelW),
                hover ? toggleHoverStyle : bodyStyle);
            Fill(new Rect(left, r.yMax - 1f, right - left, 1f), LineSoft);

            if (hover && !string.IsNullOrEmpty(unused))
            {
                HoverTip = unused;
            }

            int key = label.GetHashCode();
            float anim;
            if (!toggleAnims.TryGetValue(key, out anim)) anim = value ? 1f : 0f;
            float target = value ? 1f : 0f;
            if (Event.current.type == EventType.Repaint)
            {
                float k = 1f - Mathf.Exp(-22f * Mathf.Clamp(Time.unscaledDeltaTime, 0f, 0.05f));
                anim = Mathf.Lerp(anim, target, k);
                if (Mathf.Abs(anim - target) < 0.002f) anim = target;
            }
            toggleAnims[key] = anim;

            Rect pill = new Rect(right - 38f, r.y + 9f, 38f, 20f);
            Color track = Color.Lerp(new Color(1f, 1f, 1f, 0.085f), CheatState.Accent, anim);
            RoundRect(pill, 10f, track);
            Color edge = Color.Lerp(hover ? new Color(1f, 1f, 1f, 0.22f) : Line, Tint(CheatState.Accent, 0.55f), anim);
            RoundRectOutline(pill, 10f, edge, 1f);
            float knobX = pill.x + 3f + anim * (pill.width - 20f);
            Color knobColor = Color.Lerp(new Color(0.72f, 0.76f, 0.82f, 1f), new Color(0.04f, 0.05f, 0.06f, 1f), anim);
            Circle(new Rect(knobX, pill.y + 3f, 14f, 14f), knobColor);

            if (Event.current.type == EventType.MouseDown && Event.current.button == 0 && hover)
            {
                ClearFocus();
                value = !value;
                CheatState.SettingsTouched = true;
                Event.current.Use();
                if (changed != null) changed(value);
                return true;
            }
            return false;
        }

        private static void Slider(string label, ref float value, float min, float max, string format)
        {
            label = CheatLoc.T(label);
            Rect r = GUILayoutUtility.GetRect(cw, 56f, GUILayout.Width(cw), GUILayout.Height(56f));
            float left = r.x + Inset;
            float right = r.xMax - Inset;

            const float badgeW = 66f;
            Rect badge = new Rect(right - badgeW, r.y + 5f, badgeW, 24f);
            float labelW = badge.x - 8f - left;
            GUI.Label(new Rect(left, r.y + 6f, labelW, 22f),
                Fit(label, bodyStyle, labelW), bodyStyle);
            RoundRect(badge, 6f, Sunken);
            RoundRectOutline(badge, 6f, LineSoft, 1f);
            GUI.Label(new Rect(badge.x + 4f, badge.y, badge.width - 12f, badge.height),
                Num(value, format), valueStyle);

            Rect track = new Rect(left, r.y + 40f, right - left, 5f);
            float t = max > min ? Mathf.Clamp01((value - min) / (max - min)) : 0f;
            RoundRect(track, 2.5f, new Color(1f, 1f, 1f, 0.075f));
            if (t > 0.001f)
            {
                RoundRect(new Rect(track.x, track.y, Mathf.Max(5f, track.width * t), track.height), 2.5f,
                    Tint(CheatState.Accent, 0.90f));
            }

            Rect hit = new Rect(left - 6f, r.y + 26f, right - left + 12f, 28f);
            int id = GUIUtility.GetControlID(label.GetHashCode(), FocusType.Passive);
            Event e = Event.current;
            bool active = activeSliderId == id && GUIUtility.hotControl == id;
            bool hover = hit.Contains(e.mousePosition);
            float thumbX = Mathf.Clamp(track.x + track.width * t - 7f, track.x - 4f, track.xMax - 10f);
            Rect thumb = new Rect(thumbX, track.y - 4.5f, 14f, 14f);
            if (hover || active)
            {
                Circle(new Rect(thumb.x - 5f, thumb.y - 5f, 24f, 24f), Tint(CheatState.Accent, active ? 0.26f : 0.15f));
            }
            Circle(thumb, new Color(0.97f, 0.98f, 0.99f, 1f));
            Circle(new Rect(thumb.x + 4f, thumb.y + 4f, 6f, 6f), CheatState.Accent);

            if (e.type == EventType.MouseDown && e.button == 0 && hit.Contains(e.mousePosition))
            {
                ClearFocus();
                activeSliderId = id;
                GUIUtility.hotControl = id;
                SetSlider(hit, track, ref value, min, max);
                e.Use();
            }
            else if (e.type == EventType.MouseDrag && GUIUtility.hotControl == id && activeSliderId == id)
            {
                SetSlider(hit, track, ref value, min, max);
                e.Use();
            }
            else if (e.type == EventType.MouseUp && GUIUtility.hotControl == id && activeSliderId == id)
            {
                GUIUtility.hotControl = 0;
                activeSliderId = 0;
                e.Use();
            }
            Fill(new Rect(left, r.yMax - 1f, right - left, 1f), LineSoft);
        }

        private static void Slider(string label, ref int value, float min, float max, string format)
        {
            float f = value;
            Slider(label, ref f, min, max, format);
            value = Mathf.RoundToInt(f);
        }

        private static void SetSlider(Rect hit, Rect track, ref float value, float min, float max)
        {
            float x = Mathf.Clamp(Event.current.mousePosition.x, track.x, track.xMax);
            value = Mathf.Lerp(min, max, track.width <= 0f ? 0f : (x - track.x) / track.width);
            CheatState.SettingsTouched = true;
        }

        internal static bool WideBtn(string label, bool danger, bool primary)
        {
            Rect r = GUILayoutUtility.GetRect(cw, BtnH + 8f, GUILayout.Width(cw), GUILayout.Height(BtnH + 8f));
            return ButtonRect(new Rect(r.x + Inset, r.y, r.width - Inset * 2f, BtnH), label, danger, primary);
        }

        internal static bool Btn(string label, float width, float height, bool danger, bool primary)
        {
            Rect r = GUILayoutUtility.GetRect(width, height, GUILayout.Width(width), GUILayout.Height(height));
            return ButtonRect(r, label, danger, primary);
        }

        internal static bool BtnRaw(string label, float width, float height, bool danger, bool primary)
        {
            Rect r = GUILayoutUtility.GetRect(width, height, GUILayout.Width(width), GUILayout.Height(height));
            return ButtonRectRaw(r, label, danger, primary);
        }

        internal static bool Row2(string a, string b, bool dangerA, bool primaryB, Action actA, Action actB, bool dangerB = false)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Space(Inset);
            bool hitA = Btn(a, wideA, BtnH, dangerA, false);
            GUILayout.Space(8f);
            bool hitB = Btn(b, wideB, BtnH, dangerB, primaryB && !dangerB);
            GUILayout.EndHorizontal();
            GUILayout.Space(3f);
            if (hitA && actA != null) actA();
            if (hitB && actB != null) actB();
            return hitA || hitB;
        }

        internal static bool Row3(string a, string b, string c, bool dangerA, bool dangerB, bool dangerC, Action actA, Action actB, Action actC)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Space(Inset);
            bool hA = Btn(a, thirdA, BtnH, dangerA, false);
            GUILayout.Space(8f);
            bool hB = Btn(b, thirdB, BtnH, dangerB, false);
            GUILayout.Space(8f);
            bool hC = Btn(c, thirdC, BtnH, dangerC, false);
            GUILayout.EndHorizontal();
            GUILayout.Space(3f);
            if (hA && actA != null) actA();
            if (hB && actB != null) actB();
            if (hC && actC != null) actC();
            return hA || hB || hC;
        }

        private static bool ButtonRect(Rect r, string label, bool danger, bool primary)
        {
            return ButtonRectRaw(r, CheatLoc.T(label), danger, primary);
        }

        private static bool ButtonRectRaw(Rect r, string label, bool danger, bool primary)
        {
            bool hover = r.Contains(Event.current.mousePosition);
            bool pressed = hover && Event.current.type == EventType.MouseDown && Event.current.button == 0;
            Color fill;
            Color edge;
            if (danger)
            {
                fill = Tint(Danger, pressed ? 0.36f : hover ? 0.24f : 0.12f);
                edge = Tint(Danger, hover ? 0.72f : 0.42f);
            }
            else if (primary)
            {
                fill = Tint(CheatState.Accent, pressed ? 0.34f : hover ? 0.25f : 0.15f);
                edge = Tint(CheatState.Accent, hover ? 0.80f : 0.48f);
            }
            else
            {
                fill = Tint(Sky, pressed ? 0.34f : hover ? 0.22f : 0.085f);
                edge = Tint(Sky, hover ? 0.88f : 0.42f);
            }
            RoundRect(r, 8f, fill);
            RoundRectOutline(r, 8f, edge, 1f);
            GUIStyle style = danger ? buttonDangerStyle : (primary ? buttonAccentStyle : buttonStyle);
            GUI.Label(new Rect(r.x + 4f, r.y, r.width - 8f, r.height),
                Fit(label, style, r.width - 8f), style);

            if (Event.current.type == EventType.MouseDown && Event.current.button == 0 && hover)
            {
                ClearFocus();
                Event.current.Use();
                return true;
            }
            return false;
        }

        internal static string WideField(string value, int hint)
        {
            Rect r = GUILayoutUtility.GetRect(cw, 40f, GUILayout.Width(cw), GUILayout.Height(40f));
            float left = r.x + Inset;
            float right = r.xMax - Inset;
            Rect box = new Rect(left, r.y + 3f, right - left, 32f);
            string controlName = "oc_field_" + hint;
            bool focused = GUI.GetNameOfFocusedControl() == controlName;
            RoundRect(box, 8f, Sunken);
            RoundRectOutline(box, 8f, focused ? Tint(CheatState.Accent, 0.75f) : LineSoft, 1f);
            Icon(new Rect(box.x + 9f, box.y + 8f, 16f, 16f), IcFolder, Faint, 13f);
            GUI.SetNextControlName(controlName);
            // Четвёртый аргумент у GUI.TextField - maxLength, а не control id:
            // длинный путь к треку должен помещаться целиком.
            string next = GUI.TextField(new Rect(box.x + 32f, box.y + 1f, box.width - 42f, box.height - 2f),
                value ?? "", 2048, searchStyle);
            return next;
        }

        // Компактное поле ввода заданной ширины (для колонок мультиплеера).
        internal static string FieldFixed(string value, int hint, float width)
        {
            Rect r = GUILayoutUtility.GetRect(width, 38f, GUILayout.Width(width), GUILayout.Height(38f));
            Rect box = new Rect(r.x, r.y + 3f, width, 32f);
            string controlName = "oc_field_fixed_" + hint;
            bool focused = GUI.GetNameOfFocusedControl() == controlName;
            RoundRect(box, 8f, Sunken);
            RoundRectOutline(box, 8f, focused ? Tint(CheatState.Accent, 0.75f) : LineSoft, 1f);
            GUI.SetNextControlName(controlName);
            string next = GUI.TextField(new Rect(box.x + 10f, box.y + 1f, box.width - 20f, box.height - 2f),
                value ?? "", 16, searchStyle);
            return next;
        }

        // Компактная подпись заданной ширины.
        internal static void LabelFixed(string text, float width)
        {
            text = CheatLoc.T(text);
            Rect r = GUILayoutUtility.GetRect(width, 18f, GUILayout.Width(width), GUILayout.Height(18f));
            GUI.Label(new Rect(r.x, r.y, width, 18f), Fit(text, bodyStyle, width), bodyStyle);
        }

        internal static void Search(string placeholder, string value, int hint, Action<string> changed)
        {
            Rect r = GUILayoutUtility.GetRect(cw, 40f, GUILayout.Width(cw), GUILayout.Height(40f));
            float left = r.x + Inset;
            float right = r.xMax - Inset;
            Rect box = new Rect(left, r.y + 3f, right - left, 32f);
            string controlName = "oc_field_" + hint;
            bool focused = GUI.GetNameOfFocusedControl() == controlName;
            RoundRect(box, 8f, Sunken);
            RoundRectOutline(box, 8f, focused ? Tint(CheatState.Accent, 0.75f) : LineSoft, 1f);
            Icon(new Rect(box.x + 9f, box.y + 8f, 16f, 16f), IcSearch, focused ? CheatState.Accent : Faint, 13f);
            if (string.IsNullOrEmpty(value))
            {
                GUI.Label(new Rect(box.x + 32f, box.y, box.width - 42f, box.height),
                    Fit(CheatLoc.T(placeholder), placeholderStyle, box.width - 42f), placeholderStyle);
            }
            GUI.SetNextControlName(controlName);
            string next = GUI.TextField(new Rect(box.x + 32f, box.y + 1f, box.width - 42f, box.height - 2f),
                value ?? "", 512, searchStyle);
            if (next != value && changed != null) changed(next);
        }

        internal static void Stat(string label, string value)
        {
            label = CheatLoc.T(label);
            value = CheatLoc.T(value);
            Rect r = GUILayoutUtility.GetRect(cw, 32f, GUILayout.Width(cw), GUILayout.Height(32f));
            float left = r.x + Inset;
            float right = r.xMax - Inset;
            float total = right - left;
            float labelW = Mathf.Floor(total * 0.42f);
            float valueW = total - labelW - 10f;
            GUI.Label(new Rect(left, r.y, labelW, r.height),
                Fit(label, statLabelStyle, labelW), statLabelStyle);
            GUI.Label(new Rect(left + labelW + 10f, r.y, valueW, r.height),
                Fit(value, statValueStyle, valueW), statValueStyle);
            Fill(new Rect(left, r.yMax - 1f, total, 1f), LineSoft);
        }

        internal static void Small(string text)
        {
            Paragraph(CheatLoc.T(text), false);
        }

        internal static void Paragraph(string text, bool translate)
        {
            if (string.IsNullOrEmpty(text)) return;
            if (translate) text = CheatLoc.T(text);
            float w = Mathf.Max(80f, cw - Inset * 2f);
            float h = smallWrapStyle.CalcHeight(new GUIContent(text), w);
            Rect r = GUILayoutUtility.GetRect(cw, h + 8f, GUILayout.Width(cw), GUILayout.Height(h + 8f));
            GUI.Label(new Rect(r.x + Inset, r.y + 1f, w, h + 2f), text, smallWrapStyle);
        }

        // ---------------------------------------------------------------- rows

        private static void ItemCard(Rect r, ItemObject item)
        {
            bool hover = r.Contains(Event.current.mousePosition);
            bool selected = item == SelectedSpawnItem;
            RoundRect(r, 9f, selected
                ? Tint(Sky, 0.16f)
                : (hover ? Tint(Sky, 0.10f) : Raised));
            RoundRectOutline(r, 9f, selected
                ? Tint(Sky, 0.90f)
                : (hover ? Tint(Sky, 0.60f) : LineSoft), selected ? 2f : 1f);

            Rect icon = new Rect(r.x + 7f, r.y + 11f, 26f, 26f);
            RoundRect(icon, 7f, Sunken);
            RoundRectOutline(icon, 7f, selected ? Tint(CheatState.Accent, 0.36f) : LineSoft, 1f);
            Sprite sprite = item == null ? null : item.itemSpriteSmall;
            if (sprite != null && sprite.texture != null)
            {
                Rect tr = sprite.textureRect;
                Texture tex = sprite.texture;
                GUI.DrawTextureWithTexCoords(
                    new Rect(icon.x + 3f, icon.y + 3f, icon.width - 6f, icon.height - 6f),
                    tex,
                    new Rect(tr.x / tex.width, tr.y / tex.height, tr.width / tex.width, tr.height / tex.height),
                    true);
            }
            else
            {
                GUI.Label(icon, "?", smallCenterStyle);
            }

            string name = CheatActions.ItemName(item);
            string type = ItemTypeLabel(item);
            // A type caption identical to the name (WD-40, Boots, Badge...) is
            // noise, so skip it and center the name on the single row.
            bool showType = !string.IsNullOrEmpty(type) &&
                !string.Equals(type, name, StringComparison.OrdinalIgnoreCase);
            float textX = r.x + 38f;
            float textW = r.xMax - 6f - textX;
            string shownName = Fit(name, itemNameStyle, textW);
            GUI.Label(new Rect(textX, r.y + (showType ? 5f : (r.height - 17f) * 0.5f), textW, 17f), shownName, itemNameStyle);
            if (showType)
            {
                GUI.Label(new Rect(textX, r.y + 23f, textW, 14f),
                    Fit(type, itemTypeStyle, textW), itemTypeStyle);
            }
            if (hover && itemNameStyle.CalcSize(new GUIContent(name)).x > textW)
            {
                HoverTip = name;
            }

            Event e = Event.current;
            if (e.type == EventType.MouseDown && hover)
            {
                ClearFocus();
                if (e.button == 0)
                {
                    // ЛКМ тоже запоминает выбор: иначе «В мир» получает null
                    // и ошибочно показывает «Нет активной игры».
                    SelectedSpawnItem = item;
                    CheatActions.GiveItem(item);
                    e.Use();
                }
                else if (e.button == 1)
                {
                    SelectedSpawnItem = item;
                    CheatActions.SpawnItemCount(item, CheatState.SpawnCount);
                    e.Use();
                }
            }
        }

        // Readable, localized type caption for an item card. Uses a small
        // explicit table instead of the raw enum name, so lost items and
        // CamelCase values never leak into the interface.
        private static string ItemTypeLabel(ItemObject item)
        {
            return item == null ? "" : ItemTypeLabel(item.itemType);
        }

        private static string ItemTypeLabel(Items type)
        {
            string raw = type.ToString();
            bool ru = CheatLoc.Current.Code == "ru";
            if (raw.StartsWith("lostItem", StringComparison.Ordinal))
            {
                string n = raw.Substring(8);
                return (ru ? "Потерянный предмет " : "Lost item ") + n;
            }
            switch (type)
            {
                case Items.Bsoda: return ru ? "БСода" : "BSODA";
                case Items.ZestyBar: return ru ? "Энергетический батончик" : "Zesty bar";
                case Items.DoorLock: return ru ? "Замок" : "Door lock";
                case Items.AlarmClock: return ru ? "Будильник" : "Alarm clock";
                case Items.DetentionKey: return ru ? "Ключ от кабинета" : "Detention key";
                case Items.Quarter: return ru ? "Четвертак" : "Quarter";
                case Items.Map: return ru ? "Карта" : "Map";
                case Items.Wd40: return "WD-40";
                case Items.Scissors: return ru ? "Ножницы" : "Scissors";
                case Items.NanaPeel: return ru ? "Банановая кожура" : "Banana peel";
                case Items.DietBsoda: return ru ? "Диетическая БСода" : "Diet BSODA";
                case Items.Teleporter: return ru ? "Телепортёр" : "Teleporter";
                case Items.ChalkEraser: return ru ? "Ластик" : "Chalk eraser";
                case Items.PortalPoster: return ru ? "Портальный плакат" : "Portal poster";
                case Items.PrincipalWhistle: return ru ? "Свисток директора" : "Principal's whistle";
                case Items.Nametag: return ru ? "Бейджик" : "Nametag";
                case Items.Tape: return ru ? "Скотч" : "Tape";
                case Items.Boots: return ru ? "Ботинки" : "Boots";
                case Items.GrapplingHook: return ru ? "Крюк-кошка" : "Grappling hook";
                case Items.Apple: return ru ? "Яблоко" : "Apple";
                case Items.Points: return ru ? "Очки YTP" : "YTP points";
                case Items.BusPass: return ru ? "Проездной" : "Bus pass";
                case Items.CircleKey: return ru ? "Круглый ключ" : "Circle key";
                case Items.TriangleKey: return ru ? "Треугольный ключ" : "Triangle key";
                case Items.SquareKey: return ru ? "Квадратный ключ" : "Square key";
                case Items.PentagonKey: return ru ? "Пятиугольный ключ" : "Pentagon key";
                case Items.HexagonKey: return ru ? "Шестиугольный ключ" : "Hexagon key";
                case Items.WeirdKey: return ru ? "Странный ключ" : "Weird key";
                case Items.InvisibilityElixir: return ru ? "Зелье невидимости" : "Invisibility elixir";
                case Items.ReachExtender: return ru ? "Удлинитель руки" : "Reach extender";
                case Items.StickerPack: return ru ? "Пачка наклеек" : "Sticker pack";
                default: return HumanizeType(raw);
            }
        }

        private static string HumanizeType(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return "";
            System.Text.StringBuilder sb = new System.Text.StringBuilder(raw.Length + 4);
            for (int i = 0; i < raw.Length; i++)
            {
                char c = raw[i];
                if (i > 0)
                {
                    char p = raw[i - 1];
                    bool prevLetter = char.IsLetter(p);
                    bool prevDigit = char.IsDigit(p);
                    if (char.IsUpper(c) && (char.IsLower(p) || prevDigit)) sb.Append(' ');
                    else if (char.IsDigit(c) && prevLetter) sb.Append(' ');
                    else if (char.IsLetter(c) && prevDigit) sb.Append(' ');
                }
                sb.Append(i == 0 ? char.ToUpperInvariant(c) : c);
            }
            return sb.ToString();
        }

        internal static string Fit(string text, GUIStyle style, float width)
        {
            if (string.IsNullOrEmpty(text)) return "";
            if (style.CalcSize(new GUIContent(text)).x <= width) return text;
            string s = text;
            while (s.Length > 1 && style.CalcSize(new GUIContent(s + "…")).x > width) s = s.Substring(0, s.Length - 1);
            return s + "…";
        }

        private static void NpcRow(NPC npc)
        {
            Rect r = GUILayoutUtility.GetRect(cw, 34f, GUILayout.Width(cw), GUILayout.Height(34f));
            float left = r.x + Inset;
            float right = r.xMax - Inset;
            bool hover = r.Contains(Event.current.mousePosition);
            if (hover) RoundRect(new Rect(r.x, r.y + 1f, r.width, r.height - 3f), 8f, Hover);
            Fill(new Rect(left, r.yMax - 1f, right - left, 1f), LineSoft);

            const float btnTotal = 190f;
            float btnX = right - btnTotal;
            Rect distRect = new Rect(btnX - 8f - 48f, r.y, 48f, r.height);
            float nameW = Mathf.Max(40f, distRect.x - 8f - left);
            GUI.Label(new Rect(left, r.y, nameW, r.height),
                Fit(CheatActions.NpcName(npc), bodyStyle, nameW), bodyStyle);

            PlayerManager pm = CheatState.Player;
            if (r.width >= 420f)
            {
                float dist = pm == null ? 0f : Vector3.Distance(pm.transform.position, npc.transform.position);
                GUI.Label(distRect, Num(dist, "0") + CheatLoc.T(" м"), smallRightStyle);
            }

            float x = btnX;
            if (Mini(r, ref x, "TP", 32f) && pm != null) pm.Teleport(npc.transform.position + npc.transform.forward * 2f);
            if (Mini(r, ref x, "К", 28f)) CheatActions.TeleportNpcToPlayer(npc);
            if (Mini(r, ref x, "З", 28f)) CheatActions.ToggleNpcFreeze(npc);
            if (Mini(r, ref x, "С", 28f)) CheatActions.ToggleNpcBlind(npc);
            if (Mini(r, ref x, "В", 28f)) CheatActions.ToggleNpcVisible(npc);
            if (Mini(r, ref x, "×", 26f, true))
            {
                npc.gameObject.SetActive(false);
                if (!CheatState.DisabledNpcs.Contains(npc)) CheatState.DisabledNpcs.Add(npc);
            }
        }

        private static bool Mini(Rect row, ref float x, string label, float width, bool danger)
        {
            Rect r = new Rect(x, row.y + 5f, width, 24f);
            x += width + 4f;
            return ButtonRect(r, label, danger, false);
        }

        private static bool Mini(Rect row, ref float x, string label, float width)
        {
            return Mini(row, ref x, label, width, false);
        }

        private static void EventRow(CheatEvents.EventInfo info)
        {
            Rect r = GUILayoutUtility.GetRect(cw, 36f, GUILayout.Width(cw), GUILayout.Height(36f));
            float left = r.x + Inset;
            float right = r.xMax - Inset;
            bool hover = r.Contains(Event.current.mousePosition);
            if (hover) RoundRect(new Rect(r.x, r.y + 1f, r.width, r.height - 3f), 8f, Hover);
            Fill(new Rect(left, r.yMax - 1f, right - left, 1f), LineSoft);

            const float delW = 26f;
            const float goW = 56f;
            const float chipW = 98f;
            Rect del = new Rect(right - delW, r.y + 6f, delW, 24f);
            Rect go = new Rect(del.x - 6f - goW, r.y + 6f, goW, 24f);
            Rect chip = new Rect(go.x - 8f - chipW, r.y + 6f, chipW, 24f);
            float nameW = Mathf.Max(40f, chip.x - 8f - left);
            string displayName = CheatLoc.T(CheatEvents.EventName(info.Type));
            GUI.Label(new Rect(left, r.y, nameW, r.height),
                Fit(displayName, bodyStyle, nameW), bodyStyle);

            string status;
            Color statusColor;
            if (info.Active)
            {
                status = CheatLoc.T("АКТИВНО");
                statusColor = Success;
            }
            else if (info.Scheduled >= 0f)
            {
                status = CheatLoc.T("ЧЕРЕЗ ") + Num(info.Scheduled, "0");
                statusColor = Warning;
            }
            else if (!info.Available)
            {
                status = CheatLoc.T("НЕТ");
                statusColor = Muted;
            }
            else
            {
                status = CheatLoc.T("ГОТОВО");
                statusColor = CheatState.Accent;
            }
            RoundRect(chip, 7f, Tint(statusColor, 0.11f));
            RoundRectOutline(chip, 7f, Tint(statusColor, 0.28f), 1f);
            Color oldStatus = statusStyle.normal.textColor;
            statusStyle.normal.textColor = statusColor;
            GUI.Label(new Rect(chip.x + 4f, chip.y, chip.width - 8f, chip.height),
                Fit(status, statusStyle, chip.width - 8f), statusStyle);
            statusStyle.normal.textColor = oldStatus;
            if (chip.Contains(Event.current.mousePosition)) HoverTip = status;

            if (ButtonRect(go, info.Active ? "Стоп" : "Старт", false, !info.Active))
            {
                if (info.Active) CheatEvents.StopEvent(info.Type);
                else CheatEvents.StartEvent(info.Type);
            }
            if (ButtonRect(del, "×", true, false))
            {
                CheatEvents.StopEvent(info.Type);
            }
        }

        // ---------------------------------------------------------------- modal / notifications

        private static void DrawModal()
        {
            GUI.color = new Color(0f, 0f, 0f, 0.70f);
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), whiteTex);
            GUI.color = Color.white;

            float boxW = Mathf.Clamp(Screen.width - 32f, 280f, 460f);
            float boxH = 184f;
            Rect box = new Rect((Screen.width - boxW) / 2f, (Screen.height - boxH) / 2f, boxW, boxH);
            RoundRect(new Rect(box.x - 4f, box.y + 10f, box.width + 8f, box.height + 2f), 20f, new Color(0f, 0f, 0f, 0.24f));
            RoundRect(new Rect(box.x + 2f, box.y + 6f, box.width, box.height), 17f, new Color(0f, 0f, 0f, 0.34f));
            RoundRect(box, 15f, ModalBg);
            RoundRectOutline(box, 15f, Line, 1f);
            Fill(new Rect(box.x + 22f, box.y + 1f, box.width - 44f, 1f), new Color(1f, 1f, 1f, 0.08f));

            Rect tile = new Rect(box.x + 22f, box.y + 22f, 34f, 34f);
            RoundRect(tile, 9f, Tint(CheatState.Accent, 0.14f));
            RoundRectOutline(tile, 9f, Tint(CheatState.Accent, 0.34f), 1f);
            Icon(new Rect(tile.x + 8f, tile.y + 8f, 18f, 18f), IcMark, CheatState.Accent, 16f);
            GUI.Label(new Rect(tile.xMax + 12f, box.y + 26f, box.width - 90f, 26f),
                CheatLoc.T("ПОДТВЕРДИТЕ ДЕЙСТВИЕ"), sectionStyle);
            Fill(new Rect(box.x + 22f, box.y + 68f, box.width - 44f, 1f), LineSoft);

            float textW = box.width - 48f;
            string message = CheatLoc.T(PendingText ?? "");
            string shown = FitParagraph(message, modalTextStyle, textW, 52f);
            GUI.Label(new Rect(box.x + 24f, box.y + 78f, textW, 52f), shown, modalTextStyle);

            float bw = 112f;
            if (ButtonRect(new Rect(box.xMax - 24f - bw * 2f - 8f, box.yMax - 52f, bw, BtnH), "Да", true, false))
            {
                Action action = PendingAction;
                PendingAction = null;
                PendingText = null;
                if (action != null) action();
            }
            if (ButtonRect(new Rect(box.xMax - 24f - bw, box.yMax - 52f, bw, BtnH), "Отмена", false, false))
            {
                PendingAction = null;
                PendingText = null;
            }
        }

        public static void Confirm(string text, Action action)
        {
            ClearInput();
            PendingText = text;
            PendingAction = action;
        }

        public static void Notify(string text)
        {
            Notify(text, CheatState.Accent);
        }

        public static void Notify(string text, Color color)
        {
            NotifyRaw(CheatLoc.T(text), color);
        }

        // Для сообщений с динамическими данными (имена файлов, пути):
        // переводится только заранее подготовленный текст.
        public static void NotifyRaw(string text, Color color)
        {
            Toast t = new Toast();
            t.Text = text;
            t.Time = 2.6f;
            t.MaxTime = 2.6f;
            t.Color = color;
            Toasts.Add(t);
            if (Toasts.Count > 4) Toasts.RemoveAt(0);
            LogLines.Add("> " + text);
            if (LogLines.Count > 32) LogLines.RemoveAt(0);
        }

        public static void UpdateToasts()
        {
            for (int i = Toasts.Count - 1; i >= 0; i--)
            {
                Toasts[i].Time -= Time.unscaledDeltaTime;
                if (Toasts[i].Time <= 0f) Toasts.RemoveAt(i);
            }
        }

        public static void DrawToasts()
        {
            if (Toasts.Count == 0) return;
            EnsureStyles();
            float y = Screen.height - 18f;
            for (int i = Toasts.Count - 1; i >= 0; i--)
            {
                Toast t = Toasts[i];
                float alpha = Mathf.Clamp01(Mathf.Min(t.Time * 2f, (t.MaxTime - t.Time) * 6f, 1f));
                string text = Fit(t.Text, toastStyle, 380f);
                float w = Mathf.Min(toastStyle.CalcSize(new GUIContent(text)).x + 44f, 424f);
                y -= 38f;
                Rect r = new Rect(Screen.width - w - 18f, y, w, 32f);

                GUI.color = new Color(1f, 1f, 1f, alpha);
                RoundRect(new Rect(r.x + 1f, r.y + 3f, r.width, r.height), 16f, new Color(0f, 0f, 0f, 0.30f));
                RoundRect(r, 16f, new Color(Surface.r, Surface.g, Surface.b, 0.985f));
                RoundRectOutline(r, 16f, Line, 1f);
                Circle(new Rect(r.x + 12f, r.y + 13f, 6f, 6f), t.Color);
                GUI.Label(new Rect(r.x + 26f, r.y, r.width - 34f, r.height), text, toastStyle);
                GUI.color = Color.white;
                y -= 6f;
            }
        }

        public static void DrawWatermark()
        {
            if (CheatState.MenuOpen || !CheatState.ShowWatermark || !CheatState.AnyCheatActive()) return;
            EnsureStyles();
            string count = Num(CheatState.ActiveCheatCount());
            float w = Mathf.Max(58f, 42f + count.Length * 8f);
            Rect r = new Rect(14f, 14f, w, 24f);
            RoundRect(r, 12f, Surface);
            RoundRectOutline(r, 12f, LineSoft, 1f);
            Circle(new Rect(r.x + 9f, r.y + 9f, 6f, 6f), CheatState.Accent);
            GUI.Label(new Rect(r.x + 21f, r.y, r.width - 25f, r.height), count, smallStyle);
        }

        public static void DrawMarkers()
        {
            // Мир рисуем один раз за кадр: Layout/Mouse-события не должны
            // пересчитывать подписи и создавать лишнюю нагрузку.
            if (Event.current == null || Event.current.type != EventType.Repaint) return;
            if (CheatState.MenuOpen) return;
            if (!CheatState.MarkersEnabled) return;
            if (!CheatState.NpcMarkers && !CheatState.ItemMarkers && !CheatState.NotebookMarkers) return;
            EnvironmentController ec = CheatState.Ec;
            PlayerManager pm = CheatState.Player;
            CoreGameManager core = CheatState.Core;
            if (ec == null || pm == null || core == null) return;
            // При открытой карте мировые метки не нужны: они лезут поверх неё.
            if (core.MapOpen) return;
            GameCamera gameCamera = core.GetCamera(pm.playerNumber);
            Camera cam = gameCamera == null ? null : gameCamera.camCom;
            if (cam == null) return;

            EnsureStyles();
            float range = CheatState.MarkerRange;
            Vector3 origin = pm.transform.position;

            if (CheatState.NpcMarkers)
            {
                CheatActions.RefreshNpcCache();
                for (int i = 0; i < CheatState.NpcCache.Count; i++)
                {
                    NPC npc = CheatState.NpcCache[i];
                    if (npc == null) continue;
                    float distance = Vector3.Distance(origin, npc.transform.position);
                    if (distance > range) continue;
                    Marker(cam, npc.transform.position + Vector3.up * 2f,
                        CheatActions.NpcName(npc) + " · " + Num(distance, "0") + CheatLoc.T(" м"), Ink);
                }
            }

            if (CheatState.ItemMarkers && ec.items != null)
            {
                for (int i = 0; i < ec.items.Count; i++)
                {
                    Pickup pickup = ec.items[i];
                    if (pickup == null || pickup.item == null ||
                        pickup.item.itemType == Items.None ||
                        pickup.item.itemType == Items.placeholder1 ||
                        !pickup.gameObject.activeInHierarchy) continue;
                    float distance = Vector3.Distance(origin, pickup.transform.position);
                    if (distance > range) continue;
                    Marker(cam, pickup.transform.position + Vector3.up * 0.8f,
                        CheatActions.ItemName(pickup.item) + " · " + Num(distance, "0") + CheatLoc.T(" м"), Warning);
                }
            }

            if (CheatState.NotebookMarkers && ec.notebooks != null)
            {
                for (int i = 0; i < ec.notebooks.Count; i++)
                {
                    Notebook notebook = ec.notebooks[i];
                    // Скрытые тетради (например, во время Null Style) не метим:
                    // иначе маркер указывает в пустоту.
                    if (notebook == null || notebook.collected || notebook.hidden) continue;
                    float distance = Vector3.Distance(origin, notebook.transform.position);
                    if (distance > range) continue;
                    Marker(cam, notebook.transform.position + Vector3.up * 1.2f,
                        CheatLoc.T("Тетрадь · ") + Num(distance, "0") + CheatLoc.T(" м"), CheatState.Accent);
                }
            }

        }

        private static void Marker(Camera cam, Vector3 world, string text, Color accent)
        {
            Vector3 screen = cam.WorldToScreenPoint(world);
            float x = screen.x;
            float y = Screen.height - screen.y;
            // GPS-метка: цели за камерой и вне кадра не отбрасываем, а зеркалим
            // относительно центра экрана и клампим к его краям со стрелкой.
            if (screen.z <= 0f) { x = Screen.width - x; y = Screen.height - y; }
            bool offLeft = x < 64f;
            bool offRight = x > Screen.width - 64f;
            bool offTop = y < 28f;
            bool offBottom = y > Screen.height - 28f;
            x = Mathf.Clamp(x, 64f, Screen.width - 64f);
            y = Mathf.Clamp(y, 28f, Screen.height - 28f);
            if (offLeft || offRight || offTop || offBottom)
            {
                string arrow = "";
                if (offTop) arrow += "▲";
                if (offBottom) arrow += "▼";
                if (offLeft) arrow += "◀";
                if (offRight) arrow += "▶";
                text = arrow + " " + text;
            }

            text = Fit(text, smallStyle, 190f);
            float w = smallStyle.CalcSize(new GUIContent(text)).x + 14f;
            Rect r = new Rect(x - w * 0.5f, y - 10f, w, 20f);
            RoundRect(r, 6f, new Color(Surface.r, Surface.g, Surface.b, 0.88f));
            RoundRectOutline(r, 6f, Line, 1f);
            Fill(new Rect(r.x + 1f, r.y + 4f, 2f, r.height - 8f), accent);
            Color oldColor = smallStyle.normal.textColor;
            smallStyle.normal.textColor = Ink;
            GUI.Label(new Rect(r.x + 7f, r.y, r.width - 9f, r.height), text, smallStyle);
            smallStyle.normal.textColor = oldColor;
        }

        // ---------------------------------------------------------------- icons

        private static GUIStyle IconStyleFor(int size)
        {
            size = Mathf.Clamp(size, 8, 48);
            GUIStyle style;
            if (iconStyles.TryGetValue(size, out style) && style != null) return style;
            style = new GUIStyle();
            style.font = iconFont;
            style.fontSize = size;
            style.fontStyle = FontStyle.Normal;
            style.normal.textColor = Ink;
            style.alignment = TextAnchor.MiddleCenter;
            style.wordWrap = false;
            style.clipping = TextClipping.Overflow;
            style.padding = new RectOffset(0, 0, 0, 0);
            style.margin = new RectOffset(0, 0, 0, 0);
            iconStyles[size] = style;
            return style;
        }

        private static void Icon(Rect r, int id, Color color)
        {
            Icon(r, id, color, 16f);
        }

        private static void Icon(Rect r, int id, Color color, float size)
        {
            if (id < 0) return;
            if (iconFont != null && id < IconGlyphs.Length)
            {
                GUIStyle style = IconStyleFor(Mathf.RoundToInt(size));
                Color old = style.normal.textColor;
                style.normal.textColor = color;
                GUI.Label(r, IconGlyphs[id], style);
                style.normal.textColor = old;
                return;
            }
            // Fallback: 8x8 primitives for systems without the icon font.
            if (id >= Glyphs.Length) return;
            string[] glyph = Glyphs[id];
            float cell = Mathf.Min(r.width / 8f, r.height / 8f);
            float ox = r.x + (r.width - cell * 8f) * 0.5f;
            float oy = r.y + (r.height - cell * 8f) * 0.5f;
            for (int y = 0; y < 8; y++)
            {
                string row = glyph[y];
                for (int x = 0; x < 8; x++)
                {
                    if (x < row.Length && row[x] == '1')
                    {
                        Fill(new Rect(ox + x * cell, oy + y * cell, cell, cell), color);
                    }
                }
            }
        }

        // Single number format for the whole panel: dot for en/zh/ja/ko,
        // comma for the Russian-style locales, never mixed inside one screen.
        private static CultureInfo NumberCulture()
        {
            string code = CheatLoc.Current.Code;
            if (code == "en" || code == "zh" || code == "ja" || code == "ko")
            {
                return CultureInfo.InvariantCulture;
            }
            return CommaCulture;
        }

        private static string Num(float value, string format)
        {
            return value.ToString(format, NumberCulture());
        }

        private static string Num(int value)
        {
            return value.ToString(NumberCulture());
        }

private static int TabIcon(int index)
        {
            switch (index)
            {
                case 0: return IcPlayer;
                case 1: return IcItems;
                case 2: return IcNpc;
                case 3: return IcWorld;
                case 4: return IcGame;
                case 5: return IcEvents;
                case 6: return IcLevel;
                case 7: return IcMap;
                case 8: return IcNpc;
                case 9: return IcGear;
                default: return IcStyle;
            }
        }

        private static int SectionIcon(string title)
        {
            switch (title)
            {
                case "ИГРОК": return IcPlayer;
                case "ДВИЖЕНИЕ": return IcMove;
                case "ТЕЛЕПОРТ": return IcTeleport;
                case "YTP": return IcCoin;
                case "ПРЕДМЕТЫ": return IcItems;
                case "ВЫБРАННЫЙ": return IcSelected;
                case "СПИСОК": return IcList;
                case "NPC": return IcNpc;
                case "МАССОВО": return IcMass;
                case "BALDI": return IcBaldi;
                case "АКТИВНЫЕ": return IcActive;
                case "СПАВН": return IcSpawn;
                case "МИР": return IcWorld;
                case "КАРТА": return IcMap;
                case "ДВЕРИ": return IcDoor;
                case "ИГРА": return IcGame;
                case "ЖИЗНИ": return IcLives;
                case "ВРЕМЯ": return IcTime;
                case "ТЕТРАДИ": return IcNote;
                case "УРОВЕНЬ": return IcLevel;
                case "ЭТАЖИ": return IcLevel;
                case "СТАТУС": return IcStatus;
                case "СОБЫТИЯ": return IcEvents;
                case "ОФОРМЛЕНИЕ": return IcStyle;
                case "ПРЕСЕТЫ": return IcPresets;
                case "ПЛАГИН": return IcPlugin;
                case "ЯЗЫК": return IcLanguage;
                case "СПРАВКА И ФУНКЦИИ": return IcHelp;
                case "ДИАГНОСТИКА": return IcDiag;
                case "АРХИВ РАДИОУЗЛА": return IcAudio;
                case "СИД УРОВНЯ": return IcNote;
                case "РАДАР": return IcMap;
                case "ПРЕВЬЮ": return IcMap;
                case "МЕТКИ": return IcMark;
                case "ВИД": return IcStyle;
                case "МУЛЬТИПЛЕЕР": return IcNpc;
                case "КОМНАТА": return IcDoor;
                case "СОЕДИНЕНИЕ": return IcInfo;
                default: return IcList;
            }
        }

        // ---------------------------------------------------------------- primitives

        public static void Fill(Rect r, Color color)
        {
            Color old = GUI.color;
            GUI.color = new Color(color.r, color.g, color.b, color.a * old.a);
            GUI.DrawTexture(r, whiteTex);
            GUI.color = old;
        }

        private static void Frame(Rect r, Color color, float thickness)
        {
            Fill(new Rect(r.x, r.y, r.width, thickness), color);
            Fill(new Rect(r.x, r.yMax - thickness, r.width, thickness), color);
            Fill(new Rect(r.x, r.y, thickness, r.height), color);
            Fill(new Rect(r.xMax - thickness, r.y, thickness, r.height), color);
        }

        private static Color Tint(Color color, float alpha)
        {
            return new Color(color.r, color.g, color.b, alpha);
        }

        private static Texture2D CreateCircleTexture(int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.hideFlags = HideFlags.HideAndDontSave;
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            float half = size * 0.5f;
            float radius = half - 1f;
            Color32[] pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x + 0.5f - half;
                    float dy = y + 0.5f - half;
                    float d = Mathf.Sqrt(dx * dx + dy * dy) - radius;
                    pixels[y * size + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(0.5f - d));
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply();
            return tex;
        }

        public static void Circle(Rect r, Color color)
        {
            if (r.width <= 0f || r.height <= 0f) return;
            if (circleTex == null) circleTex = CreateCircleTexture(32);
            Color old = GUI.color;
            GUI.color = new Color(color.r, color.g, color.b, color.a * old.a);
            GUI.DrawTexture(r, circleTex);
            GUI.color = old;
        }

        private static Texture2D RoundedTexture(int radius, bool ring)
        {
            Dictionary<int, Texture2D> cache = ring ? roundRingCache : roundTexCache;
            Texture2D tex;
            if (cache.TryGetValue(radius, out tex) && tex != null) return tex;
            int size = radius * 2 + 2;
            tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.hideFlags = HideFlags.HideAndDontSave;
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            Color32[] pixels = new Color32[size * size];
            float half = size * 0.5f;
            float rad = radius;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float px = x + 0.5f - half;
                    float py = y + 0.5f - half;
                    float qx = Mathf.Abs(px) - half + rad;
                    float qy = Mathf.Abs(py) - half + rad;
                    float mx = Mathf.Max(qx, 0f);
                    float my = Mathf.Max(qy, 0f);
                    float d = Mathf.Min(Mathf.Max(qx, qy), 0f) + Mathf.Sqrt(mx * mx + my * my) - rad;
                    float a = ring
                        ? Mathf.Clamp01(1f - Mathf.Abs(d + 0.5f))
                        : Mathf.Clamp01(0.5f - d);
                    pixels[y * size + x] = new Color(1f, 1f, 1f, a);
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply();
            cache[radius] = tex;
            return tex;
        }

        // Девятисрезовый прямоугольник со скруглёнными углами. Одна текстура
        // на радиус кэшируется, поэтому разные элементы не пересоздают её.
        public static void RoundRect(Rect r, float radius, Color color)
        {
            if (r.width <= 0f || r.height <= 0f) return;
            int rad = Mathf.Clamp(Mathf.RoundToInt(radius), 2, 24);
            Texture2D tex = RoundedTexture(rad, false);
            float corner = Mathf.Min(rad, Mathf.Min(r.width, r.height) * 0.5f);
            if (corner <= 1f) { Fill(r, color); return; }
            float u = corner / tex.width;
            float v = corner / tex.height;
            float uw = 1f / tex.width;
            float vh = 1f / tex.height;
            Color old = GUI.color;
            GUI.color = new Color(color.r, color.g, color.b, color.a * old.a);

            float x0 = r.x, x1 = r.x + corner, x2 = r.xMax - corner, x3 = r.xMax;
            float y0 = r.y, y1 = r.y + corner, y2 = r.yMax - corner, y3 = r.yMax;
            GUI.DrawTextureWithTexCoords(new Rect(x0, y0, corner, corner), tex, new Rect(0f, 1f - v, u, v));
            GUI.DrawTextureWithTexCoords(new Rect(x2, y0, corner, corner), tex, new Rect(1f - u, 1f - v, u, v));
            GUI.DrawTextureWithTexCoords(new Rect(x0, y2, corner, corner), tex, new Rect(0f, 0f, u, v));
            GUI.DrawTextureWithTexCoords(new Rect(x2, y2, corner, corner), tex, new Rect(1f - u, 0f, u, v));
            GUI.DrawTextureWithTexCoords(new Rect(x1, y0, x2 - x1, corner), tex, new Rect(u, 1f - v, uw, v));
            GUI.DrawTextureWithTexCoords(new Rect(x1, y2, x2 - x1, corner), tex, new Rect(u, 0f, uw, v));
            GUI.DrawTextureWithTexCoords(new Rect(x0, y1, corner, y2 - y1), tex, new Rect(0f, v, u, vh));
            GUI.DrawTextureWithTexCoords(new Rect(x2, y1, corner, y2 - y1), tex, new Rect(1f - u, v, u, vh));
            GUI.DrawTextureWithTexCoords(new Rect(x1, y1, x2 - x1, y2 - y1), tex, new Rect(u, v, uw, vh));
            GUI.color = old;
        }

        public static void RoundRectOutline(Rect r, float radius, Color color, float thickness)
        {
            int steps = Mathf.Max(1, Mathf.RoundToInt(thickness));
            for (int i = 0; i < steps; i++)
            {
                Rect rr = new Rect(r.x + i, r.y + i, r.width - i * 2f, r.height - i * 2f);
                if (rr.width <= 0f || rr.height <= 0f) return;
                int rad = Mathf.Clamp(Mathf.RoundToInt(radius) - i, 2, 24);
                Texture2D tex = RoundedTexture(rad, true);
                float corner = Mathf.Min(rad, Mathf.Min(rr.width, rr.height) * 0.5f);
                if (corner <= 1f) { Frame(rr, color, 1f); return; }
                float u = corner / tex.width;
                float v = corner / tex.height;
                float uw = 1f / tex.width;
                float vh = 1f / tex.height;
                Color old = GUI.color;
                GUI.color = new Color(color.r, color.g, color.b, color.a * old.a);
                float x0 = rr.x, x1 = rr.x + corner, x2 = rr.xMax - corner, x3 = rr.xMax;
                float y0 = rr.y, y1 = rr.y + corner, y2 = rr.yMax - corner, y3 = rr.yMax;
                GUI.DrawTextureWithTexCoords(new Rect(x0, y0, corner, corner), tex, new Rect(0f, 1f - v, u, v));
                GUI.DrawTextureWithTexCoords(new Rect(x2, y0, corner, corner), tex, new Rect(1f - u, 1f - v, u, v));
                GUI.DrawTextureWithTexCoords(new Rect(x0, y2, corner, corner), tex, new Rect(0f, 0f, u, v));
                GUI.DrawTextureWithTexCoords(new Rect(x2, y2, corner, corner), tex, new Rect(1f - u, 0f, u, v));
                GUI.DrawTextureWithTexCoords(new Rect(x1, y0, x2 - x1, corner), tex, new Rect(u, 1f - v, uw, v));
                GUI.DrawTextureWithTexCoords(new Rect(x1, y2, x2 - x1, corner), tex, new Rect(u, 0f, uw, v));
                GUI.DrawTextureWithTexCoords(new Rect(x0, y1, corner, y2 - y1), tex, new Rect(0f, v, u, vh));
                GUI.DrawTextureWithTexCoords(new Rect(x2, y1, corner, y2 - y1), tex, new Rect(1f - u, v, u, vh));
                GUI.DrawTextureWithTexCoords(new Rect(x1, y1, x2 - x1, y2 - y1), tex, new Rect(u, v, uw, vh));
                GUI.color = old;
            }
        }

    }
}
