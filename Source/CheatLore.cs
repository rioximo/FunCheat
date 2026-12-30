using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace OpenCodeCheats
{
    // «Школьное радио» — жуткие объявления по громкоговорителю, дополняющие
    // лор школы №19. Записи открываются по мере игры и использования чита,
    // показываются пугающей плашкой поверх экрана со скрежещущим звонком и
    // хранятся в архиве (вкладка «Настройки» -> «Архив радиоузла»).
    // Радио можно выключить или стереть архив. Звук синтезируется в памяти,
    // поэтому внешние файлы не нужны.
    public static class CheatLore
    {
        public const int Count = 8;
        private const string PrefPrefix = "oc_lore_";

        private const float BannerSustain = 9.0f;
        private const float TypeDelay = 0.42f;
        private const float TypeSpeed = 0.020f;
        private const float FadeIn = 0.22f;
        private const float FadeOut = 0.65f;
        private const float BannerGap = 1.5f;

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
            "Внимание! Ученик использует постороннее программное обеспечение. Мы видим тебя. Мы всегда видели тебя в этой школе.",
            "Балди больше не может тебя поймать. Поэтому школа позвала кого-то пострашнее. Он уже идёт по коридору.",
            "Ученик прошёл сквозь стену. Учителям приказано не смотреть, как ты проходишь сквозь них. Но они смотрят.",
            "Учителя замерли. Перемена не кончится, пока ты не отвернёшься. Не проверяй, двигаются ли они, когда ты не смотришь.",
            "Свет в школе погас. Пожарной тревоги не будет. В темноте школа №19 снимает маску — и ты слышишь, как она дышит.",
            "Девятнадцатая тетрадь найдена. Внутри — твой почерк: «не выключай свет». Ты не помнишь, как писал это.",
            "Пятый этаж — последний в расписании. Но лифт всё ещё показывает шестой. Не выходи, когда двери откроются сами.",
            "Ты прошёл все пять этажей. Шестой не закрыт — он просто вычеркнут из расписания. Кабинет 19 уже открыт. Он ждёт только тебя. Оглянись."
        };

        private static readonly bool[] unlocked = new bool[Count];
        private static readonly bool[] queued = new bool[Count];
        private static readonly Queue<int> pending = new Queue<int>();
        private static int current = -1;
        private static float bannerTime;
        private static float bannerGap;
        private static float scanTimer;
        private static bool runUsedCheat;

        // Состояния триггеров на прошлом скане: запись открывается только в момент
        // включения условия. После стирания архива активные сейчас читы не открывают
        // те же записи заново, пока их не выключат и не включат снова.
        private static bool prevAnyCheat;
        private static bool prevGod;
        private static bool prevNoclip;
        private static bool prevFreeze;
        private static bool prevLights;
        private static bool prevFloor5;

        private static AudioSource scareSource;
        private static AudioClip scareClip;

        private static GUIStyle headerStyle;
        private static GUIStyle textStyle;
        private static Font styleFont;

        public static void Init()
        {
            current = -1;
            bannerTime = 0f;
            bannerGap = 0f;
            pending.Clear();
            SyncTriggers();
            for (int i = 0; i < Count; i++)
            {
                queued[i] = false;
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

        // Радио догоняет очередь объявлений: плашка не показана и в очереди пусто.
        public static bool Quiet
        {
            get { return current < 0 && pending.Count == 0; }
        }

        // Переключатель «Школьное радио» из настроек.
        public static void OnEnabledChanged(bool enabled)
        {
            if (!enabled)
            {
                StopAll();
                CheatHunt.OnLoreDisabled();
            }
            else
            {
                scanTimer = 0f;
            }
        }

        // Кнопка «Стереть архив»: удаляет все найденные записи и прогресс радио.
        public static void EraseArchive()
        {
            StopAll();
            CheatHunt.ResetEvent();
            for (int i = 0; i < Count; i++)
            {
                unlocked[i] = false;
                try
                {
                    PlayerPrefs.DeleteKey(PrefPrefix + i);
                }
                catch (Exception)
                {
                }
            }
            try
            {
                PlayerPrefs.Save();
            }
            catch (Exception)
            {
            }
            runUsedCheat = false;
            scanTimer = 0f;
            SyncTriggers();
            CheatUI.Notify("Архив радиоузла стёрт", CheatUI.Success);
        }

        // Запоминает текущее состояние триггеров без открытия записей.
        private static void SyncTriggers()
        {
            prevAnyCheat = CheatState.AnyCheatActive();
            prevGod = CheatState.GodMode;
            prevNoclip = CheatState.Noclip;
            prevFreeze = CheatState.FreezeNpcs;
            EnvironmentController ec = CheatState.Ec;
            prevLights = ec != null && IsSchoolLightsOut(ec);
            prevFloor5 = false;
            try
            {
                prevFloor5 = CheatFloors.CurrentFloor() >= 5;
            }
            catch (Exception)
            {
            }
        }

        // Вызывается хуком после завершения этажа (Harmony-патч BaseGameManager.FinishLevel).
        public static void OnLevelFinished(BaseGameManager manager)
        {
            if (manager == null || !CheatState.LoreEnabled)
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
            if (!CheatState.LoreEnabled)
            {
                return;
            }
            TryUnlock(IdxNotebooks);
        }

        public static void Update()
        {
            if (!CheatState.LoreEnabled)
            {
                if (current >= 0 || pending.Count > 0)
                {
                    StopAll();
                }
                return;
            }

            UpdateBanner(Time.unscaledDeltaTime);

            EnvironmentController ec = CheatState.Ec;
            PlayerManager pm = CheatState.Player;
            if (ec == null || pm == null)
            {
                if (IsMainMenu())
                {
                    runUsedCheat = false;
                }
                prevAnyCheat = false;
                prevGod = false;
                prevNoclip = false;
                prevFreeze = false;
                prevLights = false;
                prevFloor5 = false;
                return;
            }

            scanTimer -= Time.unscaledDeltaTime;
            if (scanTimer > 0f)
            {
                return;
            }
            scanTimer = 0.25f;

            bool any = CheatState.AnyCheatActive();
            bool god = CheatState.GodMode;
            bool noclip = CheatState.Noclip;
            bool freeze = CheatState.FreezeNpcs;
            bool lights = IsSchoolLightsOut(ec);
            bool floor5 = false;
            try
            {
                floor5 = CheatFloors.CurrentFloor() >= 5;
            }
            catch (Exception)
            {
            }

            if (any)
            {
                runUsedCheat = true;
                if (!prevAnyCheat)
                {
                    TryUnlock(IdxCall);
                }
            }
            if (god && !prevGod)
            {
                TryUnlock(IdxGod);
            }
            if (noclip && !prevNoclip)
            {
                TryUnlock(IdxNoclip);
            }
            if (freeze && !prevFreeze)
            {
                TryUnlock(IdxFreeze);
            }
            if (lights && !prevLights)
            {
                TryUnlock(IdxLights);
            }
            if (floor5 && !prevFloor5)
            {
                TryUnlock(IdxFloor5);
            }

            prevAnyCheat = any;
            prevGod = god;
            prevNoclip = noclip;
            prevFreeze = freeze;
            prevLights = lights;
            prevFloor5 = floor5;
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
            if (!CheatState.LoreEnabled || index < 0 || index >= Count || unlocked[index])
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
                PlayScare();
            }
            bannerTime += dt;
            if (bannerTime >= BannerSustain)
            {
                current = -1;
                bannerGap = BannerGap;
            }
        }

        private static void StopAll()
        {
            current = -1;
            bannerTime = 0f;
            bannerGap = 0f;
            pending.Clear();
            for (int i = 0; i < Count; i++)
            {
                queued[i] = false;
            }
            StopAudio();
        }

        private static void StopAudio()
        {
            if (scareSource != null)
            {
                try
                {
                    scareSource.Stop();
                }
                catch (Exception)
                {
                }
            }
        }

        // ------------------------------------------------------------------ sound

        private static void PlayScare()
        {
            try
            {
                if (scareClip == null)
                {
                    scareClip = BuildScareClip();
                }
                if (scareClip == null)
                {
                    return;
                }
                if (scareSource == null)
                {
                    GameObject go = new GameObject("OpenCodeCheats_RadioScare");
                    UnityEngine.Object.DontDestroyOnLoad(go);
                    scareSource = go.AddComponent<AudioSource>();
                    scareSource.playOnAwake = false;
                    scareSource.loop = false;
                    scareSource.spatialBlend = 0f;
                    scareSource.volume = 0.55f;
                    scareSource.ignoreListenerPause = true;
                    scareSource.bypassEffects = true;
                    scareSource.bypassListenerEffects = true;
                    scareSource.bypassReverbZones = true;
                    scareSource.priority = 0;
                }
                scareSource.Stop();
                scareSource.clip = scareClip;
                scareSource.Play();
            }
            catch (Exception)
            {
            }
        }

        // Жуткий радиосигнал: треск помех, низкий гул, расстроенный звонок
        // (малые секунды) и глухой удар в конце. Полностью синтезируется в памяти.
        private static AudioClip BuildScareClip()
        {
            const int rate = 44100;
            const float length = 2.9f;
            int total = (int)(rate * length);
            float[] data = new float[total];

            // 1) Низкий «дышащий» гул (две расстроенные низкие волны).
            for (int i = 0; i < total; i++)
            {
                float t = (float)i / rate;
                float env = Mathf.Clamp01(t / 0.25f) * Mathf.Clamp01((length - t) / 0.6f);
                float breath = 0.55f + 0.45f * Mathf.Sin(2f * Mathf.PI * 0.83f * t - 1.1f);
                float drone = Mathf.Sin(2f * Mathf.PI * 55f * t) * 0.55f +
                              Mathf.Sin(2f * Mathf.PI * 58.4f * t + 0.7f) * 0.38f +
                              Mathf.Sin(2f * Mathf.PI * 110.6f * t) * 0.16f;
                data[i] += drone * env * breath * 0.16f;
            }

            // 2) Радиопомехи в начале и короткий треск ближе к концу.
            uint seed = 987654321u;
            float[] bStart = new float[] { 0f, 2.18f };
            float[] bLen = new float[] { 0.34f, 0.26f };
            for (int b = 0; b < bStart.Length; b++)
            {
                int start = (int)(bStart[b] * rate);
                int len = (int)(bLen[b] * rate);
                float prev = 0f;
                for (int i = 0; i < len && start + i < total; i++)
                {
                    seed = seed * 1664525u + 1013904223u;
                    float white = ((seed >> 8) & 0xFFFF) / 32768f - 1f;
                    float lp = prev * 0.55f + white * 0.45f;
                    prev = lp;
                    float hp = white - lp;
                    float w = (float)i / len;
                    float env = b == 0
                        ? Mathf.Sin(Mathf.PI * Mathf.Min(1f, w * 1.15f))
                        : Mathf.Sin(Mathf.PI * w);
                    float crackle = 0.65f + 0.35f * Mathf.Sin(2f * Mathf.PI * 43f * i / rate + b);
                    data[start + i] += (lp * 0.42f + hp * 0.58f) * env * crackle * 0.20f;
                }
            }

            // 3) Расстроенный звонок: E5 против D#5, затем C5 против B4.
            float[] notes = new float[] { 659.25f, 622.25f, 523.25f, 493.88f };
            float[] starts = new float[] { 0.26f, 0.34f, 0.95f, 1.03f };
            float[] lens = new float[] { 1.5f, 1.6f, 1.7f, 1.85f };
            float[] gains = new float[] { 0.30f, 0.20f, 0.32f, 0.22f };
            for (int n = 0; n < notes.Length; n++)
            {
                int start = (int)(starts[n] * rate);
                int len = (int)(lens[n] * rate);
                for (int i = 0; i < len && start + i < total; i++)
                {
                    float t = (float)i / rate;
                    float attack = Mathf.Clamp01(t / 0.018f);
                    float decay = Mathf.Exp(-2.1f * t / lens[n]);
                    float droop = 1f - 0.035f * t / lens[n];
                    float vibrato = 1f + 0.004f * Mathf.Sin(2f * Mathf.PI * 3.1f * t);
                    float phase = 2f * Mathf.PI * notes[n] * droop * vibrato * t;
                    float s = Mathf.Sin(phase) * 0.72f +
                              Mathf.Sin(phase * 2.0f + 0.4f) * 0.22f +
                              Mathf.Sin(phase * 2.76f) * 0.10f +
                              Mathf.Sin(phase * 5.40f) * 0.05f;
                    data[start + i] += s * attack * decay * gains[n];
                }
            }

            // 4) Глухой низкий удар в конце.
            int thudStart = (int)(2.30f * rate);
            int thudLen = (int)(0.5f * rate);
            for (int i = 0; i < thudLen && thudStart + i < total; i++)
            {
                float t = (float)i / rate;
                float env = Mathf.Clamp01(t / 0.01f) * Mathf.Exp(-9f * t);
                data[thudStart + i] += Mathf.Sin(2f * Mathf.PI * (48f - 22f * t) * t) * env * 0.30f;
            }

            for (int i = 0; i < total; i++)
            {
                data[i] = Mathf.Clamp(data[i], -0.92f, 0.92f);
            }
            AudioClip clip = AudioClip.Create("FunCheatSchoolRadioScare", total, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        public static void Cleanup()
        {
            if (scareSource != null)
            {
                try
                {
                    UnityEngine.Object.Destroy(scareSource.gameObject);
                }
                catch (Exception)
                {
                }
                scareSource = null;
            }
            if (scareClip != null)
            {
                try
                {
                    UnityEngine.Object.Destroy(scareClip);
                }
                catch (Exception)
                {
                }
                scareClip = null;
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
            headerStyle.normal.textColor = new Color(1f, 0.45f, 0.42f, 1f);
            headerStyle.alignment = TextAnchor.MiddleLeft;
            headerStyle.wordWrap = false;
            headerStyle.clipping = TextClipping.Clip;
            headerStyle.padding = new RectOffset(0, 0, 0, 0);
            headerStyle.margin = new RectOffset(0, 0, 0, 0);

            textStyle = new GUIStyle();
            textStyle.font = font;
            textStyle.fontSize = 16;
            textStyle.fontStyle = FontStyle.Normal;
            textStyle.normal.textColor = new Color(0.95f, 0.92f, 0.90f, 1f);
            textStyle.alignment = TextAnchor.UpperLeft;
            textStyle.wordWrap = true;
            textStyle.clipping = TextClipping.Clip;
            textStyle.padding = new RectOffset(0, 0, 0, 0);
            textStyle.margin = new RectOffset(0, 0, 0, 0);
        }

        private static string ScrambleOrType(string full, float t)
        {
            if (string.IsNullOrEmpty(full))
            {
                return "";
            }
            if (t < 0.45f)
            {
                const string glyphs = "#@%&?!/\\*+=<>";
                int n = Mathf.Min(full.Length, 6 + Mathf.FloorToInt(t * 46f));
                int tick = Mathf.FloorToInt(t * 28f);
                char[] buf = new char[n];
                for (int i = 0; i < n; i++)
                {
                    int h = Mathf.Abs((current + 1) * 7919 + i * 104729 + tick * 97);
                    buf[i] = glyphs[h % glyphs.Length];
                }
                return new string(buf);
            }
            int chars = Mathf.Clamp(Mathf.FloorToInt((t - TypeDelay) / TypeSpeed), 0, full.Length);
            return chars >= full.Length ? full : full.Substring(0, chars);
        }

        public static void Draw()
        {
            if (current < 0 || CheatState.MenuOpen || !CheatState.LoreEnabled)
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

            Color old = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, alpha);

            bool finale = current == IdxFinal;
            float severity = finale ? 1.35f : 1f;

            // Мерцание и кровавая вспышка в начале записи.
            float flicker = 0.5f + 0.5f * Mathf.Sin(t * 29f) * Mathf.Sin(t * 11.3f + 0.8f);
            float flash = Mathf.Clamp01(1f - t / 0.55f);
            float strobe = 0.5f + 0.5f * Mathf.Sin(t * 62f);

            // 1) Затемнение экрана и красная вспышка.
            float dim = (0.14f + 0.10f * flicker + 0.12f * flash * strobe) * severity;
            CheatUI.Fill(new Rect(0f, 0f, Screen.width, Screen.height),
                new Color(0.02f, 0f, 0f, Mathf.Clamp01(dim)));
            if (flash > 0f)
            {
                CheatUI.Fill(new Rect(0f, 0f, Screen.width, Screen.height),
                    new Color(0.55f, 0.02f, 0.02f, 0.20f * flash * strobe));
            }

            // 2) Тёмно-красная виньетка по краям экрана.
            int bands = 8;
            float edgeV = Mathf.Min(150f, Screen.height * 0.17f);
            float edgeH = Mathf.Min(220f, Screen.width * 0.15f);
            float vBase = (0.22f + 0.10f * flicker) * severity;
            for (int i = 0; i < bands; i++)
            {
                float k = 1f - (float)i / bands;
                float a = vBase * k * k;
                float th = edgeV / bands;
                float tw = edgeH / bands;
                Color c = new Color(0.30f, 0.01f, 0.02f, a);
                CheatUI.Fill(new Rect(0f, i * th, Screen.width, th + 0.5f), c);
                CheatUI.Fill(new Rect(0f, Screen.height - (i + 1) * th, Screen.width, th + 0.5f), c);
                CheatUI.Fill(new Rect(i * tw, 0f, tw + 0.5f, Screen.height), c);
                CheatUI.Fill(new Rect(Screen.width - (i + 1) * tw, 0f, tw + 0.5f, Screen.height), c);
            }

            // 3) Плашка с дрожанием и глитч-полосами.
            float jitter = 0f;
            if (t < 0.8f)
            {
                jitter = Mathf.Sin(t * 91f) * 4.5f * (1f - t / 0.8f);
            }
            else if (Mathf.Sin(t * 23f) > 0.9f)
            {
                jitter = Mathf.Sin(t * 173f) * 2.5f;
            }
            float w = Mathf.Min(Screen.width - 48f, 760f);
            float h = 104f;
            Rect r = new Rect((Screen.width - w) * 0.5f + jitter, 20f, w, h);
            float bannerAlpha = 0.90f + 0.10f * flicker;

            CheatUI.RoundRect(new Rect(r.x + 2f, r.y + 5f, r.width, r.height), 14f,
                new Color(0f, 0f, 0f, 0.55f * bannerAlpha));
            CheatUI.RoundRect(r, 14f, new Color(0.050f, 0.007f, 0.010f, 0.96f * bannerAlpha));
            CheatUI.RoundRectOutline(r, 14f, new Color(0.78f, 0.05f, 0.07f, 0.90f * bannerAlpha), 1.5f);
            CheatUI.Fill(new Rect(r.x + 14f, r.y + 1f, r.width - 28f, 1.5f),
                new Color(0.90f, 0.08f, 0.10f, 0.65f * bannerAlpha * (0.5f + 0.5f * strobe)));

            if (t < 1.2f || Mathf.Sin(t * 19f) > 0.72f)
            {
                float gy = r.y + 12f + Mathf.Abs(Mathf.Sin(t * 53f + 1.3f)) * (h - 26f);
                CheatUI.Fill(new Rect(r.x + 8f, gy, r.width - 16f, 2f),
                    new Color(0.95f, 0.12f, 0.14f, 0.40f * bannerAlpha));
                float gx = r.x + 10f + Mathf.Abs(Mathf.Sin(t * 71f)) * (r.width - 130f);
                CheatUI.Fill(new Rect(gx, r.y + 4f, 60f, 2f),
                    new Color(1f, 0.85f, 0.85f, 0.25f * bannerAlpha));
            }

            // Мигающая красная точка «в эфире».
            float pulse = 0.35f + 0.65f * Mathf.Abs(Mathf.Sin(t * 5.5f));
            CheatUI.Circle(new Rect(r.x + 17f, r.y + 15f, 11f, 11f),
                new Color(0.92f, 0.06f, 0.08f, 0.22f * bannerAlpha));
            CheatUI.Circle(new Rect(r.x + 20f, r.y + 18f, 5f, 5f),
                new Color(0.95f, 0.10f, 0.12f, (0.45f + 0.55f * pulse) * bannerAlpha));

            string header = CheatLoc.T("ШКОЛЬНОЕ РАДИО") + " · " + CheatLoc.T("ЗАПИСЬ") + " " +
                (current + 1) + "/" + Count + " · " + CheatLoc.T("В ЭФИРЕ");
            GUI.color = new Color(0.85f, 0.06f, 0.08f, alpha * bannerAlpha * 0.65f);
            GUI.Label(new Rect(r.x + 35f, r.y + 11f, r.width - 50f, 20f), header, headerStyle);
            GUI.color = new Color(1f, 1f, 1f, alpha * bannerAlpha);
            GUI.Label(new Rect(r.x + 34f, r.y + 10f, r.width - 50f, 20f), header, headerStyle);

            string full = CheatLoc.T(Texts[current]);
            string shown = ScrambleOrType(full, t);
            float glitchX = Mathf.Sin(t * 47f) > 0.8f ? 2.5f : 0f;
            GUI.color = new Color(0.85f, 0.06f, 0.08f, alpha * bannerAlpha * (0.35f + 0.35f * flicker));
            GUI.Label(new Rect(r.x + 21.5f + glitchX, r.y + 35f, r.width - 40f, h - 42f), shown, textStyle);
            GUI.color = new Color(1f, 1f, 1f, alpha * bannerAlpha);
            GUI.Label(new Rect(r.x + 20f, r.y + 33f, r.width - 40f, h - 42f), shown, textStyle);
            GUI.color = old;
        }
    }
}
