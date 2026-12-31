using System;
using System.Collections.Generic;
using UnityEngine;

namespace OpenCodeCheats
{
    internal static class GameSync
    {
        public static bool ApplyingRemote;
        public static float NextSend;
        public static float NextNpcSend;
        public static readonly Dictionary<int, Vector3> RemoteNpcPos = new Dictionary<int, Vector3>();
        public static readonly Dictionary<int, Vector3> RemoteNpcTarget = new Dictionary<int, Vector3>();
        public static readonly Dictionary<int, float> RemoteNpcRot = new Dictionary<int, float>();
        public static readonly Dictionary<int, float> RemoteNpcRotTarget = new Dictionary<int, float>();
        public static Vector3 RemotePlayerPos;
        public static Vector3 RemotePlayerTarget;
        public static float RemotePlayerRotY;
        public static float RemotePlayerRotYTarget;
        public static bool HasRemotePlayer;
        public static float RemotePlayerSeen;
        public static string RemoteScene = "";

        public static void Reset()
        {
            ApplyingRemote = false;
            NextSend = 0f;
            NextNpcSend = 0f;
            RemoteNpcPos.Clear();
            RemoteNpcTarget.Clear();
            RemoteNpcRot.Clear();
            RemoteNpcRotTarget.Clear();
            HasRemotePlayer = false;
            RemotePlayerSeen = 0f;
            RemoteScene = "";
            RemoteAvatar.Destroy();
        }

        public static void Update()
        {
            try
            {
                if (!NetworkManager.IsActive || !NetworkManager.IsConnected) return;
                if (NetworkManager.Status != MpStatus.InGame && NetworkManager.Status != MpStatus.Starting && NetworkManager.Status != MpStatus.Connected) return;

                string scene = "";
                try { scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name; } catch { scene = ""; }

                // send local player pose
                if (scene == "Game" && Time.unscaledTime >= NextSend)
                {
                    NextSend = Time.unscaledTime + 0.1f; // 10Hz
                    SendLocalPlayer();
                    if (NetworkManager.IsHost) SendNpcs();
                }

                if (scene == "Game")
                {
                    RemoteAvatar.Ensure();
                    RemoteAvatar.Update();
                    ApplyRemoteNpcs();
                    EnsureLocalPlayerCollisionIgnored();
                }
                else
                {
                    // keep avatar hidden
                }
            }
            catch { }
        }

        public static void HandleMessage(MpMessage msg)
        {
            if (msg == null) return;
            try
            {
                switch (msg.Type)
                {
                    case "PL": HandlePlayer(msg); break;
                    case "NP": HandleNpc(msg); break;
                    case "NB": HandleNotebook(msg); break;
                    case "NQ": HandleNotebookRequest(msg); break;
                    case "DR": HandleDoor(msg); break;
                    case "DQ": HandleDoorRequest(msg); break;
                    case "PK": HandlePickup(msg); break;
                    case "KO": HandleCaught(msg); break;
                }
            }
            catch { }
        }

        private static void SendLocalPlayer()
        {
            try
            {
                PlayerManager pm = CheatState.Player;
                if (pm == null) return;
                Vector3 p = pm.transform.position;
                float y = 0f;
                try { y = pm.transform.eulerAngles.y; } catch { y = 0f; }
                NetworkManager.Send("PL", "*", F(p.x), F(p.y), F(p.z), "0", F(y), "0");
            }
            catch { }
        }

        private static void HandlePlayer(MpMessage msg)
        {
            if (msg.Args.Length < 6) return;
            Vector3 p = new Vector3(ParseF(msg.Args[0]), ParseF(msg.Args[1]), ParseF(msg.Args[2]));
            float y = ParseF(msg.Args[4]);
            RemotePlayerTarget = p;
            RemotePlayerRotYTarget = y;
            if (!HasRemotePlayer)
            {
                RemotePlayerPos = p;
                RemotePlayerRotY = y;
                HasRemotePlayer = true;
                RemoteAvatar.Ensure();
                RemoteAvatar.Snap();
            }
            RemotePlayerSeen = Time.unscaledTime;
        }

        private static void SendNpcs()
        {
            try
            {
                if (Time.unscaledTime < NextNpcSend) return;
                NextNpcSend = Time.unscaledTime + 0.1f;
                EnvironmentController ec = CheatState.Ec;
                if (ec == null || ec.Npcs == null) return;
                for (int i = 0; i < ec.Npcs.Count; i++)
                {
                    NPC npc = ec.Npcs[i];
                    if (npc == null) continue;
                    Vector3 p = npc.transform.position;
                    float y = npc.transform.eulerAngles.y;
                    NetworkManager.Send("NP", "*", i.ToString(), F(p.x), F(p.y), F(p.z), "0", F(y), "0");
                }
            }
            catch { }
        }

        private static void HandleNpc(MpMessage msg)
        {
            if (NetworkManager.IsHost) return; // host is authority
            if (msg.Args.Length < 7) return;
            int idx;
            if (!int.TryParse(msg.Args[0], out idx)) return;
            Vector3 p = new Vector3(ParseF(msg.Args[1]), ParseF(msg.Args[2]), ParseF(msg.Args[3]));
            float y = ParseF(msg.Args[5]);
            RemoteNpcTarget[idx] = p;
            RemoteNpcRotTarget[idx] = y;
            if (!RemoteNpcPos.ContainsKey(idx))
            {
                RemoteNpcPos[idx] = p;
                RemoteNpcRot[idx] = y;
            }
        }

        private static void ApplyRemoteNpcs()
        {
            if (NetworkManager.IsHost) return;
            try
            {
                EnvironmentController ec = CheatState.Ec;
                if (ec == null || ec.Npcs == null) return;
                float t = 1f - Mathf.Exp(-18f * Time.unscaledDeltaTime);
                List<int> keys = new List<int>(RemoteNpcTarget.Keys);
                for (int k = 0; k < keys.Count; k++)
                {
                    int idx = keys[k];
                    if (idx < 0 || idx >= ec.Npcs.Count) continue;
                    NPC npc = ec.Npcs[idx];
                    if (npc == null) continue;
                    Vector3 target = RemoteNpcTarget[idx];
                    Vector3 cur = RemoteNpcPos.ContainsKey(idx) ? RemoteNpcPos[idx] : npc.transform.position;
                    cur = Vector3.Lerp(cur, target, t);
                    RemoteNpcPos[idx] = cur;

                    float ry = RemoteNpcRot.ContainsKey(idx) ? RemoteNpcRot[idx] : npc.transform.eulerAngles.y;
                    float rTarget = RemoteNpcRotTarget.ContainsKey(idx) ? RemoteNpcRotTarget[idx] : ry;
                    ry = Mathf.LerpAngle(ry, rTarget, t);
                    RemoteNpcRot[idx] = ry;

                    npc.transform.position = cur;
                    Vector3 e = npc.transform.eulerAngles;
                    npc.transform.eulerAngles = new Vector3(e.x, ry, e.z);
                    // also move navigator entity if present to reduce rubberband
                    try
                    {
                        if (npc.Navigator != null && npc.Navigator.Entity != null)
                        {
                            npc.Navigator.Entity.Teleport(cur);
                        }
                    }
                    catch { }
                }
            }
            catch { }
        }

        public static void SendNotebookCollected(int notebookIndex)
        {
            if (!NetworkManager.IsConnected) return;
            NetworkManager.Send("NB", "*", notebookIndex.ToString());
        }

        public static void SendNotebookRequest(int notebookIndex)
        {
            if (!NetworkManager.IsConnected) return;
            NetworkManager.Send("NQ", "HOST", notebookIndex.ToString());
        }

        private static void HandleNotebook(MpMessage msg)
        {
            if (msg.Args.Length < 1) return;
            int idx;
            if (!int.TryParse(msg.Args[0], out idx)) return;
            ApplyNotebookCollected(idx);
        }

        private static void HandleNotebookRequest(MpMessage msg)
        {
            if (!NetworkManager.IsHost) return;
            if (msg.Args.Length < 1) return;
            int idx;
            if (!int.TryParse(msg.Args[0], out idx)) return;
            // Host collects notebook locally, which will broadcast via patch.
            CollectNotebookHost(idx);
        }

        public static void CollectNotebookHost(int index)
        {
            try
            {
                EnvironmentController ec = CheatState.Ec;
                if (ec == null || ec.notebooks == null) return;
                if (index < 0 || index >= ec.notebooks.Count) return;
                Notebook nb = ec.notebooks[index];
                if (nb == null) return;
                // trigger normal click/collect on host
                nb.Clicked(0);
            }
            catch { }
        }

        public static void ApplyNotebookCollected(int index)
        {
            try
            {
                EnvironmentController ec = CheatState.Ec;
                if (ec == null) return;
                BaseGameManager gm = Singleton<BaseGameManager>.Instance;
                if (gm == null) return;
                // hide notebook
                if (ec.notebooks != null && index >= 0 && index < ec.notebooks.Count)
                {
                    Notebook nb = ec.notebooks[index];
                    if (nb != null)
                    {
                        try { nb.Hide(true); } catch { try { nb.gameObject.SetActive(false); } catch { } }
                    }
                }
                if (NetworkManager.IsHost) return; // host already counted
                ApplyingRemote = true;
                try
                {
                    gm.CollectNotebooks(1);
                }
                finally
                {
                    ApplyingRemote = false;
                }
            }
            catch { ApplyingRemote = false; }
        }

        public static void SendDoorState(int doorIndex, bool open, bool locked)
        {
            if (!NetworkManager.IsConnected) return;
            NetworkManager.Send("DR", "*", doorIndex.ToString(), open ? "1" : "0", locked ? "1" : "0");
        }

        public static void SendDoorRequest(int doorIndex, string action)
        {
            if (!NetworkManager.IsConnected) return;
            NetworkManager.Send("DQ", "HOST", doorIndex.ToString(), action ?? "");
        }

        private static void HandleDoor(MpMessage msg)
        {
            if (msg.Args.Length < 3) return;
            int idx; if (!int.TryParse(msg.Args[0], out idx)) return;
            bool open = msg.Args[1] == "1";
            bool locked = msg.Args[2] == "1";
            ApplyDoorState(idx, open, locked);
        }

        private static void HandleDoorRequest(MpMessage msg)
        {
            if (!NetworkManager.IsHost) return;
            if (msg.Args.Length < 2) return;
            int idx; if (!int.TryParse(msg.Args[0], out idx)) return;
            string action = msg.Args[1];
            ApplyDoorActionHost(idx, action);
        }

        public static void ApplyDoorActionHost(int index, string action)
        {
            try
            {
                EnvironmentController ec = CheatState.Ec;
                if (ec == null) return;
                Door door = FindDoor(ec, index);
                if (door == null) return;
                switch (action)
                {
                    case "open":
                        try { door.OpenTimed(3f, false); } catch { door.Open(true, false); }
                        break;
                    case "shut":
                        door.Shut();
                        break;
                    case "toggle":
                        if (door.IsOpen) door.Shut(); else { try { door.OpenTimed(3f, false); } catch { door.Open(true, false); } }
                        break;
                    case "lock":
                        door.LockTimed(5f);
                        break;
                    case "unlock":
                        door.Unlock();
                        break;
                }
                SendDoorState(index, door.IsOpen, door.locked);
            }
            catch { }
        }

        private static void ApplyDoorState(int index, bool open, bool locked)
        {
            try
            {
                EnvironmentController ec = CheatState.Ec;
                if (ec == null) return;
                Door door = FindDoor(ec, index);
                if (door == null) return;
                ApplyingRemote = true;
                try
                {
                    if (locked && !door.locked) door.Lock(true);
                    if (!locked && door.locked) door.Unlock();
                    if (open && !door.IsOpen) door.Open(false, false);
                    if (!open && door.IsOpen) door.Shut();
                }
                finally { ApplyingRemote = false; }
            }
            catch { ApplyingRemote = false; }
        }

        private static Door FindDoor(EnvironmentController ec, int index)
        {
            try
            {
                if (ec == null) return null;
                System.Collections.IList doors = ec.standardDoors as System.Collections.IList;
                if (doors != null && index >= 0 && index < doors.Count) return doors[index] as Door;
            }
            catch { }
            // fallback: search all doors
            try
            {
                Door[] all = UnityEngine.Object.FindObjectsOfType<Door>();
                if (all != null && index >= 0 && index < all.Length) return all[index];
            }
            catch { }
            return null;
        }

        public static int DoorIndex(EnvironmentController ec, Door door)
        {
            if (ec == null || door == null) return -1;
            try
            {
                System.Collections.IList doors = ec.standardDoors as System.Collections.IList;
                if (doors != null)
                {
                    for (int i = 0; i < doors.Count; i++) if (object.ReferenceEquals(doors[i], door)) return i;
                }
            }
            catch { }
            try
            {
                Door[] all = UnityEngine.Object.FindObjectsOfType<Door>();
                if (all != null)
                {
                    for (int i = 0; i < all.Length; i++) if (object.ReferenceEquals(all[i], door)) return i;
                }
            }
            catch { }
            return -1;
        }

        public static void SendPickup(Pickup pickup)
        {
            if (!NetworkManager.IsConnected || pickup == null) return;
            try
            {
                Vector3 p = pickup.transform.position;
                NetworkManager.Send("PK", "*", F(p.x), F(p.y), F(p.z));
            }
            catch { }
        }

        private static void HandlePickup(MpMessage msg)
        {
            if (msg.Args.Length < 3) return;
            Vector3 p = new Vector3(ParseF(msg.Args[0]), ParseF(msg.Args[1]), ParseF(msg.Args[2]));
            try
            {
                Pickup[] all = UnityEngine.Object.FindObjectsOfType<Pickup>();
                if (all == null) return;
                Pickup best = null;
                float bestDist = 999f;
                for (int i = 0; i < all.Length; i++)
                {
                    Pickup pick = all[i];
                    if (pick == null || !pick.gameObject.activeInHierarchy) continue;
                    float d = Vector3.Distance(pick.transform.position, p);
                    if (d < bestDist) { bestDist = d; best = pick; }
                }
                if (best != null && bestDist < 4f)
                {
                    ApplyingRemote = true;
                    try { best.gameObject.SetActive(false); }
                    finally { ApplyingRemote = false; }
                }
            }
            catch { ApplyingRemote = false; }
        }

        private static void HandleCaught(MpMessage msg)
        {
            // placeholder for future: show message / sync lose
        }

        public static void EnsureLocalPlayerCollisionIgnored()
        {
            try
            {
                if (!HasRemotePlayer || RemoteAvatar.Instance == null) return;
                PlayerManager pm = CheatState.Player;
                if (pm == null) return;
                Collider[] playerCols = pm.GetComponentsInChildren<Collider>(true);
                Collider[] avatarCols = RemoteAvatar.Instance.GetComponentsInChildren<Collider>(true);
                if (playerCols == null || avatarCols == null) return;
                for (int i = 0; i < playerCols.Length; i++)
                {
                    Collider a = playerCols[i];
                    if (a == null) continue;
                    for (int j = 0; j < avatarCols.Length; j++)
                    {
                        Collider b = avatarCols[j];
                        if (b == null) continue;
                        Physics.IgnoreCollision(a, b, true);
                    }
                }
            }
            catch { }
        }

        private static string F(float v)
        {
            return v.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture);
        }

        private static float ParseF(string s)
        {
            float v;
            if (float.TryParse(s, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out v)) return v;
            if (float.TryParse(s, out v)) return v;
            return 0f;
        }
    }
}
