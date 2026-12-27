using System.Diagnostics;
using SysGlance.Core;

namespace SysGlance.App;

internal sealed class MonitorContext : ApplicationContext
{
    private readonly WidgetForm widget = new();
    private readonly TrayIcon tray = new();
    private readonly SettingsStore settings = new();
    private readonly MetricSampler sampler = new(new WindowsMetricSource());
    private readonly Stopwatch clock = Stopwatch.StartNew();
    private readonly System.Windows.Forms.Timer timer = new() { Interval = 1000 };
    private MetricSnapshot snapshot;
    private bool exiting;

    public MonitorContext()
    {
        var preferences = settings.Load();
        widget.TopMost = preferences.AlwaysOnTop;
        widget.PlaceOnScreen(preferences.X is int x && preferences.Y is int y ? new Point(x, y) : null);
        widget.FormClosing += HideOnClose;
        widget.FormClosed += (_, _) => Quit();
        widget.MoveFinished += (_, _) => SavePreferences();
        widget.Resumed += (_, _) =>
        {
            if (exiting) return;
            sampler.ResetCpuBaseline();
            RefreshSnapshot();
        };

        tray.ToggleVisibility += (_, _) =>
        {
            if (widget.Visible) widget.Hide();
            else ShowWidget();
        };
        tray.ShowWidget += (_, _) => ShowWidget();
        tray.ToggleTopMost += (_, _) =>
        {
            widget.TopMost = !widget.TopMost;
            SyncMenu();
            SavePreferences();
        };
        tray.ExitRequested += (_, _) => Quit();
        widget.VisibleChanged += (_, _) => { if (!exiting) SyncMenu(); };

        RefreshSnapshot();
        ShowWidget();
        tray.MakeVisible();
        timer.Tick += (_, _) => RefreshSnapshot();
        timer.Start();
    }

    private void RefreshSnapshot()
    {
        snapshot = sampler.Sample(clock.Elapsed);
        if (widget.Visible) widget.Display(snapshot);
        tray.Display(snapshot);
    }

    private void ShowWidget()
    {
        widget.Display(snapshot);
        widget.PlaceOnScreen(widget.Location);
        widget.Show();
        widget.PlaceOnScreen(widget.Location);
        widget.Activate();
    }

    private void HideOnClose(object? sender, FormClosingEventArgs e)
    {
        if (exiting || e.CloseReason != CloseReason.UserClosing) return;
        e.Cancel = true;
        widget.Hide();
    }

    private void SyncMenu() => tray.SetMenuState(widget.Visible, widget.TopMost);

    private void SavePreferences() => settings.Save(new(widget.Left, widget.Top, widget.TopMost));

    private void Quit()
    {
        if (exiting) return;
        exiting = true;
        timer.Stop();
        tray.Hide();
        ExitThread();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            exiting = true;
            timer.Dispose();
            tray.Dispose();
            widget.Dispose();
        }
        base.Dispose(disposing);
    }
}
