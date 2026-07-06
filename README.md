# DynamicBar

常驻 Windows 桌面顶部的信息栏（类似 macOS 菜单栏 / 任务栏增强），内容组件可在运行时通过设置面板勾选启用。

## 技术栈
- C# + WinUI 3 + Windows App SDK 1.5
- WinUIEx（托盘图标、窗口置顶定位）
- Microsoft.Extensions.DependencyInjection（组件注册）
- System.Text.Json（配置持久化）

## 架构
- `IWidget`：内容组件统一契约。新增一个组件 = 新增一个实现 `IWidget` 的类。
- `WidgetManager`：统一刷新调度。单一 1 秒 PeriodicTimer，按各组件 `RefreshIntervalSeconds` 累计触发，通过 DispatcherQueue 回 UI 线程刷新。
- `ConfigService`：JSON 配置（启用项、顺序），存于 `%LOCALAPPDATA%\DynamicBar\config.json`。
- `MainWindow`：顶部常驻全宽置顶无边框窗口，横向排列各组件视图，右侧 ⚙ 入口打开设置。
- `AppBarHelper`：将窗口注册为系统 AppBar（`SHAppBarMessage`），使任务栏与最大化窗口自动避让顶边；子类化窗口过程响应系统布局变更（`ABN_POSCHANGED`）。
- `SettingsWindow`：设置面板，运行时勾选启用/停用组件并保存，即时重建信息栏。
- 托盘图标（TrayIcon）：左键/右键"设置"打开面板，右键"退出"。

## 内置内容组件
- `ClockWidget`：日期时间，1 秒刷新
- `CpuWidget`：CPU 系统总占用率（PerformanceCounter `_Total`），2 秒刷新，整数百分比

## 如何新增一个内容组件
1. 在 `Widgets/` 下新建类实现 `IWidget`（提供 `Id`/`DisplayName`/`RefreshIntervalSeconds`/`CreateView`/`Refresh`）。
2. 在 `App.xaml.cs` 的 `ConfigureServices` 中 `services.AddSingleton<IWidget, YourWidget>();`。
3. 完成。设置面板会自动列出，配置驱动启用。

## 运行
使用 Visual Studio 2022 17.x 打开 `DynamicBar.sln`，以 x64 目标平台编译运行（需安装 Windows App SDK 运行时）。
