using System;
using System.Globalization;
using UnityEngine;

namespace OpenCodeCheats
{
    // Захват NPC левой кнопкой мыши и перетаскивание.
    // В режиме включённого перетаскивания обычная игра не блокируется:
    // можно ходить и подбирать предметы. Если ЛКМ нажата по NPC — он берётся
    // и следует перед игроком, пока кнопка удерживается.
    public static class CheatNpcDrag
    {
        private static NPC target;
        private static Entity entity;
        private static bool wasFrozen;
        private static bool dragging;
        private static bool leftWasDown;
        private static bool testHold;
        private static float holdDistance = 6f;
        private static float holdHeightOffset;

        public static void Update()
        {
            bool enabled = (CheatState.NpcDragEnabled || testHold) &&
                           (testHold || !CheatState.MenuOpen) &&
                           CheatState.Player != null && CheatState.Ec != null &&
                           Application.isFocused;
            if (!enabled)
            {
                Cancel();
                return;
            }

            // При обычной игре курсор уже захвачен; просто на всякий случай.
            EnsureCursorLocked();

            if (testHold)
            {
                // Тестовый режим: NPC удерживается без мыши.
                if (dragging) HoldInFront();
                return;
            }

            bool left = NativeInput.LeftDown();
            if (left && !leftWasDown)
            {
                NPC picked = PickNpc(AimPoint());
                if (picked != null)
                {
                    Begin(picked);
                }
            }
            if (!left && leftWasDown && dragging)
            {
                End(true);
            }
            leftWasDown = left;

            if (dragging && left)
            {
                HoldInFront();
            }
        }

        public static void Cancel()
        {
            End(false);
        }

        public static string Status()
        {
            B sb = new B();
            sb.Add("enabled=" + (CheatState.NpcDragEnabled ? "1" : "0"));
            sb.Add("dragging=" + (dragging ? "1" : "0"));
            sb.Add("test=" + (testHold ? "1" : "0"));
            if (target == null)
            {
                sb.Add("npc=none");
                sb.Add("pos=none");
                sb.Add("frozen=0");
            }
            else
            {
                sb.Add("npc=" + CheatActions.NpcName(target));
                sb.Add("pos=" + Vec(target.transform.position));
                sb.Add("frozen=" + (entity != null && entity.Frozen ? "1" : "0"));
            }
            return sb.Value;
        }

        // Тестовые точки входа: проверяют тот же механизм без реальной мыши.
        public static string TestBeginNearest()
        {
            NPC npc = NearestActiveNpc();
            if (npc == null)
            {
                return Status();
            }
            testHold = true;
            Begin(npc);
            return Status();
        }

        public static string TestMoveBy(float dx, float dz)
        {
            if (target == null)
            {
                return Status();
            }
            Vector3 p = target.transform.position;
            MoveTo(new Vector3(p.x + dx, keepY, p.z + dz));
            return Status();
        }

        public static string TestEnd()
        {
            testHold = false;
            End(true);
            return Status();
        }

        private static float keepY;

        private static void Begin(NPC npc)
        {
            if (npc == null || npc.gameObject == null || !npc.gameObject.activeSelf)
            {
                return;
            }
            if (dragging)
            {
                End(false);
            }

            target = npc;
            entity = npc.Navigator == null ? null : npc.Navigator.Entity;
            wasFrozen = entity != null && entity.Frozen;
            if (entity != null)
            {
                entity.SetFrozen(true);
            }

            Vector3 pos = npc.transform.position;
            keepY = pos.y;
            Camera cam = GetCamera();
            if (cam != null)
            {
                Vector3 toNpc = pos - cam.transform.position;
                holdDistance = Mathf.Clamp(toNpc.magnitude, 3f, 20f);
                holdHeightOffset = pos.y - cam.transform.position.y;
            }
            else
            {
                holdDistance = 6f;
                holdHeightOffset = 0f;
            }

            dragging = true;
            leftWasDown = true;
            CheatUI.Notify("NPC взят: " + CheatActions.NpcName(npc), CheatUI.Success);
        }

        private static void End(bool notify)
        {
            if (dragging && target != null && entity != null)
            {
                entity.SetFrozen(wasFrozen);
            }
            if (notify && dragging && target != null)
            {
                CheatUI.Notify("NPC отпущен: " + CheatActions.NpcName(target), CheatUI.Success);
            }
            target = null;
            entity = null;
            dragging = false;
            leftWasDown = false;
            testHold = false;
            holdHeightOffset = 0f;
        }

        private static void HoldInFront()
        {
            Camera cam = GetCamera();
            if (cam == null || target == null) return;

            Vector3 desired = cam.transform.position + cam.transform.forward * holdDistance;
            desired.y = cam.transform.position.y + holdHeightOffset;
            // Не даём провалиться слишком низко/высоко относительно исходной высоты.
            if (Mathf.Abs(desired.y - keepY) > 6f) desired.y = keepY;
            MoveTo(desired);
        }

        private static Vector2 AimPoint()
        {
            return new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
        }

        private static void MoveTo(Vector3 desired)
        {
            if (target == null || !IsFinite(desired))
            {
                return;
            }
            EnvironmentController ec = CheatState.Ec;
            if (ec == null || ec.CellFromPosition(desired) == null)
            {
                return;
            }
            if (entity != null)
            {
                entity.Teleport(desired);
            }
            else
            {
                target.transform.position = desired;
            }
        }

        private static NPC PickNpc(Vector2 mouse)
        {
            Camera cam = GetCamera();
            EnvironmentController ec = CheatState.Ec;
            if (cam == null || ec == null || mouse.x < 0f || mouse.y < 0f ||
                mouse.x > Screen.width || mouse.y > Screen.height)
            {
                return null;
            }

            Ray ray = cam.ScreenPointToRay(new Vector3(mouse.x, mouse.y, 0f));
            RaycastHit[] hits = Physics.RaycastAll(ray, 200f, Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore);
            for (int i = 1; i < hits.Length; i++)
            {
                RaycastHit key = hits[i];
                int j = i - 1;
                while (j >= 0 && hits[j].distance > key.distance)
                {
                    hits[j + 1] = hits[j];
                    j--;
                }
                hits[j + 1] = key;
            }
            for (int i = 0; i < hits.Length; i++)
            {
                if (hits[i].collider == null) continue;
                NPC hitNpc = NpcFromTransform(hits[i].collider.transform);
                if (hitNpc != null)
                {
                    return hitNpc;
                }
            }

            // Запасной вариант для NPC без коллайдера: ближайший на экране.
            NPC best = null;
            float bestDistance = 70f;
            for (int i = 0; i < ec.Npcs.Count; i++)
            {
                NPC npc = ec.Npcs[i];
                if (npc == null || npc.gameObject == null || !npc.gameObject.activeSelf) continue;
                Vector3 screen = cam.WorldToScreenPoint(npc.transform.position + Vector3.up * 2f);
                if (screen.z <= 0f) continue;
                float d = Vector2.Distance(new Vector2(screen.x, screen.y), mouse);
                if (d < bestDistance)
                {
                    bestDistance = d;
                    best = npc;
                }
            }
            return best;
        }

        private static NPC NpcFromTransform(Transform hitTransform)
        {
            EnvironmentController ec = CheatState.Ec;
            if (ec == null || hitTransform == null) return null;
            for (int i = 0; i < ec.Npcs.Count; i++)
            {
                NPC npc = ec.Npcs[i];
                if (npc == null || npc.transform == null) continue;
                Transform current = hitTransform;
                while (current != null)
                {
                    if (current == npc.transform) return npc;
                    current = current.parent;
                }
            }
            return null;
        }

        private static NPC NearestActiveNpc()
        {
            EnvironmentController ec = CheatState.Ec;
            PlayerManager pm = CheatState.Player;
            if (ec == null || pm == null) return null;
            NPC best = null;
            float bestDistance = float.MaxValue;
            Vector3 player = pm.transform.position;
            for (int i = 0; i < ec.Npcs.Count; i++)
            {
                NPC npc = ec.Npcs[i];
                if (npc == null || npc.gameObject == null || !npc.gameObject.activeSelf) continue;
                float d = Vector3.Distance(player, npc.transform.position);
                if (d < bestDistance)
                {
                    bestDistance = d;
                    best = npc;
                }
            }
            return best;
        }

        private static Camera GetCamera()
        {
            CoreGameManager core = CheatState.Core;
            PlayerManager pm = CheatState.Player;
            if (core == null || pm == null) return null;
            GameCamera gameCamera = core.GetCamera(pm.playerNumber);
            return gameCamera == null ? null : gameCamera.camCom;
        }

        private static void EnsureCursorLocked()
        {
            CursorManager manager = Singleton<CursorManager>.Instance;
            if (Cursor.lockState != CursorLockMode.Locked || Cursor.visible ||
                (manager != null && !manager.cursorLocked))
            {
                CheatPlugin.LockGameCursor();
            }
        }

        private static bool IsFinite(Vector3 v)
        {
            return !float.IsNaN(v.x) && !float.IsNaN(v.y) && !float.IsNaN(v.z) &&
                   !float.IsInfinity(v.x) && !float.IsInfinity(v.y) && !float.IsInfinity(v.z);
        }

        private static string Vec(Vector3 v)
        {
            return v.x.ToString("0.00", CultureInfo.InvariantCulture) + "," +
                   v.y.ToString("0.00", CultureInfo.InvariantCulture) + "," +
                   v.z.ToString("0.00", CultureInfo.InvariantCulture);
        }

        private sealed class B
        {
            private readonly System.Collections.Generic.List<string> parts =
                new System.Collections.Generic.List<string>();

            public void Add(string value) { parts.Add(value); }
            public string Value { get { return string.Join("|", parts.ToArray()); } }
        }
    }
}
