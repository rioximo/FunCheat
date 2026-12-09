using System;
using System.Collections;
using HarmonyLib;
using UnityEngine;

namespace OpenCodeCheats
{
    // Патчи больше не объявляются атрибутами с typeof(): Compat ищет цели по
    // именам во время загрузки и пропускает те, которых нет в конкретной версии.
    internal static class CheatPatches
    {
        // На F6 подавляем все MIDI-треки основной игры. Играет только
        // embedded AudioSource с вашим Floor6Music.wav.
        public static bool PrefixSecretFloorMusicPlay()
        {
            return !CheatFloors.SuppressNpcs;
        }

        public static bool PrefixSecretFloorMusicStop()
        {
            // StopMidi не трогаем — это позволит custom-треку продолжать играть,
            // а PlayMidi основной игры мы блокируем префиксом ниже.
            return true;
        }

        public static bool PrefixSkipMenu()
        {
            bool menuBlocks = CheatState.MenuOpen;
            return !menuBlocks && !CheatState.FreezePlayer;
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

        // Секретный шестой этаж пустой: не даём игре заспавнить персонажей.
        public static bool PrefixSecretFloorSpawn()
        {
            return !CheatFloors.SuppressNpcs;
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
