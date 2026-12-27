using System.IO;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace FocusGuard.Models;

public sealed class BlockRule
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N")[..8];
    public string Name { get; set; } = string.Empty;
    public string Keywords { get; set; } = string.Empty;
    public string ProcessNames { get; set; } = string.Empty;
    public bool Enabled { get; set; } = true;

    [JsonIgnore]
    public string Summary
    {
        get
        {
            var parts = new List<string>();
            if (!string.IsNullOrWhiteSpace(Keywords))
                parts.Add($"标题含：{Keywords.Trim()}");
            if (!string.IsNullOrWhiteSpace(ProcessNames))
                parts.Add($"进程：{ProcessNames.Trim()}");
            return parts.Count > 0 ? string.Join("  ·  ", parts) : "未配置匹配条件";
        }
    }

    public bool Matches(string windowTitle, string processName)
    {
        if (!Enabled) return false;

        if (!string.IsNullOrWhiteSpace(Keywords))
        {
            foreach (var raw in Keywords.Split([',', '，', ';', '；'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                if (raw.Length > 0 && windowTitle.Contains(raw, StringComparison.OrdinalIgnoreCase))
                    return true;
            }
        }

        if (!string.IsNullOrWhiteSpace(ProcessNames) && !string.IsNullOrWhiteSpace(processName))
        {
            var normalizedProc = processName.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)
                ? processName[..^4]
                : processName;

            foreach (var raw in ProcessNames.Split([',', '，', ';', '；'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                var normalizedRule = raw.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)
                    ? raw[..^4]
                    : raw;

                if (normalizedRule.Length > 0 &&
                    string.Equals(normalizedProc, normalizedRule, StringComparison.OrdinalIgnoreCase))
                    return true;
            }
        }

        return false;
    }

    public BlockRule Clone() => new()
    {
        Id = Id,
        Name = Name,
        Keywords = Keywords,
        ProcessNames = ProcessNames,
        Enabled = Enabled
    };
}

public sealed class AppConfig
{
    public int FocusMinutes { get; set; } = 45;
    public int GraceSeconds { get; set; } = 2;
    public int CountdownSeconds { get; set; } = 10;
    public int TempAllowMinutes { get; set; } = 3;
    public bool SoundEnabled { get; set; } = true;
    public string CustomSoundPath { get; set; } = string.Empty;
    public bool MinimizeToTrayOnClose { get; set; } = true;
    public bool AlwaysOnTop { get; set; } = true;
    public List<BlockRule> Rules { get; set; } = CreateDefaultRules();

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    public static List<BlockRule> CreateDefaultRules() =>
    [
        new BlockRule
        {
            Id = "douyin",
            Name = "抖音",
            Keywords = "抖音, douyin",
            ProcessNames = "douyin",
            Enabled = true
        },
        new BlockRule
        {
            Id = "bilibili",
            Name = "B站",
            Keywords = "哔哩哔哩, bilibili, B站",
            ProcessNames = "bilibili",
            Enabled = true
        },
        new BlockRule
        {
            Id = "youtube",
            Name = "YouTube",
            Keywords = "youtube",
            ProcessNames = string.Empty,
            Enabled = true
        }
    ];

    public static string GetConfigDirectory()
    {
        var roaming = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        var dir = Path.Combine(roaming, "FocusGuard");
        Directory.CreateDirectory(dir);
        return dir;
    }

    public static string GetConfigPath()
    {
        return Path.Combine(GetConfigDirectory(), "config.json");
    }

    public static AppConfig Load()
    {
        var path = GetConfigPath();

        // One-time migration from legacy exe-adjacent config.json if present
        if (!File.Exists(path))
        {
            var legacyPath = Path.Combine(AppContext.BaseDirectory, "config.json");
            if (File.Exists(legacyPath))
            {
                try
                {
                    File.Copy(legacyPath, path, overwrite: false);
                }
                catch { }
            }
        }

        if (!File.Exists(path))
        {
            var def = new AppConfig();
            def.Save();
            return def;
        }

        try
        {
            var json = File.ReadAllText(path);
            var cfg = JsonSerializer.Deserialize<AppConfig>(json, JsonOptions);
            if (cfg is null)
            {
                return new AppConfig();
            }

            cfg.Normalize();
            return cfg;
        }
        catch
        {
            return new AppConfig();
        }
    }

    public void Normalize()
    {
        FocusMinutes = Math.Clamp(FocusMinutes, 1, 480);
        GraceSeconds = Math.Clamp(GraceSeconds, 0, 60);
        CountdownSeconds = Math.Clamp(CountdownSeconds, 3, 120);
        TempAllowMinutes = Math.Clamp(TempAllowMinutes, 1, 30);
        Rules ??= CreateDefaultRules();
    }

    public void Save()
    {
        Normalize();
        var path = GetConfigPath();
        var dir = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(dir))
            Directory.CreateDirectory(dir);

        // Atomic write to prevent corruption on unexpected shutdown
        var json = JsonSerializer.Serialize(this, JsonOptions);
        var tmpPath = path + ".tmp";
        File.WriteAllText(tmpPath, json);
        File.Move(tmpPath, path, overwrite: true);
    }
}
