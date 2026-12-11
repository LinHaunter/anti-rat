using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using Antirat.Services;
using Microsoft.Win32;

namespace Antirat.Core;

public static class Remover
{
    public static bool Kill(string path)
    {
        foreach (var process in Process.GetProcesses())
            if (string.Equals(Native.Location(process), path, StringComparison.OrdinalIgnoreCase))
                Native.Stop(process);
        return Process.GetProcesses().All(x => !string.Equals(Native.Location(x), path, StringComparison.OrdinalIgnoreCase));
    }

    public static bool Remove(string path)
    {
        bool Match(string? text) => text != null && text.Contains(path, StringComparison.OrdinalIgnoreCase);

        Kill(path);

        foreach (var hive in new[] { RegistryHive.CurrentUser, RegistryHive.LocalMachine })
        foreach (var view in new[] { RegistryView.Registry64, RegistryView.Registry32 })
        foreach (var name in new[] { "Run", "RunOnce" })
        {
            try
            {
                using var root = RegistryKey.OpenBaseKey(hive, view);
                using var key = root.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\" + name, true);
                if (key == null) continue;
                foreach (var value in key.GetValueNames())
                    if (Match(key.GetValue(value)?.ToString())) key.DeleteValue(value, false);
            }
            catch (Exception) { }
        }

        foreach (var folder in new[] { Environment.SpecialFolder.Startup, Environment.SpecialFolder.CommonStartup }.Select(Environment.GetFolderPath).Where(Directory.Exists))
        foreach (var link in Directory.GetFiles(folder, "*.lnk"))
        {
            try
            {
                var text = System.Text.Encoding.Unicode.GetString(File.ReadAllBytes(link)) + File.ReadAllText(link);
                if (Match(text)) File.Delete(link);
            }
            catch (Exception) { }
        }

        var tasks = Path.Combine(Environment.SystemDirectory, "Tasks");
        var options = new EnumerationOptions { RecurseSubdirectories = true, IgnoreInaccessible = true };
        foreach (var task in Directory.Exists(tasks) ? Directory.GetFiles(tasks, "*", options) : Array.Empty<string>())
        {
            try
            {
                if (!Match(File.ReadAllText(task))) continue;
                Process.Start(new ProcessStartInfo("schtasks", $"/delete /tn \"{Path.GetRelativePath(tasks, task)}\" /f") { CreateNoWindow = true, UseShellExecute = false })?.WaitForExit();
            }
            catch (Exception) { }
        }

        if (!File.Exists(path)) return true;

        try
        {
            File.SetAttributes(path, FileAttributes.Normal);
            File.Delete(path);
            return true;
        }
        catch
        {
            Native.Later(path);
            return false;
        }
    }
}
