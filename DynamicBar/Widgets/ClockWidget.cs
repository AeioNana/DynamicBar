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
            Style = Application.Current.Resources["WidgetTextStyle"] as Style,
        };
        return _text;
    }

    public void Refresh()
    {
        if (_text is null) return;
        var now = System.DateTime.Now;
        _text.Text = now.ToString("HH:mm:ss  yyyy/MM/dd");
    }
}
