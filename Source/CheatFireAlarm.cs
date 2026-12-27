using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Text;
using UnityEngine;

namespace OpenCodeCheats
{
    // Автоматическая пожарная тревога при полном отключении света в школе.
    // Работает без изменения уровня и не используется на секретном этаже F6.
    public static class CheatFireAlarm
    {
        private const float AlarmVolume = 0.57f;
        private const string ResourceName = "OpenCodeCheats.FireAlarm.wav";
        private const string FireTextureResource = "OpenCodeCheats.FireTexture.png";

        private static AudioSource alarmSource;
        private static AudioClip alarmClip;
        private static readonly List<GameObject> fireObjects = new List<GameObject>();
        private static Texture2D fireTexture;
        private static bool fireTextureIsProvided;
        private static Texture2D smokeTexture;
        private static Texture2D emberTexture;
        private static Sprite generatedFlameSprite;
        private static Sprite smokeSprite;
        private static Sprite nativeSmokeSprite;
        private static readonly List<Sprite> nativeFlameSprites = new List<Sprite>();
        private static readonly Dictionary<GameObject, Vector3> smokeBaseScales = new Dictionary<GameObject, Vector3>();
        private static readonly Dictionary<GameObject, Vector3> fireBaseScales = new Dictionary<GameObject, Vector3>();
        private static bool nativeFireSearched;
        private static float fireTime;
        private static bool active;
        private static EnvironmentController alarmEc;
        private static float scanTimer;

        public static bool Active
        {
            get { return active; }
        }

        public static void Update()
        {
            EnvironmentController ec = CheatState.Ec;
            if (ec == null)
            {
                Stop();
                return;
            }

            if (alarmEc != ec)
            {
                Stop();
            }

            if (active)
            {
                UpdateRealisticFire();
            }

            scanTimer -= Time.unscaledDeltaTime;
            if (scanTimer > 0f)
            {
                return;
            }
            scanTimer = 0.25f;

            bool lightsOut = IsSchoolLightsOut(ec);
            if (lightsOut)
            {
                Start(ec);
                UpdateRealisticFire();
            }
            else if (active)
            {
                Stop();
            }
        }

        private static bool IsSchoolLightsOut(EnvironmentController ec)
        {
            try
            {
                // Патч игры отключает питание RoomController, а иногда ещё не успевает
                // обновить ec.lights. Поэтому power-комната имеет приоритет.
                if (ec.mainHall != null)
                {
                    Type roomType = ec.mainHall.GetType();
                    string[] boolNames = new string[] { "power", "powered", "isPowered", "hasPower", "powerOn", "lightsOn" };
                    for (int i = 0; i < boolNames.Length; i++)
                    {
                        FieldInfo field = roomType.GetField(boolNames[i],
                            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                        if (field != null && field.FieldType == typeof(bool))
                        {
                            bool powered = (bool)field.GetValue(ec.mainHall);
                            if (!powered)
                            {
                                return true;
                            }
                        }
                        PropertyInfo property = roomType.GetProperty(boolNames[i],
                            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                        if (property != null && property.PropertyType == typeof(bool) && property.CanRead)
                        {
                            bool powered = (bool)property.GetValue(ec.mainHall, null);
                            if (!powered)
                            {
                                return true;
                            }
                        }
                    }
                }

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

                if (withLight < 5)
                {
                    return false;
                }

                // Гистерезис: включаем только при полном отключении,
                // выключаем после восстановления хотя бы 10% ламп.
                if (active)
                {
                    return on < Mathf.CeilToInt(withLight * 0.10f);
                }
                return on == 0;
            }
            catch (Exception)
            {
                return false;
            }
        }

        public static void RequestRefresh()
        {
            scanTimer = 0f;
        }

        private static void Start(EnvironmentController ec)
        {
            if (active)
            {
                alarmEc = ec;
                return;
            }

            alarmEc = ec;
            active = true;

            if (alarmSource == null)
            {
                alarmClip = LoadAlarmClip();
                if (alarmClip != null)
                {
                    GameObject go = new GameObject("OpenCodeCheats_FireAlarm");
                    go.hideFlags = HideFlags.HideAndDontSave;
                    alarmSource = go.AddComponent<AudioSource>();
                    alarmSource.clip = alarmClip;
                    alarmSource.playOnAwake = false;
                    alarmSource.loop = true;
                    alarmSource.spatialBlend = 0f;
                    alarmSource.volume = AlarmVolume;
                    alarmSource.pitch = 1f;
                    alarmSource.priority = 32;
                    alarmSource.ignoreListenerPause = true;
                    alarmSource.Play();
                }
            }

            try
            {
                CreateRealisticFire(ec);
            }
            catch (Exception)
            {
                try
                {
                    CreateSimpleFireFallback(ec);
                }
                catch (Exception)
                {
                }
            }
            CheatUI.Notify("Пожарная тревога включена", CheatUI.Danger);
        }

        public static void Stop()
        {
            if (alarmSource != null)
            {
                try
                {
                    alarmSource.Stop();
                    UnityEngine.Object.Destroy(alarmSource.gameObject);
                }
                catch (Exception)
                {
                }
                alarmSource = null;
            }

            for (int i = 0; i < fireObjects.Count; i++)
            {
                if (fireObjects[i] != null)
                {
                    UnityEngine.Object.Destroy(fireObjects[i]);
                }
            }
            fireObjects.Clear();
            smokeBaseScales.Clear();
            fireBaseScales.Clear();
            active = false;
            alarmEc = null;
            fireTime = 0f;
            scanTimer = 0f;
        }

        private static void EnsureNativeFireAssets()
        {
            if (nativeFireSearched)
            {
                return;
            }
            nativeFireSearched = true;

            try
            {
                Sprite[] sprites = Resources.FindObjectsOfTypeAll<Sprite>();
                HashSet<string> added = new HashSet<string>();
                for (int i = 0; i < sprites.Length; i++)
                {
                    Sprite sprite = sprites[i];
                    if (sprite == null || string.IsNullOrEmpty(sprite.name))
                    {
                        continue;
                    }

                    string name = sprite.name;
                    string lower = name.ToLowerInvariant();
                    bool isExactFlameFrame = name.StartsWith("Fire_", StringComparison.OrdinalIgnoreCase);
                    if (isExactFlameFrame && sprite.texture != null && added.Add(name))
                    {
                        nativeFlameSprites.Add(sprite);
                    }

                    if (nativeSmokeSprite == null &&
                        (lower.IndexOf("vfx_bal_event_fog", StringComparison.OrdinalIgnoreCase) >= 0 ||
                         (lower.IndexOf("smoke", StringComparison.OrdinalIgnoreCase) >= 0 &&
                          lower.IndexOf("background", StringComparison.OrdinalIgnoreCase) < 0 &&
                          lower.IndexOf("_bg", StringComparison.OrdinalIgnoreCase) < 0)))
                    {
                        nativeSmokeSprite = sprite;
                    }
                }

                nativeFlameSprites.Sort(delegate(Sprite a, Sprite b)
                {
                    return string.Compare(a.name, b.name, StringComparison.OrdinalIgnoreCase);
                });

                Debug.LogWarning("FunCheat native fire assets: sprites=" + nativeFlameSprites.Count.ToString() +
                    ", smoke=" + (nativeSmokeSprite == null ? "none" : nativeSmokeSprite.name));
            }
            catch (Exception ex)
            {
                try
                {
                    Debug.LogWarning("FunCheat native fire asset search failed: " + ex.Message);
                }
                catch (Exception)
                {
                }
            }
        }

        private static Texture2D EnsureFireTexture()
        {
            if (fireTexture == null)
            {
                fireTexture = LoadProvidedFireTexture();
                if (fireTexture != null)
                {
                    fireTextureIsProvided = true;
                }
                else
                {
                    fireTexture = CreateFlameTexture(128);
                    fireTextureIsProvided = false;
                }
            }
            return fireTexture;
        }

        private static Stream TryOpenDiskResource(string fileName)
        {
            try
            {
                string baseDir = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
                if (string.IsNullOrEmpty(baseDir)) return null;
                string p = Path.Combine(baseDir, fileName);
                if (File.Exists(p)) return File.OpenRead(p);
                string alt = Path.Combine(baseDir, "FunCheat", fileName);
                if (File.Exists(alt)) return File.OpenRead(alt);
            }
            catch { }
            return null;
        }

        private static Texture2D LoadProvidedFireTexture()
        {
            try
            {
                Stream stream = TryOpenDiskResource("FireTexture.png");
                if (stream == null)
                {
                    Assembly asm = Assembly.GetExecutingAssembly();
                    stream = asm.GetManifestResourceStream(FireTextureResource);
                    if (stream == null)
                    {
                        string[] names = asm.GetManifestResourceNames();
                        for (int i = 0; i < names.Length; i++)
                        {
                            if (names[i].EndsWith("FireTexture.png", StringComparison.OrdinalIgnoreCase))
                            {
                                stream = asm.GetManifestResourceStream(names[i]);
                                break;
                            }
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
                    MemoryStream ms = new MemoryStream();
                    byte[] buf = new byte[8192];
                    int n;
                    while ((n = stream.Read(buf, 0, buf.Length)) > 0) ms.Write(buf, 0, n);
                    data = ms.ToArray();
                }

                Texture2D tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                tex.hideFlags = HideFlags.HideAndDontSave;
                if (!tex.LoadImage(data))
                {
                    UnityEngine.Object.Destroy(tex);
                    return null;
                }
                tex.filterMode = FilterMode.Bilinear;
                tex.wrapMode = TextureWrapMode.Clamp;

                // The provided picture is opaque: turn dark pixels transparent
                // so only the flame itself is visible, without a rectangle.
                Color32[] pixels = tex.GetPixels32();
                for (int i = 0; i < pixels.Length; i++)
                {
                    int bright = pixels[i].r;
                    if (pixels[i].g > bright) bright = pixels[i].g;
                    if (pixels[i].b > bright) bright = pixels[i].b;
                    int alpha = (bright - 18) * 255 / 190;
                    if (alpha < 0) alpha = 0;
                    if (alpha > 255) alpha = 255;
                    pixels[i].a = (byte)alpha;
                }
                tex.SetPixels32(pixels);
                tex.Apply(false, false);
                return tex;
            }
            catch (Exception)
            {
                return null;
            }
        }

        private static Sprite GetFlameSprite(int index)
        {
            EnsureNativeFireAssets();
            if (nativeFlameSprites.Count > 0)
            {
                int spriteIndex = index % nativeFlameSprites.Count;
                if (spriteIndex < 0)
                {
                    spriteIndex += nativeFlameSprites.Count;
                }
                return nativeFlameSprites[spriteIndex];
            }

            EnsureFireTexture();
            if (generatedFlameSprite == null)
            {
                generatedFlameSprite = Sprite.Create(fireTexture,
                    new Rect(0f, 0f, fireTexture.width, fireTexture.height),
                    new Vector2(0.5f, 0.02f), 32f);
            }
            return generatedFlameSprite;
        }

        private static Sprite GetSmokeSprite()
        {
            EnsureNativeFireAssets();
            if (nativeSmokeSprite != null)
            {
                return nativeSmokeSprite;
            }
            if (smokeTexture == null)
            {
                smokeTexture = CreateSmokeTexture(96);
            }
            if (smokeSprite == null)
            {
                smokeSprite = Sprite.Create(smokeTexture,
                    new Rect(0f, 0f, smokeTexture.width, smokeTexture.height),
                    new Vector2(0.5f, 0.5f), 32f);
            }
            return smokeSprite;
        }

        private static void RegisterFireScale(GameObject root, Sprite sprite)
        {
            Vector3 scale = new Vector3(1.5f, 2.2f, 1.5f);
            if (sprite != null)
            {
                if (sprite.bounds.size.x > 0.01f)
                {
                    scale.x = 1.5f / sprite.bounds.size.x;
                }
                if (sprite.bounds.size.y > 0.01f)
                {
                    scale.y = 2.2f / sprite.bounds.size.y;
                }
            }
            root.transform.localScale = scale;
            fireBaseScales[root] = scale;
        }

        private static void CreateSchoolWideSmoke(EnvironmentController ec)
        {
            if (ec == null)
            {
                return;
            }

            List<Vector3> positions = new List<Vector3>();
            try
            {
                if (ec.rooms != null)
                {
                    for (int r = 0; r < ec.rooms.Count; r++)
                    {
                        RoomController room = ec.rooms[r];
                        if (room == null || room.cells == null)
                        {
                            continue;
                        }
                        for (int i = 0; i < room.cells.Count; i++)
                        {
                            Cell cell = room.cells[i];
                            if (cell != null)
                            {
                                positions.Add(cell.FloorWorldPosition);
                            }
                        }
                    }
                }
            }
            catch (Exception)
            {
            }

            if (positions.Count == 0 && ec.lights != null)
            {
                for (int i = 0; i < ec.lights.Count; i++)
                {
                    Cell cell = ec.lights[i];
                    if (cell != null)
                    {
                        positions.Add(cell.FloorWorldPosition);
                    }
                }
            }

            if (positions.Count == 0)
            {
                return;
            }

            Sprite smoke = GetSmokeSprite();
            if (smoke == null)
            {
                return;
            }

            const int targetPerLayer = 72;
            int stride = Mathf.Max(1, Mathf.CeilToInt(positions.Count / (float)targetPerLayer));
            int created = 0;
            for (int layer = 0; layer < 2; layer++)
            {
                float yOffset = layer == 0 ? 1.35f : 3.75f;
                float desiredWidth = layer == 0 ? 13f : 18f;
                float desiredHeight = layer == 0 ? 4.5f : 6.5f;
                float alpha = layer == 0 ? 0.36f : 0.27f;
                string layerName = layer == 0 ? "Floor" : "Ceiling";

                for (int i = 0; i < positions.Count && created < targetPerLayer; i += stride)
                {
                    Vector3 pos = positions[i];
                    pos.y += yOffset;
                    GameObject root = new GameObject("OpenCodeCheats_SchoolSmoke" + layerName + "_" + created.ToString());
                    root.hideFlags = HideFlags.HideAndDontSave;
                    root.transform.position = pos;

                    SpriteRenderer renderer = root.AddComponent<SpriteRenderer>();
                    renderer.sprite = smoke;
                    renderer.color = new Color(0.10f, 0.11f, 0.12f, alpha);
                    renderer.sortingOrder = 90;

                    Vector3 scale = Vector3.one;
                    if (smoke.bounds.size.x > 0.01f)
                    {
                        scale.x = desiredWidth / smoke.bounds.size.x;
                    }
                    if (smoke.bounds.size.y > 0.01f)
                    {
                        scale.y = desiredHeight / smoke.bounds.size.y;
                    }
                    root.transform.localScale = scale;
                    smokeBaseScales[root] = scale;
                    fireObjects.Add(root);
                    created++;
                }
                created = 0;
            }
        }

        private static void CreateSimpleFireFallback(EnvironmentController ec)
        {
            if (ec == null)
            {
                return;
            }
            EnsureFireTexture();

            List<Vector3> positions = new List<Vector3>();
            if (ec.lights != null)
            {
                for (int i = 0; i < ec.lights.Count; i++)
                {
                    Cell c = ec.lights[i];
                    if (c != null && c.hasLight)
                    {
                        if (positions.Count == 0 || i % 5 == 0)
                        {
                            positions.Add(c.FloorWorldPosition);
                        }
                    }
                }
            }

            int limit = Mathf.Min(positions.Count, 24);
            for (int i = 0; i < limit; i++)
            {
                Vector3 pos = positions[(i * 3) % positions.Count];
                pos.y += 0.15f;
                GameObject root = new GameObject("OpenCodeCheats_SimpleFire_" + i.ToString());
                root.hideFlags = HideFlags.HideAndDontSave;
                root.transform.position = pos;

                SpriteRenderer sprite = root.AddComponent<SpriteRenderer>();
                sprite.sprite = GetFlameSprite(i);
                sprite.color = nativeFlameSprites.Count > 0
                    ? new Color(1f, 0.95f, 0.90f, 1f)
                    : (i % 3 == 0
                        ? new Color(1f, 0.82f, 0.08f, 1f)
                        : new Color(1f, 0.28f, 0.02f, 1f));
                RegisterFireScale(root, sprite.sprite);

                Light light = root.AddComponent<Light>();
                light.type = LightType.Point;
                light.range = 8f;
                light.intensity = 1.35f;
                light.color = new Color(1f, 0.25f, 0.03f);
                light.shadows = LightShadows.None;

                fireObjects.Add(root);
            }
        }

        private static void UpdateRealisticFire()
        {
            fireTime += Time.unscaledDeltaTime;
            Camera cam = Camera.main;
            for (int i = 0; i < fireObjects.Count; i++)
            {
                GameObject fire = fireObjects[i];
                if (fire == null)
                {
                    continue;
                }

                if (fire.name.IndexOf("Smoke", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    if (fire.GetComponent<ParticleSystem>() != null)
                    {
                        continue;
                    }

                    if (cam != null)
                    {
                        Vector3 smokeLook = cam.transform.position - fire.transform.position;
                        if (smokeLook.sqrMagnitude > 0.01f)
                        {
                            fire.transform.rotation = Quaternion.LookRotation(smokeLook.normalized, Vector3.up);
                        }
                    }

                    float smokeSeed = i * 1.731f;
                    float smokePulse = 1f + Mathf.Sin(fireTime * 0.4f + smokeSeed) * 0.06f;
                    Vector3 smokeBaseScale;
                    if (!smokeBaseScales.TryGetValue(fire, out smokeBaseScale))
                    {
                        smokeBaseScale = fire.transform.localScale;
                    }
                    fire.transform.localScale = new Vector3(
                        smokeBaseScale.x * smokePulse,
                        smokeBaseScale.y * smokePulse,
                        smokeBaseScale.z * smokePulse);
                    continue;
                }

                if (cam != null)
                {
                    Vector3 look = cam.transform.position - fire.transform.position;
                    look.y = 0f;
                    if (look.sqrMagnitude > 0.01f)
                    {
                        fire.transform.rotation = Quaternion.LookRotation(look.normalized, Vector3.up);
                    }
                }

                float seed = i * 1.731f;
                float pulse = 0.86f + Mathf.Sin(fireTime * (5.2f + (i % 5) * 0.38f) + seed) * 0.10f;
                pulse += Mathf.PerlinNoise(seed, fireTime * 2.1f) * 0.12f;
                Vector3 fireBaseScale;
                if (fireBaseScales.TryGetValue(fire, out fireBaseScale))
                {
                    fire.transform.localScale = new Vector3(
                        fireBaseScale.x * pulse,
                        fireBaseScale.y * pulse,
                        fireBaseScale.z * pulse);
                }
                else
                {
                    fire.transform.localScale = new Vector3(pulse * 1.5f,
                        pulse * (2.2f + (i % 3) * 0.20f), pulse * 1.5f);
                }

                SpriteRenderer sr = fire.GetComponent<SpriteRenderer>();
                if (sr != null)
                {
                    if (nativeFlameSprites.Count > 0)
                    {
                        int frame = Mathf.FloorToInt(fireTime * 9f + i * 0.63f) % nativeFlameSprites.Count;
                        if (frame < 0)
                        {
                            frame += nativeFlameSprites.Count;
                        }
                        Sprite frameSprite = nativeFlameSprites[frame];
                        if (sr.sprite != frameSprite)
                        {
                            sr.sprite = frameSprite;
                        }
                        sr.color = new Color(1f, 0.96f, 0.92f, 0.98f);
                    }
                    else
                    {
                        if (fireTextureIsProvided)
                        {
                            sr.color = new Color(1f, 1f, 1f, 0.98f);
                        }
                        else
                        {
                            float red = 0.78f + Mathf.Sin(fireTime * 7f + seed) * 0.12f;
                            sr.color = new Color(1f, red, 0.06f + (i % 3) * 0.025f, 0.96f);
                        }
                    }
                }

                Light light = fire.GetComponent<Light>();
                if (light != null)
                {
                    light.intensity = 1.15f + Mathf.PerlinNoise(fireTime * 4f, seed) * 0.55f;
                    light.range = 8f + Mathf.Sin(fireTime * 3f + seed) * 0.8f;
                    light.color = new Color(1f, 0.20f + (i % 4) * 0.04f, 0.03f);
                }
            }
        }

        private static void CreateRealisticFire(EnvironmentController ec)
        {
            if (ec == null)
            {
                return;
            }

            EnsureFireTexture();
            if (smokeTexture == null)
            {
                smokeTexture = CreateSmokeTexture(96);
            }
            if (emberTexture == null)
            {
                emberTexture = CreateEmberTexture(32);
            }

            List<Vector3> allPositions = new List<Vector3>();
            try
            {
                if (ec.lights != null)
                {
                    for (int i = 0; i < ec.lights.Count; i++)
                    {
                        Cell c = ec.lights[i];
                        if (c == null || !c.hasLight)
                        {
                            continue;
                        }
                        Vector3 pos = c.FloorWorldPosition;
                        pos.y += 0.12f;
                        allPositions.Add(pos);
                    }
                }
            }
            catch (Exception)
            {
            }

            List<Vector3> positions = new List<Vector3>();
            int positionStride = Mathf.Max(1, Mathf.CeilToInt(allPositions.Count / 28f));
            for (int i = 0; i < allPositions.Count && positions.Count < 28; i += positionStride)
            {
                positions.Add(allPositions[i]);
            }

            if (positions.Count == 0 && CheatState.Player != null)
            {
                positions.Add(CheatState.Player.transform.position);
            }

            int limit = positions.Count;
            for (int i = 0; i < limit; i++)
            {
                Vector3 pos = positions[i];
                GameObject root = new GameObject("OpenCodeCheats_RealFire_" + i.ToString());
                root.hideFlags = HideFlags.HideAndDontSave;
                root.transform.position = pos;

                SpriteRenderer flame = root.AddComponent<SpriteRenderer>();
                flame.sprite = GetFlameSprite(i);
                flame.color = nativeFlameSprites.Count > 0
                    ? new Color(1f, 0.96f, 0.92f, 0.98f)
                    : new Color(1f, 0.70f + (i % 3) * 0.08f, 0.05f, 0.98f);
                flame.sortingOrder = 100;
                RegisterFireScale(root, flame.sprite);

                AddRealisticParticleSystem(root, flame, i);

                Light light = root.AddComponent<Light>();
                light.type = LightType.Point;
                light.range = 8f;
                light.intensity = 1.35f;
                light.color = new Color(1f, 0.29f, 0.04f);
                light.shadows = LightShadows.None;

                fireObjects.Add(root);
            }

            fireTime = 0f;
        }

        private static void AddRealisticParticleSystem(GameObject root, SpriteRenderer flame, int index)
        {
            ParticleSystem ps = root.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = ps.main;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.65f, 1.20f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.0f, 2.2f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.65f, 1.30f);
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(1f, 0.85f, 0.10f, 1f),
                new Color(1f, 0.12f, 0f, 1f));
            main.gravityModifier = -0.20f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            ParticleSystem.EmissionModule emission = ps.emission;
            emission.rateOverTime = 16f;

            ParticleSystem.ShapeModule shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 22f;
            shape.radius = 1.5f;

            Gradient gradient = new Gradient();
            gradient.SetKeys(
                new GradientColorKey[]
                {
                    new GradientColorKey(new Color(1f, 0.95f, 0.25f), 0f),
                    new GradientColorKey(new Color(1f, 0.32f, 0.02f), 0.55f),
                    new GradientColorKey(new Color(0.24f, 0.025f, 0f), 1f)
                },
                new GradientAlphaKey[]
                {
                    new GradientAlphaKey(1f, 0f),
                    new GradientAlphaKey(0.9f, 0.45f),
                    new GradientAlphaKey(0f, 1f)
                });
            ParticleSystem.ColorOverLifetimeModule colorLife = ps.colorOverLifetime;
            colorLife.enabled = true;
            colorLife.color = new ParticleSystem.MinMaxGradient(gradient);

            ParticleSystem.SizeOverLifetimeModule sizeLife = ps.sizeOverLifetime;
            sizeLife.enabled = true;
            sizeLife.size = new ParticleSystem.MinMaxCurve(1f,
                AnimationCurve.Linear(0f, 1f, 1f, 0.12f));

            ParticleSystemRenderer renderer = ps.GetComponent<ParticleSystemRenderer>();
            if (renderer != null)
            {
                renderer.renderMode = ParticleSystemRenderMode.Billboard;
                if (fireTexture != null)
                {
                    Shader flameShader = Shader.Find("Particles/Standard Unlit") ?? Shader.Find("Particles/Additive");
                    if (flameShader != null)
                    {
                        renderer.material = new Material(flameShader);
                        renderer.material.mainTexture = fireTexture;
                    }
                }
            }

            ps.Play();
        }

        private static Texture2D CreateFlameTexture(int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.hideFlags = HideFlags.HideAndDontSave;
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            for (int y = 0; y < size; y++)
            {
                float v = y / (float)(size - 1);
                float width = 0.25f + 0.18f * Mathf.Sin(v * 9f) + 0.14f * Mathf.Sin(v * 23f + 1.2f);
                float taper = 0.48f * v;
                float rx = 0.50f - taper;
                for (int x = 0; x < size; x++)
                {
                    float u = x / (float)(size - 1);
                    float dx = (u - 0.5f) / Mathf.Max(0.08f, rx);
                    float noise = Mathf.PerlinNoise(u * 8f + 1.7f, v * 13f + 2.3f);
                    float edge = Mathf.Abs(dx) - (width * (1f - v * 0.72f) + noise * 0.10f);
                    float alpha = Mathf.Clamp01((0.16f - edge) * 5.5f);
                    alpha *= Mathf.SmoothStep(0f, 0.12f, v);
                    alpha *= Mathf.SmoothStep(1f, 0.74f, v);

                    float heat = 1f - Mathf.Clamp01(Mathf.Abs(dx) * 0.9f);
                    Color c;
                    if (v > 0.66f)
                    {
                        c = new Color(1f, 0.78f + 0.20f * heat, 0.12f + 0.15f * heat, alpha);
                    }
                    else if (v > 0.30f)
                    {
                        c = new Color(1f, 0.25f + 0.55f * heat, 0.02f, alpha);
                    }
                    else
                    {
                        c = new Color(0.65f + 0.35f * heat, 0.05f, 0.01f, alpha);
                    }
                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply(false, false);
            return tex;
        }

        private static Texture2D CreateSmokeTexture(int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.hideFlags = HideFlags.HideAndDontSave;
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            float center = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - center) / center;
                    float dy = (y - center) / center;
                    float noise = Mathf.PerlinNoise(x * 0.09f, y * 0.09f);
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float alpha = Mathf.Clamp01(1f - dist);
                    alpha *= 0.25f + noise * 0.75f;
                    tex.SetPixel(x, y, new Color(0.10f, 0.11f, 0.12f, alpha));
                }
            }
            tex.Apply(false, false);
            return tex;
        }

        private static Texture2D CreateEmberTexture(int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.hideFlags = HideFlags.HideAndDontSave;
            float center = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - center) / center;
                    float dy = (y - center) / center;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float alpha = Mathf.Clamp01(1f - dist);
                    tex.SetPixel(x, y, new Color(1f, 0.30f, 0.02f, alpha));
                }
            }
            tex.Apply(false, false);
            return tex;
        }

        private static void CreateFire(EnvironmentController ec)
        {
            if (ec == null)
            {
                return;
            }

            if (fireTexture == null)
            {
                fireTexture = CreateFireTexture(64);
            }

            Material fireMaterial = null;
            try
            {
                Shader shader = Shader.Find("Particles/Standard Unlit") ?? Shader.Find("Particles/Additive");
                if (shader != null)
                {
                    fireMaterial = new Material(shader);
                    fireMaterial.hideFlags = HideFlags.HideAndDontSave;
                    if (fireTexture != null)
                    {
                        fireMaterial.mainTexture = fireTexture;
                    }
                }
            }
            catch (Exception)
            {
            }

            List<Vector3> positions = new List<Vector3>();
            try
            {
                if (ec.lights != null)
                {
                    for (int i = 0; i < ec.lights.Count; i++)
                    {
                        Cell c = ec.lights[i];
                        if (c == null || !c.hasLight)
                        {
                            continue;
                        }
                        Vector3 pos = c.FloorWorldPosition;
                        pos.y += 0.20f;
                        if (i % 7 == 0)
                        {
                            positions.Add(pos);
                        }
                    }
                }
            }
            catch (Exception)
            {
            }

            if (positions.Count < 8)
            {
                for (int i = 0; i < ec.lights.Count && positions.Count < 16; i++)
                {
                    Cell c = ec.lights[i];
                    if (c != null && c.hasLight)
                    {
                        Vector3 pos = c.FloorWorldPosition;
                        pos.y += 0.20f;
                        positions.Add(pos);
                    }
                }
            }

            int limit = Mathf.Min(positions.Count, 30);
            for (int i = 0; i < limit; i++)
            {
                if (i % 2 == 1 && i > 18)
                {
                    continue;
                }

                Vector3 pos = positions[i];
                GameObject root = new GameObject("OpenCodeCheats_Fire_" + i.ToString());
                root.hideFlags = HideFlags.HideAndDontSave;
                root.transform.position = pos;

                ParticleSystem ps = root.AddComponent<ParticleSystem>();
                ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

                ParticleSystem.MainModule main = ps.main;
                main.loop = true;
                main.startLifetime = new ParticleSystem.MinMaxCurve(0.70f, 1.25f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(0.30f, 0.75f);
                main.startSize = new ParticleSystem.MinMaxCurve(0.25f, 0.55f);
                main.startColor = new ParticleSystem.MinMaxGradient(
                    new Color(1f, 0.20f, 0f, 0.95f),
                    new Color(1f, 0.85f, 0.10f, 0.95f));
                main.gravityModifier = -0.05f;

                ParticleSystem.EmissionModule emission = ps.emission;
                emission.rateOverTime = 12f;

                ParticleSystem.ShapeModule shape = ps.shape;
                shape.shapeType = ParticleSystemShapeType.Cone;
                shape.angle = 18f;
                shape.radius = 0.18f;

                ParticleSystem.ColorOverLifetimeModule colorLife = ps.colorOverLifetime;
                colorLife.enabled = true;
                Gradient gradient = new Gradient();
                gradient.SetKeys(
                    new GradientColorKey[]
                    {
                        new GradientColorKey(new Color(1f, 0.75f, 0.10f), 0f),
                        new GradientColorKey(new Color(1f, 0.12f, 0f), 0.55f),
                        new GradientColorKey(new Color(0.20f, 0.02f, 0f), 1f)
                    },
                    new GradientAlphaKey[]
                    {
                        new GradientAlphaKey(1f, 0f),
                        new GradientAlphaKey(0.85f, 0.55f),
                        new GradientAlphaKey(0f, 1f)
                    });
                colorLife.color = new ParticleSystem.MinMaxGradient(gradient);

                ParticleSystem.SizeOverLifetimeModule sizeLife = ps.sizeOverLifetime;
                sizeLife.enabled = true;
                sizeLife.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.15f));

                ParticleSystemRenderer renderer = ps.GetComponent<ParticleSystemRenderer>();
                if (renderer != null)
                {
                    renderer.renderMode = ParticleSystemRenderMode.Billboard;
                    renderer.sortMode = ParticleSystemSortMode.Distance;
                    if (fireMaterial != null)
                    {
                        renderer.material = fireMaterial;
                    }
                }

                ps.Play();

                // Sprite-резерв гарантирует видимое пламя на версиях Unity,
                // где ParticleSystemRenderer или шейдеры недоступны.
                SpriteRenderer sprite = root.AddComponent<SpriteRenderer>();
                if (fireTexture != null)
                {
                    sprite.sprite = Sprite.Create(fireTexture,
                        new Rect(0f, 0f, fireTexture.width, fireTexture.height),
                        new Vector2(0.5f, 0.5f), fireTexture.width);
                }
                sprite.color = i % 4 == 0
                    ? new Color(1f, 0.20f, 0.02f, 0.95f)
                    : new Color(1f, 0.72f, 0.05f, 0.95f);
                root.transform.localScale = new Vector3(1.35f, 1.8f, 1f);

                if (i % 3 == 0)
                {
                    Light light = root.AddComponent<Light>();
                    light.type = LightType.Point;
                    light.range = 7f;
                    light.intensity = 1.35f;
                    light.color = new Color(1f, 0.24f, 0.05f);
                    light.shadows = LightShadows.None;
                }

                fireObjects.Add(root);
            }
        }

        private static Texture2D CreateFireTexture(int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.hideFlags = HideFlags.HideAndDontSave;
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            float center = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - center) / center;
                    float dy = (y - center) / center;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float alpha = Mathf.Clamp01(1f - dist);
                    alpha *= alpha;
                    tex.SetPixel(x, y, new Color(1f, 0.70f, 0.20f, alpha));
                }
            }
            tex.Apply(false, false);
            return tex;
        }

        private static AudioClip LoadAlarmClip()
        {
            try
            {
                Stream stream = TryOpenDiskResource("FireAlarm.wav");
                if (stream == null)
                {
                    Assembly asm = Assembly.GetExecutingAssembly();
                    stream = asm.GetManifestResourceStream(ResourceName);
                    if (stream == null)
                    {
                        string[] names = asm.GetManifestResourceNames();
                        for (int i = 0; i < names.Length; i++)
                        {
                            if (names[i].EndsWith("FireAlarm.wav", StringComparison.OrdinalIgnoreCase))
                            {
                                stream = asm.GetManifestResourceStream(names[i]);
                                break;
                            }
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
                    MemoryStream ms = new MemoryStream();
                    byte[] buf = new byte[8192];
                    int n;
                    while ((n = stream.Read(buf, 0, buf.Length)) > 0) ms.Write(buf, 0, n);
                    data = ms.ToArray();
                }

                if (data.Length > 2 && data[0] == 0x1f && data[1] == 0x8b)
                {
                    data = Gunzip(data);
                }
                if (data == null || data.Length < 44)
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
                    if (id == "fmt " && pos + 16 <= data.Length)
                    {
                        channels = BitConverter.ToUInt16(data, pos + 10);
                        sampleRate = BitConverter.ToInt32(data, pos + 12);
                        bits = BitConverter.ToUInt16(data, pos + 22);
                    }
                    else if (id == "data")
                    {
                        dataOffset = pos + 8;
                        dataSize = size;
                        break;
                    }
                    pos += 8 + size;
                    if ((size & 1) != 0)
                    {
                        pos++;
                    }
                }

                if (channels < 1 || channels > 2 || sampleRate < 8000 ||
                    (bits != 16 && bits != 8) || dataOffset < 0 || dataOffset >= data.Length)
                {
                    return null;
                }

                dataSize = Mathf.Min(dataSize, data.Length - dataOffset);
                int bytesPerSample = bits == 16 ? 2 : 1;
                int frameSize = bytesPerSample * channels;
                int frameCount = dataSize / frameSize;
                if (frameCount <= 0)
                {
                    return null;
                }

                AudioClip clip = AudioClip.Create("OpenCodeCheats_FireAlarm", frameCount, channels, sampleRate, false);
                float[] samples = new float[frameCount * channels];
                if (bits == 16)
                {
                    for (int i = 0; i < samples.Length; i++)
                    {
                        int offset = dataOffset + i * 2;
                        short value = offset + 1 < data.Length
                            ? BitConverter.ToInt16(data, offset) : (short)0;
                        samples[i] = value / 32768f;
                    }
                }
                else
                {
                    for (int i = 0; i < samples.Length; i++)
                    {
                        int offset = dataOffset + i;
                        byte value = offset < data.Length ? data[offset] : (byte)128;
                        samples[i] = (value - 128) / 128f;
                    }
                }
                clip.SetData(samples, 0);
                return clip;
            }
            catch (Exception)
            {
                return null;
            }
        }

        private static byte[] Gunzip(byte[] data)
        {
            try
            {
                using (MemoryStream input = new MemoryStream(data))
                using (GZipStream gzip = new GZipStream(input, CompressionMode.Decompress))
                using (MemoryStream output = new MemoryStream())
                {
                    byte[] buffer = new byte[81920];
                    int read;
                    while ((read = gzip.Read(buffer, 0, buffer.Length)) > 0)
                    {
                        output.Write(buffer, 0, read);
                    }
                    return output.ToArray();
                }
            }
            catch (Exception)
            {
                return null;
            }
        }
    }
}
