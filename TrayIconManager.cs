using System;
using System.Drawing;
using System.Windows.Forms;

public class TrayIconManager : IDisposable
{
    private NotifyIcon trayIcon;

    public TrayIconManager()
    {
        trayIcon = new NotifyIcon();

        try
        {
            trayIcon.Icon = new Icon("Resources/icon.ico"); // Ensure the correct path
        }
        catch (Exception ex)
        {
            MessageBox.Show("Error loading icon: " + ex.Message, "Smart Card Monitor",
                            MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }

        trayIcon.Visible = true;
        trayIcon.Text = "Smart Card Monitor";

        // Create context menu
        ContextMenuStrip menu = new ContextMenuStrip();
        menu.Items.Add("Exit", null, (sender, e) => Application.Exit());
        trayIcon.ContextMenuStrip = menu;

    }

    public void Dispose()
    {
        trayIcon?.Dispose();
    }
}