using System;
using System.Diagnostics;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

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
            _lastValue = _cpuCounter.NextValue();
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
            Style = Application.Current.Resources["WidgetTextStyle"] as Style,
        };
        return _text;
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
        var elapsed = (now - _lastSample).TotalSeconds;
        float usage = elapsed > 0.5 ? v : _lastValue;
        _lastValue = v;
        _lastSample = now;
        _text.Text = $"CPU: {usage:F0}%";
    }
}
