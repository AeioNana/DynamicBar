using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;
using System;
using System.Threading;

namespace DynamicBar;

public partial class App : Application
{
    public static IServiceProvider Services { get; private set; } = null!;
    private MainWindow? _mainWindow;
    private Mutex? _singleInstanceMutex;

    public App()
    {
        InitializeComponent();
        ConfigureServices();

        // 默认跟随系统主题（浅色/深色），无需显式设置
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

        // TODO: 托盘图标功能暂未启用 —— 原实现依赖 TrayIcon/IconInfo 类型，
        // 该类型在当前依赖（WinAppSDK 1.7 + WinUIEx 2.9.1）中不存在。
        // 待确定托盘实现方式（WinAppSDK 官方 Microsoft.Windows.System.Tray
        // 或第三方库）后再恢复 SetupTrayIcon()。
        // SetupTrayIcon();
    }

    public static void ShowSettings()
    {
        var settings = new SettingsWindow();
        settings.Activate();
    }
}
