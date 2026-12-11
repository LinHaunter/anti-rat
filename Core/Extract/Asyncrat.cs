using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace Antirat.Core;

public static class Asyncrat
{
    static readonly (string Family, byte[] Salt)[] salts =
    {
        ("AsyncRAT", Convert.FromHexString("BFEB1E56FBCD973BB219022430A57843003D5644D21E62B9D4F180E7E6C33941")),
        ("DcRat", Convert.FromHexString("4463526174427971777164616E6368756E")),
        ("VenomRAT", Convert.FromHexString("56656E6F6D524154427956656E6F6D"))
    };

    public static string? Family(HashSet<string> texts) => Open(texts).Family;

    public static (string? Family, (string Source, string Value)[] Values) Open(HashSet<string> texts)
    {
        var data = texts.Select(Decode).OfType<byte[]>().ToArray();
        var secrets = data.Where(x => x.Length >= 64 && x.Length % 16 == 0).Take(20).ToArray();
        if (secrets.Length > 0)
            foreach (var master in data.Where(x => x.Length == 32 && x.All(y => y is > 32 and < 127)).Take(5))
            foreach (var salt in salts.Concat(texts.Where(x => x.Length is >= 8 and <= 40 && !x.Contains(' ')).Take(40).Select(x => ("AsyncRAT", Encoding.UTF8.GetBytes(x)))))
            {
                var keys = Rfc2898DeriveBytes.Pbkdf2(master, salt.Item2, 50000, HashAlgorithmName.SHA1, 96);
                var valid = secrets.Where(x => HMACSHA256.HashData(keys[32..], x[32..]).SequenceEqual(x[..32])).ToArray();
                if (valid.Length == 0) continue;
                using var aes = Aes.Create();
                aes.Key = keys[..32];
                return (salt.Item1, valid.Select(x => (Convert.ToBase64String(x), Encoding.UTF8.GetString(aes.DecryptCbc(x[48..], x[32..48])))).Append(("Key", Encoding.UTF8.GetString(master))).ToArray());
            }
        return (null, Array.Empty<(string, string)>());
    }

    static byte[]? Decode(string text)
    {
        var data = new byte[512];
        return Convert.TryFromBase64String(text, data, out var size) && size > 0 ? data[..size] : null;
    }
}
