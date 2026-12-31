using System;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace OpenCodeCheats
{
    internal static class GameSyncPatches
    {
        private static bool installed;

        public static void Install(Harmony harmony)
        {
            if (installed || harmony == null) return;
            installed = true;
            TryPatch(harmony, typeof(GameLoader), "Initialize", new Type[] { typeof(int) }, typeof(GameSyncPatches), "GameLoader_Initialize_Prefix", null);
            TryPatch(harmony, typeof(GameLoader), "CheckSeed", Type.EmptyTypes, typeof(GameSyncPatches), "GameLoader_CheckSeed_Prefix", null);

            TryPatch(harmony, typeof(Notebook), "Clicked", new Type[] { typeof(int) }, typeof(GameSyncPatches), "Notebook_Clicked_Prefix", null);
            TryPatch(harmony, typeof(BaseGameManager), "CollectNotebook", new Type[] { typeof(Notebook) }, typeof(GameSyncPatches), null, "BaseGameManager_CollectNotebook_Postfix");

            TryPatch(harmony, typeof(NPC), "Update", Type.EmptyTypes, typeof(GameSyncPatches), "NPC_Update_Prefix", null);

            // Door sync: patch base Door methods
            TryPatch(harmony, typeof(Door), "Open", new Type[] { typeof(bool), typeof(bool) }, typeof(GameSyncPatches), null, "Door_State_Postfix");
            TryPatch(harmony, typeof(Door), "OpenTimed", new Type[] { typeof(float), typeof(bool) }, typeof(GameSyncPatches), null, "Door_State_Postfix");
            TryPatch(harmony, typeof(Door), "Shut", Type.EmptyTypes, typeof(GameSyncPatches), null, "Door_State_Postfix");
            TryPatch(harmony, typeof(Door), "LockTimed", new Type[] { typeof(float) }, typeof(GameSyncPatches), null, "Door_State_Postfix");
            TryPatch(harmony, typeof(Door), "Unlock", Type.EmptyTypes, typeof(GameSyncPatches), null, "Door_State_Postfix");

            // StandardDoor overrides also (they don't always call base in same way)
            TryPatch(harmony, typeof(StandardDoor), "OpenTimed", new Type[] { typeof(float), typeof(bool) }, typeof(GameSyncPatches), null, "Door_State_Postfix");
            TryPatch(harmony, typeof(StandardDoor), "Shut", Type.EmptyTypes, typeof(GameSyncPatches), null, "Door_State_Postfix");
            TryPatch(harmony, typeof(StandardDoor), "Lock", new Type[] { typeof(bool) }, typeof(GameSyncPatches), null, "Door_State_Postfix");
            TryPatch(harmony, typeof(StandardDoor), "Unlock", Type.EmptyTypes, typeof(GameSyncPatches), null, "Door_State_Postfix");

            // Pickup sync
            TryPatch(harmony, typeof(Pickup), "Clicked", new Type[] { typeof(int) }, typeof(GameSyncPatches), null, "Pickup_Clicked_Postfix");
        }

        private static void TryPatch(Harmony harmony, Type targetType, string methodName, Type[] args, Type patchType, string prefix, string postfix)
        {
            try
            {
                MethodInfo original = args == null
                    ? AccessTools.Method(targetType, methodName)
                    : AccessTools.Method(targetType, methodName, args);
                if (original == null)
                {
                    Debug.Log("[FunCheat MP] Patch target not found: " + targetType.Name + "." + methodName);
                    return;
                }
                HarmonyMethod pre = prefix == null ? null : new HarmonyMethod(patchType.GetMethod(prefix, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic));
                HarmonyMethod post = postfix == null ? null : new HarmonyMethod(patchType.GetMethod(postfix, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic));
                harmony.Patch(original, pre, post);
            }
            catch (Exception ex)
            {
                Debug.Log("[FunCheat MP] Patch failed " + targetType.Name + "." + methodName + ": " + ex.Message);
            }
        }

        // ---- Seed ----
        private static void GameLoader_Initialize_Prefix(GameLoader __instance)
        {
            try
            {
                if (!NetworkManager.IsActive) return;
                if (NetworkManager.PendingSeed == 0 && !NetworkManager.PendingStart && NetworkManager.Status != MpStatus.Starting && NetworkManager.Status != MpStatus.InGame) return;
                // If we have a pending multiplayer seed, force it
                if (NetworkManager.PendingSeed != 0)
                {
                    __instance.useSeed = true;
                    __instance.seed = NetworkManager.PendingSeed;
                    Debug.Log("[FunCheat MP] Forced seed " + NetworkManager.PendingSeed);
                }
            }
            catch { }
        }

        private static void GameLoader_CheckSeed_Prefix(GameLoader __instance)
        {
            try
            {
                if (!NetworkManager.IsActive) return;
                if (NetworkManager.PendingSeed == 0) return;
                __instance.useSeed = true;
                __instance.seed = NetworkManager.PendingSeed;
            }
            catch { }
        }

        // ---- Notebooks ----
        private static bool Notebook_Clicked_Prefix(Notebook __instance, int player)
        {
            try
            {
                if (!NetworkManager.IsActive || !NetworkManager.IsConnected) return true;
                if (GameSync.ApplyingRemote) return true;
                if (NetworkManager.IsHost) return true; // host collects normally

                // client: request host to collect this notebook
                int idx = IndexOfNotebook(__instance);
                if (idx >= 0)
                {
                    GameSync.SendNotebookRequest(idx);
                }
                return false; // block local collect; host will broadcast
            }
            catch { return true; }
        }

        private static void BaseGameManager_CollectNotebook_Postfix(BaseGameManager __instance, Notebook notebook)
        {
            try
            {
                if (!NetworkManager.IsActive || !NetworkManager.IsConnected) return;
                if (GameSync.ApplyingRemote) return;
                if (!NetworkManager.IsHost) return;
                int idx = IndexOfNotebook(notebook);
                if (idx >= 0) GameSync.SendNotebookCollected(idx);
            }
            catch { }
        }

        private static int IndexOfNotebook(Notebook nb)
        {
            try
            {
                EnvironmentController ec = CheatState.Ec;
                if (ec == null || ec.notebooks == null || nb == null) return -1;
                for (int i = 0; i < ec.notebooks.Count; i++)
                {
                    if (object.ReferenceEquals(ec.notebooks[i], nb)) return i;
                }
            }
            catch { }
            return -1;
        }

        // ---- NPC authority ----
        private static bool NPC_Update_Prefix(NPC __instance)
        {
            try
            {
                if (!NetworkManager.IsActive || !NetworkManager.IsConnected) return true;
                if (NetworkManager.Status != MpStatus.InGame && NetworkManager.Status != MpStatus.Starting && NetworkManager.Status != MpStatus.Connected) return true;
                // client: freeze local NPC AI, positions are applied by GameSync
                if (NetworkManager.IsClient) return false;
            }
            catch { }
            return true;
        }

        // ---- Doors ----
        private static void Door_State_Postfix(Door __instance)
        {
            try
            {
                if (!NetworkManager.IsActive || !NetworkManager.IsConnected) return;
                if (GameSync.ApplyingRemote) return;
                if (__instance == null) return;
                EnvironmentController ec = CheatState.Ec;
                int idx = GameSync.DoorIndex(ec, __instance);
                if (idx < 0) return;
                GameSync.SendDoorState(idx, __instance.IsOpen, __instance.locked);
                // If client somehow caused this, also request host (host is authority) - but we already sent state.
            }
            catch { }
        }

        // ---- Pickups ----
        private static void Pickup_Clicked_Postfix(Pickup __instance, int player)
        {
            try
            {
                if (!NetworkManager.IsActive || !NetworkManager.IsConnected) return;
                if (GameSync.ApplyingRemote) return;
                if (__instance == null) return;
                // if pickup got collected/disabled, broadcast
                if (!__instance.gameObject.activeInHierarchy)
                {
                    GameSync.SendPickup(__instance);
                }
            }
            catch { }
        }
    }
}
