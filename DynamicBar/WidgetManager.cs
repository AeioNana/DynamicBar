using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Microsoft.UI.Dispatching;

namespace DynamicBar;

/// <summary>
/// 统一驱动所有启用组件的刷新调度。
/// 使用单一 PeriodicTimer 每秒 tick，按各组件声明的 RefreshIntervalSeconds 累计触发。
/// </summary>
public class WidgetManager
{
    private readonly IEnumerable<IWidget> _allWidgets;
    private readonly ConfigService _config;
    private DispatcherQueue? _dispatcher;
    private readonly Dictionary<string, (IWidget widget, int counter)> _active = new();
    private PeriodicTimer? _timer;
    private CancellationTokenSource? _cts;
    private System.Threading.Tasks.Task? _loopTask;

    public WidgetManager(IEnumerable<IWidget> allWidgets, ConfigService config)
    {
        _allWidgets = allWidgets;
        _config = config;
    }

    /// <summary>确保 DispatcherQueue 已就绪（必须在 UI 线程上调用）。</summary>
    private void EnsureDispatcher()
    {
        _dispatcher ??= DispatcherQueue.GetForCurrentThread();
    }

    /// <summary>根据配置重建活动组件集合，并立即返回需渲染的组件视图（按配置顺序）。</summary>
    public IReadOnlyList<(IWidget widget, Microsoft.UI.Xaml.UIElement view)> BuildActiveWidgets()
    {
        EnsureDispatcher();
        _active.Clear();
        var order = _config.Config.WidgetOrder;
        var enabled = _config.Config.EnabledWidgets;

        // 保证配置里出现的组件有序，未配置过的默认启用
        var ordered = _allWidgets
            .OrderBy(w => order.IndexOf(w.Id) < 0 ? int.MaxValue : order.IndexOf(w.Id))
            .ThenBy(w => w.DisplayName)
            .ToList();

        var result = new List<(IWidget, Microsoft.UI.Xaml.UIElement)>();
        foreach (var w in ordered)
        {
            var isEnabled = enabled.TryGetValue(w.Id, out var e) ? e : true; // 默认启用
            if (!isEnabled) continue;
            _active[w.Id] = (w, 0);
            result.Add((w, w.CreateView()));
            // 初始立即刷新一次
            _dispatcher?.TryEnqueue(() => w.Refresh());
        }
        return result;
    }

    public void Start()
    {
        _cts = new CancellationTokenSource();
        _timer = new PeriodicTimer(TimeSpan.FromSeconds(1));
        _loopTask = RunLoop(_cts.Token);
    }

    public void Stop()
    {
        _cts?.Cancel();
        _timer?.Dispose();
    }

    private async System.Threading.Tasks.Task RunLoop(CancellationToken token)
    {
        try
        {
            while (await _timer!.WaitForNextTickAsync(token))
            {
                foreach (var kvp in _active)
                {
                    var (widget, counter) = kvp.Value;
                    counter++;
                    if (counter >= widget.RefreshIntervalSeconds)
                    {
                        counter = 0;
                        var w = widget;
                        _dispatcher?.TryEnqueue(() => w.Refresh());
                    }
                    _active[kvp.Key] = (widget, counter);
                }
            }
        }
        catch (OperationCanceledException) { }
    }

    /// <summary>配置变更后重建活动组件（设置面板调用）。</summary>
    public IReadOnlyList<(IWidget widget, Microsoft.UI.Xaml.UIElement view)> Rebuild()
    {
        Stop();
        // 等待旧 RunLoop 真正退出（已取消并走完 finally），避免读到半截重建中的 _active
        try { _loopTask?.Wait(200); } catch { }
        var views = BuildActiveWidgets();
        Start();
        return views;
    }
}
