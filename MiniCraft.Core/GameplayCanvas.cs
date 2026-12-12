using System;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using CSharpGL;

namespace MiniCraft.Core
{
    internal sealed class GameplayCanvas : WinGLCanvas
    {
        private const int SetCursorMessage = 0x0020;
        private const int RawInputMessage = 0x00ff;
        private bool rawMouse;
        internal bool HideGameplayCursor { get; private set; }

        [DllImport("user32.dll")]
        private static extern IntPtr SetCursor(IntPtr cursor);
        internal static void SuppressCursor() => SetCursor(IntPtr.Zero);

        [StructLayout(LayoutKind.Sequential)]
        private struct RawDevice
        {
            internal ushort UsagePage, Usage;
            internal uint Flags;
            internal IntPtr Window;
        }

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool RegisterRawInputDevices(ref RawDevice device, uint count, uint size);

        [DllImport("user32.dll")]
        private static extern unsafe uint GetRawInputData(IntPtr input, uint command, byte* data, ref uint size, uint headerSize);

        internal void SetGameplayCursorHidden(bool hidden)
        {
            if (HideGameplayCursor != hidden)
            {
                var device = new RawDevice
                {
                    UsagePage = 1, Usage = 2, Flags = hidden ? 0u : 1u,
                    Window = hidden ? Handle : IntPtr.Zero
                };
                bool registered = RegisterRawInputDevices(ref device, 1, (uint)Marshal.SizeOf(typeof(RawDevice)));
                rawMouse = hidden && registered;
                if (Game.GameState.manipulater != null)
                    Game.GameState.manipulater.UseRawMouse = rawMouse;
            }
            HideGameplayCursor = hidden;
            if (hidden) SetCursor(IntPtr.Zero);
            else SetCursor(Cursors.Arrow.Handle);
        }

        protected override void WndProc(ref Message message)
        {
            if (rawMouse && message.Msg == RawInputMessage)
                ReadMouse(message.LParam);
            if (HideGameplayCursor && message.Msg == SetCursorMessage &&
                (message.LParam.ToInt64() & 0xffff) == 1)
            {
                SetCursor(IntPtr.Zero);
                message.Result = new IntPtr(1);
                return;
            }
            base.WndProc(ref message);
        }

        private static unsafe void ReadMouse(IntPtr input)
        {
            uint headerSize = (uint)(8 + 2 * IntPtr.Size);
            uint size = headerSize + 24;
            byte* bytes = stackalloc byte[(int)size];
            if (GetRawInputData(input, 0x10000003, bytes, ref size, headerSize) != headerSize + 24 ||
                *(uint*)bytes != 0) return;
            byte* mouse = bytes + headerSize;
            if ((*(ushort*)mouse & 1) != 0) return;
            Game.GameState.manipulater?.RotateView(*(int*)(mouse + 12), *(int*)(mouse + 16));
        }
    }
}
