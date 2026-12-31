using System;
using BepInEx;
using HarmonyLib;
using UnityEngine;

namespace OpenCodeCheats
{
    [BepInPlugin(CheatState.Guid, CheatState.Name, CheatState.Version)]
    [BepInDependency("mtm101.rulerp.bbplus.baldidevapi", BepInDependency.DependencyFlags.HardDependency)]
    public class CheatPlugin : BaseUnityPlugin
    {
        private Harmony harmony;
        private static Harmony devLogHarmony;
        private bool pausedByMenu;
        private float savedTimeScale = 1f;
        private bool f3WasDown;
        private bool f4WasDown;
        private readonly bool[] digitWasDown = new bool[CheatUI.TabNames.Length];
        private bool savedDisablePause;
        private bool disablePauseSaved;
        private CoreGameManager pausedCore;
        private float lastErrorLogTime = float.NegativeInfinity;

        private void Awake()
        {
            CheatUI.Init();
            CheatActions.LoadPrefs();
            CheatLore.Init();
            CheatHunt.Init();

            harmony = new Harmony(CheatState.Guid);
            try
            {
                Compat.InstallPatches(harmony);
            }
            catch (Exception ex)
            {
                Logger.LogWarning("Compat patch warning: " + ex.Message);
            }
            try
            {
                GameSyncPatches.Install(harmony);
            }
            catch (Exception ex)
            {
                Logger.LogWarning("MP patch warning: " + ex.Message);
            }

            try
            {
                // Dev Mode Overlay (F4): ядро патчей (подмена сида) ставим сразу,
                // а логгер событий ставится/снимается вместе с открытием оверлея.
                DevState.Init();
                DevPatches.InstallCore(harmony);
                devLogHarmony = new Harmony(CheatState.Guid + ".devlog");
            }
            catch (Exception ex)
            {
                Logger.LogWarning("Dev patch warning: " + ex.Message);
            }

            if (!Compat.VersionSupported)
            {
                Logger.LogInfo("Game version " + Compat.GameVersion + " is older than 0.14; some cheats may not work.");
            }
            Logger.LogInfo("FunCheat " + CheatState.Version + " on " + Compat.Report() +
                           " | platform=" + Application.platform +
                           " | os=" + Environment.OSVersion.Platform + ". Press F3.");
        }

        private void Update()
        {
            try
            {
                CheatMusic.Update();
                NetworkManager.Update();
                GameSync.Update();
                if (CheatState.CloseRequested)
                {
                    CheatState.CloseRequested = false;
                    if (CheatState.MenuOpen)
                    {
                        CloseMenu();
                    }
                }

                if (Application.isFocused && NativeInput.LegacyKeyDown(KeyCode.Escape))
                {
                    CheatUI.ClearFocus();
                }

                for (int t = 0; t < CheatUI.TabNames.Length; t++)
                {
                    // Клавиши 1..9 открывают вкладки 0..8; 10-ю вкладку — клавиша 0.
                    int vk = (t == 9) ? 0x30 : (0x31 + t);
                    bool down = NativeInput.IsDown(vk);
                    if (down && !digitWasDown[t] && CheatState.MenuOpen && Application.isFocused &&
                        GUIUtility.keyboardControl == 0)
                    {
                        CheatUI.ClearInput();
                        CheatUI.Tab = t;
                    }
                    digitWasDown[t] = down;
                }

                // Игра может переблокировать курсор уже после открытия меню.
                if (CheatState.MenuOpen && Cursor.lockState != CursorLockMode.None)
                {
                    ApplyCursor(false);
                }
                // Один(level-triggered) источник F3: не обновляем защёлку без фокуса,
                // иначе удержание клавиши при переключении окна закрывает меню повторно.
                bool f3Down = NativeInput.IsDown(0x72) || NativeInput.LegacyKey(KeyCode.F3);
                if (Application.isFocused)
                {
                    if (f3Down && !f3WasDown)
                    {
                        ToggleMenu();
                    }
                    f3WasDown = f3Down;
                }

                // F4 — Dev Mode Overlay. При закрытом оверлее это ровно один опрос
                // клавиши плюс одна проверка флага дальше по Update.
                bool f4Down = NativeInput.IsDown(0x73) || NativeInput.LegacyKey(KeyCode.F4);
                if (Application.isFocused)
                {
                    if (f4Down && !f4WasDown && GUIUtility.keyboardControl == 0)
                    {
                        ToggleDevOverlay();
                    }
                    f4WasDown = f4Down;
                }

                if (CheatState.MenuOpen && CheatState.Player != null)
                {
                    if (!pausedByMenu)
                    {
                        PauseForMenu();
                    }
                }

                if (CheatState.MenuOpen && pausedByMenu && Time.timeScale != 0f)
                {
                    Time.timeScale = 0f;
                }

                CheatMinimap.Update();
                CheatActions.Apply();
                CheatActions.LateApply();
                CheatFloors.Update();
                // Язык чита переводит только интерфейс FunCheat. Тексты игры,
                // постеры и кнопочные текстуры не трогаем, озвучку не меняем.
                CheatNpcDrag.Update();
                CheatActions.UpdateNpcMapIcons();
                CheatLore.Update();
                CheatHunt.Update();
                CheatUI.UpdateToasts();

                // Dev Mode: клавиши вкладок, кэш сцены, коллайдеры и масштаб времени.
                // Стоит в конце Update, чтобы курсор и время Dev перебивали
                // остальные читы (CheatNpcDrag заново лочит курсор в своём Update).
                if (DevState.Enabled)
                {
                    DevOverlay.HandleKeys();
                    DevState.Update();
                    if (!CheatState.MenuOpen)
                    {
                        FreeDevCursor();
                    }
                }
            }
            catch (Exception ex)
            {
                LogError("Update", ex);
            }
        }

        private void LateUpdate()
        {
            try
            {
                CheatFloors.LateUpdate();
                CheatHunt.LateUpdate();
                if (DevState.Enabled)
                {
                    DevState.LateStep();   // гасим время после «шага на кадр»
                    if (!CheatState.MenuOpen)
                    {
                        FreeDevCursor();   // игра могла залочить курсор в LateUpdate
                    }
                }
            }
            catch (Exception)
            {
            }
        }

        private void OnGUI()
        {
            try
            {
                if (CheatState.MenuOpen || DevState.Enabled)
                {
                    // Меню F3 и Dev Mode используют один и тот же рендер чита:
                    // при открытом Dev рисуется dev-экран (ветка внутри Draw).
                    CheatUI.Draw();
                }
                CheatUI.DrawMarkers();
                CheatUI.DrawToasts();
                CheatUI.DrawWatermark();
                CheatLore.Draw();
                CheatHunt.Draw();
                CheatMinimap.Draw();
                if (DevState.Enabled && DevState.CloseRequested)
                {
                    DevState.CloseRequested = false;
                    ToggleDevOverlay();
                }
            }
            catch (Exception ex)
            {
                LogError("OnGUI", ex);
            }
        }

        private void LogError(string where, Exception ex)
        {
            if (Time.unscaledTime - lastErrorLogTime < 2f)
            {
                return;
            }
            lastErrorLogTime = Time.unscaledTime;
            Logger.LogError(where + " error: " + ex.Message);
        }

        private void ToggleMenu()
        {
            CheatState.MenuOpen = !CheatState.MenuOpen;
            CheatUI.PendingAction = null;
            CheatUI.PendingText = null;
            CheatUI.HoverTip = "";

            bool gameActive = CheatState.Player != null;

            if (CheatState.MenuOpen)
            {
                // Меню F3 и Dev Mode (F4) не показываем одновременно:
                // при открытии меню оверлей F4 закрывается.
                if (DevState.Enabled)
                {
                    try { DevPatches.UninstallLog(); } catch (Exception) { }
                    DevState.Close();
                }
                CheatUI.ResetAnim();
                if (gameActive)
                {
                    PauseForMenu();
                }
                else
                {
                    pausedByMenu = false;
                }
                ApplyCursor(false);
            }
            else
            {
                CloseMenu();
            }
        }

        // F4: открытие/закрытие Dev Mode.
        private void ToggleDevOverlay()
        {
            if (!DevState.Enabled)
            {
                // Dev Mode и меню F3 взаимоисключающие.
                if (CheatState.MenuOpen)
                {
                    CloseMenu();
                }
                DevState.Open();
                // Курсор освобождаем: панель должна быть кликабельной.
                if (!CheatState.MenuOpen)
                {
                    UnlockGameCursor();
                }
                try
                {
                    // Логгер событий ставим только на время открытого оверлея.
                    DevPatches.InstallLog(devLogHarmony);
                }
                catch (Exception ex)
                {
                    Debug.LogWarning("Dev log patch warning: " + ex.Message);
                }
            }
            else
            {
                try { DevPatches.UninstallLog(); } catch (Exception) { }
                DevState.Close();
                if (!CheatState.MenuOpen && CheatState.Player != null)
                {
                    LockGameCursor();
                }
            }
        }

        private void PauseForMenu()
        {
            if (pausedByMenu)
            {
                return;
            }
            savedTimeScale = Time.timeScale;
            pausedCore = CheatState.Core;
            if (pausedCore != null)
            {
                savedDisablePause = pausedCore.disablePause;
                disablePauseSaved = true;
                pausedCore.disablePause = true;
            }
            pausedByMenu = true;
            Time.timeScale = 0f;
            // Уровень мог заблокировать курсор уже после открытия меню.
            ApplyCursor(false);
        }

        private void CloseMenu()
        {
            CheatState.MenuOpen = false;
            CheatState.CloseRequested = false;
            CheatUI.ResetAnim();
            CheatUI.PendingAction = null;
            CheatUI.PendingText = null;
            CheatUI.HoverTip = "";

            bool gameActive = CheatState.Player != null;
            bool wasPaused = pausedByMenu && savedTimeScale <= 0f;
            if (pausedByMenu)
            {
                float restore = savedTimeScale;
                // Меню могли открыть в момент, когда игра сама держала
                // timeScale = 0 (экран лифта, переход между этажами). После
                // смены сцены возвращать этот старый 0 нельзя: новая сцена уже
                // запустилась, и игра «зависает» - персонаж не ходит.
                // Возвращаем 0 только если пауза игры действительно активна.
                if (restore <= 0f && !GamePaused())
                {
                    restore = 1f;
                }
                Time.timeScale = restore;
                wasPaused = restore <= 0f;
                pausedByMenu = false;
            }
            if (disablePauseSaved)
            {
                if (pausedCore != null)
                {
                    pausedCore.disablePause = savedDisablePause;
                }
                disablePauseSaved = false;
                pausedCore = null;
            }
            ApplyCursor(gameActive && !wasPaused);
            // Не пишем хардкод-дефолты в префы, если пользователь ничего не менял
            // и игра ещё не захватила настоящие значения.
            if (CheatState.SettingsTouched || CheatState.DefaultsCaptured)
            {
                CheatActions.SavePrefs();
            }
        }

        public static void UnlockGameCursor()
        {
            ApplyCursor(false);
        }

        // Dev Mode: курсор обязан быть свободным, иначе клики по панели F4
        // не доходят до IMGUI (захваченный курсор замирает в центре экрана).
        // Вызывается в конце Update/LateUpdate, то есть после читов и игры.
        internal static void FreeDevCursor()
        {
            if (Cursor.lockState != CursorLockMode.None || !Cursor.visible)
            {
                // ApplyCursor(false) снимает захват и у CursorManager, и у Cursor:
                // иначе игра считает курсор занятым и возвращает лок на следующем кадре.
                ApplyCursor(false);
            }
        }

        public static void LockGameCursor()
        {
            ApplyCursor(true);
        }

        public static void RelockGameCursor()
        {
            LockGameCursor();
        }

        private static bool GamePaused()
        {
            try
            {
                CoreGameManager core = CheatState.Core;
                if (core == null)
                {
                    return false;
                }
                return core.Paused;
            }
            catch (Exception)
            {
                return false;
            }
        }

        private static void ApplyCursor(bool lockCursor)
        {            CursorManager cursorManager = Singleton<CursorManager>.Instance;
            if (cursorManager != null)
            {
                if (lockCursor)
                {
                    cursorManager.LockCursor();
                }
                else
                {
                    cursorManager.UnlockCursor();
                }
                // LockCursor/UnlockCursor ничего не делают при controlEnabled == false.
                cursorManager.cursorLocked = lockCursor;
            }
            Cursor.lockState = lockCursor ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !lockCursor;
        }

        private void OnDestroy()
        {
            // Dev Mode: снимаем логгер и возвращаем время/курсор.
            try { DevPatches.UninstallLog(); } catch (Exception) { }
            if (DevState.Enabled)
            {
                DevState.Close();
            }
            try { NetworkManager.Disconnect(true); } catch { }
            try { GameSync.Reset(); } catch { }
            CheatFloors.Cleanup();
            CheatNpcDrag.Cancel();
            CheatMusic.Cleanup();
            CheatMinimap.Cleanup();
            CheatLore.Cleanup();
            CheatHunt.Cleanup();
            CheatActions.ResetTimeModifiers();
            if (CheatState.MenuOpen)
            {
                bool gameActive = CheatState.Player != null;
                bool wasPaused = pausedByMenu && savedTimeScale <= 0f;
                ApplyCursor(gameActive && !wasPaused);
            }
            if (pausedByMenu)
            {
                Time.timeScale = savedTimeScale;
                pausedByMenu = false;
            }
            if (disablePauseSaved)
            {
                if (pausedCore != null)
                {
                    pausedCore.disablePause = savedDisablePause;
                }
                disablePauseSaved = false;
                pausedCore = null;
            }
            if (CheatState.SettingsTouched || CheatState.DefaultsCaptured)
            {
                CheatActions.SavePrefs();
            }
            if (harmony != null)
            {
                harmony.UnpatchSelf();
            }
        }
    }
}
