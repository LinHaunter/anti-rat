using System;
using System.IO;
using System.Linq;
using System.Threading;
using Antirat.Core;

namespace Antirat;

public partial class App : System.Windows.Application
{
    Mutex? once;

    protected override void OnStartup(System.Windows.StartupEventArgs e)
    {
        var check = e.Args.Length >= 2 && e.Args[0] == "--check";
        if (!File.Exists(Path.Combine(AppContext.BaseDirectory, "Rules", "rules.json")))
        {
            if (!check) System.Windows.MessageBox.Show("Rules folder is missing. Unpack the whole zip.", "anti-rat");
            Environment.Exit(1);
        }
        if (check)
        {
            var detector = new Detector(Rules.Load());
            var options = new EnumerationOptions { RecurseSubdirectories = true, IgnoreInaccessible = true };
            File.WriteAllLines("report.txt", e.Args.Skip(1)
                .Where(Directory.Exists)
                .SelectMany(x => Directory.EnumerateFiles(x, "*.exe", options))
                .Select(x => detector.Check(x))
                .Where(x => x != null)
                .Select(x => $"{x!.Family} | {x.Path}")
                .ToArray());
            Environment.Exit(0);
        }
        once = new Mutex(true, "anti-rat", out var first);
        if (!first) Environment.Exit(0);
        base.OnStartup(e);
    }
}
