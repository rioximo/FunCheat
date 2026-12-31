using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace OpenCodeCheats
{
    // GL-оверлей поверх сцены: маршруты ИИ, распространение звука, клетки сетки
    // и коллайдеры. Вызывается ТОЛЬКО из DevOverlay.Draw() и только на
    // EventType.Reaint/Repaint, то есть исключительно при включённом Dev Mode.
    internal static class GizmoRenderer
    {
        private static Material mat;
        private static GUIStyle lblStyle;
        private static bool lblReady;
        private static readonly List<Vector2> lp = new List<Vector2>();
        private static readonly List<string> lt = new List<string>();

        private static Material Mat
        {
            get
            {
                if (mat == null)
                {
                    Shader sh = Shader.Find("Hidden/Internal-Colored");
                    mat = new Material(sh);
                    mat.hideFlags = HideFlags.HideAndDontSave;
                    mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                    mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                    mat.SetInt("_ZWrite", 0);
                    mat.SetInt("_ZTest", (int)UnityEngine.Rendering.CompareFunction.Always);
                    mat.SetInt("_Cull", (int)UnityEngine.Rendering.CullMode.Off);
                }
                return mat;
            }
        }

        public static void Draw()
        {
            if (!DevState.Enabled) return;
            if (Event.current == null || Event.current.type != EventType.Repaint) return;

            Camera cam = Camera.main;
            EnvironmentController ec = DevState.Ec;
            if (cam == null || ec == null) return;

            lp.Clear();
            lt.Clear();

            GL.PushMatrix();
            Mat.SetPass(0);
            // Ортопроекция с началом координат в левом нижнем углу —
            // совпадает с Camera.WorldToScreenPoint (ось Y вверх).
            GL.LoadProjectionMatrix(Matrix4x4.Ortho(0f, Screen.width, 0f, Screen.height, -1f, 1f));
            GL.modelview = Matrix4x4.identity;

            if (DevState.DrawGrid) Grid(cam, ec);
            if (DevState.DrawNav) Nav(cam, ec);
            if (DevState.DrawSound) Sound(cam, ec);
            if (DevState.DrawColliders) Colliders(cam);

            GL.PopMatrix();

            if (lt.Count > 0) Labels();
        }

        // ------------------------------------------------------------ проекция

        private static bool Project(Camera cam, Vector3 w, out Vector2 p)
        {
            Vector3 s = cam.WorldToScreenPoint(w);
            if (s.z <= 0f) { p = Vector2.zero; return false; }   // за камерой
            p = new Vector2(s.x, s.y);
            return true;
        }

        private static void Seg(Camera cam, Vector3 a, Vector3 b)
        {
            Vector2 pa, pb;
            if (!Project(cam, a, out pa)) return;
            if (!Project(cam, b, out pb)) return;
            GL.Vertex3(pa.x, pa.y, 0f);
            GL.Vertex3(pb.x, pb.y, 0f);
        }

        private static void AddLabel(Camera cam, Vector3 w, string text)
        {
            Vector2 p;
            if (!Project(cam, w, out p)) return;
            lp.Add(p);
            lt.Add(text);
        }

        private static void Square(Camera cam, Vector3 center, float size, Color col)
        {
            float hz = size * 0.5f;
            Vector3 a = new Vector3(center.x - hz, center.y, center.z - hz);
            Vector3 b = new Vector3(center.x + hz, center.y, center.z - hz);
            Vector3 c = new Vector3(center.x + hz, center.y, center.z + hz);
            Vector3 d = new Vector3(center.x - hz, center.y, center.z + hz);
            GL.Color(col);
            Seg(cam, a, b); Seg(cam, b, c); Seg(cam, c, d); Seg(cam, d, a);
        }

        private static void Circle(Camera cam, Vector3 center, float radius, Color col, int seg)
        {
            GL.Color(col);
            bool started = false;
            Vector2 prev = Vector2.zero;
            for (int i = 0; i <= seg; i++)
            {
                float ang = (float)i / seg * Mathf.PI * 2f;
                Vector3 w = center + new Vector3(Mathf.Cos(ang) * radius, 0f, Mathf.Sin(ang) * radius);
                Vector2 p;
                if (!Project(cam, w, out p)) { started = false; continue; }
                if (started)
                {
                    GL.Vertex3(prev.x, prev.y, 0f);
                    GL.Vertex3(p.x, p.y, 0f);
                }
                prev = p;
                started = true;
            }
        }

        // ---------------------------------------------- 1. Клетки сетки (10 юнитов)

        private static void Grid(Camera cam, EnvironmentController ec)
        {
            GL.Begin(GL.LINES);
            PlayerManager pm = DevState.Player;
            if (pm != null)
            {
                CellRect(cam, ec, pm.transform.position,
                    new Color(0.25f, 1f, 0.4f, 0.95f), "игрок");
            }

            List<NPC> npcs = ec.Npcs;
            if (npcs != null && DevState.SelectedNpc >= 0 &&
                DevState.SelectedNpc < npcs.Count && npcs[DevState.SelectedNpc] != null)
            {
                NPC n = npcs[DevState.SelectedNpc];
                CellRect(cam, ec, n.transform.position,
                    new Color(1f, 0.8f, 0.2f, 0.95f), n.name);
            }
            GL.End();
        }

        private static void CellRect(Camera cam, EnvironmentController ec,
            Vector3 world, Color col, string who)
        {
            Cell c = ec.CellFromPosition(world);
            if (c == null) return;
            Vector3 center = new Vector3(c.position.x * 10f + 5f, world.y, c.position.z * 10f + 5f);
            Square(cam, center, 10f, col);
            AddLabel(cam, center, "клетка [" + c.position.x + ";" + c.position.z + "] " + who);
        }

        // ------------------------------------------- 2. Маршруты ИИ (NavMesh path)

        private static void Nav(Camera cam, EnvironmentController ec)
        {
            List<NPC> npcs = ec.Npcs;
            if (npcs == null) return;

            GL.Begin(GL.LINES);
            for (int i = 0; i < npcs.Count; i++)
            {
                NPC n = npcs[i];
                if (n == null) continue;
                Navigator nav = n.Navigator;
                if (nav == null) continue;

                Vector3[] pts = Corners(nav);
                if (pts == null || pts.Length < 2) continue;

                bool isBaldi = (n is Baldi);
                GL.Color(isBaldi
                    ? new Color(1f, 0.25f, 0.25f, 0.95f)
                    : new Color(0.3f, 0.75f, 1f, 0.8f));
                for (int k = 0; k + 1 < pts.Length; k++) Seg(cam, pts[k], pts[k + 1]);

                Cell tgt = nav._targetTile;
                string tgtTxt = (tgt != null)
                    ? " -> [" + tgt.position.x + ";" + tgt.position.z + "]" : "";
                AddLabel(cam, pts[pts.Length - 1],
                    n.name + "  путь=" + nav.pathCount + "  " + nav.Speed.ToString("0.00") + tgtTxt);
            }
            GL.End();
        }

        private static Vector3[] Corners(Navigator nav)
        {
            // Основной источник — реальный путь NavMesh (приватное поле Navigator).
            if (DevState.FNavPath != null)
            {
                NavMeshPath p = DevState.FNavPath.GetValue(nav) as NavMeshPath;
                if (p != null && p.corners != null && p.corners.Length >= 2) return p.corners;
            }
            // Фолбэк — прямая к текущей цели.
            if (nav.HasDestination)
            {
                return new Vector3[] { nav.transform.position, nav.CurrentDestination };
            }
            return null;
        }

        // ------------------------------------- 3. Звук: источник шума и цель Балди

        private static void Sound(Camera cam, EnvironmentController ec)
        {
            Baldi b = DevState.BaldiRef;
            if (b == null) return;

            GL.Begin(GL.LINES);

            bool hasNoise = false;
            Vector3 noise = Vector3.zero;
            if (DevState.FNoisePosition != null && ec != null)
            {
                object v = DevState.FNoisePosition.GetValue(ec);
                if (v is Vector3)
                {
                    noise = (Vector3)v;
                    hasNoise = (noise != Vector3.zero);
                }
            }

            if (hasNoise)
            {
                Circle(cam, noise, 10f, new Color(1f, 0.6f, 0.1f, 0.95f), 24);
                Circle(cam, noise, 20f, new Color(1f, 0.6f, 0.1f, 0.45f), 24);
                GL.Color(new Color(1f, 0.6f, 0.1f, 0.85f));
                Seg(cam, b.transform.position, noise);
                AddLabel(cam, noise, "шум " + DevState.V(noise));
            }

            Navigator bn = b.Navigator;
            if (bn != null && bn._targetTile != null)
            {
                Cell t = bn._targetTile;
                Vector3 cc = new Vector3(t.position.x * 10f + 5f,
                    b.transform.position.y, t.position.z * 10f + 5f);
                Square(cam, cc, 10f, new Color(1f, 0.2f, 0.2f, 0.95f));
                AddLabel(cam, cc, "цель Балди [" + t.position.x + ";" + t.position.z + "]");
            }
            GL.End();

            string val = "?";
            if (DevState.FCurrentSoundVal != null)
            {
                object sv = DevState.FCurrentSoundVal.GetValue(b);
                if (sv != null) val = sv.ToString();
            }
            AddLabel(cam, b.transform.position,
                "БАЛДИ  sound=" + val + "  spd=" + b.Speed.ToString("0.00"));
        }

        // --------------------------------------- 4. Коллайдеры и триггеры

        private static void Colliders(Camera cam)
        {
            Collider[] arr = DevState.Colliders;
            if (arr == null || arr.Length == 0) return;

            GL.Begin(GL.LINES);
            for (int i = 0; i < arr.Length; i++)
            {
                Collider col = arr[i];
                if (col == null || !col.enabled) continue;
                Bounds b = col.bounds;
                if (b.size.x <= 0f && b.size.y <= 0f && b.size.z <= 0f) continue;
                GL.Color(col.isTrigger
                    ? new Color(1f, 0.5f, 0f, 0.7f)      // триггер — оранжевый
                    : new Color(0f, 0.9f, 1f, 0.55f));   // твёрдый — голубой
                Box(cam, b);
            }
            GL.End();
        }

        private static void Box(Camera cam, Bounds b)
        {
            Vector3 c = b.center, e = b.extents;
            Vector3[] v = new Vector3[8];
            for (int i = 0; i < 8; i++)
            {
                v[i] = new Vector3(
                    c.x + ((i & 1) == 0 ? -e.x : e.x),
                    c.y + ((i & 2) == 0 ? -e.y : e.y),
                    c.z + ((i & 4) == 0 ? -e.z : e.z));
            }
            int[,] ed = new int[,]
            {
                {0,1},{0,2},{0,4},{1,3},{1,5},{2,3},{2,6},{3,7},{4,5},{4,6},{5,7},{6,7}
            };
            for (int i = 0; i < 12; i++) Seg(cam, v[ed[i, 0]], v[ed[i, 1]]);
        }

        // ------------------------------------------- подписи (обычный IMGUI)

        private static void Labels()
        {
            if (!lblReady)
            {
                lblReady = true;
                lblStyle = new GUIStyle(GUI.skin.label);
                lblStyle.fontSize = 11;
                lblStyle.normal.textColor = Color.white;
                if (CheatUI.TextFont != null) lblStyle.font = CheatUI.TextFont;
            }
            for (int i = 0; i < lt.Count; i++)
            {
                Vector2 p = lp[i];
                // экранные координаты Y вверх -> координаты IMGUI Y вниз
                Rect r = new Rect(p.x + 6f, Screen.height - p.y - 16f, 460f, 16f);
                GUI.Label(new Rect(r.x + 1f, r.y + 1f, r.width, r.height),
                    lt[i], GUI.skin.label);          // тень
                GUI.Label(r, lt[i], lblStyle);
            }
        }
    }
}
