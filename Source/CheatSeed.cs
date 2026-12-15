using System;
using System.Globalization;
using System.Reflection;
using UnityEngine;

namespace OpenCodeCheats
{
    // Управление сидом генерации уровня через штатную систему сидов игры.
    internal static class CheatSeed
    {
        // Диапазон, который принимает SeedInput игры.
        public const long MinSeed = -2147483615L;
        public const long MaxSeed = 2147483615L;

        private static MethodInfo seedGetter;
        private static MethodInfo setSeedMethod;
        private static FieldInfo seedField;
        private static readonly System.Random rng = new System.Random(Guid.NewGuid().GetHashCode());

        public static string CurrentSeedText()
        {
            int seed;
            if (TryGetCurrentSeed(out seed))
            {
                return seed.ToString(CultureInfo.InvariantCulture);
            }
            return "-";
        }

        public static void CopyCurrent()
        {
            int seed;
            if (!TryGetCurrentSeed(out seed))
            {
                CheatUI.Notify("Сначала начните игру", CheatUI.Warning);
                return;
            }
            string text = seed.ToString(CultureInfo.InvariantCulture);
            GUIUtility.systemCopyBuffer = text;
            CheatUI.Notify("Сид скопирован: " + text, CheatUI.Success);
        }

        public static void RandomizeFromInput()
        {
            long span = MaxSeed - MinSeed + 1L;
            long value = MinSeed + (long)(rng.NextDouble() * span);
            if (value > MaxSeed)
            {
                value = MaxSeed;
            }
            string text = value.ToString(CultureInfo.InvariantCulture);
            CheatState.SeedInput = text;
            CheatUI.Notify("Случайный сид: " + text, CheatUI.Success);
        }

        public static void ApplyNextFromInput()
        {
            int seed;
            if (!TryReadInputSeed(out seed))
            {
                return;
            }
            if (!SetCoreSeed(seed))
            {
                CheatUI.Notify("Сначала начните игру", CheatUI.Warning);
                return;
            }
            string text = seed.ToString(CultureInfo.InvariantCulture);
            CheatState.SeedInput = text;
            CheatUI.Notify("Сид применён: " + text, CheatUI.Success);
        }

        public static void RegenerateCurrentFromInput()
        {
            int seed;
            if (!TryReadInputSeed(out seed))
            {
                return;
            }
            CoreGameManager core = CheatState.Core;
            BaseGameManager manager = Singleton<BaseGameManager>.Instance;
            if (core == null || manager == null || CheatState.Player == null || !manager.GameReady)
            {
                CheatUI.Notify("Сначала начните игру", CheatUI.Warning);
                return;
            }
            if (AdditiveSceneManager.Instance != null && AdditiveSceneManager.Instance.Busy)
            {
                CheatUI.Notify("Идёт загрузка, подождите", CheatUI.Warning);
                return;
            }
            SceneObject target;
            if (manager is PitstopGameManager)
            {
                target = core.nextLevel;
            }
            else
            {
                target = core.sceneObject;
            }
            if (target == null)
            {
                CheatUI.Notify("Этаж недоступен", CheatUI.Warning);
                return;
            }
            int oldSeed;
            bool hasOldSeed = TryGetCurrentSeed(out oldSeed);
            if (!SetCoreSeed(seed))
            {
                CheatUI.Notify("Не удалось применить сид", CheatUI.Danger);
                return;
            }
            string text = seed.ToString(CultureInfo.InvariantCulture);
            CheatState.SeedInput = text;
            string title = "F" + Mathf.Clamp(target.levelNo + 1, 1, 5);
            if (!CheatFloors.StartFloorChange(target, title))
            {
                if (hasOldSeed)
                {
                    SetCoreSeed(oldSeed);
                }
                return;
            }
            CheatUI.Notify("Перегенерация этажа с сидом: " + text, CheatUI.Success);
        }

        public static bool TryParseSeed(string text, out int seed)
        {
            seed = 0;
            if (string.IsNullOrEmpty(text))
            {
                return false;
            }
            text = text.Trim();
            if (text.Length == 0 || text.Length > 11)
            {
                return false;
            }
            long value;
            if (!long.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out value))
            {
                return false;
            }
            if (value < MinSeed || value > MaxSeed)
            {
                return false;
            }
            seed = (int)value;
            return true;
        }

        private static bool TryReadInputSeed(out int seed)
        {
            seed = 0;
            if (CheatState.Core == null)
            {
                CheatUI.Notify("Сначала начните игру", CheatUI.Warning);
                return false;
            }
            string text = CheatState.SeedInput == null ? "" : CheatState.SeedInput.Trim();
            if (text.Length == 0)
            {
                CheatUI.Notify("Введите сид", CheatUI.Warning);
                return false;
            }
            if (!TryParseSeed(text, out seed))
            {
                CheatUI.Notify("Некорректный сид", CheatUI.Warning);
                return false;
            }
            return true;
        }

        private static bool TryGetCurrentSeed(out int seed)
        {
            seed = 0;
            CoreGameManager core = CheatState.Core;
            if (core == null)
            {
                return false;
            }
            try
            {
                if (seedGetter == null)
                {
                    seedGetter = Compat.ResolveMethod(typeof(CoreGameManager), "Seed", Type.EmptyTypes);
                }
                if (seedGetter != null)
                {
                    object value = seedGetter.Invoke(core, null);
                    if (value is int)
                    {
                        seed = (int)value;
                        return true;
                    }
                }
            }
            catch (Exception)
            {
            }
            try
            {
                if (seedField == null)
                {
                    seedField = Compat.ResolveField(typeof(CoreGameManager), "seed",
                        BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                }
                if (seedField != null)
                {
                    object value = seedField.GetValue(core);
                    if (value is int)
                    {
                        seed = (int)value;
                        return true;
                    }
                }
            }
            catch (Exception)
            {
            }
            return false;
        }

        private static bool SetCoreSeed(int seed)
        {
            CoreGameManager core = CheatState.Core;
            if (core == null)
            {
                return false;
            }
            try
            {
                if (setSeedMethod == null)
                {
                    setSeedMethod = Compat.ResolveMethod(typeof(CoreGameManager), "SetSeed",
                        new Type[] { typeof(int) });
                }
                if (setSeedMethod != null)
                {
                    setSeedMethod.Invoke(core, new object[] { seed });
                    return true;
                }
            }
            catch (Exception)
            {
            }
            try
            {
                if (seedField == null)
                {
                    seedField = Compat.ResolveField(typeof(CoreGameManager), "seed",
                        BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                }
                if (seedField != null)
                {
                    seedField.SetValue(core, seed);
                    return true;
                }
            }
            catch (Exception)
            {
            }
            return false;
        }
    }
}
