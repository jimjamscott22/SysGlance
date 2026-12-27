using SysGlance.Core;

namespace SysGlance.App;

internal sealed class UsageMeter : Control
{
    private int? percent;

    public UsageMeter(string accessibleName)
    {
        AccessibleName = accessibleName;
        AccessibleRole = AccessibleRole.ProgressBar;
        TabStop = false;
        SetStyle(ControlStyles.Selectable, false);
        SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        Dock = DockStyle.Fill;
        Height = 8;
        Margin = new Padding(0, 5, 0, 5);
    }

    public void SetPercent(int? value)
    {
        if (percent == value) return;
        percent = value;
        Invalidate();
    }

    protected override AccessibleObject CreateAccessibilityInstance() => new MeterAccessibility(this);

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        if (Width < 3 || Height < 3) return;
        e.Graphics.DrawRectangle(SystemPens.WindowText, 0, 0, Width - 1, Height - 1);
        if (percent is int value)
        {
            var filled = ((Width - 2) * value + 50) / 100;
            e.Graphics.FillRectangle(SystemBrushes.Highlight, 1, 1, filled, Height - 2);
        }
        else
        {
            e.Graphics.DrawLine(SystemPens.WindowText, 2, Height / 2, Math.Min(8, Width - 2), Height / 2);
        }
    }

    private sealed class MeterAccessibility(UsageMeter owner) : ControlAccessibleObject(owner)
    {
        public override string? Value
        {
            get => owner.percent is int value ? MetricDisplay.Percent(value) : "Unavailable";
            set { }
        }
    }
}
