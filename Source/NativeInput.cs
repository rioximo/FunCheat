using System;
using System.Runtime.InteropServices;
using UnityEngine;

namespace OpenCodeCheats
{
    internal static class NativeInput
    {
        private static bool nativeAvailable = true;
        private static bool warningLogged;

        [DllImport("user32.dll")]
        private static extern short GetAsyncKeyState(int vKey);

        private static void Warn(string message)
        {
            if (warningLogged) return;
            warningLogged = true;
            Debug.LogWarning("OpenCode input fallback: " + message);
        }

        private static bool NativeDown(int vKey)
        {
            if (!nativeAvailable) return false;
            try
            {
                return (GetAsyncKeyState(vKey) & unchecked((short)0x8000)) != 0;
            }
            catch (Exception ex)
            {
                if (ex is DllNotFoundException || ex is EntryPointNotFoundException ||
                    ex is BadImageFormatException)
                {
                    nativeAvailable = false;
                    Warn("native keyboard API unavailable, using Unity Input (" + ex.GetType().Name + ")");
                }
                else
                {
                    Warn("transient native keyboard error (" + ex.GetType().Name + ")");
                }
                return false;
            }
        }

        public static bool IsDown(int vKey)
        {
            if (NativeDown(vKey)) return true;

            // 0x30–0x39 = цифры 0–9, 0x72 = F3; KeyCode совпадает с VK для них.
            try
            {
                if (vKey >= 0x30 && vKey <= 0x39) return Input.GetKey((KeyCode)vKey);
                if (vKey == 0x72) return Input.GetKey(KeyCode.F3);
            }
            catch (Exception ex)
            {
                Warn("Unity Input unavailable (" + ex.GetType().Name + ")");
            }
            return false;
        }

        public static bool LegacyKeyDown(KeyCode key)
        {
            try
            {
                return Input.GetKeyDown(key);
            }
            catch (Exception ex)
            {
                Warn("Unity Input.GetKeyDown unavailable (" + ex.GetType().Name + ")");
                return false;
            }
        }

        public static bool LegacyKey(KeyCode key)
        {
            try
            {
                return Input.GetKey(key);
            }
            catch (Exception ex)
            {
                Warn("Unity Input.GetKey unavailable (" + ex.GetType().Name + ")");
                return false;
            }
        }
    }
}
