using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace OpenCodeCheats
{
    // «Школьное радио» — скрытые объявления по громкоговорителю, дополняющие
    // лор школы №19. Записи открываются по мере игры и использования чита,
    // показываются плашкой поверх экрана со звонком и хранятся в архиве
    // (вкладка «Настройки» -> «Архив радиоузла»). Звук синтезируется в памяти,
    // поэтому внешние файлы не нужны.
    public static class CheatLore
    {
        public const int Count = 8;
        private const string PrefPrefix = "oc_lore_";

        private const float BannerSustain = 7.4f;
        private const float TypeDelay = 0.25f;
        private const float TypeSpeed = 0.022f;
        private const float FadeIn = 0.35f;
        private const float FadeOut = 0.6f;
        private const float BannerGap = 1.2f;

        // 1. Первый чит в забеге       2. Бессмертие          3. Noclip
        // 4. Заморозка NPC             5. Свет выключен       6. Все тетради
        // 7. Пятый этаж                8. Финал (все 5 этажей)
        private const int IdxCall = 0;
        private const int IdxGod = 1;
        private const int IdxNoclip = 2;
        private const int IdxFreeze = 3;
        private const int IdxLights = 4;
        private const int IdxNotebooks = 5;
        private const int IdxFloor5 = 6;
        private const int IdxFinal = 7;

        private static readonly string[] Texts = new string[]
        {
            "Внимание! Ученик использует постороннее программное обеспечение. Администрация уже в курсе.",
            "Балди больше не может тебя поймать. Но он всё ещё помнит твоё имя.",
            "Ученик прошёл сквозь стену. Просьба к учителям не подавать виду, что стен здесь нет.",
            "Учителя замерли. Перемена длится дольше, чем кажется.",
            "Свет в школе погас. Пожарной тревоги не будет: сегодня в школе №19 тихий час.",
            "Девятнадцатая тетрадь найдена. Внутри только одна запись: «не выключай свет».",
            "Пятый этаж — последний в расписании. Но в старом плане школы есть ещё один.",
            "Ты прошёл все пять этажей. Шестой не закрыт — он просто вычеркнут из расписания. Кабинет 19 ждёт."
        };

        private static readonly bool[] unlocked = new bool[Count];
        private static readonly bool[] queued = new bool[Count];
        private static readonly Queue<int> pending = new Queue<int>();
        private static int current = -1;
        private static float bannerTime;
        private static float bannerGap;
        private static float scanTimer;
        private static bool runUsedCheat;

        private static AudioSource chimeSource;
        private static AudioClip chimeClip;

        private static GUIStyle headerStyle;
        private static GUIStyle textStyle;
        private static Font styleFont;

        public static void Init()
        {
            for (int i = 0; i < Count; i++)
            {
                bool on = false;
                try
                {
                    on = PlayerPrefs.GetInt(PrefPrefix + i, 0) == 1;
                }
                catch (Exception)
                {
                }
                unlocked[i] = on;
            }
        }

        public static bool IsUnlocked(int index)
        {
            return index >= 0 && index < Count && unlocked[index];
        }

        public static int UnlockedCount()
        {
            int n = 0;
            for (int i = 0; i < Count; i++)
            {
                if (unlocked[i]) n++;
            }
            return n;
        }

        public static string TextAt(int index)
        {
            if (index < 0 || index >= Count) return "";
            return Texts[index];
        }

        public static bool Active
        {
            get { return current >= 0; }
        }

        // Вызывается хуком после завершения этажа (Harmony-патч BaseGameManager.FinishLevel).
        public static void OnLevelFinished(BaseGameManager manager)
        {
            if (manager == null)
            {
                return;
            }
            try
            {
                if (CheatState.AnyCheatActive())
                {
                    runUsedCheat = true;
                }
            }
            catch (Exception)
            {
            }
            if (!runUsedCheat)
            {
                return;
            }
            bool final = false;
            try
            {
                final = manager.levelObject != null && manager.levelObject.finalLevel;
            }
            catch (Exception)
            {
            }
            try
            {
                if (!final && !(manager is EndlessGameManager))
                {
                    if (manager.CurrentLevel >= 5)
                    {
                        final = true;
                    }
                }
            }
            catch (Exception)
            {
            }
            if (final)
            {
                TryUnlock(IdxFinal);
            }
        }

        public static void NotifyNotebooksCollected()
        {
            TryUnlock(IdxNotebooks);
        }

        public static void Update()
        {
            UpdateBanner(Time.unscaledDeltaTime);

            EnvironmentController ec = CheatState.Ec;
            PlayerManager pm = CheatState.Player;
            if (ec == null || pm == null)
            {
                if (IsMainMenu())
                {
                    runUsedCheat = false;
                }
                return;
            }

            scanTimer -= Time.unscaledDeltaTime;
            if (scanTimer > 0f)
            {
                return;
            }
            scanTimer = 0.25f;

            if (CheatState.AnyCheatActive())
            {
                runUsedCheat = true;
                TryUnlock(IdxCall);
            }
            if (CheatState.GodMode)
            {
                TryUnlock(IdxGod);
            }
            if (CheatState.Noclip)
            {
                TryUnlock(IdxNoclip);
            }
            if (CheatState.FreezeNpcs)
            {
                TryUnlock(IdxFreeze);
            }
            if (IsSchoolLightsOut(ec))
            {
                TryUnlock(IdxLights);
            }
            try
            {
                if (CheatFloors.CurrentFloor() >= 5)
                {
                    TryUnlock(IdxFloor5);
                }
            }
            catch (Exception)
            {
            }
        }

        private static bool IsMainMenu()
        {
            try
            {
                return string.Equals(SceneManager.GetActiveScene().name, "MainMenu",
                    StringComparison.OrdinalIgnoreCase);
            }
            catch (Exception)
            {
                return false;
            }
        }

        private static bool IsSchoolLightsOut(EnvironmentController ec)
        {
            try
            {
                if (ec.lights == null)
                {
                    return false;
                }
                int withLight = 0;
                int on = 0;
                for (int i = 0; i < ec.lights.Count; i++)
                {
                    Cell c = ec.lights[i];
                    if (c == null || !c.hasLight)
                    {
                        continue;
                    }
                    withLight++;
                    if (c.lightOn)
                    {
                        on++;
                    }
                }
                return withLight >= 5 && on == 0;
            }
            catch (Exception)
            {
                return false;
            }
        }

        private static void TryUnlock(int index)
        {
            if (index < 0 || index >= Count || unlocked[index])
            {
                return;
            }
            unlocked[index] = true;
            try
            {
                PlayerPrefs.SetInt(PrefPrefix + index, 1);
                PlayerPrefs.Save();
            }
            catch (Exception)
            {
            }
            if (queued[index] || current == index)
            {
                return;
            }
            queued[index] = true;
            pending.Enqueue(index);
        }

        private static void UpdateBanner(float dt)
        {
            // Пока открыто меню чита, плашка ждёт и не тратит время показа.
            if (CheatState.MenuOpen)
            {
                return;
            }
            if (current < 0)
            {
                if (pending.Count == 0)
                {
                    bannerGap = 0f;
                    return;
                }
                if (bannerGap > 0f)
                {
                    bannerGap -= dt;
                    return;
                }
                current = pending.Dequeue();
                queued[current] = false;
                bannerTime = 0f;
                PlayChime();
            }
            bannerTime += dt;
            if (bannerTime >= BannerSustain)
            {
                current = -1;
                bannerGap = BannerGap;
            }
        }

        // ------------------------------------------------------------------ sound

        private static void PlayChime()
        {
            try
            {
                if (chimeClip == null)
                {
                    chimeClip = BuildChimeClip();
                }
                if (chimeClip == null)
                {
                    return;
                }
                if (chimeSource == null)
                {
                    GameObject go = new GameObject("OpenCodeCheats_RadioChime");
                    UnityEngine.Object.DontDestroyOnLoad(go);
                    chimeSource = go.AddComponent<AudioSource>();
                    chimeSource.playOnAwake = false;
                    chimeSource.loop = false;
                    chimeSource.spatialBlend = 0f;
                    chimeSource.volume = 0.42f;
                    chimeSource.ignoreListenerPause = true;
                    chimeSource.bypassEffects = true;
                    chimeSource.bypassListenerEffects = true;
                    chimeSource.bypassReverbZones = true;
                    chimeSource.priority = 0;
                }
                chimeSource.Stop();
                chimeSource.clip = chimeClip;
                chimeSource.Play();
            }
            catch (Exception)
            {
            }
        }

        // Школьный звонок «дин-дон» (E5 -> C5) с щелчком громкоговорителя.
        private static AudioClip BuildChimeClip()
        {
            const int rate = 44100;
            float[] notes = new float[] { 659.25f, 523.25f };
            float[] starts = new float[] { 0f, 0.42f };
            float[] lens = new float[] { 0.55f, 0.80f };
            int total = (int)(rate * 1.3f);
            float[] data = new float[total];
            for (int n = 0; n < notes.Length; n++)
            {
                int start = (int)(starts[n] * rate);
                int len = (int)(lens[n] * rate);
                for (int i = 0; i < len && start + i < total; i++)
                {
                    float t = (float)i / rate;
                    float attack = Mathf.Clamp01(t / 0.012f);
                    float decay = Mathf.Exp(-4.2f * t / lens[n]);
                    float vibrato = 1f + 0.0015f * Mathf.Sin(2f * Mathf.PI * 4.5f * t);
                    float phase = 2f * Mathf.PI * notes[n] * vibrato * t;
                    float s = Mathf.Sin(phase) + 0.28f * Mathf.Sin(phase * 2f) + 0.10f * Mathf.Sin(phase * 3f);
                    data[start + i] += s * attack * decay * 0.42f;
                }
            }
            int click = (int)(rate * 0.045f);
            uint seed = 12345u;
            for (int i = 0; i < click && i < total; i++)
            {
                seed = seed * 1664525u + 1013904223u;
                float noise = ((seed >> 8) & 0xFFFF) / 32768f - 1f;
                float env = 1f - (float)i / click;
                data[i] += noise * env * env * 0.16f;
            }
            AudioClip clip = AudioClip.Create("FunCheatRadioChime", total, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        public static void Cleanup()
        {
            if (chimeSource != null)
            {
                try
                {
                    UnityEngine.Object.Destroy(chimeSource.gameObject);
                }
                catch (Exception)
                {
                }
                chimeSource = null;
            }
            if (chimeClip != null)
            {
                try
                {
                    UnityEngine.Object.Destroy(chimeClip);
                }
                catch (Exception)
                {
                }
                chimeClip = null;
            }
        }

        // ------------------------------------------------------------------ drawing

        private static void EnsureBannerStyles()
        {
            Font font = CheatUI.TextFont;
            if (headerStyle != null && styleFont == font)
            {
                return;
            }
            styleFont = font;

            headerStyle = new GUIStyle();
            headerStyle.font = font;
            headerStyle.fontSize = 12;
            headerStyle.fontStyle = FontStyle.Bold;
            headerStyle.normal.textColor = CheatUI.Warning;
            headerStyle.alignment = TextAnchor.MiddleLeft;
            headerStyle.wordWrap = false;
            headerStyle.clipping = TextClipping.Clip;
            headerStyle.padding = new RectOffset(0, 0, 0, 0);
            headerStyle.margin = new RectOffset(0, 0, 0, 0);

            textStyle = new GUIStyle();
            textStyle.font = font;
            textStyle.fontSize = 15;
            textStyle.fontStyle = FontStyle.Normal;
            textStyle.normal.textColor = CheatUI.Ink;
            textStyle.alignment = TextAnchor.UpperLeft;
            textStyle.wordWrap = true;
            textStyle.clipping = TextClipping.Clip;
            textStyle.padding = new RectOffset(0, 0, 0, 0);
            textStyle.margin = new RectOffset(0, 0, 0, 0);
        }

        public static void Draw()
        {
            if (current < 0 || CheatState.MenuOpen)
            {
                return;
            }
            if (Event.current == null || Event.current.type != EventType.Repaint)
            {
                return;
            }
            CheatUI.EnsureStyles();
            EnsureBannerStyles();

            float t = bannerTime;
            float alpha = Mathf.Clamp01(t / FadeIn) * Mathf.Clamp01((BannerSustain - t) / FadeOut);
            if (alpha <= 0f)
            {
                return;
            }
            string full = CheatLoc.T(Texts[current]);
            int chars = Mathf.Clamp(Mathf.FloorToInt((t - TypeDelay) / TypeSpeed), 0, full.Length);
            string shown = chars >= full.Length ? full : full.Substring(0, Mathf.Max(0, chars));

            float w = Mathf.Min(Screen.width - 48f, 720f);
            float h = 88f;
            Rect r = new Rect((Screen.width - w) * 0.5f, 20f, w, h);
            Color old = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, alpha);

            CheatUI.RoundRect(new Rect(r.x + 1f, r.y + 4f, r.width, r.height), 16f, new Color(0f, 0f, 0f, 0.34f));
            CheatUI.RoundRect(r, 16f, new Color(CheatUI.Surface.r, CheatUI.Surface.g, CheatUI.Surface.b, 0.95f));
            CheatUI.RoundRectOutline(r, 16f,
                new Color(CheatUI.Warning.r, CheatUI.Warning.g, CheatUI.Warning.b, 0.55f), 1f);

            float pulse = 0.55f + 0.45f * Mathf.Sin(t * 6f);
            CheatUI.Circle(new Rect(r.x + 18f, r.y + 17f, 8f, 8f),
                new Color(CheatUI.Warning.r, CheatUI.Warning.g, CheatUI.Warning.b, 0.4f + 0.6f * pulse));

            string header = CheatLoc.T("ШКОЛЬНОЕ РАДИО") + " · " + CheatLoc.T("ЗАПИСЬ") + " " +
                (current + 1) + "/" + Count;
            GUI.Label(new Rect(r.x + 34f, r.y + 10f, r.width - 50f, 20f), header, headerStyle);
            GUI.Label(new Rect(r.x + 20f, r.y + 32f, r.width - 40f, h - 40f), shown, textStyle);
            GUI.color = old;
        }
    }
}
