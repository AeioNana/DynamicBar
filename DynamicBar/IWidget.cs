using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace DynamicBar;

/// <summary>
/// 内容组件的统一契约。所有可插拔的内容组件（时钟、CPU、天气……）都实现此接口。
/// 框架通过 WidgetManager 统一实例化、调度刷新、渲染到顶部栏。
/// </summary>
public interface IWidget
{
    /// <summary>组件唯一标识（用于配置持久化）。</summary>
    string Id { get; }

    /// <summary>显示名称（设置面板中展示）。</summary>
    string DisplayName { get; }

    /// <summary>刷新间隔（秒）。框架统一调度据此驱动 RefreshAsync。</summary>
    int RefreshIntervalSeconds { get; }

    /// <summary>构建并返回该组件在顶部栏中显示的 UI 元素。</summary>
    UIElement CreateView();

    /// <summary>执行一次数据刷新并更新 UI。由框架统一调度调用。</summary>
    void Refresh();
}
