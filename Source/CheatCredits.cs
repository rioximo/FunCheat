using System;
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

        private const string CreditsText =
            "FUNCHEAT\n" +
            "\n" +
            "Идея и разработка\n" +
            "rioximo\n" +
            "\n" +
            "GitHub\n" +
            "github.com/rioximo\n" +
            "\n" +
            "Музыка\n" +
            "mimary — лучшие подружки (slowed down)\n" +
            "Алёна Швец\n" +
            "\n" +
            "Baldi's Basics Plus\n" +
            "Basically Games\n" +
            "\n" +
            "Версия плагина 2.7.0\n" +
            "\n" +
            "Ты прошёл всю игру,\n" +
            "использовав хотя бы одну функцию чита.\n" +
            "\n" +
            "Спасибо за игру!";

        private static bool active;
        private static bool runUsedCheat;
        private static float scanTimer;
        private static float startTime;
        private static float songLength;
        private static AudioSource source;
        private static AudioClip clip;
        private static Texture2D background;
        private static bool backgroundTried;
        private static GUIStyle creditsStyle;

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

                if (IsCompletionScene(sceneName) || IsFinalElevatorFinishing() || FindPlaceholderWinManager() != null)
                {
                    StartCredits();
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

        private static PlaceholderWinManager FindPlaceholderWinManager()
        {
            try
            {
                return UnityEngine.Object.FindObjectOfType<PlaceholderWinManager>();
            }
            catch (Exception)
            {
                return null;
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

        private static void Finish()
        {
            active = false;
            runUsedCheat = false;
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

            Texture2D tex = EnsureBackground();
            GUI.color = Color.white;
            if (tex != null)
            {
                float scale = Mathf.Max(Screen.width / (float)tex.width, Screen.height / (float)tex.height);
                float w = tex.width * scale;
                float h = tex.height * scale;
                GUI.DrawTexture(new Rect((Screen.width - w) * 0.5f, (Screen.height - h) * 0.5f, w, h),
                    tex, ScaleMode.StretchToFill, true, 0f);
            }
            else
            {
                GUI.color = new Color(0.10f, 0.03f, 0.16f, 1f);
                GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);
                GUI.color = Color.white;
            }

            float total = songLength > 0f ? songLength : FallbackSongLength;
            float progress = Mathf.Clamp01((Time.unscaledTime - startTime) / total);

            float columnX = Screen.width * 0.55f;
            float columnWidth = Screen.width * 0.42f;
            GUIStyle style = GetCreditsStyle();
            float textHeight = style.CalcHeight(new GUIContent(CreditsText), columnWidth);
            float startY = Screen.height + 30f;
            float endY = -textHeight - 30f;
            float y = startY + (endY - startY) * progress;
            Rect rect = new Rect(columnX, y, columnWidth, textHeight);

            style.normal.textColor = new Color(0f, 0f, 0f, 0.45f);
            GUI.Label(new Rect(rect.x + 2f, rect.y + 2f, rect.width, rect.height), CreditsText, style);
            style.normal.textColor = Color.white;
            GUI.Label(rect, CreditsText, style);
            GUI.color = Color.white;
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
