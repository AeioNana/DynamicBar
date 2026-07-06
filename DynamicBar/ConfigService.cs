using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Threading;

namespace DynamicBar;

/// <summary>
/// 配置持久化（JSON）。保存哪些组件启用、顺序、以及各组件参数。
/// </summary>
public class ConfigService
{
    private static readonly string ConfigPath =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "DynamicBar", "config.json");

    private readonly SemaphoreSlim _lock = new(1, 1);

    public AppConfig Config { get; private set; } = new();

    public ConfigService()
    {
        Load();
    }

    public void Load()
    {
        try
        {
            if (File.Exists(ConfigPath))
            {
                var json = File.ReadAllText(ConfigPath);
                var cfg = JsonSerializer.Deserialize<AppConfig>(json);
                if (cfg is not null) Config = cfg;
            }
        }
        catch
        {
            Config = new AppConfig();
        }
    }

    public async void Save()
    {
        await _lock.WaitAsync();
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(ConfigPath)!);
            var json = JsonSerializer.Serialize(Config, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(ConfigPath, json);
        }
        finally
        {
            _lock.Release();
        }
    }
}

public class AppConfig
{
    /// <summary>启用的组件及其顺序。Key=Widget.Id，Value=是否启用。</summary>
    public Dictionary<string, bool> EnabledWidgets { get; set; } = new();

    /// <summary>组件展示顺序（Widget.Id 列表）。</summary>
    public List<string> WidgetOrder { get; set; } = new();
}
