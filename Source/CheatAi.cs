using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using System.Threading;
using UnityEngine;

namespace OpenCodeCheats
{
    public static class CheatAi
    {
        public enum ViewModeKind { Pov = 0, Above = 1, FreeFly = 2 }

        private static bool active;
        private static bool busy;
        private static string statusText = "ИИ выключен";
        private static string lastAction = "idle";
        private static string lastReason = "";
        private static bool floorCleared;
        private static bool nextFloorPending;
        private static IntVector2 targetCell = new IntVector2(-1, -1);
        private static readonly List<IntVector2> path = new List<IntVector2>();
        private static int pathIndex;
        private static ViewModeKind viewMode = ViewModeKind.Pov;
        private static Vector3 freePos;
        private static float freeYaw;
        private static float freePitch = 35f;
        private static bool freeInitialized;
        private static float stuckSince;
        private static Vector3 lastPos;
        private static bool hasLastPos;
        private static float nextPathTime;
        private static float nextViewToggleTime;
        private static float nextDecisionTime;
        private static bool decisionBusy;
        private static string aiAction = "auto";

        public static bool Active { get { return active; } }
        public static bool IsBusy { get { return busy; } }
        public static string StatusText { get { return statusText; } }
        public static string LastAction { get { return lastAction; } }
        public static string LastReason { get { return lastReason; } }
        public static bool FloorCleared { get { return floorCleared; } }
        public static bool NextFloorPending { get { return nextFloorPending; } }
        public static ViewModeKind ViewMode { get { return viewMode; } }

        public static void ClearChat()
        {
            busy = false;
            statusText = "ИИ выключен";
            lastAction = "idle";
            lastReason = "";
        }

        public static void Activate()
        {
            if (CheatState.Player == null)
            {
                SetStatus("Нет игрока. Зайди на этаж.");
                return;
            }
            active = true;
            floorCleared = false;
            nextFloorPending = false;
            targetCell = new IntVector2(-1, -1);
            path.Clear();
            pathIndex = 0;
            hasLastPos = false;
            stuckSince = 0f;
            viewMode = ViewModeKind.Pov;
            freeInitialized = false;
            CheatState.AiLive = true;
            CheatState.AiGameControl = true;
            SetStatus("ИИ активен и начинает проходить этаж");
        }

        public static void Deactivate()
        {
            active = false;
            nextFloorPending = false;
            floorCleared = false;
            path.Clear();
            CheatState.AiLive = false;
            CheatState.AiGameControl = false;
            CheatState.AiBusy = false;
            SetStatus("ИИ выключен");
        }

        public static void ToggleViewMode()
        {
            if (!active) return;
            viewMode = (ViewModeKind)(((int)viewMode + 1) % 3);
            if (viewMode == ViewModeKind.FreeFly) EnsureFreeCamera();
        }

        public static void SetViewMode(ViewModeKind mode)
        {
            viewMode = mode;
            if (viewMode == ViewModeKind.FreeFly) EnsureFreeCamera();
        }

        public static string ViewModeName()
        {
            switch (viewMode)
            {
                case ViewModeKind.Pov: return "POV ИИ";
                case ViewModeKind.Above: return "Камера сверху";
                case ViewModeKind.FreeFly: return "Свободный полёт";
                default: return "POV ИИ";
            }
        }

        public static void Update()
        {
            CheatAiServer.Update();
            CheatState.AiLive = active;
            CheatState.AiGameControl = active;
            CheatState.AiBusy = IsBusy;
            CheatState.AiStatus = StatusText;

            if (!active) return;

            if (!CheatState.MenuOpen && NativeInput.IsDown(0x56)) // V
            {
                if (Time.unscaledTime > nextViewToggleTime)
                {
                    nextViewToggleTime = Time.unscaledTime + 0.25f;
                    ToggleViewMode();
                    CheatUI.Notify("Вид: " + ViewModeName());
                }
            }

            if (viewMode == ViewModeKind.FreeFly)
                UpdateFreeFly();

            BaseGameManager gm = Singleton<BaseGameManager>.Instance;
            PlayerManager pm = CheatState.Player;
            if (gm == null || pm == null) return;

            ElevatorScreen elvScreen = Singleton<ElevatorScreen>.Instance;
            if (elvScreen != null && elvScreen.gameObject != null && elvScreen.gameObject.activeInHierarchy)
            {
                floorCleared = true;
                if (nextFloorPending)
                    TryPressNextFloorOnScreen(elvScreen);
                else
                    SetStatus("Этаж пройден. Нажми \"Следующий этаж\".");
                return;
            }

            if (gm.InPitstop())
            {
                floorCleared = true;
                if (nextFloorPending)
                    TryAdvanceFromPitstop(gm);
                else
                    SetStatus("Питстоп. Нажми \"Следующий этаж\".");
                return;
            }

            floorCleared = false;
            if (pm.ec == null) return;

            MaybeAskApiDecision(pm, gm);

            bool goExit = gm.AllNotebooksFound || aiAction == "exit";
            bool goWander = aiAction == "wander";
            if (goWander)
                Wander(pm);
            else if (goExit)
                NavigateToExit(pm, gm);
            else
                NavigateToNotebook(pm, gm);

            UpdateStuck(pm);
        }

        public static void NextFloor()
        {
            if (!active)
            {
                CheatUI.Notify("Сначала засели ИИ в игру");
                return;
            }
            nextFloorPending = true;
            floorCleared = false;
            path.Clear();
            SetStatus("Переход на следующий этаж...");
        }

        private static void TryPressNextFloorOnScreen(ElevatorScreen screen)
        {
            try
            {
                MethodInfo mi = typeof(ElevatorScreen).GetMethod("StartGame", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                if (mi != null)
                {
                    mi.Invoke(screen, null);
                    nextFloorPending = false;
                    SetStatus("Запуск следующего этажа...");
                    return;
                }
            }
            catch (Exception ex)
            {
                SetStatus("Не удалось нажать Start: " + ex.Message);
            }
        }

        private static void TryAdvanceFromPitstop(BaseGameManager gm)
        {
            try
            {
                int next = CheatFloors.CurrentFloor() + 1;
                if (next > 5) next = 5;
                CheatFloors.GoToFloor(next);
                nextFloorPending = false;
                floorCleared = false;
                    path.Clear();
                SetStatus("Переход на этаж " + next + "...");
            }
            catch (Exception ex)
            {
                SetStatus("Ошибка перехода: " + ex.Message);
            }
        }

        private static void NavigateToNotebook(PlayerManager pm, BaseGameManager gm)
        {
            EnvironmentController ec = pm.ec;
            Notebook target = PickNotebook(ec, pm);
            if (target == null)
            {
                SetStatus("Тетради не найдены, ищу выход...");
                NavigateToExit(pm, gm);
                return;
            }

            float dist = Vector3.Distance(pm.transform.position, target.transform.position);
            if (dist < 8f)
                TryCollectNotebook(target, pm);

            SetMoveTarget(ec, IntVector2.GetGridPosition(target.transform.position), "Тетрадь");
            SetStatus("Иду к тетради (" + gm.FoundNotebooks + "/" + gm.NotebookTotal + ")");
        }

        private static void TryCollectNotebook(Notebook nb, PlayerManager pm)
        {
            if (nb == null) return;
            try
            {
                if (!nb.gameObject.activeInHierarchy) return;
                MethodInfo clicked = nb.GetType().GetMethod("Clicked", BindingFlags.Instance | BindingFlags.Public);
                if (clicked != null)
                {
                    clicked.Invoke(nb, new object[] { 0 });
                    lastAction = "collect_notebook";
                }
            }
            catch { }
        }

        private static void NavigateToExit(PlayerManager pm, BaseGameManager gm)
        {
            EnvironmentController ec = pm.ec;
            Elevator exit = FindBestExit(ec, pm);
            if (exit == null)
            {
                SetStatus("Выход не найден");
                return;
            }

            Vector3 ppos = pm.transform.position;
            Vector3 epos = exit.transform.position;
            float dist = Vector3.Distance(ppos, epos);
            if (dist < 18f)
                TryUseElevator(exit, pm);

            SetMoveTarget(ec, IntVector2.GetGridPosition(epos), "Выход");
            SetStatus("Иду к лифту выхода");
        }

        private static void TryUseElevator(Elevator exit, PlayerManager pm)
        {
            if (exit == null) return;
            try
            {
                if (exit.Door != null && !exit.Door.IsOpen)
                {
                    try { exit.Door.Open(true, false); } catch { }
                }
                bool inside = false;
                try { inside = exit.IsSpawn || (exit.ColliderGroup != null && exit.ColliderGroup.HasPlayer); } catch { }
                float dist = Vector3.Distance(pm.transform.position, exit.transform.position);
                if (inside || dist < 6f)
                {
                    if (exit.CurrentState == ElevatorState.OpenForExit || exit.CurrentState == ElevatorState.Open)
                    {
                        exit.ButtonPressed();
                        lastAction = "press_elevator";
                    }
                }
            }
            catch { }
        }

        private static Notebook PickNotebook(EnvironmentController ec, PlayerManager pm)
        {
            try
            {
                if (ec == null || ec.notebooks == null || ec.notebooks.Count == 0) return null;
                Notebook best = null;
                float bestScore = float.MaxValue;
                Vector3 ppos = pm.transform.position;
                Vector3 baldiPos = GetBaldiPos(ec);
                bool hasBaldi = baldiPos.sqrMagnitude > 0.001f;
                for (int i = 0; i < ec.notebooks.Count; i++)
                {
                    Notebook nb = ec.notebooks[i];
                    if (nb == null) continue;
                    if (!nb.gameObject.activeInHierarchy) continue;
                    float d = Vector3.Distance(ppos, nb.transform.position);
                    float score = d;
                    if (hasBaldi)
                    {
                        float bd = Vector3.Distance(baldiPos, nb.transform.position);
                        if (bd < 35f) score += (35f - bd) * 2f;
                    }
                    if (score < bestScore) { bestScore = score; best = nb; }
                }
                return best;
            }
            catch { return null; }
        }

        private static Elevator FindBestExit(EnvironmentController ec, PlayerManager pm)
        {
            try
            {
                if (ec == null || ec.Elevators == null || ec.Elevators.Count == 0) return null;
                Elevator best = null;
                float bestDist = float.MaxValue;
                Vector3 ppos = pm.transform.position;
                for (int i = 0; i < ec.Elevators.Count; i++)
                {
                    Elevator e = ec.Elevators[i];
                    if (e == null || e.IsSpawn) continue;
                    float d = Vector3.Distance(ppos, e.transform.position);
                    if (d < bestDist) { bestDist = d; best = e; }
                }
                if (best == null)
                {
                    for (int i = 0; i < ec.Elevators.Count; i++)
                    {
                        Elevator e = ec.Elevators[i];
                        if (e == null) continue;
                        float d = Vector3.Distance(ppos, e.transform.position);
                        if (d < bestDist) { bestDist = d; best = e; }
                    }
                }
                return best;
            }
            catch { return null; }
        }

        private static Vector3 GetBaldiPos(EnvironmentController ec)
        {
            try
            {
                if (ec == null) return Vector3.zero;
                Baldi b = ec.GetBaldi();
                if (b != null) return b.transform.position;
            }
            catch { }
            return Vector3.zero;
        }

        private static void SetMoveTarget(EnvironmentController ec, IntVector2 cellPos, string label)
        {
            if (ec == null) return;
            if (cellPos.x == targetCell.x && cellPos.z == targetCell.z && path.Count > 0 && Time.unscaledTime < nextPathTime)
                return;
            targetCell = cellPos;
            nextPathTime = Time.unscaledTime + 0.5f;
            RebuildPath(ec, cellPos);
        }

        private static void RebuildPath(EnvironmentController ec, IntVector2 target)
        {
            path.Clear();
            pathIndex = 0;
            try
            {
                PlayerManager pm = CheatState.Player;
                if (pm == null) return;
                IntVector2 start = IntVector2.GetGridPosition(pm.transform.position);
                Cell startCell = ec.ClosestCellFromPosition(start);
                if (startCell != null) start = startCell.position;
                Cell destCell = ec.ClosestCellFromPosition(target);
                IntVector2 dest = destCell != null ? destCell.position : target;
                List<IntVector2> found;
                bool ok = ec.FindPath(start, dest, PathType.Const, out found);
                if (ok && found != null && found.Count > 0)
                {
                    for (int i = 0; i < found.Count; i++) path.Add(found[i]);
                    if (path.Count > 0 && path[0].x == start.x && path[0].z == start.z) pathIndex = 1;
                    else pathIndex = 0;
                }
                else
                {
                    path.Add(dest);
                    pathIndex = 0;
                }
            }
            catch (Exception ex)
            {
                SetStatus("Path error: " + ex.Message);
            }
        }

        public static void ApplyMovement(PlayerMovement pm)
        {
            if (!active || pm == null) return;
            if (CheatState.MenuOpen) return;
            try
            {
                EnvironmentController ec = pm.pm == null ? null : pm.pm.ec;
                if (ec == null) return;

                Vector3 pos = pm.transform.position;
                Vector3 targetWorld = pos;
                bool hasTarget = false;

                if (Singleton<BaseGameManager>.Instance != null && Singleton<BaseGameManager>.Instance.AllNotebooksFound)
                {
                    Elevator exit = FindBestExit(ec, CheatState.Player);
                    if (exit != null) { targetWorld = exit.transform.position; hasTarget = true; }
                }
                else
                {
                    Notebook nb = PickNotebook(ec, CheatState.Player);
                    if (nb != null) { targetWorld = nb.transform.position; hasTarget = true; }
                }

                if (path.Count > 0 && pathIndex < path.Count)
                {
                    IntVector2 next = path[pathIndex];
                    Cell nextCell = ec.CellFromPosition(next);
                    if (nextCell != null)
                    {
                        Vector3 cellWorld = nextCell.CenterWorldPosition;
                        cellWorld.y = pos.y;
                        Vector3 flat = cellWorld - pos; flat.y = 0f;
                        if (flat.magnitude < 1.6f) pathIndex++;
                        else { targetWorld = cellWorld; hasTarget = true; }
                    }
                    else pathIndex++;
                }

                TryOpenNearbyDoors(ec, pm);
                if (!hasTarget) return;

                Vector3 move = targetWorld - pos; move.y = 0f;
                float dist = move.magnitude;
                if (dist < 0.2f) return;
                Vector3 dir = move / dist;
                float speed = CheatState.RunSpeed > 0f ? CheatState.RunSpeed : 16f;
                if (Singleton<BaseGameManager>.Instance != null && !Singleton<BaseGameManager>.Instance.AllNotebooksFound)
                {
                    Notebook nb = PickNotebook(ec, CheatState.Player);
                    if (nb != null && Vector3.Distance(pos, nb.transform.position) < 4f) speed = CheatState.WalkSpeed;
                }

                pm.staminaMax = Mathf.Max(pm.staminaMax, 100f);
                pm.stamina = Mathf.Max(pm.stamina, 20f);
                pm.runSpeed = CheatState.RunSpeed;
                pm.walkSpeed = CheatState.WalkSpeed;

                float dt = Time.deltaTime;
                float step = speed * dt * (pm.pm != null ? pm.pm.PlayerTimeScale : 1f);
                if (step > dist) step = dist;
                Vector3 delta = dir * step;

                if (pm.pm != null && pm.Entity != null)
                {
                    pm.Entity.UpdateInternalMovement(delta);
                    try
                    {
                        CharacterController cc = pm.GetComponent<CharacterController>();
                        if (cc != null && cc.enabled) cc.Move(delta);
                        else pm.transform.position += delta;
                    }
                    catch { pm.transform.position += delta; }
                    pm.Entity.UpdateInternalMovement(Vector3.zero);
                }
                else
                {
                    pm.transform.position += delta;
                }

                float yaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
                pm.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
                lastAction = "move";
            }
            catch (Exception ex)
            {
                SetStatus("Move error: " + ex.Message);
            }
        }

        private static void TryOpenNearbyDoors(EnvironmentController ec, PlayerMovement pm)
        {
            if (Time.unscaledTime < nextPathTime) return;
            try
            {
                IntVector2 pos = IntVector2.GetGridPosition(pm.transform.position);
                Cell cell = ec.CellFromPosition(pos);
                if (cell == null) return;
                OpenDoorsInCell(cell);
                if (path.Count > 0 && pathIndex < path.Count)
                {
                    Cell next = ec.CellFromPosition(path[pathIndex]);
                    if (next != null) OpenDoorsInCell(next);
                }
            }
            catch { }
        }

        private static void OpenDoorsInCell(Cell cell)
        {
            if (cell == null) return;
            try
            {
                FieldInfo doorsField = typeof(Cell).GetField("doors", BindingFlags.Instance | BindingFlags.NonPublic);
                IList doors = doorsField == null ? null : doorsField.GetValue(cell) as IList;
                if (doors == null) return;
                for (int i = 0; i < doors.Count; i++)
                {
                    Door door = doors[i] as Door;
                    if (door == null) continue;
                    if (door.locked || door.IsOpen) continue;
                    try { door.OpenTimed(2f, false); }
                    catch { try { door.Open(true, false); } catch { } }
                }
            }
            catch { }
        }

        private static void UpdateStuck(PlayerManager pm)
        {
            if (pm == null) return;
            Vector3 pos = pm.transform.position;
            if (!hasLastPos) { lastPos = pos; hasLastPos = true; stuckSince = Time.unscaledTime; return; }
            if (Vector3.Distance(pos, lastPos) > 0.5f) { lastPos = pos; stuckSince = Time.unscaledTime; return; }
            if (Time.unscaledTime - stuckSince > 3f)
            {
                stuckSince = Time.unscaledTime;
                path.Clear();
                try
                {
                    EnvironmentController ec = pm.ec;
                    if (ec != null)
                    {
                        IntVector2 c = IntVector2.GetGridPosition(pos);
                        Cell cell = ec.CellFromPosition(c);
                        if (cell != null) OpenDoorsInCell(cell);
                        List<Cell> neighbors = new List<Cell>();
                        ec.GetNavNeighbors(cell, neighbors, PathType.Const);
                        if (neighbors.Count > 0)
                        {
                            Cell n = neighbors[UnityEngine.Random.Range(0, neighbors.Count)];
                            pm.transform.position = n.CenterWorldPosition + Vector3.up * 1f;
                        }
                    }
                }
                catch { }
                SetStatus("Застрял, перестраиваю путь...");
            }
        }

        private static void MaybeAskApiDecision(PlayerManager pm, BaseGameManager gm)
        {
            if (Time.unscaledTime < nextDecisionTime) return;
            nextDecisionTime = Time.unscaledTime + 2.5f;
            if (decisionBusy) return;
            if (!CheatAiServer.Ready) return;
            if (!CheatAiServer.ApiMode) return; // API управляет решениями; локальный режим оставляем детерминированным

            string state = BuildState(pm, gm);
            decisionBusy = true;
            busy = true;
            SetStatus("ИИ (API) думает...");
            Thread t = new Thread(delegate()
            {
                try
                {
                    string sys = "You are an AI playing Baldi's Basics Plus. Reply ONLY with compact JSON: {\"action\":\"notebook|exit|wander\",\"reason\":\"short\"}. Use notebook to collect notebooks, exit to go to elevator/exit, wander if stuck or unsafe.";
                    string answer = CheatAiServer.ChatCompletion(sys, state, 80, 0.2f);
                    string action = ParseJsonString(answer, "action");
                    string reason = ParseJsonString(answer, "reason");
                    if (string.IsNullOrEmpty(action)) action = "auto";
                    action = action.ToLowerInvariant().Trim();
                    if (action != "notebook" && action != "exit" && action != "wander" && action != "auto") action = "auto";
                    aiAction = action;
                    lastAction = action;
                    lastReason = reason ?? "";
                    SetStatus("ИИ (API): " + aiAction);
                }
                catch (Exception ex)
                {
                    lastReason = ex.Message;
                    SetStatus("API ошибка: " + ex.Message);
                }
                finally
                {
                    decisionBusy = false;
                    busy = false;
                    CheatState.AiBusy = false;
                }
            });
            t.IsBackground = true;
            t.Name = "FunCheat.AiApiDecision";
            t.Start();
        }

        private static void Wander(PlayerManager pm)
        {
            try
            {
                EnvironmentController ec = pm.ec;
                if (ec == null) return;
                IntVector2 pos = IntVector2.GetGridPosition(pm.transform.position);
                Cell cell = ec.CellFromPosition(pos);
                if (cell == null) return;
                if (path.Count == 0 || pathIndex >= path.Count)
                {
                    List<Cell> neighbors = new List<Cell>();
                    ec.GetNavNeighbors(cell, neighbors, PathType.Const);
                    if (neighbors.Count > 0)
                    {
                        Cell n = neighbors[UnityEngine.Random.Range(0, neighbors.Count)];
                        SetMoveTarget(ec, n.position, "Wander");
                    }
                }
            }
            catch { }
        }

        private static string BuildState(PlayerManager pm, BaseGameManager gm)
        {
            StringBuilder sb = new StringBuilder();
            sb.Append("floor=").Append(CheatFloors.CurrentFloor());
            sb.Append(" notebooks=").Append(gm.FoundNotebooks).Append("/").Append(gm.NotebookTotal);
            sb.Append(" allFound=").Append(gm.AllNotebooksFound ? "1" : "0");
            try
            {
                Vector3 p = pm.transform.position;
                sb.Append(" pos=").Append(((int)p.x).ToString()).Append(",").Append(((int)p.z).ToString());
                Notebook nb = PickNotebook(pm.ec, pm);
                if (nb != null) sb.Append(" nearestNotebookDist=").Append(((int)Vector3.Distance(p, nb.transform.position)).ToString());
                Elevator ex = FindBestExit(pm.ec, pm);
                if (ex != null) sb.Append(" nearestExitDist=").Append(((int)Vector3.Distance(p, ex.transform.position)).ToString());
                Vector3 b = GetBaldiPos(pm.ec);
                if (b.sqrMagnitude > 0.001f) sb.Append(" baldiDist=").Append(((int)Vector3.Distance(p, b)).ToString());
            }
            catch { }
            sb.Append(" currentAction=").Append(aiAction);
            sb.Append(". Choose action.");
            return sb.ToString();
        }

        private static string ParseJsonString(string json, string key)
        {
            if (string.IsNullOrEmpty(json) || string.IsNullOrEmpty(key)) return "";
            string marker = "\"" + key + "\"";
            int idx = json.IndexOf(marker, StringComparison.OrdinalIgnoreCase);
            if (idx < 0) return "";
            idx = json.IndexOf(':', idx);
            if (idx < 0) return "";
            idx++;
            while (idx < json.Length && char.IsWhiteSpace(json[idx])) idx++;
            if (idx >= json.Length) return "";
            if (json[idx] != '"')
            {
                // non-string value (bare word/number)
                int start = idx;
                while (idx < json.Length && json[idx] != ',' && json[idx] != '}' && !char.IsWhiteSpace(json[idx])) idx++;
                return json.Substring(start, idx - start).Trim().Trim('"');
            }
            idx++;
            StringBuilder sb = new StringBuilder();
            while (idx < json.Length)
            {
                char c = json[idx++];
                if (c == '"') break;
                if (c == '\\' && idx < json.Length)
                {
                    char e = json[idx++];
                    if (e == 'n') sb.Append('\n');
                    else if (e == 'r') sb.Append('\r');
                    else if (e == 't') sb.Append('\t');
                    else sb.Append(e);
                }
                else sb.Append(c);
            }
            return sb.ToString();
        }

        public static void ApplyCamera(GameCamera cam)
        {
            if (!active || cam == null) return;
            try
            {
                PlayerManager pm = CheatState.Player;
                if (pm == null) return;
                Transform t = cam.transform;
                if (viewMode == ViewModeKind.Pov) return;
                if (viewMode == ViewModeKind.Above)
                {
                    Vector3 p = pm.transform.position;
                    t.position = p + new Vector3(0f, 32f, -10f);
                    t.rotation = Quaternion.Euler(75f, 0f, 0f);
                    UpdateListener(cam, t.position);
                    return;
                }
                if (viewMode == ViewModeKind.FreeFly)
                {
                    EnsureFreeCamera();
                    t.position = freePos;
                    t.rotation = Quaternion.Euler(freePitch, freeYaw, 0f);
                    UpdateListener(cam, t.position);
                }
            }
            catch { }
        }

        private static void UpdateListener(GameCamera cam, Vector3 pos)
        {
            try
            {
                FieldInfo f = typeof(GameCamera).GetField("listenerTra", BindingFlags.Instance | BindingFlags.NonPublic);
                Transform listener = f == null ? null : f.GetValue(cam) as Transform;
                if (listener != null) listener.position = pos;
            }
            catch { }
        }

        private static void EnsureFreeCamera()
        {
            if (freeInitialized) return;
            PlayerManager pm = CheatState.Player;
            if (pm != null)
            {
                freePos = pm.transform.position + new Vector3(0f, 20f, -10f);
                freeYaw = pm.transform.eulerAngles.y;
            }
            else freePos = new Vector3(0f, 20f, 0f);
            freePitch = 45f;
            freeInitialized = true;
        }

        private static void UpdateFreeFly()
        {
            EnsureFreeCamera();
            float dt = Time.unscaledDeltaTime;
            if (dt > 0.1f) dt = 0.1f;
            float speed = 18f;
            if (NativeInput.IsDown(0x10) || Input.GetKey(KeyCode.LeftShift)) speed = 45f;
            if (NativeInput.IsDown(0x11) || Input.GetKey(KeyCode.LeftControl)) speed = 8f;
            float mx = 0f; float my = 0f;
            try { mx = Input.GetAxisRaw("Mouse X"); my = Input.GetAxisRaw("Mouse Y"); } catch { }
            if (CheatState.MenuOpen) { mx = 0f; my = 0f; }
            freeYaw += mx * 2.5f;
            freePitch -= my * 2.5f;
            if (freePitch > 89f) freePitch = 89f;
            if (freePitch < -89f) freePitch = -89f;
            Vector3 forward = Quaternion.Euler(freePitch, freeYaw, 0f) * Vector3.forward;
            Vector3 right = Quaternion.Euler(0f, freeYaw, 0f) * Vector3.right;
            Vector3 move = Vector3.zero;
            if (Input.GetKey(KeyCode.W) || NativeInput.IsDown(0x57)) move += forward;
            if (Input.GetKey(KeyCode.S) || NativeInput.IsDown(0x53)) move -= forward;
            if (Input.GetKey(KeyCode.D) || NativeInput.IsDown(0x44)) move += right;
            if (Input.GetKey(KeyCode.A) || NativeInput.IsDown(0x41)) move -= right;
            if (Input.GetKey(KeyCode.E) || NativeInput.IsDown(0x45)) move += Vector3.up;
            if (Input.GetKey(KeyCode.Q) || NativeInput.IsDown(0x51)) move -= Vector3.up;
            if (move.sqrMagnitude > 0.001f) freePos += move.normalized * speed * dt;
        }

        public static void OnGUI()
        {
            if (!active || CheatState.MenuOpen) return;
            try
            {
                GUIStyle s = new GUIStyle(GUI.skin.label);
                s.fontSize = 14;
                s.normal.textColor = Color.white;
                GUI.Label(new Rect(12, Screen.height - 44, 900, 22), "FunCheat AI: " + ViewModeName() + " | " + StatusText);
                GUI.Label(new Rect(12, Screen.height - 24, 900, 22), "V - вид, F3 - меню, цель: " + lastAction);
            }
            catch { }
        }

        private static void SetStatus(string text)
        {
            statusText = text ?? "";
            CheatState.AiStatus = statusText;
        }
    }
}
