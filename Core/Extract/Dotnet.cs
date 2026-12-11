using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;

namespace Antirat.Core;

public static class Dotnet
{
    public static IEnumerable<HashSet<string>> Blobs(byte[] data)
    {
        for (int start = 0, count = 0; count < 20; count++, start += 4)
        {
            var next = data.AsSpan(start).IndexOf("BSJB"u8);
            if (next < 0) yield break;
            start += next;
            var texts = new HashSet<string>();
            try
            {
                var image = ImmutableArray.Create(data, start, Math.Min(data.Length - start, 4_000_000));
                using var provider = MetadataReaderProvider.FromMetadataImage(image);
                Read(provider.GetMetadataReader(), texts);
            }
            catch { }
            if (texts.Count > 0) yield return texts;
        }
    }

    public static IEnumerable<byte[]> Unpack(byte[] data)
    {
        for (int start = 0, count = 0; count < 10; count++, start++)
        {
            var next = data.AsSpan(start).IndexOf(new byte[] { 0x1F, 0x8B, 0x08 });
            if (next < 0) break;
            start += next;
            if (Inflate(data, start) is { } plain) yield return plain;
        }
        if (data.AsSpan().IndexOf("TVqQ"u8) < 0 && data.AsSpan().IndexOf(Encoding.Unicode.GetBytes("TVqQ")) < 0) yield break;
        var text = Encoding.Latin1.GetString(data).Replace("\0", "");
        foreach (var match in Regex.Matches(text, "TVqQ[A-Za-z0-9+/]{800,}={0,2}").Take(5))
            if (Base64(match.Value) is { } plain) yield return plain;
    }

    public static byte[]? Base64(string text)
    {
        var data = new byte[text.Length];
        return Convert.TryFromBase64String(text[..(text.Length / 4 * 4)], data, out var size) ? data[..size] : null;
    }

    static byte[]? Inflate(byte[] data, int start)
    {
        try
        {
            using var zip = new GZipStream(new MemoryStream(data, start, data.Length - start), CompressionMode.Decompress);
            using var plain = new MemoryStream();
            var buffer = new byte[81920];
            int size;
            while (plain.Length < 20_000_000 && (size = zip.Read(buffer, 0, buffer.Length)) > 0) plain.Write(buffer, 0, size);
            return plain.Length > 0 ? plain.ToArray() : null;
        }
        catch
        {
            return null;
        }
    }

    static void Read(MetadataReader reader, HashSet<string> texts)
    {
        for (var next = reader.GetNextHandle(MetadataTokens.UserStringHandle(0)); !next.IsNil && texts.Count < 3000; next = reader.GetNextHandle(next))
            texts.Add(reader.GetUserString(next));
    }
}
