using System;
using System.Collections;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace OpenCodeCheats
{
    // Патчи больше не объявляются атрибутами с typeof(): Compat ищет цели по
    // именам во время загрузки и пропускает те, которых нет в конкретной версии.
    internal static class CheatPatches
    {
        private static FieldInfo lifeImagesField;
        private static FieldInfo livesImageField;

        // ElevatorScreen.UpdateLives берёт lifeImages[Lives + 1]. При
        // InfiniteLives (Lives = 99) индекс выходит за пределы массива, из-за
        // чего Start/Update экрана лифта падают и переход на этаж зависает.
        // Повторяем штатное поведение, но ограничиваем индекс длиной массива.
        public static bool PrefixUpdateLives(ElevatorScreen __instance)
        {
            try
            {
                if (__instance == null)
                {
                    return false;
                }
                CoreGameManager core = Singleton<CoreGameManager>.Instance;
                if (core == null)
                {
                    return false;
                }
                if (lifeImagesField == null)
                {
                    lifeImagesField = Compat.ResolveField(typeof(ElevatorScreen), "lifeImages",
                        BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                }
                if (livesImageField == null)
                {
                    livesImageField = Compat.ResolveField(typeof(ElevatorScreen), "livesImage",
                        BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                }
                Sprite[] images = lifeImagesField == null ? null : lifeImagesField.GetValue(__instance) as Sprite[];
                UnityEngine.UI.Image image = livesImageField == null
                    ? null
                    : livesImageField.GetValue(__instance) as UnityEngine.UI.Image;
                if (images == null || images.Length == 0 || image == null)
                {
                    return false;
                }
                int index = core.Lives + 1;
                if (index < 0)
                {
                    index = 0;
                }
                else if (index >= images.Length)
                {
                    index = images.Length - 1;
                }
                image.sprite = images[index];
                return false;
            }
            catch (Exception)
            {
                return false;
            }
        }

        public static bool PrefixSkipMenu(PlayerMovement __instance)
        {
            if (CheatAi.Active && !CheatState.MenuOpen && !CheatState.FreezePlayer)
            {
                CheatAi.ApplyMovement(__instance);
                return false;
            }
            bool menuBlocks = CheatState.MenuOpen;
            return !menuBlocks && !CheatState.FreezePlayer;
        }

        public static void PostfixGameCameraLateUpdate(GameCamera __instance)
        {
            CheatAi.ApplyCamera(__instance);
        }

        // Предметы должны продолжать работать при FreezePlayer: замораживается игрок, а не мир.
        public static bool PrefixSkipMenuOnly()
        {
            return !CheatState.MenuOpen;
        }

        // При открытом меню клики в мир блокируются.
        public static bool PrefixSkipClick()
        {
            return !CheatState.MenuOpen && !CheatState.FreezePlayer;
        }

        public static bool PrefixInfiniteItems()
        {
            return !CheatState.InfiniteItems;
        }

        public static bool PrefixGodMode()
        {
            return !CheatState.GodMode;
        }

        public static bool EventTimerPrefix(ref IEnumerator __result)
        {
            if (CheatState.BlockRandomEvents && !CheatState.ForceEventInProgress)
            {
                __result = EmptyRoutine();
                return false;
            }
            return true;
        }

        public static void EventTimerPostfix(IEnumerator __result, RandomEvent __0)
        {
            CheatEvents.RegisterTimer(__0, __result);
        }

        public static void PostfixSchoolPower(RoomController __instance, bool __0)
        {
            CheatFireAlarm.RequestRefresh();
        }

        public static void PostfixAllLights(EnvironmentController __instance, bool __0)
        {
            CheatFireAlarm.RequestRefresh();
        }

        public static void PostfixFinishLevel(BaseGameManager __instance)
        {
            CheatCredits.OnLevelFinished(__instance);
        }

        // Базовый NRE ItemManager.Update при переходе в лифт-питстоп:
        // подавляем только NullReferenceException, остальные исключения
        // пробрасываем дальше без изменений.
        public static Exception FinalizerItemUpdate(Exception __exception)
        {
            if (__exception is NullReferenceException)
            {
                return null;
            }
            return __exception;
        }

        private static IEnumerator EmptyRoutine()
        {
            yield break;
        }
    }
}
