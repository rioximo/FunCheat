using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.SceneManagement;

namespace OpenCodeCheats
{
    // Своя фоновая музыка пользователя. Трек стартует только после
    // вступительной мелодии, громкость меняется в реальном времени,
    // а пауза игры (AudioListener.pause) останавливает и продолжает его
    // с того же места. Источник живёт между сценами.
    internal static class CheatMusic
    {
        private const string ObjectName = "OpenCodeCheats_CustomMusic";
        private const int MaxListedEntries = 80;

        private static AudioSource source;
        private static AudioClip clip;
        private static UnityWebRequest request;
        private static bool loading;
        private static string loadingPath = "";
        private static string loadedPath = "";
        private static string attemptedPath = "";
        private static string error = "";
        private static bool started;
        private static float lastVolume = -1f;
        private static string lastScene = "";

        private static float scanTimer;
        private static bool happyPresent;

        private static string browseDir = "";
        private static bool browseOpen;
        private static string browseLoadedDir = "";
        private static readonly List<string> browseDirs = new List<string>();
        private static readonly List<string> browseFiles = new List<string>();

        public static bool BrowseOpen
        {
            get { return browseOpen; }
        }

        public static string BrowseDir
        {
            get
            {
                if (string.IsNullOrEmpty(browseDir))
                {
                    SetBrowseDir(DefaultBrowseDir());
                }
                return browseDir;
            }
        }

        public static List<string> BrowseDirs
        {
            get
            {
                EnsureBrowseList();
                return browseDirs;
            }
        }

        public static List<string> BrowseFiles
        {
            get
            {
                EnsureBrowseList();
                return browseFiles;
            }
        }

        public static void Update()
        {
            EnsureSource();
            ApplyVolume();
            PollLoad();

            string scene = "";
            try
            {
                scene = SceneManager.GetActiveScene().name;
            }
            catch (Exception)
            {
            }
            bool mainMenu = string.Equals(scene, "MainMenu", StringComparison.OrdinalIgnoreCase);
            if (mainMenu && lastScene != scene)
            {
                Stop();
            }
            lastScene = scene;

            if (!CheatState.CustomMusicEnabled)
            {
                if (started)
                {
                    Stop();
                }
                return;
            }

            if (clip == null)
            {
                string path = CheatState.CustomMusicPath;
                if (!loading && !string.IsNullOrEmpty(path) && path != attemptedPath && File.Exists(path))
                {
                    LoadTrack(path);
                }
                return;
            }

            // Музыка принадлежит только обычному этажу. В лифте, магазине
            // Джонни (Pitstop) и при загрузке между этажами останавливаем
            // дорожку и сбрасываем started, чтобы следующий этаж снова ждал
            // свою вступительную мелодию.
            if (mainMenu || IsWorldBlocked())
            {
                if (started)
                {
                    Stop();
                }
                return;
            }

            if (started)
            {
                return;
            }

            if (CanStart())
            {
                started = true;
                try
                {
                    source.Play();
                }
                catch (Exception)
                {
                }
            }
        }

        // Блокировка вне обычного этажа. Лифт с итогами, магазин Джонни
        // и полевые поездки (всё, чем управляет PitstopGameManager), а также
        // загрузка/неготовность менеджера останавливают дорожку и сбрасывают
        // started, чтобы следующий этаж снова ждал свою вступительную мелодию.
        private static bool IsWorldBlocked()
        {
            try
            {
                BaseGameManager manager = Singleton<BaseGameManager>.Instance;
                if (manager == null || !manager.GameReady)
                {
                    return true;
                }
                if (manager is PitstopGameManager)
                {
                    return true;
                }
                return ElevatorScreen.Instance != null;
            }
            catch (Exception)
            {
                return true;
            }
        }

        // Условие «вступление закончилось»: игра готова, MIDI молчит,
        // Happy Baldi уже отработал, и список звуков не на паузе.
        private static bool CanStart()
        {
            try
            {
                if (AudioListener.pause)
                {
                    return false;
                }
                BaseGameManager manager = Singleton<BaseGameManager>.Instance;
                if (manager == null || !manager.GameReady)
                {
                    return false;
                }
                if (manager is PitstopGameManager || ElevatorScreen.Instance != null)
                {
                    return false;
                }
                MusicManager music = Singleton<MusicManager>.Instance;
                if (music != null && music.MidiPlaying)
                {
                    return false;
                }
                scanTimer -= Time.unscaledDeltaTime;
                if (scanTimer <= 0f)
                {
                    scanTimer = 0.25f;
                    happyPresent = UnityEngine.Object.FindObjectOfType<HappyBaldi>() != null;
                }
                return !happyPresent;
            }
            catch (Exception)
            {
                return false;
            }
        }

        private static void EnsureSource()
        {
            if (source != null)
            {
                return;
            }
            try
            {
                GameObject go = new GameObject(ObjectName);
                go.hideFlags = HideFlags.HideAndDontSave;
                UnityEngine.Object.DontDestroyOnLoad(go);
                source = go.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.loop = true;
                source.spatialBlend = 0f;
                source.pitch = 1f;
                source.priority = 16;
                // Не игнорируем паузу слушателя: игра ставит AudioListener.pause
                // при паузе, и трек сам остановится и продолжится с того же места.
                source.ignoreListenerPause = false;
                source.volume = Mathf.Clamp01(CheatState.CustomMusicVolume);
                lastVolume = source.volume;
            }
            catch (Exception)
            {
                source = null;
            }
        }

        private static void ApplyVolume()
        {
            if (source == null)
            {
                return;
            }
            float volume = Mathf.Clamp01(CheatState.CustomMusicVolume);
            if (lastVolume < 0f || Mathf.Abs(lastVolume - volume) > 0.0001f)
            {
                lastVolume = volume;
                source.volume = volume;
            }
        }

        public static void OnToggled(bool enabled)
        {
            if (!enabled)
            {
                Stop();
                return;
            }
            if (clip == null && !loading && !string.IsNullOrEmpty(CheatState.CustomMusicPath))
            {
                LoadTrack(CheatState.CustomMusicPath);
            }
        }

        public static void LoadTrack(string path)
        {
            path = path == null ? "" : path.Trim();
            if (path.Length == 0)
            {
                error = "Файл не выбран";
                return;
            }
            attemptedPath = path;
            if (!File.Exists(path))
            {
                error = "Файл не найден";
                return;
            }
            AudioType type = TypeFor(path);
            if (type == AudioType.UNKNOWN)
            {
                error = "Формат не поддерживается";
                return;
            }
            BeginLoad(path, type);
        }

        private static void BeginLoad(string path, AudioType type)
        {
            CancelLoad();
            Stop();
            ClearClip();
            error = "";
            loadingPath = path;
            loading = true;
            try
            {
                request = UnityWebRequestMultimedia.GetAudioClip(new Uri(Path.GetFullPath(path)).AbsoluteUri, type);
                DownloadHandlerAudioClip handler = request.downloadHandler as DownloadHandlerAudioClip;
                if (handler != null)
                {
                    // Потоковое чтение поддерживаем для сжатых форматов;
                    // WAV декодируется целиком.
                    handler.streamAudio = type == AudioType.MPEG || type == AudioType.OGGVORBIS;
                }
                request.SendWebRequest();
            }
            catch (Exception ex)
            {
                loading = false;
                error = ex.Message;
                if (request != null)
                {
                    try
                    {
                        request.Dispose();
                    }
                    catch (Exception)
                    {
                    }
                    request = null;
                }
            }
        }

        private static AudioType TypeFor(string path)
        {
            string ext = Path.GetExtension(path).ToLowerInvariant();
            if (ext == ".wav")
            {
                return AudioType.WAV;
            }
            if (ext == ".ogg")
            {
                return AudioType.OGGVORBIS;
            }
            if (ext == ".mp3")
            {
                return AudioType.MPEG;
            }
            if (IsAac(path))
            {
                return AudioType.ACC;
            }
            return AudioType.UNKNOWN;
        }

        private static bool IsAac(string path)
        {
            string ext = Path.GetExtension(path).ToLowerInvariant();
            return ext == ".m4a" || ext == ".aac" || ext == ".m4b";
        }

        private static bool IsSupportedFile(string path)
        {
            string ext = Path.GetExtension(path).ToLowerInvariant();
            return ext == ".wav" || ext == ".ogg" || ext == ".mp3" || IsAac(path);
        }

        // M4A/AAC в первую очередь пробуем как ACC, затем как MPEG:
        // набор поддерживаемых кодеков зависит от платформы Unity.
        private static AudioType FallbackType(string path)
        {
            return IsAac(path) ? AudioType.MPEG : AudioType.UNKNOWN;
        }

        private static void PollLoad()
        {
            if (!loading || request == null || !request.isDone)
            {
                return;
            }
            bool ok = request.result == UnityWebRequest.Result.Success;
            string requestError = request.error;
            AudioClip loaded = null;
            try
            {
                if (ok)
                {
                    DownloadHandlerAudioClip handler = request.downloadHandler as DownloadHandlerAudioClip;
                    loaded = handler == null ? null : handler.audioClip;
                }
            }
            catch (Exception ex)
            {
                requestError = ex.Message;
            }
            string path = loadingPath;
            try
            {
                request.Dispose();
            }
            catch (Exception)
            {
            }
            request = null;

            if (loaded != null)
            {
                loading = false;
                clip = loaded;
                loadedPath = path;
                attemptedPath = path;
                error = "";
                if (source != null)
                {
                    source.clip = clip;
                }
                CheatUI.NotifyRaw(CheatLoc.T("Трек загружен: ") + Path.GetFileName(path), CheatUI.Success);
                return;
            }

            AudioType fallback = FallbackType(path);
            if (fallback != AudioType.UNKNOWN)
            {
                BeginLoad(path, fallback);
                return;
            }

            loading = false;
            if (ok)
            {
                error = "Не удалось прочитать аудиофайл";
            }
            else
            {
                error = string.IsNullOrEmpty(requestError) ? "Не удалось загрузить файл" : requestError;
            }
        }

        private static void CancelLoad()
        {
            loading = false;
            if (request != null)
            {
                try
                {
                    request.Abort();
                }
                catch (Exception)
                {
                }
                try
                {
                    request.Dispose();
                }
                catch (Exception)
                {
                }
                request = null;
            }
        }

        private static void ClearClip()
        {
            if (source != null)
            {
                source.clip = null;
            }
            if (clip != null)
            {
                try
                {
                    UnityEngine.Object.Destroy(clip);
                }
                catch (Exception)
                {
                }
            }
            clip = null;
            loadedPath = "";
        }

        public static void Stop()
        {
            started = false;
            if (source != null)
            {
                try
                {
                    source.Stop();
                }
                catch (Exception)
                {
                }
            }
        }

        public static void Cleanup()
        {
            CancelLoad();
            ClearClip();
            if (source != null)
            {
                try
                {
                    UnityEngine.Object.Destroy(source.gameObject);
                }
                catch (Exception)
                {
                }
                source = null;
            }
            started = false;
            lastScene = "";
        }

        public static string StatusText()
        {
            if (!CheatState.CustomMusicEnabled)
            {
                return "Выключено";
            }
            if (loading)
            {
                return "Загрузка...";
            }
            if (!string.IsNullOrEmpty(error))
            {
                return "Ошибка: " + error;
            }
            if (clip == null)
            {
                return "Файл не выбран";
            }
            if (started)
            {
                bool playing = source != null && source.isPlaying;
                return playing ? "Играет" : "На паузе";
            }
            return "Ждёт вступления";
        }

        public static string LoadedTrackName()
        {
            return string.IsNullOrEmpty(loadedPath) ? "" : Path.GetFileName(loadedPath);
        }

        public static bool IsLoaded(string path)
        {
            if (string.IsNullOrEmpty(path) || string.IsNullOrEmpty(loadedPath))
            {
                return false;
            }
            return string.Equals(path, loadedPath, StringComparison.OrdinalIgnoreCase);
        }

        // ------------------------------------------------------------- browser

        public static void ToggleBrowse()
        {
            browseOpen = !browseOpen;
            if (browseOpen)
            {
                SetBrowseDir(DefaultBrowseDir());
            }
        }

        private static string DefaultBrowseDir()
        {
            try
            {
                string path = CheatState.CustomMusicPath;
                if (!string.IsNullOrEmpty(path))
                {
                    if (File.Exists(path))
                    {
                        return Path.GetDirectoryName(path);
                    }
                    if (Directory.Exists(path))
                    {
                        return path;
                    }
                }
                string music = Environment.GetFolderPath(Environment.SpecialFolder.MyMusic);
                if (!string.IsNullOrEmpty(music) && Directory.Exists(music))
                {
                    return music;
                }

                // На Linux/macOS SpecialFolder.MyMusic часто пуст или указывает
                // не туда; стандартная папка — ~/Music (XDG: $XDG_MUSIC_DIR).
                string xdgMusic = Environment.GetEnvironmentVariable("XDG_MUSIC_DIR");
                if (!string.IsNullOrEmpty(xdgMusic) && Directory.Exists(xdgMusic))
                {
                    return xdgMusic;
                }
                string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
                if (string.IsNullOrEmpty(home))
                {
                    home = Environment.GetEnvironmentVariable("HOME");
                }
                if (string.IsNullOrEmpty(home))
                {
                    home = Environment.GetEnvironmentVariable("USERPROFILE");
                }
                if (!string.IsNullOrEmpty(home))
                {
                    string homeMusic = Path.Combine(home, "Music");
                    if (Directory.Exists(homeMusic))
                    {
                        return homeMusic;
                    }
                }
            }
            catch (Exception)
            {
            }
            return Directory.GetCurrentDirectory();
        }

        public static void SetBrowseDir(string dir)
        {
            if (string.IsNullOrEmpty(dir))
            {
                return;
            }
            browseDir = dir;
            browseLoadedDir = "";
        }

        public static void BrowseUp()
        {
            string dir = BrowseDir;
            try
            {
                DirectoryInfo parent = Directory.GetParent(dir);
                if (parent != null)
                {
                    SetBrowseDir(parent.FullName);
                }
            }
            catch (Exception)
            {
            }
        }

        public static void RefreshBrowse()
        {
            browseLoadedDir = "";
        }

        private static void EnsureBrowseList()
        {
            string dir = BrowseDir;
            if (dir == browseLoadedDir)
            {
                return;
            }
            browseLoadedDir = dir;
            browseDirs.Clear();
            browseFiles.Clear();
            try
            {
                string[] dirs = Directory.GetDirectories(dir);
                for (int i = 0; i < dirs.Length; i++)
                {
                    browseDirs.Add(dirs[i]);
                }
                browseDirs.Sort(StringComparer.OrdinalIgnoreCase);
                string[] files = Directory.GetFiles(dir);
                for (int i = 0; i < files.Length; i++)
                {
                    if (IsSupportedFile(files[i]))
                    {
                        browseFiles.Add(files[i]);
                    }
                }
                browseFiles.Sort(StringComparer.OrdinalIgnoreCase);
            }
            catch (Exception)
            {
            }
        }

        public static void SelectFile(string path)
        {
            CheatState.CustomMusicPath = path;
            CheatState.SettingsTouched = true;
            LoadTrack(path);
        }

        public static int MaxListed
        {
            get { return MaxListedEntries; }
        }
    }
}
