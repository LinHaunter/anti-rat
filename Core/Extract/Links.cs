using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace Antirat.Core;

public static class Links
{
    static readonly (string Name, string Pattern)[] patterns =
    {
        ("Discord webhook", @"https://(?:ptb\.|canary\.)?discord(?:app)?\.com/api/webhooks/\d+/[\w-]+"),
        ("Telegram token", @"\b\d{8,10}:[A-Za-z0-9_-]{35}\b"),
        ("Host", @"\b[\w-]+(?:\.[\w-]+)*\.(?:duckdns\.org|ddns\.net|hopto\.org|zapto\.org|ngrok\.io|ply\.gg|portmap\.(?:io|host))(?::\d{2,5})?"),
        ("IP", @"\b(?:(?:25[0-5]|2[0-4]\d|1?\d?\d)\.){3}(?:25[0-5]|2[0-4]\d|1?\d?\d):\d{2,5}\b"),
        ("URL", @"https?://(?![^/\s]*(?:microsoft|w3\.org|digicert|verisign|sectigo|globalsign|usertrust|comodo))[\w.-]+\.[a-z]{2,}[\w./?=&%-]*")
    };

    static string? Plain(string text)
    {
        var data = new byte[1600];
        return Convert.TryFromBase64String(text, data, out var size) && data.Take(size).All(x => x is >= 32 and < 127)
            ? Encoding.ASCII.GetString(data, 0, size)
            : null;
    }

    public static IEnumerable<string> Find(IEnumerable<byte[]> files)
    {
        var texts = files.SelectMany(x => new[] { Encoding.Latin1.GetString(x), Encoding.Unicode.GetString(x) }).ToList();
        texts.AddRange(texts.SelectMany(x => Regex.Matches(x, "[A-Za-z0-9+/]{16,2000}={0,2}")).Take(2000).Select(x => Plain(x.Value)).OfType<string>().ToList());
        return patterns
            .SelectMany(x => texts.SelectMany(y => Regex.Matches(y, x.Pattern).Select(z => $"Found {x.Name}: {z.Value}")))
            .Distinct()
            .Take(40);
    }
}
