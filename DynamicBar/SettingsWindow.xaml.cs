using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using System.Collections.Generic;
using System.Linq;

namespace DynamicBar;

public sealed partial class SettingsWindow : Window
{
    private readonly WidgetManager _widgetManager;
    private readonly ConfigService _config;
    // 暂存：组件 Id -> 是否启用
    private readonly Dictionary<string, bool> _draft = new();

    public SettingsWindow()
    {
        this.InitializeComponent();
        _widgetManager = App.Services.GetRequiredService<WidgetManager>();
        _config = App.Services.GetRequiredService<ConfigService>();
        BuildList();
    }

    private void BuildList()
    {
        WidgetList.Children.Clear();
        var all = App.Services.GetServices<IWidget>();

        foreach (var w in all.OrderBy(x => x.DisplayName))
        {
            var enabled = _config.Config.EnabledWidgets.TryGetValue(w.Id, out var e) ? e : true;
            _draft[w.Id] = enabled;

            var toggle = new ToggleSwitch
            {
                Header = w.DisplayName,
                IsOn = enabled,
                Tag = w.Id,
                Margin = new Thickness(0, 4, 0, 4)
            };
            toggle.Toggled += (s, e) =>
            {
                if (s is ToggleSwitch ts && ts.Tag is string id)
                    _draft[id] = ts.IsOn;
            };
            WidgetList.Children.Add(toggle);
        }
    }

    private void SaveButton_Click(object sender, RoutedEventArgs e)
    {
        // 写回配置
        foreach (var kvp in _draft)
            _config.Config.EnabledWidgets[kvp.Key] = kvp.Value;

        // 维持顺序：按当前配置顺序，未出现过的追加在末尾
        var order = _config.Config.WidgetOrder;
        foreach (var id in _draft.Keys)
            if (!order.Contains(id)) order.Add(id);

        _config.Save();

        // 重建主栏（先停调度，重建活动组件，再启动）
        _widgetManager.Rebuild();
        MainWindowInstance?.RebuildBar();
        this.Close();
    }

    public static MainWindow? MainWindowInstance { get; set; }

    private void CancelButton_Click(object sender, RoutedEventArgs e)
    {
        this.Close();
    }
}
