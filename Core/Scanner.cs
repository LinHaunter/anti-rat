using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using Antirat.Models;
using Antirat.Services;

namespace Antirat.Core;

public class Scanner(Detector detector, Action<Threat> found, Action<string> report)
{
    public void Run()
    {
        foreach (var process in Process.GetProcesses())
            Test(Native.Location(process));
        var options = new EnumerationOptions { RecurseSubdirectories = true, IgnoreInaccessible = true, AttributesToSkip = FileAttributes.ReparsePoint };
        var count = 0;
        var first = new[] { Environment.SpecialFolder.UserProfile, Environment.SpecialFolder.CommonApplicationData }
            .Select(Environment.GetFolderPath)
            .Append(Path.GetPathRoot(Environment.SystemDirectory)!);
        var files = first
            .SelectMany(x => Directory.EnumerateFiles(x, "*", options))
            .Where(x => x.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) || x.EndsWith(".scr", StringComparison.OrdinalIgnoreCase))
            .Distinct(StringComparer.OrdinalIgnoreCase);
        foreach (var file in files)
        {
            if (++count % 20 == 0) report($"{count:N0}  {file}");
            Test(file);
        }
    }

    void Test(string? path)
    {
        if (path != null && detector.Check(path) is { } item) found(item);
    }
}
