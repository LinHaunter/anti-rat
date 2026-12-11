using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace Antirat.Services;

public static partial class Native
{
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct Source
    {
        public int Size;
        public string Path;
        public nint File, Subject;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct Request
    {
        public int Size;
        public nint Policy, Sip;
        public int Ui, Revocation, Choice;
        public nint File;
        public int Action;
        public nint State, Url;
        public int Flags, Context;
        public nint Settings;
    }

    [DllImport("wintrust.dll")]
    static extern int WinVerifyTrust(nint window, ref Guid action, ref Request data);

    public static bool Trusted(string path)
    {
        var source = new Source { Size = Marshal.SizeOf<Source>(), Path = path };
        var memory = Marshal.AllocHGlobal(source.Size);
        try
        {
            Marshal.StructureToPtr(source, memory, false);
            var data = new Request { Size = Marshal.SizeOf<Request>(), Ui = 2, Choice = 1, File = memory, Flags = 0x1000 };
            var action = new Guid("00AAC56B-CD44-11d0-8CC2-00C04FC295EE");
            return WinVerifyTrust(-1, ref action, ref data) == 0;
        }
        finally
        {
            Marshal.DestroyStructure<Source>(memory);
            Marshal.FreeHGlobal(memory);
        }
    }
}
