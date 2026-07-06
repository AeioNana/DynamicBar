using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;

namespace DynamicBar.Widgets;

public class ClockWidget : IWidget
{
    private TextBlock? _text;

    public string Id => "clock";
    public string DisplayName => "时钟";
    public int RefreshIntervalSeconds => 1;

    public UIElement CreateView()
    {
        _text = new TextBlock
        {
            VerticalAlignment = VerticalAlignment.Center,
            FontSize = 13,
            Foreground = new SolidColorBrush(Microsoft.UI.Colors.White),
            Margin = new Thickness(8, 0, 8, 0)
        };
        return _text; // 首帧刷新统一由 WidgetManager 驱动
    }

    public void Refresh()
    {
        if (_text is null) return;
        var now = System.DateTime.Now;
        _text.Text = now.ToString("HH:mm:ss  yyyy/MM/dd");
    }
}
