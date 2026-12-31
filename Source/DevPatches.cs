using System;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace OpenCodeCheats
{
    // Слой патчей Dev Mode Overlay.
    //
    //  1) CorePatches — подмена сида. Ставятся один раз из CheatPlugin.Awake и висят
    //     всегда, но тело каждого префикса начинается с проверки одного bool и
    //     срабатывает только при загрузке уровня.
    //  2) LogPatches — логгер событий. Ставится при открытии оверлея и ПОЛНОСТЬЮ
    //     снимается при закрытии (UnpatchAll), поэтому при выключенном Dev Mode
    //     перехватов Hear/RandomEvent/UseItem в игре физически нет.
    internal static class DevPatches
    {
        private static Harmony logHarmony;
        private static bool logInstalled;

        // ============================================================ ЯДРО (сид)

        public static void InstallCore(Harmony h)
        {
            // GameLoader.Initialize(int lives)
            TryPatch(h, typeof(GameLoader), "Initialize", new Type[] { typeof(int) }, "Prefix_Init");
            // GameLoader.CheckSeed()
            TryPatch(h, typeof(GameLoader), "CheckSeed", Type.EmptyTypes, "Prefix_CheckSeed");
        }

        private static void TryPatch(Harmony h, Type type, string name, Type[] args, string prefix)
        {
            MethodInfo mi = AccessTools.Method(type, name, args);
            if (mi == null)
            {
                Debug.LogWarning("[Dev] не найден метод " + type.Name + "." + name);
                return;
            }
            HarmonyMethod hm = new HarmonyMethod(typeof(DevPatches), prefix);
            // Ниже дефолтного 400 — сид Dev перебивает сид мультиплеера, если заданы оба.
            hm.priority = 100;
            h.Patch(mi, hm);
        }

        public static void Prefix_Init(GameLoader __instance) { ApplySeed(__instance); }
        public static void Prefix_CheckSeed(GameLoader __instance) { ApplySeed(__instance); }

        private static void ApplySeed(GameLoader gl)
        {
            if (!DevState.SeedApplied) return;      // <-- один bool, нулевые затраты
            gl.useSeed = true;
            gl.seed = DevState.SeedValue;
            DevState.LogLine("seed", "подставлен сид " + DevState.SeedValue);
        }

        // ======================================================= ЛОГГЕР СОБЫТИЙ

        public static void InstallLog(Harmony h)
        {
            if (logInstalled) return;
            logHarmony = h;

            // Baldi.Hear(GameObject, Vector3, int, bool)
            PatchHear(typeof(Baldi),
                new Type[] { typeof(GameObject), typeof(Vector3), typeof(int), typeof(bool) },
                "Prefix_BaldiHear");
            // NPC.Hear(GameObject, Vector3, int) + переопределения в наследниках
            PatchHear(typeof(NPC),
                new Type[] { typeof(GameObject), typeof(Vector3), typeof(int) },
                "Prefix_NpcHear");

            PatchVirtual(typeof(RandomEvent), "Begin", "Prefix_EventBegin");
            PatchVirtual(typeof(RandomEvent), "End", "Prefix_EventEnd");
            PatchVirtual(typeof(ItemManager), "UseItem", "Prefix_UseItem");
            PatchVirtual(typeof(MainGameManager), "LoadNextLevel", "Prefix_LoadNext");
            PatchVirtual(typeof(MainGameManager), "RestartLevel", "Prefix_Restart");

            logInstalled = true;
        }

        public static void UninstallLog()
        {
            if (!logInstalled || logHarmony == null) return;
            try { logHarmony.UnpatchSelf(); }   // инстанс выделен только под логгер
            catch (Exception) { }
            logInstalled = false;
            logHarmony = null;
        }

        // Метод + его переопределения в наследниках (иначе вызов через override
        // не попадёт в лог, если наследник не зовёт base).
        private static void PatchHear(Type declaring, Type[] args, string fullPrefix)
        {
            if (logHarmony == null) return;
            TryOne(AccessTools.Method(declaring, "Hear", args), fullPrefix, "Prefix_HearSimple");

            Type[] types = declaring.Assembly.GetTypes();
            for (int i = 0; i < types.Length; i++)
            {
                Type t = types[i];
                if (t == declaring || !declaring.IsAssignableFrom(t)) continue;
                MethodInfo mi = null;
                try
                {
                    mi = t.GetMethod("Hear", BindingFlags.Instance | BindingFlags.Public |
                                             BindingFlags.NonPublic | BindingFlags.DeclaredOnly,
                        null, args, null);
                }
                catch (Exception) { mi = null; }
                if (mi == null) continue;
                TryOne(mi, fullPrefix, "Prefix_HearSimple");
            }
        }

        private static void PatchVirtual(Type declaring, string method, string prefix)
        {
            if (logHarmony == null) return;
            TryOne(AccessTools.Method(declaring, method, Type.EmptyTypes), prefix, prefix);

            Type[] types = declaring.Assembly.GetTypes();
            for (int i = 0; i < types.Length; i++)
            {
                Type t = types[i];
                if (t == declaring || !declaring.IsAssignableFrom(t)) continue;
                MethodInfo mi = null;
                try
                {
                    mi = t.GetMethod(method, BindingFlags.Instance | BindingFlags.Public |
                                              BindingFlags.NonPublic | BindingFlags.DeclaredOnly,
                        null, Type.EmptyTypes, null);
                }
                catch (Exception) { mi = null; }
                if (mi == null) continue;
                TryOne(mi, prefix, prefix);
            }
        }

        private static void TryOne(MethodInfo mi, string fullPrefix, string simplePrefix)
        {
            if (mi == null || logHarmony == null) return;
            try
            {
                logHarmony.Patch(mi, new HarmonyMethod(typeof(DevPatches), fullPrefix));
                return;
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[Dev] полный префикс " + mi.DeclaringType.Name + "." + mi.Name +
                    " не подошёл (" + ex.Message + "), ставлю упрощённый");
            }
            try
            {
                logHarmony.Patch(mi, new HarmonyMethod(typeof(DevPatches), simplePrefix));
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[Dev] не удалось патчить " + mi.DeclaringType.Name + "." +
                    mi.Name + ": " + ex.Message);
            }
        }

        // ------------------------------------------------------- префиксы лога

        public static void Prefix_BaldiHear(Baldi __instance, GameObject source,
            Vector3 position, int value, bool indicator)
        {
            if (!DevState.Enabled) return;
            DevState.LogLine("Hear", "Baldi val=" + value +
                " src=" + (source != null ? source.name : "null") +
                " pos=" + DevState.V(position) + (indicator ? " [индикатор]" : ""));
        }

        public static void Prefix_NpcHear(NPC __instance, GameObject source,
            Vector3 position, int value)
        {
            if (!DevState.Enabled) return;
            DevState.LogLine("Hear", __instance.name + " val=" + value +
                " src=" + (source != null ? source.name : "null") +
                " pos=" + DevState.V(position));
        }

        // Упрощённый вариант — если полная сигнатура не подошла переопределению.
        public static void Prefix_HearSimple(NPC __instance)
        {
            if (!DevState.Enabled) return;
            DevState.LogLine("Hear", __instance.name + " (override)");
        }

        public static void Prefix_EventBegin(RandomEvent __instance)
        {
            if (!DevState.Enabled) return;
            DevState.LogLine("Event", "Begin " + __instance.Type +
                (__instance.Active ? " (active)" : ""));
        }

        public static void Prefix_EventEnd(RandomEvent __instance)
        {
            if (!DevState.Enabled) return;
            DevState.LogLine("Event", "End " + __instance.Type);
        }

        public static void Prefix_UseItem(ItemManager __instance)
        {
            if (!DevState.Enabled) return;
            string nm = "-";
            ItemObject[] items = __instance.items;
            int sel = __instance.selectedItem;
            if (items != null && sel >= 0 && sel < items.Length && items[sel] != null)
            {
                nm = items[sel].name;
            }
            DevState.LogLine("Item", "UseItem[" + sel + "] " + nm);
        }

        public static void Prefix_LoadNext(MainGameManager __instance)
        {
            if (!DevState.Enabled) return;
            DevState.LogLine("Game", "LoadNextLevel (этаж " + __instance.CurrentLevel + ")");
        }

        public static void Prefix_Restart(MainGameManager __instance)
        {
            if (!DevState.Enabled) return;
            DevState.LogLine("Game", "RestartLevel");
        }
    }
}
