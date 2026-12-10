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

        private static AudioSource alarmSource;
        private static AudioClip alarmClip;
        private static readonly List<GameObject> fireObjects = new List<GameObject>();
        private static Texture2D fireTexture;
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

            // F6 является полностью отдельным этажом и не должен получать пожарную сцену.
            if (CheatFloors.SecretActive)
            {
                Stop();
                return;
            }

            if (alarmEc != ec)
            {
                Stop();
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

            CreateFire(ec);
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
            active = false;
            alarmEc = null;
            scanTimer = 0f;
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
                Assembly asm = Assembly.GetExecutingAssembly();
                Stream stream = asm.GetManifestResourceStream(ResourceName);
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
