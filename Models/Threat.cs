using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Antirat.Services;

namespace Antirat.Models;

public class Threat
{
    public string Path { get; }
    public string Family { get; }
    public string Name => System.IO.Path.GetFileName(Path);
    public string Size { get; }
    public string Date { get; }
    public string Status { get; }
    public bool Injected { get; }
    public ImageSource? Icon { get; }

    public Threat(string path, string family, bool memory = false)
    {
        Injected = memory && path.StartsWith(Environment.GetFolderPath(Environment.SpecialFolder.Windows), StringComparison.OrdinalIgnoreCase);
        Path = path;
        Family = family;
        var file = new FileInfo(path);
        Size = $"{file.Length / 1024.0:N0} KB";
        Date = file.CreationTime.ToString("yyyy-MM-dd");
        Status = Process.GetProcesses().Any(x => string.Equals(Native.Location(x), path, StringComparison.OrdinalIgnoreCase)) ? "Running" : "On disk";
        if (Injected) Status = "Injected";
        try
        {
            using var icon = System.Drawing.Icon.ExtractAssociatedIcon(path);
            Icon = Imaging.CreateBitmapSourceFromHIcon(icon!.Handle, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
            Icon.Freeze();
        }
        catch { }
    }
}
