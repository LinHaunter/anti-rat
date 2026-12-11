using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace Antirat.Core;

public static class Decode
{
    public static IEnumerable<byte[]> All(byte[] data) => Layer(data).SelectMany(x => Layer(x).Prepend(x)).Take(20);

    static IEnumerable<byte[]> Layer(byte[] data) => Dotnet.Unpack(data).Concat(Hidden(data));

    static IEnumerable<byte[]> Hidden(byte[] data)
    {
        if (data.AsSpan().IndexOf("nur eb tonnac margorp sihT"u8) >= 0) yield return data.Reverse().ToArray();

        if (Has(data, "QqVT") || Has(data, "4D5A9000"))
        {
            var text = Encoding.Latin1.GetString(data).Replace("\0", "");
            foreach (var match in Regex.Matches(text, "={0,2}[A-Za-z0-9+/]{800,}QqVT").Take(3))
            {
                var plain = new string(match.Value.Reverse().ToArray());
                if (Dotnet.Base64(plain) is { } bytes) yield return bytes;
            }
            foreach (var match in Regex.Matches(text, "4D5A9000[0-9A-F]{800,}").Take(3))
                yield return Convert.FromHexString(match.Value[..(match.Length / 2 * 2)]);
        }

        for (int i = 78, count = 0; i < data.Length - 4 && count < 3; i++)
        {
            var key = (byte)(data[i] ^ 'T');
            if (key == 0 || (data[i + 1] ^ key) != 'h' || (data[i + 2] ^ key) != 'i' || (data[i + 3] ^ key) != 's') continue;
            if ((data[i - 78] ^ key) != 'M' || (data[i - 77] ^ key) != 'Z') continue;
            count++;
            yield return data.Skip(i - 78).Select(x => (byte)(x ^ key)).ToArray();
        }
    }

    static bool Has(byte[] data, string text) =>
        data.AsSpan().IndexOf(Encoding.UTF8.GetBytes(text)) >= 0 || data.AsSpan().IndexOf(Encoding.Unicode.GetBytes(text)) >= 0;
}
