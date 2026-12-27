using SysGlance.Core;

namespace SysGlance.App;

internal sealed class WidgetForm : Form
{
    private readonly Label cpuValue = ValueLabel();
    private readonly Label ramValue = ValueLabel();
    private readonly Label cpuDetail = DetailLabel();
    private readonly Label ramDetail = DetailLabel();
    private readonly UsageMeter cpuMeter = new("CPU utilization");
    private readonly UsageMeter ramMeter = new("RAM utilization");
    private bool relocationPending;

    public event EventHandler? MoveFinished;
    public event EventHandler? Resumed;

    public WidgetForm()
    {
        Text = "SysGlance";
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.Manual;
        AutoScaleDimensions = new SizeF(96, 96);
        AutoScaleMode = AutoScaleMode.Dpi;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        BackColor = SystemColors.Window;
        ForeColor = SystemColors.WindowText;

        var layout = new TableLayoutPanel
        {
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            Padding = new Padding(14, 12, 14, 10),
            MinimumSize = new Size(248, 0)
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        AddMetric(layout, 0, "CPU", cpuValue, cpuMeter, cpuDetail);
        AddMetric(layout, 3, "RAM", ramValue, ramMeter, ramDetail);
        Controls.Add(layout);
        DpiChanged += (_, _) => ScheduleRelocation();
    }

    public void Display(MetricSnapshot metrics)
    {
        var cpuPercent = MetricDisplay.Percent(metrics.Cpu.Percent);
        SetText(cpuValue, cpuPercent);
        cpuValue.AccessibleName = $"CPU: {cpuPercent}";
        cpuMeter.SetPercent(metrics.Cpu.Percent);
        SetText(cpuDetail, metrics.Cpu.Status switch
        {
            CpuStatus.WarmingUp => "Waiting for first CPU reading…",
            CpuStatus.Unavailable => "CPU reading unavailable",
            CpuStatus.Unsupported => "CPU requires one processor group",
            _ => " "
        });

        var ramPercent = MetricDisplay.Percent(metrics.Ram?.Percent);
        SetText(ramValue, ramPercent);
        ramValue.AccessibleName = $"RAM: {ramPercent}";
        ramMeter.SetPercent(metrics.Ram?.Percent);
        const double bytesPerGiB = 1024d * 1024 * 1024;
        SetText(ramDetail, metrics.Ram is { } ram
            ? $"{ram.UsedBytes / bytesPerGiB:F1} of {ram.TotalBytes / bytesPerGiB:F1} GiB used"
            : "RAM reading unavailable");
    }

    public void PlaceOnScreen(Point? position)
    {
        PerformLayout();
        var primary = Screen.PrimaryScreen?.WorkingArea ?? Screen.FromPoint(Point.Empty).WorkingArea;
        if (position is not { } requested)
        {
            var inset = LogicalToDeviceUnits(16);
            requested = new Point(primary.Right - Width - inset, primary.Bottom - Height - inset);
        }

        var work = primary;
        var nearestOverlap = 0L;
        var proposed = new Rectangle(requested, Size);
        foreach (var screen in Screen.AllScreens)
        {
            var overlap = Rectangle.Intersect(proposed, screen.WorkingArea);
            var area = (long)overlap.Width * overlap.Height;
            if (area <= nearestOverlap) continue;
            work = screen.WorkingArea;
            nearestOverlap = area;
        }

        var clamped = new Point(
            Math.Clamp(requested.X, work.Left, Math.Max(work.Left, work.Right - Width)),
            Math.Clamp(requested.Y, work.Top, Math.Max(work.Top, work.Bottom - Height)));
        if (Location != clamped) Location = clamped;
    }

    protected override void WndProc(ref Message message)
    {
        const int displayChange = 0x007E;
        const int powerBroadcast = 0x0218;
        const int resumeAutomatic = 0x0012;
        const int settingChange = 0x001A;
        const int setWorkArea = 0x002F;
        const int exitSizeMove = 0x0232;

        base.WndProc(ref message);
        if (message.Msg == exitSizeMove) MoveFinished?.Invoke(this, EventArgs.Empty);
        if (message.Msg == powerBroadcast && message.WParam == resumeAutomatic)
            Resumed?.Invoke(this, EventArgs.Empty);
        if (message.Msg == displayChange || (message.Msg == settingChange && message.WParam == setWorkArea))
            ScheduleRelocation();
    }

    private void ScheduleRelocation()
    {
        if (relocationPending || !IsHandleCreated || Disposing || IsDisposed) return;
        relocationPending = true;
        BeginInvoke(() =>
        {
            relocationPending = false;
            if (Visible && !Disposing && !IsDisposed) PlaceOnScreen(Location);
        });
    }

    private static void AddMetric(TableLayoutPanel layout, int row, string name, Label value, UsageMeter meter, Label detail)
    {
        layout.Controls.Add(new Label { AutoSize = true, Text = name, Margin = new Padding(0, 0, 6, 0) }, 0, row);
        layout.Controls.Add(value, 1, row);
        layout.Controls.Add(meter, 0, row + 1);
        layout.SetColumnSpan(meter, 2);
        layout.Controls.Add(detail, 0, row + 2);
        layout.SetColumnSpan(detail, 2);
    }

    private static Label ValueLabel() => new()
    {
        AutoSize = true, Anchor = AnchorStyles.Right, Margin = Padding.Empty
    };

    private static Label DetailLabel() => new()
    {
        AutoSize = true, UseMnemonic = false, Margin = new Padding(0, 0, 0, 8)
    };

    private static void SetText(Label label, string value)
    {
        if (label.Text != value) label.Text = value;
    }
}
