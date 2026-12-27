using System.Runtime.InteropServices;
using SysGlance.Core;

namespace SysGlance.App;

internal sealed class WindowsMetricSource : IMetricSource
{
    private const ushort AllProcessorGroups = 0xFFFF;

    public bool SupportsSystemWideCpu { get; } =
        GetActiveProcessorGroupCount() == 1 && GetActiveProcessorCount(AllProcessorGroups) is > 0 and <= 64;

    public CpuTimes? ReadCpuTimes() => GetSystemTimes(out var idle, out var kernel, out var user)
        ? new(idle.Ticks, kernel.Ticks, user.Ticks)
        : null;

    public PhysicalMemory? ReadPhysicalMemory()
    {
        var status = new MemoryStatus { Length = (uint)Marshal.SizeOf<MemoryStatus>() };
        return GlobalMemoryStatusEx(ref status) ? new(status.TotalPhysical, status.AvailablePhysical) : null;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct FileTime
    {
        private uint low;
        private uint high;
        public readonly ulong Ticks => ((ulong)high << 32) | low;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MemoryStatus
    {
        public uint Length;
        public uint MemoryLoad;
        public ulong TotalPhysical;
        public ulong AvailablePhysical;
        public ulong TotalPageFile;
        public ulong AvailablePageFile;
        public ulong TotalVirtual;
        public ulong AvailableVirtual;
        public ulong AvailableExtendedVirtual;
    }

    [DllImport("kernel32.dll", ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetSystemTimes(out FileTime idle, out FileTime kernel, out FileTime user);

    [DllImport("kernel32.dll", ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GlobalMemoryStatusEx(ref MemoryStatus status);

    [DllImport("kernel32.dll", ExactSpelling = true)]
    private static extern ushort GetActiveProcessorGroupCount();

    [DllImport("kernel32.dll", ExactSpelling = true)]
    private static extern uint GetActiveProcessorCount(ushort groupNumber);
}
