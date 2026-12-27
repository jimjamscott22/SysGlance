using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using SysGlance.Core;

namespace SysGlance.App;

internal sealed class TrayIcon : IDisposable
{
    private readonly NotifyIcon notify = new();
    private readonly ContextMenuStrip menu = new();
    private readonly ToolStripMenuItem visibility = new("&Hide Widget");
    private readonly ToolStripMenuItem pin = new("Always on &Top");
    private Icon? icon;
    private (int? Cpu, int? Ram) levels;

    public event EventHandler? ToggleVisibility;
    public event EventHandler? ShowWidget;
    public event EventHandler? ToggleTopMost;
    public event EventHandler? ExitRequested;

    public TrayIcon()
    {
        var exit = new ToolStripMenuItem("E&xit");
        menu.Items.AddRange([visibility, pin, new ToolStripSeparator(), exit]);
        notify.ContextMenuStrip = menu;
        visibility.Click += (_, _) => ToggleVisibility?.Invoke(this, EventArgs.Empty);
        pin.Click += (_, _) => ToggleTopMost?.Invoke(this, EventArgs.Empty);
        exit.Click += (_, _) => ExitRequested?.Invoke(this, EventArgs.Empty);
        notify.MouseDoubleClick += (_, e) =>
        {
            if (e.Button == MouseButtons.Left) ShowWidget?.Invoke(this, EventArgs.Empty);
        };
    }

    public void SetMenuState(bool isVisible, bool topMost)
    {
        visibility.Text = isVisible ? "&Hide Widget" : "&Show Widget";
        pin.Checked = topMost;
    }

    public void MakeVisible() => notify.Visible = true;
    public void Hide() => notify.Visible = false;

    public void Display(MetricSnapshot snapshot)
    {
        var cpuText = snapshot.Cpu.Status switch
        {
            CpuStatus.WarmingUp => "— (starting)",
            CpuStatus.Unavailable => "— (unavailable)",
            CpuStatus.Unsupported => "— (unsupported)",
            _ => MetricDisplay.Percent(snapshot.Cpu.Percent)
        };
        var tooltip = $"SysGlance · CPU {cpuText} · RAM {MetricDisplay.Percent(snapshot.Ram?.Percent)}";
        if (notify.Text != tooltip) notify.Text = tooltip;

        var nextLevels = (MetricDisplay.TrayLevel(snapshot.Cpu.Percent), MetricDisplay.TrayLevel(snapshot.Ram?.Percent));
        if (icon is not null && levels == nextLevels) return;
        var next = DrawIcon(nextLevels.Item1, nextLevels.Item2);
        notify.Icon = next;
        icon?.Dispose();
        icon = next;
        levels = nextLevels;
    }

    public void Dispose()
    {
        notify.Dispose();
        icon?.Dispose();
        menu.Dispose();
    }

    private static Icon DrawIcon(int? cpu, int? ram)
    {
        using var bitmap = new Bitmap(32, 32, PixelFormat.Format32bppArgb);
        using var graphics = Graphics.FromImage(bitmap);
        graphics.Clear(Color.Transparent);
        DrawMeter(graphics, 3, cpu);
        DrawMeter(graphics, 18, ram);

        var nativeIcon = bitmap.GetHicon();
        try
        {
            using var borrowed = Icon.FromHandle(nativeIcon);
            return (Icon)borrowed.Clone();
        }
        finally
        {
            DestroyIcon(nativeIcon);
        }
    }

    private static void DrawMeter(Graphics graphics, int x, int? level)
    {
        graphics.FillRectangle(Brushes.Black, x, 2, 11, 28);
        graphics.FillRectangle(Brushes.White, x + 1, 3, 9, 26);
        graphics.FillRectangle(Brushes.Black, x + 3, 5, 5, 22);
        if (level is int fill)
        {
            if (fill > 0) graphics.FillRectangle(Brushes.White, x + 3, 27 - fill * 2, 5, fill * 2);
        }
        else
        {
            graphics.DrawLine(Pens.White, x + 3, 13, x + 7, 17);
            graphics.DrawLine(Pens.White, x + 7, 13, x + 3, 17);
        }
    }

    [DllImport("user32.dll", ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DestroyIcon(nint icon);
}
