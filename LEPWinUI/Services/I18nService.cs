using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using LEPWinUI.Models;
using Tomlyn;
using Tomlyn.Model;

namespace LEPWinUI.Services;

public sealed class I18nService
{
    private readonly Dictionary<string, Dictionary<string, string>> _sections = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, Dictionary<string, string>> _fallbackSections = new(StringComparer.OrdinalIgnoreCase);

    public string ActiveCode { get; private set; } = "en-US";

    private static void ParseTomlInto(string filePath, Dictionary<string, Dictionary<string, string>> target)
    {
        if (!File.Exists(filePath))
        {
            return;
        }
        try
        {
            TomlTable doc = Toml.ToModel(File.ReadAllText(filePath, Encoding.UTF8));
            foreach (var kv in doc)
            {
                if (kv.Value is TomlTable sub)
                {
                    var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                    foreach (var entry in sub)
                    {
                        if (entry.Value is string s)
                        {
                            map[entry.Key] = s;
                        }
                    }
                    target[kv.Key] = map;
                }
            }
        }
        catch
        {
        }
    }

    public void Load(string appDir, string languageCode)
    {
        _sections.Clear();
        _fallbackSections.Clear();
        string resolved = ResolveCode(languageCode);
        ActiveCode = resolved;

        string localesDir = Path.Combine(appDir, "locales");
        ParseTomlInto(Path.Combine(localesDir, $"{resolved}.toml"), _sections);
        ParseTomlInto(Path.Combine(localesDir, "en-US.toml"), _fallbackSections);
    }

    public string Tr(string section, string key, string? fallback = null)
    {
        if (_sections.TryGetValue(section, out var map) && map.TryGetValue(key, out string? val))
        {
            return val;
        }
        if (_fallbackSections.TryGetValue(section, out var fbMap) && fbMap.TryGetValue(key, out string? fbVal))
        {
            return fbVal;
        }
        return fallback ?? key;
    }

    public string TrFormat(string section, string key, string placeholder, string value, string? fallback = null)
    {
        string template = Tr(section, key, fallback ?? placeholder);
        return template.Replace(placeholder, value, StringComparison.Ordinal);
    }

    public static List<LanguageOption> AvailableLanguages(string appDir)
    {
        var list = new List<LanguageOption>
        {
            new() { Code = "auto", DisplayName = "跟随系统 / Follow System" },
            new() { Code = "zh-CN", DisplayName = "简体中文" },
            new() { Code = "en-US", DisplayName = "English" },
            new() { Code = "ja-JP", DisplayName = "日本語" },
            new() { Code = "ru-RU", DisplayName = "Русский" },
        };

        string localesDir = Path.Combine(appDir, "locales");
        if (Directory.Exists(localesDir))
        {
            foreach (string file in Directory.GetFiles(localesDir, "*.toml"))
            {
                string code = Path.GetFileNameWithoutExtension(file);
                if (!list.Exists(x => x.Code.Equals(code, StringComparison.OrdinalIgnoreCase)))
                {
                    list.Add(new LanguageOption { Code = code, DisplayName = code });
                }
            }
        }
        return list;
    }

    private static string ResolveCode(string requested)
    {
        if (!string.IsNullOrWhiteSpace(requested) && !requested.Equals("auto", StringComparison.OrdinalIgnoreCase))
        {
            return requested;
        }
        string ui = CultureInfo.CurrentUICulture.Name;
        if (ui.StartsWith("zh", StringComparison.OrdinalIgnoreCase)) return "zh-CN";
        if (ui.StartsWith("ja", StringComparison.OrdinalIgnoreCase)) return "ja-JP";
        if (ui.StartsWith("ru", StringComparison.OrdinalIgnoreCase)) return "ru-RU";
        return "en-US";
    }
}
