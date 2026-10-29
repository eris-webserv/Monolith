namespace Spartan;

public sealed record CpuConfiguration
{
    public required byte[] BootRom { get; init; }
    public uint ClockRate { get; init; } = 10_000_000;
    public uint HartId { get; init; }
    public uint PmpEntries { get; init; } = 16;
}

public sealed record DeviceAttachment(uint Port, ISpartanDevice Device);

public sealed record HardwareConfiguration
{
    public required CpuConfiguration Cpu { get; init; }
    public uint MemoryBytes { get; init; } = 64 * 1024 * 1024;
    public IReadOnlyList<DeviceAttachment> Devices { get; init; } = [];
}
