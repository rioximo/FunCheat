using System;
using System.Runtime.InteropServices;
using UnityEngine;

namespace OpenCodeCheats
{
    // Единая точка ввода чита.
    //
    // Кросс-платформенность:
    //  * Windows (включая Proton/Wine) — быстрый глобальный опрос через user32.dll,
    //    как в оригинальном трейнере, плюс Unity Input как запасной канал.
    //  * Нативные Linux/macOS-сборки (BepInEx_linux / BepInEx_macos) — user32.dll
    //    нет и быть не может, поэтому P/Invoke даже не вызывается; все клавиши и
    //    мышь читаются через старый Unity Input (InputLegacyModule), который
    //    работает на всех трёх ОС.
    //  * Инжекция синтетических клавиш/мыши (AI-автоматизация) — Windows-only:
    //    Unity не умеет синтезировать ОС-ввод. На других ОС методы безопасно
    //    возвращают false, не роняя игру.
    internal static class NativeInput
    {
        // Платформу определяем по CLR: под Proton/Wine процесс остаётся Windows-
        // процессом (Win32NT) и user32 доступен; на нативных Linux/macOS будет Unix.
        private static readonly bool IsWindows =
            Environment.OSVersion.Platform == PlatformID.Win32NT;

        private static bool nativeAvailable = IsWindows;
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

        // ------------------------------------------------------------ VK -> KeyCode

        // Полная таблица виртуальных клавиш Windows, которые могут использоваться
        // читом, в Unity KeyCode. Нужна на Linux/macOS, где GetAsyncKeyState нет.
        // На Windows тоже работает как второй, независимый канал опроса.
        private static KeyCode? MapVirtualKey(int vk)
        {
            // Цифры ряда 0..9: VK 0x30..0x39 совпадают с KeyCode.Alpha0..Alpha9.
            if (vk >= 0x30 && vk <= 0x39)
            {
                return (KeyCode)((int)KeyCode.Alpha0 + (vk - 0x30));
            }
            // Буквы A..Z: VK — это ASCII в верхнем регистре (0x41..0x5A),
            // а KeyCode.A..Z идут с 97 (нижний регистр), поэтому сдвиг +32.
            if (vk >= 0x41 && vk <= 0x5A)
            {
                return (KeyCode)((int)KeyCode.A + (vk - 0x41));
            }
            // Нумпад 0..9 (VK_NUMPAD0..9 = 0x60..0x69).
            if (vk >= 0x60 && vk <= 0x69)
            {
                return (KeyCode)((int)KeyCode.Keypad0 + (vk - 0x60));
            }
            // F1..F12 (VK_F1..F12 = 0x70..0x7B).
            if (vk >= 0x70 && vk <= 0x7B)
            {
                return (KeyCode)((int)KeyCode.F1 + (vk - 0x70));
            }

            switch (vk)
            {
                case 0x08: return KeyCode.Backspace;
                case 0x09: return KeyCode.Tab;
                case 0x0D: return KeyCode.Return;
                case 0x10: return KeyCode.LeftShift;      // VK_SHIFT (общий)
                case 0x11: return KeyCode.LeftControl;    // VK_CONTROL (общий)
                case 0x12: return KeyCode.LeftAlt;        // VK_MENU (общий)
                case 0x14: return KeyCode.CapsLock;
                case 0x1B: return KeyCode.Escape;
                case 0x20: return KeyCode.Space;
                case 0x21: return KeyCode.PageUp;
                case 0x22: return KeyCode.PageDown;
                case 0x23: return KeyCode.End;
                case 0x24: return KeyCode.Home;
                case 0x25: return KeyCode.LeftArrow;
                case 0x26: return KeyCode.UpArrow;
                case 0x27: return KeyCode.RightArrow;
                case 0x28: return KeyCode.DownArrow;
                case 0x2D: return KeyCode.Insert;
                case 0x2E: return KeyCode.Delete;
                case 0x6A: return KeyCode.KeypadMultiply;
                case 0x6B: return KeyCode.KeypadPlus;
                case 0x6D: return KeyCode.KeypadMinus;
                case 0x6E: return KeyCode.KeypadPeriod;
                case 0x6F: return KeyCode.KeypadDivide;
                // OEM-клавиши американской раскладки.
                case 0xBA: return KeyCode.Semicolon;       // ;:
                case 0xBB: return KeyCode.Equals;          // =+
                case 0xBC: return KeyCode.Comma;           // ,<
                case 0xBD: return KeyCode.Minus;           // -_
                case 0xBE: return KeyCode.Period;          // .>
                case 0xBF: return KeyCode.Slash;           // /?
                case 0xC0: return KeyCode.BackQuote;       // `~
                case 0xDB: return KeyCode.LeftBracket;    // [{
                case 0xDC: return KeyCode.Backslash;       // \|
                case 0xDD: return KeyCode.RightBracket;   // ]}
                case 0xDE: return KeyCode.Quote;           // '"
                default: return null;
            }
        }

        private static bool NativeDown(int vKey)
        {
            // На не-Windows user32 нет — даже не пробуем (без исключений в каждом кадре).
            if (!IsWindows || !nativeAvailable) return false;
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
            // 1) Windows-нативный опрос (глобальные хоткеи, точное состояние).
            if (NativeDown(vKey)) return true;

            // 2) Кросс-платформенный Unity Input по таблице VK -> KeyCode.
            try
            {
                KeyCode? mapped = MapVirtualKey(vKey);
                if (mapped.HasValue && Input.GetKey(mapped.Value)) return true;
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
            if (NativeDown(0x01)) return true;   // VK_LBUTTON
            try
            {
                return Input.GetMouseButton(0);
            }
            catch (Exception ex)
            {
                Warn("Unity Input.GetMouseButton unavailable (" + ex.GetType().Name + ")");
                return false;
            }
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
                return Vector2.zero;
            }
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
                return Vector2.zero;
            }
        }

        // ------------------------------------------------------------ AI input
        //
        // Синтез ОС-ввода нужен только AI-автоматизации. На Linux/macOS для этого
        // потребовались бы XTest/CGEvent отдельными реализациями; сейчас функции
        // безопасно сообщают "не поддерживается", а остальной чит работает полностью.

        private static bool InjectionUnsupported()
        {
            if (IsWindows) return false;
            Warn("synthetic input injection is Windows-only; this AI action is skipped on this OS");
            return true;
        }

        public static bool KeyDown(int virtualKey)
        {
            if (InjectionUnsupported()) return false;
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
            if (InjectionUnsupported()) return false;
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
            if (InjectionUnsupported()) return false;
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
            if (InjectionUnsupported()) return false;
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
            if (InjectionUnsupported()) return false;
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
