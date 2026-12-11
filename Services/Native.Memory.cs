using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace Antirat.Services;

public static partial class Native
{
    [StructLayout(LayoutKind.Sequential)]
    struct Region
    {
        public nint Base, Owner;
        public uint First;
        public ushort Partition;
        public nint Size;
        public uint State, Protect, Type;
    }

    [DllImport("kernel32.dll")]
    static extern nint VirtualQueryEx(nint process, nint address, out Region region, nint size);

    [DllImport("kernel32.dll")]
    static extern bool ReadProcessMemory(nint process, nint address, byte[] data, nint size, out nint read);

    public static IEnumerable<byte[]> Regions(Process process)
    {
        nint address = 0;
        while (VirtualQueryEx(process.Handle, address, out var region, Marshal.SizeOf<Region>()) != 0)
        {
            if (region.Size <= 0) yield break;
            if (region.State == 0x1000 && (region.Protect & 0x101) == 0 && region.Size <= 50_000_000)
            {
                var data = new byte[region.Size];
                if (ReadProcessMemory(process.Handle, region.Base, data, region.Size, out _)) yield return data;
            }
            address = region.Base + region.Size;
        }
    }
}
