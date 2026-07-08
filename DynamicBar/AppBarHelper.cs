using System;
using System.Runtime.InteropServices;
using Microsoft.UI;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using WinRT.Interop;

namespace DynamicBar;

/// <summary>
/// 将窗口注册为系统 AppBar（应用程序桌面工具栏），使其占据屏幕顶边并让系统的
/// 任务栏/最大化窗口自动避让。
/// 使用定时轮询代替窗口子类化来响应布局变更，避免 P/Invoke 子类化在 WinAppSDK 2.2 中的兼容性问题。
/// </summary>
public sealed class AppBarHelper : IDisposable
{
    private const int ABM_NEW = 0x00000000;
    private const int ABM_REMOVE = 0x00000001;
    private const int ABM_QUERYPOS = 0x00000002;
    private const int ABM_SETPOS = 0x00000003;
    private const int ABM_GETTASKBARPOS = 0x00000005;

    private const int ABE_TOP = 1;
    private const int ABE_BOTTOM = 2;

    [StructLayout(LayoutKind.Sequential)]
    private struct APPBARDATA
    {
        public int cbSize;
        public IntPtr hWnd;
        public uint uCallbackMessage;
        public uint uEdge;
        public RECT rc;
        public IntPtr lParam;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct RECT
    {
        public int left, top, right, bottom;
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr SHAppBarMessage(int dwMessage, ref APPBARDATA pData);

    [DllImport("user32.dll")]
    private static extern bool MoveWindow(IntPtr hWnd, int x, int y, int nWidth, int nHeight, bool bRepaint);

    private readonly Window _window;
    private readonly IntPtr _hWnd;
    private readonly int _height;
    private bool _disposed;
    private PeriodicTimer? _pollTimer;
    private CancellationTokenSource? _pollCts;
    private RECT _lastScreenBounds;
    private DateTime _lastPositionTime = DateTime.MinValue;
    private bool _pendingReposition;

    /// <summary>获取系统任务栏高度（默认 40）。</summary>
    private static int GetTaskBarHeight()
    {
        // Windows 11 默认任务栏高度为 48（小图标 40）
        // 用 GetSystemMetrics 获取更精确的值
        try
        {
            var data = new APPBARDATA
            {
                cbSize = Marshal.SizeOf<APPBARDATA>(),
                hWnd = IntPtr.Zero,
                uCallbackMessage = 0,
                uEdge = ABE_BOTTOM
            };
            var ret = SHAppBarMessage(ABM_GETTASKBARPOS, ref data);
            if (ret != IntPtr.Zero)
            {
                return data.rc.bottom - data.rc.top;
            }
        }
        catch { }
        return 48; // 默认 Windows 11 任务栏高度
    }

    public AppBarHelper(Window window, int? height = null)
    {
        _window = window;
        _hWnd = WindowNative.GetWindowHandle(window);
        _height = height ?? GetTaskBarHeight();

        // 注册 AppBar（不需要回调消息，仅用于系统预留空间）
        var data = NewData();
        SHAppBarMessage(ABM_NEW, ref data);

        PositionToWorkArea();

        // 启动定时轮询检测工作区变化（替代 ABN_POSCHANGED 子类化）
        _pollCts = new CancellationTokenSource();
        _pollTimer = new PeriodicTimer(TimeSpan.FromMilliseconds(500));
        _ = PollLoop(_pollCts.Token);
    }

    private APPBARDATA NewData()
    {
        return new APPBARDATA
        {
            cbSize = Marshal.SizeOf<APPBARDATA>(),
            hWnd = _hWnd,
            uCallbackMessage = 0, // 不使用回调消息
            uEdge = ABE_TOP
        };
    }

    private void PositionToWorkArea()
    {
        // 防抖：1 秒内不重复执行
        if ((DateTime.Now - _lastPositionTime).TotalMilliseconds < 1000)
        {
            _pendingReposition = false;
            return;
        }
        _lastPositionTime = DateTime.Now;
        _pendingReposition = false;

        var data = NewData();
        var display = DisplayArea.GetFromWindowId(
            Win32Interop.GetWindowIdFromWindow(_hWnd), DisplayAreaFallback.Primary);

        // 使用屏幕边界（OuterBounds），而非 WorkArea
        // AppBar 位于屏幕顶部，应以全屏宽度为准
        var screen = display.OuterBounds;

        data.rc.left = screen.X;
        data.rc.top = screen.Y;      // 屏幕顶部
        data.rc.right = screen.X + screen.Width;
        data.rc.bottom = screen.Y + _height;

        // QUERYPOS 让系统根据已注册的 AppBar 调整位置
        SHAppBarMessage(ABM_QUERYPOS, ref data);
        data.rc.bottom = data.rc.top + _height;
        SHAppBarMessage(ABM_SETPOS, ref data);

        MoveWindow(_hWnd, data.rc.left, data.rc.top,
            data.rc.right - data.rc.left, data.rc.bottom - data.rc.top, true);

        // 保存屏幕边界用于轮询检测
        _lastScreenBounds.left = screen.X;
        _lastScreenBounds.top = screen.Y;
        _lastScreenBounds.right = screen.X + screen.Width;
        _lastScreenBounds.bottom = screen.Y + _height;
    }

    private async Task PollLoop(CancellationToken token)
    {
        try
        {
            while (await _pollTimer!.WaitForNextTickAsync(token))
            {
                var display = DisplayArea.GetFromWindowId(
                    Win32Interop.GetWindowIdFromWindow(_hWnd), DisplayAreaFallback.Primary);
                var screen = display.OuterBounds;

                // 屏幕边界发生变化时重新定位
                if (_lastScreenBounds.left != screen.X || _lastScreenBounds.top != screen.Y ||
                    _lastScreenBounds.right != screen.X + screen.Width)
                {
                    // 防抖：如果已有待处理的重新定位，不再重复入队
                    if (!_pendingReposition)
                    {
                        _pendingReposition = true;
                        _window.DispatcherQueue.TryEnqueue(PositionToWorkArea);
                    }
                }
            }
        }
        catch (OperationCanceledException) { }
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;

        _pollCts?.Cancel();
        _pollTimer?.Dispose();

        var data = NewData();
        SHAppBarMessage(ABM_REMOVE, ref data);
    }
}
