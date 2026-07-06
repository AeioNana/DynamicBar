using Microsoft.UI;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using WinUIEx;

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

        MakeTopBar();
        LoadWidgets();

        this.Closed += OnClosed;
    }

    /// <summary>
    /// 将窗口设置为常驻桌面顶部：全宽、置顶、无边框、固定高度，
    /// 并注册为系统 AppBar，使任务栏/最大化窗口自动避让。
    /// </summary>
    private void MakeTopBar()
    {
        var hWnd = this.GetWindowHandle();
        var windowId = Win32Interop.GetWindowIdFromWindow(hWnd);
        var appWindow = AppWindow.GetFromWindowId(windowId);

        // 无边框
        if (appWindow.Presenter is OverlappedPresenter p)
        {
            p.SetBorderAndTitleBar(false, false);
            p.IsResizable = false;
            p.IsMaximizable = false;
        }

        const int height = 32;

        // 初始定位到屏幕顶边（AppBar 注册后会再次精确计算并避让任务栏）
        var display = DisplayArea.GetFromWindowId(windowId, DisplayAreaFallback.Primary);
        appWindow.MoveAndResize(new Windows.Graphics.RectInt32(
            display.WorkArea.X, display.WorkArea.Y, display.WorkArea.Width, height));
        this.SetWindowPosition(display.WorkArea.X, display.WorkArea.Y);

        // 注册为系统 AppBar：让任务栏/最大化窗口自动避让
        _appBar = new AppBarHelper(this, height);

        // 激活时保持在最前
        this.Activated += (_, _) => this.SetWindowPosition(
            DisplayArea.GetFromWindowId(windowId, DisplayAreaFallback.Primary).WorkArea.X,
            DisplayArea.GetFromWindowId(windowId, DisplayAreaFallback.Primary).WorkArea.Y);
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
