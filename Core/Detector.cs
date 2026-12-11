using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Antirat.Models;
using Antirat.Services;

namespace Antirat.Core;

public class Detector(Rule[] rules)
{
    readonly (string Text, byte[] Plain, byte[] Wide)[] words = rules
        .SelectMany(x => x.Strong.Concat(x.Weak))
        .Distinct()
        .Select(x => (x, Encoding.UTF8.GetBytes(x), Encoding.Unicode.GetBytes(x)))
        .ToArray();

    public string? Memory(IEnumerable<byte[]> regions, bool full)
    {
        var hits = new HashSet<string>();
        foreach (var data in regions)
        {
            Collect(data, hits);
            if (Verdict(hits, full) is { } family) return family;
            if (Inspect(data) is { } name) return name;
        }
        return null;
    }

    static string? Inspect(byte[] data) => Dotnet.Blobs(data)
        .Select(x => Xworm.Matches(x) ? "XWorm" : Asyncrat.Family(x))
        .FirstOrDefault(x => x != null);

    string? Packed(byte[] data) => Decode.All(data)
        .Select(x =>
        {
            var hits = new HashSet<string>();
            Collect(x, hits);
            return Verdict(hits, true) ?? Inspect(x);
        })
        .FirstOrDefault(x => x != null);

    public Threat? Check(string path, bool any = false)
    {
        try
        {
            if (!any && !path.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) && !path.EndsWith(".scr", StringComparison.OrdinalIgnoreCase)) return null;
            if (path.Equals(Environment.ProcessPath, StringComparison.OrdinalIgnoreCase)) return null;
            using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            if (stream.Length < 1024 || stream.Length > 900_000_000 || stream.ReadByte() != 'M' || stream.ReadByte() != 'Z') return null;
            stream.Position = 0;
            var data = new byte[Math.Min(stream.Length, 4_000_000) + 256];
            var hits = new HashSet<string>();
            int keep = 0, size;
            while ((size = stream.Read(data, keep, data.Length - keep)) > 0)
            {
                size += keep;
                Collect(data.AsSpan(0, size), hits);
                keep = Math.Min(256, size);
                data.AsSpan(size - keep, keep).CopyTo(data);
            }
            var family = Verdict(hits, true);
            if (family == null)
            {
                var all = new byte[Math.Min(stream.Length, 50_000_000)];
                stream.Position = 0;
                stream.ReadExactly(all);
                family = Inspect(all) ?? Packed(all);
            }
            return family == null || Native.Trusted(path) ? null : new Threat(path, family);
        }
        catch
        {
            return null;
        }
    }

    void Collect(ReadOnlySpan<byte> data, HashSet<string> hits)
    {
        foreach (var word in words)
            if (!hits.Contains(word.Text) && (data.IndexOf(word.Plain) >= 0 || data.IndexOf(word.Wide) >= 0))
                hits.Add(word.Text);
    }

    string? Verdict(HashSet<string> hits, bool full) =>
        rules.FirstOrDefault(x => x.Strong.Any(hits.Contains) || (full && x.Need > 0 && x.Weak.Count(hits.Contains) >= x.Need))?.Family;
}
