using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace OpenCodeCheats
{
    // Дополнительные вкладки Dev Mode (F4):
    //   «Объекты» — инспектор иерархии сцены,
    //   «Типы»    — браузер рефлексии Assembly-CSharp,
    //   «Патчи»   — монитор Harmony-патчей и производительности.
    // Класс — продолжение DevOverlay (partial), поэтому видит его стили и Row().
    internal static partial class DevOverlay
    {
        // ============================================================ ОБЪЕКТЫ

        private static void TabObjects()
        {
            CheatUI.Section("ИЕРАРХИЯ СЦЕНЫ");
            CheatUI.Search("Поиск по имени или пути объекта…", DevState.ObjSearch, 3101,
                delegate(string v) { DevState.ObjSearch = v; });

            // Быстрые категории.
            string[] filters = { "Все", "NPC", "Предметы", "Двери", "Камеры", "Свет", "Игрок" };
            float fw = (CheatUI.cw - 6f * (filters.Length - 1)) / filters.Length;
            GUILayout.BeginHorizontal();
            for (int i = 0; i < filters.Length; i++)
            {
                if (CheatUI.Btn(filters[i], fw, 24f, false, DevState.ObjFilter == i) &&
                    DevState.ObjFilter != i)
                {
                    DevState.ObjFilter = i;
                }
                if (i < filters.Length - 1) GUILayout.Space(6f);
            }
            GUILayout.EndHorizontal();
            GUILayout.Space(3f);

            GUILayout.BeginHorizontal();
            if (CheatUI.Btn("Обновить", 104f, 26f, false, false))
            {
                DevState.RefreshObjects(true);
            }
            GUILayout.Space(6f);
            if (CheatUI.Btn("Дамп в файл", 120f, 26f, false, false))
            {
                DumpHierarchy();
            }
            GUILayout.FlexibleSpace();
            GUILayout.Label("в сцене: " + DevState.ObjNodes.Count, hintStyle);
            GUILayout.EndHorizontal();
            GUILayout.Space(3f);

            // Детали выбранного объекта — СРАЗУ над списком, чтобы не нужно
            // было прокручивать длинный список вниз после клика.
            DrawObjectDetails();

            if (DevState.ObjNodes.Count == 0)
            {
                CheatUI.Small("Список пуст: зайдите в игру и нажмите «Обновить». " +
                    "Иерархия строится из корней активной сцены (до 700 узлов).");
                return;
            }

            string q = DevState.ObjSearch == null ? "" : DevState.ObjSearch.Trim().ToLowerInvariant();
            int shown = 0;
            for (int i = 0; i < DevState.ObjNodes.Count; i++)
            {
                DevState.ObjNode n = DevState.ObjNodes[i];
                if (n == null || n.go == null) continue;
                if (!DevState.ObjMatchesFilter(n)) continue;
                if (q.Length > 0 && (n.path == null || n.path.ToLowerInvariant().IndexOf(q) < 0)) continue;
                if (shown >= 160) break;
                shown++;

                string indent = n.depth > 0 ? new string(' ', Math.Min(n.depth, 10) * 2) : "";
                string label = indent + n.go.name + "   · " + n.dist.ToString("0") + " м";
                bool selected = DevState.ObjSelectedPath == n.path;
                if (CheatUI.Btn(label, CheatUI.cw, 22f, false, selected) && !selected)
                {
                    DevState.ObjSelectedPath = n.path;
                    Scroll = Vector2.zero;   // к деталям над списком
                    DevState.LogLine("obj", "выбран " + n.path);
                }
            }

            if (shown == 0) CheatUI.Small("По запросу ничего не найдено.");
            else if (shown >= 160) CheatUI.Small("Показаны первые 160 — уточните поиск или фильтр.");
        }

        private static DevState.ObjNode FindSelectedNode()
        {
            for (int i = 0; i < DevState.ObjNodes.Count; i++)
            {
                DevState.ObjNode n = DevState.ObjNodes[i];
                if (n != null && n.path == DevState.ObjSelectedPath) return n;
            }
            return null;
        }

        private static void DrawObjectDetails()
        {
            DevState.ObjNode sel = FindSelectedNode();
            if (sel == null || sel.go == null) return;
            GameObject g = sel.go;

            CheatUI.Section("ВЫБРАННЫЙ ОБЪЕКТ");
            CheatUI.Small(sel.path);
            CheatUI.Stat("Активен в сцене", g.activeInHierarchy ? "да" : "нет");
            CheatUI.Stat("Позиция", DevState.V(g.transform.position));
            Vector3 e = g.transform.eulerAngles;
            CheatUI.Stat("Поворот", e.x.ToString("0") + "; " + e.y.ToString("0") + "; " + e.z.ToString("0"));
            CheatUI.Stat("Масштаб", g.transform.localScale.x.ToString("0.00") + "; " +
                g.transform.localScale.y.ToString("0.00") + "; " +
                g.transform.localScale.z.ToString("0.00"));
            CheatUI.Small("Компоненты: " + (string.IsNullOrEmpty(sel.comps) ? "—" : sel.comps));

            Row("ТП игрока сюда", "Объект к игроку", false, true,
                delegate()
                {
                    PlayerManager pm = DevState.Player;
                    if (pm == null) { CheatUI.Notify("Нет игрока", CheatUI.Warning); return; }
                    Vector3 p = g.transform.position + Vector3.up * 0.5f;
                    pm.transform.position = p;
                    DevState.LogLine("tp", "игрок -> " + sel.path + " " + DevState.V(p));
                    CheatUI.Notify("Игрок перемещён к " + g.name);
                },
                delegate()
                {
                    PlayerManager pm = DevState.Player;
                    if (pm == null) { CheatUI.Notify("Нет игрока", CheatUI.Warning); return; }
                    g.transform.position = pm.transform.position;
                    DevState.LogLine("tp", sel.path + " -> игрок");
                    CheatUI.Notify("Объект перемещён к игроку");
                });

            Row(g.activeSelf ? "Выключить объект" : "Включить объект", "Копировать путь",
                g.activeSelf, false,
                delegate()
                {
                    try
                    {
                        g.SetActive(!g.activeSelf);
                        DevState.LogLine("obj", g.name + " active=" + g.activeSelf);
                    }
                    catch (Exception ex) { CheatUI.Notify("Ошибка: " + ex.Message, CheatUI.Danger); }
                },
                delegate()
                {
                    try
                    {
                        GUIUtility.systemCopyBuffer = sel.path;
                        CheatUI.Notify("Путь скопирован");
                    }
                    catch (Exception) { }
                });

            CheatUI.Small("Для NPC перемещение transform может быть перезаписано навигацией — " +
                "используйте вкладку «Телеметрия» (сброс цели) или заморозку NPC в чите.");
        }

        private static void DumpHierarchy()
        {
            try
            {
                if (DevState.ObjNodes.Count == 0) DevState.RefreshObjects(true);
                string path = Path.Combine(Application.persistentDataPath, "FunCheat_hierarchy.txt");
                List<string> lines = new List<string>();
                lines.Add("# FunCheat hierarchy dump  " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
                lines.Add("# scene: " + SceneManager.GetActiveScene().name);
                for (int i = 0; i < DevState.ObjNodes.Count; i++)
                {
                    DevState.ObjNode n = DevState.ObjNodes[i];
                    if (n == null) continue;
                    lines.Add(new string(' ', Math.Min(n.depth, 20) * 2) + n.path +
                        "   [" + n.comps + "]");
                }
                File.WriteAllLines(path, lines.ToArray());
                DevState.LogLine("obj", "дамп иерархии: " + path + " (" + lines.Count + " строк)");
                CheatUI.Notify("Дамп сохранён: " + path);
            }
            catch (Exception ex)
            {
                CheatUI.Notify("Ошибка дампа: " + ex.Message, CheatUI.Danger);
            }
        }

        // ============================================================ ТИПЫ

        private static void TabTypes()
        {
            CheatUI.Section("БРАУЗЕР РЕФЛЕКСИИ");
            CheatUI.Search("Имя типа: NPC, Baldi, Navigator, GameManager…", DevState.TypeSearch, 3201,
                delegate(string v) { DevState.TypeSearch = v; });
            CheatUI.Toggle("Искать во всех сборках (иначе Assembly-CSharp)", ref DevState.TypesAllAssemblies);
            CheatUI.Toggle("Показывать наследуемые члены", ref DevState.TypeInherited);

            // Члены выбранного типа показываем над результатами поиска.
            DrawTypeDetails();

            Type[] types = DevState.TypesAllAssemblies ? DevState.GetAllTypes() : DevState.GetGameTypes();
            string q = DevState.TypeSearch == null ? "" : DevState.TypeSearch.Trim();

            if (q.Length < 2)
            {
                CheatUI.Small("Введите минимум 2 символа — поиск по " +
                    (types == null ? 0 : types.Length) + " типам. Клик по типу раскрывает члены выше.");
                return;
            }

            List<Type> matches = new List<Type>();
            string ql = q.ToLowerInvariant();
            for (int i = 0; i < types.Length; i++)
            {
                Type t = types[i];
                if (t == null) continue;
                string nm = t.Name.ToLowerInvariant();
                string ns = t.Namespace == null ? "" : t.Namespace.ToLowerInvariant();
                if (nm.IndexOf(ql, StringComparison.Ordinal) >= 0 ||
                    ns.IndexOf(ql, StringComparison.Ordinal) >= 0)
                {
                    matches.Add(t);
                    if (matches.Count >= 80) break;
                }
            }

            CheatUI.Stat("Найдено типов", matches.Count + (matches.Count >= 80 ? "+ (лимит 80)" : ""));
            for (int i = 0; i < matches.Count; i++)
            {
                Type t = matches[i];
                string label = t.Name + "   [" + (string.IsNullOrEmpty(t.Namespace) ? "-" : t.Namespace) + "]";
                bool selected = DevState.SelectedType == t;
                if (CheatUI.Btn(label, CheatUI.cw, 22f, false, selected) && !selected)
                {
                    DevState.SelectedType = t;
                    Scroll = Vector2.zero;   // к членам типа над результатами
                    DevState.LogLine("type", "открыт " + t.FullName);
                }
            }
        }

        private static void DrawTypeDetails()
        {
            Type t = DevState.SelectedType;
            if (t == null) return;

            CheatUI.Section("ТИП: " + t.Name);
            CheatUI.Small(t.FullName);
            CheatUI.Stat("Сборка", t.Assembly.GetName().Name);
            CheatUI.Stat("Базовый класс", t.BaseType != null ? t.BaseType.Name : "—");
            CheatUI.Stat("Абстрактный / интерфейс",
                (t.IsAbstract ? "abstract " : "") + (t.IsInterface ? "interface" : "class"));

            Row("Копировать имя", "Дамп членов в журнал", false, false,
                delegate()
                {
                    try { GUIUtility.systemCopyBuffer = t.FullName; CheatUI.Notify("Имя типа скопировано"); }
                    catch (Exception) { }
                },
                delegate() { DumpTypeToLog(t); });

            BindingFlags bf = BindingFlags.Public | BindingFlags.NonPublic |
                              BindingFlags.Instance | BindingFlags.Static;
            if (!DevState.TypeInherited) bf |= BindingFlags.DeclaredOnly;

            // ---- поля ----
            FieldInfo[] fields = t.GetFields(bf);
            CheatUI.Section("ПОЛЯ (" + fields.Length + ")");
            int fc = 0;
            for (int i = 0; i < fields.Length && fc < 60; i++, fc++)
            {
                FieldInfo f = fields[i];
                GUILayout.Label("  " + TypeName(f.FieldType) + "  " + f.Name +
                    (f.IsStatic ? "   [static]" : "") + (f.IsPublic ? "" : "   [private]"), logStyle);
            }
            if (fields.Length > 60) CheatUI.Small("…и ещё " + (fields.Length - 60) + " полей (включите фильтр по типу).");

            // ---- свойства ----
            PropertyInfo[] props = t.GetProperties(bf);
            CheatUI.Section("СВОЙСТВА (" + props.Length + ")");
            int pc = 0;
            for (int i = 0; i < props.Length && pc < 40; i++, pc++)
            {
                PropertyInfo p = props[i];
                GUILayout.Label("  " + TypeName(p.PropertyType) + "  " + p.Name, logStyle);
            }
            if (props.Length > 40) CheatUI.Small("…и ещё " + (props.Length - 40) + " свойств.");

            // ---- методы (без геттеров/сеттеров свойств) ----
            MethodInfo[] methods = t.GetMethods(bf);
            CheatUI.Section("МЕТОДЫ (" + methods.Length + ")");
            int mc = 0;
            for (int i = 0; i < methods.Length && mc < 70; i++)
            {
                MethodInfo m = methods[i];
                if (m.IsSpecialName) continue;   // get_/set_/add_/remove_
                mc++;
                ParameterInfo[] ps = m.GetParameters();
                StringBuilder sb = new StringBuilder();
                sb.Append("  ").Append(TypeName(m.ReturnType)).Append("  ").Append(m.Name).Append("(");
                for (int k = 0; k < ps.Length; k++)
                {
                    if (k > 0) sb.Append(", ");
                    sb.Append(TypeName(ps[k].ParameterType)).Append(" ").Append(ps[k].Name);
                }
                sb.Append(")");
                if (m.IsStatic) sb.Append("   [static]");
                GUILayout.Label(sb.ToString(), logStyle);
            }
            if (mc >= 70) CheatUI.Small("…показаны первые 70 методов.");
        }

        // Короткое имя типа без префикса пространства имён (для сигнатур).
        private static string TypeName(Type t)
        {
            if (t == null) return "?";
            if (t == typeof(void)) return "void";
            if (t == typeof(int)) return "int";
            if (t == typeof(float)) return "float";
            if (t == typeof(bool)) return "bool";
            if (t == typeof(string)) return "string";
            if (t.IsArray) return TypeName(t.GetElementType()) + "[]";
            return t.Name;
        }

        private static void DumpTypeToLog(Type t)
        {
            try
            {
                DevState.LogLine("type", "===== " + t.FullName + " =====");
                BindingFlags bf = BindingFlags.Public | BindingFlags.NonPublic |
                                  BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;
                FieldInfo[] fs = t.GetFields(bf);
                for (int i = 0; i < fs.Length; i++)
                    DevState.LogLine("type", "field " + TypeName(fs[i].FieldType) + " " + fs[i].Name);
                MethodInfo[] ms = t.GetMethods(bf);
                for (int i = 0; i < ms.Length; i++)
                    if (!ms[i].IsSpecialName)
                        DevState.LogLine("type", "method " + TypeName(ms[i].ReturnType) + " " + ms[i].Name);
                CheatUI.Notify("Члены типа выгружены в журнал (вкладка «Лог»)");
            }
            catch (Exception ex)
            {
                CheatUI.Notify("Ошибка выгрузки: " + ex.Message, CheatUI.Danger);
            }
        }

        // ============================================================ ПАТЧИ / ПРОИЗВОДИТЕЛЬНОСТЬ

        private static void TabPatches()
        {
            CheatUI.Section("HARMONY-ПАТЧИ");
            GUILayout.BeginHorizontal();
            if (CheatUI.Btn("Обновить", 104f, 26f, false, false))
            {
                DevState.RefreshPatches();
            }
            GUILayout.Space(6f);
            if (CheatUI.Btn("Дамп в журнал", 130f, 26f, false, false))
            {
                for (int i = 0; i < DevState.PatchLines.Length; i++)
                    DevState.LogLine("patch", DevState.PatchLines[i]);
                CheatUI.Notify("Патчи выгружены в журнал");
            }
            GUILayout.FlexibleSpace();
            GUILayout.Label("методов: " + DevState.PatchLines.Length, hintStyle);
            GUILayout.EndHorizontal();
            GUILayout.Space(3f);

            if (DevState.PatchLines.Length == 0)
            {
                CheatUI.Small("Список обновляется автоматически раз в 2 с на этой вкладке " +
                    "или кнопкой «Обновить». P/Q/T/F — префиксы, постфиксы, транспайлеры, финализаторы.");
            }
            else
            {
                for (int i = 0; i < DevState.PatchLines.Length; i++)
                {
                    GUILayout.Label(DevState.PatchLines[i], logStyle);
                }
            }

            CheatUI.Section("ПРОИЗВОДИТЕЛЬНОСТЬ");
            float ms = Time.unscaledDeltaTime * 1000f;
            CheatUI.Stat("FPS / кадр", CheatState.Fps.ToString("0") + "   " + ms.ToString("0.0") + " мс (unscaled)");
            CheatUI.Stat("Кадр / время", Time.frameCount + "   t=" + Time.time.ToString("0.0") +
                "   real=" + Time.realtimeSinceStartup.ToString("0"));
            long mem = GC.GetTotalMemory(false);
            CheatUI.Stat("GC память", (mem / 1048576f).ToString("0.0") + " МБ");
            CheatUI.Stat("Объектов Unity", DevState.UnityObjectCount < 0
                ? "не считано" : DevState.UnityObjectCount.ToString());

            Row("Посчитать объекты Unity", "Форсировать GC", false, false,
                delegate()
                {
                    try
                    {
                        DevState.UnityObjectCount =
                            Resources.FindObjectsOfTypeAll<UnityEngine.Object>().Length;
                        CheatUI.Notify("Объектов: " + DevState.UnityObjectCount);
                    }
                    catch (Exception ex) { CheatUI.Notify("Ошибка: " + ex.Message, CheatUI.Danger); }
                },
                delegate()
                {
                    GC.Collect();
                    GC.WaitForPendingFinalizers();
                    GC.Collect();
                    CheatUI.Notify("Сборка мусора выполнена");
                });

            if (CheatUI.WideBtn("Скопировать статистику", false, false))
            {
                try
                {
                    StringBuilder sb = new StringBuilder();
                    sb.AppendLine("FunCheat dev stats");
                    sb.AppendLine("fps=" + CheatState.Fps.ToString("0"));
                    sb.AppendLine("frameMs=" + ms.ToString("0.0"));
                    sb.AppendLine("frame=" + Time.frameCount);
                    sb.AppendLine("timeScale=" + Time.timeScale.ToString("0.00"));
                    sb.AppendLine("gcMb=" + (mem / 1048576f).ToString("0.0"));
                    sb.AppendLine("unityObjects=" + DevState.UnityObjectCount);
                    sb.AppendLine("patchedMethods=" + DevState.PatchLines.Length);
                    sb.AppendLine("scene=" + SceneManager.GetActiveScene().name);
                    GUIUtility.systemCopyBuffer = sb.ToString();
                    CheatUI.Notify("Статистика скопирована");
                }
                catch (Exception) { }
            }

            CheatUI.Section("СЦЕНА И ИГРА");
            Scene sc = SceneManager.GetActiveScene();
            CheatUI.Stat("Активная сцена", sc.name + "  (#" + sc.buildIndex + ", корней: " + sc.rootCount + ")");
            CheatUI.Stat("timeScale", Time.timeScale.ToString("0.00"));
            CoreGameManager core = CheatState.Core;
            if (core != null)
            {
                CheatUI.Stat("CoreGameManager", core.GetType().Name + "   Paused=" + core.Paused);
            }
            PlayerManager pm = DevState.Player;
            if (pm != null)
            {
                CheatUI.Stat("Игрок", pm.name + "   " + DevState.V(pm.transform.position));
            }
        }
    }
}
