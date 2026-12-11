using System;
using System.Drawing;
using System.Windows;
using Forms = System.Windows.Forms;

namespace Antirat.Services;

public class Tray : IDisposable
{
    readonly Forms.NotifyIcon icon = new() { Icon = Icon.ExtractAssociatedIcon(Environment.ProcessPath!), Text = "anti-rat", Visible = true };

    public Tray(Window window)
    {
        void Open()
        {
            window.Show();
            window.WindowState = WindowState.Normal;
            window.Activate();
        }
        icon.DoubleClick += (_, _) => Open();
        icon.BalloonTipClicked += (_, _) => Open();
        icon.ContextMenuStrip = new Forms.ContextMenuStrip();
        icon.ContextMenuStrip.Items.Add("Open", null, (_, _) => Open());
        icon.ContextMenuStrip.Items.Add("Exit", null, (_, _) => window.Close());
    }

    public void Alert(string text) => icon.ShowBalloonTip(5000, "anti-rat", text, Forms.ToolTipIcon.Warning);

    public void Dispose() => icon.Dispose();
}
