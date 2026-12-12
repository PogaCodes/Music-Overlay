using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace MusicOverlay.Services;

/// <summary>
/// Hosts the WPF widget in Explorer's desktop WorkerW window. This keeps it
/// on the desktop wallpaper layer instead of above normal application windows.
/// </summary>
public sealed class DesktopWallpaperHost
{
    private const int GwlStyle = -16;
    private const long WsChild = 0x40000000L;
    private const long WsPopup = unchecked((long)0x80000000);
    private const uint WmSpawnWorker = 0x052C;
    private const uint SmtoNormal = 0x0000;
    private const uint SwpNoSize = 0x0001;
    private const uint SwpNoMove = 0x0002;
    private const uint SwpNoZOrder = 0x0004;
    private const uint SwpNoActivate = 0x0010;
    private const uint SwpFrameChanged = 0x0020;

    private IntPtr _parent;

    public bool IsAttached(Window window)
    {
        var handle = new WindowInteropHelper(window).Handle;
        return handle != IntPtr.Zero
            && _parent != IntPtr.Zero
            && IsWindow(_parent)
            && GetParent(handle) == _parent;
    }

    public bool Attach(Window window)
    {
        var handle = new WindowInteropHelper(window).Handle;
        if (handle == IntPtr.Zero)
            return false;

        var desktopWorker = FindDesktopWorker();
        if (desktopWorker == IntPtr.Zero)
            return false;

        if (GetParent(handle) != desktopWorker)
        {
            var style = GetWindowLongPtr(handle, GwlStyle).ToInt64();
            var childStyle = (style & ~WsPopup) | WsChild;
            SetWindowLongPtr(handle, GwlStyle, new IntPtr(childStyle));
            SetParent(handle, desktopWorker);

            if (GetParent(handle) != desktopWorker)
                return false;

            SetWindowPos(handle, IntPtr.Zero, 0, 0, 0, 0,
                SwpNoMove | SwpNoSize | SwpNoZOrder | SwpNoActivate | SwpFrameChanged);
        }

        _parent = desktopWorker;
        UpdatePosition(window);
        return true;
    }

    public void UpdatePosition(Window window)
    {
        var handle = new WindowInteropHelper(window).Handle;
        if (handle == IntPtr.Zero || _parent == IntPtr.Zero || GetParent(handle) != _parent)
            return;

        try
        {
            var screenOrigin = window.PointToScreen(new Point(0, 0));
            var clientOrigin = new NativePoint
            {
                X = (int)Math.Round(screenOrigin.X),
                Y = (int)Math.Round(screenOrigin.Y)
            };

            if (ScreenToClient(_parent, ref clientOrigin))
            {
                SetWindowPos(handle, IntPtr.Zero, clientOrigin.X, clientOrigin.Y, 0, 0,
                    SwpNoSize | SwpNoZOrder | SwpNoActivate);
            }
        }
        catch (InvalidOperationException)
        {
            // WPF can briefly report an unavailable presentation source during
            // shell transitions. A later update will position the window again.
        }
    }

    private static IntPtr FindDesktopWorker()
    {
        var programManager = FindWindow("Progman", null);
        if (programManager != IntPtr.Zero)
        {
            SendMessageTimeout(programManager, WmSpawnWorker, new IntPtr(0xD),
                new IntPtr(1), SmtoNormal, 1000, out _);
        }

        var worker = IntPtr.Zero;
        EnumWindows((topLevel, _) =>
        {
            var desktopView = FindWindowEx(topLevel, IntPtr.Zero, "SHELLDLL_DefView", null);
            if (desktopView == IntPtr.Zero)
                return true;

            // The WorkerW immediately after the desktop-view window is the
            // wallpaper host that sits behind desktop icons and app windows.
            worker = FindWindowEx(IntPtr.Zero, topLevel, "WorkerW", null);
            return false;
        }, IntPtr.Zero);

        return worker;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct NativePoint
    {
        public int X;
        public int Y;
    }

    private delegate bool EnumWindowsCallback(IntPtr window, IntPtr parameter);

    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern IntPtr FindWindow(string? className, string? windowName);

    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern IntPtr FindWindowEx(
        IntPtr parent, IntPtr childAfter, string? className, string? windowName);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool EnumWindows(EnumWindowsCallback callback, IntPtr parameter);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr SendMessageTimeout(
        IntPtr window, uint message, IntPtr wParam, IntPtr lParam,
        uint flags, uint timeout, out IntPtr result);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr SetParent(IntPtr child, IntPtr newParent);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr GetParent(IntPtr window);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool IsWindow(IntPtr window);

    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW", SetLastError = true)]
    private static extern IntPtr GetWindowLongPtr(IntPtr window, int index);

    [DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW", SetLastError = true)]
    private static extern IntPtr SetWindowLongPtr(IntPtr window, int index, IntPtr value);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool ScreenToClient(IntPtr window, ref NativePoint point);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool SetWindowPos(
        IntPtr window, IntPtr insertAfter, int x, int y, int width, int height, uint flags);
}
