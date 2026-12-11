using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace Antirat.Services;

public static partial class Native
{
    [DllImport("ntdll.dll")]
    static extern int NtSetInformationProcess(IntPtr process, int type, ref int value, int size);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    static extern bool MoveFileEx(string from, string? to, int flags);

    public static string? Location(Process process)
    {
        try { return process.MainModule?.FileName; }
        catch { return null; }
    }

    public static void Stop(Process process)
    {
        try
        {
            Process.EnterDebugMode();
            var off = 0;
            if (NtSetInformationProcess(process.Handle, 29, ref off, sizeof(int)) != 0) return;
            process.Kill();
            process.WaitForExit(3000);
        }
        catch { }
    }

    public static void Later(string path) => MoveFileEx(path, null, 4);
}
