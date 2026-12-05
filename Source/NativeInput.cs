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

        [DllImport("user32.dll")]
        private static extern void mouse_event(uint flags, int dx, int dy, uint data, UIntPtr extraInfo);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern uint SendInput(uint count, INPUT[] inputs, int size);

        [StructLayout(LayoutKind.Sequential)]
        private struct INPUT
        {
            public uint type;
            public InputUnion data;
        }

        [StructLayout(LayoutKind.Explicit)]
        private struct InputUnion
        {
            [FieldOffset(0)] public MOUSEINPUT mouse;
            [FieldOffset(0)] public KEYBDINPUT keyboard;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct MOUSEINPUT
        {
            public int dx;
            public int dy;
            public uint mouseData;
            public uint flags;
            public uint time;
            public IntPtr extraInfo;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct KEYBDINPUT
        {
            public ushort virtualKey;
            public ushort scanCode;
            public uint flags;
            public uint time;
            public IntPtr extraInfo;
        }

        private const uint InputKeyboard = 1;
        private const uint InputMouse = 0;
        private const uint FlagKeyUp = 0x0002;
        private const uint Unicode = 0x0004;
        private const uint FlagMouseMove = 0x0001;
        private const uint MouseLeftDown = 0x0002;
        private const uint MouseLeftUp = 0x0004;
        private const uint MouseRightDown = 0x0008;
        private const uint MouseRightUp = 0x0010;
        private const uint MouseMiddleDown = 0x0020;
        private const uint MouseMiddleUp = 0x0040;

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

        public static bool LeftDown()
        {
            if (NativeDown(0x01)) return true;
            try
            {
                return Input.GetMouseButton(0);
            }
            catch (Exception ex)
            {
                Warn("Unity Input.GetMouseButton unavailable (" + ex.GetType().Name + ")");
            }
            return false;
        }

        public static Vector2 MousePosition()
        {
            try
            {
                return Input.mousePosition;
            }
            catch (Exception ex)
            {
                Warn("Unity Input.mousePosition unavailable (" + ex.GetType().Name + ")");
            }
            return Vector2.zero;
        }

        // При заблокированном курсоре mousePosition стоит в центре, поэтому
        // для перетаскивания берём приращения мыши (в пикселях).
        public static Vector2 MouseDelta()
        {
            try
            {
                return new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y"));
            }
            catch (Exception ex)
            {
                Warn("Unity mouse axes unavailable (" + ex.GetType().Name + ")");
            }
            return Vector2.zero;
        }

        // ------------------------------------------------------------ AI input

        public static bool KeyDown(int virtualKey)
        {
            if (virtualKey <= 0 || virtualKey > 254) return false;
            try
            {
                INPUT down = new INPUT();
                down.type = InputKeyboard;
                down.data.keyboard.virtualKey = (ushort)virtualKey;
                down.data.keyboard.scanCode = 0;
                down.data.keyboard.flags = 0;
                SendInput(1, new INPUT[] { down }, Marshal.SizeOf(typeof(INPUT)));
                return true;
            }
            catch (Exception ex)
            {
                Warn("keyboard injection unavailable (" + ex.GetType().Name + ")");
                return false;
            }
        }

        public static bool KeyUp(int virtualKey)
        {
            if (virtualKey <= 0 || virtualKey > 254) return false;
            try
            {
                INPUT up = new INPUT();
                up.type = InputKeyboard;
                up.data.keyboard.virtualKey = (ushort)virtualKey;
                up.data.keyboard.scanCode = 0;
                up.data.keyboard.flags = FlagKeyUp;
                SendInput(1, new INPUT[] { up }, Marshal.SizeOf(typeof(INPUT)));
                return true;
            }
            catch (Exception ex)
            {
                Warn("keyboard injection unavailable (" + ex.GetType().Name + ")");
                return false;
            }
        }

        // Ввод произвольного текста через Unicode-события: работает и с
        // кириллицей, если игра читает Input.inputString или UI-поле.
        public static bool TypeText(string text)
        {
            if (string.IsNullOrEmpty(text)) return false;
            try
            {
                for (int i = 0; i < text.Length; i++)
                {
                    char c = text[i];
                    if (c == '\r') continue;
                    if (c == '\n')
                    {
                        KeyDown(0x0D);
                        KeyUp(0x0D);
                        continue;
                    }
                    if (c == '\t')
                    {
                        KeyDown(0x09);
                        KeyUp(0x09);
                        continue;
                    }
                    INPUT[] pair = new INPUT[2];
                    pair[0].type = InputKeyboard;
                    pair[0].data.keyboard.virtualKey = 0;
                    pair[0].data.keyboard.scanCode = c;
                    pair[0].data.keyboard.flags = Unicode;
                    pair[1].type = InputKeyboard;
                    pair[1].data.keyboard.virtualKey = 0;
                    pair[1].data.keyboard.scanCode = c;
                    pair[1].data.keyboard.flags = Unicode | FlagKeyUp;
                    SendInput(2, pair, Marshal.SizeOf(typeof(INPUT)));
                }
                return true;
            }
            catch (Exception ex)
            {
                Warn("text injection unavailable (" + ex.GetType().Name + ")");
                return false;
            }
        }

        public static bool MouseMove(int dx, int dy)
        {
            try
            {
                mouse_event(FlagMouseMove, dx, dy, 0, UIntPtr.Zero);
                return true;
            }
            catch (Exception ex)
            {
                Warn("mouse injection unavailable (" + ex.GetType().Name + ")");
                return false;
            }
        }

        public static bool MouseButton(string button, bool down)
        {
            uint flag;
            string key = (button ?? "left").Trim().ToLowerInvariant();
            if (key == "right") flag = down ? MouseRightDown : MouseRightUp;
            else if (key == "middle") flag = down ? MouseMiddleDown : MouseMiddleUp;
            else flag = down ? MouseLeftDown : MouseLeftUp;
            try
            {
                mouse_event(flag, 0, 0, 0, UIntPtr.Zero);
                return true;
            }
            catch (Exception ex)
            {
                Warn("mouse injection unavailable (" + ex.GetType().Name + ")");
                return false;
            }
        }
    }
}
