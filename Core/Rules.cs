using System;
using System.IO;
using System.Text.Json;

namespace Antirat.Core;

public record Rule(string Family, string[] Strong, string[] Weak, int Need);

public static class Rules
{
    public static Rule[] Load() => JsonSerializer.Deserialize<Rule[]>(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Rules", "rules.json")))!;
}
