using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using UnityEngine;

namespace OpenCodeCheats
{
    // "Null Style" — отдельный сценарий, не входящий в RandomEventType.
    // Baldi начинает фразу, замирает на полуслове, все NPC исчезают,
    // тетради сбрасываются, а по школе начинает гоняться Null.
    // Когда игрок собирает все тетради, мир возвращается в норму.
    internal static class CheatNullStyle
    {
        private const string VoiceResource = "OpenCodeCheats.NullVoice.wav";
        private const float VoiceFreezeTime = 4.35f;
        private const float NoVoiceFreezeTime = 1.2f;
        private const float FreezeHoldTime = 0.9f;
        private const float NullBaseSpeed = 8.5f;
        private const float NullMaxSpeed = 13f;
        private const float NullCatchDistance = 1.6f;
        private const float CatchCooldownTime = 2f;
        private const float CatchFlashTime = 0.35f;

        private enum Phase
        {
            Idle,
            Voice,
            Freeze,
            Chase
        }

        private static Phase phase = Phase.Idle;
        private static float timer;
        private static float chaseTime;
        private static float catchCooldown;
        private static float catchFlash;
        private static float nullBob;

        private static EnvironmentController ec;
        private static PlayerManager player;
        private static BaseGameManager manager;
        private static Baldi baldi;

        private static GameObject nullObject;
        private static AudioSource voiceSource;
        private static AudioClip voiceClip;
        private static Sprite nullSprite;
        private static Texture2D flashTexture;
        private static bool voicePaused;

        private static readonly List<NPC> npcRefs = new List<NPC>();
        private static readonly List<bool> npcWasActive = new List<bool>();
        private static readonly List<Notebook> notebookRefs = new List<Notebook>();
        private static readonly List<bool> notebookWasCollected = new List<bool>();
        private static readonly List<bool> notebookWasHidden = new List<bool>();

        private static int savedFoundNotebooks;
        private static int savedMissedNotebooks;
        private static bool savedAllNotebooksFound;
        private static float savedNotebookAngerVal;
        private static int savedNotebookTotal;

        private static bool baldiSnapshot;
        private static float baldiSavedAnger;
        private static float baldiSavedBaseAnger;
        private static bool baldiSavedFrozen;
        private static Animator[] baldiAnimators;
        private static float[] baldiAnimatorSpeeds;

        private static bool blockSnapshot;

        public static bool IsActive
        {
            get { return phase != Phase.Idle; }
        }

        public static bool HasVoice
        {
            get { return voiceClip != null; }
        }

        public static bool NullExists
        {
            get { return nullObject != null; }
        }

        public static bool VoicePlaying
        {
            get { return voiceSource != null && voiceSource.isPlaying; }
        }

        public static float VoiceTime
        {
            get { return voiceSource == null ? -1f : voiceSource.time; }
        }

        public static float VoiceLength
        {
            get { return voiceClip == null ? -1f : voiceClip.length; }
        }

        public static bool VoiceDry
        {
            get
            {
                return voiceSource != null && voiceSource.spatialBlend <= 0.001f &&
                       voiceSource.bypassEffects && voiceSource.bypassListenerEffects &&
                       voiceSource.bypassReverbZones;
            }
        }

        public static int FoundNotebooks
        {
            get { return manager == null ? 0 : manager.FoundNotebooks; }
        }

        public static int TotalNotebooks
        {
            get { return manager == null ? 0 : manager.NotebookTotal; }
        }

        public static int ActiveNpcCount
        {
            get
            {
                if (ec == null || ec.Npcs == null)
                {
                    return 0;
                }
                int count = 0;
                for (int i = 0; i < ec.Npcs.Count; i++)
                {
                    NPC npc = ec.Npcs[i];
                    if (npc != null && npc.gameObject != null && npc.gameObject.activeSelf)
                    {
                        count++;
                    }
                }
                return count;
            }
        }

        public static float NullDistance
        {
            get
            {
                if (nullObject == null || player == null)
                {
                    return -1f;
                }
                return Vector3.Distance(nullObject.transform.position, player.transform.position);
            }
        }

        public static string PhaseText()
        {
            switch (phase)
            {
                case Phase.Voice: return "Голос";
                case Phase.Freeze: return "Замирание";
                case Phase.Chase: return "Погоня";
                default: return "Не активно";
            }
        }

        public static string NotebookText()
        {
            if (phase == Phase.Idle || manager == null)
            {
                return "—";
            }
            return manager.FoundNotebooks.ToString() + " / " + manager.NotebookTotal.ToString();
        }

        public static void Start()
        {
            if (phase != Phase.Idle)
            {
                CheatUI.Notify("Null Style уже активен", CheatUI.Warning);
                return;
            }

            EnvironmentController current = CheatState.Ec;
            PlayerManager pm = CheatState.Player;
            BaseGameManager gm = Singleton<BaseGameManager>.Instance;
            if (current == null || pm == null || gm == null)
            {
                CheatUI.Notify("Нет активного уровня", CheatUI.Danger);
                return;
            }

            ec = current;
            player = pm;
            manager = gm;
            phase = Phase.Voice;
            timer = 0f;
            chaseTime = 0f;
            catchCooldown = 0f;
            catchFlash = 0f;
            nullBob = 0f;
            voicePaused = false;
            baldi = null;
            baldiSnapshot = false;
            baldiAnimators = null;
            baldiAnimatorSpeeds = null;
            nullObject = null;
            voiceSource = null;

            SnapshotWorld();
            StopActiveEvents();
            blockSnapshot = CheatState.BlockRandomEvents;
            CheatState.BlockRandomEvents = true;

            PlayVoice();
            CheatUI.Notify("Null Style: Балди начинает говорить...", CheatUI.Warning);
        }

        public static void Stop()
        {
            if (phase == Phase.Idle)
            {
                CheatUI.Notify("Null Style не активен", CheatUI.Warning);
                return;
            }

            StopVoice();
            RestoreNotebooksSnapshot();
            RestoreManagerSnapshot();
            RestoreNpcs();
            RestoreBaldi();
            DestroyNull();
            RestoreBlockFlag();

            CheatUI.Notify("Null Style остановлен", CheatUI.Success);
            ClearSnapshots();
            phase = Phase.Idle;
        }

        public static void Update()
        {
            if (phase == Phase.Idle)
            {
                return;
            }

            if (catchFlash > 0f)
            {
                catchFlash -= Time.unscaledDeltaTime;
            }

            EnvironmentController current = CheatState.Ec;
            if (current == null || current != ec || player == null || manager == null)
            {
                Cleanup();
                return;
            }

            PauseVoice(CheatState.MenuOpen);

            float dt = Time.deltaTime;
            if (dt <= 0f)
            {
                return;
            }

            timer += dt;
            switch (phase)
            {
                case Phase.Voice:
                {
                    float freezeAt = voiceSource != null ? VoiceFreezeTime : NoVoiceFreezeTime;
                    if (timer >= freezeAt)
                    {
                        StopVoice();
                        FreezeBaldi();
                        phase = Phase.Freeze;
                        timer = 0f;
                        CheatUI.Notify("Балди замер на полуслове...", CheatUI.Danger);
                    }
                    break;
                }
                case Phase.Freeze:
                {
                    if (timer >= FreezeHoldTime)
                    {
                        HideNpcs();
                        ResetNotebooks();
                        SpawnNull();
                        phase = Phase.Chase;
                        timer = 0f;
                                    CheatUI.Notify("Null Style: собери все тетради", CheatUI.Warning);
                    }
                    break;
                }
                case Phase.Chase:
                {
                    chaseTime += dt;
                    HideNpcs();

                    UpdateNull(dt);
                    if (AllNotebooksCollected())
                    {
                        Complete();
                    }
                    break;
                }
            }
        }

        public static void Cleanup()
        {
            if (phase == Phase.Idle)
            {
                return;
            }

            bool sameWorld = ec != null && CheatState.Ec == ec;
            StopVoice();
            if (sameWorld)
            {
                RestoreNotebooksSnapshot();
                RestoreManagerSnapshot();
                RestoreNpcs();
                RestoreBaldi();
            }
            DestroyNull();
            RestoreBlockFlag();
            ClearSnapshots();
            phase = Phase.Idle;
        }

        public static void DrawOverlay()
        {
            if (catchFlash <= 0f)
            {
                return;
            }

            if (flashTexture == null)
            {
                flashTexture = new Texture2D(1, 1);
                flashTexture.SetPixel(0, 0, Color.white);
                flashTexture.Apply();
            }

            float alpha = Mathf.Clamp01(catchFlash / CatchFlashTime);
            GUI.color = new Color(0.8f, 0f, 0f, alpha * 0.55f);
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), flashTexture);
            GUI.color = Color.white;
        }

        // ------------------------------------------------------------ snapshot

        private static void SnapshotWorld()
        {
            npcRefs.Clear();
            npcWasActive.Clear();
            if (ec != null && ec.Npcs != null)
            {
                for (int i = 0; i < ec.Npcs.Count; i++)
                {
                    NPC npc = ec.Npcs[i];
                    if (npc == null)
                    {
                        continue;
                    }
                    npcRefs.Add(npc);
                    npcWasActive.Add(npc.gameObject != null && npc.gameObject.activeSelf);
                }
            }

            notebookRefs.Clear();
            notebookWasCollected.Clear();
            notebookWasHidden.Clear();
            if (ec != null && ec.notebooks != null)
            {
                for (int i = 0; i < ec.notebooks.Count; i++)
                {
                    Notebook notebook = ec.notebooks[i];
                    if (notebook == null)
                    {
                        continue;
                    }
                    notebookRefs.Add(notebook);
                    notebookWasCollected.Add(notebook.collected);
                    notebookWasHidden.Add(notebook.hidden);
                }
            }

            savedFoundNotebooks = GetManagerInt("foundNotebooks", 0);
            savedMissedNotebooks = GetManagerInt("missedNotebooks", 0);
            savedAllNotebooksFound = GetManagerBool("allNotebooksFound", false);
            savedNotebookAngerVal = GetManagerFloat("notebookAngerVal", 1f);
            savedNotebookTotal = manager == null ? 0 : manager.NotebookTotal;
        }

        private static void ClearSnapshots()
        {
            npcRefs.Clear();
            npcWasActive.Clear();
            notebookRefs.Clear();
            notebookWasCollected.Clear();
            notebookWasHidden.Clear();
            ec = null;
            player = null;
            manager = null;
            baldi = null;
            savedFoundNotebooks = 0;
            savedMissedNotebooks = 0;
            savedAllNotebooksFound = false;
            savedNotebookAngerVal = 1f;
            savedNotebookTotal = 0;
            baldiSnapshot = false;
            baldiAnimators = null;
            baldiAnimatorSpeeds = null;
            catchCooldown = 0f;
            catchFlash = 0f;
            chaseTime = 0f;
            nullBob = 0f;
            blockSnapshot = false;
        }

        // ------------------------------------------------------------ voice

        private static void PlayVoice()
        {
            AudioClip clip = LoadVoiceClip();
            if (clip == null)
            {
                CheatUI.Notify("Голос Null Style не загружен", CheatUI.Warning);
                return;
            }

            GameObject go = new GameObject("OpenCodeCheats_NullVoice");
            go.hideFlags = HideFlags.HideAndDontSave;
            voiceSource = go.AddComponent<AudioSource>();
            voiceSource.clip = clip;
            voiceSource.playOnAwake = false;
            voiceSource.loop = false;
            voiceSource.spatialBlend = 0f;
            voiceSource.volume = 1f;
            voiceSource.pitch = 1f;
            voiceSource.priority = 0;
            voiceSource.bypassEffects = true;
            voiceSource.bypassListenerEffects = true;
            voiceSource.bypassReverbZones = true;
            voiceSource.ignoreListenerPause = true;
            voiceSource.Play();
        }

        private static void PauseVoice(bool pause)
        {
            if (voiceSource == null)
            {
                return;
            }
            if (pause)
            {
                if (!voicePaused)
                {
                    voiceSource.Pause();
                    voicePaused = true;
                }
            }
            else if (voicePaused)
            {
                voiceSource.UnPause();
                voicePaused = false;
            }
        }

        private static void StopVoice()
        {
            if (voiceSource != null)
            {
                try
                {
                    voiceSource.Stop();
                }
                catch (Exception)
                {
                }
                UnityEngine.Object.Destroy(voiceSource.gameObject);
                voiceSource = null;
            }
            voicePaused = false;
        }

        private static AudioClip LoadVoiceClip()
        {
            if (voiceClip != null)
            {
                return voiceClip;
            }

            try
            {
                Assembly asm = Assembly.GetExecutingAssembly();
                Stream stream = asm.GetManifestResourceStream(VoiceResource);
                if (stream == null)
                {
                    string[] names = asm.GetManifestResourceNames();
                    for (int i = 0; i < names.Length; i++)
                    {
                        if (names[i].EndsWith("NullVoice.wav", StringComparison.OrdinalIgnoreCase))
                        {
                            stream = asm.GetManifestResourceStream(names[i]);
                            break;
                        }
                    }
                }
                if (stream == null)
                {
                    return null;
                }

                byte[] data;
                using (stream)
                {
                    data = new byte[stream.Length];
                    int read = 0;
                    while (read < data.Length)
                    {
                        int chunk = stream.Read(data, read, data.Length - read);
                        if (chunk <= 0)
                        {
                            break;
                        }
                        read += chunk;
                    }
                }
                if (data.Length < 44)
                {
                    return null;
                }

                int channels = 1;
                int sampleRate = 44100;
                int bits = 16;
                int dataOffset = 44;
                int dataSize = data.Length - 44;
                int pos = 12;
                while (pos + 8 <= data.Length)
                {
                    string id = Encoding.ASCII.GetString(data, pos, 4);
                    int size = BitConverter.ToInt32(data, pos + 4);
                    if (size < 0)
                    {
                        break;
                    }
                    if (id == "fmt " && pos + 24 <= data.Length)
                    {
                        channels = BitConverter.ToInt16(data, pos + 10);
                        sampleRate = BitConverter.ToInt32(data, pos + 12);
                        bits = BitConverter.ToInt16(data, pos + 22);
                    }
                    else if (id == "data")
                    {
                        dataOffset = pos + 8;
                        dataSize = Math.Min(size, data.Length - dataOffset);
                        break;
                    }
                    pos += 8 + size + (size & 1);
                }

                if (channels <= 0 || sampleRate <= 0 || bits != 16 || dataSize <= 1)
                {
                    return null;
                }

                int frameCount = dataSize / (2 * channels);
                if (frameCount <= 0)
                {
                    return null;
                }

                float[] samples = new float[frameCount];
                for (int i = 0; i < frameCount; i++)
                {
                    int index = dataOffset + i * 2 * channels;
                    int sum = 0;
                    for (int c = 0; c < channels; c++)
                    {
                        sum += BitConverter.ToInt16(data, index + c * 2);
                    }
                    samples[i] = (sum / (float)channels) / 32768f;
                }

                AudioClip clip = AudioClip.Create("OpenCodeCheats_NullVoice", frameCount, 1, sampleRate, false);
                clip.SetData(samples, 0);
                voiceClip = clip;
                return clip;
            }
            catch (Exception)
            {
                return null;
            }
        }

        // ------------------------------------------------------------ world

        private static void StopActiveEvents()
        {
            try
            {
                if (ec != null && ec.CurrentEventTypes != null && ec.CurrentEventTypes.Count > 0)
                {
                    CheatEvents.StopAllEvents();
                }
            }
            catch (Exception)
            {
            }
        }

        private static void FreezeBaldi()
        {
            baldi = ec == null ? null : ec.GetBaldi();
            if (baldi == null)
            {
                return;
            }

            baldiSnapshot = true;
            baldiSavedAnger = GetBaldiAnger();
            baldiSavedBaseAnger = baldi.baseAnger;

            Entity entity = baldi.Navigator == null ? null : baldi.Navigator.Entity;
            if (entity != null)
            {
                baldiSavedFrozen = entity.Frozen;
                entity.SetFrozen(true);
            }

            try
            {
                if (baldi.AudMan != null)
                {
                    baldi.AudMan.FlushQueue(true);
                }
            }
            catch (Exception)
            {
            }

            baldiAnimators = baldi.GetComponentsInChildren<Animator>(true);
            baldiAnimatorSpeeds = new float[baldiAnimators.Length];
            for (int i = 0; i < baldiAnimators.Length; i++)
            {
                if (baldiAnimators[i] == null)
                {
                    continue;
                }
                baldiAnimatorSpeeds[i] = baldiAnimators[i].speed;
                baldiAnimators[i].speed = 0f;
            }
        }

        private static void RestoreBaldi()
        {
            if (!baldiSnapshot)
            {
                return;
            }

            if (baldi != null)
            {
                if (baldiAnimators != null)
                {
                    for (int i = 0; i < baldiAnimators.Length; i++)
                    {
                        if (baldiAnimators[i] != null)
                        {
                            baldiAnimators[i].speed = baldiAnimatorSpeeds[i];
                        }
                    }
                }

                Entity entity = baldi.Navigator == null ? null : baldi.Navigator.Entity;
                if (entity != null)
                {
                    entity.SetFrozen(baldiSavedFrozen);
                }
                SetBaldiAnger(baldiSavedAnger);
                baldi.baseAnger = baldiSavedBaseAnger;
            }

            baldiSnapshot = false;
            baldiAnimators = null;
            baldiAnimatorSpeeds = null;
            baldi = null;
        }

        private static void HideNpcs()
        {
            if (ec == null || ec.Npcs == null)
            {
                return;
            }

            for (int i = 0; i < ec.Npcs.Count; i++)
            {
                NPC npc = ec.Npcs[i];
                if (npc == null || npc.gameObject == null)
                {
                    continue;
                }
                if (!NpcTracked(npc))
                {
                    npcRefs.Add(npc);
                    npcWasActive.Add(npc.gameObject.activeSelf);
                }
                if (npc.gameObject.activeSelf)
                {
                    npc.gameObject.SetActive(false);
                }
            }
        }

        private static bool NpcTracked(NPC npc)
        {
            for (int i = 0; i < npcRefs.Count; i++)
            {
                if (npcRefs[i] == npc)
                {
                    return true;
                }
            }
            return false;
        }

        private static void RestoreNpcs()
        {
            for (int i = 0; i < npcRefs.Count; i++)
            {
                NPC npc = npcRefs[i];
                if (npc == null || npc.gameObject == null)
                {
                    continue;
                }
                bool active = npcWasActive[i];
                if (npc.gameObject.activeSelf != active)
                {
                    npc.gameObject.SetActive(active);
                }
            }
        }

        private static void ResetNotebooks()
        {
            if (ec == null || ec.notebooks == null)
            {
                return;
            }

            for (int i = 0; i < ec.notebooks.Count; i++)
            {
                Notebook notebook = ec.notebooks[i];
                if (notebook == null)
                {
                    continue;
                }
                try
                {
                    SetNotebookCollected(notebook, false);
                    notebook.Hide(false);
                }
                catch (Exception)
                {
                }
            }

            SetManagerInt("foundNotebooks", 0);
            SetManagerInt("missedNotebooks", 0);
            SetManagerBool("allNotebooksFound", false);
            UpdateHud(0, ec.notebookTotal);
        }

        private static void RestoreNotebooksSnapshot()
        {
            for (int i = 0; i < notebookRefs.Count; i++)
            {
                Notebook notebook = notebookRefs[i];
                if (notebook == null)
                {
                    continue;
                }
                try
                {
                    SetNotebookCollected(notebook, notebookWasCollected[i]);
                    notebook.Hide(notebookWasHidden[i]);
                }
                catch (Exception)
                {
                }
            }
        }

        private static void RestoreManagerSnapshot()
        {
            SetManagerInt("foundNotebooks", savedFoundNotebooks);
            SetManagerInt("missedNotebooks", savedMissedNotebooks);
            SetManagerBool("allNotebooksFound", savedAllNotebooksFound);
            SetManagerFloat("notebookAngerVal", savedNotebookAngerVal);
            UpdateHud(savedFoundNotebooks, savedNotebookTotal);
        }

        private static bool AllNotebooksCollected()
        {
            if (manager == null || ec == null)
            {
                return false;
            }

            int total = manager.NotebookTotal;
            if (total <= 0)
            {
                return false;
            }
            if (manager.FoundNotebooks >= total)
            {
                return true;
            }
            if (ec.notebooks == null || ec.notebooks.Count == 0)
            {
                return false;
            }
            return CheatActions.NotebookCount(false) == 0;
        }

        private static void Complete()
        {
            StopVoice();
            RestoreNpcs();
            RestoreBaldi();
            DestroyNull();
            RestoreBlockFlag();

            if (manager != null)
            {
                try
                {
                    if (!manager.AllNotebooksFound)
                    {
                        InvokeAllNotebooks();
                    }
                    SetManagerFloat("notebookAngerVal", savedNotebookAngerVal);
                    UpdateHud(manager.FoundNotebooks, manager.NotebookTotal);
                }
                catch (Exception)
                {
                }
            }

            CheatUI.Notify("Null Style завершён: все тетради собраны", CheatUI.Success);
            ClearSnapshots();
            phase = Phase.Idle;
        }

        private static void InvokeAllNotebooks()
        {
            if (manager == null)
            {
                return;
            }
            MethodInfo method = Compat.ResolveMethod(typeof(BaseGameManager), "AllNotebooks", Type.EmptyTypes);
            if (method != null)
            {
                method.Invoke(manager, null);
            }
        }

        private static void UpdateHud(int found, int total)
        {
            try
            {
                CoreGameManager core = Singleton<CoreGameManager>.Instance;
                if (core == null)
                {
                    return;
                }
                HudManager hud = core.GetHud(0);
                if (hud == null)
                {
                    return;
                }
                int max = Mathf.Max(total, found);
                hud.UpdateNotebookText(0, found.ToString() + "/" + max.ToString(), false);
                hud.SetNotebookDisplay(true);
            }
            catch (Exception)
            {
            }
        }

        private static void RestoreBlockFlag()
        {
            CheatState.BlockRandomEvents = blockSnapshot;
        }

        // ------------------------------------------------------------ null

        private static void SpawnNull()
        {
            DestroyNull();
            if (ec == null || player == null)
            {
                return;
            }

            nullSprite = GetNullSprite();
            nullObject = new GameObject("OpenCodeCheats_Null");
            nullObject.hideFlags = HideFlags.HideAndDontSave;
            SpriteRenderer renderer = nullObject.AddComponent<SpriteRenderer>();
            renderer.sprite = nullSprite;
            renderer.color = new Color(1f, 1f, 1f, 0.97f);
            renderer.sortingOrder = 2000;
            nullObject.transform.localScale = new Vector3(1.15f, 1.15f, 1f);
            nullObject.transform.position = FindSpawnPosition();

            catchCooldown = 1.5f;
            chaseTime = 0f;
            nullBob = 0f;
        }

        private static Vector3 FindSpawnPosition()
        {
            Vector3 p = player.transform.position;
            Vector3 behind = p - player.transform.forward * 14f;
            Cell cell = ec.CellFromPosition(behind);
            if (cell == null || !cell.IsEntitySafeCell)
            {
                try
                {
                    cell = ec.RandomCell(false, false, true);
                }
                catch (Exception)
                {
                }
            }
            if (cell != null)
            {
                Vector3 center = cell.CenterWorldPosition;
                center.y = p.y;
                return center;
            }
            behind.y = p.y;
            return behind;
        }

        private static void UpdateNull(float dt)
        {
            if (nullObject == null || player == null)
            {
                return;
            }

            if (catchCooldown > 0f)
            {
                catchCooldown -= dt;
            }

            Vector3 target = player.transform.position;
            Vector3 pos = nullObject.transform.position;
            float speed = Mathf.Min(NullBaseSpeed + chaseTime * 0.12f, NullMaxSpeed);
            Vector3 flatTarget = new Vector3(target.x, pos.y, target.z);
            pos = Vector3.MoveTowards(pos, flatTarget, speed * dt);

            nullBob += dt * 4.5f;
            pos.y = target.y + Mathf.Abs(Mathf.Sin(nullBob)) * 0.18f;
            nullObject.transform.position = pos;

            Camera camera = GetCamera();
            if (camera != null)
            {
                nullObject.transform.rotation = Quaternion.Euler(0f, camera.transform.eulerAngles.y, 0f);
            }

            float dx = pos.x - target.x;
            float dz = pos.z - target.z;
            if (dx * dx + dz * dz <= NullCatchDistance * NullCatchDistance)
            {
                Catch();
            }
        }

        private static void Catch()
        {
            if (catchCooldown > 0f)
            {
                return;
            }

            catchCooldown = CatchCooldownTime;
            catchFlash = CatchFlashTime;
            CheatUI.Notify("NULL догнал тебя", CheatUI.Danger);

            Cell cell = null;
            try
            {
                cell = ec.RandomCell(false, false, true);
            }
            catch (Exception)
            {
            }
            if (cell != null)
            {
                try
                {
                    player.Teleport(cell.CenterWorldPosition);
                }
                catch (Exception)
                {
                }
            }

            if (nullObject != null)
            {
                Vector3 p = player.transform.position;
                Vector3 away = p - player.transform.forward * 18f;
                Cell nullCell = ec.CellFromPosition(away);
                if (nullCell == null || !nullCell.IsEntitySafeCell)
                {
                    try
                    {
                        nullCell = ec.RandomCell(false, false, true);
                    }
                    catch (Exception)
                    {
                    }
                }
                Vector3 nullPos = nullCell != null ? nullCell.CenterWorldPosition : away;
                nullPos.y = p.y;
                nullObject.transform.position = nullPos;
            }
        }

        private static Camera GetCamera()
        {
            CoreGameManager core = CheatState.Core;
            if (core == null || player == null)
            {
                return null;
            }
            GameCamera gameCamera = core.GetCamera(player.playerNumber);
            return gameCamera == null ? null : gameCamera.camCom;
        }

        private static void DestroyNull()
        {
            if (nullObject != null)
            {
                UnityEngine.Object.Destroy(nullObject);
                nullObject = null;
            }
        }

        private static Sprite GetNullSprite()
        {
            if (nullSprite != null)
            {
                return nullSprite;
            }
            nullSprite = BuildNullSprite();
            return nullSprite;
        }

        private static Sprite BuildNullSprite()
        {
            const int width = 64;
            const int height = 96;
            Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            texture.filterMode = FilterMode.Point;
            texture.wrapMode = TextureWrapMode.Clamp;

            Color32[] pixels = new Color32[width * height];
            Color32 clear = new Color32(0, 0, 0, 0);
            Color32 body = new Color32(6, 6, 10, 255);
            Color32 edge = new Color32(24, 16, 32, 255);
            Color32 eye = new Color32(240, 240, 255, 255);
            Color32 pupil = new Color32(10, 0, 0, 255);

            for (int i = 0; i < pixels.Length; i++)
            {
                pixels[i] = clear;
            }

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    bool filled = false;

                    if (InEllipse(x, y, 32, 72, 18, 20))
                    {
                        filled = true;
                    }
                    if (y >= 12 && y <= 58)
                    {
                        float t = (y - 12) / 46f;
                        float half = 10f + t * 8f;
                        if (Mathf.Abs(x - 32) <= half)
                        {
                            filled = true;
                        }
                    }
                    if (y >= 24 && y <= 60)
                    {
                        if ((x >= 8 && x <= 16) || (x >= 48 && x <= 56))
                        {
                            filled = true;
                        }
                    }
                    if (y >= 0 && y <= 14)
                    {
                        if ((x >= 21 && x <= 28) || (x >= 36 && x <= 43))
                        {
                            filled = true;
                        }
                    }

                    if (!filled)
                    {
                        continue;
                    }

                    int noise = (x * 37 + y * 17 + ((x * y) % 23)) % 29;
                    if (noise == 0 && (x < 10 || x > 54 || y < 4 || y > 92))
                    {
                        continue;
                    }
                    pixels[y * width + x] = noise < 3 ? edge : body;
                }
            }

            FillEllipse(pixels, width, height, 24, 74, 4, 5, eye);
            FillEllipse(pixels, width, height, 40, 74, 4, 5, eye);
            FillEllipse(pixels, width, height, 24, 74, 2, 2, pupil);
            FillEllipse(pixels, width, height, 40, 74, 2, 2, pupil);

            for (int x = 22; x <= 42; x++)
            {
                int y = 64 + (int)(Mathf.Sin((x - 22) / 20f * Mathf.PI) * 2f);
                if (y >= 0 && y < height)
                {
                    pixels[y * width + x] = eye;
                }
            }

            for (int i = 0; i < 40; i++)
            {
                int x = (i * 37 + 11) % width;
                int y = (i * 53 + 7) % height;
                if (pixels[y * width + x].a > 0)
                {
                    pixels[y * width + x] = new Color32(120, 110, 140, 180);
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply();
            return Sprite.Create(texture, new Rect(0f, 0f, width, height), new Vector2(0.5f, 0f), 20f);
        }

        private static bool InEllipse(int x, int y, int cx, int cy, int rx, int ry)
        {
            float dx = (x - cx) / (float)rx;
            float dy = (y - cy) / (float)ry;
            return dx * dx + dy * dy <= 1f;
        }

        private static void FillEllipse(Color32[] pixels, int width, int height,
            int cx, int cy, int rx, int ry, Color32 color)
        {
            for (int y = cy - ry; y <= cy + ry; y++)
            {
                if (y < 0 || y >= height)
                {
                    continue;
                }
                for (int x = cx - rx; x <= cx + rx; x++)
                {
                    if (x < 0 || x >= width)
                    {
                        continue;
                    }
                    if (InEllipse(x, y, cx, cy, rx, ry))
                    {
                        pixels[y * width + x] = color;
                    }
                }
            }
        }

        // ------------------------------------------------------------ reflection

        private static FieldInfo ManagerField(string name)
        {
            return Compat.ResolveField(typeof(BaseGameManager), name,
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        }

        private static int GetManagerInt(string name, int fallback)
        {
            FieldInfo field = ManagerField(name);
            if (field == null || manager == null)
            {
                return fallback;
            }
            object value = field.GetValue(manager);
            return value is int ? (int)value : fallback;
        }

        private static bool GetManagerBool(string name, bool fallback)
        {
            FieldInfo field = ManagerField(name);
            if (field == null || manager == null)
            {
                return fallback;
            }
            object value = field.GetValue(manager);
            return value is bool ? (bool)value : fallback;
        }

        private static float GetManagerFloat(string name, float fallback)
        {
            FieldInfo field = ManagerField(name);
            if (field == null || manager == null)
            {
                return fallback;
            }
            object value = field.GetValue(manager);
            return value is float ? (float)value : fallback;
        }

        private static void SetManagerInt(string name, int value)
        {
            FieldInfo field = ManagerField(name);
            if (field != null && manager != null)
            {
                field.SetValue(manager, value);
            }
        }

        private static void SetManagerBool(string name, bool value)
        {
            FieldInfo field = ManagerField(name);
            if (field != null && manager != null)
            {
                field.SetValue(manager, value);
            }
        }

        private static void SetManagerFloat(string name, float value)
        {
            FieldInfo field = ManagerField(name);
            if (field != null && manager != null)
            {
                field.SetValue(manager, value);
            }
        }

        private static void SetNotebookCollected(Notebook notebook, bool value)
        {
            PropertyInfo property = Compat.ResolveProperty(typeof(Notebook), "collected",
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (property == null)
            {
                return;
            }
            MethodInfo setter = property.GetSetMethod(true);
            if (setter != null)
            {
                setter.Invoke(notebook, new object[] { value });
            }
        }

        private static float GetBaldiAnger()
        {
            if (baldi == null)
            {
                return 0.1f;
            }
            FieldInfo field = Compat.ResolveField(typeof(Baldi), "anger",
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (field == null)
            {
                return 0.1f;
            }
            object value = field.GetValue(baldi);
            return value is float ? (float)value : 0.1f;
        }

        private static void SetBaldiAnger(float value)
        {
            if (baldi == null)
            {
                return;
            }
            FieldInfo field = Compat.ResolveField(typeof(Baldi), "anger",
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (field != null)
            {
                field.SetValue(baldi, value);
            }
        }
    }
}
