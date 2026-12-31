using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace OpenCodeCheats
{
    // Состояние Dev Mode Overlay (F4) + кэш рефлексии.
    //
    // ГЛАВНОЕ ПРАВИЛО ПРОИЗВОДИТЕЛЬНОСТИ: пока оверлей закрыт (Enabled == false),
    // CheatPlugin вызывает отсюда ровно одну проверку флага на кадр. Никаких
    // FindObjectOfType, переборов объектов, логирования и отрисовки при выключенном
    // Dev Mode не происходит.
    internal static class DevState
    {
        // ---------------- мастер-флаг ----------------
        public static bool Enabled;
        public static bool CloseRequested;

        public static readonly string[] TabNames =
            { "Телеметрия", "ИИ и звук", "Объекты", "Типы", "Генератор", "Время", "Патчи", "Лог" };
        public static readonly string[] TabDesc =
        {
            "Клетки, координаты, состояние выбранного NPC",
            "Маршруты ИИ, шум, цель Балди, коллайдеры",
            "Иерархия сцены: поиск, компоненты, телепорт",
            "Рефлексия Assembly-CSharp: поля, свойства, методы",
            "Сид уровня, перезапуск этажа, загрузка сцен",
            "timeScale, пауза, шаг на кадр, коллайдеры",
            "Harmony-патчи, FPS, память, состояние сцены",
            "Журнал событий Harmony и консоль BepInEx"
        };
        public static int Tab;

        // ---------------- визуал (тумблеры вкладки "ИИ и звук") ----------------
        public static bool DrawGrid;
        public static bool DrawNav = true;
        public static bool DrawSound = true;
        public static bool DrawColliders;
        public static int SelectedNpc = -1;

        // ---------------- время ----------------
        public static float WantedScale = 1f;
        public static bool PauseRequested;
        public static bool StepRequested;   // запрошен шаг на один кадр
        public static bool StepArmed;       // шаг выполняется в этом кадре
        public static bool OwnsTime;        // оверлей поставил паузу и владеет временем
        public static float SavedTimeScale = 1f;

        // ---------------- подмена сида ----------------
        public static string SeedInput = "";
        public static bool SeedApplied;
        public static int SeedValue;

        // ---------------- кэш сцены (обновляется ТОЛЬКО при Enabled) ----------------
        private const float RefreshInterval = 0.5f;
        private static float cacheTimer;
        private static float colliderTimer;
        private static bool posInited;
        private static Vector3 lastPlayerPos;
        private static float playerSpeed;

        public static GameLoader Gl;
        public static LevelGenerator Lg;
        public static Baldi BaldiRef;
        public static Collider[] Colliders = new Collider[0];

        // ---------------- рефлексия: ищем ОДИН раз в Init ----------------
        public static FieldInfo FSoundLocations;   // Baldi.soundLocations  : Vector3[]
        public static FieldInfo FCurrentSoundVal;  // Baldi.currentSoundVal : int
        public static FieldInfo FNoisePosition;    // EnvironmentController.lastNoisePosition : Vector3
        public static FieldInfo FNavPath;          // Navigator._navMeshPath : NavMeshPath (protected)

        public static readonly List<Type> NpcStateTypes = new List<Type>();
        private static readonly Dictionary<Type, FieldInfo[]> StateFloats =
            new Dictionary<Type, FieldInfo[]>();

        // ---------------- лог ----------------
        public const int LogMax = 300;
        public static readonly List<string> Log = new List<string>();
        public static bool LogScroll = true;

        // Живой журнал BepInEx (LogOutput.log) — читается ТОЛЬКО на вкладке «Лог»
        // при включённом тумблере, раз в 2 секунды. При выключенном Dev Mode
        // файл вообще не открывается.
        public static bool LogBepInEx;
        public static readonly List<string> BepLines = new List<string>();
        private static float bepTimer;
        private static string bepPath;

        // ---------------- инспектор объектов сцены ----------------
        // Один узел иерархии: объект + путь в сцене + кэш компонентов.
        public sealed class ObjNode
        {
            public GameObject go;
            public string path;
            public int depth;
            public float dist;
            public string comps;
        }
        public static readonly List<ObjNode> ObjNodes = new List<ObjNode>();
        public static float ObjTimer;
        public static int ObjFilter;            // 0=все, 1=NPC, 2=предметы, 3=двери, 4=камеры, 5=свет, 6=игрок
        public static string ObjSearch = "";
        public static string ObjSelectedPath = "";

        // ---------------- браузер рефлексии ----------------
        private static Type[] gameTypes;
        private static Type[] allTypes;
        public static bool TypesAllAssemblies;
        public static bool TypeInherited;
        public static string TypeSearch = "";
        public static Type SelectedType;

        // ---------------- Harmony-патчи / производительность ----------------
        public static string[] PatchLines = new string[0];
        private static float patchTimer;
        public static int UnityObjectCount = -1;

        // Дешёвые геттеры: Singleton, а не поиск по сцене.
        public static PlayerManager Player { get { return CheatState.Player; } }
        public static EnvironmentController Ec { get { return CheatState.Ec; } }
        public static float PlayerSpeed { get { return playerSpeed; } }

        public static void Init()
        {
            FSoundLocations = AccessTools.Field(typeof(Baldi), "soundLocations");
            FCurrentSoundVal = AccessTools.Field(typeof(Baldi), "currentSoundVal");
            FNoisePosition = AccessTools.Field(typeof(EnvironmentController), "lastNoisePosition");
            FNavPath = AccessTools.Field(typeof(Navigator), "_navMeshPath");

            // Все состояние NPC, у которых есть конструктор (NPC): их можно создать вручную
            // и принудительно переключить NPC на другое состояние.
            Type[] types = typeof(NPC).Assembly.GetTypes();
            for (int i = 0; i < types.Length; i++)
            {
                Type t = types[i];
                if (t.IsAbstract || !typeof(NpcState).IsAssignableFrom(t)) continue;
                try
                {
                    if (AccessTools.Constructor(t, new Type[] { typeof(NPC) }) == null) continue;
                }
                catch (Exception) { continue; }
                NpcStateTypes.Add(t);
            }
        }

        // ---------------- открытие/закрытие ----------------

        public static void Open()
        {
            Enabled = true;
            CloseRequested = false;
            // Открываем оверлей на паузе: курсор свободен, камера не дёргается,
            // а вкладка «Время» возвращает игру в нужный режим.
            OwnsTime = true;
            SavedTimeScale = Time.timeScale > 0f ? Time.timeScale : 1f;
            WantedScale = SavedTimeScale;
            PauseRequested = true;
            Time.timeScale = 0f;
            LogLine("sys", "Dev Mode включён (F4 — закрыть)");
        }

        public static void Close()
        {
            Enabled = false;
            CloseRequested = false;
            if (OwnsTime)
            {
                float restore = PauseRequested ? SavedTimeScale : WantedScale;
                // Игра сама могла держать timeScale = 0 (лифт, переход между этажами) —
                // возвращаем настоящую паузу только если игра действительно на паузе.
                if (restore <= 0f && !GamePaused()) restore = 1f;
                Time.timeScale = restore;
                OwnsTime = false;
            }
            PauseRequested = false;
            WantedScale = 1f;
            StepRequested = false;
            StepArmed = false;
            // Журнал НЕ очищаем: события остаются между открытиями F4,
            // чистится только кнопкой «Очистить» на вкладке «Лог».
            // Освобождаем ссылки на объекты сцены.
            Gl = null;
            Lg = null;
            BaldiRef = null;
            Colliders = new Collider[0];
        }

        private static bool GamePaused()
        {
            CoreGameManager core = CheatState.Core;
            return core != null && core.Paused;
        }

        // ---------------- кадровая логика (вызывается только при Enabled) ----------------

        public static void Update()
        {
            if (!Enabled) return;
            RefreshCache();
            RefreshColliders();
            RefreshObjects(false);
            RefreshPatchesTimed();
            RefreshBepLog();
            ApplyTime();
        }

        // Шаг на один кадр: время включается на один кадр и гасится в LateUpdate.
        public static void LateStep()
        {
            if (!Enabled || !StepArmed) return;
            StepArmed = false;
            Time.timeScale = 0f;
            PauseRequested = true;
        }

        private static void ApplyTime()
        {
            if (!OwnsTime) return;
            // Пока открыто меню F3, пауза меню сильнее.
            if (CheatState.MenuOpen)
            {
                Time.timeScale = 0f;
                return;
            }
            if (PauseRequested)
            {
                Time.timeScale = 0f;
            }
            else if (StepRequested)
            {
                StepRequested = false;
                StepArmed = true;
                Time.timeScale = WantedScale;
            }
            else
            {
                Time.timeScale = WantedScale;
            }
        }

        private static void RefreshCache()
        {
            cacheTimer -= Time.unscaledDeltaTime;
            bool missing = (Gl == null || Lg == null || BaldiRef == null);
            if (!missing && cacheTimer > 0f) return;
            cacheTimer = RefreshInterval;

            if (Gl == null) Gl = UnityEngine.Object.FindObjectOfType<GameLoader>();
            if (Lg == null) Lg = UnityEngine.Object.FindObjectOfType<LevelGenerator>();
            if (BaldiRef == null) BaldiRef = UnityEngine.Object.FindObjectOfType<Baldi>();

            PlayerManager pm = CheatState.Player;
            if (pm == null) return;
            Vector3 p = pm.transform.position;
            if (!posInited)
            {
                posInited = true;
                lastPlayerPos = p;
                playerSpeed = 0f;
                return;
            }
            float dt = Time.unscaledDeltaTime;
            if (dt > 0.0001f) playerSpeed = Vector3.Distance(p, lastPlayerPos) / dt;
            lastPlayerPos = p;
        }

        // Список коллайдеров нужен только при включённом тумблере.
        private static void RefreshColliders()
        {
            if (!DrawColliders) return;
            colliderTimer -= Time.unscaledDeltaTime;
            if (colliderTimer > 0f) return;
            colliderTimer = 0.5f;
            Colliders = UnityEngine.Object.FindObjectsOfType<Collider>();
        }

        // Ищем BepInEx/LogOutput.log кросс-платформенно.
        //  Windows/Linux: dataPath = <корень игры>/<Имя>_Data, родитель = корень.
        //  macOS: dataPath лежит внутри <Игра>.app/Contents/..., а папка BepInEx
        //  у macOS-сборки BepInEx располагается рядом с .app, поэтому поднимаемся
        //  вверх по дереву до 6 уровней и проверяем каждый предок.
        private static string FindBepInExLog()
        {
            const string rel = "BepInEx/LogOutput.log";
            try
            {
                string dataPath = Application.dataPath;
                DirectoryInfo dir = new DirectoryInfo(dataPath);
                for (int up = 0; up < 7 && dir != null; up++)
                {
                    string candidate = System.IO.Path.Combine(dir.FullName,
                        "BepInEx", "LogOutput.log");
                    if (File.Exists(candidate)) return candidate;
                    dir = dir.Parent;
                }

                // Запуск через run_bepinex.sh / из корня игры: текущая папка — корень.
                string cwd = Directory.GetCurrentDirectory();
                if (!string.IsNullOrEmpty(cwd))
                {
                    string candidate = System.IO.Path.Combine(cwd, "BepInEx", "LogOutput.log");
                    if (File.Exists(candidate)) return candidate;
                }
            }
            catch { }
            // Возвращаем ожидаемый путь по старой схеме — в сообщении «не найден»
            // будет хотя бы понятно, куда смотрел чит.
            try
            {
                string root = System.IO.Path.GetDirectoryName(Application.dataPath);
                return System.IO.Path.Combine(root, "BepInEx", "LogOutput.log");
            }
            catch
            {
                return rel;
            }
        }

        // Журнал BepInEx: читаем только когда вкладка «Лог» открыта и тумблер
        // включён, не чаще раза в 2 секунды (файл может быть большим).
        private static void RefreshBepLog()
        {
            if (Tab != 7 || !LogBepInEx)
            {
                BepLines.Clear();
                return;
            }
            bepTimer -= Time.unscaledDeltaTime;
            if (bepTimer > 0f && BepLines.Count > 0) return;
            bepTimer = 2f;

            try
            {
                if (bepPath == null)
                {
                    bepPath = FindBepInExLog();
                }
                if (!File.Exists(bepPath))
                {
                    BepLines.Clear();
                    BepLines.Add("не найден: " + bepPath);
                    return;
                }
                // File.ReadAllLines открывает файл с FileShare.Read и конфликтует
                // с пишущим держателем (BepInEx). FileShare.ReadWrite снимает это.
                List<string> lines = new List<string>();
                using (FileStream fs = new FileStream(bepPath, FileMode.Open,
                    FileAccess.Read, FileShare.ReadWrite))
                using (StreamReader sr = new StreamReader(fs))
                {
                    string line;
                    while ((line = sr.ReadLine()) != null) lines.Add(line);
                }
                int from = Mathf.Max(0, lines.Count - 400);
                BepLines.Clear();
                for (int i = from; i < lines.Count; i++) BepLines.Add(lines[i]);
            }
            catch (Exception e)
            {
                BepLines.Clear();
                BepLines.Add("ошибка чтения: " + e.Message);
            }
        }

        // ================= ИНСПЕКТОР ОБЪЕКТОВ =================

        // Обновление иерархии сцены. При force=true — без учёта таймера
        // (кнопка «Обновить»). Вне вкладки «Объекты» список не строится.
        public static void RefreshObjects(bool force)
        {
            if (Tab != 2) return;
            if (!force)
            {
                ObjTimer -= Time.unscaledDeltaTime;
                if (ObjTimer > 0f) return;
            }
            ObjTimer = 1.0f;
            ObjNodes.Clear();

            PlayerManager pm = CheatState.Player;
            Vector3 pp = pm != null ? pm.transform.position : Vector3.zero;
            try
            {
                UnityEngine.SceneManagement.Scene scene =
                    UnityEngine.SceneManagement.SceneManager.GetActiveScene();
                GameObject[] roots = scene.GetRootGameObjects();
                for (int i = 0; i < roots.Length; i++)
                {
                    if (roots[i] != null) WalkObject(roots[i].transform, 0, "", pp);
                }
            }
            catch (Exception e)
            {
                LogLine("obj", "ошибка обхода сцены: " + e.Message);
            }
        }

        private static void WalkObject(Transform t, int depth, string parentPath, Vector3 pp)
        {
            if (t == null || ObjNodes.Count >= 700) return;
            GameObject go = t.gameObject;
            string path = parentPath.Length == 0 ? go.name : parentPath + "/" + go.name;

            string comps = "";
            try
            {
                Component[] cs = go.GetComponents<Component>();
                List<string> names = new List<string>();
                for (int i = 0; i < cs.Length && names.Count < 6; i++)
                {
                    if (cs[i] == null) continue;
                    string n = cs[i].GetType().Name;
                    if (n == "Transform" || n == "RectTransform") continue;
                    names.Add(n);
                }
                comps = string.Join(", ", names.ToArray());
            }
            catch (Exception) { }

            float d = 0f;
            try { d = Vector3.Distance(pp, t.position); } catch (Exception) { }

            ObjNodes.Add(new ObjNode { go = go, path = path, depth = depth, dist = d, comps = comps });

            for (int i = 0; i < t.childCount; i++)
            {
                WalkObject(t.GetChild(i), depth + 1, path, pp);
            }
        }

        // Быстрая фильтрация по категориям: смотрим и на компоненты, и на имя.
        public static bool ObjMatchesFilter(ObjNode n)
        {
            if (ObjFilter == 0 || n == null) return true;
            string c = n.comps ?? "";
            string nm = n.path ?? "";
            switch (ObjFilter)
            {
                case 1:
                    return c.IndexOf("NPC", StringComparison.OrdinalIgnoreCase) >= 0 ||
                           nm.IndexOf("Baldi", StringComparison.OrdinalIgnoreCase) >= 0;
                case 2:
                    return c.IndexOf("Item", StringComparison.OrdinalIgnoreCase) >= 0 ||
                           nm.IndexOf("Pickup", StringComparison.OrdinalIgnoreCase) >= 0 ||
                           nm.IndexOf("Item", StringComparison.OrdinalIgnoreCase) >= 0;
                case 3:
                    return c.IndexOf("Door", StringComparison.OrdinalIgnoreCase) >= 0 ||
                           nm.IndexOf("Door", StringComparison.OrdinalIgnoreCase) >= 0;
                case 4:
                    return c.IndexOf("Camera", StringComparison.OrdinalIgnoreCase) >= 0;
                case 5:
                    return c.IndexOf("Light", StringComparison.OrdinalIgnoreCase) >= 0;
                case 6:
                    return c.IndexOf("Player", StringComparison.OrdinalIgnoreCase) >= 0;
            }
            return true;
        }

        // ================= БРАУЗЕР ТИПОВ =================

        public static Type[] GetGameTypes()
        {
            if (gameTypes == null)
            {
                try { gameTypes = typeof(NPC).Assembly.GetTypes(); }
                catch (ReflectionTypeLoadException ex)
                {
                    List<Type> ok = new List<Type>();
                    if (ex.Types != null)
                        for (int i = 0; i < ex.Types.Length; i++)
                            if (ex.Types[i] != null) ok.Add(ex.Types[i]);
                    gameTypes = ok.ToArray();
                }
            }
            return gameTypes;
        }

        public static Type[] GetAllTypes()
        {
            if (allTypes == null)
            {
                List<Type> list = new List<Type>();
                Assembly[] asms = AppDomain.CurrentDomain.GetAssemblies();
                for (int a = 0; a < asms.Length; a++)
                {
                    Type[] ts = null;
                    try { ts = asms[a].GetTypes(); }
                    catch (ReflectionTypeLoadException ex) { ts = ex.Types; }
                    catch (Exception) { ts = null; }
                    if (ts == null) continue;
                    for (int i = 0; i < ts.Length; i++)
                        if (ts[i] != null) list.Add(ts[i]);
                }
                allTypes = list.ToArray();
            }
            return allTypes;
        }

        // ================= HARMONY-ПАТЧИ =================

        private static void RefreshPatchesTimed()
        {
            if (Tab != 6) return;
            patchTimer -= Time.unscaledDeltaTime;
            if (patchTimer > 0f && PatchLines.Length > 0) return;
            patchTimer = 2.0f;
            RefreshPatches();
        }

        // Снимок всех методов, у которых есть Harmony-патчи (любого мода).
        public static void RefreshPatches()
        {
            List<string> lines = new List<string>();
            try
            {
                IEnumerable<MethodBase> methods = HarmonyLib.Harmony.GetAllPatchedMethods();
                foreach (MethodBase m in methods)
                {
                    if (m == null || m.DeclaringType == null) continue;
                    string owners = "";
                    int pre = 0, post = 0, tra = 0, fin = 0;
                    try
                    {
                        HarmonyLib.Patches pi = HarmonyLib.Harmony.GetPatchInfo(m);
                        if (pi != null)
                        {
                            pre = pi.Prefixes != null ? pi.Prefixes.Count : 0;
                            post = pi.Postfixes != null ? pi.Postfixes.Count : 0;
                            tra = pi.Transpilers != null ? pi.Transpilers.Count : 0;
                            fin = pi.Finalizers != null ? pi.Finalizers.Count : 0;
                            List<string> ow = new List<string>();
                            AddOwners(ow, pi.Prefixes);
                            AddOwners(ow, pi.Postfixes);
                            AddOwners(ow, pi.Transpilers);
                            AddOwners(ow, pi.Finalizers);
                            owners = string.Join(",", ow.ToArray());
                        }
                    }
                    catch (Exception) { }
                    lines.Add(m.DeclaringType.Name + "::" + m.Name +
                        "   P" + pre + " Q" + post + " T" + tra + " F" + fin +
                        (owners.Length > 0 ? "   [" + owners + "]" : ""));
                    if (lines.Count >= 250) break;
                }
            }
            catch (Exception e)
            {
                lines.Add("ошибка получения патчей: " + e.Message);
            }
            PatchLines = lines.ToArray();
        }

        private static void AddOwners(List<string> output, IEnumerable<HarmonyLib.Patch> patches)
        {
            if (patches == null) return;
            foreach (HarmonyLib.Patch p in patches)
            {
                if (p == null || string.IsNullOrEmpty(p.owner)) continue;
                if (!output.Contains(p.owner)) output.Add(p.owner);
            }
        }

        // ---------------- лог ----------------

        public static void LogLine(string tag, string text)
        {
            if (!Enabled) return;
            Log.Add(Time.realtimeSinceStartup.ToString("0.0") + " [" + tag + "] " + text);
            while (Log.Count > LogMax) Log.RemoveAt(0);
        }

        public static void ClearLog()
        {
            Log.Clear();
        }

        // ---------------- хелперы ----------------

        public static string V(Vector3 v)
        {
            return "(" + v.x.ToString("0.0") + ", " + v.y.ToString("0.0") + ", " + v.z.ToString("0.0") + ")";
        }

        public static Cell SafeCell(EnvironmentController ec, Vector3 world)
        {
            if (ec == null) return null;
            try { return ec.CellFromPosition(world); }
            catch (Exception) { return null; }   // вне карты / карта ещё не сгенерирована
        }

        // Приватные float-таймеры текущего состояния NPC: универсальный инспектор
        // вместо хардкода имён вроде slapTime/cooldown.
        public static FieldInfo[] FloatsOf(Type t)
        {
            FieldInfo[] arr;
            if (StateFloats.TryGetValue(t, out arr)) return arr;
            List<FieldInfo> tmp = new List<FieldInfo>();
            FieldInfo[] all = t.GetFields(BindingFlags.Instance | BindingFlags.Public |
                                          BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
            for (int i = 0; i < all.Length; i++)
                if (all[i].FieldType == typeof(float)) tmp.Add(all[i]);
            arr = tmp.ToArray();
            StateFloats[t] = arr;
            return arr;
        }

        // Принудительное переключение NPC на следующее доступное состояние.
        public static void CycleState(NPC npc)
        {
            if (npc == null || NpcStateTypes.Count == 0) return;
            NpcStateMachine sm = npc.behaviorStateMachine;
            if (sm == null || sm.currentState == null) return;

            Type cur = sm.currentState.GetType();
            int idx = NpcStateTypes.IndexOf(cur);
            for (int step = 1; step <= NpcStateTypes.Count; step++)
            {
                Type t = NpcStateTypes[(idx + step) % NpcStateTypes.Count];
                if (t == cur) continue;
                try
                {
                    NpcState ns = (NpcState)Activator.CreateInstance(t, new object[] { npc });
                    sm.ChangeState(ns);
                    LogLine("ai", npc.name + " -> " + t.Name);
                    return;
                }
                catch (Exception) { /* состоянию не подходит такой аргумент — пробуем следующее */ }
            }
        }
    }
}
