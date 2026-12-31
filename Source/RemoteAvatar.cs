using UnityEngine;

namespace OpenCodeCheats
{
    internal static class RemoteAvatar
    {
        public static GameObject Instance;
        private static TextMesh nameMesh;

        public static void Ensure()
        {
            if (Instance != null) return;
            try
            {
                Instance = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                Instance.name = "FunCheat_RemotePlayer";
                Object.DontDestroyOnLoad(Instance);
                // remove collider so it doesn't block local player
                Collider col = Instance.GetComponent<Collider>();
                if (col != null) Object.Destroy(col);

                // scale roughly player-sized
                Instance.transform.localScale = new Vector3(1.0f, 1.2f, 1.0f);

                // simple material/color
                Renderer r = Instance.GetComponent<Renderer>();
                if (r != null && r.material != null)
                {
                    r.material.color = new Color(0.2f, 0.8f, 1f, 0.85f);
                }

                GameObject label = new GameObject("Name");
                label.transform.SetParent(Instance.transform, false);
                label.transform.localPosition = new Vector3(0f, 1.4f, 0f);
                label.transform.localScale = new Vector3(0.08f, 0.08f, 0.08f);
                nameMesh = label.AddComponent<TextMesh>();
                nameMesh.text = "Player 2";
                nameMesh.alignment = TextAlignment.Center;
                nameMesh.anchor = TextAnchor.MiddleCenter;
                nameMesh.fontSize = 48;
                nameMesh.color = Color.white;
            }
            catch
            {
                Instance = null;
                nameMesh = null;
            }
        }

        public static void Snap()
        {
            if (Instance == null) return;
            Instance.transform.position = GameSync.RemotePlayerTarget;
            Vector3 e = Instance.transform.eulerAngles;
            Instance.transform.eulerAngles = new Vector3(e.x, GameSync.RemotePlayerRotYTarget, e.z);
        }

        public static void Update()
        {
            if (Instance == null) return;
            if (!GameSync.HasRemotePlayer) { Instance.SetActive(false); return; }
            if (Time.unscaledTime - GameSync.RemotePlayerSeen > 10f) { Instance.SetActive(false); return; }

            Instance.SetActive(true);
            float t = 1f - Mathf.Exp(-14f * Time.unscaledDeltaTime);
            GameSync.RemotePlayerPos = Vector3.Lerp(GameSync.RemotePlayerPos, GameSync.RemotePlayerTarget, t);
            GameSync.RemotePlayerRotY = Mathf.LerpAngle(GameSync.RemotePlayerRotY, GameSync.RemotePlayerRotYTarget, t);
            Instance.transform.position = GameSync.RemotePlayerPos;
            Vector3 e = Instance.transform.eulerAngles;
            Instance.transform.eulerAngles = new Vector3(e.x, GameSync.RemotePlayerRotY, e.z);

            if (nameMesh != null)
            {
                string n = NetworkManager.PeerName;
                nameMesh.text = string.IsNullOrEmpty(n) ? "Player 2" : n;
                // billboard toward camera
                Camera cam = Camera.main;
                if (cam == null && CheatState.Player != null)
                {
                    try { cam = CheatState.Core.GetCamera(CheatState.Player.playerNumber).camCom; } catch { cam = null; }
                }
                if (cam != null)
                {
                    nameMesh.transform.rotation = Quaternion.LookRotation(nameMesh.transform.position - cam.transform.position);
                }
            }
        }

        public static void Destroy()
        {
            try { if (Instance != null) Object.Destroy(Instance); } catch { }
            Instance = null;
            nameMesh = null;
        }
    }
}
