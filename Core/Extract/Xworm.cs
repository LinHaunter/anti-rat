using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace Antirat.Core;

public static class Xworm
{
    public static bool Matches(HashSet<string> texts) => Settings(texts).Length > 0;

    public static (string Source, string Value)[] Settings(HashSet<string> texts)
    {
        var secrets = texts.Select(Decode).OfType<byte[]>().Take(60).ToArray();
        if (secrets.Length >= 3)
            foreach (var mutex in texts.Where(x => x.Length is >= 8 and <= 40))
            {
                var values = Open(mutex, secrets);
                if (values.Length >= 3) return values.Append(("Mutex", mutex)).ToArray();
            }
        return Array.Empty<(string, string)>();
    }

    static byte[]? Decode(string text)
    {
        var data = new byte[256];
        return text.Length >= 24 && Convert.TryFromBase64String(text, data, out var size) && size > 0 && size % 16 == 0 ? data[..size] : null;
    }

    static (string, string)[] Open(string mutex, byte[][] secrets)
    {
        var hash = MD5.HashData(Encoding.UTF8.GetBytes(mutex));
        var key = new byte[32];
        hash.CopyTo(key, 0);
        hash.CopyTo(key, 15);
        using var aes = Aes.Create();
        aes.Key = key;
        return secrets
            .Select(x => (Cipher: x, Plain: aes.DecryptEcb(x, PaddingMode.None)))
            .Where(x => Readable(x.Plain))
            .Select(x => (Convert.ToBase64String(x.Cipher), Encoding.UTF8.GetString(x.Plain, 0, x.Plain.Length - x.Plain[^1])))
            .ToArray();
    }

    static bool Readable(byte[] data)
    {
        int pad = data[^1];
        return pad is >= 1 and <= 16 && pad < data.Length
            && data[^pad..].All(x => x == pad)
            && data[..^pad].All(x => x is >= 32 and < 127 or 9 or 10 or 13);
    }
}
