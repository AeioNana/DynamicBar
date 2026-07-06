using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;
using System;
using System.Threading;
using WinUIEx;

namespace DynamicBar;

public partial class App : Application
{
    public static IServiceProvider Services { get; private set; } = null!;
    private MainWindow? _mainWindow;
    private TrayIcon? _trayIcon;
    private Mutex? _singleInstanceMutex;

    public App()
    {
        InitializeComponent();
        ConfigureServices();
    }

    private void ConfigureServices()
    {
        var services = new ServiceCollection();
        services.AddSingleton<ConfigService>();
        services.AddSingleton<WidgetManager>();
        // 注册所有内置 Widget（架构上可插拔的内容组件）
        services.AddSingleton<IWidget, Widgets.ClockWidget>();
        services.AddSingleton<IWidget, Widgets.CpuWidget>();
        Services = services.BuildServiceProvider();
    }

    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        // 单实例
        _singleInstanceMutex = new Mutex(true, "DynamicBar_SingleInstance", out bool createdNew);
        if (!createdNew)
        {
            _singleInstanceMutex.Dispose();
            Environment.Exit(0);
            return;
        }

        _mainWindow = new MainWindow();
        _mainWindow.Activate();

        SetupTrayIcon();
    }

    private static IconInfo LoadTrayIcon()
    {
        try
        {
            var path = System.IO.Path.Combine(AppContext.BaseDirectory, "Assets", "app.ico");
            if (System.IO.File.Exists(path))
                return IconInfo.FromFile(path);
        }
        catch { }
        // 回退：使用系统自带图标（资源方式）
        return IconInfo.FromFile(System.IO.Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.System), "shell32.dll"));
    }

    private void SetupTrayIcon()
    {
        _trayIcon = new TrayIcon
        {
            Id = "DynamicBarTray",
            Icon = LoadTrayIcon(),
            ToolTip = "DynamicBar"
        };

        var menu = new ContextMenu();
        menu.Items.Add(new MenuItem() { Header = "设置", Command = new RelayCommand(_ => ShowSettings()) });
        menu.Items.Add(new MenuItem() { Header = "退出", Command = new RelayCommand(_ => ExitApp()) });
        _trayIcon.ContextMenu = menu;
        _trayIcon.LeftClick += (s, e) => ShowSettings();
        _trayIcon.Show();
    }

    public static void ShowSettings()
    {
        var settings = new SettingsWindow();
        settings.Activate();
    }

    private void ExitApp()
    {
        _trayIcon?.Dispose();
        _singleInstanceMutex?.ReleaseMutex();
        _singleInstanceMutex?.Dispose();
        Environment.Exit(0);
    }
}
