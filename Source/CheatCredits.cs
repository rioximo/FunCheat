using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace OpenCodeCheats
{
    // Кастомные титры после прохождения игры с хотя бы одной включённой
    // функцией чита. Фон — картинка, текст справа, музыка на 47%;
    // когда песня заканчивается, игра возвращает в главное меню.
    public static class CheatCredits
    {
        private const float CreditsVolume = 0.47f;
        private const string MusicResource = "OpenCodeCheats.CreditsMusic.wav";
        private const string BackgroundResource = "OpenCodeCheats.CreditsBackground.png";
        // mimary — лучшие подружки (slowed down), 3:29.51.
        private const float FallbackSongLength = 209.51f;

        private const string CreditsTitle = "F U N C H E A T";

        private static string BuildCreditsText()
        {
            return CheatLoc.T("Идея и разработка") + "\n" +
                "rioximo\n" +
                "\n" +
                "GitHub\n" +
                "github.com/rioximo\n" +
                "\n" +
                "GameBanana\n" +
                "gamebanana.com/mods/754123\n" +
                "\n" +
                CheatLoc.T("Музыка") + "\n" +
                "mimary — лучшие подружки (slowed down)\n" +
                "Алёна Швец\n" +
                "\n" +
                "Baldi's Basics Plus\n" +
                "Basically Games\n" +
                "\n" +
                CheatLoc.T("Версия плагина 2.7.0") + "\n" +
                "\n" +
                CheatLoc.T("Ты прошёл все этажи школы,") + "\n" +
                CheatLoc.T("использовав хотя бы одну функцию чита.") + "\n" +
                "\n" +
                CheatLoc.T("Спасибо за игру!");
        }

        private static bool active;
        private static bool runUsedCheat;
        private static int floorsFinished;
        private static float scanTimer;
        private static float startTime;
        private static float songLength;
        private static AudioSource source;
        private static AudioClip clip;
        private static Texture2D background;
        private static bool backgroundTried;
        private static GUIStyle creditsStyle;
        private static GUIStyle titleStyle;
        private static float pendingWinSince;
        private static bool sawDancingBaldi;
        private static float savedTimeScale = 1f;
        private static float muteScanTimer;
        private static readonly List<AudioSource> mutedSources = new List<AudioSource>();

        public static bool Active
        {
            get { return active; }
        }

        public static void MarkCheatUsed()
        {
            if (!active)
            {
                runUsedCheat = true;
            }
        }

        public static void Update()
        {
            if (active)
            {
                UpdateActive();
                return;
            }

            try
            {
                string sceneName = "";
                try
                {
                    sceneName = SceneManager.GetActiveScene().name;
                }
                catch (Exception)
                {
                }

                if (string.Equals(sceneName, "MainMenu", StringComparison.OrdinalIgnoreCase))
                {
                    runUsedCheat = false;
                    floorsFinished = 0;
                    pendingWinSince = 0f;
                    sawDancingBaldi = false;
                    return;
                }

                if (CheatState.AnyCheatActive() || CheatNullStyle.IsActive || CheatFloors.SecretActive)
                {
                    runUsedCheat = true;
                }

                scanTimer -= Time.unscaledDeltaTime;
                if (scanTimer > 0f)
                {
                    return;
                }
                scanTimer = 0.25f;

                if (!runUsedCheat)
                {
                    return;
                }

                if (pendingWinSince > 0f)
                {
                    HandleNormalWinPending();
                    return;
                }

                UnityEngine.Object completionObject = FindCompletionObject();
                bool placeholderWin = completionObject is PlaceholderWinManager;
                if (placeholderWin || IsCompletionScene(sceneName) || IsFinalElevatorFinishing() ||
                    IsSecretFloorCompleted() || completionObject != null)
                {
                    if (IsNormalStoryManager())
                    {
                        BeginNormalWinPending();
                    }
                    else
                    {
                        StartCredits();
                    }
                }
            }
            catch (Exception)
            {
            }
        }

        private static bool IsCompletionScene(string sceneName)
        {
            if (string.IsNullOrEmpty(sceneName))
            {
                return false;
            }
            return sceneName.IndexOf("PlaceholderWin", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   sceneName.IndexOf("Win", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   sceneName.IndexOf("Credit", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   sceneName.IndexOf("Ending", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static UnityEngine.Object FindCompletionObject()
        {
            try
            {
                PlaceholderWinManager win = UnityEngine.Object.FindObjectOfType<PlaceholderWinManager>();
                if (win != null)
                {
                    return win;
                }
            }
            catch (Exception)
            {
            }
            try
            {
                ChallengeWin challenge = UnityEngine.Object.FindObjectOfType<ChallengeWin>();
                if (challenge != null)
                {
                    return challenge;
                }
            }
            catch (Exception)
            {
            }
            try
            {
                DemoWinScene demo = UnityEngine.Object.FindObjectOfType<DemoWinScene>();
                if (demo != null)
                {
                    return demo;
                }
            }
            catch (Exception)
            {
            }
            try
            {
                return UnityEngine.Object.FindObjectOfType<Credits>();
            }
            catch (Exception)
            {
                return null;
            }
        }

        // Вызывается Harmony-патчем после завершения этажа в любом режиме.
        public static void OnLevelFinished(BaseGameManager manager)
        {
            if (active || manager == null)
            {
                return;
            }
            try
            {
                if (CheatState.AnyCheatActive())
                {
                    runUsedCheat = true;
                }
            }
            catch (Exception)
            {
            }
            if (!runUsedCheat)
            {
                return;
            }

            floorsFinished++;
            bool final = false;
            try
            {
                final = manager.levelObject != null && manager.levelObject.finalLevel;
            }
            catch (Exception)
            {
            }
            try
            {
                if (!final && !(manager is EndlessGameManager))
                {
                    if (manager.CurrentLevel >= 5 || floorsFinished >= 5)
                    {
                        final = true;
                    }
                }
            }
            catch (Exception)
            {
            }

            if (final)
            {
                if (manager is MainGameManager)
                {
                    BeginNormalWinPending();
                }
                else
                {
                    StartCredits();
                }
            }
        }

        private static bool IsNormalStoryManager()
        {
            try
            {
                BaseGameManager manager = Singleton<BaseGameManager>.Instance;
                return manager is MainGameManager;
            }
            catch (Exception)
            {
                return false;
            }
        }

        private static void BeginNormalWinPending()
        {
            if (pendingWinSince <= 0f)
            {
                pendingWinSince = Time.unscaledTime;
                sawDancingBaldi = false;
            }
        }

        private static void HandleNormalWinPending()
        {
            // В обычном режиме сначала идёт поздравление Балди на сцене победы:
            // титры стартуют только после его танца, либо через 15 секунд как запасной вариант.
            float waited = Time.unscaledTime - pendingWinSince;
            bool dancing = IsDancingBaldiActive();
            if (dancing)
            {
                sawDancingBaldi = true;
            }
            if ((sawDancingBaldi && !dancing) || waited >= 15f)
            {
                pendingWinSince = 0f;
                sawDancingBaldi = false;
                StartCredits();
            }
        }

        private static bool IsDancingBaldiActive()
        {
            try
            {
                PlaceholderWinManager win = UnityEngine.Object.FindObjectOfType<PlaceholderWinManager>();
                if (win == null)
                {
                    return false;
                }
                FieldInfo field = Compat.ResolveField(typeof(PlaceholderWinManager), "dancingBaldi",
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.FlattenHierarchy);
                if (field == null)
                {
                    return false;
                }
                Component dancing = field.GetValue(win) as Component;
                return dancing != null && dancing.gameObject.activeInHierarchy;
            }
            catch (Exception)
            {
                return false;
            }
        }

        private static bool IsSecretFloorCompleted()
        {
            try
            {
                return CheatFloors.SecretActive && CheatFloors.SecretTarget > 0 &&
                       CheatFloors.SecretFound >= CheatFloors.SecretTarget;
            }
            catch (Exception)
            {
                return false;
            }
        }

        private static bool IsFinalElevatorFinishing()
        {
            try
            {
                BaseGameManager manager = Singleton<BaseGameManager>.Instance;
                if (manager == null || manager.levelObject == null || !manager.levelObject.finalLevel)
                {
                    return false;
                }
                EnvironmentController ec = CheatState.Ec;
                if (ec == null || ec.Elevators == null)
                {
                    return false;
                }
                for (int i = 0; i < ec.Elevators.Count; i++)
                {
                    Elevator elevator = ec.Elevators[i];
                    if (elevator != null && elevator.CurrentState == ElevatorState.FinishingLevel)
                    {
                        return true;
                    }
                }
            }
            catch (Exception)
            {
            }
            return false;
        }

        private static void StartCredits()
        {
            if (active)
            {
                return;
            }
            active = true;
            startTime = Time.unscaledTime;
            songLength = FallbackSongLength;
            savedTimeScale = Time.timeScale;
            Time.timeScale = 0f;
            muteScanTimer = 0f;

            EnsureBackground();

            if (source == null)
            {
                if (clip == null)
                {
                    clip = LoadCreditsClip();
                }
                if (clip != null)
                {
                    try
                    {
                        GameObject go = new GameObject("OpenCodeCheats_CreditsMusic");
                        go.hideFlags = HideFlags.HideAndDontSave;
                        UnityEngine.Object.DontDestroyOnLoad(go);
                        source = go.AddComponent<AudioSource>();
                        source.clip = clip;
                        source.playOnAwake = false;
                        source.loop = false;
                        source.spatialBlend = 0f;
                        source.volume = CreditsVolume;
                        source.pitch = 1f;
                        source.priority = 0;
                        source.ignoreListenerPause = true;
                        source.Play();
                        if (clip.length > 0f)
                        {
                            songLength = clip.length;
                        }
                    }
                    catch (Exception)
                    {
                        source = null;
                    }
                }
            }
        }

        private static void UpdateActive()
        {
            if (Time.timeScale != 0f)
            {
                Time.timeScale = 0f;
            }
            muteScanTimer -= Time.unscaledDeltaTime;
            if (muteScanTimer <= 0f)
            {
                muteScanTimer = 0.25f;
                MuteOtherSources();
            }

            float total = songLength > 0f ? songLength : FallbackSongLength;
            float elapsed = Time.unscaledTime - startTime;
            bool ended = elapsed >= total;
            if (!ended && source != null && elapsed > 2f && !source.isPlaying &&
                source.clip != null && source.time >= total - 0.25f)
            {
                ended = true;
            }
            if (ended)
            {
                Finish();
            }
        }

        private static void MuteOtherSources()
        {
            try
            {
                AudioSource[] all = UnityEngine.Object.FindObjectsOfType<AudioSource>();
                for (int i = 0; i < all.Length; i++)
                {
                    AudioSource s = all[i];
                    if (s == null || s == source || s.mute)
                    {
                        continue;
                    }
                    s.mute = true;
                    if (!mutedSources.Contains(s))
                    {
                        mutedSources.Add(s);
                    }
                }
            }
            catch (Exception)
            {
            }
        }

        private static void UnmuteAllSources()
        {
            for (int i = 0; i < mutedSources.Count; i++)
            {
                try
                {
                    if (mutedSources[i] != null)
                    {
                        mutedSources[i].mute = false;
                    }
                }
                catch (Exception)
                {
                }
            }
            mutedSources.Clear();
        }

        private static void Finish()
        {
            active = false;
            runUsedCheat = false;
            floorsFinished = 0;
            pendingWinSince = 0f;
            sawDancingBaldi = false;
            Time.timeScale = savedTimeScale > 0f ? savedTimeScale : 1f;
            UnmuteAllSources();
            if (source != null)
            {
                try
                {
                    source.Stop();
                    UnityEngine.Object.Destroy(source.gameObject);
                }
                catch (Exception)
                {
                }
                source = null;
            }
            try
            {
                SceneManager.LoadScene("MainMenu");
            }
            catch (Exception ex)
            {
                try
                {
                    Debug.LogWarning("FunCheat credits: could not load MainMenu: " + ex.Message);
                }
                catch (Exception)
                {
                }
            }
        }

        public static void Draw()
        {
            if (!active)
            {
                return;
            }

            float total = songLength > 0f ? songLength : FallbackSongLength;
            float progress = Mathf.Clamp01((Time.unscaledTime - startTime) / total);
            float tNow = Time.unscaledTime - startTime;

            Texture2D tex = EnsureBackground();
            GUI.color = Color.white;
            if (tex != null)
            {
                float scale = Mathf.Max(Screen.width / (float)tex.width, Screen.height / (float)tex.height);
                scale *= 1.03f + 0.09f * progress;
                float w = tex.width * scale;
                float h = tex.height * scale;
                float panX = -progress * 36f;
                GUI.DrawTexture(new Rect((Screen.width - w) * 0.5f + panX, (Screen.height - h) * 0.5f, w, h),
                    tex, ScaleMode.StretchToFill, true, 0f);
            }
            else
            {
                GUI.color = new Color(0.10f, 0.03f, 0.16f, 1f);
                GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);
                GUI.color = Color.white;
            }

            DrawFloatingSparks();
            DrawBottomShade();
            DrawVignette();
            float fade = Mathf.Min(Mathf.Clamp01(progress / 0.05f), Mathf.Clamp01((1f - progress) / 0.05f));

            float columnX = Screen.width * 0.55f + Mathf.Sin(tNow * 0.6f) * 6f;
            float columnWidth = Screen.width * 0.42f;
            GUIStyle style = GetCreditsStyle();
            float baseSize = Mathf.Clamp(Screen.height / 26f, 18f, 36f);
            style.fontSize = Mathf.RoundToInt(baseSize + Mathf.Sin(tNow * 2.2f) * 1.5f);
            string creditsText = BuildCreditsText();
            float textHeight = style.CalcHeight(new GUIContent(creditsText), columnWidth);
            GUIStyle title = GetTitleStyle();
            float titleHeight = title.CalcHeight(new GUIContent(CreditsTitle), columnWidth);
            float groupHeight = titleHeight + 28f + textHeight;
            float startY = Screen.height + 30f;
            float endY = -groupHeight - 30f;
            float y = startY + (endY - startY) * progress;
            Rect titleRect = new Rect(columnX, y, columnWidth, titleHeight);
            Rect rect = new Rect(columnX, y + titleHeight + 28f, columnWidth, textHeight);

            DrawAccentLine(rect.x, y - 14f, rect.width, fade);
            DrawAccentLine(rect.x, y + groupHeight + 10f, rect.width, fade);

            title.normal.textColor = new Color(1f, 0.55f, 0.15f, 0.35f * fade);
            GUI.Label(new Rect(titleRect.x - 2f, titleRect.y - 2f, titleRect.width, titleRect.height), CreditsTitle, title);
            GUI.Label(new Rect(titleRect.x + 2f, titleRect.y + 2f, titleRect.width, titleRect.height), CreditsTitle, title);
            title.normal.textColor = new Color(1f, 1f, 1f, fade);
            GUI.Label(titleRect, CreditsTitle, title);

            style.normal.textColor = new Color(0f, 0f, 0f, 0.45f * fade);
            GUI.Label(new Rect(rect.x + 2f, rect.y + 2f, rect.width, rect.height), creditsText, style);
            style.normal.textColor = new Color(1f, 1f, 1f, fade);
            GUI.Label(rect, creditsText, style);
            GUI.color = Color.white;
        }

        private static GUIStyle GetTitleStyle()
        {
            if (titleStyle == null)
            {
                titleStyle = new GUIStyle(GUI.skin.label);
                titleStyle.alignment = TextAnchor.UpperCenter;
                titleStyle.wordWrap = false;
                titleStyle.richText = false;
                titleStyle.fontStyle = FontStyle.Bold;
            }
            titleStyle.fontSize = Mathf.RoundToInt(Mathf.Clamp(Screen.height / 11f, 36f, 76f));
            titleStyle.normal.textColor = Color.white;
            return titleStyle;
        }

        private static void DrawVignette()
        {
            const int steps = 10;
            float strip = 14f;
            for (int i = 0; i < steps; i++)
            {
                float alpha = 0.055f * (steps - i);
                GUI.color = new Color(0f, 0f, 0f, alpha);
                GUI.DrawTexture(new Rect(0f, i * strip, Screen.width, strip), Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(0f, Screen.height - (i + 1) * strip, Screen.width, strip), Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(i * strip, 0f, strip, Screen.height), Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(Screen.width - (i + 1) * strip, 0f, strip, Screen.height), Texture2D.whiteTexture);
            }
            GUI.color = Color.white;
        }

        private static void DrawAccentLine(float x, float y, float width, float fade)
        {
            GUI.color = new Color(1f, 0.55f, 0.15f, 0.75f * fade);
            GUI.DrawTexture(new Rect(x, y, width, 2f), Texture2D.whiteTexture);
            GUI.color = Color.white;
        }

        private static void DrawBottomShade()
        {
            for (int i = 0; i < 3; i++)
            {
                float h = Screen.height * 0.08f;
                GUI.color = new Color(0f, 0f, 0f, 0.10f + i * 0.08f);
                GUI.DrawTexture(new Rect(0f, Screen.height - (i + 1) * h, Screen.width, h), Texture2D.whiteTexture);
            }
            GUI.color = Color.white;
        }

        private static void DrawFloatingSparks()
        {
            float t = Time.unscaledTime - startTime;
            for (int i = 0; i < 42; i++)
            {
                float seed = i * 12.9898f;
                float fx = Frac(Mathf.Sin(seed) * 43758.5453f);
                float fy = Frac(Mathf.Sin(seed * 1.7f + 4.2f) * 12543.1234f);
                float speed = 12f + (i % 5) * 5f;
                float yy = Screen.height - Mathf.Repeat(fy * Screen.height + t * speed, Screen.height + 40f) + 20f;
                float xx = fx * Screen.width + Mathf.Sin(t * 0.7f + seed) * 18f;
                float tw = 0.5f + 0.5f * Mathf.Sin(t * (2f + (i % 3)) + seed * 3f);
                float size = 2f + (i % 3);
                if (i % 3 == 0)
                {
                    GUI.color = new Color(1f, 1f, 1f, 0.50f * tw);
                }
                else
                {
                    GUI.color = new Color(1f, 0.60f, 0.15f, 0.65f * tw);
                }
                GUI.DrawTexture(new Rect(xx, yy, size, size), Texture2D.whiteTexture);
            }
            GUI.color = Color.white;
        }

        private static float Frac(float v)
        {
            return v - Mathf.Floor(v);
        }

        private static GUIStyle GetCreditsStyle()
        {
            if (creditsStyle == null)
            {
                creditsStyle = new GUIStyle(GUI.skin.label);
                creditsStyle.alignment = TextAnchor.UpperCenter;
                creditsStyle.wordWrap = true;
                creditsStyle.richText = false;
            }
            creditsStyle.fontSize = Mathf.RoundToInt(Mathf.Clamp(Screen.height / 26f, 18f, 36f));
            creditsStyle.normal.textColor = Color.white;
            return creditsStyle;
        }

        private static Texture2D EnsureBackground()
        {
            if (background != null)
            {
                return background;
            }
            if (backgroundTried)
            {
                return background;
            }
            backgroundTried = true;
            background = LoadBackgroundTexture();
            if (background == null)
            {
                background = CreateFallbackBackground();
            }
            return background;
        }

        private static Texture2D LoadBackgroundTexture()
        {
            try
            {
                Assembly asm = Assembly.GetExecutingAssembly();
                Stream stream = asm.GetManifestResourceStream(BackgroundResource);
                if (stream == null)
                {
                    string[] names = asm.GetManifestResourceNames();
                    for (int i = 0; i < names.Length; i++)
                    {
                        if (names[i].EndsWith("CreditsBackground.png", StringComparison.OrdinalIgnoreCase))
                        {
                            stream = asm.GetManifestResourceStream(names[i]);
                            break;
                        }
                    }
                }
                if (stream == null)
                {
                    return null;
                }

                byte[] data;
                using (stream)
                {
                    data = new byte[stream.Length];
                    int read = 0;
                    while (read < data.Length)
                    {
                        int chunk = stream.Read(data, read, data.Length - read);
                        if (chunk <= 0)
                        {
                            break;
                        }
                        read += chunk;
                    }
                }

                Texture2D tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                tex.hideFlags = HideFlags.HideAndDontSave;
                if (!tex.LoadImage(data))
                {
                    UnityEngine.Object.Destroy(tex);
                    return null;
                }
                tex.filterMode = FilterMode.Bilinear;
                tex.wrapMode = TextureWrapMode.Clamp;
                return tex;
            }
            catch (Exception)
            {
                return null;
            }
        }

        private static Texture2D CreateFallbackBackground()
        {
            Texture2D tex = new Texture2D(4, 64, TextureFormat.RGBA32, false);
            tex.hideFlags = HideFlags.HideAndDontSave;
            for (int y = 0; y < 64; y++)
            {
                float v = y / 63f;
                Color c;
                if (v > 0.55f)
                {
                    c = Color.Lerp(new Color(0.55f, 0.20f, 0.55f), new Color(0.25f, 0.05f, 0.35f), (v - 0.55f) / 0.45f);
                }
                else if (v > 0.30f)
                {
                    c = Color.Lerp(new Color(1f, 0.45f, 0.10f), new Color(0.55f, 0.20f, 0.55f), (v - 0.30f) / 0.25f);
                }
                else
                {
                    c = Color.Lerp(new Color(0.05f, 0.25f, 0.05f), new Color(1f, 0.45f, 0.10f), v / 0.30f);
                }
                for (int x = 0; x < 4; x++)
                {
                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply(false, false);
            return tex;
        }

        private static AudioClip LoadCreditsClip()
        {
            try
            {
                Assembly asm = Assembly.GetExecutingAssembly();
                Stream stream = asm.GetManifestResourceStream(MusicResource);
                if (stream == null)
                {
                    string[] names = asm.GetManifestResourceNames();
                    for (int i = 0; i < names.Length; i++)
                    {
                        if (names[i].EndsWith("CreditsMusic.wav", StringComparison.OrdinalIgnoreCase))
                        {
                            stream = asm.GetManifestResourceStream(names[i]);
                            break;
                        }
                    }
                }
                if (stream == null)
                {
                    return null;
                }

                byte[] data;
                using (stream)
                {
                    data = new byte[stream.Length];
                    int read = 0;
                    while (read < data.Length)
                    {
                        int chunk = stream.Read(data, read, data.Length - read);
                        if (chunk <= 0)
                        {
                            break;
                        }
                        read += chunk;
                    }
                }

                if (data.Length > 2 && data[0] == 0x1f && data[1] == 0x8b)
                {
                    data = Gunzip(data);
                }
                if (data == null || data.Length < 44)
                {
                    return null;
                }

                int channels = 1;
                int sampleRate = 44100;
                int bits = 16;
                int dataOffset = 44;
                int dataSize = data.Length - 44;

                int pos = 12;
                while (pos + 8 <= data.Length)
                {
                    string id = Encoding.ASCII.GetString(data, pos, 4);
                    int size = BitConverter.ToInt32(data, pos + 4);
                    if (id == "fmt " && pos + 16 <= data.Length)
                    {
                        channels = BitConverter.ToUInt16(data, pos + 10);
                        sampleRate = BitConverter.ToInt32(data, pos + 12);
                        bits = BitConverter.ToUInt16(data, pos + 22);
                    }
                    else if (id == "data")
                    {
                        dataOffset = pos + 8;
                        dataSize = size;
                        break;
                    }
                    pos += 8 + size;
                    if ((size & 1) != 0)
                    {
                        pos++;
                    }
                }

                if (channels < 1 || channels > 2 || sampleRate < 8000 ||
                    (bits != 16 && bits != 8) || dataOffset < 0 || dataOffset >= data.Length)
                {
                    return null;
                }

                dataSize = Mathf.Min(dataSize, data.Length - dataOffset);
                int bytesPerSample = bits == 16 ? 2 : 1;
                int frameSize = bytesPerSample * channels;
                int frameCount = dataSize / frameSize;
                if (frameCount <= 0)
                {
                    return null;
                }

                AudioClip clip = AudioClip.Create("OpenCodeCheats_CreditsMusic", frameCount, channels, sampleRate, false);
                float[] samples = new float[frameCount * channels];
                if (bits == 16)
                {
                    for (int i = 0; i < samples.Length; i++)
                    {
                        int offset = dataOffset + i * 2;
                        short value = offset + 1 < data.Length
                            ? BitConverter.ToInt16(data, offset) : (short)0;
                        samples[i] = value / 32768f;
                    }
                }
                else
                {
                    for (int i = 0; i < samples.Length; i++)
                    {
                        int offset = dataOffset + i;
                        byte value = offset < data.Length ? data[offset] : (byte)128;
                        samples[i] = (value - 128) / 128f;
                    }
                }
                clip.SetData(samples, 0);
                return clip;
            }
            catch (Exception)
            {
                return null;
            }
        }

        private static byte[] Gunzip(byte[] data)
        {
            try
            {
                using (MemoryStream input = new MemoryStream(data))
                using (GZipStream gzip = new GZipStream(input, CompressionMode.Decompress))
                using (MemoryStream output = new MemoryStream())
                {
                    byte[] buffer = new byte[81920];
                    int read;
                    while ((read = gzip.Read(buffer, 0, buffer.Length)) > 0)
                    {
                        output.Write(buffer, 0, read);
                    }
                    return output.ToArray();
                }
            }
            catch (Exception)
            {
                return null;
            }
        }
    }
}
