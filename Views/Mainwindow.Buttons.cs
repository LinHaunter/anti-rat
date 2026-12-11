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
    async void Export(object sender, RoutedEventArgs e)
    {
        var item = (Threat)((FrameworkElement)sender).DataContext;
        try
        {
            var values = await Task.Run(() => Config.Read(item.Path));
            if (values.Length == 0)
            {
                status.Text = $"No data in {item.Name}";
                return;
            }
            var dialog = new Microsoft.Win32.SaveFileDialog { FileName = $"{item.Family}-settings.txt", Filter = "Text file|*.txt" };
            if (dialog.ShowDialog() != true) return;
            var hash = await Task.Run(() => Hash(item.Path));
            File.WriteAllLines(dialog.FileName, new[] { $"Malware: {item.Family}", $"File: {item.Path}", $"Size: {item.Size}", $"Created: {item.Date}", $"SHA256: {hash}", "" }
                .Concat(values.Select((x, i) => $"{i + 1}. {x}")));
            status.Text = $"Saved to {dialog.FileName}";
        }
        catch (Exception error)
        {
            status.Text = $"Can't read {item.Name}: {error.Message}";
        }
    }

    static string Hash(string path)
    {
        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        return Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(stream));
    }

    async void Erase(object sender, RoutedEventArgs e)
    {
        var item = (Threat)((FrameworkElement)sender).DataContext;
        if (System.Windows.MessageBox.Show($"{(item.Injected ? "Stop this process?" : "Delete this file?")}\n{item.Path}", "anti-rat", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) return;
        try
        {
            var result = await Task.Run(() => item.Injected ? Remover.Kill(item.Path) : Remover.Remove(item.Path));
            if (result) threats.Remove(item);
            status.Text = result ? $"{item.Name} deleted" : item.Injected ? $"Can't stop {item.Name}" : $"{item.Name} is in use, restart to finish";
        }
        catch (Exception error)
        {
            status.Text = $"Can't delete {item.Name}: {error.Message}";
        }
    }
}
