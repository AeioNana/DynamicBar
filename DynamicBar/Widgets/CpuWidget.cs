using System;
using System.Diagnostics;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;

namespace DynamicBar.Widgets;

public class CpuWidget : IWidget
{
    private TextBlock? _text;
    private readonly PerformanceCounter? _cpuCounter;
    private float _lastValue;
    private DateTime _lastSample = DateTime.MinValue;

    public string Id => "cpu";
    public string DisplayName => "CPU 占用";
    public int RefreshIntervalSeconds => 2;

    public CpuWidget()
    {
        try
        {
            _cpuCounter = new PerformanceCounter("Processor", "% Processor Time", "_Total");
            _lastValue = _cpuCounter.NextValue(); // 丢弃首次调用（总是返回 0）
            _lastSample = DateTime.Now;
        }
        catch
        {
            _cpuCounter = null;
        }
    }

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
        if (_cpuCounter is null)
        {
            _text.Text = "CPU: N/A";
            return;
        }
        var now = DateTime.Now;
        var v = _cpuCounter.NextValue();
        // 两次采样间隔需 > 0.5s 才能得到有效值，否则沿用上次结果
        var elapsed = (now - _lastSample).TotalSeconds;
        float usage = elapsed > 0.5 ? v : _lastValue;
        _lastValue = v;
        _lastSample = now;
        _text.Text = $"CPU: {usage:F0}%";
    }
}
