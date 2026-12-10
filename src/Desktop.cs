using System;
using System.ComponentModel;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

internal static class Desktop
{
    private delegate bool EnumCallback(IntPtr window, IntPtr arg);
    [DllImport("user32.dll", CharSet=CharSet.Unicode)] static extern IntPtr FindWindow(string name, string title);
    [DllImport("user32.dll", CharSet=CharSet.Unicode)] static extern IntPtr FindWindowEx(IntPtr parent, IntPtr after, string name, string title);
    [DllImport("user32.dll")] static extern bool EnumWindows(EnumCallback callback, IntPtr arg);
    [DllImport("user32.dll")] static extern IntPtr SendMessageTimeout(IntPtr window, uint msg, IntPtr w, IntPtr l, uint flags, uint timeout, out IntPtr result);
    [DllImport("user32.dll", SetLastError=true)] static extern IntPtr SetParent(IntPtr child, IntPtr parent);
    [DllImport("user32.dll")] static extern IntPtr GetParent(IntPtr child);
    [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr window, int index);
    [DllImport("user32.dll")] static extern int SetWindowLong(IntPtr window, int index, int value);
    [DllImport("user32.dll")] static extern bool SetLayeredWindowAttributes(IntPtr window, uint color, byte alpha, uint flags);
    [DllImport("user32.dll", SetLastError=true)] static extern bool SetWindowPos(IntPtr window, IntPtr after, int x, int y, int w, int h, uint flags);
    [DllImport("user32.dll")] static extern int MapWindowPoints(IntPtr from, IntPtr to, ref Point point, uint count);
    [DllImport("user32.dll")] internal static extern bool SetProcessDpiAwarenessContext(IntPtr context);

    internal static void Attach(IntPtr window)
    {
        var progman = FindWindow("Progman", null);
        if (progman == IntPtr.Zero) throw new InvalidOperationException("Windows Explorer is unavailable. Restart Explorer, then reopen the wallpaper.");
        IntPtr ignored;
        SendMessageTimeout(progman, 0x052C, new IntPtr(13), IntPtr.Zero, 2, 1000, out ignored);
        SendMessageTimeout(progman, 0x052C, new IntPtr(13), new IntPtr(1), 2, 1000, out ignored);
        var icons = FindWindowEx(progman, IntPtr.Zero, "SHELLDLL_DefView", null);
        bool raised = icons != IntPtr.Zero && (GetWindowLong(progman, -20) & 0x00200000) != 0;
        var parent = raised ? progman : IntPtr.Zero;
        if (!raised)
        {
            EnumWindows(delegate(IntPtr candidate, IntPtr arg) {
                if (FindWindowEx(candidate, IntPtr.Zero, "SHELLDLL_DefView", null) != IntPtr.Zero)
                    parent = FindWindowEx(IntPtr.Zero, candidate, "WorkerW", null);
                return parent == IntPtr.Zero;
            }, IntPtr.Zero);
        }
        if (parent == IntPtr.Zero) throw new InvalidOperationException("Explorer did not supply a desktop wallpaper layer. Try Start.cmd -Preview to run in a window.");
        SetWindowLong(window, -16, (GetWindowLong(window, -16) & 0x7fffffff) | 0x40000000);
        if (raised)
        {
            SetWindowLong(window, -20, GetWindowLong(window, -20) | 0x80000);
            SetLayeredWindowAttributes(window, 0, 255, 2);
        }
        SetParent(window, parent);
        if (GetParent(window) != parent) throw new Win32Exception(Marshal.GetLastWin32Error(), "Could not attach the window to the desktop.");
        Rectangle bounds = Screen.PrimaryScreen.Bounds;
        Point origin = bounds.Location;
        MapWindowPoints(IntPtr.Zero, parent, ref origin, 1);
        if (!SetWindowPos(window, raised ? icons : IntPtr.Zero, origin.X, origin.Y, bounds.Width, bounds.Height, 0x10 | 0x20 | 0x40))
            throw new Win32Exception(Marshal.GetLastWin32Error());
    }
}
