namespace SysGlance.Core;

public readonly record struct CpuTimes(ulong Idle, ulong Kernel, ulong User);
public readonly record struct PhysicalMemory(ulong TotalBytes, ulong AvailableBytes);

public interface IMetricSource
{
    bool SupportsSystemWideCpu { get; }
    CpuTimes? ReadCpuTimes();
    PhysicalMemory? ReadPhysicalMemory();
}

public enum CpuStatus { WarmingUp, Available, Unavailable, Unsupported }

public readonly record struct CpuReading(CpuStatus Status, int? Percent = null);
public readonly record struct RamReading(int Percent, ulong UsedBytes, ulong TotalBytes);
public readonly record struct MetricSnapshot(CpuReading Cpu, RamReading? Ram);

public sealed class MetricSampler(IMetricSource source)
{
    private static readonly TimeSpan MaximumCpuInterval = TimeSpan.FromSeconds(3);
    private (CpuTimes Times, TimeSpan Elapsed)? baseline;

    public void ResetCpuBaseline() => baseline = null;

    public MetricSnapshot Sample(TimeSpan elapsed) => new(SampleCpu(elapsed), SampleRam());

    private CpuReading SampleCpu(TimeSpan elapsed)
    {
        if (!source.SupportsSystemWideCpu)
        {
            ResetCpuBaseline();
            return new(CpuStatus.Unsupported);
        }

        if (source.ReadCpuTimes() is not { } current || current.Idle > current.Kernel)
        {
            ResetCpuBaseline();
            return new(CpuStatus.Unavailable);
        }

        var previous = baseline;
        baseline = (current, elapsed);
        if (previous is not { } sample || elapsed - sample.Elapsed >= MaximumCpuInterval)
            return new(CpuStatus.WarmingUp);

        var prior = sample.Times;
        if (elapsed <= sample.Elapsed || current.Idle < prior.Idle ||
            current.Kernel < prior.Kernel || current.User < prior.User)
            return new(CpuStatus.Unavailable);

        var idleDelta = current.Idle - prior.Idle;
        // Kernel time includes idle; decimal also keeps the sum from overflowing a ulong.
        var totalDelta = (decimal)(current.Kernel - prior.Kernel) + (current.User - prior.User);
        if (totalDelta == 0 || idleDelta > current.Kernel - prior.Kernel)
            return new(CpuStatus.Unavailable);

        return new(CpuStatus.Available, ToPercent(totalDelta - idleDelta, totalDelta));
    }

    private RamReading? SampleRam()
    {
        if (source.ReadPhysicalMemory() is not { TotalBytes: > 0 } memory ||
            memory.AvailableBytes > memory.TotalBytes)
            return null;

        var used = memory.TotalBytes - memory.AvailableBytes;
        return new(ToPercent(used, memory.TotalBytes), used, memory.TotalBytes);
    }

    private static int ToPercent(decimal used, decimal total) =>
        (int)decimal.Round(used * 100 / total, 0, MidpointRounding.AwayFromZero);
}

public static class MetricDisplay
{
    public static string Percent(int? value) => value is int percent ? $"{percent}%" : "—";

    public static int? TrayLevel(int? value) => value is int percent ? (percent + 5) / 10 : null;
}
