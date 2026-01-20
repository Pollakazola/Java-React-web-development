using System;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace ControllerMouseClamp.Native
{
    public static class WinApi
    {
        [StructLayout(LayoutKind.Sequential)]
        public struct POINT
        {
            public int X;
            public int Y;
        }

        [StructLayout(LayoutKind.Sequential)]
        struct INPUT
        {
            public uint type;
            public MOUSEINPUT mi;
        }

        [StructLayout(LayoutKind.Sequential)]
        struct MOUSEINPUT
        {
            public int dx;
            public int dy;
            public uint mouseData;
            public uint dwFlags;
            public uint time;
            public IntPtr dwExtraInfo;
        }

        // Input Type & Mouse Flags
        const uint INPUT_MOUSE = 0;
        const uint MOUSEEVENTF_MOVE = 0x0001;

        [DllImport("user32.dll")]
        public static extern bool GetCursorPos(out POINT lpPoint);

        [DllImport("user32.dll")]
        public static extern bool SetCursorPos(int X, int Y);

        [DllImport("user32.dll")]
        public static extern int ShowCursor(bool bShow);

        /// <summary>
        /// Reliably hides the cursor regardless of its current state.
        /// </summary>
        public static void EnsureCursorHidden()
        {
            while (ShowCursor(false) >= 0) { }
        }

        /// <summary>
        /// Reliably shows the cursor regardless of its current state.
        /// </summary>
        public static void EnsureCursorShown()
        {
            while (ShowCursor(true) < 0) { }
        }

        [DllImport("user32.dll")]
        static extern short GetAsyncKeyState(Keys vKey);

        [DllImport("user32.dll")]
        static extern uint SendInput(uint nInputs, [In] INPUT[] pInputs, int cbSize);

        public static void MoveMouseRelative(int dx, int dy)
        {
            if (dx == 0 && dy == 0)
                return;
            var input = new INPUT
            {
                type = INPUT_MOUSE,
                mi = new MOUSEINPUT
                {
                    dx = dx,
                    dy = dy,
                    dwFlags = MOUSEEVENTF_MOVE,
                    mouseData = 0,
                    time = 0,
                    dwExtraInfo = IntPtr.Zero
                }
            };
            INPUT[] inputs = new[] { input };
            SendInput(1, inputs, Marshal.SizeOf(typeof(INPUT)));
        }

        public static bool IsKeyPressed(Keys key)
        {
            return (GetAsyncKeyState(key) & 0x8000) != 0;
        }
    }
}

