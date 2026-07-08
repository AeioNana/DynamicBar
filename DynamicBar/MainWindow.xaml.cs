using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using WinRT.Interop;

namespace DynamicBar;

public sealed partial class MainWindow : Window
{
    private readonly WidgetManager _widgetManager;
    private AppBarHelper? _appBar;

    public MainWindow()
    {
        this.InitializeComponent();
        SettingsWindow.MainWindowInstance = this;
        _widgetManager = App.Services.GetRequiredService<WidgetManager>();

        this.Activated += OnFirstActivated;
        this.Activated += OnActivated;
        this.Closed += OnClosed;
    }

    private bool _initialized;
    private void OnFirstActivated(object sender, WindowActivatedEventArgs args)
    {
        if (_initialized) return;
        _initialized = true;
        this.Activated -= OnFirstActivated;

        var hWnd = WindowNative.GetWindowHandle(this);
        var windowId = Win32Interop.GetWindowIdFromWindow(hWnd);
        var appWindow = AppWindow.GetFromWindowId(windowId);

        // 不在任务栏显示窗口按钮 — 通过工具窗口样式隐藏
        HideFromTaskbar(hWnd);

        if (appWindow.Presenter is OverlappedPresenter p)
        {
            p.SetBorderAndTitleBar(false, false);
            p.IsResizable = false;
            p.IsMaximizable = false;
        }

        // Mica 材质背景 — 直接通过 DWM API 设置，避免 WinUI 失焦自动关闭
        EnableMicaPermanent(hWnd);

        // 禁用窗口圆角 — AppBar 全屏宽度，必须直边贴齐屏幕
        DisableWindowCorners(hWnd);

        const int height = 32; // 初始高度，AppBarHelper 会用任务栏高度覆盖
        var display = DisplayArea.GetFromWindowId(windowId, DisplayAreaFallback.Primary);
        appWindow.MoveAndResize(new Windows.Graphics.RectInt32(
            display.OuterBounds.X, display.OuterBounds.Y, display.OuterBounds.Width, height));

        // 注册 AppBar（自动使用任务栏高度）
        _appBar = new AppBarHelper(this);

        LoadWidgets();
    }

    /// <summary>禁用窗口圆角 — AppBar 全屏宽度必须直边。</summary>
    private static void DisableWindowCorners(IntPtr hWnd)
    {
        const int DWMWA_WINDOW_CORNER_PREFERENCE = 33;
        int dontRound = 1; // DWMWCP_DONOTROUND
        _ = DwmSetWindowAttribute(hWnd, DWMWA_WINDOW_CORNER_PREFERENCE,
            ref dontRound, sizeof(int));
    }

    /// <summary>强制 Mica 背景常驻，避免失焦时消失。</summary>
    private static void EnableMicaPermanent(IntPtr hWnd)
    {
        // DWMWA_SYSTEMBACKDROP_TYPE = 38
        const int DWMWA_SYSTEMBACKDROP_TYPE = 38;
        // DWMSBT_MAINWINDOW = 3 (Mica)
        int backdropType = 3;
        _ = DwmSetWindowAttribute(hWnd, DWMWA_SYSTEMBACKDROP_TYPE,
            ref backdropType, sizeof(int));
    }

    [System.Runtime.InteropServices.DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

    [System.Runtime.InteropServices.DllImport("user32.dll", SetLastError = true)]
    private static extern int GetWindowLong(IntPtr hWnd, int nIndex);

    [System.Runtime.InteropServices.DllImport("user32.dll", SetLastError = true)]
    private static extern int SetWindowLong(IntPtr hWnd, int nIndex, int dwNewLong);

    private const int GWL_EXSTYLE = -20;
    private const int WS_EX_TOOLWINDOW = 0x00000080;

    /// <summary>通过工具窗口样式隐藏任务栏按钮。</summary>
    private static void HideFromTaskbar(IntPtr hWnd)
    {
        var exStyle = GetWindowLong(hWnd, GWL_EXSTYLE);
        _ = SetWindowLong(hWnd, GWL_EXSTYLE, exStyle | WS_EX_TOOLWINDOW);
    }

    /// <summary>窗口激活状态变化时，重新应用 Mica 确保不消失。</summary>
    private void OnActivated(object sender, WindowActivatedEventArgs args)
    {
        if (!_initialized) return;
        var hWnd = WindowNative.GetWindowHandle(this);
        EnableMicaPermanent(hWnd);
    }

    private void OnClosed(object sender, WindowEventArgs args)
    {
        _appBar?.Dispose();
        _appBar = null;
    }

    private void LoadWidgets()
    {
        WidgetHost.Children.Clear();
        var widgets = _widgetManager.BuildActiveWidgets();
        foreach (var (_, view) in widgets)
        {
            WidgetHost.Children.Add(view);
        }
        _widgetManager.Start();
    }

    private void SettingsButton_Click(object sender, RoutedEventArgs e)
    {
        App.ShowSettings();
    }

    /// <summary>设置变更后由外部调用以重建栏内容。</summary>
    public void RebuildBar()
    {
        LoadWidgets();
    }
}
