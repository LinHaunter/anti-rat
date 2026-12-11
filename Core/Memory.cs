using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using Antirat.Models;
using Antirat.Services;

namespace Antirat.Core;

public class Memory(Detector detector, Action<Threat> found)
{
    static readonly string[] hosts = { "RegAsm", "RegSvcs", "MSBuild", "InstallUtil", "AppLaunch", "aspnet_compiler", "vbc", "csc" };

    readonly HashSet<string> seen = new(StringComparer.OrdinalIgnoreCase);

    readonly HashSet<int> flagged = new();

    public void Watch()
    {
        while (true)
        {
            foreach (var process in Process.GetProcesses())
            {
                try
                {
                    var path = Native.Location(process);
                    if (path == null || process.Id == Environment.ProcessId) continue;
                    if (seen.Add(path) && detector.Check(path) is { } item) found(item);
                    var host = hosts.Contains(process.ProcessName, StringComparer.OrdinalIgnoreCase);
                    if (!host && Native.Trusted(path)) continue;
                    var full = host || !path.StartsWith(Environment.GetFolderPath(Environment.SpecialFolder.Windows), StringComparison.OrdinalIgnoreCase);
                    var family = detector.Memory(Native.Regions(process), full);
                    if (family != null && flagged.Add(process.Id)) found(new Threat(path, family, true));
                }
                catch { }
                finally
                {
                    process.Dispose();
                }
            }
            Thread.Sleep(10000);
        }
    }
}
