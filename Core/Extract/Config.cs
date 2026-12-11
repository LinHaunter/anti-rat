using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;
using System.Reflection.PortableExecutable;
using System.Text.RegularExpressions;
using Antirat.Services;

namespace Antirat.Core;

public static class Config
{
    static readonly Dictionary<string, string> labels = new(StringComparer.OrdinalIgnoreCase)
    {
        ["host"] = "Host", ["hosts"] = "Host", ["port"] = "Port", ["ports"] = "Port", ["key"] = "Key", ["spl"] = "Splitter",
        ["mtx"] = "Mutex", ["mutex"] = "Mutex", ["group"] = "Group", ["groub"] = "Group", ["version"] = "Version",
        ["pastebin"] = "Pastebin", ["install"] = "Install", ["installfolder"] = "Install folder", ["installdir"] = "Install folder",
        ["installfile"] = "Install file", ["installstr"] = "Install file", ["usbnm"] = "USB name", ["loggerpath"] = "Logger path"
    };

    public static string[] Read(string path)
    {
        var files = Regions(path).ToList();
        files.AddRange(files.SelectMany(Decode.All).ToList());
        var values = Find(files);
        if (values.Length == 0)
            values = Find(Process.GetProcesses()
                .Where(x => string.Equals(Native.Location(x), path, StringComparison.OrdinalIgnoreCase))
                .SelectMany(Native.Regions));
        var names = Names(files);
        return values
            .Select(x => (Label: Label(names.GetValueOrDefault(x.Source) ?? x.Source, x.Value), x.Value))
            .OrderBy(x => x.Label switch { "Host" => 0, "Port" => 1, "Key" => 2, _ => 3 })
            .Select(x => $"{x.Label}: {x.Value}")
            .Concat(Links.Find(files))
            .ToArray();
    }

    static string Label(string name, string value)
    {
        if (labels.TryGetValue(name, out var label)) return label;
        if (int.TryParse(value.Split(',')[0], out var port)) return port is > 0 and < 65536 ? "Port" : "Value";
        if (value.StartsWith("http", StringComparison.OrdinalIgnoreCase)) return "URL";
        if (value.StartsWith('<')) return "Key or splitter";
        if (value.StartsWith('%')) return "Install folder";
        if (value.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) return "Install file";
        return Regex.IsMatch(value, @"^[\w\-]+(\.[\w\-]+)+(,[\w\-.]+)*$") && value.Any(char.IsLetter) || Regex.IsMatch(value, @"^(\d{1,3}\.){3}\d{1,3}") ? "Host" : "Value";
    }

    static Dictionary<string, string> Names(IEnumerable<byte[]> files)
    {
        var names = new Dictionary<string, string>();
        foreach (var data in files)
        try
        {
            using var file = new PEReader(new MemoryStream(data));
            var reader = file.GetMetadataReader();
            foreach (var handle in reader.MethodDefinitions)
            {
                var address = reader.GetMethodDefinition(handle).RelativeVirtualAddress;
                if (address == 0) continue;
                var code = file.GetMethodBody(address).GetILBytes()!;
                for (var i = 0; i + 10 <= code.Length; i++)
                {
                    if (code[i] != 0x72 || code[i + 4] != 0x70 || code[i + 5] != 0x80 || code[i + 9] != 0x04) continue;
                    var text = reader.GetUserString(MetadataTokens.UserStringHandle(BitConverter.ToInt32(code, i + 1) & 0xFFFFFF));
                    var field = MetadataTokens.FieldDefinitionHandle(BitConverter.ToInt32(code, i + 6) & 0xFFFFFF);
                    names[text] = reader.GetString(reader.GetFieldDefinition(field).Name);
                }
            }
        }
        catch { }
        return names;
    }

    static IEnumerable<byte[]> Regions(string path)
    {
        if (!File.Exists(path)) yield break;
        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        var data = new byte[Math.Min(stream.Length, 50_000_000)];
        stream.ReadExactly(data);
        yield return data;
    }

    static (string Source, string Value)[] Find(IEnumerable<byte[]> regions)
    {
        foreach (var texts in regions.SelectMany(Dotnet.Blobs))
        {
            var values = Xworm.Settings(texts);
            if (values.Length == 0) values = Asyncrat.Open(texts).Values;
            if (values.Length > 0) return values;
        }
        return Array.Empty<(string, string)>();
    }
}
