using System;
using System.Collections.Generic;
using UnityEngine;

namespace OpenCodeCheats
{
    // Живая мини-карта (радар): рисует план этажа из клеток EnvironmentController
    // и метки игрока, NPC, тетрадей, предметов и лифтов поверх игры.
    public static class CheatMinimap
    {
        private const float TileWorld = 10f;

        private static Texture2D mapTex;
        private static Texture2D whiteTex;
        private static Texture2D circleTex;
        private static Texture2D arrowTex;

        private static EnvironmentController cachedEc;
        private static int cachedW;
        private static int cachedH;
        private static int cachedCellPx;
        private static int cachedLevelX;
        private static int cachedLevelZ;
        private static float nextBuildTime;
        private static Color32[] pixels;

        public static void Cleanup()
        {
            DestroyTex(ref mapTex);
            DestroyTex(ref whiteTex);
            DestroyTex(ref circleTex);
            DestroyTex(ref arrowTex);
            cachedEc = null;
            cachedW = 0;
            cachedH = 0;
            cachedCellPx = 0;
            cachedLevelX = 0;
            cachedLevelZ = 0;
            nextBuildTime = 0f;
            pixels = null;
        }

        private static void DestroyTex(ref Texture2D tex)
        {
            if (tex != null)
            {
                try { UnityEngine.Object.Destroy(tex); } catch { }
                tex = null;
            }
        }

        // ---------------------------------------------------------------- build

        public static void Update()
        {
            bool preview = CheatState.MenuOpen && CheatUI.Tab == 7;
            if (!CheatState.MinimapEnabled && !preview) return;
            EnvironmentController ec = CheatState.Ec;
            if (ec == null) return;
            if (ec == cachedEc && mapTex != null && Time.unscaledTime < nextBuildTime) return;
            nextBuildTime = Time.unscaledTime + 0.8f;
            Build(ec);
        }

        private static void Build(EnvironmentController ec)
        {
            if (ec == null) return;
            int w = ec.levelSize.x;
            int h = ec.levelSize.z;
            if (w <= 0 || h <= 0) return;
            int cellPx = Mathf.Clamp(260 / Mathf.Max(w, h), 3, 10);
            int tw = w * cellPx;
            int th = h * cellPx;
            if (mapTex == null || tw != cachedW || th != cachedH || pixels == null || pixels.Length != tw * th)
            {
                DestroyTex(ref mapTex);
                mapTex = new Texture2D(tw, th, TextureFormat.RGBA32, false);
                mapTex.hideFlags = HideFlags.HideAndDontSave;
                mapTex.wrapMode = TextureWrapMode.Clamp;
                mapTex.filterMode = FilterMode.Bilinear;
                pixels = new Color32[tw * th];
            }
            cachedEc = ec;
            cachedW = tw;
            cachedH = th;
            cachedCellPx = cellPx;
            cachedLevelX = w;
            cachedLevelZ = h;

            Color32[] px = pixels;
            Color32 clear = new Color32(0, 0, 0, 0);
            for (int i = 0; i < px.Length; i++) px[i] = clear;

            int wallT = Mathf.Max(1, cellPx / 5);
            int doorT = Mathf.Max(2, cellPx / 3);
            Color32 wall = new Color32(206, 224, 248, 255);
            Color32 doorClosed = new Color32(250, 198, 82, 255);
            Color32 doorOpen = new Color32(98, 220, 146, 255);
            Color32 doorLocked = new Color32(246, 96, 104, 255);

            // Проход 1: полы комнат.
            for (int x = 0; x < w; x++)
            {
                for (int z = 0; z < h; z++)
                {
                    Cell cell = null;
                    try { cell = ec.cells[x, z]; } catch { }
                    if (cell == null || cell.Null || cell.offLimits) continue;
                    Color32 floor = FloorColor(cell);
                    int x0 = x * cellPx;
                    int z0 = z * cellPx;
                    for (int pz = z0; pz < z0 + cellPx; pz++)
                    {
                        int row = pz * tw;
                        for (int pxx = x0; pxx < x0 + cellPx; pxx++) px[row + pxx] = floor;
                    }
                }
            }

            // Проход 2: стены и двери поверх полов.
            for (int x = 0; x < w; x++)
            {
                for (int z = 0; z < h; z++)
                {
                    Cell cell = null;
                    try { cell = ec.cells[x, z]; } catch { }
                    if (cell == null || cell.Null || cell.offLimits) continue;
                    int x0 = x * cellPx;
                    int z0 = z * cellPx;
                    for (int d = 0; d < 4; d++)
                    {
                        Direction dir = (Direction)d;
                        Door door = null;
                        bool hasDoor = false;
                        try { hasDoor = cell.DoorInDirection(dir, out door); } catch { }
                        if (!hasDoor)
                        {
                            try
                            {
                                if (cell.doorHere && cell.doorDirs != null)
                                {
                                    for (int k = 0; k < cell.doorDirs.Count; k++)
                                    {
                                        if (cell.doorDirs[k] != dir) continue;
                                        hasDoor = true;
                                        if (cell.doors != null && k < cell.doors.Count) door = cell.doors[k];
                                        break;
                                    }
                                }
                            }
                            catch { }
                        }
                        if (hasDoor)
                        {
                            Color32 dc = door == null ? doorClosed :
                                (door.locked ? doorLocked : (door.IsOpen ? doorOpen : doorClosed));
                            DrawEdge(px, tw, th, x0, z0, cellPx, dir, dc, doorT);
                        }
                        else
                        {
                            bool wallHere = false;
                            try { wallHere = cell.HasWallInDirection(dir); } catch { }
                            if (wallHere) DrawEdge(px, tw, th, x0, z0, cellPx, dir, wall, wallT);
                        }
                    }
                }
            }

            mapTex.SetPixels32(px);
            mapTex.Apply(false, false);
        }

        private static Color32 FloorColor(Cell cell)
        {
            Color rc = new Color(0.34f, 0.40f, 0.50f, 1f);
            try
            {
                if (cell.room != null) rc = cell.room.color;
            }
            catch { }
            float mx = Mathf.Max(rc.r, Mathf.Max(rc.g, rc.b));
            float mn = Mathf.Min(rc.r, Mathf.Min(rc.g, rc.b));
            float sat = mx > 0.001f ? (mx - mn) / mx : 0f;
            Color floor;
            if (sat < 0.12f)
            {
                // Коридоры и нейтральные комнаты.
                floor = new Color(0.19f, 0.23f, 0.30f, 1f);
            }
            else
            {
                floor = Color.Lerp(new Color(0.10f, 0.13f, 0.19f, 1f), rc, 0.72f) * 0.82f;
                floor.a = 1f;
            }
            return floor;
        }

        private static void DrawEdge(Color32[] px, int tw, int th, int x0, int z0, int cellPx,
            Direction dir, Color32 color, int thick)
        {
            if (thick < 1) thick = 1;
            if (thick > cellPx) thick = cellPx;
            int x1 = x0 + cellPx;
            int z1 = z0 + cellPx;
            if (dir == Direction.North)
            {
                for (int z = Mathf.Max(0, z1 - thick); z < z1 && z < th; z++)
                    for (int x = x0; x < x1 && x < tw; x++) px[z * tw + x] = color;
            }
            else if (dir == Direction.South)
            {
                for (int z = z0; z < z0 + thick && z < th; z++)
                    for (int x = x0; x < x1 && x < tw; x++) px[z * tw + x] = color;
            }
            else if (dir == Direction.East)
            {
                for (int z = z0; z < z1 && z < th; z++)
                    for (int x = Mathf.Max(0, x1 - thick); x < x1 && x < tw; x++) px[z * tw + x] = color;
            }
            else
            {
                for (int z = z0; z < z1 && z < th; z++)
                    for (int x = x0; x < x0 + thick && x < tw; x++) px[z * tw + x] = color;
            }
        }

        // ---------------------------------------------------------------- textures

        private static void EnsureMarkerTextures()
        {
            if (whiteTex == null)
            {
                whiteTex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
                whiteTex.hideFlags = HideFlags.HideAndDontSave;
                whiteTex.SetPixel(0, 0, Color.white);
                whiteTex.Apply();
            }
            if (circleTex == null)
            {
                const int n = 32;
                circleTex = new Texture2D(n, n, TextureFormat.RGBA32, false);
                circleTex.hideFlags = HideFlags.HideAndDontSave;
                circleTex.wrapMode = TextureWrapMode.Clamp;
                circleTex.filterMode = FilterMode.Bilinear;
                Color[] colors = new Color[n * n];
                for (int y = 0; y < n; y++)
                {
                    for (int x = 0; x < n; x++)
                    {
                        float dx = (x + 0.5f) / n * 2f - 1f;
                        float dy = (y + 0.5f) / n * 2f - 1f;
                        float d = Mathf.Sqrt(dx * dx + dy * dy);
                        float a = Mathf.Clamp01((0.94f - d) * 12f);
                        colors[y * n + x] = new Color(1f, 1f, 1f, a);
                    }
                }
                circleTex.SetPixels(colors);
                circleTex.Apply();
            }
            if (arrowTex == null)
            {
                const int n = 32;
                arrowTex = new Texture2D(n, n, TextureFormat.RGBA32, false);
                arrowTex.hideFlags = HideFlags.HideAndDontSave;
                arrowTex.wrapMode = TextureWrapMode.Clamp;
                arrowTex.filterMode = FilterMode.Bilinear;
                Color[] colors = new Color[n * n];
                const float tip = 0.92f;
                const float baseLine = -0.62f;
                for (int y = 0; y < n; y++)
                {
                    for (int x = 0; x < n; x++)
                    {
                        float px = (x + 0.5f) / n * 2f - 1f;
                        float py = (y + 0.5f) / n * 2f - 1f;
                        float halfW = 0.70f * Mathf.Clamp01((tip - py) / (tip - baseLine));
                        float inside = halfW - Mathf.Abs(px);
                        float vertical = Mathf.Min(py - baseLine, tip - py);
                        float a = Mathf.Clamp01(Mathf.Min(inside, vertical) * n * 0.7f);
                        colors[y * n + x] = new Color(1f, 1f, 1f, a);
                    }
                }
                arrowTex.SetPixels(colors);
                arrowTex.Apply();
            }
        }

        private static void FillRect(Rect r, Color color)
        {
            Color old = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(r, whiteTex, ScaleMode.StretchToFill, true);
            GUI.color = old;
        }

        private static void DrawDot(float cx, float cy, float radius, Color color)
        {
            Color old = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(new Rect(cx - radius, cy - radius, radius * 2f, radius * 2f),
                circleTex, ScaleMode.StretchToFill, true);
            GUI.color = old;
        }

        // ---------------------------------------------------------------- overlay

        public static void Draw()
        {
            if (Event.current == null || Event.current.type != EventType.Repaint) return;
            if (CheatState.MenuOpen || !CheatState.MinimapEnabled) return;
            EnvironmentController ec = CheatState.Ec;
            PlayerManager pm = CheatState.Player;
            if (ec == null || pm == null) return;
            CoreGameManager core = CheatState.Core;
            if (core != null && core.MapOpen) return;
            if (mapTex == null || cachedEc != ec || cachedW <= 0 || cachedH <= 0) return;

            EnsureMarkerTextures();
            float opacity = Mathf.Clamp(CheatState.MinimapOpacity, 0.25f, 1f);
            float size = Mathf.Clamp(CheatState.MinimapSize, 140f, 420f);
            float aspect = (float)cachedW / cachedH;
            float mapW, mapH;
            if (aspect >= 1f) { mapW = size; mapH = size / aspect; }
            else { mapH = size; mapW = size * aspect; }
            const float pad = 8f;
            float boxW = mapW + pad * 2f;
            float boxH = mapH + pad * 2f;
            const float margin = 14f;
            int corner = Mathf.Clamp(CheatState.MinimapCorner, 0, 3);
            float bx, by;
            if (corner == 0) { bx = Screen.width - boxW - margin; by = margin; }
            else if (corner == 1) { bx = margin; by = 46f; }
            else if (corner == 2) { bx = Screen.width - boxW - margin; by = Screen.height - boxH - margin; }
            else { bx = margin; by = Screen.height - boxH - margin; }

            FillRect(new Rect(bx - 2f, by - 2f, boxW + 4f, boxH + 4f),
                new Color(0.02f, 0.03f, 0.06f, 0.42f * opacity));
            FillRect(new Rect(bx, by, boxW, boxH),
                new Color(0.024f, 0.039f, 0.070f, 0.78f * opacity));
            Color border = new Color(0.52f, 0.76f, 0.98f, 0.45f * opacity);
            FillRect(new Rect(bx, by, boxW, 1f), border);
            FillRect(new Rect(bx, by + boxH - 1f, boxW, 1f), border);
            FillRect(new Rect(bx, by, 1f, boxH), border);
            FillRect(new Rect(bx + boxW - 1f, by, 1f, boxH), border);

            Rect mapRect = new Rect(bx + pad, by + pad, mapW, mapH);
            DrawMapRect(mapRect, opacity);
        }

        // Превью для вкладки «Радар» в меню.
        public static void DrawPreview(Rect box)
        {
            if (Event.current == null || Event.current.type != EventType.Repaint) return;
            EnsureMarkerTextures();
            FillRect(box, new Color(0.024f, 0.039f, 0.070f, 0.94f));
            Color border = new Color(0.52f, 0.76f, 0.98f, 0.30f);
            FillRect(new Rect(box.x, box.y, box.width, 1f), border);
            FillRect(new Rect(box.x, box.yMax - 1f, box.width, 1f), border);
            FillRect(new Rect(box.x, box.y, 1f, box.height), border);
            FillRect(new Rect(box.xMax - 1f, box.y, 1f, box.height), border);

            EnvironmentController ec = CheatState.Ec;
            if (ec == null || mapTex == null || cachedEc != ec || cachedW <= 0 || cachedH <= 0) return;
            float avail = Mathf.Min(box.width - 24f, box.height - 24f);
            if (avail < 20f) return;
            float aspect = (float)cachedW / cachedH;
            float mw, mh;
            if (aspect >= 1f) { mw = avail; mh = avail / aspect; }
            else { mh = avail; mw = avail * aspect; }
            Rect mapRect = new Rect(box.x + (box.width - mw) * 0.5f, box.y + (box.height - mh) * 0.5f, mw, mh);
            DrawMapRect(mapRect, 1f);
        }

        private static void DrawMapRect(Rect mapRect, float opacity)
        {
            Color oldColor = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, opacity);
            GUI.DrawTexture(mapRect, mapTex, ScaleMode.StretchToFill, true);
            GUI.color = oldColor;

            EnvironmentController ec = CheatState.Ec;
            PlayerManager pm = CheatState.Player;
            if (ec == null || pm == null) return;

            float spanX = Mathf.Max(1f, cachedLevelX * TileWorld);
            float spanZ = Mathf.Max(1f, cachedLevelZ * TileWorld);
            float dot = Mathf.Clamp(mapRect.width / 46f, 3.2f, 6.5f);

            // Лифты (фиолетовые квадраты; при собранных тетрадях подсвечиваются).
            if (CheatState.MinimapElevators)
            {
                List<Elevator> elevators = null;
                try { elevators = ec.Elevators; } catch { }
                if (elevators != null)
                {
                    BaseGameManager gm = Singleton<BaseGameManager>.Instance;
                    bool exitPulse = gm != null && gm.AllNotebooksFound;
                    float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 6f);
                    Color baseCol = new Color(0.70f, 0.56f, 1f, 1f);
                    Color elevCol = exitPulse ? Color.Lerp(baseCol, Color.white, 0.25f + 0.55f * pulse) : baseCol;
                    float esz = Mathf.Clamp(dot * 1.9f, 6f, 11f);
                    for (int i = 0; i < elevators.Count; i++)
                    {
                        Elevator e = elevators[i];
                        if (e == null) continue;
                        Vector3 p = e.transform.position;
                        if (!InLevel(p, spanX, spanZ)) continue;
                        float cx = MapX(mapRect, p.x, spanX);
                        float cy = MapY(mapRect, p.z, spanZ);
                        FillRect(new Rect(cx - esz * 0.5f - 1.5f, cy - esz * 0.5f - 1.5f, esz + 3f, esz + 3f),
                            new Color(0.03f, 0.04f, 0.08f, 0.9f * opacity));
                        FillRect(new Rect(cx - esz * 0.5f, cy - esz * 0.5f, esz, esz),
                            new Color(elevCol.r, elevCol.g, elevCol.b, opacity));
                    }
                }
            }

            // Предметы на полу.
            if (CheatState.MinimapItems && ec.items != null)
            {
                for (int i = 0; i < ec.items.Count; i++)
                {
                    Pickup pickup = ec.items[i];
                    if (pickup == null || pickup.item == null ||
                        pickup.item.itemType == Items.None ||
                        pickup.item.itemType == Items.placeholder1 ||
                        !pickup.gameObject.activeInHierarchy) continue;
                    Vector3 p = pickup.transform.position;
                    if (!InLevel(p, spanX, spanZ)) continue;
                    float cx = MapX(mapRect, p.x, spanX);
                    float cy = MapY(mapRect, p.z, spanZ);
                    DrawDot(cx, cy, dot * 0.72f, new Color(0.30f, 0.85f, 1f, opacity));
                }
            }

            // Тетради.
            if (CheatState.MinimapNotebooks && ec.notebooks != null)
            {
                for (int i = 0; i < ec.notebooks.Count; i++)
                {
                    Notebook nb = ec.notebooks[i];
                    if (nb == null || nb.collected || nb.hidden) continue;
                    Vector3 p = nb.transform.position;
                    if (!InLevel(p, spanX, spanZ)) continue;
                    float cx = MapX(mapRect, p.x, spanX);
                    float cy = MapY(mapRect, p.z, spanZ);
                    DrawDot(cx, cy, dot * 1.55f, new Color(0.02f, 0.03f, 0.06f, 0.85f * opacity));
                    DrawDot(cx, cy, dot * 1.05f, new Color(1f, 0.80f, 0.30f, opacity));
                }
            }

            // NPC.
            if (CheatState.MinimapNpcs)
            {
                CheatActions.RefreshNpcCache();
                for (int i = 0; i < CheatState.NpcCache.Count; i++)
                {
                    NPC npc = CheatState.NpcCache[i];
                    if (npc == null || !npc.gameObject.activeInHierarchy) continue;
                    Vector3 p = npc.transform.position;
                    if (!InLevel(p, spanX, spanZ)) continue;
                    float cx = MapX(mapRect, p.x, spanX);
                    float cy = MapY(mapRect, p.z, spanZ);
                    DrawDot(cx, cy, dot * 1.45f, new Color(0.02f, 0.03f, 0.06f, 0.85f * opacity));
                    DrawDot(cx, cy, dot * 0.95f, new Color(1f, 0.33f, 0.36f, opacity));
                }
            }

            // Игрок: стрелка, повёрнутая по направлению взгляда.
            {
                Vector3 p = pm.transform.position;
                Vector3 fwd = pm.transform.forward;
                float cx = MapX(mapRect, p.x, spanX);
                float cy = MapY(mapRect, p.z, spanZ);
                float r = Mathf.Clamp(dot * 1.9f, 6f, 11f);
                DrawDot(cx, cy, r * 1.25f, new Color(0.02f, 0.03f, 0.06f, 0.9f * opacity));
                float ang = Mathf.Atan2(fwd.x, fwd.z) * Mathf.Rad2Deg;
                Matrix4x4 oldMatrix = GUI.matrix;
                GUIUtility.RotateAroundPivot(ang, new Vector2(cx, cy));
                Color accent = CheatState.Accent;
                Color old = GUI.color;
                GUI.color = new Color(accent.r, accent.g, accent.b, opacity);
                GUI.DrawTexture(new Rect(cx - r, cy - r, r * 2f, r * 2f), arrowTex, ScaleMode.StretchToFill, true);
                GUI.color = old;
                GUI.matrix = oldMatrix;
            }
        }

        private static bool InLevel(Vector3 p, float spanX, float spanZ)
        {
            return p.x >= -2f && p.z >= -2f && p.x <= spanX + 2f && p.z <= spanZ + 2f;
        }

        private static float MapX(Rect mapRect, float worldX, float spanX)
        {
            return mapRect.x + Mathf.Clamp01(worldX / spanX) * mapRect.width;
        }

        private static float MapY(Rect mapRect, float worldZ, float spanZ)
        {
            return mapRect.yMax - Mathf.Clamp01(worldZ / spanZ) * mapRect.height;
        }
    }
}
