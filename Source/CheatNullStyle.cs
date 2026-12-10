using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Text;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.UI;

namespace OpenCodeCheats
{
    // "Null Style" — отдельный сценарий, не входящий в RandomEventType.
    // Baldi начинает фразу, замирает на полуслове, все NPC исчезают,
    // тетради сбрасываются, а по школе начинает гоняться Null.
    // Когда игрок собирает все тетради, мир возвращается в норму.
    internal static class CheatNullStyle
    {
        private const string VoiceResource = "OpenCodeCheats.NullVoice.wav";
        private const string NullStyleMusicResource = "OpenCodeCheats.NullStyleMusic.wav";
        private const string NullSpriteResource = "OpenCodeCheats.NullSprite.png";
        private const float NoVoiceFreezeTime = 1.2f;
        private const float FreezeHoldTime = 0.9f;
        private const float NullBaseSpeed = 8.5f;
        private const float NullMaxSpeed = 13f;
        private const float NullCatchDistance = 1.6f;
        private const float CatchCooldownTime = 2f;
        private const float CatchFlashTime = 0.35f;

        private const string BaldiVoiceResource = "OpenCodeCheats.BaldiVoice.wav";
        private const string NullVoiceResource = "OpenCodeCheats.NullVoice.wav";
        private const string OutroVoiceResource = "OpenCodeCheats.OutroVoice.wav";
        private const string BaldiVoiceEnResource = "OpenCodeCheats.BaldiVoiceEn.wav";
        private const string NullVoiceEnResource = "OpenCodeCheats.NullVoiceEn.wav";
        private const string ScaryPitchResource = "OpenCodeCheats.ScaryPitch.wav";

        private enum Phase
        {
            Idle,
            Voice,
            Freeze,
            Chase,
            Outro
        }

        // ---- Скримеры (20 вариантов) ----
        private const int PatSolid = 0;
        private const int PatVignette = 1;
        private const int PatNoise = 2;
        private const int PatText = 3;
        private const int PatStrobe = 4;
        private const int PatGlitch = 5;
        private const int PatDrips = 6;
        private const int PatEyes = 7;
        private const int PatScanlines = 8;
        private const int PatPulse = 9;
        private const int PatDot = 10;
        private const int PatGradient = 11;
        private const int PatFlashBlack = 12;
        private const int PatFace = 13;
        private const int PatNullFace = 14;

        private struct Screamer
        {
            public string Name;
            public Color ColorA;
            public Color ColorB;
            public int Pattern;
            public float Duration;
            public float Shake;
            public string Text;
        }

        private static Phase phase = Phase.Idle;
        private static float timer;
        private static float chaseTime;
        private static float catchCooldown;
        private static float catchFlash;
        private static float nullBob;

        private static EnvironmentController ec;
        private static PlayerManager player;
        private static BaseGameManager manager;
        private static Baldi baldi;

        private static GameObject nullObject;
        private static NavMeshAgent nullAgent;
        private static AudioClip slapClip;

        // Бой со здоровьем
        private const int PlayerMaxHp = 100;
        private const int NullMaxHp = 200;
        private static bool inBattle;
        private static int playerHp = PlayerMaxHp;
        private static int nullHp = NullMaxHp;
        private static float nullAttackTimer;
        private static float playerShield;
        private static float battleLogTimer;
        private static string battleLog = "";
        private static float nullStunTime;
        private static float playerAttackCooldown;
        private static float playerHitFlash;
        private static float nullHitFlash;
        private static float battleShake;
        private static bool nullEnraged;
        private static float heardTimer;
        private static Vector3 lastPlayerPos;
        private static bool hasLastPlayerPos;
        private static int lastFoundNotebooks;
        private static Vector3 lastHeardPos;
        private static Vector3 nullSearchPos;
        private static float nullSearchTimer;
        private static float nullChaseTimer;
        private static bool nullHasSearchPos;
        private static float nullStuckTimer;
        private static Vector3 nullLastCheckPos;
        private static SpriteRenderer nullBody;
        private static Sprite haloSprite;
        private static AudioSource baldiSource;
        private static AudioSource nullSource;
        private static AudioSource musicSource;
        private static AudioClip baldiClip;
        private static AudioClip nullClip;
        private static AudioClip musicClip;
        private static AudioClip outroClip;
        private static bool baldiClipEnglish;
        private static bool nullClipEnglish;
        private static bool outroClipEnglish;
        private static SoundObject outroSoundObject;
        private static SoundObject outroAnnounceSound;
        private static bool outroStarted;
        private static bool outroVoiceStarted;
        private static float outroVoiceAt;
        private static float outroVoiceEndTime;
        private static float outroDeadline;
        private static SoundObject baldiSoundObject;
        private static SoundObject baldiAnnounceSound;
        private static SoundObject nullSoundObject;
        private static Sprite nullSprite;
        private static Texture2D nullSpriteTexture;
        private static Texture2D flashTexture;
        private static Texture2D noiseTexture;
        private static Texture2D circleTexture;
        private static AudioClip screamClip;
        private static Screamer[] screamers;
        private static int screamerIndex = -1;
        private static int lastScreamerIndex = -1;
        private static float screamerDuration = CatchFlashTime;
        private static bool voicePaused;
        private static bool baldiStarted;
        private static bool baldiAudioStarted;
        private static bool nullStarted;
        private static bool nullAudioStarted;
        private static bool musicStarted;
        private static bool tvSpeakStarted;
        private static float voiceEndTime;
        private static float nullVoiceEndTime;
        private static float baldiVoiceAt;
        private static float mouthTimer;
        private static float mouthProbeTime;
        private static Sprite mouthProbeSprite;
        private static bool mouthAnimatorOk;
        private static bool mouthManual;
        private static Animator tvMouthAnimator;
        private static Sprite[] tvSpeechFrames;
        private static Sprite mouthOriginalSprite;
        private static CheatMouthDriver mouthDriver;

        private static readonly List<NPC> npcRefs = new List<NPC>();
        private static readonly List<bool> npcWasActive = new List<bool>();
        private static float npcScanTimer;
        private static readonly List<Notebook> notebookRefs = new List<Notebook>();
        private static readonly List<GameObject> extraNotebookObjects = new List<GameObject>();
        private static readonly List<CheatNotebookPickup> collectedPickups = new List<CheatNotebookPickup>();

        // Для маркеров: где лежат реально видимые тетради Null Style.
        public static List<GameObject> ExtraNotebookObjects
        {
            get { return extraNotebookObjects; }
        }
        private static readonly List<bool> notebookWasCollected = new List<bool>();
        private static readonly List<bool> notebookWasHidden = new List<bool>();

        // Снимок освещения школы (для кровавого/глитчевого режима и восстановления)
        private static readonly List<Cell> lightCells = new List<Cell>();
        private static readonly List<bool> lightWasOn = new List<bool>();
        private static readonly List<Color> lightWasColor = new List<Color>();
        private static readonly List<int> lightWasStrength = new List<int>();
        private static bool lightsSnapshotted;
        private static bool ambientSaved;
        private static Color savedAmbient;
        private static bool bloodyApplied;
        private static float glitchTimer;

        // Жуткие постеры
        private static readonly List<Renderer> posterRenderers = new List<Renderer>();
        private static readonly List<Material> posterOriginalMaterials = new List<Material>();
        private static readonly List<Material> posterCreatedMaterials = new List<Material>();
        private static Texture2D[] creepyPosterTextures;

        // Кровавые "фотки" Null на стенах коридоров
        private static Texture2D[] bloodyNullPosters;
        private static Texture2D wallNullTexture;
        private static readonly List<GameObject> wallNullDecals = new List<GameObject>();
        private static readonly List<Material> wallNullMaterials = new List<Material>();

        // Школьный пугающий звук (Pitch Drop), громкость 34%
        private static AudioClip scaryClip;
        private static AudioSource scareSource;
        private static float nullDoorTimer;

        // Кроваво-глитчевый вид всей школы
        private static readonly List<Renderer> envRenderers = new List<Renderer>();
        private static readonly List<MaterialPropertyBlock> envOriginalBlocks = new List<MaterialPropertyBlock>();
        private static MaterialPropertyBlock envBlock;
        private static readonly List<Material[]> envOriginalMaterials = new List<Material[]>();
        private static readonly List<Material> envCreatedMaterials = new List<Material>();
        private static readonly List<Texture2D> envGlitchTextures = new List<Texture2D>();
        private static bool envCorrupted;
        private static bool fogSaved;
        private static bool savedFog;
        private static Color savedFogColor;
        private static FogMode savedFogMode;
        private static float savedFogDensity;

        // Авто-запуск как обычного случайного события
        private static int lastEventTypeCount;
        private static float autoCooldown;

        private static int savedFoundNotebooks;
        private static int savedMissedNotebooks;
        private static bool savedAllNotebooksFound;
        private static float savedNotebookAngerVal;
        private static int savedNotebookTotal;

        private static bool baldiSnapshot;
        private static float baldiSavedAnger;
        private static float baldiSavedBaseAnger;
        private static bool baldiSavedFrozen;
        private static Animator[] baldiAnimators;
        private static float[] baldiAnimatorSpeeds;

        private static bool blockSnapshot;
        private static bool lightsOff;

        public static bool IsActive
        {
            get { return phase != Phase.Idle; }
        }

        public static bool HasVoice
        {
            get { return baldiClip != null && nullClip != null; }
        }

        public static bool NullExists
        {
            get { return nullObject != null; }
        }

        public static bool VoicePlaying
        {
            get { return (baldiSource != null && baldiSource.isPlaying) || (nullSource != null && nullSource.isPlaying); }
        }

        public static float VoiceTime
        {
            get
            {
                if (baldiSource != null && baldiSource.isPlaying)
                {
                    return baldiSource.time;
                }
                if (nullSource != null && nullSource.isPlaying)
                {
                    return nullSource.time;
                }
                return -1f;
            }
        }

        public static float VoiceLength
        {
            get
            {
                if (nullSource != null && nullSource.isPlaying)
                {
                    return nullClip == null ? -1f : nullClip.length;
                }
                if (baldiSource != null && baldiSource.isPlaying)
                {
                    return baldiClip == null ? -1f : baldiClip.length;
                }
                if (nullClip != null)
                {
                    return nullClip.length;
                }
                if (baldiClip != null)
                {
                    return baldiClip.length;
                }
                return -1f;
            }
        }

        public static bool VoiceDry
        {
            get
            {
                return (baldiSource != null && baldiSource.spatialBlend <= 0.001f &&
                       baldiSource.bypassEffects && baldiSource.bypassListenerEffects &&
                       baldiSource.bypassReverbZones) ||
                       (nullSource != null && nullSource.spatialBlend <= 0.001f &&
                       nullSource.bypassEffects && nullSource.bypassListenerEffects &&
                       nullSource.bypassReverbZones);
            }
        }

        public static int FoundNotebooks
        {
            get { return manager == null ? 0 : manager.FoundNotebooks; }
        }

        public static int TotalNotebooks
        {
            get { return manager == null ? 0 : manager.NotebookTotal; }
        }

        public static int ActiveNpcCount
        {
            get
            {
                if (ec == null || ec.Npcs == null)
                {
                    return 0;
                }
                int count = 0;
                for (int i = 0; i < ec.Npcs.Count; i++)
                {
                    NPC npc = ec.Npcs[i];
                    if (npc != null && npc.gameObject != null && npc.gameObject.activeSelf)
                    {
                        count++;
                    }
                }
                return count;
            }
        }

        public static float NullDistance
        {
            get
            {
                if (nullObject == null || player == null)
                {
                    return -1f;
                }
                return Vector3.Distance(nullObject.transform.position, player.transform.position);
            }
        }

        public static string PhaseText()
        {
            switch (phase)
            {
                case Phase.Voice: return "Голос";
                case Phase.Freeze: return "Замирание";
                case Phase.Chase: return "Погоня";
                default: return "Не активно";
            }
        }

        public static string NotebookText()
        {
            if (phase == Phase.Idle || manager == null)
            {
                return "—";
            }
            return manager.FoundNotebooks.ToString() + " / " + manager.NotebookTotal.ToString();
        }

        public static void Start()
        {
            if (phase != Phase.Idle)
            {
                CheatUI.Notify("Null Style уже активен", CheatUI.Warning);
                return;
            }

            EnvironmentController current = CheatState.Ec;
            PlayerManager pm = CheatState.Player;
            BaseGameManager gm = Singleton<BaseGameManager>.Instance;
            if (current == null || pm == null || gm == null)
            {
                CheatUI.Notify("Нет активного уровня", CheatUI.Danger);
                return;
            }

            ec = current;
            player = pm;
            manager = gm;
            phase = Phase.Voice;
            timer = 0f;
            chaseTime = 0f;
            catchCooldown = 0f;
            catchFlash = 0f;
            nullBob = 0f;
            inBattle = false;
            nullStunTime = 0f;
            playerHp = PlayerMaxHp;
            nullHp = NullMaxHp;
            bloodyApplied = false;
            voicePaused = false;
            baldiStarted = false;
            baldiAudioStarted = false;
            nullStarted = false;
            nullAudioStarted = false;
            musicStarted = false;
            tvSpeakStarted = false;
            voiceEndTime = 0f;
            nullVoiceEndTime = 0f;
            baldiVoiceAt = 0f;
            mouthTimer = 0f;
            mouthProbeTime = 0f;
            mouthProbeSprite = null;
            mouthAnimatorOk = false;
            mouthManual = false;
            tvMouthAnimator = null;
            mouthOriginalSprite = null;
            baldi = null;
            baldiSnapshot = false;
            baldiAnimators = null;
            baldiAnimatorSpeeds = null;
            nullObject = null;
            nullAgent = null;
            nullBody = null;
            baldiSource = null;
            nullSource = null;
            musicSource = null;
            baldiSoundObject = null;
            baldiAnnounceSound = null;
            outroSoundObject = null;
            outroAnnounceSound = null;
            outroStarted = false;
            outroVoiceStarted = false;
            outroVoiceAt = 0f;
            outroVoiceEndTime = 0f;
            outroDeadline = 0f;

            SnapshotWorld();
            StopActiveEvents();
            blockSnapshot = CheatState.BlockRandomEvents;
            CheatState.BlockRandomEvents = true;

            StartMusic();
            CheatUI.Notify("NULL STYLE: ждём Baldi TV...", CheatUI.Warning);
        }

        public static void Stop()
        {
            if (phase == Phase.Idle)
            {
                CheatUI.Notify("Null Style не активен", CheatUI.Warning);
                return;
            }

            StopVoice();
            StopMusic();
            StopScareSound();
            RemoveExtraNotebooks();
            RestoreNotebooksSnapshot();
            RestoreManagerSnapshot();
            SolveMathMachines();
            RestoreNpcs();
            RestoreBaldi();
            DestroyNull();
            SetLightsOff(false);
            RestoreLightsSnapshot();
            RestorePosters();
            RestoreWallNullFaces();
            RestoreEnvironmentCorruption();
            RestoreBlockFlag();

            StopOutro();
            CheatUI.Notify("NULL STYLE пройден! Все тетради собраны.", CheatUI.Success);
            ClearSnapshots();
            phase = Phase.Idle;
        }

        public static void Update()
        {
            if (phase == Phase.Idle)
            {
                return;
            }

            if (catchFlash > 0f)
            {
                catchFlash -= Time.unscaledDeltaTime;
            }

            EnvironmentController current = CheatState.Ec;
            if (current == null || current != ec || player == null || manager == null)
            {
                Cleanup();
                return;
            }

            PauseVoice(CheatState.MenuOpen);

            float dt = Time.deltaTime;
            if (dt <= 0f)
            {
                return;
            }

            timer += dt;
            switch (phase)
            {
                case Phase.Voice:
                {
                    if (!baldiStarted)
                    {
                        // Даём ТВ выехать, потом запускаем анонс события как обычную озвучку ивента.
                        if (timer >= 1.2f)
                        {
                            StartVoiceOnTv();
                        }
                        break;
                    }

                    if (!baldiAudioStarted)
                    {
                        MuteTvAudio();
                        // Ждём момента, когда на ТВ стартует речь, и включаем слышимый голос.
                        if (timer >= baldiVoiceAt)
                        {
                            PlayBaldiAnnouncement();
                            baldiAudioStarted = true;
                            mouthTimer = 0f;
                            voiceEndTime = timer + (baldiClip == null ? NoVoiceFreezeTime : baldiClip.length) + 0.2f;
                        }
                        break;
                    }

                    if (!nullStarted)
                    {
                        // После окончания речи Балди подключаем голос Нулла.
                        if (timer >= voiceEndTime)
                        {
                            StopMouth();
                            StartNullVoice();
                        }
                        break;
                    }

                    if (!nullAudioStarted)
                    {
                        PlayNullAnnouncement();
                        nullAudioStarted = true;
                        nullVoiceEndTime = timer + (nullClip == null ? NoVoiceFreezeTime : nullClip.length);
                        break;
                    }

                    // Ждём окончания голоса Нулла, потом переходим к заморозке.
                    if (timer < nullVoiceEndTime)
                    {
                        break;
                    }

                    StopVoice();
                    FreezeBaldi();
                    phase = Phase.Freeze;
                    timer = 0f;
                    CheatUI.Notify("Что-то пошло не так...", CheatUI.Danger);
                    break;
                }
                case Phase.Freeze:
                {
                    if (timer >= FreezeHoldTime)
                    {
                        HideNpcs();
                        SetLightsOff(true);
                        ResetNotebooks();
                        AddExtraNotebooks();
                        SpawnNull();
                        StartScareSound();
                        phase = Phase.Chase;
                        timer = 0f;
                        int target = DesiredNotebookCount();
                        CheatUI.Notify("NULL STYLE: собери " + target + " тетрадей. Null охотится за тобой.", CheatUI.Danger);
                    }
                    break;
                }
                case Phase.Chase:
                {
                    chaseTime += dt;
                    HideNpcs();
                    HideForeignNotebooks();

                    if (!bloodyApplied)
                    {
                        bloodyApplied = true;
                        ApplyBloodyLights();
                        ApplyCreepyPosters();
                        SpawnWallNullFaces();
                        ApplyEnvironmentCorruption();
                    }
                    UpdateSchoolGlitch(dt);

                    UpdateNull(dt);
                    if (AllNotebooksCollected())
                    {
                        Complete();
                    }
                    break;
                }
                case Phase.Outro:
                {
                    UpdateOutro();
                    break;
                }
            }
        }

        // Null Style может выпасть вместо обычного случайного события.
        public static void AutoUpdate()
        {
            if (autoCooldown > 0f)
            {
                autoCooldown -= Time.unscaledDeltaTime;
            }
            if (phase != Phase.Idle)
            {
                lastEventTypeCount = ec != null && ec.CurrentEventTypes != null ? ec.CurrentEventTypes.Count : 0;
                return;
            }
            EnvironmentController cur = CheatState.Ec;
            if (cur == null)
            {
                lastEventTypeCount = 0;
                return;
            }
            int count = cur.CurrentEventTypes == null ? 0 : cur.CurrentEventTypes.Count;
            bool newEventStarted = count > lastEventTypeCount || (count > 0 && lastEventTypeCount == 0);
            lastEventTypeCount = count;

            if (!newEventStarted || autoCooldown > 0f)
            {
                return;
            }
            if (CheatState.BlockRandomEvents || CheatState.MenuOpen)
            {
                return;
            }
            if (UnityEngine.Random.value < 0.3f)
            {
                autoCooldown = 30f;
                Start();
            }
        }

        public static void Cleanup()
        {
            if (phase == Phase.Idle)
            {
                return;
            }

            bool sameWorld = ec != null && CheatState.Ec == ec;
            StopVoice();
            StopMusic();
            StopScareSound();
            StopOutro();
            if (sameWorld)
            {
                RemoveExtraNotebooks();
                RestoreNotebooksSnapshot();
                RestoreManagerSnapshot();
                SolveMathMachines();
                RestoreNpcs();
                RestoreBaldi();
                SetLightsOff(false);
                RestoreLightsSnapshot();
                RestorePosters();
                RestoreWallNullFaces();
                RestoreEnvironmentCorruption();
            }
            DestroyNull();
            RestoreBlockFlag();
            ClearSnapshots();
            phase = Phase.Idle;
        }

        public static void DrawOverlay()
        {
            if (inBattle)
            {
                DrawBattle();
            }

            if (catchFlash <= 0f)
            {
                return;
            }
            if (screamers == null || screamerIndex < 0 || screamerIndex >= screamers.Length)
            {
                DrawFallbackFlash();
                return;
            }

            Screamer s = screamers[screamerIndex];
            float total = Mathf.Max(0.01f, screamerDuration);
            float remain = Mathf.Clamp01(catchFlash / total);
            float t = 1f - remain;
            float alpha = remain;

            EnsureOverlayTextures();

            float sx = 0f;
            float sy = 0f;
            if (s.Shake > 0f)
            {
                sx = (Rand() * 2f - 1f) * s.Shake * remain;
                sy = (Rand() * 2f - 1f) * s.Shake * remain;
            }
            Rect full = new Rect(sx, sy, Screen.width, Screen.height);

            switch (s.Pattern)
            {
                case PatSolid:
                    Fill(full, s.ColorA, alpha);
                    break;

                case PatVignette:
                    Fill(full, s.ColorA, alpha * 0.9f);
                    Fill(new Rect(sx + Screen.width * 0.12f, sy + Screen.height * 0.12f,
                        Screen.width * 0.76f, Screen.height * 0.76f), s.ColorB, alpha * 0.45f);
                    Fill(new Rect(sx + Screen.width * 0.3f, sy + Screen.height * 0.3f,
                        Screen.width * 0.4f, Screen.height * 0.4f), s.ColorB, alpha * 0.35f);
                    break;

                case PatNoise:
                    DrawNoise(full, s.ColorA, alpha);
                    break;

                case PatText:
                    Fill(full, s.ColorA, alpha * 0.85f);
                    DrawBigText(s.Text, s.ColorB, alpha, 0.22f, 0f);
                    break;

                case PatStrobe:
                {
                    float strobe = 0.35f + 0.65f * Mathf.Abs(Mathf.Sin(t * 55f));
                    Fill(full, s.ColorA, alpha * strobe);
                    if (Mathf.Sin(t * 37f) > 0f)
                    {
                        Fill(full, s.ColorB, alpha * 0.35f);
                    }
                    break;
                }

                case PatGlitch:
                {
                    Fill(full, s.ColorA, alpha * 0.8f);
                    for (int i = 0; i < 14; i++)
                    {
                        float rx = Rand() * Screen.width;
                        float ry = Rand() * Screen.height;
                        float rw = (0.05f + Rand() * 0.4f) * Screen.width;
                        float rh = (0.005f + Rand() * 0.05f) * Screen.height;
                        Color c = (i & 1) == 0 ? s.ColorA : s.ColorB;
                        Fill(new Rect(sx + rx, sy + ry, rw, rh), c, alpha * (0.3f + Rand() * 0.6f));
                    }
                    if (!string.IsNullOrEmpty(s.Text))
                    {
                        DrawBigText(s.Text, s.ColorB, alpha * 0.9f, 0.16f, 0.05f);
                    }
                    break;
                }

                case PatDrips:
                    Fill(full, s.ColorA, alpha * 0.7f);
                    for (int i = 0; i < 16; i++)
                    {
                        float x = (i + 0.5f) / 16f * Screen.width;
                        float len = (0.15f + Hash01(i * 7 + screamerIndex * 13) * 0.8f) * Screen.height * Mathf.Clamp01(t * 2.5f);
                        float w = (0.01f + Hash01(i * 3 + 5) * 0.02f) * Screen.width;
                        Fill(new Rect(sx + x, sy, w, len), s.ColorB, alpha * 0.9f);
                    }
                    break;

                case PatEyes:
                {
                    Fill(full, s.ColorA, alpha * 0.95f);
                    for (int i = 0; i < 14; i++)
                    {
                        float ex = Hash01(i * 17 + 3) * Screen.width;
                        float ey = Hash01(i * 29 + 7) * Screen.height;
                        float size = (0.05f + Hash01(i * 5 + 11) * 0.12f) * Screen.height;
                        DrawCircle(new Rect(sx + ex - size * 0.5f, sy + ey - size * 0.5f, size, size), s.ColorB, alpha * 0.95f);
                        float pupil = size * 0.4f;
                        DrawCircle(new Rect(sx + ex - pupil * 0.5f, sy + ey - pupil * 0.5f, pupil, pupil), s.ColorA, alpha);
                    }
                    break;
                }

                case PatScanlines:
                    Fill(full, s.ColorA, alpha * 0.5f);
                    for (int y = 0; y < Screen.height; y += 6)
                    {
                        Fill(new Rect(sx, sy + y, Screen.width, 2f), s.ColorB, alpha * 0.85f);
                    }
                    break;

                case PatPulse:
                {
                    float pulse = 0.4f + 0.6f * Mathf.Abs(Mathf.Sin(t * 14f));
                    Fill(full, s.ColorA, alpha * pulse);
                    break;
                }

                case PatDot:
                {
                    Fill(full, s.ColorA, alpha * 0.98f);
                    float d = Screen.height * 0.03f * (1f + t * 3f);
                    DrawCircle(new Rect(sx + Screen.width * 0.5f - d * 0.5f, sy + Screen.height * 0.5f - d * 0.5f, d, d), s.ColorB, alpha);
                    break;
                }

                case PatGradient:
                    for (int i = 0; i < 10; i++)
                    {
                        float a = alpha * (i + 1) / 10f;
                        Fill(new Rect(sx, sy + Screen.height * i / 10f, Screen.width, Screen.height / 10f + 1f), s.ColorA, a * 0.5f);
                    }
                    break;

                case PatFlashBlack:
                    if (t < 0.35f)
                    {
                        Fill(full, s.ColorA, alpha);
                    }
                    else
                    {
                        Fill(full, s.ColorB, alpha);
                        DrawBigText(s.Text, s.ColorA, alpha, 0.2f, 0f);
                    }
                    break;

                case PatFace:
                    DrawScaryFace(sx, sy, s.ColorA, s.ColorB, alpha, t);
                    break;

                case PatNullFace:
                    DrawNullJumpscare(sx, sy, s.ColorA, s.ColorB, alpha, t);
                    break;

                default:
                    Fill(full, s.ColorA, alpha);
                    break;
            }

            GUI.color = Color.white;
        }

        private static void DrawScaryFace(float sx, float sy, Color dark, Color pale, float alpha, float t)
        {
            float w = Screen.width;
            float h = Screen.height;
            Fill(new Rect(sx, sy, w, h), dark, alpha);

            float cx = w * 0.5f + (Rand() * 2f - 1f) * w * 0.01f;
            float cy = h * 0.5f + (Rand() * 2f - 1f) * h * 0.01f;
            float face = h * (0.55f + t * 0.5f);

            DrawCircle(new Rect(cx - face * 0.5f, cy - face * 0.5f, face, face), pale, alpha * 0.96f);

            float eyeR = face * 0.2f;
            float dx = face * 0.2f;
            float ey = cy - face * 0.12f;
            for (int side = -1; side <= 1; side += 2)
            {
                float ex = cx + side * dx;
                DrawCircle(new Rect(ex - eyeR * 0.5f, ey - eyeR * 0.5f, eyeR, eyeR), Color.black, alpha);
                float pupil = eyeR * 0.42f;
                DrawCircle(new Rect(ex - pupil * 0.5f, ey - pupil * 0.5f, pupil, pupil),
                    new Color(0.85f, 0f, 0f), alpha);
                // Кровавые подтёки из глаз.
                Fill(new Rect(ex - eyeR * 0.12f, ey + eyeR * 0.3f, eyeR * 0.24f,
                    face * (0.18f + t * 0.35f)), new Color(0.45f, 0f, 0f), alpha * 0.9f);
            }

            // Рот с зубами.
            float mw = face * 0.55f;
            float mh = face * 0.3f;
            float my = cy + face * 0.16f;
            Fill(new Rect(cx - mw * 0.5f, my, mw, mh), Color.black, alpha);
            int teeth = 9;
            for (int i = 0; i < teeth; i++)
            {
                float tw = mw / teeth * 0.62f;
                float tx = cx - mw * 0.5f + (i + 0.5f) * mw / teeth - tw * 0.5f;
                float th = mh * (i % 2 == 0 ? 0.4f : 0.26f);
                Fill(new Rect(tx, my, tw, th), new Color(0.92f, 0.9f, 0.82f), alpha);
                Fill(new Rect(tx, my + mh - th, tw, th), new Color(0.92f, 0.9f, 0.82f), alpha);
            }

            // Красная пелена и рваные помехи поверх.
            Fill(new Rect(sx, sy, w, h), new Color(0.35f, 0f, 0f), alpha * 0.25f);
            for (int i = 0; i < 10; i++)
            {
                float ry = sy + Rand() * h;
                float rh = (0.004f + Rand() * 0.02f) * h;
                Fill(new Rect(sx + Rand() * w * 0.3f, ry, w * (0.2f + Rand() * 0.8f), rh),
                    i % 2 == 0 ? new Color(0.9f, 0f, 0f) : Color.black, alpha * (0.2f + Rand() * 0.4f));
            }
        }

        // Скример «Null стоит перед тобой»: его спрайт крупным планом, тряска, кровь.
        private static void DrawNullJumpscare(float sx, float sy, Color dark, Color pale, float alpha, float t)
        {
            float w = Screen.width;
            float h = Screen.height;

            Fill(new Rect(sx, sy, w, h), Color.black, alpha);

            float strobe = Mathf.Abs(Mathf.Sin(t * 42f));
            Fill(new Rect(sx, sy, w, h), new Color(0.45f, 0f, 0f), alpha * (0.15f + strobe * 0.35f));

            if (nullSpriteTexture != null)
            {
                float grow = 0.8f + t * 0.9f;
                float dh = h * grow;
                float dw = dh * nullSpriteTexture.width / (float)nullSpriteTexture.height;
                float jx = (Rand() * 2f - 1f) * w * 0.02f;
                float jy = (Rand() * 2f - 1f) * h * 0.02f;
                Rect r = new Rect(sx + (w - dw) * 0.5f + jx, sy + (h - dh) * 0.5f + jy, dw, dh);
                GUI.color = new Color(1f, 1f, 1f, alpha);
                GUI.DrawTexture(r, nullSpriteTexture, ScaleMode.StretchToFill, true);
                GUI.color = Color.white;
            }
            else
            {
                DrawScaryFace(sx, sy, dark, pale, alpha, t);
            }

            // Кровавые подтёки и рваные помехи поверх.
            for (int i = 0; i < 12; i++)
            {
                float x = (i + 0.5f) / 12f * w + sx;
                float len = (0.1f + Hash01(i * 7 + 3) * 0.6f) * h * Mathf.Clamp01(t * 2.5f);
                float bw = (0.004f + Hash01(i * 3 + 5) * 0.012f) * w;
                Fill(new Rect(x, sy, bw, len), new Color(0.5f, 0f, 0f), alpha * 0.8f);
            }
            for (int i = 0; i < 8; i++)
            {
                Fill(new Rect(sx + Rand() * w * 0.3f, sy + Rand() * h,
                    w * (0.2f + Rand() * 0.8f), (0.004f + Rand() * 0.02f) * h),
                    i % 2 == 0 ? new Color(0.9f, 0f, 0f) : Color.black, alpha * (0.2f + Rand() * 0.4f));
            }
        }

        private static void DrawBattle()
        {
            EnsureOverlayTextures();
            float w = Screen.width;
            float h = Screen.height;
            float t = Time.unscaledTime;

            // Кровавая пелена и пульс.
            Fill(new Rect(0f, 0f, w, h), new Color(0.03f, 0f, 0f), 0.88f);
            float pulse = 0.5f + 0.5f * Mathf.Sin(t * 7f);
            Fill(new Rect(0f, 0f, w, h), new Color(0.55f, 0f, 0f), 0.06f + pulse * 0.08f);

            // Кровавые края.
            float edge = h * 0.09f;
            Fill(new Rect(0f, 0f, w, edge), new Color(0.3f, 0f, 0f), 0.35f + pulse * 0.25f);
            Fill(new Rect(0f, h - edge, w, edge), new Color(0.3f, 0f, 0f), 0.35f + pulse * 0.25f);
            Fill(new Rect(0f, 0f, edge, h), new Color(0.3f, 0f, 0f), 0.35f + pulse * 0.25f);
            Fill(new Rect(w - edge, 0f, edge, h), new Color(0.3f, 0f, 0f), 0.35f + pulse * 0.25f);

            // Скан-линии.
            for (float y = 0f; y < h; y += 6f)
            {
                Fill(new Rect(0f, y, w, 1f), Color.black, 0.16f);
            }

            float shakeX = 0f;
            float shakeY = 0f;
            if (battleShake > 0f)
            {
                shakeX = (Rand() * 2f - 1f) * battleShake * 26f;
                shakeY = (Rand() * 2f - 1f) * battleShake * 26f;
            }

            DrawBigText("NULL", new Color(0.92f, 0.03f, 0.03f), 1f, 0.1f, 0.015f);
            DrawBigText(nullEnraged ? "ЯРОСТЬ" : "ОН СМОТРИТ", new Color(1f, 0.82f, 0.75f),
                0.8f + pulse * 0.2f, 0.028f, 0.125f);

            // Панель.
            float panelW = w * 0.56f;
            float panelH = h * 0.34f;
            float panelX = w * 0.5f - panelW * 0.5f + shakeX;
            float panelY = h * 0.22f + shakeY;
            Fill(new Rect(panelX, panelY, panelW, panelH), Color.black, 0.55f);
            Color frame = new Color(0.65f, 0f, 0f);
            Fill(new Rect(panelX, panelY, panelW, 2f), frame, 0.9f);
            Fill(new Rect(panelX, panelY + panelH - 2f, panelW, 2f), frame, 0.9f);
            Fill(new Rect(panelX, panelY, 2f, panelH), frame, 0.9f);
            Fill(new Rect(panelX + panelW - 2f, panelY, 2f, panelH), frame, 0.9f);

            float barW = panelW * 0.84f;
            float barH = Mathf.Max(18f, h * 0.026f);
            float bx = panelX + panelW * 0.08f;

            // NULL HP.
            float nullY = panelY + panelH * 0.1f;
            DrawBigText("NULL  " + Mathf.Max(0, nullHp) + " / " + NullMaxHp,
                Color.white, 1f, 0.026f, (nullY - h * 0.03f) / h);
            DrawSegmentedBar(new Rect(bx, nullY, barW, barH),
                Mathf.Clamp01(nullHp / (float)NullMaxHp),
                nullHitFlash > 0f ? Color.white : new Color(0.85f, 0.03f, 0.03f),
                new Color(0.12f, 0.02f, 0.02f));

            // HP игрока.
            float playerY = panelY + panelH * 0.42f;
            DrawBigText("ТЫ  " + Mathf.Max(0, playerHp) + " / " + PlayerMaxHp,
                Color.white, 1f, 0.026f, (playerY - h * 0.03f) / h);
            DrawSegmentedBar(new Rect(bx, playerY, barW, barH),
                Mathf.Clamp01(playerHp / (float)PlayerMaxHp),
                playerHitFlash > 0f ? Color.white : new Color(0.15f, 0.8f, 0.25f),
                new Color(0.02f, 0.1f, 0.03f));

            // Кулдаун атаки.
            float cdY = panelY + panelH * 0.66f;
            float cd = 1f - Mathf.Clamp01(playerAttackCooldown / 0.5f);
            Fill(new Rect(bx, cdY, barW, barH * 0.35f), new Color(0.1f, 0.1f, 0.1f), 1f);
            Fill(new Rect(bx, cdY, barW * cd, barH * 0.35f), new Color(0.95f, 0.75f, 0.2f), 1f);

            // Щит.
            float shY = cdY + barH * 0.5f;
            Fill(new Rect(bx, shY, barW, barH * 0.35f), new Color(0.05f, 0.05f, 0.12f), 1f);
            Fill(new Rect(bx, shY, barW * Mathf.Clamp01(playerShield / 1.2f), barH * 0.35f),
                new Color(0.25f, 0.5f, 1f), 1f);

            // Лог.
            if (battleLogTimer > 0f)
            {
                DrawBigText(battleLog, new Color(1f, 0.85f, 0.3f), 1f, 0.036f, 0.62f);
            }

            // Подсказки.
            DrawBigText("SPACE / ЛКМ - удар        SHIFT - защита",
                new Color(0.95f, 0.95f, 0.95f), 0.85f, 0.024f, 0.88f);

            // Вспышка при получении урона.
            if (playerHitFlash > 0f)
            {
                Fill(new Rect(0f, 0f, w, h), new Color(0.8f, 0f, 0f),
                    Mathf.Clamp01(playerHitFlash / 0.3f) * 0.35f);
            }

            GUI.color = Color.white;
        }

        private static void DrawSegmentedBar(Rect r, float value, Color fill, Color back)
        {
            Fill(r, back, 1f);
            int segments = 24;
            float gap = 2f;
            float sw = (r.width - gap * (segments - 1)) / segments;
            int on = Mathf.Clamp(Mathf.RoundToInt(value * segments), 0, segments);
            for (int i = 0; i < segments; i++)
            {
                Fill(new Rect(r.x + i * (sw + gap), r.y, sw, r.height),
                    i < on ? fill : new Color(0.07f, 0.02f, 0.02f), 1f);
            }
        }

        // Кроваво-глитчевый экран во время погони: красная пелена,
        // рваные полосы, скан-линии и редкие тусклые голубые пятна.
        private static void DrawSchoolGlitch()
        {
            EnsureOverlayTextures();
            float w = Screen.width;
            float h = Screen.height;

            Fill(new Rect(0f, 0f, w, h), new Color(0.5f, 0f, 0f), 0.14f);

            int bars = 14;
            for (int i = 0; i < bars; i++)
            {
                float y = Rand() * h;
                float bh = (0.002f + Rand() * 0.035f) * h;
                float bw = w * (0.15f + Rand() * 0.85f);
                float bx = Rand() * (w - bw);
                float rr = Rand();
                Color c = rr < 0.22f ? new Color(0.1f, 0.3f, 1f)
                    : (rr < 0.32f ? new Color(0.1f, 0.9f, 0.9f) : new Color(0.75f, 0f, 0f));
                Fill(new Rect(bx, y, bw, bh), c, 0.2f + Rand() * 0.5f);
            }

            if (Rand() < 0.2f)
            {
                Fill(new Rect(0f, 0f, w, h), new Color(0.9f, 0f, 0f), 0.18f);
            }

            for (int y = 0; y < h; y += 8)
            {
                Fill(new Rect(0f, y, w, 1f), Color.black, 0.12f);
            }

            if (Rand() < 0.35f)
            {
                Fill(new Rect(Rand() * w * 0.7f, Rand() * h * 0.7f, w * 0.3f, h * 0.3f),
                    new Color(0.05f, 0.15f, 0.6f), 0.1f);
            }

            GUI.color = Color.white;
        }

        private static void DrawFallbackFlash()
        {
            EnsureOverlayTextures();
            float alpha = Mathf.Clamp01(catchFlash / CatchFlashTime);
            GUI.color = new Color(0.8f, 0f, 0f, alpha * 0.55f);
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), flashTexture);
            GUI.color = Color.white;
        }

        private static float Rand()
        {
            return UnityEngine.Random.value;
        }

        private static float Hash01(int seed)
        {
            float v = Mathf.Sin(seed * 12.9898f) * 43758.5453f;
            return v - Mathf.Floor(v);
        }

        private static void Fill(Rect r, Color c, float a)
        {
            GUI.color = new Color(c.r, c.g, c.b, c.a * Mathf.Clamp01(a));
            GUI.DrawTexture(r, flashTexture);
        }

        private static void EnsureOverlayTextures()
        {
            if (flashTexture == null)
            {
                flashTexture = new Texture2D(1, 1);
                flashTexture.SetPixel(0, 0, Color.white);
                flashTexture.Apply();
            }
        }

        private static void DrawNoise(Rect full, Color tint, float alpha)
        {
            if (noiseTexture == null)
            {
                noiseTexture = new Texture2D(64, 64, TextureFormat.RGBA32, false);
                noiseTexture.filterMode = FilterMode.Point;
                noiseTexture.wrapMode = TextureWrapMode.Clamp;
            }
            Color32[] px = new Color32[64 * 64];
            for (int i = 0; i < px.Length; i++)
            {
                byte v = (byte)(Rand() * 255f);
                px[i] = new Color32(v, v, v, 255);
            }
            noiseTexture.SetPixels32(px);
            noiseTexture.Apply();
            GUI.color = new Color(tint.r, tint.g, tint.b, alpha * 0.9f);
            GUI.DrawTexture(full, noiseTexture);
        }

        private static void DrawCircle(Rect r, Color c, float a)
        {
            if (circleTexture == null)
            {
                circleTexture = BuildCircleTexture();
            }
            GUI.color = new Color(c.r, c.g, c.b, c.a * Mathf.Clamp01(a));
            GUI.DrawTexture(r, circleTexture);
        }

        private static Texture2D BuildCircleTexture()
        {
            const int size = 64;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color32[] px = new Color32[size * size];
            float cx = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - cx) / cx;
                    float dy = (y - cx) / cx;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    byte a = (byte)(Mathf.Clamp01(1f - d) * 255f);
                    px[y * size + x] = new Color32(255, 255, 255, a);
                }
            }
            tex.SetPixels32(px);
            tex.Apply();
            return tex;
        }

        private static void DrawBigText(string text, Color c, float a, float sizeFactor, float offsetY)
        {
            if (string.IsNullOrEmpty(text))
            {
                return;
            }
            text = CheatLoc.T(text);
            GUIStyle style = new GUIStyle(GUI.skin.label);
            style.alignment = TextAnchor.MiddleCenter;
            style.fontStyle = FontStyle.Bold;
            style.fontSize = Mathf.Max(14, (int)(Screen.height * sizeFactor));
            style.wordWrap = true;
            GUI.color = new Color(c.r, c.g, c.b, Mathf.Clamp01(a));
            GUI.Label(new Rect(0f, Screen.height * offsetY, Screen.width, Screen.height), text, style);
        }

        // ------------------------------------------------------------ snapshot

        private static void SnapshotWorld()
        {
            npcRefs.Clear();
            npcWasActive.Clear();
            if (ec != null && ec.Npcs != null)
            {
                for (int i = 0; i < ec.Npcs.Count; i++)
                {
                    NPC npc = ec.Npcs[i];
                    if (npc == null)
                    {
                        continue;
                    }
                    npcRefs.Add(npc);
                    npcWasActive.Add(npc.gameObject != null && npc.gameObject.activeSelf);
                }
            }

            notebookRefs.Clear();
            notebookWasCollected.Clear();
            notebookWasHidden.Clear();
            if (ec != null && ec.notebooks != null)
            {
                for (int i = 0; i < ec.notebooks.Count; i++)
                {
                    Notebook notebook = ec.notebooks[i];
                    if (notebook == null)
                    {
                        continue;
                    }
                    notebookRefs.Add(notebook);
                    notebookWasCollected.Add(notebook.collected);
                    notebookWasHidden.Add(notebook.hidden);
                }
            }

            savedFoundNotebooks = GetManagerInt("foundNotebooks", 0);
            savedMissedNotebooks = GetManagerInt("missedNotebooks", 0);
            savedAllNotebooksFound = GetManagerBool("allNotebooksFound", false);
            savedNotebookAngerVal = GetManagerFloat("notebookAngerVal", 1f);
            savedNotebookTotal = manager == null ? 0 : manager.NotebookTotal;

            SnapshotLights();
        }

        private static void SnapshotLights()
        {
            lightCells.Clear();
            lightWasOn.Clear();
            lightWasColor.Clear();
            lightWasStrength.Clear();
            lightsSnapshotted = false;
            ambientSaved = false;
            try
            {
                if (ec == null)
                {
                    return;
                }
                savedAmbient = GetAmbientLighting();
                ambientSaved = true;
                if (ec.lights != null)
                {
                    for (int i = 0; i < ec.lights.Count; i++)
                    {
                        Cell c = ec.lights[i];
                        if (c == null)
                        {
                            continue;
                        }
                        lightCells.Add(c);
                        lightWasOn.Add(c.lightOn);
                        lightWasColor.Add(c.lightColor);
                        lightWasStrength.Add(c.lightStrength);
                    }
                    lightsSnapshotted = true;
                }
            }
            catch (Exception)
            {
            }
        }

        private static void ClearSnapshots()
        {
            npcRefs.Clear();
            npcWasActive.Clear();
            npcScanTimer = 0f;
            notebookRefs.Clear();
            notebookWasCollected.Clear();
            notebookWasHidden.Clear();
            extraNotebookObjects.Clear();
            collectedPickups.Clear();
            ec = null;
            player = null;
            manager = null;
            baldi = null;
            savedFoundNotebooks = 0;
            savedMissedNotebooks = 0;
            savedAllNotebooksFound = false;
            savedNotebookAngerVal = 1f;
            savedNotebookTotal = 0;
            baldiSnapshot = false;
            baldiAnimators = null;
            baldiAnimatorSpeeds = null;
            catchCooldown = 0f;
            catchFlash = 0f;
            chaseTime = 0f;
            nullBob = 0f;
            inBattle = false;
            nullStunTime = 0f;
            playerHp = PlayerMaxHp;
            nullHp = NullMaxHp;
            blockSnapshot = false;
            lightsOff = false;
            bloodyApplied = false;
            voicePaused = false;
            baldiStarted = false;
            baldiAudioStarted = false;
            nullStarted = false;
            nullAudioStarted = false;
            musicStarted = false;
            tvSpeakStarted = false;
            voiceEndTime = 0f;
            nullVoiceEndTime = 0f;
            baldiVoiceAt = 0f;
            mouthTimer = 0f;
            mouthProbeTime = 0f;
            mouthProbeSprite = null;
            mouthAnimatorOk = false;
            mouthManual = false;
            tvMouthAnimator = null;
            mouthOriginalSprite = null;
        }

        // ------------------------------------------------------------ voice

        private static void StartVoiceOnTv()
        {
            if (baldiStarted)
            {
                return;
            }

            AudioClip clip = LoadBaldiClip();
            if (clip == null)
            {
                baldiStarted = true;
                baldiAudioStarted = true;
                timer = 0f;
                CheatUI.Notify("Голос Null Style не загружен", CheatUI.Warning);
                return;
            }

            BaldiTV tv = GetBaldiTv();
            if (tv == null)
            {
                return;
            }
            if (IsTvBusy(tv))
            {
                // ТВ занят другим объявлением; попробуем в следующем кадре.
                return;
            }

            baldiStarted = true;
            tvSpeakStarted = true;
            baldiAudioStarted = false;
            nullStarted = false;
            nullAudioStarted = false;
            timer = 0f;

            // ТВ нужен только для появления и анимации рта. Его звук глушим,
            // а слышимую озвучку пускаем через ec.audMan (как обычные ивенты).
            try
            {
                if (baldiSoundObject != null)
                {
                    UnityEngine.Object.Destroy(baldiSoundObject);
                }
                baldiSoundObject = MakeVoiceSound(clip, true);
                // Сбрасываем возможную «зависшую» очередь ТВ, затем запускаем анонс.
                try { tv.ReInit(); } catch (Exception) { }
                tv.AnnounceEvent(baldiSoundObject);
                MuteTvAudio();
            }
            catch (Exception)
            {
            }

            // AnnounceEvent: Exclamation(2.5с) → Static(0.25с) → BaldiSpeaks.
            // В момент старта речи на ТВ включаем слышимый голос Балди.
            baldiVoiceAt = 2.75f;
        }

        private static void PlayBaldiAnnouncement()
        {
            if (baldiClip == null)
            {
                return;
            }
            try
            {
                AudioManager audMan = GetEnvironmentAudioManager();
                if (audMan != null)
                {
                    if (baldiAnnounceSound != null)
                    {
                        UnityEngine.Object.Destroy(baldiAnnounceSound);
                    }
                    // Отдельный SoundObject без анимации: это не ТВ-аниматор.
                    baldiAnnounceSound = MakeVoiceSound(baldiClip, false);
                    audMan.PlaySingle(baldiAnnounceSound);
                }
                else
                {
                    PlayBaldiFallback(baldiClip);
                }
            }
            catch (Exception)
            {
                PlayBaldiFallback(baldiClip);
            }

            // Рот анимируем сами по точным кадрам клипа BaldiTVSpeak:
            // 12 спрайтов BaldiTVSpeech_Sheet_0..11, по 1/60 секунды на кадр,
            // цикл 0.2 с. Так анимация всегда одинаковая и не зависит от того,
            // смог ли родной Animator запустить состояние.
            try
            {
                Image img = GetBaldiImage();
                if (img != null && mouthOriginalSprite == null)
                {
                    mouthOriginalSprite = img.sprite;
                }
            }
            catch (Exception)
            {
            }
            SetBaldiImageVisible(true);
            StartMouthForClip(baldiClip);
        }

        // Прямое покадровое воспроизведение речи Балди под конкретный клип.
        private static void StartMouthForClip(AudioClip clip)
        {
            try
            {
                Sprite[] frames = GetTvSpeechFrames();
                if (frames == null || frames.Length < 2)
                {
                    // Нечего показывать — остаёмся на родном аниматоре.
                    Debug.Log("[NullStyle] mouth frames not found: " + (frames == null ? -1 : frames.Length));
                    return;
                }
                BaldiTV tv = GetBaldiTv();
                if (tv == null)
                {
                    return;
                }
                Image img = GetBaldiImage();
                if (img == null)
                {
                    return;
                }
                if (mouthDriver == null)
                {
                    GameObject go = new GameObject("OpenCodeCheats_MouthDriver");
                    go.hideFlags = HideFlags.HideAndDontSave;
                    mouthDriver = go.AddComponent<CheatMouthDriver>();
                }
                if (mouthOriginalSprite == null)
                {
                    mouthOriginalSprite = img.sprite;
                }
                // Родной Animator может писать в тот же Sprite в LateUpdate/Update,
                // из-за чего кадры дерутся. Пока говорим — ведём спрайт сами.
                Animator native = GetTvAnimator();
                if (native != null)
                {
                    native.enabled = false;
                }
                float[] envelope = BuildVoiceEnvelope(clip);
                mouthDriver.Bind(img, frames, mouthOriginalSprite, native, envelope);
                Debug.Log("[NullStyle] mouth frames: " + frames.Length +
                    ", image: " + img.name + ", envelope: " +
                    (envelope == null ? "none" : envelope.Length.ToString()) +
                    ", sprite: " + (mouthOriginalSprite == null ? "null" : mouthOriginalSprite.name));
            }
            catch (Exception)
            {
            }
        }

        private static void StopMouthAnimation()
        {
            try
            {
                if (mouthDriver != null)
                {
                    mouthDriver.Stop();
                }
            }
            catch (Exception)
            {
            }
        }

        // Громкость голоса по кадрам 60 Гц: рот открывается на громких слогах
        // и закрывается в паузах, поэтому анимация идёт в такт озвучке.
        private static float[] BuildVoiceEnvelope(AudioClip clip)
        {
            try
            {
                if (clip == null || clip.samples <= 0 || clip.channels <= 0)
                {
                    return null;
                }
                int channels = clip.channels;
                float[] data = new float[clip.samples * channels];
                if (!clip.GetData(data, 0))
                {
                    return null;
                }
                int perFrame = Mathf.Max(1, clip.frequency / 60);
                int count = (clip.samples + perFrame - 1) / perFrame;
                float[] env = new float[count];
                float max = 0.0001f;
                int pos = 0;
                for (int f = 0; f < count; f++)
                {
                    int n = Mathf.Min(perFrame, clip.samples - f * perFrame);
                    if (n <= 0)
                    {
                        break;
                    }
                    double sum = 0.0;
                    for (int i = 0; i < n; i++)
                    {
                        float s = 0f;
                        for (int c = 0; c < channels; c++)
                        {
                            s += data[pos + i * channels + c];
                        }
                        s /= channels;
                        sum += s * s;
                    }
                    pos += n * channels;
                    float rms = (float)Math.Sqrt(sum / n);
                    env[f] = rms;
                    if (rms > max)
                    {
                        max = rms;
                    }
                }
                for (int i = 0; i < env.Length; i++)
                {
                    float v = (float)Math.Pow(env[i] / max, 0.5) * 1.25f;
                    env[i] = v > 1f ? 1f : v;
                }
                // Лёгкое сглаживание, чтобы рот не дёргался на каждом шуме.
                float[] smooth = new float[env.Length];
                for (int i = 0; i < env.Length; i++)
                {
                    float a = env[Mathf.Max(0, i - 1)];
                    float b = env[i];
                    float c = env[Mathf.Min(env.Length - 1, i + 1)];
                    smooth[i] = (a + b + c) / 3f;
                }
                return smooth;
            }
            catch (Exception)
            {
                return null;
            }
        }

        private static Sprite[] GetTvSpeechFrames()
        {
            if (tvSpeechFrames != null)
            {
                return tvSpeechFrames;
            }
            try
            {
                Sprite[] all = Resources.FindObjectsOfTypeAll<Sprite>();
                List<Sprite> frames = new List<Sprite>();
                for (int i = 0; i < all.Length; i++)
                {
                    if (all[i] != null && all[i].name != null &&
                        all[i].name.StartsWith("BaldiTVSpeech_Sheet_", StringComparison.OrdinalIgnoreCase))
                    {
                        frames.Add(all[i]);
                    }
                }
                frames.Sort(delegate(Sprite a, Sprite b)
                {
                    return SpeechFrameIndex(a).CompareTo(SpeechFrameIndex(b));
                });
                // В памяти может оказаться несколько копий одного кадра
                // (атласы, повторная загрузка) — оставляем по одному на индекс.
                List<Sprite> unique = new List<Sprite>();
                int last = -1;
                for (int i = 0; i < frames.Count; i++)
                {
                    int idx = SpeechFrameIndex(frames[i]);
                    if (idx == last)
                    {
                        continue;
                    }
                    last = idx;
                    unique.Add(frames[i]);
                }
                tvSpeechFrames = unique.ToArray();
            }
            catch (Exception)
            {
                tvSpeechFrames = new Sprite[0];
            }
            return tvSpeechFrames;
        }

        private static int SpeechFrameIndex(Sprite sprite)
        {
            try
            {
                string n = sprite == null ? null : sprite.name;
                if (n == null)
                {
                    return 0;
                }
                int i = n.LastIndexOf('_');
                int v;
                if (i >= 0 && int.TryParse(n.Substring(i + 1), out v))
                {
                    return v;
                }
            }
            catch (Exception)
            {
            }
            return 0;
        }

        private static void SetBaldiImageVisible(bool visible)
        {
            try
            {
                Image img = GetBaldiImage();
                if (img != null)
                {
                    img.enabled = visible;
                }
            }
            catch (Exception)
            {
            }
        }

        private static Image GetBaldiImage()
        {
            try
            {
                BaldiTV tv = GetBaldiTv();
                if (tv == null)
                {
                    return null;
                }
                // Штатное поле игры.
                FieldInfo f = Compat.ResolveField(typeof(BaldiTV), "baldiImage",
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                Image img = f == null ? null : f.GetValue(tv) as Image;
                if (img != null)
                {
                    return img;
                }
                // Резерв: ищем объект, который анимирует клип BaldiTVSpeak.
                if (tv.transform != null)
                {
                    Image[] all = tv.transform.GetComponentsInChildren<Image>(true);
                    for (int i = 0; i < all.Length; i++)
                    {
                        if (all[i] != null && all[i].gameObject != null &&
                            all[i].gameObject.name.IndexOf("BaldiTVImage", StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            return all[i];
                        }
                    }
                }
            }
            catch (Exception)
            {
            }
            return null;
        }

        private static void PlayTvMouth()
        {
            Animator anim = GetTvAnimator();
            if (anim == null)
            {
                return;
            }
            try
            {
                if (!anim.enabled)
                {
                    anim.enabled = true;
                }
                if (anim.gameObject != null && !anim.gameObject.activeSelf)
                {
                    anim.gameObject.SetActive(true);
                }
                anim.Play("BaldiTVSpeak", -1, 0f);
            }
            catch (Exception)
            {
            }
        }

        // Аниматор рта — это НЕ baldiTvAnimator (у него контроллер движения ТВ:
        // BaldiTV_Up/Down/Idle). Рот анимирует отдельный Animator на объекте
        // BaldiTVImage, чей контроллер содержит клип/состояние "BaldiTVSpeak".
        private static Animator GetTvAnimator()
        {
            if (tvMouthAnimator != null)
            {
                return tvMouthAnimator;
            }
            try
            {
                BaldiTV tv = GetBaldiTv();
                if (tv == null)
                {
                    return null;
                }

                // 1) Штатный путь игры: AudioManagerAnimator для ТВ знает свой Animator.
                AudioManager tvAudio = GetTvAudioManager();
                if (tvAudio != null)
                {
                    FieldInfo af = Compat.ResolveField(tvAudio.GetType(), "animator",
                        BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                    if (af != null && typeof(Animator).IsAssignableFrom(af.FieldType))
                    {
                        Animator a = af.GetValue(tvAudio) as Animator;
                        if (a != null && HasTvSpeakClip(a))
                        {
                            tvMouthAnimator = a;
                            LogTvAnimator("audio", a);
                            return a;
                        }
                    }
                }

                // 2) Аниматор прямо на изображении Балди.
                FieldInfo imgField = Compat.ResolveField(typeof(BaldiTV), "baldiImage",
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                Image img = imgField == null ? null : imgField.GetValue(tv) as Image;
                if (img != null && img.gameObject != null)
                {
                    Animator a = img.gameObject.GetComponent<Animator>();
                    if (a != null && HasTvSpeakClip(a))
                    {
                        tvMouthAnimator = a;
                        LogTvAnimator("image", a);
                        return a;
                    }
                    Animator[] under = img.gameObject.GetComponentsInChildren<Animator>(true);
                    for (int i = 0; i < under.Length; i++)
                    {
                        if (under[i] != null && HasTvSpeakClip(under[i]))
                        {
                            tvMouthAnimator = under[i];
                            LogTvAnimator("image-child", under[i]);
                            return under[i];
                        }
                    }
                }

                // 3) Любой аниматор в иерархии ТВ с клипом речи.
                Animator[] all = tv.GetComponentsInChildren<Animator>(true);
                for (int i = 0; i < all.Length; i++)
                {
                    if (all[i] != null && HasTvSpeakClip(all[i]))
                    {
                        tvMouthAnimator = all[i];
                        LogTvAnimator("tv-hierarchy", all[i]);
                        return all[i];
                    }
                }
            }
            catch (Exception)
            {
            }
            return null;
        }

        private static bool HasTvSpeakClip(Animator anim)
        {
            try
            {
                RuntimeAnimatorController c = anim.runtimeAnimatorController;
                if (c == null || c.animationClips == null)
                {
                    return false;
                }
                AnimationClip[] clips = c.animationClips;
                for (int i = 0; i < clips.Length; i++)
                {
                    if (clips[i] != null && clips[i].name != null &&
                        clips[i].name.IndexOf("BaldiTVSpeak", StringComparison.OrdinalIgnoreCase) >= 0)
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

        private static void LogTvAnimator(string where, Animator anim)
        {
            try
            {
                string clips = "";
                RuntimeAnimatorController c = anim.runtimeAnimatorController;
                if (c != null && c.animationClips != null)
                {
                    AnimationClip[] arr = c.animationClips;
                    for (int i = 0; i < arr.Length; i++)
                    {
                        if (arr[i] != null)
                        {
                            clips += (clips.Length == 0 ? "" : ", ") + arr[i].name;
                        }
                    }
                }
                Debug.Log("[NullStyle] mouth animator (" + where + "): " + anim.name +
                    " | clips: " + clips);
            }
            catch (Exception)
            {
            }
        }

        private static void StopMouth()
        {
            StopMouthAnimation();
            SetBaldiImageVisible(false);
        }

        private static void StartNullVoice()
        {
            if (nullStarted)
            {
                return;
            }
            nullStarted = true;
            nullAudioStarted = false;
            LoadNullClip();
        }

        private static SoundObject MakeVoiceSound(AudioClip clip, bool animate)
        {
            SoundObject so = ScriptableObject.CreateInstance<SoundObject>();
            so.soundClip = clip;
            so.soundKey = "Vfx_NULL";
            so.subtitle = false;
            so.volumeMultiplier = 1f;
            so.addToMemory = false;
            // Для ТВ: включает Animator-анимацию рта в AudioManagerAnimator.
            so.hasAnimation = animate;

            // Берём маршрутизацию (mixer group / тип звука) у настоящей озвучки ивента,
            // чтобы голос звучал как остальные озвучки.
            try
            {
                SoundObject template = GetEventVoiceTemplate();
                if (template != null)
                {
                    so.soundType = template.soundType;
                    so.mixerOverride = template.mixerOverride;
                }
            }
            catch (Exception)
            {
            }
            return so;
        }

        private static SoundObject GetEventVoiceTemplate()
        {
            try
            {
                if (ec == null)
                {
                    return null;
                }
                FieldInfo f = Compat.ResolveField(typeof(EnvironmentController), "audEventNotification",
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                SoundObject so = f == null ? null : f.GetValue(ec) as SoundObject;
                if (so != null)
                {
                    return so;
                }
                List<RandomEvent> all = GetEventListPublic();
                if (all != null)
                {
                    for (int i = 0; i < all.Count; i++)
                    {
                        if (all[i] != null && all[i].EventIntro != null)
                        {
                            return all[i].EventIntro;
                        }
                    }
                }
            }
            catch (Exception)
            {
            }
            return null;
        }

        private static List<RandomEvent> GetEventListPublic()
        {
            try
            {
                FieldInfo f = Compat.ResolveField(typeof(EnvironmentController), "events",
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                return f == null || ec == null ? null : f.GetValue(ec) as List<RandomEvent>;
            }
            catch (Exception)
            {
                return null;
            }
        }

        private static AudioManager GetEnvironmentAudioManager()
        {
            try
            {
                FieldInfo f = Compat.ResolveField(typeof(EnvironmentController), "audMan",
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                return f == null || ec == null ? null : f.GetValue(ec) as AudioManager;
            }
            catch (Exception)
            {
                return null;
            }
        }

        private static void PlayNullAnnouncement()
        {
            if (nullClip == null)
            {
                return;
            }
            try
            {
                if (nullSoundObject != null)
                {
                    UnityEngine.Object.Destroy(nullSoundObject);
                }
                nullSoundObject = MakeVoiceSound(nullClip, false);
                AudioManager audMan = GetEnvironmentAudioManager();
                if (audMan != null)
                {
                    // Точно так же, как игра проигрывает озвучку объявления ивента.
                    audMan.PlaySingle(nullSoundObject);
                }
                else
                {
                    PlayNullFallback(nullClip);
                }
            }
            catch (Exception)
            {
                PlayNullFallback(nullClip);
            }
        }

        private static bool IsTvBusy(BaldiTV tv)
        {
            try
            {
                FieldInfo field = Compat.ResolveField(typeof(BaldiTV), "busy",
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                if (field != null)
                {
                    object value = field.GetValue(tv);
                    if (value is bool)
                    {
                        return (bool)value;
                    }
                }
            }
            catch (Exception)
            {
            }
            return false;
        }

        private static void TryStartTvLipSync(AudioClip clip)
        {
            BaldiTV tv = GetBaldiTv();
            if (tv == null || clip == null)
            {
                return;
            }

            try
            {
                if (baldiSoundObject != null)
                {
                    UnityEngine.Object.Destroy(baldiSoundObject);
                }
                baldiSoundObject = ScriptableObject.CreateInstance<SoundObject>();
                baldiSoundObject.soundClip = clip;
                baldiSoundObject.soundKey = "Vfx_NULL";
                baldiSoundObject.subtitle = false;

                AudioManager audio = GetTvAudioManager();
                if (audio != null)
                {
                    try { audio.FlushQueue(true); } catch (Exception) { }

                    try { audio.volumeModifier = 0f; } catch (Exception) { }
                    try
                    {
                        FieldInfo volMul = Compat.ResolveField(typeof(AudioManager), "volumeMultiplier",
                            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                        if (volMul != null) volMul.SetValue(audio, 0f);
                    }
                    catch (Exception) { }

                    try
                    {
                        if (audio.audioDevice != null)
                        {
                            audio.audioDevice.mute = true;
                            audio.audioDevice.volume = 0f;
                            audio.audioDevice.spatialBlend = 0f;
                            audio.audioDevice.bypassEffects = true;
                            audio.audioDevice.bypassListenerEffects = true;
                            audio.audioDevice.bypassReverbZones = true;
                        }
                    }
                    catch (Exception) { }
                }

                tv.Speak(baldiSoundObject);

                MuteTvAudio();
            }
            catch (Exception)
            {
            }
        }

        private static void StartBaldiAudioIfNeeded()
        {
            if (baldiAudioStarted)
            {
                return;
            }
            if (baldiClip == null)
            {
                baldiAudioStarted = true;
                return;
            }
            PlayBaldiFallback(baldiClip);
            baldiAudioStarted = true;
        }

        private static void StartNullAudioIfNeeded()
        {
            if (nullAudioStarted)
            {
                return;
            }
            if (nullClip == null)
            {
                nullAudioStarted = true;
                return;
            }
            PlayNullFallback(nullClip);
            nullAudioStarted = true;
        }

        private static void MuteTvAudio()
        {
            AudioManager audio = GetTvAudioManager();
            if (audio == null)
            {
                return;
            }
            try { audio.volumeModifier = 0f; } catch (Exception) { }
            try
            {
                FieldInfo volMul = Compat.ResolveField(typeof(AudioManager), "volumeMultiplier",
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                if (volMul != null) volMul.SetValue(audio, 0f);
            }
            catch (Exception) { }
            try
            {
                if (audio.audioDevice != null)
                {
                    audio.audioDevice.mute = true;
                    audio.audioDevice.volume = 0f;
                }
            }
            catch (Exception) { }
        }

        private static void RestoreTvAudio()
        {
            AudioManager audio = GetTvAudioManager();
            if (audio == null)
            {
                return;
            }
            try { audio.volumeModifier = 1f; } catch (Exception) { }
            try
            {
                FieldInfo volMul = Compat.ResolveField(typeof(AudioManager), "volumeMultiplier",
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                if (volMul != null) volMul.SetValue(audio, 1f);
            }
            catch (Exception) { }
            try
            {
                if (audio.audioDevice != null)
                {
                    audio.audioDevice.mute = false;
                    audio.audioDevice.volume = 1f;
                }
            }
            catch (Exception) { }
        }

        private static void PlayBaldiFallback(AudioClip clip)
        {
            GameObject go = new GameObject("OpenCodeCheats_BaldiVoice");
            go.hideFlags = HideFlags.HideAndDontSave;
            baldiSource = go.AddComponent<AudioSource>();
            baldiSource.clip = clip;
            baldiSource.playOnAwake = false;
            baldiSource.loop = false;
            baldiSource.spatialBlend = 0f;
            baldiSource.volume = 1f;
            baldiSource.pitch = 1f;
            baldiSource.priority = 0;
            baldiSource.bypassEffects = true;
            baldiSource.bypassListenerEffects = true;
            baldiSource.bypassReverbZones = true;
            baldiSource.ignoreListenerPause = true;
            baldiSource.Play();
        }

        private static void PlayNullFallback(AudioClip clip)
        {
            GameObject go = new GameObject("OpenCodeCheats_NullVoice");
            go.hideFlags = HideFlags.HideAndDontSave;
            nullSource = go.AddComponent<AudioSource>();
            nullSource.clip = clip;
            nullSource.playOnAwake = false;
            nullSource.loop = false;
            nullSource.spatialBlend = 0f;
            nullSource.volume = 1f;
            nullSource.pitch = 1f;
            nullSource.priority = 0;
            nullSource.bypassEffects = true;
            nullSource.bypassListenerEffects = true;
            nullSource.bypassReverbZones = true;
            nullSource.ignoreListenerPause = true;
            nullSource.Play();
        }

        private static void PauseVoice(bool pause)
        {
            // Пауза обоих голосовых источников (Балди и Нулл), а не только первого.
            if (baldiSource != null)
            {
                try
                {
                    if (pause)
                    {
                        baldiSource.Pause();
                    }
                    else
                    {
                        baldiSource.UnPause();
                    }
                }
                catch (Exception)
                {
                }
            }
            if (nullSource != null)
            {
                try
                {
                    if (pause)
                    {
                        nullSource.Pause();
                    }
                    else
                    {
                        nullSource.UnPause();
                    }
                }
                catch (Exception)
                {
                }
            }
            voicePaused = pause;

            if (baldiSource == null && nullSource == null)
            {
                AudioManager tvAudio = GetTvAudioManager();
                if (tvAudio != null)
                {
                    try
                    {
                        tvAudio.Pause(pause);
                    }
                    catch (Exception)
                    {
                    }
                }
            }
        }

        private static void StopVoice()
        {
            if (baldiSource != null)
            {
                try
                {
                    baldiSource.Stop();
                }
                catch (Exception)
                {
                }
                UnityEngine.Object.Destroy(baldiSource.gameObject);
                baldiSource = null;
            }
            if (nullSource != null)
            {
                try
                {
                    nullSource.Stop();
                }
                catch (Exception)
                {
                }
                UnityEngine.Object.Destroy(nullSource.gameObject);
                nullSource = null;
            }

            AudioManager tvAudio = GetTvAudioManager();
            if (tvAudio != null)
            {
                try
                {
                    tvAudio.FlushQueue(true);
                }
                catch (Exception)
                {
                }
            }
            AudioManager envAudio = GetEnvironmentAudioManager();
            if (envAudio != null)
            {
                try
                {
                    envAudio.FlushQueue(true);
                }
                catch (Exception)
                {
                }
            }
            RestoreTvAudio();

            if (baldiSoundObject != null)
            {
                try
                {
                    UnityEngine.Object.Destroy(baldiSoundObject);
                }
                catch (Exception)
                {
                }
                baldiSoundObject = null;
            }
            if (baldiAnnounceSound != null)
            {
                try
                {
                    UnityEngine.Object.Destroy(baldiAnnounceSound);
                }
                catch (Exception)
                {
                }
                baldiAnnounceSound = null;
            }

            voicePaused = false;
            mouthTimer = 0f;
            mouthProbeTime = 0f;
            mouthProbeSprite = null;
            mouthAnimatorOk = false;
            mouthManual = false;
            StopMouthAnimation();
            if (mouthDriver != null)
            {
                try
                {
                    UnityEngine.Object.Destroy(mouthDriver.gameObject);
                }
                catch (Exception)
                {
                }
                mouthDriver = null;
            }
            mouthOriginalSprite = null;
        }

        private static void StopMusic()
        {
            if (musicSource == null)
            {
                musicStarted = false;
                return;
            }
            try
            {
                musicSource.Stop();
            }
            catch (Exception)
            {
            }
            UnityEngine.Object.Destroy(musicSource.gameObject);
            musicSource = null;
            musicStarted = false;
        }

        private static void StartMusic()
        {
            if (musicStarted || musicSource != null)
            {
                return;
            }
            if (musicClip == null)
            {
                LoadMusicClip();
            }
            if (musicClip == null)
            {
                return;
            }

            GameObject go = new GameObject("OpenCodeCheats_NullStyleMusic");
            go.hideFlags = HideFlags.HideAndDontSave;
            musicSource = go.AddComponent<AudioSource>();
            musicSource.clip = musicClip;
            musicSource.playOnAwake = false;
            musicSource.loop = true;
            musicSource.spatialBlend = 0f;
            musicSource.volume = 0.44f;
            // Замедление мелодии «немного».
            musicSource.pitch = 0.85f;
            musicSource.priority = 0;
            musicSource.bypassEffects = false;
            musicSource.bypassListenerEffects = false;
            musicSource.bypassReverbZones = false;
            musicSource.ignoreListenerPause = true;
            AddReverbFilter(musicSource);
            musicSource.Play();
            musicStarted = true;
        }

        private static void AddReverbFilter(AudioSource src)
        {
            try
            {
                AudioReverbFilter reverb = src.gameObject.AddComponent<AudioReverbFilter>();
                reverb.reverbPreset = AudioReverbPreset.Hallway;
                reverb.dryLevel = -600f;
                reverb.room = -200f;
                reverb.roomHF = -400f;
                reverb.decayTime = 3.2f;
                reverb.decayHFRatio = 0.6f;
                reverb.reflectionsLevel = -400f;
                reverb.reverbLevel = 250f;
            }
            catch (Exception)
            {
            }
        }

        private static bool UseEnglishVoice()
        {
            // Русская озвучка — только для русского интерфейса; для всех
            // остальных языков берём английские клипы (как в играх с EN VA).
            return !CheatLoc.IsRussian;
        }

        private static AudioClip LoadBaldiClip()
        {
            bool english = UseEnglishVoice();
            if (baldiClip != null && baldiClipEnglish == english)
            {
                return baldiClip;
            }
            if (baldiClip != null)
            {
                UnityEngine.Object.Destroy(baldiClip);
                baldiClip = null;
            }
            baldiClipEnglish = english;
            // Имя клипа = имя Animator-состояния рта на BaldiTV ("BaldiTVSpeak").
            return LoadVoiceResource(english ? BaldiVoiceEnResource : BaldiVoiceResource, ref baldiClip, "BaldiTVSpeak");
        }

        private static AudioClip LoadOutroClip()
        {
            bool english = UseEnglishVoice();
            if (outroClip != null && outroClipEnglish == english)
            {
                return outroClip;
            }
            if (outroClip != null)
            {
                UnityEngine.Object.Destroy(outroClip);
                outroClip = null;
            }
            outroClipEnglish = english;
            // Имя как у состояния рта ТВ, чтобы не было предупреждений аниматора.
            // Английская версия аутро — та же реплика Балди из BaldiVoiceEn.
            return LoadVoiceResource(english ? BaldiVoiceEnResource : OutroVoiceResource, ref outroClip, "BaldiTVSpeak");
        }

        private static AudioClip LoadNullClip()
        {
            bool english = UseEnglishVoice();
            if (nullClip != null && nullClipEnglish == english)
            {
                return nullClip;
            }
            if (nullClip != null)
            {
                UnityEngine.Object.Destroy(nullClip);
                nullClip = null;
            }
            nullClipEnglish = english;
            return LoadVoiceResource(english ? NullVoiceEnResource : NullVoiceResource, ref nullClip, "OpenCodeCheats_NullVoice");
        }

        private static AudioClip LoadMusicClip()
        {
            if (musicClip != null)
            {
                return musicClip;
            }
            return LoadVoiceResource(NullStyleMusicResource, ref musicClip, "OpenCodeCheats_NullStyleMusic");
        }

        // Пугающий звук "Pitch Drop", который слышно по всей школе (2D, 34%).
        private static AudioClip LoadScaryClip()
        {
            if (scaryClip != null)
            {
                return scaryClip;
            }
            return LoadVoiceResource(ScaryPitchResource, ref scaryClip, "OpenCodeCheats_ScaryPitch");
        }

        private static void StartScareSound()
        {
            if (scareSource != null)
            {
                return;
            }
            if (scaryClip == null)
            {
                LoadScaryClip();
            }
            if (scaryClip == null)
            {
                return;
            }
            try
            {
                GameObject go = new GameObject("OpenCodeCheats_NullScare");
                go.hideFlags = HideFlags.HideAndDontSave;
                scareSource = go.AddComponent<AudioSource>();
                scareSource.clip = scaryClip;
                scareSource.playOnAwake = false;
                scareSource.loop = true;
                scareSource.spatialBlend = 0f; // на всю школу, без затухания
                scareSource.volume = 0.34f;    // 34% как просил пользователь
                scareSource.pitch = 1f;
                scareSource.priority = 0;
                scareSource.bypassEffects = false;
                scareSource.bypassListenerEffects = false;
                scareSource.bypassReverbZones = false;
                scareSource.ignoreListenerPause = true;
                AddReverbFilter(scareSource);
                scareSource.Play();
            }
            catch (Exception)
            {
                scareSource = null;
            }
        }

        private static void StopScareSound()
        {
            if (scareSource == null)
            {
                return;
            }
            try
            {
                scareSource.Stop();
            }
            catch (Exception)
            {
            }
            try
            {
                UnityEngine.Object.Destroy(scareSource.gameObject);
            }
            catch (Exception)
            {
            }
            scareSource = null;
        }

        private static AudioClip LoadVoiceResource(string resourceName, ref AudioClip clipOut, string clipName)
        {
            try
            {
                Assembly asm = Assembly.GetExecutingAssembly();
                Stream stream = asm.GetManifestResourceStream(resourceName);
                if (stream == null)
                {
                    string[] names = asm.GetManifestResourceNames();
                    for (int i = 0; i < names.Length; i++)
                    {
                        if (names[i].EndsWith(resourceName.Substring(resourceName.LastIndexOf('.') + 1), StringComparison.OrdinalIgnoreCase))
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
                // Ресурс упакован gzip'ом при сборке — распаковываем без потерь.
                if (data.Length > 2 && data[0] == 0x1f && data[1] == 0x8b)
                {
                    data = Gunzip(data);
                    if (data == null)
                    {
                        return null;
                    }
                }
                if (data.Length < 44)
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
                    if (size < 0)
                    {
                        break;
                    }
                    if (id == "fmt " && pos + 24 <= data.Length)
                    {
                        channels = BitConverter.ToInt16(data, pos + 10);
                        sampleRate = BitConverter.ToInt32(data, pos + 12);
                        bits = BitConverter.ToInt16(data, pos + 22);
                    }
                    else if (id == "data")
                    {
                        dataOffset = pos + 8;
                        dataSize = Math.Min(size, data.Length - dataOffset);
                        break;
                    }
                    pos += 8 + size + (size & 1);
                }

                if (channels <= 0 || sampleRate <= 0 || bits != 16 || dataSize <= 1)
                {
                    return null;
                }

                int frameCount = dataSize / (2 * channels);
                if (frameCount <= 0)
                {
                    return null;
                }

                float[] samples = new float[frameCount];
                for (int i = 0; i < frameCount; i++)
                {
                    int index = dataOffset + i * 2 * channels;
                    int sum = 0;
                    for (int c = 0; c < channels; c++)
                    {
                        sum += BitConverter.ToInt16(data, index + c * 2);
                    }
                    samples[i] = (sum / (float)channels) / 32768f;
                }

                AudioClip clip = AudioClip.Create(clipName, frameCount, 1, sampleRate, false);
                clip.SetData(samples, 0);
                clipOut = clip;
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
                using (GZipStream gz = new GZipStream(input, CompressionMode.Decompress))
                using (MemoryStream output = new MemoryStream())
                {
                    byte[] buffer = new byte[81920];
                    int read;
                    while ((read = gz.Read(buffer, 0, buffer.Length)) > 0)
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

        // ------------------------------------------------------------ world

        private static void StopActiveEvents()
        {
            try
            {
                if (ec != null && ec.CurrentEventTypes != null && ec.CurrentEventTypes.Count > 0)
                {
                    CheatEvents.StopAllEvents();
                }
            }
            catch (Exception)
            {
            }
        }

        private static void FreezeBaldi()
        {
            baldi = ec == null ? null : ec.GetBaldi();
            if (baldi == null)
            {
                return;
            }

            baldiSnapshot = true;
            baldiSavedAnger = GetBaldiAnger();
            baldiSavedBaseAnger = baldi.baseAnger;

            Entity entity = baldi.Navigator == null ? null : baldi.Navigator.Entity;
            if (entity != null)
            {
                baldiSavedFrozen = entity.Frozen;
                entity.SetFrozen(true);
            }

            try
            {
                if (baldi.AudMan != null)
                {
                    baldi.AudMan.FlushQueue(true);
                }
            }
            catch (Exception)
            {
            }

            baldiAnimators = baldi.GetComponentsInChildren<Animator>(true);
            baldiAnimatorSpeeds = new float[baldiAnimators.Length];
            for (int i = 0; i < baldiAnimators.Length; i++)
            {
                if (baldiAnimators[i] == null)
                {
                    continue;
                }
                baldiAnimatorSpeeds[i] = baldiAnimators[i].speed;
                baldiAnimators[i].speed = 0f;
            }
        }

        private static void RestoreBaldi()
        {
            if (!baldiSnapshot)
            {
                return;
            }

            if (baldi != null)
            {
                if (baldiAnimators != null)
                {
                    for (int i = 0; i < baldiAnimators.Length; i++)
                    {
                        if (baldiAnimators[i] != null)
                        {
                            baldiAnimators[i].speed = baldiAnimatorSpeeds[i];
                        }
                    }
                }

                Entity entity = baldi.Navigator == null ? null : baldi.Navigator.Entity;
                if (entity != null)
                {
                    entity.SetFrozen(baldiSavedFrozen);
                }
                SetBaldiAnger(baldiSavedAnger);
                baldi.baseAnger = baldiSavedBaseAnger;
            }

            baldiSnapshot = false;
            baldiAnimators = null;
            baldiAnimatorSpeeds = null;
            baldi = null;
        }

        // Прячет всех персонажей, кроме Null. Вызывается каждый кадр погони,
        // поэтому даже вновь появившиеся NPC исчезают сразу.
        private static void HideNpcs()
        {
            if (ec == null)
            {
                return;
            }

            if (ec.Npcs != null)
            {
                for (int i = 0; i < ec.Npcs.Count; i++)
                {
                    HideNpc(ec.Npcs[i]);
                }
            }

            // Балди может быть не в списке NPC — прячем отдельно.
            HideNpc(baldi);

            // Раз в полсекунды подчищаем вообще всех NPC в сцене.
            npcScanTimer -= Time.unscaledDeltaTime;
            if (npcScanTimer > 0f)
            {
                return;
            }
            npcScanTimer = 0.5f;
            try
            {
                NPC[] all = Resources.FindObjectsOfTypeAll<NPC>();
                for (int i = 0; i < all.Length; i++)
                {
                    NPC npc = all[i];
                    if (npc == null || npc.gameObject == null)
                    {
                        continue;
                    }
                    // Только объекты из сцены, не префабы/ассеты.
                    if (!npc.gameObject.scene.IsValid())
                    {
                        continue;
                    }
                    HideNpc(npc);
                }
            }
            catch (Exception)
            {
            }
        }

        private static void HideNpc(NPC npc)
        {
            if (npc == null || npc.gameObject == null)
            {
                return;
            }
            if (!NpcTracked(npc))
            {
                npcRefs.Add(npc);
                npcWasActive.Add(npc.gameObject.activeSelf);
            }
            if (npc.gameObject.activeSelf)
            {
                npc.gameObject.SetActive(false);
            }
        }

        private static bool NpcTracked(NPC npc)
        {
            for (int i = 0; i < npcRefs.Count; i++)
            {
                if (npcRefs[i] == npc)
                {
                    return true;
                }
            }
            return false;
        }

        private static void RestoreNpcs()
        {
            for (int i = 0; i < npcRefs.Count; i++)
            {
                NPC npc = npcRefs[i];
                if (npc == null || npc.gameObject == null)
                {
                    continue;
                }
                bool active = npcWasActive[i];
                if (npc.gameObject.activeSelf != active)
                {
                    npc.gameObject.SetActive(active);
                }
            }
        }

        private static void ResetNotebooks()
        {
            if (ec == null || ec.notebooks == null)
            {
                return;
            }

            for (int i = 0; i < ec.notebooks.Count; i++)
            {
                Notebook notebook = ec.notebooks[i];
                if (notebook == null)
                {
                    continue;
                }
                try
                {
                    // Прячем все штатные тетради: во время Null Style игрок
                    // собирает только наши копии, разложенные по школе.
                    // Иначе тетради, привязанные к заданиям (машина, шарики),
                    // остаются запертыми внутри невыполненных активностей.
                    SetNotebookCollected(notebook, false);
                    notebook.Hide(true);
                }
                catch (Exception)
                {
                }
            }

            SetManagerInt("foundNotebooks", 0);
            SetManagerInt("missedNotebooks", 0);
            SetManagerBool("allNotebooksFound", false);
            int target = DesiredNotebookCount();
            try
            {
                ec.notebookTotal = target;
            }
            catch (Exception)
            {
            }
            UpdateHud(0, target);
        }

        private static void RestoreNotebooksSnapshot()
        {
            for (int i = 0; i < notebookRefs.Count; i++)
            {
                Notebook notebook = notebookRefs[i];
                if (notebook == null)
                {
                    continue;
                }
                try
                {
                    SetNotebookCollected(notebook, notebookWasCollected[i]);
                    notebook.Hide(notebookWasHidden[i]);
                }
                catch (Exception)
                {
                }
            }
        }

        // Сколько тетрадей должно быть в Null Style на каждом уровне.
        private static int DesiredNotebookCount()
        {
            int level = 1;
            try
            {
                if (manager != null)
                {
                    level = manager.CurrentLevel;
                }
            }
            catch (Exception)
            {
            }
            // CurrentLevel нумеруется с нуля, поэтому этаж = level + 1.
            int floor = level + 1;
            switch (floor)
            {
                case 1:
                    return 10;
                case 2:
                    return 13;
                case 3:
                    return 15;
                case 4:
                    return 17;
                default:
                    return floor <= 1 ? 10 : 20;
            }
        }

        // Добавляет недостающие тетради (клоны обычной), чтобы на уровне их стало
        // 10/13/15/17/20 в зависимости от номера уровня.
        private static void AddExtraNotebooks()
        {
            try
            {
                if (ec == null || ec.notebooks == null || ec.notebooks.Count == 0 || manager == null)
                {
                    return;
                }
                if (extraNotebookObjects.Count > 0)
                {
                    return;
                }
                int target = DesiredNotebookCount();
                int extra = target;

                Notebook template = null;
                for (int i = 0; i < ec.notebooks.Count; i++)
                {
                    if (ec.notebooks[i] != null)
                    {
                        template = ec.notebooks[i];
                        break;
                    }
                }
                if (template == null)
                {
                    return;
                }

                HashSet<Cell> usedCells = new HashSet<Cell>();
                for (int n = 0; n < extra; n++)
                {
                    Cell cell = null;
                    for (int attempt = 0; attempt < 40 && cell == null; attempt++)
                    {
                        try
                        {
                            Cell candidate = ec.RandomCell(false, false, true);
                            if (candidate != null && IsGoodEventCell(candidate) &&
                                !usedCells.Contains(candidate))
                            {
                                cell = candidate;
                            }
                        }
                        catch (Exception)
                        {
                        }
                    }
                    if (cell == null)
                    {
                        continue;
                    }
                    usedCells.Add(cell);

                    GameObject go = UnityEngine.Object.Instantiate(template.gameObject) as GameObject;
                    if (go == null)
                    {
                        continue;
                    }
                    go.name = "OpenCodeCheats_ExtraNotebook";
                    go.hideFlags = HideFlags.DontSave;
                    // Штатная тетрадь может лежать внутри неактивной активности:
                    // выносим клон в корень сцены и включаем.
                    go.transform.SetParent(null, true);
                    go.SetActive(true);

                    Vector3 pos = cell.CenterWorldPosition;
                    float feet = GetPlayerFeetY();
                    float y = template.transform.position.y;
                    if (y < feet + 0.8f || y > feet + 4.5f)
                    {
                        y = feet + 2f;
                    }
                    pos.y = y;
                    go.transform.position = pos;
                    go.transform.rotation = template.transform.rotation;

                    // Включаем всю иерархию, иначе отдельные части остаются невидимыми.
                    Transform[] trs = go.GetComponentsInChildren<Transform>(true);
                    for (int ti = 0; ti < trs.Length; ti++)
                    {
                        if (trs[ti] != null && !trs[ti].gameObject.activeSelf)
                        {
                            trs[ti].gameObject.SetActive(true);
                        }
                    }

                    Notebook nb = go.GetComponent<Notebook>();
                    SoundObject pickupSound = nb == null ? null : nb.audPickup;
                    SpriteRenderer visual = go.GetComponentInChildren<SpriteRenderer>(true);
                    if (visual != null)
                    {
                        visual.enabled = true;
                        visual.sortingOrder = 200;
                        Color sc = visual.color;
                        sc.a = 1f;
                        visual.color = sc;
                        if (visual.sprite == null)
                        {
                            visual.sprite = FindNotebookSprite(template);
                        }
                    }

                    // Анимация тетради: то же, что делает Notebook.Start().
                    Animator anim = go.GetComponentInChildren<Animator>(true);
                    if (anim != null)
                    {
                        try
                        {
                            FieldInfo colorField = typeof(Notebook).GetField("color",
                                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                            string[] colors = colorField == null ? null : colorField.GetValue(template) as string[];
                            if (colors != null && colors.Length > 0)
                            {
                                string colorName = colors[UnityEngine.Random.Range(0, colors.Length)];
                                anim.Play("NotebookAnim_" + colorName, -1, UnityEngine.Random.value);
                            }
                        }
                        catch (Exception)
                        {
                        }
                    }

                    // Коллайдер для клика (ставим подбор на его объект).
                    SphereCollider sphere = go.GetComponentInChildren<SphereCollider>(true);
                    GameObject clickGo = sphere != null ? sphere.gameObject : go;
                    if (sphere == null)
                    {
                        sphere = clickGo.AddComponent<SphereCollider>();
                        sphere.radius = 0.6f;
                        // Слой клика берём у корня тетради.
                        clickGo.layer = go.layer;
                    }
                    sphere.enabled = true;

                    CheatNotebookPickup pickup = clickGo.AddComponent<CheatNotebookPickup>();
                    pickup.audPickup = pickupSound;
                    pickup.audMan = GetEnvironmentAudioManager();
                    pickup.visual = visual;
                    pickup.fallbackSprite = visual != null ? visual.sprite : FindNotebookSprite(template);
                    pickup.root = go;

                    // Спрайт делаем самосветящимся, иначе в тёмной школе он тёмный.
                    try
                    {
                        Shader spriteShader = Shader.Find("Sprites/Default");
                        if (spriteShader != null && visual != null)
                        {
                            Material unlit = new Material(spriteShader);
                            unlit.hideFlags = HideFlags.HideAndDontSave;
                            visual.sharedMaterial = unlit;
                            pickup.ownedMaterial = unlit;
                        }
                    }
                    catch (Exception)
                    {
                    }

                    // Штатная тетрадь больше не нужна: клик обрабатываем сами.
                    if (nb != null)
                    {
                        nb.enabled = false;
                        UnityEngine.Object.Destroy(nb);
                    }

                    extraNotebookObjects.Add(go);
                }

                // Все штатные тетради спрятаны, поэтому общий счётчик =
                // ровно число наших тетрадей.
                ec.notebookTotal = extraNotebookObjects.Count;
                UpdateHud(manager.FoundNotebooks, ec.notebookTotal);
            }
            catch (Exception)
            {
            }
        }

        // Активности могут снова показать «свою» тетрадь (машина, шарики).
        // Во время погони все штатные тетради остаются скрытыми.
        private static void HideForeignNotebooks()
        {
            if (ec == null || ec.notebooks == null)
            {
                return;
            }
            for (int i = 0; i < ec.notebooks.Count; i++)
            {
                Notebook nb = ec.notebooks[i];
                if (nb == null)
                {
                    continue;
                }
                try
                {
                    // Всегда, а не только при hidden=false: игра может
                    // включить спрайт обратно, не меняя флаг hidden.
                    nb.Hide(true);
                }
                catch (Exception)
                {
                }
            }
        }

        private static void SetActivityField(Activity act, string name, object value)
        {
            try
            {
                FieldInfo f = typeof(Activity).GetField(name,
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                if (f != null)
                {
                    f.SetValue(act, value);
                }
            }
            catch (Exception)
            {
            }
        }

        // Засчитываем тетрадь без вызова BaseGameManager.CollectNotebooks:
        // иначе игра при достижении лимита включает "бонусный режим" у машины.
        public static void CollectNotebookForEvent(CheatNotebookPickup pickup)
        {
            try
            {
                if (pickup != null)
                {
                    collectedPickups.Add(pickup);
                }
                if (manager == null || ec == null)
                {
                    return;
                }
                int found = manager.FoundNotebooks + 1;
                SetManagerInt("foundNotebooks", found);
                UpdateHud(found, ec.notebookTotal);
            }
            catch (Exception)
            {
            }
        }

        // Null забирает тетради: счёт уменьшается, а тетради снова появляются.
        private static void StealNotebooks(int count)
        {
            try
            {
                if (manager == null || ec == null || count <= 0)
                {
                    return;
                }
                int want = Mathf.Min(count, manager.FoundNotebooks);
                int stolen = 0;
                while (stolen < want && collectedPickups.Count > 0)
                {
                    CheatNotebookPickup pickup = collectedPickups[collectedPickups.Count - 1];
                    collectedPickups.RemoveAt(collectedPickups.Count - 1);
                    if (pickup == null)
                    {
                        continue;
                    }
                    pickup.Reactivate(FindRandomNotebookPosition());
                    stolen++;
                }
                if (stolen > 0)
                {
                    int found = Mathf.Max(0, manager.FoundNotebooks - stolen);
                    SetManagerInt("foundNotebooks", found);
                    UpdateHud(found, ec.notebookTotal);
                    CheatUI.Notify("NULL забрал тетради: " + stolen, CheatUI.Danger);
                }
            }
            catch (Exception)
            {
            }
        }

        private static Vector3 FindRandomNotebookPosition()
        {
            try
            {
                if (ec == null)
                {
                    return Vector3.zero;
                }
                for (int attempt = 0; attempt < 40; attempt++)
                {
                    Cell cell = ec.RandomCell(false, false, true);
                    if (cell != null && IsGoodEventCell(cell))
                    {
                        Vector3 pos = cell.CenterWorldPosition;
                        pos.y = GetPlayerFeetY() + 2f;
                        return pos;
                    }
                }
            }
            catch (Exception)
            {
            }
            return player == null ? Vector3.zero : player.transform.position + player.transform.forward * 2f;
        }

        private static void RemoveExtraNotebooks()
        {
            for (int i = 0; i < extraNotebookObjects.Count; i++)
            {
                GameObject go = extraNotebookObjects[i];
                if (go == null)
                {
                    continue;
                }
                try
                {
                    UnityEngine.Object.Destroy(go);
                }
                catch (Exception)
                {
                }
            }
            extraNotebookObjects.Clear();
            collectedPickups.Clear();
        }

        private static Sprite FindNotebookSprite(Notebook template)
        {
            try
            {
                Sprite[] all = Resources.FindObjectsOfTypeAll<Sprite>();
                for (int i = 0; i < all.Length; i++)
                {
                    if (all[i] != null && all[i].name == "Notebooks")
                    {
                        return all[i];
                    }
                }
                for (int i = 0; i < all.Length; i++)
                {
                    if (all[i] != null && all[i].name != null &&
                        all[i].name.StartsWith("NotebookAnim_Sheet_", StringComparison.OrdinalIgnoreCase))
                    {
                        return all[i];
                    }
                }
                if (template != null)
                {
                    SpriteRenderer tsr = template.GetComponentInChildren<SpriteRenderer>(true);
                    if (tsr != null)
                    {
                        return tsr.sprite;
                    }
                }
            }
            catch (Exception)
            {
            }
            return null;
        }

        // После Null Style все мат. машины считаются решёнными,
        // а их тетради (если ещё не собраны) просто лежат и их можно забрать.
        private static void SolveMathMachines()
        {
            try
            {
                MathMachine[] machines = Resources.FindObjectsOfTypeAll<MathMachine>();
                for (int i = 0; i < machines.Length; i++)
                {
                    MathMachine mm = machines[i];
                    if (mm == null || mm.gameObject == null || !mm.gameObject.scene.IsValid())
                    {
                        continue;
                    }
                    try
                    {
                        SetActivityField(mm, "completed", true);
                        mm.SetBonusMode(false);
                        Notebook nb = GetActivityNotebook(mm);
                        if (nb != null && !nb.collected)
                        {
                            try
                            {
                                nb.gameObject.SetActive(true);
                            }
                            catch (Exception)
                            {
                            }
                            SetNotebookCollected(nb, false);
                            nb.Hide(false);
                        }
                    }
                    catch (Exception)
                    {
                    }
                }
            }
            catch (Exception)
            {
            }
        }

        private static Notebook GetActivityNotebook(Activity act)
        {
            try
            {
                FieldInfo f = typeof(Activity).GetField("notebook",
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                return f == null ? null : f.GetValue(act) as Notebook;
            }
            catch (Exception)
            {
                return null;
            }
        }

        private static void RestoreManagerSnapshot()
        {
            SetManagerInt("foundNotebooks", savedFoundNotebooks);
            SetManagerInt("missedNotebooks", savedMissedNotebooks);
            SetManagerBool("allNotebooksFound", savedAllNotebooksFound);
            SetManagerFloat("notebookAngerVal", savedNotebookAngerVal);
            // Возвращаем общее число тетрадей уровня (оно менялось при добавлении лишних).
            try
            {
                if (ec != null && savedNotebookTotal > 0)
                {
                    ec.notebookTotal = savedNotebookTotal;
                }
            }
            catch (Exception)
            {
            }
            UpdateHud(savedFoundNotebooks, savedNotebookTotal);
        }

        private static bool AllNotebooksCollected()
        {
            if (manager == null || ec == null)
            {
                return false;
            }

            // Во время Null Style цель задаётся нами (по этажу).
            int total = DesiredNotebookCount();
            if (ec != null && ec.notebookTotal > 0)
            {
                total = ec.notebookTotal;
            }
            if (total <= 0)
            {
                return false;
            }
            return manager.FoundNotebooks >= total;
        }

        private static void Complete()
        {
            StopVoice();
            StopMusic();
            StopScareSound();
            RestoreNpcs();
            RestoreBaldi();
            DestroyNull();
            SetLightsOff(false);
            RestoreLightsSnapshot();
            RestorePosters();
            RestoreWallNullFaces();
            RestoreEnvironmentCorruption();
            RestoreBlockFlag();

            // Возвращаем состояние тетрадей, которое было ДО Null Style
            // (например, было собрано 2 из 4 — снова будет 2).
            RemoveExtraNotebooks();
            RestoreNotebooksSnapshot();
            RestoreManagerSnapshot();
            SolveMathMachines();

            CheatUI.Notify("Null Style завершён: все тетради собраны", CheatUI.Success);

            // Мир уже восстановлен, но напоследок Baldi TV снова выезжает
            // и произносит финальную фразу (с синхронизацией губ).
            StartOutro();
        }

        // ------------------------------------------------------------ outro

        private static void StartOutro()
        {
            outroStarted = false;
            outroVoiceStarted = false;
            outroVoiceAt = 0f;
            outroVoiceEndTime = 0f;
            // Страховка, чтобы ивент не завис, если ТВ недоступен.
            outroDeadline = Time.time + 20f;
            timer = 0f;
            phase = Phase.Outro;
        }

        private static void UpdateOutro()
        {
            if (!outroStarted)
            {
                if (timer < 0.9f)
                {
                    return;
                }
                if (!StartOutroTv())
                {
                    if (Time.time > outroDeadline)
                    {
                        FinishOutro();
                    }
                    return;
                }
                outroStarted = true;
                // AnnounceEvent: Exclamation(2.5с) → Static(0.25с) → BaldiSpeaks.
                outroVoiceAt = timer + 2.75f;
                return;
            }

            if (!outroVoiceStarted)
            {
                if (timer >= outroVoiceAt)
                {
                    PlayOutroVoice();
                    outroVoiceStarted = true;
                    outroVoiceEndTime = timer + (outroClip == null ? NoVoiceFreezeTime : outroClip.length) + 0.1f;
                }
                return;
            }

            // Дальше ждём именно конца клипа: дедлайн нужен только пока
            // озвучка ещё не началась, иначе длинная фраза обрывается.
            if (timer >= outroVoiceEndTime)
            {
                FinishOutro();
            }
        }

        private static bool StartOutroTv()
        {
            try
            {
                BaldiTV tv = GetBaldiTv();
                if (tv == null)
                {
                    return false;
                }
                AudioClip clip = LoadOutroClip();
                if (clip == null)
                {
                    return false;
                }
                if (outroSoundObject != null)
                {
                    UnityEngine.Object.Destroy(outroSoundObject);
                }
                // Без hasAnimation: рот ведём мы сами, аниматор ТВ не трогаем.
                outroSoundObject = MakeVoiceSound(clip, false);
                if (tv.gameObject != null && !tv.gameObject.activeSelf)
                {
                    tv.gameObject.SetActive(true);
                }
                tv.ReInit();
                tv.AnnounceEvent(outroSoundObject);
                MuteTvAudio();
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }

        private static void PlayOutroVoice()
        {
            AudioClip clip = LoadOutroClip();
            if (clip == null)
            {
                StopMouth();
                return;
            }
            try
            {
                if (outroAnnounceSound != null)
                {
                    UnityEngine.Object.Destroy(outroAnnounceSound);
                }
                outroAnnounceSound = MakeVoiceSound(clip, false);
                AudioManager audMan = GetEnvironmentAudioManager();
                if (audMan != null)
                {
                    audMan.PlaySingle(outroAnnounceSound);
                }
                else
                {
                    PlayBaldiFallback(clip);
                }
            }
            catch (Exception)
            {
                PlayBaldiFallback(clip);
            }

            try
            {
                Image img = GetBaldiImage();
                if (img != null && mouthOriginalSprite == null)
                {
                    mouthOriginalSprite = img.sprite;
                }
            }
            catch (Exception)
            {
            }
            SetBaldiImageVisible(true);
            StartMouthForClip(clip);
        }

        private static void FinishOutro()
        {
            StopMouth();
            StopVoice();
            try
            {
                if (outroSoundObject != null)
                {
                    UnityEngine.Object.Destroy(outroSoundObject);
                }
            }
            catch (Exception)
            {
            }
            outroSoundObject = null;
            try
            {
                if (outroAnnounceSound != null)
                {
                    UnityEngine.Object.Destroy(outroAnnounceSound);
                }
            }
            catch (Exception)
            {
            }
            outroAnnounceSound = null;
            outroStarted = false;
            outroVoiceStarted = false;
            ClearSnapshots();
            phase = Phase.Idle;
        }

        // Аварийное завершение финальной сцены (ручная остановка/смена сцены).
        private static void StopOutro()
        {
            if (phase != Phase.Outro && !outroStarted && !outroVoiceStarted)
            {
                return;
            }
            try
            {
                StopMouth();
            }
            catch (Exception)
            {
            }
            try
            {
                if (outroSoundObject != null)
                {
                    UnityEngine.Object.Destroy(outroSoundObject);
                }
            }
            catch (Exception)
            {
            }
            outroSoundObject = null;
            try
            {
                if (outroAnnounceSound != null)
                {
                    UnityEngine.Object.Destroy(outroAnnounceSound);
                }
            }
            catch (Exception)
            {
            }
            outroAnnounceSound = null;
            outroStarted = false;
            outroVoiceStarted = false;
        }

        private static void InvokeAllNotebooks()
        {
            if (manager == null)
            {
                return;
            }
            MethodInfo method = Compat.ResolveMethod(typeof(BaseGameManager), "AllNotebooks", Type.EmptyTypes);
            if (method != null)
            {
                method.Invoke(manager, null);
            }
        }

        private static void UpdateHud(int found, int total)
        {
            try
            {
                CoreGameManager core = Singleton<CoreGameManager>.Instance;
                if (core == null)
                {
                    return;
                }
                HudManager hud = core.GetHud(0);
                if (hud == null)
                {
                    return;
                }
                int max = Mathf.Max(total, found);
                hud.UpdateNotebookText(0, found.ToString() + "/" + max.ToString(), false);
                hud.SetNotebookDisplay(true);
            }
            catch (Exception)
            {
            }
        }

        private static void RestoreBlockFlag()
        {
            CheatState.BlockRandomEvents = blockSnapshot;
        }

        private static Color GetAmbientLighting()
        {
            try
            {
                FieldInfo f = Compat.ResolveField(typeof(EnvironmentController), "lighting",
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                if (f != null && ec != null)
                {
                    object v = f.GetValue(ec);
                    if (v is Color)
                    {
                        return (Color)v;
                    }
                }
            }
            catch (Exception)
            {
            }
            return Color.black;
        }

        private static void SetAmbientLighting(Color c)
        {
            try
            {
                FieldInfo f = Compat.ResolveField(typeof(EnvironmentController), "lighting",
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                if (f != null && ec != null)
                {
                    f.SetValue(ec, c);
                }
            }
            catch (Exception)
            {
            }
        }

        private static void SetLightsOff(bool off)
        {
            if (ec == null)
            {
                return;
            }
            try
            {
                ec.SetAllLights(!off);
                lightsOff = off;
            }
            catch (Exception)
            {
            }
        }

        // Кровавое/глитчевое освещение: красный свет по школе,
        // в некоторых участках — только тусклый голубой.
        private static void ApplyBloodyLights()
        {
            try
            {
                if (ec == null)
                {
                    return;
                }
                if (ambientSaved)
                {
                    SetAmbientLighting(new Color(0.35f, 0f, 0f));
                }
                if (!lightsSnapshotted || ec.lights == null)
                {
                    return;
                }

                int count = Mathf.Min(ec.lights.Count, lightCells.Count);
                for (int i = 0; i < count; i++)
                {
                    Cell c = ec.lights[i];
                    if (c == null || !c.hasLight)
                    {
                        continue;
                    }
                    bool blueZone = (i % 9 == 0) || Hash01(i * 13 + 5) > 0.88f;
                    c.lightOn = true;
                    if (blueZone)
                    {
                        c.lightColor = new Color(0.15f, 0.3f, 1f);
                        c.lightStrength = 1;
                    }
                    else
                    {
                        c.lightColor = new Color(0.85f, 0.04f, 0.04f);
                        c.lightStrength = 2;
                    }
                    ec.UpdateLightingAtCell(c);
                }
            }
            catch (Exception)
            {
            }
        }

        // Живой глитч: лампы школы случайно мигают, меняют цвет на красный/голубой и гаснут.
        private static void UpdateSchoolGlitch(float dt)
        {
            if (ec == null || ec.lights == null || ec.lights.Count == 0)
            {
                return;
            }
            glitchTimer -= dt;
            if (glitchTimer > 0f)
            {
                return;
            }
            glitchTimer = 0.1f + Rand() * 0.22f;

            try
            {
                // Периодически возвращаем базовое кровавое освещение:
                // отдельные лампы гаснут навсегда, и школа темнела бы полностью.
                if (Rand() < 0.15f)
                {
                    ApplyBloodyLights();
                }
                int bursts = 4 + (int)(Rand() * 5f);
                for (int k = 0; k < bursts; k++)
                {
                    int i = (int)(Rand() * ec.lights.Count);
                    if (i < 0 || i >= ec.lights.Count)
                    {
                        continue;
                    }
                    Cell c = ec.lights[i];
                    if (c == null || !c.hasLight)
                    {
                        continue;
                    }
                    float r = Rand();
                    if (r < 0.3f)
                    {
                        c.lightOn = false;
                    }
                    else if (r < 0.65f)
                    {
                        c.lightOn = true;
                        c.lightColor = new Color(0.9f, 0f, 0f);
                        c.lightStrength = 2;
                    }
                    else
                    {
                        c.lightOn = true;
                        c.lightColor = new Color(0.1f, 0.25f, 1f);
                        c.lightStrength = 1;
                    }
                    ec.UpdateLightingAtCell(c);
                }
                SetAmbientLighting(Rand() < 0.25f
                    ? new Color(0.08f, 0.08f, 0.45f)
                    : new Color(0.35f, 0f, 0f));

                // Глитчевое мерцание материалов школы.
                for (int i = 0; i < envCreatedMaterials.Count; i++)
                {
                    Material m = envCreatedMaterials[i];
                    if (m == null)
                    {
                        continue;
                    }
                    float v = Rand();
                    Color c;
                    if (v < 0.1f)
                    {
                        c = new Color(0.03f, 0.05f, 0.35f, 1f);
                    }
                    else if (v < 0.2f)
                    {
                        c = new Color(0.02f, 0.02f, 0.02f, 1f);
                    }
                    else
                    {
                        c = new Color(0.22f + Rand() * 0.28f, 0.01f, 0.01f, 1f);
                    }
                    TintMaterial(m, c);
                    try
                    {
                        if (m.HasProperty("_EmissionColor"))
                        {
                            m.SetColor("_EmissionColor",
                                new Color(0.15f + Rand() * 0.2f, 0f, 0f, 1f));
                        }
                    }
                    catch (Exception)
                    {
                    }
                }

                // Основной глитч школы: цвет стен/полов/потолков резко меняется.
                float gv = Rand();
                Color glitchColor;
                if (gv < 0.15f)
                {
                    glitchColor = new Color(0.05f, 0.1f, 0.5f, 1f);
                }
                else if (gv < 0.3f)
                {
                    glitchColor = new Color(0.02f, 0.02f, 0.02f, 1f);
                }
                else
                {
                    glitchColor = new Color(0.2f + Rand() * 0.35f, 0.01f, 0.01f, 1f);
                }
                ApplyEnvGlitchColors(glitchColor);
            }
            catch (Exception)
            {
            }
        }

        private static void RestoreLightsSnapshot()
        {
            try
            {
                if (ec != null)
                {
                    if (ambientSaved)
                    {
                        SetAmbientLighting(savedAmbient);
                    }
                    if (lightsSnapshotted && ec.lights != null)
                    {
                        int count = Mathf.Min(ec.lights.Count, lightCells.Count);
                        for (int i = 0; i < count; i++)
                        {
                            Cell c = ec.lights[i];
                            if (c == null)
                            {
                                continue;
                            }
                            c.lightOn = lightWasOn[i];
                            c.lightColor = lightWasColor[i];
                            c.lightStrength = lightWasStrength[i];
                            ec.UpdateLightingAtCell(c);
                        }
                    }
                }
            }
            catch (Exception)
            {
            }

            lightsSnapshotted = false;
            ambientSaved = false;
            bloodyApplied = false;
            glitchTimer = 0f;
            lightCells.Clear();
            lightWasOn.Clear();
            lightWasColor.Clear();
            lightWasStrength.Clear();
        }

        // ------------------------------------------------------------ posters

        private static Texture GetMainTextureSafe(Material m)
        {
            try
            {
                if (m != null && m.HasProperty("_MainTex"))
                {
                    return m.mainTexture;
                }
            }
            catch (Exception)
            {
            }
            return null;
        }

        private static readonly string[] EnvColorProps = { "_Color", "_BaseColor", "_TintColor", "_TextureColor" };

        // Красит материал во все цветовые свойства, которые реально есть у шейдера.
        private static void TintMaterial(Material m, Color c)
        {
            if (m == null)
            {
                return;
            }
            for (int i = 0; i < EnvColorProps.Length; i++)
            {
                try
                {
                    if (m.HasProperty(EnvColorProps[i]))
                    {
                        m.SetColor(EnvColorProps[i], c);
                    }
                }
                catch (Exception)
                {
                }
            }
        }

        private static void ApplyCreepyPosters()
        {
            RestorePosters();
            try
            {
                if (ec == null)
                {
                    return;
                }

                HashSet<Texture> posterTex = new HashSet<Texture>();
                if (ec.posterTextures != null)
                {
                    for (int i = 0; i < ec.posterTextures.Count; i++)
                    {
                        Texture t = ec.posterTextures[i];
                        if (t != null)
                        {
                            posterTex.Add(t);
                        }
                    }
                }
                if (ec.loadedPosters != null)
                {
                    for (int i = 0; i < ec.loadedPosters.Count; i++)
                    {
                        PosterObject po = ec.loadedPosters[i];
                        if (po == null)
                        {
                            continue;
                        }
                        if (po.material != null)
                        {
                            for (int j = 0; j < po.material.Length; j++)
                            {
                                Texture pmTex = GetMainTextureSafe(po.material[j]);
                                if (pmTex != null)
                                {
                                    posterTex.Add(pmTex);
                                }
                            }
                        }
                        if (po.baseTexture != null)
                        {
                            posterTex.Add(po.baseTexture);
                        }
                    }
                }

                List<Renderer> sceneRenderers = new List<Renderer>();
                UnityEngine.SceneManagement.Scene scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
                GameObject[] roots = scene.GetRootGameObjects();
                for (int i = 0; i < roots.Length; i++)
                {
                    if (roots[i] == null)
                    {
                        continue;
                    }
                    Renderer[] rs = roots[i].GetComponentsInChildren<Renderer>(true);
                    for (int j = 0; j < rs.Length; j++)
                    {
                        sceneRenderers.Add(rs[j]);
                    }
                }

                for (int i = 0; i < sceneRenderers.Count; i++)
                {
                    Renderer r = sceneRenderers[i];
                    if (r == null)
                    {
                        continue;
                    }
                    Material original = r.sharedMaterial;
                    if (original == null)
                    {
                        continue;
                    }

                    // Ищем постеры только по имени объекта/материала/родителей.
                    // Сравнение по текстуре опасно: атлас может использоваться и стенами.
                    bool isPoster = false;
                    {
                        string n = r.gameObject.name;
                        if (n.IndexOf("poster", StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            isPoster = true;
                        }
                        else if (original.name.IndexOf("poster", StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            isPoster = true;
                        }
                        else
                        {
                            Transform p = r.transform.parent;
                            while (p != null && !isPoster)
                            {
                                if (p.name.IndexOf("poster", StringComparison.OrdinalIgnoreCase) >= 0)
                                {
                                    isPoster = true;
                                }
                                p = p.parent;
                            }
                        }
                    }
                    if (!isPoster)
                    {
                        continue;
                    }

                    int variant = posterRenderers.Count % 4;
                    Texture2D creepy = GetBloodyNullPoster(variant);
                    if (creepy == null)
                    {
                        continue;
                    }

                    Material copy = new Material(original);
                    if (copy.HasProperty("_MainTex"))
                    {
                        copy.mainTexture = creepy;
                    }
                    if (copy.HasProperty("_Color"))
                    {
                        copy.color = Color.white;
                    }
                    r.sharedMaterial = copy;

                    posterRenderers.Add(r);
                    posterOriginalMaterials.Add(original);
                    posterCreatedMaterials.Add(copy);
                }
            }
            catch (Exception)
            {
            }
        }

        private static void RestorePosters()
        {
            try
            {
                for (int i = 0; i < posterRenderers.Count; i++)
                {
                    Renderer r = posterRenderers[i];
                    if (r != null && i < posterOriginalMaterials.Count)
                    {
                        r.sharedMaterial = posterOriginalMaterials[i];
                    }
                }
            }
            catch (Exception)
            {
            }
            for (int i = 0; i < posterCreatedMaterials.Count; i++)
            {
                if (posterCreatedMaterials[i] != null)
                {
                    UnityEngine.Object.Destroy(posterCreatedMaterials[i]);
                }
            }
            posterRenderers.Clear();
            posterOriginalMaterials.Clear();
            posterCreatedMaterials.Clear();
        }

        // ------------------------------------------------------------ school corruption

        // Вся школа становится тёмно-кровавой и «глитчевой»: копии материалов
        // стен/полов/потолков перекрашиваются, часть получает рваную текстуру.
        // Оригинальные материалы не трогаются и возвращаются после ивента.
        private static void ApplyEnvironmentCorruption()
        {
            if (envCorrupted)
            {
                return;
            }
            envCorrupted = true;
            try
            {
                if (!fogSaved)
                {
                    savedFog = RenderSettings.fog;
                    savedFogColor = RenderSettings.fogColor;
                    savedFogMode = RenderSettings.fogMode;
                    savedFogDensity = RenderSettings.fogDensity;
                    fogSaved = true;
                }
                RenderSettings.fog = true;
                RenderSettings.fogMode = FogMode.ExponentialSquared;
                RenderSettings.fogColor = new Color(0.06f, 0f, 0f);
                RenderSettings.fogDensity = 0.018f;

                // Перекрашиваем школу через MaterialPropertyBlock: он не создаёт
                // материалы и не ломает шейдеры (в отличие от подмены материала).
                GameObject[] roots = UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects();
                for (int i = 0; i < roots.Length; i++)
                {
                    if (roots[i] == null)
                    {
                        continue;
                    }
                    Renderer[] rs = roots[i].GetComponentsInChildren<Renderer>(true);
                    for (int j = 0; j < rs.Length; j++)
                    {
                        Renderer r = rs[j];
                        if (r == null || r is SpriteRenderer ||
                            r is LineRenderer || r is TrailRenderer || r is SkinnedMeshRenderer)
                        {
                            continue;
                        }
                        if (r.GetType().Name.IndexOf("Particle", StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            continue;
                        }
                        if (!r.gameObject.activeInHierarchy)
                        {
                            continue;
                        }
                        try
                        {
                            if (nullObject != null && r.transform.IsChildOf(nullObject.transform))
                            {
                                continue;
                            }
                            if (player != null && r.transform.IsChildOf(player.transform))
                            {
                                continue;
                            }
                            if (r.GetComponentInParent<Notebook>() != null)
                            {
                                continue;
                            }
                        }
                        catch (Exception)
                        {
                        }
                        MaterialPropertyBlock original = new MaterialPropertyBlock();
                        try
                        {
                            r.GetPropertyBlock(original);
                        }
                        catch (Exception)
                        {
                            continue;
                        }
                        // Не перетираем чужие per-instance данные.
                        if (!original.isEmpty)
                        {
                            continue;
                        }
                        envRenderers.Add(r);
                        envOriginalBlocks.Add(original);
                    }
                }
                ApplyEnvGlitchColors(new Color(0.32f, 0.02f, 0.02f));
            }
            catch (Exception)
            {
            }
        }

        private static void ApplyEnvGlitchColors(Color c)
        {
            if (envRenderers.Count == 0)
            {
                return;
            }
            try
            {
                if (envBlock == null)
                {
                    envBlock = new MaterialPropertyBlock();
                }
                envBlock.Clear();
                envBlock.SetColor("_Color", c);
                envBlock.SetColor("_BaseColor", c);
                envBlock.SetColor("_TintColor", c);
                envBlock.SetColor("_EmissionColor", new Color(c.r * 0.6f, 0f, 0f, 1f));
                for (int i = 0; i < envRenderers.Count; i++)
                {
                    Renderer r = envRenderers[i];
                    if (r != null)
                    {
                        r.SetPropertyBlock(envBlock);
                    }
                }
            }
            catch (Exception)
            {
            }
        }

        private static Material MakeCorruptedMaterial(Material orig)
        {
            try
            {
                Material m = new Material(orig);
                m.hideFlags = HideFlags.HideAndDontSave;
                Color baseCol = Color.white;
                try
                {
                    if (m.HasProperty("_Color"))
                    {
                        baseCol = m.GetColor("_Color");
                    }
                }
                catch (Exception)
                {
                }
                TintMaterial(m, new Color(baseCol.r * 0.3f + 0.06f, baseCol.g * 0.08f,
                    baseCol.b * 0.08f, baseCol.a));
                try
                {
                    if (m.HasProperty("_EmissionColor"))
                    {
                        m.EnableKeyword("_EMISSION");
                        m.SetColor("_EmissionColor", new Color(0.18f, 0f, 0f));
                    }
                }
                catch (Exception)
                {
                }
                // Часть поверхностей получает рваную глитч-текстуру.
                // Shader Graph-материалы не трогаем: у них _MainTex может
                // числиться свойством, но не быть текстурой.
                if (envCreatedMaterials.Count % 4 == 0 && m.HasProperty("_MainTex") &&
                    m.shader != null &&
                    m.shader.name.IndexOf("Graph", StringComparison.OrdinalIgnoreCase) < 0)
                {
                    Texture2D tex = GetEnvGlitchTexture(envCreatedMaterials.Count % 3);
                    if (tex != null)
                    {
                        m.SetTexture("_MainTex", tex);
                    }
                }
                return m;
            }
            catch (Exception)
            {
                return null;
            }
        }

        private static Texture2D GetEnvGlitchTexture(int variant)
        {
            while (envGlitchTextures.Count <= variant)
            {
                envGlitchTextures.Add(null);
            }
            if (envGlitchTextures[variant] == null)
            {
                envGlitchTextures[variant] = BuildEnvGlitchTexture(variant);
            }
            return envGlitchTextures[variant];
        }

        private static Texture2D BuildEnvGlitchTexture(int variant)
        {
            try
            {
                const int size = 128;
                Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
                tex.filterMode = FilterMode.Point;
                tex.wrapMode = TextureWrapMode.Repeat;
                Color32[] px = new Color32[size * size];
                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        float n = Hash01(x * 31 + y * 17 + variant * 113);
                        float v = 0.04f + n * 0.12f;
                        Color c = new Color(v * 1.6f, v * 0.2f, v * 0.2f, 1f);
                        if (Hash01(x * 7 + y * 131 + variant * 7) > 0.965f)
                        {
                            c = variant == 1 ? new Color(0.1f, 0.35f, 0.9f) : new Color(0.85f, 0.05f, 0.05f);
                        }
                        px[y * size + x] = c;
                    }
                }
                // Горизонтальные «рваные» полосы.
                for (int i = 0; i < 18; i++)
                {
                    int y0 = (int)(Hash01(i * 37 + variant * 11) * size);
                    int h = 1 + (int)(Hash01(i * 53 + 3) * 4f);
                    float bright = Hash01(i * 91 + variant);
                    Color stripe = bright > 0.7f ? new Color(0.5f, 0.02f, 0.02f)
                        : (bright > 0.4f ? new Color(0.05f, 0.12f, 0.4f) : new Color(0.02f, 0.02f, 0.02f));
                    for (int y = y0; y < y0 + h && y < size; y++)
                    {
                        for (int x = 0; x < size; x++)
                        {
                            px[y * size + x] = stripe;
                        }
                    }
                }
                tex.SetPixels32(px);
                tex.Apply();
                return tex;
            }
            catch (Exception)
            {
                return null;
            }
        }

        private static void RestoreEnvironmentCorruption()
        {
            try
            {
                for (int i = 0; i < envRenderers.Count; i++)
                {
                    Renderer r = envRenderers[i];
                    if (r != null && i < envOriginalMaterials.Count)
                    {
                        r.sharedMaterials = envOriginalMaterials[i];
                    }
                }
            }
            catch (Exception)
            {
            }
            try
            {
                // Возвращаем исходные per-instance данные рендереров.
                for (int i = 0; i < envRenderers.Count; i++)
                {
                    Renderer r = envRenderers[i];
                    if (r != null && i < envOriginalBlocks.Count)
                    {
                        r.SetPropertyBlock(envOriginalBlocks[i]);
                    }
                }
            }
            catch (Exception)
            {
            }
            envOriginalBlocks.Clear();
            envBlock = null;
            for (int i = 0; i < envCreatedMaterials.Count; i++)
            {
                if (envCreatedMaterials[i] != null)
                {
                    UnityEngine.Object.Destroy(envCreatedMaterials[i]);
                }
            }
            for (int i = 0; i < envGlitchTextures.Count; i++)
            {
                if (envGlitchTextures[i] != null)
                {
                    UnityEngine.Object.Destroy(envGlitchTextures[i]);
                }
            }
            envRenderers.Clear();
            envOriginalMaterials.Clear();
            envCreatedMaterials.Clear();
            envGlitchTextures.Clear();
            envCorrupted = false;
            try
            {
                if (fogSaved)
                {
                    RenderSettings.fog = savedFog;
                    RenderSettings.fogColor = savedFogColor;
                    RenderSettings.fogMode = savedFogMode;
                    RenderSettings.fogDensity = savedFogDensity;
                }
            }
            catch (Exception)
            {
            }
            fogSaved = false;
        }

        private static Texture2D GetCreepyPosterTexture(int variant)
        {
            if (creepyPosterTextures == null)
            {
                creepyPosterTextures = new Texture2D[4];
            }
            int v = Mathf.Abs(variant) % 4;
            if (creepyPosterTextures[v] == null)
            {
                creepyPosterTextures[v] = BuildCreepyPoster(v);
            }
            return creepyPosterTextures[v];
        }

        private static Texture2D BuildCreepyPoster(int variant)
        {
            try
            {
                const int size = 128;
                Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
                tex.filterMode = FilterMode.Bilinear;
                tex.wrapMode = TextureWrapMode.Clamp;
                Color32[] px = new Color32[size * size];

                bool blue = variant == 2;
                bool pale = variant == 3;
                Color baseCol = blue ? new Color(0.02f, 0.04f, 0.12f)
                    : (pale ? new Color(0.12f, 0.12f, 0.1f) : new Color(0.22f, 0.01f, 0.01f));

                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        float n = Hash01(x * 13 + y * 7 + variant * 97);
                        float g = 0.55f + n * 0.7f;
                        Color c = new Color(baseCol.r * g, baseCol.g * g, baseCol.b * g, 1f);
                        if (n > 0.94f)
                        {
                            c = blue ? new Color(0.15f, 0.35f, 0.95f) : new Color(0.8f, 0.05f, 0.05f);
                        }
                        px[y * size + x] = c;
                    }
                }

                // Глаза
                int eyeR = size / 11;
                int eyeY = size * 3 / 5;
                DrawPosterEye(px, size, size * 2 / 5, eyeY, eyeR);
                DrawPosterEye(px, size, size * 3 / 5, eyeY, eyeR);

                // Рот
                int mx = size / 2;
                int my = size / 4;
                int mrx = size / 6;
                int mry = size / 22;
                for (int y = my - mry; y <= my + mry; y++)
                {
                    for (int x = mx - mrx; x <= mx + mrx; x++)
                    {
                        if (x < 0 || y < 0 || x >= size || y >= size)
                        {
                            continue;
                        }
                        float dx = (x - mx) / (float)mrx;
                        float dy = (y - my) / (float)mry;
                        if (dx * dx + dy * dy <= 1f)
                        {
                            px[y * size + x] = new Color32(5, 0, 0, 255);
                        }
                    }
                }

                // Кровавые подтёки (у красных вариантов)
                if (!blue && !pale)
                {
                    for (int i = 0; i < 8; i++)
                    {
                        int x = (int)(Hash01(i * 31 + variant) * size);
                        int len = (int)(Hash01(i * 17 + 3) * size * 0.5f);
                        int w = 1 + (int)(Hash01(i * 7) * 3f);
                        for (int y = 0; y < len; y++)
                        {
                            for (int dx = 0; dx < w; dx++)
                            {
                                int xx = x + dx;
                                if (xx >= 0 && xx < size)
                                {
                                    px[y * size + xx] = new Color32(120, 0, 0, 255);
                                }
                            }
                        }
                    }
                }

                tex.SetPixels32(px);
                tex.Apply();
                return tex;
            }
            catch (Exception)
            {
                return null;
            }
        }

        private static void DrawPosterEye(Color32[] px, int size, int cx, int cy, int r)
        {
            for (int y = cy - r; y <= cy + r; y++)
            {
                for (int x = cx - r; x <= cx + r; x++)
                {
                    if (x < 0 || y < 0 || x >= size || y >= size)
                    {
                        continue;
                    }
                    int dx = x - cx;
                    int dy = y - cy;
                    int d2 = dx * dx + dy * dy;
                    if (d2 <= r * r)
                    {
                        px[y * size + x] = new Color32(235, 235, 220, 255);
                    }
                    int pr = r / 3;
                    if (d2 <= pr * pr)
                    {
                        px[y * size + x] = new Color32(10, 0, 0, 255);
                    }
                }
            }
        }

        // ---------------------------------------------------------- bloody Null photos
        // Кровавая "фотка" Null: берём реальный спрайт Null из PNG, красим всё в
        // кроваво-красный, добавляем подтёки крови и тёмный фон. Эти текстуры
        // натягиваются на постеры и на собственные фотографии на стенах коридоров.

        private static Texture2D GetBloodyNullPoster(int variant)
        {
            if (bloodyNullPosters == null)
            {
                bloodyNullPosters = new Texture2D[4];
            }
            int v = Mathf.Abs(variant) % 4;
            if (bloodyNullPosters[v] == null)
            {
                bloodyNullPosters[v] = BuildBloodyNullPoster(v);
            }
            return bloodyNullPosters[v];
        }

        private static Texture2D BuildBloodyNullPoster(int variant)
        {
            try
            {
                const int size = 256;
                Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
                tex.filterMode = FilterMode.Bilinear;
                tex.wrapMode = TextureWrapMode.Clamp;
                Color32[] px = new Color32[size * size];

                // Фон: тёмная кровавая "фотография" с потёками и виньеткой.
                int seed = variant * 131 + 7;
                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        float n = Hash01(x * 13 + y * 7 + seed);
                        float cx = (x - size * 0.5f) / (size * 0.5f);
                        float cy = (y - size * 0.5f) / (size * 0.5f);
                        float dist = Mathf.Sqrt(cx * cx + cy * cy);
                        float vign = Mathf.Clamp01(1.15f - dist * 0.7f);
                        int r = (int)((26f + n * 64f) * vign);
                        int g = (int)((n * 12f) * vign);
                        int b = (int)((n * 10f) * vign);
                        px[y * size + x] = new Color32((byte)r, (byte)g, (byte)b, 255);
                    }
                }

                // Наносим сам спрайт Null, перекрашивая его в кровь.
                GetNullSprite();
                Texture2D src = nullSpriteTexture;
                bool drew = false;
                if (src != null)
                {
                    try
                    {
                        Color32[] sp = src.GetPixels32();
                        int sw = src.width;
                        int sh = src.height;
                        if (sp != null && sw > 0 && sh > 0)
                        {
                            float fit = size * 0.86f / (float)sh;
                            int dw = Mathf.Max(1, (int)(sw * fit));
                            int dh = Mathf.Max(1, (int)(sh * fit));
                            int ox = (size - dw) / 2;
                            int oy = (int)(size * 0.06f);
                            for (int y = 0; y < dh; y++)
                            {
                                int sy = y * sh / dh;
                                for (int x = 0; x < dw; x++)
                                {
                                    int sx = x * sw / dw;
                                    Color32 s = sp[sy * sw + sx];
                                    if (s.a < 40)
                                    {
                                        continue;
                                    }
                                    int lum = (s.r + s.g + s.b) / 3;
                                    int rr = (int)Mathf.Clamp(110f + lum * 0.85f, 0f, 255f);
                                    int gg = (int)Mathf.Clamp(lum * 0.14f, 0f, 255f);
                                    int bb = (int)Mathf.Clamp(lum * 0.12f, 0f, 255f);
                                    int pxx = ox + x;
                                    int pyy = oy + y;
                                    if (pxx >= 0 && pyy >= 0 && pxx < size && pyy < size)
                                    {
                                        px[pyy * size + pxx] = new Color32((byte)rr, (byte)gg, (byte)bb, 255);
                                    }
                                }
                            }
                            drew = true;
                        }
                    }
                    catch (Exception)
                    {
                    }
                }

                if (!drew)
                {
                    // Запасной вариант: рисуем кровавую голову с глазами.
                    int cxp = size / 2;
                    int cyp = size * 9 / 16;
                    FillEllipse(px, size, size, cxp, cyp, size / 4, size / 3, new Color32(140, 12, 12, 255));
                    FillEllipse(px, size, size, cxp - size / 12, cyp + size / 12, size / 26, size / 20, new Color32(20, 0, 0, 255));
                    FillEllipse(px, size, size, cxp + size / 12, cyp + size / 12, size / 26, size / 20, new Color32(20, 0, 0, 255));
                }

                // Кровавые подтёки сверху вниз по всей фотке.
                int drips = 10 + (variant % 3) * 3;
                for (int i = 0; i < drips; i++)
                {
                    int x = (int)(Hash01(i * 37 + seed) * size);
                    int top = (int)(Hash01(i * 53 + 11) * size * 0.7f) + size / 6;
                    int len = (int)(Hash01(i * 17 + 5) * size * 0.5f) + 6;
                    int w = 1 + (int)(Hash01(i * 7 + 2) * 3f);
                    for (int y = 0; y < len; y++)
                    {
                        int yy = top - y;
                        if (yy < 0)
                        {
                            break;
                        }
                        for (int dx = 0; dx < w; dx++)
                        {
                            int xx = x + dx;
                            if (xx >= 0 && xx < size)
                            {
                                px[yy * size + xx] = new Color32((byte)(95 + (int)(Hash01(yy * 3 + i) * 40f)), 0, 0, 255);
                            }
                        }
                    }
                }

                tex.SetPixels32(px);
                tex.Apply();
                return tex;
            }
            catch (Exception)
            {
                return null;
            }
        }

        private static Texture2D GetBloodyWallTexture()
        {
            if (wallNullTexture == null)
            {
                wallNullTexture = GetBloodyNullPoster(0);
            }
            return wallNullTexture;
        }

        private static bool WallPhotoSpotFree(List<Vector3> placed, Vector3 p)
        {
            for (int i = 0; i < placed.Count; i++)
            {
                if ((placed[i] - p).sqrMagnitude < 4f)
                {
                    return false;
                }
            }
            return true;
        }

        // Ставит "фотографии" кровавого Null на стены коридоров/классов.
        private static void SpawnWallNullFaces()
        {
            if (wallNullDecals.Count > 0)
            {
                return;
            }
            try
            {
                if (ec == null || player == null)
                {
                    return;
                }
                Texture2D tex = GetBloodyWallTexture();
                if (tex == null)
                {
                    return;
                }
                Shader shader = Shader.Find("Unlit/Texture");
                if (shader == null)
                {
                    shader = Shader.Find("Sprites/Default");
                }
                if (shader == null)
                {
                    return;
                }

                float feetY = GetPlayerFeetY();
                Vector3[] dirs = new Vector3[]
                {
                    Vector3.forward, Vector3.back, Vector3.left, Vector3.right
                };

                // Сначала вешаем несколько фоток прямо рядом с игроком — чтобы
                // их было видно сразу, а не только где-то в другом крыле школы.
                List<Vector3> placedPos = new List<Vector3>();
                try
                {
                    Vector3[] nearDirs = new Vector3[]
                    {
                        Vector3.forward, Vector3.back, Vector3.left, Vector3.right,
                        new Vector3(1f, 0f, 1f).normalized, new Vector3(-1f, 0f, 1f).normalized,
                        new Vector3(1f, 0f, -1f).normalized, new Vector3(-1f, 0f, -1f).normalized
                    };
                    Vector3 origin = player.transform.position;
                    origin.y = feetY + 2.2f;
                    for (int h = 0; h < 2; h++)
                    {
                        Vector3 o = origin + Vector3.up * (h * 1.1f);
                        for (int i = 0; i < nearDirs.Length; i++)
                        {
                            RaycastHit nh;
                            try
                            {
                                if (!Physics.Raycast(o, nearDirs[i], out nh, 18f))
                                {
                                    continue;
                                }
                            }
                            catch (Exception)
                            {
                                continue;
                            }
                            if (nh.distance < 0.8f || Mathf.Abs(nh.normal.y) > 0.5f)
                            {
                                continue;
                            }
                            if (nh.collider != null && nh.collider.isTrigger)
                            {
                                continue;
                            }
                            Vector3 nplace = nh.point + nh.normal * 0.03f;
                            nplace.y = feetY + 2.2f;
                            if (!WallPhotoSpotFree(placedPos, nplace))
                            {
                                continue;
                            }
                            CreateWallNullDecal(tex, shader, nplace, nh.normal);
                            placedPos.Add(nplace);
                        }
                    }
                }
                catch (Exception)
                {
                }

                int spawned = wallNullDecals.Count;
                int target = 96;
                int attempts = 0;
                while (spawned < target && attempts < 320)
                {
                    attempts++;
                    Cell c = null;
                    try
                    {
                        c = ec.RandomCell(false, false, true);
                    }
                    catch (Exception)
                    {
                    }
                    if (c == null || !IsGoodEventCell(c))
                    {
                        continue;
                    }
                    bool placed = false;
                    for (int d = 0; d < dirs.Length && !placed; d++)
                    {
                        Vector3 org;
                        try
                        {
                            org = c.CenterWorldPosition;
                        }
                        catch (Exception)
                        {
                            break;
                        }
                        org.y = feetY + 2.2f;
                        RaycastHit hit;
                        try
                        {
                            if (!Physics.Raycast(org, dirs[d], out hit, 10f))
                            {
                                continue;
                            }
                        }
                        catch (Exception)
                        {
                            continue;
                        }
                        if (Mathf.Abs(hit.normal.y) > 0.5f)
                        {
                            continue;
                        }
                        if (hit.collider != null && hit.collider.isTrigger)
                        {
                            continue;
                        }
                        Vector3 place = hit.point + hit.normal * 0.03f;
                        place.y = feetY + 2.2f;
                        if (!WallPhotoSpotFree(placedPos, place))
                        {
                            placed = true; // не зацикливаемся на этой клетке
                            break;
                        }
                        CreateWallNullDecal(tex, shader, place, hit.normal);
                        placedPos.Add(place);
                        spawned++;
                        placed = true;
                    }
                }
            }
            catch (Exception)
            {
            }
        }

        private static void CreateWallNullDecal(Texture2D tex, Shader shader, Vector3 pos, Vector3 normal)
        {
            try
            {
                // Две квада спина к спине: фотка гарантированно видна с обеих
                // сторон, даже если ориентация Quad в Unity отличается.
                CreateWallNullDecalFace(tex, shader, pos + normal * 0.02f, normal);
                CreateWallNullDecalFace(tex, shader, pos + normal * 0.04f, -normal);
            }
            catch (Exception)
            {
            }
        }

        private static void CreateWallNullDecalFace(Texture2D tex, Shader shader, Vector3 pos, Vector3 facing)
        {
            try
            {
                GameObject go = GameObject.CreatePrimitive(PrimitiveType.Quad);
                go.name = "OpenCodeCheats_NullWallPhoto";
                go.hideFlags = HideFlags.HideAndDontSave;
                Collider col = go.GetComponent<Collider>();
                if (col != null)
                {
                    UnityEngine.Object.Destroy(col);
                }
                go.transform.position = pos;
                go.transform.rotation = Quaternion.LookRotation(facing, Vector3.up);
                go.transform.localScale = new Vector3(2.7f, 2.7f, 1f);
                Renderer r = go.GetComponent<Renderer>();
                if (r == null)
                {
                    UnityEngine.Object.Destroy(go);
                    return;
                }
                Material m = new Material(shader);
                m.mainTexture = tex;
                if (m.HasProperty("_Color"))
                {
                    m.color = Color.white;
                }
                r.sharedMaterial = m;
                wallNullDecals.Add(go);
                wallNullMaterials.Add(m);
            }
            catch (Exception)
            {
            }
        }

        private static void RestoreWallNullFaces()
        {
            for (int i = 0; i < wallNullDecals.Count; i++)
            {
                if (wallNullDecals[i] != null)
                {
                    UnityEngine.Object.Destroy(wallNullDecals[i]);
                }
            }
            wallNullDecals.Clear();
            for (int i = 0; i < wallNullMaterials.Count; i++)
            {
                if (wallNullMaterials[i] != null)
                {
                    UnityEngine.Object.Destroy(wallNullMaterials[i]);
                }
            }
            wallNullMaterials.Clear();
            wallNullTexture = null;
        }

        private static BaldiTV GetBaldiTv()
        {
            try
            {
                CoreGameManager core = Singleton<CoreGameManager>.Instance;
                if (core == null)
                {
                    return null;
                }
                HudManager hud = core.GetHud(0);
                if (hud == null)
                {
                    return null;
                }
                return hud.BaldiTv;
            }
            catch (Exception)
            {
                return null;
            }
        }

        private static AudioManager GetTvAudioManager()
        {
            BaldiTV tv = GetBaldiTv();
            if (tv == null)
            {
                return null;
            }
            try
            {
                FieldInfo field = Compat.ResolveField(typeof(BaldiTV), "baldiTvAudioManager",
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                return field == null ? null : field.GetValue(tv) as AudioManager;
            }
            catch (Exception)
            {
                return null;
            }
        }

        private static void MakeTvAudioDry(BaldiTV tv)
        {
            try
            {
                FieldInfo field = Compat.ResolveField(typeof(BaldiTV), "baldiTvAudioManager",
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                AudioManager audio = field == null ? null : field.GetValue(tv) as AudioManager;
                if (audio == null || audio.audioDevice == null)
                {
                    return;
                }
                audio.audioDevice.spatialBlend = 0f;
                audio.audioDevice.bypassEffects = true;
                audio.audioDevice.bypassListenerEffects = true;
                audio.audioDevice.bypassReverbZones = true;
            }
            catch (Exception)
            {
            }
        }

        private static void ShowBaldiTvAnnounce()
        {
            try
            {
                BaldiTV tv = GetBaldiTv();
                if (tv == null)
                {
                    return;
                }

                // Пустой SoundObject: ТВ выезжает/анонсирует как ивент, но без лишней речи.
                SoundObject dummy = null;
                try
                {
                    dummy = ScriptableObject.CreateInstance<SoundObject>();
                    dummy.subtitle = false;
                }
                catch (Exception)
                {
                }

                try
                {
                    tv.AnnounceEvent(dummy);
                    MakeTvAudioDry(tv);
                }
                catch (Exception)
                {
                    try
                    {
                        tv.Speak(dummy);
                        MakeTvAudioDry(tv);
                    }
                    catch (Exception)
                    {
                    }
                }
            }
            catch (Exception)
            {
            }
        }

        // ------------------------------------------------------------ null

        private static void SpawnNull()
        {
            DestroyNull();
            if (ec == null || player == null)
            {
                return;
            }

            nullObject = new GameObject("OpenCodeCheats_Null");
            nullObject.hideFlags = HideFlags.HideAndDontSave;

            // Null как нормальный спрайт из встроенной картинки.
            // Каждый кадр поворачиваем его к камере (биллборд).
            GameObject spriteGo = new GameObject("NullSprite");
            spriteGo.hideFlags = HideFlags.HideAndDontSave;
            spriteGo.transform.SetParent(nullObject.transform, false);
            spriteGo.transform.localPosition = Vector3.zero;
            // Побольше: спрайт ~7.5 юнитов в высоту.
            spriteGo.transform.localScale = new Vector3(1.5f, 1.5f, 1f);
            nullBody = spriteGo.AddComponent<SpriteRenderer>();
            nullBody.sprite = GetNullSprite();
            nullBody.sortingOrder = 100;
            nullBody.color = new Color(1f, 0.15f, 0.15f, 1f); // кроваво-красный Null

            // Свет вокруг Null, чтобы его было видно в радиусе ~10 метров.
            GameObject lightGo = new GameObject("NullLight");
            lightGo.hideFlags = HideFlags.HideAndDontSave;
            lightGo.transform.SetParent(nullObject.transform, false);
            lightGo.transform.localPosition = new Vector3(0f, 3.5f, 0f);
            Light lamp = lightGo.AddComponent<Light>();
            lamp.type = LightType.Point;
            lamp.range = 12f;
            lamp.intensity = 3.2f;
            lamp.color = new Color(1f, 0.85f, 0.6f);
            lamp.shadows = LightShadows.None;

            // Навигация по школе (как у NPC): не проходит сквозь стены.
            nullAgent = nullObject.AddComponent<NavMeshAgent>();
            nullAgent.radius = 0.5f;
            nullAgent.height = 2f;
            nullAgent.baseOffset = 0f;
            nullAgent.speed = NullBaseSpeed;
            nullAgent.acceleration = 30f;
            nullAgent.angularSpeed = 720f;
            nullAgent.stoppingDistance = 0.4f;
            nullAgent.autoBraking = false;
            nullAgent.areaMask = NavMesh.AllAreas;
            nullAgent.updatePosition = true;
            nullAgent.updateRotation = true;
            nullAgent.avoidancePriority = 1;

            Vector3 spawn = FindSpawnPosition();
            nullObject.transform.position = spawn;
            try
            {
                nullAgent.Warp(spawn);
            }
            catch (Exception)
            {
            }

            catchCooldown = 1.5f;
            chaseTime = 0f;
            nullBob = 0f;
            heardTimer = 0f;
            hasLastPlayerPos = false;
            lastFoundNotebooks = manager == null ? 0 : manager.FoundNotebooks;
            lastHeardPos = spawn;
            nullSearchPos = spawn;
            nullSearchTimer = 0f;
            nullChaseTimer = 0f;
            nullHasSearchPos = false;
            nullStuckTimer = 0f;
            nullLastCheckPos = spawn;
        }

        private static GameObject MakePart(Transform parent, PrimitiveType type, Vector3 localPos,
            Vector3 localScale, Color color, Quaternion rotation)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = "NullPart";
            go.hideFlags = HideFlags.HideAndDontSave;
            Collider col = go.GetComponent<Collider>();
            if (col != null)
            {
                UnityEngine.Object.Destroy(col);
            }
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
            go.transform.localRotation = rotation;
            Renderer r = go.GetComponent<Renderer>();
            if (r != null)
            {
                try
                {
                    // Пытаемся сделать материал самосветящимся, чтобы Null было видно в темноте.
                    Shader unlit = Shader.Find("Unlit/Color");
                    if (unlit != null)
                    {
                        Material m = new Material(unlit);
                        m.color = color;
                        r.material = m;
                    }
                    else
                    {
                        r.material.color = color;
                    }
                }
                catch (Exception)
                {
                }
            }
            return go;
        }

        private static Vector3 FindSpawnPosition()
        {
            Vector3 p = player.transform.position;
            float feetY = GetPlayerFeetY();
            Vector3 behind = p - player.transform.forward * 14f;
            Cell cell = ec.CellFromPosition(behind);
            if (cell == null || !IsGoodEventCell(cell))
            {
                cell = null;
                for (int attempt = 0; attempt < 40 && cell == null; attempt++)
                {
                    try
                    {
                        Cell cand = ec.RandomCell(false, false, true);
                        if (cand != null && IsGoodEventCell(cand))
                        {
                            cell = cand;
                        }
                    }
                    catch (Exception)
                    {
                    }
                }
            }
            if (cell != null)
            {
                Vector3 center = cell.CenterWorldPosition;
                center.y = feetY;
                return center;
            }
            // Никаких координат «за спиной» — это может быть улица.
            Vector3 fallback = p;
            fallback.y = feetY;
            return fallback;
        }

        // Null должен стоять на полу. player.transform.position - это центр капсулы,
        // поэтому берём нижнюю точку коллайдера, а не центр.
        private static float GetPlayerFeetY()
        {
            try
            {
                if (player != null)
                {
                    Collider col = player.GetComponentInChildren<Collider>();
                    if (col != null)
                    {
                        return col.bounds.min.y;
                    }
                }
            }
            catch (Exception)
            {
            }
            return player == null ? 0f : player.transform.position.y;
        }

        // Спрайт Null всегда развёрнут к камере, как обычный персонаж-биллборд.
        private static void UpdateNullVisual()
        {
            if (nullBody == null)
            {
                return;
            }
            try
            {
                Camera cam = GetCamera();
                if (cam != null)
                {
                    nullBody.transform.rotation = cam.transform.rotation;
                }
            }
            catch (Exception)
            {
            }
        }

        // Достижима ли точка от игрока по NavMesh (не за школой и не на
        // изолированном участке карты).
        private static bool IsPositionReachable(Vector3 pos)
        {
            try
            {
                if (player == null)
                {
                    return true;
                }
                NavMeshHit hit;
                if (!NavMesh.SamplePosition(pos, out hit, 8f, NavMesh.AllAreas))
                {
                    return false;
                }
                NavMeshPath path = new NavMeshPath();
                if (!NavMesh.CalculatePath(player.transform.position, hit.position,
                    NavMesh.AllAreas, path))
                {
                    return false;
                }
                return path.status == NavMeshPathStatus.PathComplete;
            }
            catch (Exception)
            {
                return true;
            }
        }

        // Клетка подходит для Null/тетрадей: внутри школы,
        // не быть off-limits/hideFromMap/excludeFromOpen и не быть комнатой Null/Buffer.
        private static bool IsGoodEventCell(Cell cell)
        {
            try
            {
                if (cell == null || cell.room == null)
                {
                    return false;
                }
                if (cell.offLimits || cell.hideFromMap || cell.excludeFromOpen)
                {
                    return false;
                }
                if (cell.room.category == RoomCategory.Null ||
                    cell.room.category == RoomCategory.Buffer)
                {
                    return false;
                }
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }

        // Видит ли Null игрока: стены и объекты блокируют обзор.
        private static bool CanSeePlayer()
        {
            try
            {
                if (nullObject == null || player == null)
                {
                    return false;
                }
                Vector3 from = nullObject.transform.position + Vector3.up * 3f;
                Vector3 to = player.transform.position;
                RaycastHit hit;
                if (Physics.Linecast(from, to, out hit))
                {
                    return hit.transform != null &&
                        (hit.transform == player.transform || hit.transform.IsChildOf(player.transform));
                }
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }

        // Проверяет, есть ли дверь на пути от Null к цели.
        // Возвращает true, если впереди дверь, к которой можно получить доступ.
        private static bool IsDoorInPath(Vector3 from, Vector3 to, out Vector3 doorPosition)
        {
            doorPosition = Vector3.zero;
            try
            {
                // Проверяем несколько точек на пути
                float distance = Vector3.Distance(from, to);
                int steps = Mathf.Max(1, Mathf.FloorToInt(distance / 3f));
                for (int i = 1; i <= steps; i++)
                {
                    float t = i / (float)steps;
                    Vector3 point = Vector3.Lerp(from, to, t);
                    // Строим луч немного выше пола, чтобы ловить докупания
                    RaycastHit hit;
                    if (Physics.SphereCast(point + Vector3.up * 1f, 0.8f, (to - from).normalized, out hit, Vector3.Distance(point, to)))
                    {
                        // ЕслиHits - не игрок и не Null himself, возможно это дверь или стена
                        if (hit.transform != null && hit.transform != nullObject.transform)
                        {
                            // Проверяем, является ли объект дверью (имя содержит Door)
                            if (hit.transform.name.Contains("Door") || hit.transform.name.Contains("door"))
                            {
                                doorPosition = hit.point;
                                return true;
                            }
                        }
                    }
                }
            }
            catch (Exception)
            {
            }
            return false;
        }

        // Null открывает двери на своём пути (как Baldi), чтобы не застревать.
        private static void OpenDoorsNearNull(float dt)
        {
            nullDoorTimer += dt;
            if (nullDoorTimer < 0.5f)
            {
                return;
            }
            nullDoorTimer = 0f;
            try
            {
                if (ec == null || nullObject == null || ec.standardDoors == null)
                {
                    return;
                }
                Vector3 p = nullObject.transform.position;
                int count = ec.standardDoors.Count;
                for (int i = 0; i < count; i++)
                {
                    Door d = ec.standardDoors[i];
                    if (d == null)
                    {
                        continue;
                    }
                    Vector3 dp = d.transform.position;
                    float dx = dp.x - p.x;
                    float dz = dp.z - p.z;
                    if (dx * dx + dz * dz <= 30f)
                    {
                        try
                        {
                            d.Unlock();
                            d.Open(true, false);
                        }
                        catch (Exception)
                        {
                        }
                    }
                }
            }
            catch (Exception)
            {
            }
        }

        private static void UpdateNull(float dt)
        {
            if (nullObject == null || player == null)
            {
                return;
            }

            UpdateNullVisual();

            // Открываем двери рядом с Null, чтобы он мог проходить сквозь них.
            OpenDoorsNearNull(dt);

            if (nullStunTime > 0f)
            {
                nullStunTime -= dt;
                if (nullStunTime <= 0f)
                {
                    nullObject.SetActive(true);
                    nullHp = NullMaxHp;
                    RelocateNull();
                }
                return;
            }

            if (inBattle)
            {
                UpdateBattle(dt);
                return;
            }

            if (catchCooldown > 0f)
            {
                catchCooldown -= dt;
            }

            Vector3 playerPos = player.transform.position;

            // Слух: Null бежит туда, где шумно (бег игрока, сбор тетрадей и т.п.).
            float moveSpeed = 0f;
            if (hasLastPlayerPos && dt > 0f)
            {
                moveSpeed = (playerPos - lastPlayerPos).magnitude / dt;
            }
            lastPlayerPos = playerPos;
            hasLastPlayerPos = true;

            bool noisy = moveSpeed > 3f;
            if (manager != null)
            {
                if (manager.FoundNotebooks != lastFoundNotebooks)
                {
                    noisy = true;
                    lastFoundNotebooks = manager.FoundNotebooks;
                }
            }
            if (noisy)
            {
                heardTimer = 3f;
                lastHeardPos = playerPos;
            }
            else if (heardTimer > 0f)
            {
                heardTimer -= dt;
            }

            // Видит игрока только вблизи и без стены между ними.
            bool sees = false;
            float distToPlayer = Vector3.Distance(nullObject.transform.position, playerPos);
            if (distToPlayer <= 25f && CanSeePlayer())
            {
                sees = true;
            }
            if (sees || heardTimer > 0f)
            {
                nullChaseTimer = 4f;
            }
            else if (nullChaseTimer > 0f)
            {
                nullChaseTimer -= dt;
            }

            bool chasing = nullChaseTimer > 0f;
            Vector3 target;
            if (chasing)
            {
                target = (sees || heardTimer <= 0f) ? playerPos : lastHeardPos;
            }
            else
            {
                // Поиск: рыщет по всей школе, а не стоит на месте.
                nullSearchTimer -= dt;
                if (!nullHasSearchPos || nullSearchTimer <= 0f ||
                    (nullObject.transform.position - nullSearchPos).sqrMagnitude < 4f)
                {
                    Cell c = null;
                    for (int attempt = 0; attempt < 30 && c == null; attempt++)
                    {
                        try
                        {
                            Cell cand = ec.RandomCell(false, false, true);
                            // Только клетки внутри школы, до которых реально можно дойти.
                            if (cand != null && IsGoodEventCell(cand))
                            {
                                c = cand;
                            }
                        }
                        catch (Exception)
                        {
                        }
                    }
                    if (c != null)
                    {
                        nullSearchPos = c.CenterWorldPosition;
                        nullSearchPos.y = GetPlayerFeetY();
                        nullHasSearchPos = true;
                    }
                    else if (!nullHasSearchPos)
                    {
                        nullSearchPos = playerPos;
                        nullSearchPos.y = GetPlayerFeetY();
                        nullHasSearchPos = true;
                    }
                    nullSearchTimer = 7f + Rand() * 6f;
                }

                // Если Null застрял (закрытая дверь, изолированный участок
                // NavMesh) — ведём его к игроку, как это делает Балди.
                Vector3 np = nullObject.transform.position;
                if ((np - nullLastCheckPos).sqrMagnitude < 0.04f)
                {
                    nullStuckTimer += dt;
                }
                else
                {
                    nullStuckTimer = 0f;
                    nullLastCheckPos = np;
                }
                if (nullStuckTimer > 3f)
                {
                    nullSearchPos = playerPos;
                    nullSearchPos.y = GetPlayerFeetY();
                    nullHasSearchPos = true;
                    nullSearchTimer = 5f;
                    nullStuckTimer = 0f;
                }

                target = nullHasSearchPos ? nullSearchPos : playerPos;
            }

            float speed = Mathf.Min(NullBaseSpeed + chaseTime * 0.12f, NullMaxSpeed);
            if (!chasing)
            {
                speed *= 0.75f;
            }
            if (heardTimer > 0f)
            {
                // Услышал шум: резкий рывок к источнику.
                speed = NullMaxSpeed * 1.5f;
            }

            bool navigated = false;
            if (nullAgent != null && nullAgent.enabled)
            {
                try
                {
                    if (nullAgent.isOnNavMesh)
                    {
                        nullAgent.speed = speed;
                        nullAgent.SetDestination(target);
                        navigated = true;
                    }
                    else
                    {
                        Vector3 here = nullObject.transform.position;
                        NavMeshHit hit;
                        if (NavMesh.SamplePosition(here, out hit, 30f, NavMesh.AllAreas))
                        {
                            nullAgent.Warp(hit.position);
                        }
                    }
                }
                catch (Exception)
                {
                }
            }

            if (!navigated)
            {
                // Запасной вариант, если NavMesh недоступен: прямое движение.
                Vector3 pos = nullObject.transform.position;
                Vector3 flatTarget = new Vector3(target.x, pos.y, target.z);
                pos = Vector3.MoveTowards(pos, flatTarget, speed * dt);
                pos.y = GetPlayerFeetY();
                nullObject.transform.position = pos;
            }

            Vector3 current = nullObject.transform.position;
            float dx = current.x - playerPos.x;
            float dz = current.z - playerPos.z;
            if (dx * dx + dz * dz <= NullCatchDistance * NullCatchDistance)
            {
                Catch();
            }
        }

        private static void Catch()
        {
            if (catchCooldown > 0f || inBattle || nullStunTime > 0f)
            {
                return;
            }

            catchCooldown = CatchCooldownTime;
            // Без боя: жёсткий скример с Null, он забирает 4 тетради
            // и отправляет игрока к лифту.
            StartScreamer(true);
            CheatUI.Notify("NULL поймал: -4 тетради, телепорт к лифту", CheatUI.Danger);
            TeleportPlayerToElevator();
            StealNotebooks(4);
            RelocateNull();
        }

        // ------------------------------------------------------------ battle

        private static void StartBattle()
        {
            inBattle = true;
            catchFlash = 0f;
            playerHp = PlayerMaxHp;
            nullHp = NullMaxHp;
            nullAttackTimer = 1.2f;
            playerAttackCooldown = 0f;
            playerShield = 0f;
            playerHitFlash = 0f;
            nullHitFlash = 0f;
            battleShake = 0f;
            nullEnraged = false;
            battleLog = "NULL атакует! SPACE / ЛКМ — удар, SHIFT — защита";
            battleLogTimer = 3f;
            try
            {
                if (nullAgent != null)
                {
                    nullAgent.isStopped = true;
                }
            }
            catch (Exception)
            {
            }
            CheatUI.Notify("БОЙ С NULL!", CheatUI.Danger);
        }

        private static void UpdateBattle(float dt)
        {
            if (!inBattle)
            {
                return;
            }

            if (battleLogTimer > 0f)
            {
                battleLogTimer -= dt;
            }
            if (playerShield > 0f)
            {
                playerShield -= dt;
            }
            if (playerAttackCooldown > 0f)
            {
                playerAttackCooldown -= dt;
            }
            if (playerHitFlash > 0f)
            {
                playerHitFlash -= dt;
            }
            if (nullHitFlash > 0f)
            {
                nullHitFlash -= dt;
            }
            if (battleShake > 0f)
            {
                battleShake -= dt;
            }

            if ((Input.GetKeyDown(KeyCode.Space) || Input.GetMouseButtonDown(0)) && playerAttackCooldown <= 0f)
            {
                PlayerAttack();
            }
            if (Input.GetKeyDown(KeyCode.LeftShift) || Input.GetKeyDown(KeyCode.RightShift))
            {
                playerShield = 1.2f;
                battleLog = "Защита: следующий удар слабее";
                battleLogTimer = 1.2f;
            }

            if (!inBattle)
            {
                return;
            }

            // Во второй половине боя Null впадает в ярость.
            if (!nullEnraged && nullHp <= NullMaxHp * 0.35f)
            {
                nullEnraged = true;
                battleShake = 0.5f;
                battleLog = "NULL В ЯРОСТИ!";
                battleLogTimer = 2f;
                CheatUI.Notify("NULL в ярости!", CheatUI.Danger);
            }

            nullAttackTimer -= dt;
            if (nullAttackTimer <= 0f)
            {
                NullAttack();
                nullAttackTimer = nullEnraged
                    ? 0.55f + Rand() * 0.35f
                    : 0.9f + Rand() * 0.6f;
            }
        }

        private static void PlayerAttack()
        {
            if (playerAttackCooldown > 0f)
            {
                return;
            }
            playerAttackCooldown = 0.5f;
            int dmg = 4 + (int)(Rand() * 5f);
            bool crit = Rand() < 0.12f;
            if (crit)
            {
                dmg = (int)(dmg * 1.8f);
            }
            nullHp -= dmg;
            nullHitFlash = 0.18f;
            battleShake = 0.25f;
            PlaySlap();
            battleLog = crit ? ("КРИТ! " + dmg + " урона") : ("Удар: " + dmg + " урона");
            battleLogTimer = 1.2f;
            if (nullHp <= 0)
            {
                WinBattle();
            }
        }

        private static void NullAttack()
        {
            int dmg = 12 + (int)(Rand() * 8f);
            if (nullEnraged)
            {
                dmg += 4;
            }
            bool blocked = playerShield > 0f;
            if (blocked)
            {
                dmg = Mathf.Max(3, (int)(dmg * 0.25f));
                playerShield = 0f;
            }
            playerHp -= dmg;
            playerHitFlash = 0.3f;
            battleShake = 0.45f;
            PlaySlap();
            battleLog = blocked ? ("NULL бьёт (блок): " + dmg) : ("NULL бьёт: " + dmg + " урона");
            battleLogTimer = 1.2f;
            if (playerHp <= 0)
            {
                LoseBattle();
            }
        }

        private static void WinBattle()
        {
            inBattle = false;
            nullStunTime = 15f;
            playerHp = PlayerMaxHp;
            battleLog = "NULL повержен! Он исчез на 15 секунд";
            battleLogTimer = 2.5f;
            if (nullObject != null)
            {
                nullObject.SetActive(false);
            }
            CheatUI.Notify("NULL повержен!", CheatUI.Success);
        }

        private static void LoseBattle()
        {
            inBattle = false;
            playerHp = PlayerMaxHp;
            nullHp = NullMaxHp;
            // Максимально жёсткий скример именно при поражении.
            StartScreamer(true);
            CheatUI.Notify("NULL победил: телепорт к лифту", CheatUI.Danger);
            TeleportPlayerToElevator();
            // Null забирает 4 тетради.
            StealNotebooks(4);
            RelocateNull();
        }

        private static void RelocateNull()
        {
            if (nullObject == null || player == null || ec == null)
            {
                return;
            }
            Vector3 p = player.transform.position;
            Vector3 away = p - player.transform.forward * 18f;
            Cell nullCell = ec.CellFromPosition(away);
            if (nullCell == null || !IsGoodEventCell(nullCell))
            {
                nullCell = null;
                for (int attempt = 0; attempt < 40 && nullCell == null; attempt++)
                {
                    try
                    {
                        Cell cand = ec.RandomCell(false, false, true);
                        if (cand != null && IsGoodEventCell(cand))
                        {
                            nullCell = cand;
                        }
                    }
                    catch (Exception)
                    {
                    }
                }
            }
            Vector3 nullPos = nullCell != null ? nullCell.CenterWorldPosition : p;
            nullPos.y = GetPlayerFeetY();
            nullObject.transform.position = nullPos;
            // После переноса Null снова начинает поиск с чистого листа.
            nullSearchPos = nullPos;
            nullHasSearchPos = false;
            nullSearchTimer = 0f;
            nullChaseTimer = 0f;
            nullStuckTimer = 0f;
            nullLastCheckPos = nullPos;
            heardTimer = 0f;
            if (nullAgent != null)
            {
                try
                {
                    nullAgent.Warp(nullPos);
                    nullAgent.isStopped = false;
                }
                catch (Exception)
                {
                }
            }
        }

        private static void TeleportPlayerToElevator()
        {
            try
            {
                if (ec == null || player == null)
                {
                    return;
                }
                List<Elevator> elevators = ec.Elevators;
                if (elevators == null || elevators.Count == 0)
                {
                    return;
                }

                Vector3 pp = player.transform.position;
                Elevator best = null;
                float bestDist = float.MaxValue;
                for (int i = 0; i < elevators.Count; i++)
                {
                    Elevator e = elevators[i];
                    if (e == null)
                    {
                        continue;
                    }
                    float d = (e.transform.position - pp).sqrMagnitude;
                    if (d < bestDist)
                    {
                        bestDist = d;
                        best = e;
                    }
                }
                if (best == null)
                {
                    return;
                }

                Cell cell = ec.CellFromPosition(best.transform.position);
                Vector3 dest = cell != null ? cell.CenterWorldPosition : best.transform.position;
                player.Teleport(dest);
                CheatUI.Notify("NULL: телепорт к лифту", CheatUI.Warning);
            }
            catch (Exception)
            {
            }
        }

        // ------------------------------------------------------------ screamers

        private static void StartScreamer(bool scary = false)
        {
            if (screamers == null)
            {
                screamers = BuildScreamers();
            }
            if (screamers.Length == 0)
            {
                catchFlash = CatchFlashTime;
                return;
            }

            int idx = -1;
            if (scary)
            {
                // Сначала ищем скример с самим Нуллом, потом с лицом.
                for (int i = 0; i < screamers.Length; i++)
                {
                    if (screamers[i].Pattern == PatNullFace)
                    {
                        idx = i;
                        break;
                    }
                }
                if (idx < 0)
                {
                    for (int i = 0; i < screamers.Length; i++)
                    {
                        if (screamers[i].Pattern == PatFace)
                        {
                            idx = i;
                            break;
                        }
                    }
                }
            }
            if (idx < 0)
            {
                idx = UnityEngine.Random.Range(0, screamers.Length);
                if (screamers.Length > 1 && idx == lastScreamerIndex)
                {
                    idx = (idx + 1) % screamers.Length;
                }
            }
            lastScreamerIndex = idx;
            screamerIndex = idx;
            screamerDuration = screamers[idx].Duration;
            catchFlash = screamerDuration;
            PlayScream(scary);
        }

        private static void AddScreamer(List<Screamer> list, string name, Color a, Color b,
            int pattern, float duration, float shake, string text)
        {
            Screamer s = new Screamer();
            s.Name = name;
            s.ColorA = a;
            s.ColorB = b;
            s.Pattern = pattern;
            s.Duration = duration;
            s.Shake = shake;
            s.Text = text;
            list.Add(s);
        }

        private static Screamer[] BuildScreamers()
        {
            List<Screamer> l = new List<Screamer>();

            // 1-4: простые вспышки
            AddScreamer(l, "Вспышка", new Color(0.85f, 0f, 0f), new Color(0.3f, 0f, 0f), PatSolid, 0.35f, 0f, null);
            AddScreamer(l, "Кровь", new Color(0.5f, 0f, 0f), new Color(0.12f, 0f, 0f), PatVignette, 0.6f, 0f, null);
            AddScreamer(l, "Помехи", new Color(0.9f, 0.9f, 0.9f), new Color(0f, 0f, 0f), PatNoise, 0.5f, 6f, null);
            AddScreamer(l, "NULL", new Color(0f, 0f, 0f), new Color(0.95f, 0.95f, 0.95f), PatText, 0.9f, 0f, "NULL");

            // 5-8: агрессивные
            AddScreamer(l, "Стробоскоп", new Color(1f, 0f, 0f), new Color(1f, 1f, 1f), PatStrobe, 0.7f, 4f, null);
            AddScreamer(l, "Глитч", new Color(0.05f, 0.2f, 0.05f), new Color(0.2f, 1f, 0.2f), PatGlitch, 0.55f, 10f, "0xNULL");
            AddScreamer(l, "Кровь сверху", new Color(0.4f, 0f, 0f), new Color(0.85f, 0f, 0f), PatDrips, 0.8f, 2f, null);
            AddScreamer(l, "Глаза", new Color(0f, 0f, 0f), new Color(0.95f, 0.95f, 0.9f), PatEyes, 1f, 3f, null);

            // 9-12: специфические
            AddScreamer(l, "404", new Color(0f, 0f, 0f), new Color(0.2f, 1f, 0.3f), PatText, 0.8f, 0f, "404");
            AddScreamer(l, "Скан-линии", new Color(0.7f, 0f, 0f), new Color(1f, 0.1f, 0.1f), PatScanlines, 0.55f, 5f, null);
            AddScreamer(l, "Пульс", new Color(0.6f, 0f, 0f), new Color(0.2f, 0f, 0f), PatPulse, 1.1f, 0f, null);
            AddScreamer(l, "Градиент", new Color(0.45f, 0f, 0.05f), new Color(0f, 0f, 0f), PatGradient, 0.9f, 0f, null);

            // 13-16: жуткие
            AddScreamer(l, "Тишина", new Color(0f, 0f, 0f), new Color(0.9f, 0.05f, 0.05f), PatDot, 1.3f, 0f, null);
            AddScreamer(l, "Мы нашли тебя", new Color(0.05f, 0f, 0f), new Color(0.95f, 0.15f, 0.1f), PatText, 1f, 2f, "МЫ НАШЛИ ТЕБЯ");
            AddScreamer(l, "Ошибка", new Color(0f, 0f, 0f), new Color(0.9f, 0.9f, 0.1f), PatText, 0.85f, 3f, "ОШИБКА 0xNULL");
            AddScreamer(l, "Стена глаз", new Color(0.02f, 0f, 0f), new Color(1f, 1f, 0.95f), PatEyes, 1.2f, 6f, null);

            // 17-20: крайние
            AddScreamer(l, "Белая тьма", new Color(1f, 1f, 1f), new Color(0f, 0f, 0f), PatFlashBlack, 0.6f, 8f, "NULL");
            AddScreamer(l, "Безумие", new Color(0.5f, 0f, 0.5f), new Color(1f, 0.2f, 1f), PatGlitch, 0.9f, 14f, "NULL NULL NULL");
            AddScreamer(l, "Хаос", new Color(0.8f, 0.3f, 0f), new Color(0f, 0.8f, 0.8f), PatStrobe, 1f, 18f, null);
            AddScreamer(l, "Финал", new Color(1f, 0f, 0f), new Color(0f, 0f, 0f), PatFlashBlack, 1.1f, 10f, "Я НАШЁЛ ВАС");
            // Самый жёсткий: огромное лицо, тряска 20.
            AddScreamer(l, "ЛИЦО", new Color(0.02f, 0f, 0f), new Color(0.93f, 0.9f, 0.86f), PatFace, 1.35f, 20f, null);
            // Собственно Null крупным планом.
            AddScreamer(l, "NULL БЛИЗКО", new Color(0.02f, 0f, 0f), new Color(0.9f, 0.1f, 0.1f), PatNullFace, 1.5f, 22f, null);

            return l.ToArray();
        }

        private static void PlayScream(bool intense = false)
        {
            try
            {
                if (screamClip == null)
                {
                    screamClip = BuildScreamClip();
                }
                if (screamClip == null)
                {
                    return;
                }
                GameObject go = new GameObject("OpenCodeCheats_Scream");
                go.hideFlags = HideFlags.HideAndDontSave;
                AudioSource src = go.AddComponent<AudioSource>();
                src.clip = screamClip;
                src.playOnAwake = false;
                src.loop = false;
                src.spatialBlend = 0f;
                src.volume = intense ? 1f : 0.85f;
                src.pitch = intense ? 0.62f : (0.9f + Rand() * 0.4f);
                src.priority = 0;
                src.bypassEffects = true;
                src.bypassListenerEffects = true;
                src.bypassReverbZones = true;
                src.ignoreListenerPause = true;
                src.Play();
                UnityEngine.Object.Destroy(go, screamClip.length + 0.5f);
            }
            catch (Exception)
            {
            }
        }

        private static AudioClip BuildScreamClip()
        {
            try
            {
                const int sr = 22050;
                int len = (int)(sr * 1.1f);
                float[] data = new float[len];
                float phase = 0f;
                for (int i = 0; i < len; i++)
                {
                    float p = i / (float)len;
                    float env = Mathf.Pow(1f - p, 1.5f);
                    float freq = Mathf.Lerp(880f, 90f, p);
                    phase += 2f * Mathf.PI * freq / sr;
                    float tone = Mathf.Sin(phase) * 0.5f + Mathf.Sin(phase * 2.02f) * 0.3f;
                    float noise = (Rand() * 2f - 1f) * 0.5f;
                    data[i] = (tone * 0.6f + noise * 0.4f) * env * 0.8f;
                }
                AudioClip clip = AudioClip.Create("OpenCodeCheats_Scream", len, 1, sr, false);
                clip.SetData(data, 0);
                return clip;
            }
            catch (Exception)
            {
                return null;
            }
        }

        private static void PlaySlap()
        {
            try
            {
                if (slapClip == null)
                {
                    slapClip = BuildSlapClip();
                }
                if (slapClip == null)
                {
                    return;
                }
                GameObject go = new GameObject("OpenCodeCheats_Slap");
                go.hideFlags = HideFlags.HideAndDontSave;
                AudioSource src = go.AddComponent<AudioSource>();
                src.clip = slapClip;
                src.playOnAwake = false;
                src.loop = false;
                src.spatialBlend = 0f;
                src.volume = 1f;
                src.pitch = 0.95f + Rand() * 0.2f;
                src.priority = 0;
                src.bypassEffects = true;
                src.bypassListenerEffects = true;
                src.bypassReverbZones = true;
                src.ignoreListenerPause = true;
                src.Play();
                UnityEngine.Object.Destroy(go, slapClip.length + 0.3f);
            }
            catch (Exception)
            {
            }
        }

        private static AudioClip BuildSlapClip()
        {
            try
            {
                const int sr = 22050;
                int len = (int)(sr * 0.16f);
                float[] data = new float[len];
                for (int i = 0; i < len; i++)
                {
                    float p = i / (float)len;
                    float env = Mathf.Pow(1f - p, 5f);
                    float noise = Rand() * 2f - 1f;
                    float thump = Mathf.Sin(2f * Mathf.PI * 110f * i / sr);
                    data[i] = (noise * 0.65f + thump * 0.55f) * env;
                }
                AudioClip clip = AudioClip.Create("OpenCodeCheats_Slap", len, 1, sr, false);
                clip.SetData(data, 0);
                return clip;
            }
            catch (Exception)
            {
                return null;
            }
        }

        private static Camera GetCamera()
        {
            CoreGameManager core = CheatState.Core;
            if (core == null || player == null)
            {
                return null;
            }
            GameCamera gameCamera = core.GetCamera(player.playerNumber);
            return gameCamera == null ? null : gameCamera.camCom;
        }

        private static void DestroyNull()
        {
            if (nullObject != null)
            {
                UnityEngine.Object.Destroy(nullObject);
                nullObject = null;
            }
            nullAgent = null;
            nullBody = null;
        }

        private static Sprite GetHaloSprite()
        {
            if (haloSprite != null)
            {
                return haloSprite;
            }
            const int size = 128;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            Color32[] px = new Color32[size * size];
            float cx = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - cx) / cx;
                    float dy = (y - cx) / cx;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01(1f - d);
                    a = a * a;
                    px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                }
            }
            tex.SetPixels32(px);
            tex.Apply();
            haloSprite = Sprite.Create(tex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), size);
            return haloSprite;
        }

        private static Sprite GetNullSprite()
        {
            if (nullSprite != null)
            {
                return nullSprite;
            }
            nullSprite = BuildNullSprite();
            return nullSprite;
        }

        private static Sprite BuildNullSprite()
        {
            // Точный вид Null из приложенной картинки: PNG встроен в DLL,
            // фон уже прозрачный, вокруг спрайта нарисовано свечение.
            try
            {
                Assembly asm = Assembly.GetExecutingAssembly();
                Stream stream = asm.GetManifestResourceStream(NullSpriteResource);
                if (stream == null)
                {
                    return BuildNullFallbackSprite();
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
                if (data.Length == 0)
                {
                    return BuildNullFallbackSprite();
                }

                Texture2D texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                if (!texture.LoadImage(data))
                {
                    return BuildNullFallbackSprite();
                }
                texture.filterMode = FilterMode.Bilinear;
                texture.wrapMode = TextureWrapMode.Clamp;
                nullSpriteTexture = texture;
                // Высота Null ~5 юнитов (потом ещё увеличивается в SpawnNull).
                float ppu = Mathf.Max(1f, texture.height / 5f);
                return Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height),
                    new Vector2(0.5f, 0f), ppu);
            }
            catch (Exception)
            {
                return BuildNullFallbackSprite();
            }
        }

        private static Sprite BuildNullFallbackSprite()
        {
            const int width = 32;
            const int height = 64;
            Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            texture.filterMode = FilterMode.Point;
            texture.wrapMode = TextureWrapMode.Clamp;
            Color32[] pixels = new Color32[width * height];
            Color32 clear = new Color32(0, 0, 0, 0);
            Color32 glow = new Color32(255, 245, 180, 255);
            Color32 body = new Color32(165, 42, 42, 255);
            for (int i = 0; i < pixels.Length; i++)
            {
                pixels[i] = clear;
            }
            FillRect(pixels, width, height, 10, 10, 12, 40, body);
            FillRect(pixels, width, height, 12, 50, 8, 12, glow);
            FillRect(pixels, width, height, 0, 0, width, 1, glow);
            FillRect(pixels, width, height, 0, height - 1, width, 1, glow);
            FillRect(pixels, width, height, 0, 0, 1, height, glow);
            FillRect(pixels, width, height, width - 1, 0, 1, height, glow);
            texture.SetPixels32(pixels);
            texture.Apply();
            return Sprite.Create(texture, new Rect(0f, 0f, width, height), new Vector2(0.5f, 0f), 20f);
        }

        private static bool InEllipse(int x, int y, int cx, int cy, int rx, int ry)
        {
            float dx = (x - cx) / (float)rx;
            float dy = (y - cy) / (float)ry;
            return dx * dx + dy * dy <= 1f;
        }

        private static void SetPixelSafe(Color32[] pixels, int width, int height, int x, int y, Color32 color)
        {
            if (x < 0 || x >= width || y < 0 || y >= height)
            {
                return;
            }
            pixels[y * width + x] = color;
        }

        private static void FillRect(Color32[] pixels, int width, int height, int x, int y, int w, int h, Color32 color)
        {
            int x0 = Mathf.Max(0, x);
            int y0 = Mathf.Max(0, y);
            int x1 = Mathf.Min(width, x + w);
            int y1 = Mathf.Min(height, y + h);
            for (int yy = y0; yy < y1; yy++)
            {
                int row = yy * width;
                for (int xx = x0; xx < x1; xx++)
                {
                    pixels[row + xx] = color;
                }
            }
        }

        private static void FillEllipse(Color32[] pixels, int width, int height,
            int cx, int cy, int rx, int ry, Color32 color)
        {
            for (int y = cy - ry; y <= cy + ry; y++)
            {
                if (y < 0 || y >= height)
                {
                    continue;
                }
                for (int x = cx - rx; x <= cx + rx; x++)
                {
                    if (x < 0 || x >= width)
                    {
                        continue;
                    }
                    if (InEllipse(x, y, cx, cy, rx, ry))
                    {
                        pixels[y * width + x] = color;
                    }
                }
            }
        }

        // ------------------------------------------------------------ reflection

        private static FieldInfo ManagerField(string name)
        {
            return Compat.ResolveField(typeof(BaseGameManager), name,
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        }

        private static int GetManagerInt(string name, int fallback)
        {
            FieldInfo field = ManagerField(name);
            if (field == null || manager == null)
            {
                return fallback;
            }
            object value = field.GetValue(manager);
            return value is int ? (int)value : fallback;
        }

        private static bool GetManagerBool(string name, bool fallback)
        {
            FieldInfo field = ManagerField(name);
            if (field == null || manager == null)
            {
                return fallback;
            }
            object value = field.GetValue(manager);
            return value is bool ? (bool)value : fallback;
        }

        private static float GetManagerFloat(string name, float fallback)
        {
            FieldInfo field = ManagerField(name);
            if (field == null || manager == null)
            {
                return fallback;
            }
            object value = field.GetValue(manager);
            return value is float ? (float)value : fallback;
        }

        private static void SetManagerInt(string name, int value)
        {
            FieldInfo field = ManagerField(name);
            if (field != null && manager != null)
            {
                field.SetValue(manager, value);
            }
        }

        private static void SetManagerBool(string name, bool value)
        {
            FieldInfo field = ManagerField(name);
            if (field != null && manager != null)
            {
                field.SetValue(manager, value);
            }
        }

        private static void SetManagerFloat(string name, float value)
        {
            FieldInfo field = ManagerField(name);
            if (field != null && manager != null)
            {
                field.SetValue(manager, value);
            }
        }

        private static void SetNotebookCollected(Notebook notebook, bool value)
        {
            PropertyInfo property = Compat.ResolveProperty(typeof(Notebook), "collected",
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (property == null)
            {
                return;
            }
            MethodInfo setter = property.GetSetMethod(true);
            if (setter != null)
            {
                setter.Invoke(notebook, new object[] { value });
            }
        }

        private static float GetBaldiAnger()
        {
            if (baldi == null)
            {
                return 0.1f;
            }
            FieldInfo field = Compat.ResolveField(typeof(Baldi), "anger",
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (field == null)
            {
                return 0.1f;
            }
            object value = field.GetValue(baldi);
            return value is float ? (float)value : 0.1f;
        }

        private static void SetBaldiAnger(float value)
        {
            if (baldi == null)
            {
                return;
            }
            FieldInfo field = Compat.ResolveField(typeof(Baldi), "anger",
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (field != null)
            {
                field.SetValue(baldi, value);
            }
        }
    }

    // Ручная анимация рта Балди на экране ТВ.
    // Работает в LateUpdate, т.е. ПОСЛЕ Animator, поэтому гарантированно
    // перекрывает спрайт, даже если аниматор ТВ не находит своё состояние.
    internal sealed class CheatMouthDriver : MonoBehaviour
    {
        // Клип BaldiTVSpeak: 12 кадров по 1/60 c, полный цикл 0.2 c.
        private const float FrameTime = 1f / 60f;
        private const float ClipLength = 0.2f;

        private Image image;
        private Sprite[] frames;
        private Sprite original;
        private Animator nativeAnimator;
        private float[] envelope;
        private int index;
        private float time;
        private bool running;

        public void Bind(Image img, Sprite[] fr, Sprite originalSprite, Animator native, float[] env)
        {
            image = img;
            frames = fr;
            original = originalSprite;
            nativeAnimator = native;
            envelope = env;
            index = -1;
            time = 0f;
            running = img != null && fr != null && fr.Length > 0;
            if (running)
            {
                image.sprite = frames[0];
                index = 0;
                enabled = true;
            }
        }

        public void Stop()
        {
            running = false;
            try
            {
                if (image != null && original != null)
                {
                    image.sprite = original;
                }
            }
            catch (Exception)
            {
            }
            // Возвращаем родному Animator управление спрайтом.
            try
            {
                if (nativeAnimator != null)
                {
                    nativeAnimator.enabled = true;
                }
            }
            catch (Exception)
            {
            }
            nativeAnimator = null;
            enabled = false;
        }

        private void LateUpdate()
        {
            if (!running || image == null || frames == null || frames.Length == 0)
            {
                return;
            }
            // Игра может выключать изображение при сбросе экрана ТВ,
            // пока мы говорим оно должно быть видно.
            if (!image.enabled)
            {
                image.enabled = true;
            }
            time += Time.deltaTime;
            int i;
            int step = (int)(time / FrameTime);
            if (envelope != null && step >= 0 && step < envelope.Length)
            {
                // Кадры идут от закрытого рта к открытому: громкость → кадр.
                i = (int)(envelope[step] * (frames.Length - 1) + 0.5f);
            }
            else
            {
                // Резерв без конверта: обычный цикл клипа.
                i = (int)((time % ClipLength) / FrameTime);
            }
            if (i < 0)
            {
                i = 0;
            }
            else if (i >= frames.Length)
            {
                i = frames.Length - 1;
            }
            if (i != index)
            {
                index = i;
                Sprite s = frames[index];
                if (s != null)
                {
                    image.sprite = s;
                }
            }
        }
    }

    // Собственная тетрадь Null Style: всегда видима и кликабельна,
    // не зависит от активностей (машина, шарики) и их состояния.
    internal sealed class CheatNotebookPickup : MonoBehaviour, IClickable<int>
    {
        public SoundObject audPickup;
        public AudioManager audMan;
        public SpriteRenderer visual;
        public Sprite fallbackSprite;
        public GameObject root;
        public Material ownedMaterial;
        public Action<CheatNotebookPickup> onClick;
        private bool taken;

        public void Clicked(int player)
        {
            if (taken)
            {
                return;
            }
            taken = true;
            try
            {
                if (audPickup != null && audMan != null)
                {
                    audMan.PlaySingle(audPickup);
                }
            }
            catch (Exception)
            {
            }
            if (onClick != null)
            {
                onClick(this);
            }
            else
            {
                CheatNullStyle.CollectNotebookForEvent(this);
            }
            // Не уничтожаем: Null может забрать тетрадь обратно.
            GameObject target = root != null ? root : gameObject;
            if (target != null)
            {
                target.SetActive(false);
            }
        }

        public void Reactivate(Vector3 position)
        {
            taken = false;
            GameObject target = root != null ? root : gameObject;
            if (target == null)
            {
                return;
            }
            target.transform.position = position;
            target.SetActive(true);
            if (visual != null)
            {
                visual.enabled = true;
                Color c = visual.color;
                c.a = 1f;
                visual.color = c;
            }
        }

        public void ClickableSighted(int player)
        {
        }

        public void ClickableInSight(int player)
        {
        }

        public void ClickableUnsighted(int player)
        {
        }

        public bool ClickableHidden()
        {
            return false;
        }

        public bool ClickableRequiresNormalHeight()
        {
            return true;
        }

        private void LateUpdate()
        {
            if (visual == null)
            {
                return;
            }
            if (!visual.enabled)
            {
                visual.enabled = true;
            }
            if (visual.sprite == null && fallbackSprite != null)
            {
                visual.sprite = fallbackSprite;
            }
            Color c = visual.color;
            if (c.a < 1f)
            {
                c.a = 1f;
                visual.color = c;
            }
        }

        private void OnDestroy()
        {
            if (ownedMaterial != null)
            {
                try
                {
                    UnityEngine.Object.Destroy(ownedMaterial);
                }
                catch (Exception)
                {
                }
                ownedMaterial = null;
            }
        }
    }
}
