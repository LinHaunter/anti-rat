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
    readonly ObservableCollection<Threat> threats = new();

    readonly Tray tray;

    readonly Watcher watcher;

    readonly Detector detector;

    public Mainwindow()
    {
        InitializeComponent();
        list.ItemsSource = threats;
        threats.CollectionChanged += (_, _) => empty.Visibility = threats.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        tray = new Tray(this);
        detector = new Detector(Rules.Load());
        watcher = new Watcher(detector, Add);
        Loaded += async (_, _) =>
        {
            watcher.Start();
            _ = Task.Run(() => new Memory(detector, Add).Watch());
            await Scan();
        };
        Closed += (_, _) => tray.Dispose();
    }

    void Discord(object sender, RoutedEventArgs e) =>
        System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("explorer.exe", "https://discord.gg/Q5NMsXMZA9"));

    void Shrink(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;

    void Conceal(object sender, RoutedEventArgs e) => Hide();
}
