using System;
using System.Reflection;
using UnityEngine;

namespace OpenCodeCheats
{
    // «Охота» — финальное событие «Школьного радио»: когда собраны все 8 записей,
    // школа объявляет экстренное предупреждение, после чего Балди начинает
    // преследовать игрока, а защиты чита (бессмертие, бесконечные жизни,
    // невидимость, noclip, заморозка NPC, заморозка игрока, бесконечная
    // выносливость и ускорение) перестают действовать.
    public static class CheatHunt
    {
        public const string PrefKey = "oc_lore_hunt";

        public const int PhaseIdle = 0;
        public const int PhaseWarning = 1;
        public const int PhaseActive = 2;
        public const int PhaseCaught = 3;

        private const float WarningTime = 5.0f;
        private const float CaughtTime = 3.8f;
        private const float RetargetInterval = 0.2f;
        private const float AngerInterval = 0.35f;
        private const float HuntSpeedFactor = 1.18f;
        private const float CatchDistance = 1.35f;

        private static int phase = PhaseIdle;
        private static float phaseTime;
        private static float retargetTimer;
        private static float angerTimer;
        private static float oobTimer;
        private static EnvironmentController levelEc;
        private static Baldi trackedBaldi;

        // Событие одноразовое: после начала погони флаг сохраняется в PlayerPrefs.
        private static bool fired;

        // Жизни держатся на нуле до конца сцены после поимки, чтобы игра
        // гарантированно вернула игрока в меню, а не перезапустила этаж.
        private static bool lockLives;
        private static EnvironmentController caughtEc;
        private static FieldInfo extraLivesField;

        // Состояние защит до начала погони: возвращаем, если событие прервали
        // выключением радио или стиранием архива.
        private static bool togglesSaved;
        private static bool savedGod;
        private static bool savedStamina;
        private static bool savedLives;
        private static bool savedInvisible;
        private static bool savedNoclip;
        private static bool savedNoclipInvisible;
        private static bool savedFreezeNpcs;
        private static bool savedFreezePlayer;

        // Аудио: синтезируется в памяти, внешние файлы не нужны.
        private static AudioSource sfxSource;
        private static AudioSource heartSource;
        private static AudioClip warningClip;
        private static AudioClip heartClip;
        private static bool menuAudioPaused;

        private static GUIStyle headerStyle;
        private static GUIStyle bodyStyle;
        private static GUIStyle subStyle;
        private static GUIStyle bigStyle;
        private static GUIStyle miniStyle;
        private static GUIStyle miniCenterStyle;
        private static Font styleFont;

        // ------------------------------------------------------------------ state

        public static int Phase
        {
            get { return phase; }
        }

        public static bool Fired
        {
            get { return fired; }
        }

        public static bool Active
        {
            get { return phase == PhaseActive; }
        }

        // Пока идёт погоня (и пока игра обрабатывает поимку), защиты чита
        // не применяются.
        public static bool NoProtection
        {
            get { return phase == PhaseActive || phase == PhaseCaught || lockLives; }
        }

        // Краткий статус для отладки и автотестов.
        public static string DebugStatus()
        {
            string dist = "?";
            try
            {
                Baldi baldi = trackedBaldi != null ? trackedBaldi : FindBaldi(CheatState.Ec);
                PlayerManager pm = CheatState.Player;
                if (baldi != null && pm != null)
                {
                    Vector3 d = baldi.transform.position - pm.transform.position;
                    dist = Mathf.Sqrt(d.x * d.x + d.z * d.z).ToString("0.0");
                }
            }
            catch (Exception)
            {
            }
            string state = "none";
            try
            {
                Baldi b = trackedBaldi != null ? trackedBaldi : FindBaldi(CheatState.Ec);
                if (b != null && b.behaviorStateMachine != null && b.behaviorStateMachine.CurrentState != null)
                {
                    state = b.behaviorStateMachine.CurrentState.GetType().Name;
                }
            }
            catch (Exception)
            {
            }
            return "phase=" + phase + ";fired=" + (fired ? "1" : "0") + ";lock=" + (lockLives ? "1" : "0") +
                ";lore=" + CheatLore.UnlockedCount() + "/" + CheatLore.Count + ";dist=" + dist + ";bstate=" + state;
        }

        public static string StatusText()
        {
            if (fired)
            {
                return CheatLoc.T("Ты уже слышал его шаги");
            }
            if (CheatLore.UnlockedCount() >= CheatLore.Count)
            {
                return CheatLoc.T("8 / 8 · он уже рядом");
            }
            return CheatLoc.T("Собери все 8 записей");
        }

        public static void Init()
        {
            ResetRuntime();
            lockLives = false;
            caughtEc = null;
            togglesSaved = false;
            menuAudioPaused = false;
            fired = false;
            try
            {
                fired = PlayerPrefs.GetInt(PrefKey, 0) == 1;
            }
            catch (Exception)
            {
            }
        }

        // Полный сброс события (вызывается при стирании архива радиоузла и в тестах).
        public static void ResetEvent()
        {
            StopAudio();
            togglesSaved = false;
            ResetRuntime();
            lockLives = false;
            caughtEc = null;
            menuAudioPaused = false;
            PersistFired(false);
        }

        // Радио выключили переключателем: незавершённая охота отменяется
        // и не помечается состоявшейся.
        public static void OnLoreDisabled()
        {
            if (phase == PhaseWarning || phase == PhaseActive)
            {
                AbortAndUnfire();
            }
        }

        private static void PersistFired(bool value)
        {
            fired = value;
            try
            {
                if (value)
                {
                    PlayerPrefs.SetInt(PrefKey, 1);
                }
                else
                {
                    PlayerPrefs.DeleteKey(PrefKey);
                }
                PlayerPrefs.Save();
            }
            catch (Exception)
            {
            }
        }

        private static void ResetRuntime()
        {
            phase = PhaseIdle;
            phaseTime = 0f;
            retargetTimer = 0f;
            angerTimer = 0f;
            oobTimer = 0f;
            levelEc = null;
            trackedBaldi = null;
        }

        // Радио выключили во время предупреждения или погони: событие отменяется
        // и не считается состоявшимся — при включении радио оно начнётся снова.
        private static void AbortAndUnfire()
        {
            StopAudio();
            RestoreToggles();
            ResetRuntime();
            PersistFired(false);
        }

        // Событие уже началось (или игрок пойман): рантайм-фазу сбрасываем,
        // отметку о событии оставляем.
        private static void FinishRuntime()
        {
            StopAudio();
            togglesSaved = false;
            ResetRuntime();
        }

        private static void DisableProtectionToggles()
        {
            savedGod = CheatState.GodMode;
            savedStamina = CheatState.InfiniteStamina;
            savedLives = CheatState.InfiniteLives;
            savedInvisible = CheatState.Invisible;
            savedNoclip = CheatState.Noclip;
            savedNoclipInvisible = CheatState.NoclipInvisible;
            savedFreezeNpcs = CheatState.FreezeNpcs;
            savedFreezePlayer = CheatState.FreezePlayer;
            togglesSaved = true;

            CheatState.GodMode = false;
            CheatState.InfiniteStamina = false;
            CheatState.InfiniteLives = false;
            CheatState.Invisible = false;
            CheatState.Noclip = false;
            CheatState.NoclipInvisible = false;
            CheatState.FreezeNpcs = false;
            CheatState.FreezePlayer = false;
        }

        private static void RestoreToggles()
        {
            if (!togglesSaved)
            {
                return;
            }
            togglesSaved = false;
            CheatState.GodMode = savedGod;
            CheatState.InfiniteStamina = savedStamina;
            CheatState.InfiniteLives = savedLives;
            CheatState.Invisible = savedInvisible;
            CheatState.Noclip = savedNoclip;
            CheatState.NoclipInvisible = savedNoclipInvisible;
            CheatState.FreezeNpcs = savedFreezeNpcs;
            CheatState.FreezePlayer = savedFreezePlayer;
        }

        // ------------------------------------------------------------------ update

        public static void Update()
        {
            EnvironmentController ec = CheatState.Ec;
            PlayerManager pm = CheatState.Player;
            CoreGameManager core = CheatState.Core;

            if (lockLives)
            {
                if (ec == null || ec != caughtEc)
                {
                    lockLives = false;
                    caughtEc = null;
                }
                else
                {
                    ZeroLives(core);
                }
            }

            if (phase == PhaseIdle)
            {
                if (CanBegin(ec, pm))
                {
                    BeginWarning(ec);
                }
                return;
            }
            if (phase == PhaseWarning)
            {
                UpdateWarning(ec, pm);
                return;
            }
            if (phase == PhaseActive)
            {
                UpdateActive(ec, pm, core);
                return;
            }
            if (phase == PhaseCaught)
            {
                UpdateCaught(core);
            }
        }

        // Скорость Балди подтверждаем ещё и после обновления NPC, чтобы Слэп
        // не успевал сбросить её до конца кадра.
        public static void LateUpdate()
        {
            if (phase != PhaseActive)
            {
                return;
            }
            EnvironmentController ec = CheatState.Ec;
            PlayerManager pm = CheatState.Player;
            if (ec == null || ec != levelEc || pm == null || Time.timeScale <= 0f)
            {
                return;
            }
            Baldi baldi = trackedBaldi;
            if (baldi == null)
            {
                baldi = FindBaldi(ec);
            }
            if (baldi == null)
            {
                return;
            }
            ApplyChaseSpeed(baldi, pm);
        }

        private static bool CanBegin(EnvironmentController ec, PlayerManager pm)
        {
            if (fired || !CheatState.LoreEnabled)
            {
                return false;
            }
            if (ec == null || pm == null || pm.plm == null)
            {
                return false;
            }
            if (CheatState.MenuOpen || Time.timeScale <= 0f)
            {
                return false;
            }
            if (CheatLore.UnlockedCount() < CheatLore.Count)
            {
                return false;
            }
            // Ждём, пока радио догонит очередь объявлений: событие начинается
            // после последней записи архива.
            if (!CheatLore.Quiet)
            {
                return false;
            }
            BaseGameManager mgr = Singleton<BaseGameManager>.Instance;
            if (mgr == null || !mgr.GameReady)
            {
                return false;
            }
            // Без Балди в уровне охоту начинать некуда: ждём его появления.
            if (FindBaldi(ec) == null)
            {
                return false;
            }
            return true;
        }

        private static void BeginWarning(EnvironmentController ec)
        {
            phase = PhaseWarning;
            phaseTime = 0f;
            oobTimer = 0f;
            levelEc = ec;
            trackedBaldi = null;
            PlayWarningSound();
        }

        private static void UpdateWarning(EnvironmentController ec, PlayerManager pm)
        {
            if (!CheatState.LoreEnabled)
            {
                AbortAndUnfire();
                return;
            }
            if (ec == null || pm == null || ec != levelEc)
            {
                FinishRuntime();
                return;
            }
            if (CheatState.MenuOpen || Time.timeScale <= 0f)
            {
                PauseAudio(true);
                return;
            }
            PauseAudio(false);
            phaseTime += Time.unscaledDeltaTime;
            if (phaseTime >= WarningTime)
            {
                BeginChase(ec, pm);
            }
        }

        private static void BeginChase(EnvironmentController ec, PlayerManager pm)
        {
            phase = PhaseActive;
            phaseTime = 0f;
            retargetTimer = 0f;
            angerTimer = 0f;
            oobTimer = 0f;
            levelEc = ec;
            trackedBaldi = null;
            DisableProtectionToggles();
            PersistFired(true);
            StartHeartbeat();
            CheatUI.Notify("Защиты отключены. Балди идёт по следу", CheatUI.Danger);
        }

        private static void UpdateActive(EnvironmentController ec, PlayerManager pm, CoreGameManager core)
        {
            if (!CheatState.LoreEnabled)
            {
                AbortAndUnfire();
                return;
            }
            if (ec == null || pm == null || ec != levelEc || pm.plm == null)
            {
                FinishRuntime();
                return;
            }
            if (CheatState.MenuOpen || Time.timeScale <= 0f)
            {
                PauseAudio(true);
                return;
            }
            PauseAudio(false);

            phaseTime += Time.unscaledDeltaTime;

            // Бессмертие/неуязвимость предметов не должны мешать поимке.
            try
            {
                if (pm.invincible)
                {
                    pm.invincible = false;
                }
            }
            catch (Exception)
            {
            }

            Baldi baldi = FindBaldi(ec);
            if (baldi == null)
            {
                return;
            }
            trackedBaldi = baldi;

            NpcStateMachine sm = baldi.behaviorStateMachine;
            if (sm != null)
            {
                NpcState st = sm.CurrentState;
                if (st is Baldi_Attack)
                {
                    OnCaught();
                    return;
                }
                // Яблоко, похвала, открывание шкафчика и сломанная линейка
                // не должны останавливать погоню: возвращаем Балди в Chase.
                bool refit = st is Baldi_Chase_Broken || !(st is Baldi_Chase);
                if (refit)
                {
                    try
                    {
                        if (st is Baldi_Apple)
                        {
                            baldi.ResumeApple();
                        }
                        sm.ChangeState(new Baldi_Chase(baldi, baldi));
                    }
                    catch (Exception)
                    {
                    }
                }
            }

            Entity be = baldi.Entity;
            if (be != null)
            {
                int guard = 0;
                while (be.Frozen && guard < 16)
                {
                    be.SetFrozen(false);
                    guard++;
                }
                guard = 0;
                while (be.Blinded && guard < 16)
                {
                    be.SetBlinded(false);
                    guard++;
                }
            }

            float dt = Time.deltaTime;
            angerTimer -= dt;
            if (angerTimer <= 0f)
            {
                angerTimer = AngerInterval;
                try
                {
                    baldi.SetAnger(10f);
                }
                catch (Exception)
                {
                }
            }

            retargetTimer -= dt;
            if (retargetTimer <= 0f)
            {
                retargetTimer = RetargetInterval;
                try
                {
                    // 127 — максимальный приоритет слуха: Балди всегда знает,
                    // где игрок, и строит маршрут прямо к нему.
                    baldi.Hear(null, pm.transform.position, 127, false);
                }
                catch (Exception)
                {
                }
            }

            ApplyChaseSpeed(baldi, pm);

            Vector3 bp = baldi.transform.position;
            Vector3 pp = pm.transform.position;
            float dx = bp.x - pp.x;
            float dz = bp.z - pp.z;
            float sqr = dx * dx + dz * dz;
            if (sqr <= CatchDistance * CatchDistance)
            {
                // Страховка на случай, если триггер поимки не сработал
                // (например, у игрока отключены коллайдеры).
                try
                {
                    baldi.CaughtPlayer(pm);
                }
                catch (Exception)
                {
                }
                if (phase == PhaseActive)
                {
                    OnCaught();
                }
                return;
            }

            // Если игрок оказался за пределами школы (например, улетел в noclip),
            // возвращаем его к Балди: спрятаться вне карты не получится.
            oobTimer -= dt;
            if (oobTimer <= 0f)
            {
                oobTimer = 0.25f;
                bool outside = false;
                try
                {
                    outside = !ec.ContainsCoordinates(pm.transform.position);
                }
                catch (Exception)
                {
                }
                if (outside)
                {
                    try
                    {
                        pm.Teleport(baldi.transform.position);
                    }
                    catch (Exception)
                    {
                    }
                }
            }
        }

        // Вызывается из Harmony-префикса Baldi.CaughtPlayer и из UpdateActive.
        public static void OnCaught()
        {
            if (phase != PhaseActive)
            {
                return;
            }
            phase = PhaseCaught;
            phaseTime = 0f;
            togglesSaved = false;
            lockLives = true;
            caughtEc = levelEc != null ? levelEc : CheatState.Ec;
            StopHeartbeat();
            PlayCaughtSound();
            ZeroLives(CheatState.Core);
        }

        private static void UpdateCaught(CoreGameManager core)
        {
            ZeroLives(core);
            phaseTime += Time.unscaledDeltaTime;
            if (phaseTime >= CaughtTime)
            {
                FinishRuntime();
            }
        }

        private static void ZeroLives(CoreGameManager core)
        {
            if (core == null)
            {
                return;
            }
            try
            {
                core.SetLives(0, true);
            }
            catch (Exception)
            {
            }
            try
            {
                if (extraLivesField == null)
                {
                    extraLivesField = Compat.ResolveField(typeof(CoreGameManager), "extraLives",
                        BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                }
                if (extraLivesField != null)
                {
                    extraLivesField.SetValue(core, 0);
                }
            }
            catch (Exception)
            {
            }
        }

        private static Baldi FindBaldi(EnvironmentController ec)
        {
            Baldi baldi = null;
            try
            {
                if (ec != null)
                {
                    baldi = ec.GetBaldi();
                }
            }
            catch (Exception)
            {
            }
            if (baldi == null)
            {
                try
                {
                    baldi = UnityEngine.Object.FindObjectOfType<Baldi>();
                }
                catch (Exception)
                {
                }
            }
            return baldi;
        }

        private static void ApplyChaseSpeed(Baldi baldi, PlayerManager pm)
        {
            if (baldi == null)
            {
                return;
            }
            try
            {
                Navigator nav = baldi.Navigator;
                if (nav == null)
                {
                    return;
                }
                float baseSpeed = Mathf.Max(CheatState.DefaultRunSpeed, CheatState.DefaultWalkSpeed);
                if (pm != null && pm.plm != null)
                {
                    baseSpeed = Mathf.Max(baseSpeed, Mathf.Max(pm.plm.runSpeed, pm.plm.walkSpeed));
                }
                if (baseSpeed <= 0.1f)
                {
                    baseSpeed = 12f;
                }
                float speed = baseSpeed * HuntSpeedFactor;
                nav.maxSpeed = speed;
                nav.speed = speed;
            }
            catch (Exception)
            {
            }
        }

        // ------------------------------------------------------------------ audio

        private static void StopAudio()
        {
            try
            {
                if (sfxSource != null)
                {
                    sfxSource.Stop();
                }
            }
            catch (Exception)
            {
            }
            try
            {
                if (heartSource != null)
                {
                    heartSource.Stop();
                }
            }
            catch (Exception)
            {
            }
            menuAudioPaused = false;
        }

        private static void StopHeartbeat()
        {
            try
            {
                if (heartSource != null)
                {
                    heartSource.Stop();
                }
            }
            catch (Exception)
            {
            }
        }

        private static void PauseAudio(bool paused)
        {
            if (paused == menuAudioPaused)
            {
                return;
            }
            menuAudioPaused = paused;
            try
            {
                if (sfxSource != null)
                {
                    if (paused) sfxSource.Pause();
                    else sfxSource.UnPause();
                }
                if (heartSource != null)
                {
                    if (paused) heartSource.Pause();
                    else heartSource.UnPause();
                }
            }
            catch (Exception)
            {
            }
        }

        private static AudioSource EnsureSource(ref AudioSource source, string name, bool loop, float volume)
        {
            if (source != null)
            {
                return source;
            }
            GameObject go = new GameObject(name);
            UnityEngine.Object.DontDestroyOnLoad(go);
            AudioSource src = go.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.loop = loop;
            src.spatialBlend = 0f;
            src.volume = volume;
            src.ignoreListenerPause = true;
            src.bypassEffects = true;
            src.bypassListenerEffects = true;
            src.bypassReverbZones = true;
            src.priority = 0;
            source = src;
            return src;
        }

        private static void PlayWarningSound()
        {
            try
            {
                if (warningClip == null)
                {
                    warningClip = BuildWarningClip();
                }
                if (warningClip == null)
                {
                    return;
                }
                // Старый сердцебит (если был) не должен играть поверх сирены.
                StopHeartbeat();
                AudioSource src = EnsureSource(ref sfxSource, "OpenCodeCheats_HuntWarning", false, 0.55f);
                src.Stop();
                src.clip = warningClip;
                src.loop = false;
                src.Play();
                menuAudioPaused = false;
            }
            catch (Exception)
            {
            }
        }

        private static void StartHeartbeat()
        {
            try
            {
                if (heartClip == null)
                {
                    heartClip = BuildHeartbeatClip();
                }
                if (heartClip == null)
                {
                    return;
                }
                AudioSource src = EnsureSource(ref heartSource, "OpenCodeCheats_HuntHeart", true, 0.5f);
                src.Stop();
                src.clip = heartClip;
                src.loop = true;
                src.Play();
                menuAudioPaused = false;
            }
            catch (Exception)
            {
            }
        }

        private static void PlayCaughtSound()
        {
            try
            {
                if (warningClip == null)
                {
                    warningClip = BuildWarningClip();
                }
                if (warningClip == null)
                {
                    return;
                }
                AudioSource src = EnsureSource(ref sfxSource, "OpenCodeCheats_HuntWarning", false, 0.55f);
                src.Stop();
                src.clip = warningClip;
                src.loop = false;
                src.Play();
            }
            catch (Exception)
            {
            }
        }

        // Тревожный двухтональный сигнал радиорубки, гул, помехи и глухой удар.
        private static AudioClip BuildWarningClip()
        {
            const int rate = 44100;
            const float length = 2.6f;
            int total = (int)(rate * length);
            float[] data = new float[total];

            for (int i = 0; i < total; i++)
            {
                float t = (float)i / rate;
                // 1) Двухтональная сирена.
                if (t >= 0.05f && t < 1.78f)
                {
                    float local = t - 0.05f;
                    float cycle = local % 0.42f;
                    float freq = cycle < 0.21f ? 587.33f : 466.16f;
                    float env = Mathf.Clamp01(local / 0.02f) * Mathf.Clamp01((1.73f - local) / 0.08f);
                    float ph = 2f * Mathf.PI * freq * local;
                    float s = Mathf.Sin(ph) * 0.62f + Mathf.Sin(ph * 2f) * 0.22f + Mathf.Sin(ph * 3f) * 0.10f;
                    data[i] += s * env * 0.22f;
                }
                // 2) Низкий гул под сигналом и после него.
                float droneEnv = Mathf.Clamp01(t / 0.3f) * Mathf.Clamp01((length - t) / 0.7f);
                float drone = Mathf.Sin(2f * Mathf.PI * 48f * t) * 0.6f +
                              Mathf.Sin(2f * Mathf.PI * 51.3f * t + 0.8f) * 0.4f;
                data[i] += drone * droneEnv * 0.14f;
            }

            // 3) Радиопомехи в начале и перед ударом.
            uint seed = 2463534242u;
            float[] starts = new float[] { 0f, 1.62f };
            float[] lens = new float[] { 0.22f, 0.5f };
            for (int b = 0; b < starts.Length; b++)
            {
                int start = (int)(starts[b] * rate);
                int len = (int)(lens[b] * rate);
                float prev = 0f;
                for (int i = 0; i < len && start + i < total; i++)
                {
                    seed = seed * 1664525u + 1013904223u;
                    float white = ((seed >> 8) & 0xFFFF) / 32768f - 1f;
                    float lp = prev * 0.5f + white * 0.5f;
                    prev = lp;
                    float w = (float)i / len;
                    float env = b == 0 ? Mathf.Clamp01(w * 5f) : Mathf.Sin(Mathf.PI * w);
                    data[start + i] += (white * 0.55f + lp * 0.45f) * env * 0.16f;
                }
            }

            // 4) Глухой низкий удар в конце.
            int thudStart = (int)(1.9f * rate);
            int thudLen = (int)(0.55f * rate);
            for (int i = 0; i < thudLen && thudStart + i < total; i++)
            {
                float t = (float)i / rate;
                float env = Mathf.Clamp01(t / 0.008f) * Mathf.Exp(-7.5f * t);
                data[thudStart + i] += Mathf.Sin(2f * Mathf.PI * (52f - 24f * t) * t) * env * 0.42f;
            }

            for (int i = 0; i < total; i++)
            {
                data[i] = Mathf.Clamp(data[i], -0.92f, 0.92f);
            }
            AudioClip clip = AudioClip.Create("FunCheatHuntWarning", total, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        // Зацикленное сердцебиение для фазы погони (1 секунда).
        private static AudioClip BuildHeartbeatClip()
        {
            const int rate = 44100;
            const float length = 1.0f;
            int total = (int)(rate * length);
            float[] data = new float[total];
            float[] beatStart = new float[] { 0.04f, 0.27f };
            float[] beatGain = new float[] { 0.72f, 0.50f };
            for (int b = 0; b < beatStart.Length; b++)
            {
                int start = (int)(beatStart[b] * rate);
                int len = (int)(0.26f * rate);
                for (int i = 0; i < len && start + i < total; i++)
                {
                    float t = (float)i / rate;
                    float env = Mathf.Clamp01(t / 0.006f) * Mathf.Exp(-16f * t);
                    data[start + i] += Mathf.Sin(2f * Mathf.PI * (62f * t - 38f * t * t)) * env * beatGain[b] * 0.62f;
                    data[start + i] += Mathf.Sin(2f * Mathf.PI * 124f * t) * Mathf.Exp(-30f * t) * 0.08f * beatGain[b];
                }
            }
            uint seed = 13579u;
            for (int i = 0; i < total; i++)
            {
                float t = (float)i / rate;
                seed = seed * 1664525u + 1013904223u;
                float white = ((seed >> 8) & 0xFFFF) / 32768f - 1f;
                data[i] += white * 0.015f * (0.5f - 0.5f * Mathf.Cos(2f * Mathf.PI * t));
            }
            for (int i = 0; i < total; i++)
            {
                data[i] = Mathf.Clamp(data[i], -0.92f, 0.92f);
            }
            AudioClip clip = AudioClip.Create("FunCheatHuntHeartbeat", total, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        public static void Cleanup()
        {
            StopAudio();
            DestroySource(ref sfxSource);
            DestroySource(ref heartSource);
            if (warningClip != null)
            {
                try
                {
                    UnityEngine.Object.Destroy(warningClip);
                }
                catch (Exception)
                {
                }
                warningClip = null;
            }
            if (heartClip != null)
            {
                try
                {
                    UnityEngine.Object.Destroy(heartClip);
                }
                catch (Exception)
                {
                }
                heartClip = null;
            }
            togglesSaved = false;
            ResetRuntime();
        }

        private static void DestroySource(ref AudioSource source)
        {
            if (source == null)
            {
                return;
            }
            try
            {
                UnityEngine.Object.Destroy(source.gameObject);
            }
            catch (Exception)
            {
            }
            source = null;
        }

        // ------------------------------------------------------------------ drawing

        private static GUIStyle MakeStyle(Font font, int size, FontStyle fs, Color color, TextAnchor anchor, bool wrap)
        {
            GUIStyle s = new GUIStyle();
            s.font = font;
            s.fontSize = size;
            s.fontStyle = fs;
            s.normal.textColor = color;
            s.alignment = anchor;
            s.wordWrap = wrap;
            s.clipping = TextClipping.Clip;
            s.padding = new RectOffset(0, 0, 0, 0);
            s.margin = new RectOffset(0, 0, 0, 0);
            return s;
        }

        private static void EnsureStyles()
        {
            Font font = CheatUI.TextFont;
            if (headerStyle != null && styleFont == font)
            {
                return;
            }
            styleFont = font;
            headerStyle = MakeStyle(font, 13, FontStyle.Bold, new Color(1f, 0.45f, 0.42f, 1f),
                TextAnchor.MiddleLeft, false);
            bodyStyle = MakeStyle(font, 16, FontStyle.Normal, new Color(0.96f, 0.92f, 0.90f, 1f),
                TextAnchor.UpperLeft, true);
            subStyle = MakeStyle(font, 16, FontStyle.Bold, new Color(1f, 0.84f, 0.82f, 1f),
                TextAnchor.MiddleCenter, false);
            bigStyle = MakeStyle(font, 44, FontStyle.Bold, new Color(1f, 0.94f, 0.92f, 1f),
                TextAnchor.MiddleCenter, false);
            miniStyle = MakeStyle(font, 13, FontStyle.Bold, new Color(1f, 0.80f, 0.78f, 1f),
                TextAnchor.MiddleLeft, false);
            miniCenterStyle = MakeStyle(font, 13, FontStyle.Normal, new Color(1f, 0.88f, 0.86f, 1f),
                TextAnchor.MiddleCenter, false);
        }

        private static string TypeText(string full, float t)
        {
            if (string.IsNullOrEmpty(full) || t <= 0f)
            {
                return "";
            }
            int chars = Mathf.Clamp(Mathf.FloorToInt(t / 0.028f), 0, full.Length);
            return chars >= full.Length ? full : full.Substring(0, chars);
        }

        private static void DrawVignette(float strength, float flicker)
        {
            int bands = 8;
            float edgeV = Mathf.Min(180f, Screen.height * 0.21f);
            float edgeH = Mathf.Min(250f, Screen.width * 0.18f);
            for (int i = 0; i < bands; i++)
            {
                float k = 1f - (float)i / bands;
                float a = strength * k * k * (0.78f + 0.22f * flicker);
                float th = edgeV / bands;
                float tw = edgeH / bands;
                Color c = new Color(0.34f, 0.01f, 0.02f, a);
                CheatUI.Fill(new Rect(0f, i * th, Screen.width, th + 0.5f), c);
                CheatUI.Fill(new Rect(0f, Screen.height - (i + 1) * th, Screen.width, th + 0.5f), c);
                CheatUI.Fill(new Rect(i * tw, 0f, tw + 0.5f, Screen.height), c);
                CheatUI.Fill(new Rect(Screen.width - (i + 1) * tw, 0f, tw + 0.5f, Screen.height), c);
            }
        }

        public static void Draw()
        {
            if (phase == PhaseIdle || CheatState.MenuOpen || !CheatState.LoreEnabled)
            {
                return;
            }
            if (Event.current == null || Event.current.type != EventType.Repaint)
            {
                return;
            }
            CheatUI.EnsureStyles();
            EnsureStyles();

            Color old = GUI.color;
            if (phase == PhaseWarning)
            {
                DrawWarning(phaseTime);
            }
            else if (phase == PhaseActive)
            {
                DrawActive();
            }
            else if (phase == PhaseCaught)
            {
                DrawCaught(phaseTime);
            }
            GUI.color = old;
        }

        private static void DrawWarning(float t)
        {
            float alpha = Mathf.Clamp01(t / 0.25f) * Mathf.Clamp01((WarningTime - t) / 0.45f);
            if (alpha <= 0f)
            {
                return;
            }
            float flicker = 0.5f + 0.5f * Mathf.Sin(t * 27f) * Mathf.Sin(t * 9.7f + 0.6f);
            float strobe = 0.5f + 0.5f * Mathf.Sin(t * 44f);
            float flash = Mathf.Clamp01(1f - t / 0.5f);

            GUI.color = new Color(1f, 1f, 1f, alpha);

            CheatUI.Fill(new Rect(0f, 0f, Screen.width, Screen.height),
                new Color(0.03f, 0f, 0f, 0.32f + 0.10f * flicker));
            CheatUI.Fill(new Rect(0f, 0f, Screen.width, Screen.height),
                new Color(0.60f, 0.02f, 0.02f, 0.16f * flash * strobe));
            DrawVignette(0.40f, flicker);

            float w = Mathf.Min(Screen.width - 56f, 840f);
            float h = 146f;
            float y = Mathf.Min(44f, Screen.height * 0.06f);
            float jitter = 0f;
            if (t < 0.7f)
            {
                jitter = Mathf.Sin(t * 87f) * 4f * (1f - t / 0.7f);
            }
            else if (Mathf.Sin(t * 21f) > 0.91f)
            {
                jitter = Mathf.Sin(t * 163f) * 2f;
            }
            Rect r = new Rect((Screen.width - w) * 0.5f + jitter, y, w, h);
            float ba = 0.93f + 0.07f * flicker;

            CheatUI.RoundRect(new Rect(r.x + 2f, r.y + 5f, r.width, r.height), 14f,
                new Color(0f, 0f, 0f, 0.55f * ba));
            CheatUI.RoundRect(r, 14f, new Color(0.055f, 0.008f, 0.010f, 0.97f * ba));
            CheatUI.RoundRectOutline(r, 14f, new Color(0.80f, 0.05f, 0.07f, 0.92f * ba), 1.5f);
            CheatUI.Fill(new Rect(r.x + 14f, r.y + 1f, r.width - 28f, 1.5f),
                new Color(0.92f, 0.08f, 0.10f, 0.65f * ba * (0.5f + 0.5f * strobe)));

            float pulse = 0.35f + 0.65f * Mathf.Abs(Mathf.Sin(t * 5.5f));
            CheatUI.Circle(new Rect(r.x + 17f, r.y + 15f, 11f, 11f), new Color(0.92f, 0.06f, 0.08f, 0.22f * ba));
            CheatUI.Circle(new Rect(r.x + 20f, r.y + 18f, 5f, 5f),
                new Color(0.95f, 0.10f, 0.12f, (0.45f + 0.55f * pulse) * ba));

            string header = CheatLoc.T("ЭКСТРЕННОЕ ОБЪЯВЛЕНИЕ") + " · " + CheatLoc.T("ШКОЛА №19");
            GUI.color = new Color(0.85f, 0.06f, 0.08f, alpha * ba * 0.6f);
            GUI.Label(new Rect(r.x + 36f, r.y + 11f, r.width - 56f, 20f), header, headerStyle);
            GUI.color = new Color(1f, 1f, 1f, alpha * ba);
            GUI.Label(new Rect(r.x + 35f, r.y + 10f, r.width - 56f, 20f), header, headerStyle);

            string full = "Восемь записей собраны. Архив радиоузла открыт полностью. Ученик, вернись в класс. Балди уже идёт за тобой, и больше тебя ничто не защитит.";
            string shown = TypeText(CheatLoc.T(full), t - 0.35f);
            float glitchX = Mathf.Sin(t * 47f) > 0.82f ? 2f : 0f;
            GUI.color = new Color(0.85f, 0.06f, 0.08f, alpha * ba * (0.35f + 0.35f * flicker));
            GUI.Label(new Rect(r.x + 21.5f + glitchX, r.y + 40f, r.width - 44f, 76f), shown, bodyStyle);
            GUI.color = new Color(1f, 1f, 1f, alpha * ba);
            GUI.Label(new Rect(r.x + 20f, r.y + 38f, r.width - 44f, 76f), shown, bodyStyle);

            float remain = Mathf.Clamp01(1f - t / WarningTime);
            Rect barBg = new Rect(r.x + 20f, r.y + h - 16f, r.width - 40f, 4f);
            CheatUI.Fill(barBg, new Color(1f, 1f, 1f, 0.10f * ba));
            CheatUI.Fill(new Rect(barBg.x, barBg.y, barBg.width * remain, barBg.height),
                new Color(0.92f, 0.10f, 0.12f, 0.85f * ba));

            if (Mathf.Sin(t * 19f) > 0.7f || t < 1.1f)
            {
                float gy = r.y + 12f + Mathf.Abs(Mathf.Sin(t * 53f + 1.3f)) * (h - 26f);
                CheatUI.Fill(new Rect(r.x + 8f, gy, r.width - 16f, 2f),
                    new Color(0.95f, 0.12f, 0.14f, 0.35f * ba));
            }
        }

        private static void DrawActive()
        {
            float now = Time.unscaledTime;
            float pulse = 0.5f + 0.5f * Mathf.Sin(now * 4.4f);
            float flicker = 0.75f + 0.25f * Mathf.Sin(now * 31f) * Mathf.Sin(now * 7.3f);

            GUI.color = new Color(1f, 1f, 1f, 1f);
            CheatUI.Fill(new Rect(0f, 0f, Screen.width, Screen.height),
                new Color(0.20f, 0f, 0f, 0.05f + 0.03f * pulse));
            DrawVignette(0.17f + 0.12f * pulse, flicker);

            float w = Mathf.Min(Screen.width - 80f, 560f);
            float h = 60f;
            float jitter = Mathf.Sin(now * 57f) > 0.93f ? 2f : 0f;
            Rect r = new Rect((Screen.width - w) * 0.5f + jitter, 14f, w, h);
            CheatUI.RoundRect(r, 12f, new Color(0.05f, 0.006f, 0.008f, 0.82f));
            CheatUI.RoundRectOutline(r, 12f, new Color(0.80f, 0.06f, 0.08f, 0.55f + 0.35f * pulse), 1.5f);
            float blink = 0.4f + 0.6f * Mathf.Abs(Mathf.Sin(now * 6f));
            CheatUI.Circle(new Rect(r.x + 16f, r.y + 25f, 10f, 10f),
                new Color(0.95f, 0.10f, 0.12f, 0.35f + 0.6f * blink));

            GUI.color = new Color(1f, 1f, 1f, 0.95f);
            GUI.Label(new Rect(r.x + 36f, r.y + 8f, r.width - 48f, 22f),
                CheatLoc.T("БАЛДИ ИДЁТ ПО СЛЕДУ"), miniStyle);
            GUI.color = new Color(1f, 0.88f, 0.86f, 0.88f);
            GUI.Label(new Rect(r.x + 10f, r.y + 31f, r.width - 20f, 20f),
                CheatLoc.T("Защиты не действуют. Беги."), miniCenterStyle);
        }

        private static void DrawCaught(float t)
        {
            float alpha = Mathf.Clamp01(t / 0.12f) * Mathf.Clamp01((CaughtTime - t) / 0.5f);
            if (alpha <= 0f)
            {
                return;
            }
            float flicker = 0.5f + 0.5f * Mathf.Sin(t * 33f) * Mathf.Sin(t * 8.7f + 0.4f);
            float flash = Mathf.Clamp01(1f - t / 0.35f);

            GUI.color = new Color(1f, 1f, 1f, alpha);
            CheatUI.Fill(new Rect(0f, 0f, Screen.width, Screen.height),
                new Color(0.04f, 0f, 0f, 0.52f + 0.10f * flicker));
            CheatUI.Fill(new Rect(0f, 0f, Screen.width, Screen.height),
                new Color(0.65f, 0.02f, 0.02f, 0.25f * flash));
            DrawVignette(0.55f, flicker);

            float jitter = Mathf.Sin(t * 73f) * 3.5f * Mathf.Clamp01(1f - t / 1.2f);
            if (Mathf.Sin(t * 29f) > 0.9f)
            {
                jitter += Mathf.Sin(t * 191f) * 2f;
            }

            if (Mathf.Sin(t * 41f) > 0.55f || t < 0.9f)
            {
                for (int i = 0; i < 3; i++)
                {
                    float gy = Screen.height * (0.25f + 0.18f * i) + Mathf.Sin(t * (37f + i * 13f)) * 40f;
                    float gx = Mathf.Abs(Mathf.Sin(t * (23f + i * 7f) + i)) * Screen.width * 0.3f;
                    CheatUI.Fill(new Rect(gx, gy, Screen.width * (0.25f + 0.2f * i), 3f),
                        new Color(1f, 0.15f, 0.15f, 0.22f * (0.4f + 0.6f * flicker)));
                }
            }

            float cy = Screen.height * 0.40f;
            string title = CheatLoc.T("ТЕБЯ ПОЙМАЛИ");
            Rect titleRect = new Rect((Screen.width - 900f) * 0.5f + jitter, cy - 46f, 900f, 66f);
            GUI.color = new Color(0.75f, 0.02f, 0.04f, alpha * (0.55f + 0.35f * flicker));
            GUI.Label(new Rect(titleRect.x + 5f, titleRect.y + 4f, titleRect.width, titleRect.height), title, bigStyle);
            GUI.color = new Color(1f, 1f, 1f, alpha);
            GUI.Label(titleRect, title, bigStyle);

            Rect subRect = new Rect((Screen.width - 700f) * 0.5f, cy + 28f, 700f, 28f);
            GUI.color = new Color(1f, 0.82f, 0.80f, alpha * 0.92f);
            GUI.Label(subRect, CheatLoc.T("Защиты не помогли."), subStyle);
        }
    }
}
