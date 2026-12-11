using System;
using System.Collections.Concurrent;
using System.IO;
using System.Threading.Tasks;
using Antirat.Models;

namespace Antirat.Core;

public class Watcher(Detector detector, Action<Threat> found)
{
    readonly FileSystemWatcher watcher = new(Path.GetPathRoot(Environment.SystemDirectory)!) { IncludeSubdirectories = true, InternalBufferSize = 65536 };

    readonly ConcurrentDictionary<string, bool> pending = new();

    public void Start()
    {
        watcher.Created += (_, e) => Test(e.FullPath);
        watcher.Changed += (_, e) => Test(e.FullPath);
        watcher.Renamed += (_, e) => Test(e.FullPath);
        watcher.EnableRaisingEvents = true;
    }

    void Test(string path)
    {
        if (!path.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) && !path.EndsWith(".scr", StringComparison.OrdinalIgnoreCase)) return;
        if (!pending.TryAdd(path, true)) return;
        Task.Run(async () =>
        {
            await Task.Delay(1500);
            pending.TryRemove(path, out _);
            if (detector.Check(path) is { } item) found(item);
        });
    }
}
