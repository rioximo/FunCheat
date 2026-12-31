using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEngine;

namespace OpenCodeCheats
{
    // Содержимое вкладок Dev Mode. Саму «рамку» чита (фон, шапку, плитки
    // вкладок, панель и футер) рисует CheatUI.DrawDevMode — поэтому панель F4
    // выглядит ровно как обычное меню чита, но открывается только по F4.
    internal static partial class DevOverlay
    {
        // Скролл контента (общий на все вкладки Dev Mode).
        public static Vector2 Scroll;

        private static GUIStyle titleStyle;
        private static GUIStyle hintStyle;
        private static GUIStyle logStyle;
        private static bool stylesReady;

        // Поля быстрого телепорта (вкладка «Телеметрия»).
        private static string tpX = "";
        private static string tpZ = "";

        // Рабочая область текущего кадра — нужна CheatUI для обработки колеса.
        public static Rect LastWorkspace;

        public static void DrawContent(Rect workspace)
        {
            // Ещё одна страховка: при закрытом Dev Mode сюда не заходят.
            if (!DevState.Enabled) return;

            CheatUI.EnsureStyles();
            if (!stylesReady) BuildStyles();
            LastWorkspace = workspace;

            GUILayout.BeginArea(workspace);
            Scroll = GUILayout.BeginScrollView(Scroll, false, false, GUIStyle.none, GUIStyle.none);
            GUILayout.BeginVertical(GUILayout.Width(CheatUI.cw));

            switch (DevState.Tab)
            {
                case 0: TabTelemetry(); break;
                case 1: TabAi(); break;
                case 2: TabObjects(); break;
                case 3: TabTypes(); break;
                case 4: TabGenerator(); break;
                case 5: TabTime(); break;
                case 6: TabPatches(); break;
                default: TabLog(); break;
            }

            GUILayout.Space(14f);
            GUILayout.EndVertical();
            GUILayout.EndScrollView();
            GUILayout.EndArea();

            // GL-оверлей поверх сцены (маршруты, звук, клетки, коллайдеры).
            GizmoRenderer.Draw();
        }

        // Клавиши 1..5 переключают вкладки, пока оверлей открыт (0-затрат при закрытом).
        private static readonly bool[] tabWasDown = new bool[DevState.TabNames.Length];

        public static void HandleKeys()
        {
            if (!DevState.Enabled || CheatState.MenuOpen) return;
            if (GUIUtility.keyboardControl != 0) return;   // фокус в текстовом поле
            for (int i = 0; i < DevState.TabNames.Length; i++)
            {
                int vk = 0x31 + i;   // '1'..'5'
                bool down = NativeInput.IsDown(vk) ||
                            NativeInput.LegacyKey((KeyCode)((int)KeyCode.Alpha1 + i));
                if (down && !tabWasDown[i])
                {
                    DevState.Tab = i;
                    Scroll = Vector2.zero;
                }
                tabWasDown[i] = down;
            }
        }

        private static void BuildStyles()
        {
            stylesReady = true;
            Font f = CheatUI.TextFont;
            titleStyle = new GUIStyle(GUI.skin.label);
            titleStyle.fontSize = 15;
            titleStyle.fontStyle = FontStyle.Bold;
            titleStyle.normal.textColor = CheatUI.Ink;
            if (f != null) titleStyle.font = f;

            hintStyle = new GUIStyle(GUI.skin.label);
            hintStyle.fontSize = 11;
            hintStyle.normal.textColor = CheatUI.Faint;
            if (f != null) hintStyle.font = f;

            logStyle = new GUIStyle(GUI.skin.label);
            logStyle.wordWrap = true;
            logStyle.fontSize = 11;
            logStyle.normal.textColor = CheatUI.Muted;
            if (f != null) logStyle.font = f;
        }

        private static void Row(string a, string b, bool dangerA, bool primaryB, Action actA, Action actB)
        {
            float w = (CheatUI.cw - 8f) * 0.5f;
            GUILayout.BeginHorizontal();
            if (CheatUI.Btn(a, w, 30f, dangerA, false) && actA != null) actA();
            GUILayout.Space(8f);
            if (CheatUI.Btn(b, w, 30f, false, primaryB) && actB != null) actB();
            GUILayout.EndHorizontal();
            GUILayout.Space(3f);
        }

        // ================= ВКЛАДКА 1: ТЕЛЕМЕТРИЯ =================
        private static void TabTelemetry()
        {
            PlayerManager pm = DevState.Player;
            EnvironmentController ec = DevState.Ec;
            if (pm == null)
            {
                CheatUI.Small("Игра не запущена (нет игрока).");
                return;
            }

            CheatUI.Section("СЕТКА И КООРДИНАТЫ ИГРОКА");
            Vector3 pos = pm.transform.position;
            Cell pc = DevState.SafeCell(ec, pos);
            CheatUI.Stat("Клетка IntVector2", pc == null ? "вне карты"
                : pc.position.x + "; " + pc.position.z);
            CheatUI.Stat("Мировая позиция", DevState.V(pos));

            Transform basis = (pm.cameraBase != null) ? pm.cameraBase : pm.transform;
            Vector3 eu = basis.eulerAngles;
            float pitch = eu.x > 180f ? eu.x - 360f : eu.x;
            CheatUI.Stat("Yaw / Pitch", eu.y.ToString("0.0") + " / " + pitch.ToString("0.0"));

            PlayerMovement mv = pm.plm;
            string spd = DevState.PlayerSpeed.ToString("0.00");
            if (mv != null) spd += "  (walk " + mv.walkSpeed + ", run " + mv.runSpeed + ")";
            CheatUI.Stat("Скорость", spd);
            CheatUI.Stat("PlayerTimeScale", pm.PlayerTimeScale.ToString("0.00"));

            CheatUI.Section("БЫСТРЫЙ ТЕЛЕПОРТ");
            if (CheatUI.WideBtn("Скопировать координаты (X;Z)", false, false))
            {
                try
                {
                    GUIUtility.systemCopyBuffer =
                        pos.x.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) +
                        ";" + pos.z.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture);
                    CheatUI.Notify("Координаты скопированы");
                }
                catch (Exception) { }
            }
            GUILayout.BeginHorizontal();
            CheatUI.LabelFixed("X", 18f);
            tpX = CheatUI.FieldFixed(tpX, 7101, 130f);
            GUILayout.Space(6f);
            CheatUI.LabelFixed("Z", 18f);
            tpZ = CheatUI.FieldFixed(tpZ, 7102, 130f);
            GUILayout.Space(6f);
            if (CheatUI.Btn("ТП", 90f, 38f, false, true))
            {
                float x, z;
                if (float.TryParse(tpX, System.Globalization.NumberStyles.Float,
                        System.Globalization.CultureInfo.InvariantCulture, out x) &&
                    float.TryParse(tpZ, System.Globalization.NumberStyles.Float,
                        System.Globalization.CultureInfo.InvariantCulture, out z))
                {
                    Vector3 np = new Vector3(x, pm.transform.position.y, z);
                    pm.transform.position = np;
                    DevState.LogLine("tp", "телепорт игрока на " + DevState.V(np));
                    CheatUI.Notify("Телепорт: " + x.ToString("0") + "; " + z.ToString("0"));
                }
                else
                {
                    CheatUI.Notify("Введите числа X и Z", CheatUI.Warning);
                }
            }
            GUILayout.EndHorizontal();

            CheatUI.Section("NPC НА ЭТАЖЕ");
            List<NPC> npcs = (ec != null) ? ec.Npcs : null;
            if (npcs == null || npcs.Count == 0)
            {
                CheatUI.Small("NPC нет.");
                return;
            }
            if (DevState.SelectedNpc < 0 || DevState.SelectedNpc >= npcs.Count ||
                npcs[DevState.SelectedNpc] == null)
            {
                DevState.SelectedNpc = 0;
            }

            int cur = DevState.SelectedNpc;
            Row("◀", "▶", false, false,
                delegate() { DevState.SelectedNpc = (cur - 1 + npcs.Count) % npcs.Count; },
                delegate() { DevState.SelectedNpc = (cur + 1) % npcs.Count; });
            NPC sel = npcs[DevState.SelectedNpc];
            if (sel == null)
            {
                CheatUI.Small("Выбранный NPC уничтожен — нажмите ▶.");
                return;
            }
            CheatUI.Stat("Выбран", sel.name);
            ShowNpc(sel);
        }

        private static void ShowNpc(NPC npc)
        {
            CheatUI.Stat("Позиция", DevState.V(npc.transform.position));
            Cell c = DevState.SafeCell(DevState.Ec, npc.transform.position);
            if (c != null) CheatUI.Stat("Клетка", c.position.x + "; " + c.position.z);

            NpcStateMachine sm = npc.behaviorStateMachine;
            if (sm != null && sm.currentState != null)
            {
                CheatUI.Stat("Состояние", sm.currentState.GetType().Name);
                CheatUI.Stat("Навигация", sm.CurrentNavigationState != null
                    ? sm.CurrentNavigationState.GetType().Name : "-");

                FieldInfo[] fl = DevState.FloatsOf(sm.currentState.GetType());
                if (fl.Length > 0)
                {
                    string s = "";
                    for (int i = 0; i < fl.Length && i < 6; i++)
                    {
                        s += fl[i].Name + "=" +
                             ((float)fl[i].GetValue(sm.currentState)).ToString("0.00") + "  ";
                    }
                    CheatUI.Small("Таймеры: " + s);
                }
            }

            Navigator nav = npc.Navigator;
            if (nav != null)
            {
                CheatUI.Stat("Скорость NPC", nav.Speed.ToString("0.00") + " / max " +
                    nav.maxSpeed.ToString("0.00") + "   путь: " + nav.pathCount);
                Cell tgt = nav._targetTile;
                if (tgt != null)
                    CheatUI.Stat("Целевая клетка", tgt.position.x + "; " + tgt.position.z);
            }

            Row("Сброс вины", "Сброс цели", false, false,
                delegate() { npc.ClearGuilt(); },
                delegate() { if (nav != null) nav.ClearDestination(); });
            if (CheatUI.WideBtn("Сменить состояние NPC", false, false))
            {
                DevState.CycleState(npc);
            }
        }

        // ================= ВКЛАДКА 2: ИИ И ЗВУК =================
        private static void TabAi()
        {
            CheatUI.Section("ВИЗУАЛИЗАЦИЯ (GL)");
            CheatUI.Toggle("Клетка игрока и выбранного NPC", ref DevState.DrawGrid);
            CheatUI.Toggle("Маршруты NPC (NavMeshPath.corners)", ref DevState.DrawNav);
            CheatUI.Toggle("Источник звука и цель Балди", ref DevState.DrawSound);
            CheatUI.Toggle("Коллайдеры и триггеры", ref DevState.DrawColliders);

            CheatUI.Section("ЗВУК / БАЛДИ (Baldi.Hear)");
            Baldi b = DevState.BaldiRef;
            if (b == null)
            {
                CheatUI.Small("Балди ещё не найден (обновление кэша раз в 0.5 с).");
                return;
            }

            if (DevState.FCurrentSoundVal != null)
                CheatUI.Stat("currentSoundVal", "" + DevState.FCurrentSoundVal.GetValue(b));

            if (DevState.FSoundLocations != null)
            {
                Vector3[] locs = DevState.FSoundLocations.GetValue(b) as Vector3[];
                if (locs != null)
                {
                    int n = 0;
                    for (int i = 0; i < locs.Length; i++)
                        if (locs[i] != Vector3.zero) n++;
                    CheatUI.Stat("Источников звука", n + " / " + locs.Length);
                }
            }

            if (DevState.FNoisePosition != null)
            {
                object v = DevState.FNoisePosition.GetValue(DevState.Ec);
                if (v is Vector3)
                    CheatUI.Stat("Последний шум", DevState.V((Vector3)v));
            }

            Navigator bn = b.Navigator;
            if (bn != null && bn._targetTile != null)
                CheatUI.Stat("Цель Балди", bn._targetTile.position.x + "; " + bn._targetTile.position.z);
            CheatUI.Stat("Скорость Балди", b.Speed.ToString("0.00"));

            CheatUI.Small("Оранжевый круг — источник шума, красный квадрат — клетка цели Балди.");
        }

        // ================= ВКЛАДКА 3: ГЕНЕРАТОР И СЦЕНЫ =================
        private static void TabGenerator()
        {
            CheatUI.Section("ПОДМЕНА СИДА (GameLoader.seed / useSeed)");
            CheatUI.Small("Сид применяется при следующей загрузке уровня.");
            CheatUI.LabelFixed("Seed (целое число)", CheatUI.cw);
            DevState.SeedInput = CheatUI.FieldFixed(DevState.SeedInput, 9411, CheatUI.cw);
            GUILayout.Space(4f);

            Row("Применить", "Сбросить", false, false,
                delegate()
                {
                    int v;
                    if (int.TryParse(DevState.SeedInput, out v))
                    {
                        DevState.SeedApplied = true;
                        DevState.SeedValue = v;
                        CheatUI.Notify("Сид " + v + " будет подставлен при загрузке");
                        DevState.LogLine("seed", "задан сид " + v);
                    }
                    else
                    {
                        CheatUI.Notify("Нужно целое число", CheatUI.Warning);
                    }
                },
                delegate()
                {
                    DevState.SeedApplied = false;
                    DevState.SeedInput = "";
                    DevState.LogLine("seed", "сброс сида");
                });

            CheatUI.Stat("Сид", DevState.SeedApplied
                ? ("" + DevState.SeedValue) : "не задан (свой игры)");

            CheatUI.Section("ГЕНЕРАЦИЯ ЭТАЖА");
            if (CheatUI.WideBtn("Перезапустить этаж (LevelGenerator)", false, true))
            {
                RestartLevel();
            }
            if (DevState.Lg != null)
            {
                CheatUI.Stat("Текущий seed", DevState.Lg.seed + "   useSeed: " + DevState.Lg.useSeed);
            }

            CheatUI.Section("СЦЕНЫ В БИЛДЕ (SceneManager)");
            int n = 0;
            try { n = UnityEngine.SceneManagement.SceneManager.sceneCountInBuildSettings; }
            catch (Exception) { n = 0; }
            for (int i = 0; i < n; i++)
            {
                string path = UnityEngine.SceneManagement.SceneUtility.GetScenePathByBuildIndex(i);
                string nm = Path.GetFileNameWithoutExtension(path);
                GUILayout.BeginHorizontal();
                GUILayout.Label(i + "  " + nm, hintStyle);
                GUILayout.FlexibleSpace();
                if (CheatUI.Btn("Загрузить", 84f, 24f, false, false))
                {
                    DevState.LogLine("scene", "LoadScene " + nm);
                    CheatUI.Notify("Загрузка сцены " + nm);
                    UnityEngine.SceneManagement.SceneManager.LoadScene(i);
                }
                GUILayout.EndHorizontal();
                GUILayout.Space(2f);
            }
        }

        private static void RestartLevel()
        {
            try
            {
                GameLoader gl = DevState.Gl;
                LevelGenerator lg = DevState.Lg;
                if (gl == null || lg == null)
                {
                    CheatUI.Notify("GameLoader/LevelGenerator не найдены", CheatUI.Warning);
                    return;
                }
                if (DevState.SeedApplied)
                {
                    gl.useSeed = true;
                    gl.seed = DevState.SeedValue;
                    lg.useSeed = true;
                    lg.seed = DevState.SeedValue;
                }
                DevState.LogLine("gen", "перезапуск этажа, seed=" + gl.seed);
                CheatUI.Notify("Перезапуск этажа, seed=" + gl.seed);
                gl.LoadLevel(lg.scene);
            }
            catch (Exception e)
            {
                DevState.LogLine("gen", "ошибка: " + e.Message);
                CheatUI.Notify("Ошибка: " + e.Message, CheatUI.Danger);
            }
        }

        // ================= ВКЛАДКА 4: ВРЕМЯ =================
        private static void TabTime()
        {
            CheatUI.Section("МАСШТАБ ВРЕМЕНИ (Time.timeScale)");
            float w = (CheatUI.cw - 18f) * 0.25f;
            GUILayout.BeginHorizontal();
            if (CheatUI.Btn("0x", w, 30f, false, DevState.PauseRequested && DevState.WantedScale <= 0f))
            { DevState.PauseRequested = true; DevState.WantedScale = 0f; }
            GUILayout.Space(6f);
            if (CheatUI.Btn("0.25x", w, 30f, false, !DevState.PauseRequested && DevState.WantedScale <= 0.26f))
            { DevState.PauseRequested = false; DevState.WantedScale = 0.25f; }
            GUILayout.Space(6f);
            if (CheatUI.Btn("1x", w, 30f, false, !DevState.PauseRequested && Mathf.Approximately(DevState.WantedScale, 1f)))
            { DevState.PauseRequested = false; DevState.WantedScale = 1f; }
            GUILayout.Space(6f);
            if (CheatUI.Btn("3x", w, 30f, false, !DevState.PauseRequested && DevState.WantedScale >= 2.9f))
            { DevState.PauseRequested = false; DevState.WantedScale = 3f; }
            GUILayout.EndHorizontal();
            GUILayout.Space(4f);

            CheatUI.Stat("Задано", DevState.WantedScale.ToString("0.00") +
                "   сейчас: " + Time.timeScale.ToString("0.00"));
            DevState.WantedScale = GUILayout.HorizontalSlider(DevState.WantedScale, 0f, 4f,
                GUILayout.Height(18f));
            CheatUI.Toggle("Пауза (timeScale = 0)", ref DevState.PauseRequested);

            if (CheatUI.WideBtn("Шаг на 1 кадр вперёд", false, false))
            {
                DevState.StepRequested = true;
                DevState.PauseRequested = false;
            }

            CheatUI.Section("КОЛЛАЙДЕРЫ И ТРИГГЕРЫ");
            CheatUI.Toggle("Показывать коллайдеры и триггеры", ref DevState.DrawColliders);
            CheatUI.Stat("В кэше", DevState.Colliders.Length + " шт. (обновление 0.5 с)");
            if (CheatUI.WideBtn("Обновить список коллайдеров", false, false))
            {
                DevState.DrawColliders = true;
            }
            CheatUI.Small("Оранжевый — триггер, голубой — твёрдый коллайдер.");
        }

        // ================= ВКЛАДКА 5: ЛОГ =================
        private static void TabLog()
        {
            CheatUI.Section("СОБЫТИЯ (Harmony)");

            // Кнопки работы с журналом — в одну строку (Small и Toggle занимают
            // всю ширину cw, поэтому в горизонтальные ряды их ставить нельзя).
            GUILayout.BeginHorizontal();
            if (CheatUI.Btn("Копировать", 96f, 26f, false, false))
            {
                try
                {
                    GUIUtility.systemCopyBuffer = string.Join("\n", DevState.Log.ToArray());
                    CheatUI.Notify("Скопировано строк: " + DevState.Log.Count);
                }
                catch (Exception ex)
                {
                    CheatUI.Notify("Ошибка: " + ex.Message, CheatUI.Danger);
                }
            }
            GUILayout.Space(6f);
            if (CheatUI.Btn("Очистить", 84f, 26f, false, false))
            {
                DevState.ClearLog();
            }
            GUILayout.Space(6f);
            if (CheatUI.Btn("Сохранить в файл", 130f, 26f, false, false))
            {
                SaveLog();
            }
            GUILayout.FlexibleSpace();
            GUILayout.Label("Событий: " + DevState.Log.Count, hintStyle);
            GUILayout.EndHorizontal();
            GUILayout.Space(2f);

            CheatUI.Toggle("Автопрокрутка", ref DevState.LogScroll);

            if (DevState.Log.Count == 0)
            {
                CheatUI.Small("Пока пусто. События пишутся при открытом Dev Mode: " +
                    "Hear, RandomEvent, UseItem, LoadNextLevel.");
            }
            else
            {
                // Автопрокрутка в конец: на Repaint просто ставим огромный offset.
                if (DevState.LogScroll) Scroll.y = 999999f;
                for (int i = 0; i < DevState.Log.Count; i++)
                {
                    GUILayout.Label(DevState.Log[i], logStyle);
                }
            }

            // ---- живой лог BepInEx (LogOutput.log) ----
            CheatUI.Section("ЛОГ BepInEx (LogOutput.log)");
            CheatUI.Toggle("Читать журнал BepInEx", ref DevState.LogBepInEx);
            if (!DevState.LogBepInEx)
            {
                CheatUI.Small("Включите, чтобы видеть консоль BepInEx прямо здесь (обновление 2 с).");
                return;
            }
            if (DevState.BepLines.Count == 0)
            {
                CheatUI.Small("Журнал пуст или ещё не прочитан (путь: BepInEx/LogOutput.log).");
                return;
            }
            int from = Mathf.Max(0, DevState.BepLines.Count - 120);
            for (int i = from; i < DevState.BepLines.Count; i++)
            {
                GUILayout.Label(DevState.BepLines[i], logStyle);
            }
        }

        private static void SaveLog()
        {
            try
            {
                string dir = Application.persistentDataPath;
                string path = Path.Combine(dir, "FunCheat_devlog.txt");
                File.WriteAllLines(path, DevState.Log.ToArray());
                CheatUI.Notify("Сохранено: " + path);
                DevState.LogLine("sys", "лог сохранён в " + path);
            }
            catch (Exception ex)
            {
                CheatUI.Notify("Ошибка: " + ex.Message, CheatUI.Danger);
            }
        }
    }
}
