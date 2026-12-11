using System;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using Antirat.Core;
using Antirat.Models;
using Antirat.Services;

namespace Antirat;

public partial class Mainwindow : Window
{
    void Report(string text) => Dispatcher.BeginInvoke(() => status.Text = text);

    void Add(Threat item) => Dispatcher.BeginInvoke(() =>
    {
        if (threats.Any(x => x.Path.Equals(item.Path, StringComparison.OrdinalIgnoreCase))) return;
        threats.Add(item);
        tray.Alert($"{item.Family} found: {item.Name}");
    });

    async Task Scan()
    {
        again.IsEnabled = false;
        try
        {
            await Task.Run(() => new Scanner(detector, Add, Report).Run());
            status.Text = $"Done, {threats.Count} found";
        }
        catch (Exception error)
        {
            status.Text = $"Scan stopped, {error.Message}";
        }
        again.IsEnabled = true;
    }

    async void Rescan(object sender, RoutedEventArgs e) => await Scan();

    async void Pick(object sender, RoutedEventArgs e)
    {
        var dialog = new Microsoft.Win32.OpenFileDialog { Filter = "All files|*.*" };
        if (dialog.ShowDialog() != true) return;
        var path = dialog.FileName;
        status.Text = $"Checking {Path.GetFileName(path)}";
        try
        {
            var item = await Task.Run(() => detector.Check(path, true) ?? new Threat(path, "Unknown"));
            if (!threats.Any(x => x.Path.Equals(path, StringComparison.OrdinalIgnoreCase))) threats.Add(item);
            status.Text = item.Family == "Unknown" ? $"{item.Name} added, no match" : $"{item.Name} is {item.Family}";
        }
        catch (Exception error)
        {
            status.Text = $"Can't open file, {error.Message}";
        }
    }
}
