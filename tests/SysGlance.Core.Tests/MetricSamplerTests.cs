using SysGlance.Core;
using Xunit;

namespace SysGlance.Core.Tests;

public sealed class MetricSamplerTests
{
    private readonly FakeSource source = new();
    private readonly MetricSampler sampler;

    public MetricSamplerTests() => sampler = new(source);

    [Fact]
    public void FirstSnapshotHasRamButNeedsACpuBaseline()
    {
        var first = SampleAt(0);
        Assert.Equal(new CpuReading(CpuStatus.WarmingUp), first.Cpu);
        Assert.Equal(new RamReading(25, 4, 16), first.Ram);
    }

    [Theory]
    [InlineData(100, 100, 0, 0)]
    [InlineData(0, 20, 80, 100)]
    [InlineData(60, 80, 20, 40)]
    [InlineData(1, 100, 100, 100)]
    public void CpuUsesKernelAndUserDeltasWithoutDoubleCountingIdle(int idle, int kernel, int user, int percent)
    {
        SampleAt(0);
        source.Cpu = new(80 + (ulong)idle, 100 + (ulong)kernel, 20 + (ulong)user);
        Assert.Equal(new CpuReading(CpuStatus.Available, percent), SampleAt(1).Cpu);
    }

    [Theory]
    [InlineData(79, 150, 25)]
    [InlineData(80, 99, 25)]
    [InlineData(80, 150, 19)]
    [InlineData(80, 100, 20)]
    [InlineData(115, 110, 60)]
    [InlineData(100, 110, 60)]
    public void InvalidCountersDoNotProduceAPercent(int idle, int kernel, int user)
    {
        SampleAt(0);
        source.Cpu = new((ulong)idle, (ulong)kernel, (ulong)user);
        Assert.Equal(new CpuReading(CpuStatus.Unavailable), SampleAt(1).Cpu);
    }

    [Fact]
    public void AReadFailureDoesNotHideRamAndRequiresAFreshCpuBaseline()
    {
        SampleAt(0);
        source.Cpu = null;
        Assert.Equal(new MetricSnapshot(new(CpuStatus.Unavailable), new RamReading(25, 4, 16)), SampleAt(1));
        AssertCpuRecoversStartingAt(2);
    }

    [Fact]
    public void ALongGapRequiresAFreshCpuBaseline()
    {
        SampleAt(0);
        AssertCpuRecoversStartingAt(3);
    }

    [Fact]
    public void ResetOnResumeRequiresAFreshCpuBaselineEvenWithoutALongGap()
    {
        SampleAt(0);
        sampler.ResetCpuBaseline();
        AssertCpuRecoversStartingAt(1);
    }

    [Fact]
    public void UnsupportedCpuDoesNotReadPartialMetrics()
    {
        source.SupportsSystemWideCpu = false;
        Assert.Equal(new MetricSnapshot(new(CpuStatus.Unsupported), new RamReading(25, 4, 16)), SampleAt(0));
        Assert.Equal(0, source.CpuReads);
    }

    [Theory]
    [InlineData(100, 100, 0)]
    [InlineData(100, 0, 100)]
    [InlineData(200, 171, 15)]
    public void RamUsesAvailablePhysicalMemory(int total, int available, int percentage)
    {
        source.Memory = new((ulong)total, (ulong)available);
        Assert.Equal(new RamReading(percentage, (ulong)(total - available), (ulong)total), SampleAt(0).Ram);
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(50, 51)]
    public void InvalidRamDoesNotHideCpu(int total, int available)
    {
        SampleAt(0);
        source.Cpu = new(110, 160, 60);
        source.Memory = new((ulong)total, (ulong)available);
        Assert.Equal(new MetricSnapshot(new(CpuStatus.Available, 70), null), SampleAt(1));
    }

    [Fact]
    public void MissingRamIsUnavailableRatherThanZero()
    {
        source.Memory = null;
        Assert.Null(SampleAt(0).Ram);
    }

    [Theory]
    [InlineData(null, "—", null)]
    [InlineData(0, "0%", 0)]
    [InlineData(4, "4%", 0)]
    [InlineData(5, "5%", 1)]
    [InlineData(24, "24%", 2)]
    [InlineData(61, "61%", 6)]
    [InlineData(95, "95%", 10)]
    [InlineData(100, "100%", 10)]
    public void TrayBucketsAndTextUseTheSameRoundedValue(int? percent, string text, int? bucket)
    {
        Assert.Equal(text, MetricDisplay.Percent(percent));
        Assert.Equal(bucket, MetricDisplay.TrayLevel(percent));
    }

    private MetricSnapshot SampleAt(int seconds) => sampler.Sample(TimeSpan.FromSeconds(seconds));

    private void AssertCpuRecoversStartingAt(int seconds)
    {
        source.Cpu = new(110, 160, 60);
        Assert.Equal(new CpuReading(CpuStatus.WarmingUp), SampleAt(seconds).Cpu);
        source.Cpu = new(130, 180, 80);
        Assert.Equal(new CpuReading(CpuStatus.Available, 50), SampleAt(seconds + 1).Cpu);
    }

    private sealed class FakeSource : IMetricSource
    {
        public bool SupportsSystemWideCpu { get; set; } = true;
        public CpuTimes? Cpu { get; set; } = new(80, 100, 20);
        public PhysicalMemory? Memory { get; set; } = new(16, 12);
        public int CpuReads { get; private set; }

        public CpuTimes? ReadCpuTimes()
        {
            CpuReads++;
            return Cpu;
        }

        public PhysicalMemory? ReadPhysicalMemory() => Memory;
    }
}
