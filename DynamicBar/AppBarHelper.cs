using System;
using System.Runtime.InteropServices;
using Microsoft.UI;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using WinUIEx;

namespace DynamicBar;

/// <summary>
/// 将窗口注册为系统 AppBar（应用程序桌面工具栏），使其占据屏幕顶边并让系统的
/// 任务栏/最大化窗口自动避让（与任务栏行为一致）。
/// 通过 SHAppBarMessage 注册，并子类化窗口过程以响应系统布局变更（ABN_POSCHANGED）。
/// </summary>
public sealed class AppBarHelper : IDisposable
{
    private const int ABM_NEW = 0x00000000;
    private const int ABM_REMOVE = 0x00000001;
    private const int ABM_QUERYPOS = 0x00000002;
    private const int ABM_SETPOS = 0x00000003;

    private const int ABE_TOP = 1;

    private const int WM_DESTROY = 0x0002;
    private const int ABN_STATECHANGE = 0x0000;
    private const int ABN_POSCHANGED = 0x0001;
    private const int ABN_FULLSCREENAPP = 0x0002;

    [StructLayout(LayoutKind.Sequential)]
    private struct APPBARDATA
    {
        public int cbSize;
        public IntPtr hWnd;
        public int uCallbackMessage;
        public int uEdge;
        public RECT rc;
        public IntPtr lParam;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct RECT
    {
        public int left, top, right, bottom;
    }

    private delegate IntPtr WndProcDelegate(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr SHAppBarMessage(int dwMessage, ref APPBARDATA pData);

    [DllImport("user32.dll")]
    private static extern IntPtr SetWindowLongPtr(IntPtr hWnd, int nIndex, IntPtr dwNewLong);

    [DllImport("user32.dll")]
    private static extern IntPtr CallWindowProc(IntPtr lpPrevWndFunc, IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);

    [DllImport("user32.dll")]
    private static extern bool MoveWindow(IntPtr hWnd, int x, int y, int nWidth, int nHeight, bool bRepaint);

    private const int GWLP_WNDPROC = -4;

    private readonly Window _window;
    private readonly IntPtr _hWnd;
    private readonly int _height;
    private readonly WndProcDelegate _newWndProc;
    private IntPtr _oldWndProc;
    private GCHandle _procHandle;
    private bool _disposed;
    private readonly int _callbackId;

    public AppBarHelper(Window window, int height)
    {
        _window = window;
        _hWnd = window.GetWindowHandle();
        _height = height;
        _callbackId = RegisterWindowMessage("DynamicBarAppBarNotify");
        _newWndProc = new WndProcDelegate(WndProc);
        _procHandle = GCHandle.Alloc(_newWndProc);

        // 子类化
        _oldWndProc = SetWindowLongPtr(_hWnd, GWLP_WNDPROC, Marshal.GetFunctionPointerForDelegate(_newWndProc));

        // 注册 AppBar
        var data = NewData();
        data.uCallbackMessage = _callbackId;
        SHAppBarMessage(ABM_NEW, ref data);

        PositionToWorkArea();
    }

    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern int RegisterWindowMessage(string lpString);

    private APPBARDATA NewData()
    {
        return new APPBARDATA
        {
            cbSize = Marshal.SizeOf<APPBARDATA>(),
            hWnd = _hWnd,
            uCallbackMessage = _callbackId,
            uEdge = ABE_TOP
        };
    }

    /// <summary>向系统查询当前可用工作区并定位本窗口到顶边。</summary>
    private void PositionToWorkArea()
    {
        var data = NewData();
        var display = DisplayArea.GetFromWindowId(
            Win32Interop.GetWindowIdFromWindow(_hWnd), DisplayAreaFallback.Primary);
        var wa = display.WorkArea;

        data.rc.left = wa.X;
        data.rc.top = wa.Y;
        data.rc.right = wa.X + wa.Width;
        data.rc.bottom = wa.Y + _height;

        // 1) 查询：系统会收缩矩形以避开任务栏
        SHAppBarMessage(ABM_QUERYPOS, ref data);
        // 顶边 AppBar：把底部锁回顶部 + 高度
        data.rc.bottom = data.rc.top + _height;

        // 2) 提交：系统据此正式预留空间
        SHAppBarMessage(ABM_SETPOS, ref data);

        MoveWindow(_hWnd, data.rc.left, data.rc.top,
            data.rc.right - data.rc.left, data.rc.bottom - data.rc.top, true);

        // 保持置顶（WinUIEx 扩展）
        _window.SetWindowPosition(data.rc.left, data.rc.top);
    }

    private IntPtr WndProc(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam)
    {
        if (msg == (uint)_callbackId)
        {
            switch ((int)wParam)
            {
                case ABN_POSCHANGED:
                case ABN_STATECHANGE:
                    PositionToWorkArea();
                    break;
                case ABN_FULLSCREENAPP:
                    // lParam != 0 表示有全屏应用进入，可选隐藏；此处保持显示
                    break;
            }
            return IntPtr.Zero;
        }

        if (msg == WM_DESTROY)
        {
            Remove();
        }

        return CallWindowProc(_oldWndProc, hWnd, msg, wParam, lParam);
    }

    private void Remove()
    {
        if (_disposed) return;
        var data = NewData();
        SHAppBarMessage(ABM_REMOVE, ref data);
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        Remove();
        if (_oldWndProc != IntPtr.Zero)
            SetWindowLongPtr(_hWnd, GWLP_WNDPROC, _oldWndProc);
        if (_procHandle.IsAllocated)
            _procHandle.Free();
    }
}
