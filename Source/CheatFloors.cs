using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace OpenCodeCheats
{
    // Вкладка «Этажи»: переключение между F1–F5 через лифт.
    // Секретный шестой этаж и Null Style удалены из чита.
    internal static class CheatFloors
    {
        public const int FloorCount = 5;

        private static readonly List<SceneObject> floors = new List<SceneObject>();
        private static SceneObject pendingTarget;
        private static string pendingTitle;
        private static float pendingAt;
        private static float refreshAt;
        private static float pitWatchTimer;
        private static float pitWatchStart = -1f;
        private static PitstopGameManager pitAttempted;

        private static FieldInfo elevatorFloorField;
        private static FieldInfo playStartedField;
        private static PropertyInfo textProperty;
        private static FieldInfo screenReadyField;
        private static ElevatorScreen elevWatchAttempted;
        private static float elevWatchAttemptAt = -1f;
        private static float elevStuckSince = -1f;

        public static int CurrentFloor()
        {
            try
            {
                CoreGameManager core = Singleton<CoreGameManager>.Instance;
                if (core == null)
                {
                    return 0;
                }
                SceneObject current = core.sceneObject;
                if (pendingTarget != null && current != pendingTarget)
                {
                    return FloorOf(pendingTarget);
                }
                if (current == null)
                {
                    return 0;
                }
                int no = current.levelNo;
                if (no < 0 || no >= 32)
                {
                    return 0;
                }
                return Mathf.Clamp(no + 1, 1, 5);
            }
            catch (Exception)
            {
                return 0;
            }
        }

        public static bool FloorAvailable(int floor)
        {
            RefreshFloors();
            return floor >= 1 && floor <= FloorCount && SceneForFloor(floor) != null;
        }

        // ------------------------------------------------------------------ floors

        private static void RefreshFloors()
        {
            try
            {
                float now = Time.unscaledTime;
                if (now < refreshAt && floors.Count > 0)
                {
                    return;
                }
                refreshAt = now + 3f;
                floors.Clear();

                LevelListObject list = null;
                GameLoader[] loaders = Resources.FindObjectsOfTypeAll<GameLoader>();
                for (int i = 0; i < loaders.Length; i++)
                {
                    GameLoader loader = loaders[i];
                    if (loader == null || loader.list == null)
                    {
                        continue;
                    }
                    if (loader.gameObject != null && !loader.gameObject.scene.IsValid())
                    {
                        continue;
                    }
                    list = loader.list;
                    break;
                }
                if (list == null)
                {
                    for (int i = 0; i < loaders.Length; i++)
                    {
                        if (loaders[i] != null && loaders[i].list != null)
                        {
                            list = loaders[i].list;
                            break;
                        }
                    }
                }

                if (list != null && list.scenes != null)
                {
                    SceneObject[] scenes = list.scenes;
                    Dictionary<int, SceneObject> seen = new Dictionary<int, SceneObject>();
                    for (int i = 0; i < scenes.Length; i++)
                    {
                        SceneObject scene = scenes[i];
                        if (scene == null || scene.levelNo < 0 || scene.levelNo >= 32)
                        {
                            continue;
                        }
                        if ((scene.hideFlags & HideFlags.DontSave) != 0)
                        {
                            continue;
                        }
                        if (!seen.ContainsKey(scene.levelNo))
                        {
                            seen[scene.levelNo] = scene;
                        }
                    }
                    for (int no = 0; no < FloorCount; no++)
                    {
                        SceneObject scene;
                        if (seen.TryGetValue(no, out scene) && scene != null)
                        {
                            floors.Add(scene);
                        }
                    }
                }

                if (floors.Count == 0)
                {
                    // Резерв: идём по цепочке уровней от текущего.
                    CoreGameManager core = Singleton<CoreGameManager>.Instance;
                    SceneObject cursor = core == null ? null : core.sceneObject;
                    SceneObject first = cursor;
                    int guard = 0;
                    while (cursor != null && cursor.previousLevels != null &&
                           cursor.previousLevels.Length > 0 && guard < 16)
                    {
                        SceneObject prev = cursor.previousLevels[0];
                        if (prev == null || prev == cursor)
                        {
                            break;
                        }
                        first = prev;
                        cursor = prev;
                        guard++;
                    }
                    cursor = first;
                    guard = 0;
                    while (cursor != null && guard < 16)
                    {
                        if ((cursor.hideFlags & HideFlags.DontSave) == 0 &&
                            cursor.levelNo >= 0 && cursor.levelNo < 32)
                        {
                            floors.Add(cursor);
                        }
                        cursor = cursor.nextLevel;
                        guard++;
                    }
                }
            }
            catch (Exception)
            {
            }
        }

        private static SceneObject SceneForFloor(int floor)
        {
            RefreshFloors();
            int levelNo = floor - 1;
            for (int i = 0; i < floors.Count; i++)
            {
                if (floors[i] != null && floors[i].levelNo == levelNo)
                {
                    return floors[i];
                }
            }
            return null;
        }

        private static int FloorOf(SceneObject scene)
        {
            if (scene == null)
            {
                return 0;
            }
            if (scene.levelNo >= 0 && scene.levelNo < 32)
            {
                return Mathf.Clamp(scene.levelNo + 1, 1, 5);
            }
            return 0;
        }

        // ------------------------------------------------------------------ travel

        public static void GoToFloor(int floor)
        {
            if (floor < 1 || floor > FloorCount)
            {
                return;
            }
            CoreGameManager core = Singleton<CoreGameManager>.Instance;
            BaseGameManager manager = Singleton<BaseGameManager>.Instance;
            if (core == null || manager == null || CheatState.Player == null || !manager.GameReady)
            {
                CheatUI.Notify("Сначала начните игру", CheatUI.Warning);
                return;
            }
            if (AdditiveSceneManager.Instance != null && AdditiveSceneManager.Instance.Busy)
            {
                CheatUI.Notify("Идёт загрузка, подождите", CheatUI.Warning);
                return;
            }

            SceneObject target = SceneForFloor(floor);
            if (target == null)
            {
                CheatUI.Notify("Этаж недоступен", CheatUI.Warning);
                return;
            }

            try
            {
                pendingTarget = target;
                pendingTitle = "F" + floor;
                pendingAt = Time.unscaledTime;
                core.nextLevel = target;

                if (manager is PitstopGameManager)
                {
                    // Уже в лифте: обычная кнопка лифта везёт на нужный этаж.
                    manager.LoadNextLevel();
                }
                else
                {
                    // Кладём игрока в лифт с панелью нужного этажа.
                    if (!LoadPitstop(manager, target))
                    {
                        // Резерв: обычный переход через экран результатов.
                        if (core.sceneObject != null)
                        {
                            core.sceneObject.nextLevel = target;
                        }
                        manager.LoadNextLevel();
                    }
                }
                CheatState.CloseRequested = true;
                CheatUI.Notify("Переход на этаж " + floor, CheatUI.Success);
            }
            catch (Exception ex)
            {
                pendingTarget = null;
                pendingTitle = null;
                CheatUI.Notify("Не удалось сменить этаж: " + ex.Message, CheatUI.Danger);
            }
        }

        private static bool LoadPitstop(BaseGameManager manager, SceneObject target)
        {
            MainGameManager main = manager as MainGameManager;
            if (main == null || target == null)
            {
                return false;
            }
            bool restoreFinal = false;
            bool finalValue = false;
            try
            {
                if (main.levelObject != null && main.levelObject.finalLevel)
                {
                    finalValue = true;
                    main.levelObject.finalLevel = false;
                    restoreFinal = true;
                }
            }
            catch (Exception)
            {
            }
            try
            {
                MethodInfo load = typeof(MainGameManager).GetMethod("LoadSceneObject",
                    BindingFlags.Instance | BindingFlags.NonPublic, null,
                    new Type[] { typeof(SceneObject), typeof(bool) }, null);
                if (load == null)
                {
                    load = typeof(BaseGameManager).GetMethod("LoadSceneObject",
                        BindingFlags.Instance | BindingFlags.NonPublic, null,
                        new Type[] { typeof(SceneObject), typeof(bool) }, null);
                }
                if (load == null)
                {
                    return false;
                }
                // MainGameManager.LoadSceneObject сам выставит nextLevel = target
                // и загрузит сцену лифта (pitstop).
                load.Invoke(main, new object[] { target, false });
                return true;
            }
            catch (Exception)
            {
                return false;
            }
            finally
            {
                if (restoreFinal)
                {
                    try
                    {
                        main.levelObject.finalLevel = finalValue;
                    }
                    catch (Exception)
                    {
                    }
                }
            }
        }

        // ------------------------------------------------------------------ update

        public static void Update()
        {
            try
            {
                UpdatePendingTitle();
                UpdatePitstopWatch();
                UpdateElevatorWatch();
            }
            catch (Exception)
            {
            }
        }

        public static void LateUpdate()
        {
            try
            {
                UpdatePendingTitle();
            }
            catch (Exception)
            {
            }
        }

        private static void UpdatePendingTitle()
        {
            if (pendingTarget == null)
            {
                return;
            }
            CoreGameManager core = Singleton<CoreGameManager>.Instance;
            if (core == null)
            {
                return;
            }
            BaseGameManager manager = Singleton<BaseGameManager>.Instance;
            if (core.sceneObject == pendingTarget && manager != null && manager.GameReady)
            {
                pendingTarget = null;
                pendingTitle = null;
                return;
            }
            if (Time.unscaledTime - pendingAt > 45f)
            {
                pendingTarget = null;
                pendingTitle = null;
                return;
            }
            if (string.IsNullOrEmpty(pendingTitle))
            {
                return;
            }
            try
            {
                ElevatorScreen screen = Singleton<ElevatorScreen>.Instance;
                if (screen == null)
                {
                    return;
                }
                if (elevatorFloorField == null)
                {
                    elevatorFloorField = Compat.ResolveField(typeof(ElevatorScreen), "floorText",
                        BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                }
                if (elevatorFloorField == null)
                {
                    return;
                }
                object tmp = elevatorFloorField.GetValue(screen);
                if (tmp == null)
                {
                    return;
                }
                if (textProperty == null || textProperty.DeclaringType != tmp.GetType())
                {
                    textProperty = tmp.GetType().GetProperty("text",
                        BindingFlags.Instance | BindingFlags.Public);
                }
                if (textProperty != null)
                {
                    textProperty.SetValue(tmp, pendingTitle, null);
                }
            }
            catch (Exception)
            {
            }
        }

        // ElevatorScreen.Update сначала ставит свой readyToStart и вызывает
        // UpdateLives() (индекс lifeImages[Lives+1]), и только потом StartGame().
        // С InfiniteLives (Lives=99) UpdateLives бросает IndexOutOfRangeException
        // и StartGame никогда не вызывается: игра залипает в кабине лифта с
        // timeScale=0. Если экран активен, ядро готово, а игра так и не
        // стартовала за пару секунд — запускаем StartGame вручную.
        private static void UpdateElevatorWatch()
        {
            ElevatorScreen screen = Singleton<ElevatorScreen>.Instance;
            BaseGameManager manager = Singleton<BaseGameManager>.Instance;
            CoreGameManager core = Singleton<CoreGameManager>.Instance;
            if (screen == null || manager == null || core == null || manager is PitstopGameManager)
            {
                elevStuckSince = -1f;
                return;
            }
            if (!screen.isActiveAndEnabled || screen.gameObject == null || !screen.gameObject.activeInHierarchy ||
                !core.readyToStart || manager.GameReady)
            {
                elevStuckSince = -1f;
                return;
            }
            if (screenReadyField == null)
            {
                screenReadyField = Compat.ResolveField(typeof(ElevatorScreen), "readyToStart",
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            }
            bool screenReady = false;
            if (screenReadyField != null)
            {
                object value = screenReadyField.GetValue(screen);
                screenReady = value is bool && (bool)value;
            }
            if (!screenReady)
            {
                elevStuckSince = -1f;
                return;
            }
            if (playStartedField == null)
            {
                playStartedField = Compat.ResolveField(typeof(BaseGameManager), "playStarted",
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            }
            if (playStartedField != null)
            {
                object value = playStartedField.GetValue(manager);
                if (value is bool && (bool)value)
                {
                    elevStuckSince = -1f;
                    return;
                }
            }
            float now = Time.unscaledTime;
            if (elevStuckSince < 0f)
            {
                elevStuckSince = now;
            }
            if (now - elevStuckSince < 1.5f)
            {
                return;
            }
            if (elevWatchAttempted == screen && now - elevWatchAttemptAt < 5f)
            {
                return;
            }
            elevWatchAttempted = screen;
            elevWatchAttemptAt = now;
            try
            {
                MethodInfo startGame = typeof(ElevatorScreen).GetMethod("StartGame",
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                if (startGame != null)
                {
                    startGame.Invoke(screen, null);
                    Debug.Log("[FunCheat] elevator screen watchdog: StartGame invoked");
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[FunCheat] elevator watchdog failed: " + ex.Message);
            }
        }

        private static void UpdatePitstopWatch()
        {
            BaseGameManager manager = Singleton<BaseGameManager>.Instance;
            PitstopGameManager pitstop = manager as PitstopGameManager;
            if (pitstop == null)
            {
                pitWatchStart = -1f;
                return;
            }

            float now = Time.unscaledTime;
            if (pitWatchStart < 0f)
            {
                pitWatchStart = now;
                pitWatchTimer = now - 1f;
            }
            if (now - pitWatchTimer < 1f)
            {
                return;
            }
            pitWatchTimer = now;

            try
            {
                CoreGameManager core = Singleton<CoreGameManager>.Instance;
                bool paused = core != null && core.Paused;
                bool readyToStart = core != null && core.readyToStart;
                bool gameReady = manager.GameReady;
                if (playStartedField == null)
                {
                    playStartedField = Compat.ResolveField(typeof(BaseGameManager), "playStarted",
                        BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                }
                bool playStarted = false;
                if (playStartedField != null)
                {
                    try
                    {
                        object value = playStartedField.GetValue(manager);
                        playStarted = value is bool && (bool)value;
                    }
                    catch (Exception)
                    {
                    }
                }
                AdditiveSceneManager add = AdditiveSceneManager.Instance;
                bool busy = add != null && add.Busy;
                ElevatorScreen screen = Singleton<ElevatorScreen>.Instance;
                bool screenActive = screen != null && screen.isActiveAndEnabled &&
                                    screen.gameObject != null && screen.gameObject.activeInHierarchy;
                PlayerManager player = CheatState.Player;
                Entity entity = player == null || player.plm == null ? null : player.plm.Entity;

                // Ручной переход на этаж грузит сцену лифта напрямую, без
                // ElevatorScreen. В обычной игре именно его StartDelay вызывает
                // BaseGameManager.BeginPlay(), а без экрана timeScale навсегда
                // остаётся нулём. Запускаем игру сами, как только уровень готов.
                if (!paused && !busy && readyToStart && !gameReady && !playStarted && !screenActive &&
                    pitAttempted != pitstop)
                {
                    pitAttempted = pitstop;
                    try
                    {
                        manager.BeginPlay();
                        Debug.Log("[FunCheat] pitstop BeginPlay (no elevator screen)");
                    }
                    catch (Exception ex)
                    {
                        Debug.LogWarning("[FunCheat] pitstop BeginPlay failed: " + ex.Message);
                    }
                }

                // Мягкое восстановление: если мир уже запущен, а timeScale
                // почему-то остался на нуле (например, после меню чита),
                // возвращаем его. До BeginPlay этого не делаем — иначе игрок
                // окажется в полузапущенной сцене без управления.
                if (!paused && Time.timeScale <= 0f && (gameReady || pitAttempted == pitstop))
                {
                    Time.timeScale = 1f;
                }
                if (entity != null && !paused && Time.timeScale > 0f && gameReady)
                {
                    if (entity.Frozen)
                    {
                        entity.SetFrozen(false);
                    }
                    if (entity.InteractionDisabled)
                    {
                        entity.SetInteractionState(true);
                    }
                    if (!entity.Visible)
                    {
                        entity.SetVisible(true);
                    }
                }

                if (!gameReady || Time.timeScale <= 0f)
                {
                    string state = "ts=" + Time.timeScale.ToString("0.##") + " paused=" + paused +
                                   " readyToStart=" + readyToStart + " busy=" + busy +
                                   " screen=" + screenActive + " playStarted=" + playStarted +
                                   " ready=" + gameReady;
                    if (entity != null)
                    {
                        state = state + " frozen=" + entity.Frozen + " interactionOff=" + entity.InteractionDisabled +
                                " visible=" + entity.Visible + " inBounds=" + entity.InBounds;
                    }
                    Debug.Log("[FunCheat] pitstop watch " + state +
                        " | after: ts=" + Time.timeScale.ToString("0.##") +
                        (entity == null ? "" : " frozen=" + entity.Frozen + " interactionOff=" + entity.InteractionDisabled +
                                              " visible=" + entity.Visible) +
                        " manager=" + (manager == null ? "null" : manager.GetType().Name) +
                        " cursor=" + Cursor.lockState);
                }
            }
            catch (Exception)
            {
            }
        }

        public static void Cleanup()
        {
            pendingTarget = null;
            pendingTitle = null;
            floors.Clear();
            elevWatchAttempted = null;
            elevWatchAttemptAt = -1f;
            elevStuckSince = -1f;
        }
    }
}
