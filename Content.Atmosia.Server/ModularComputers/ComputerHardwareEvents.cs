using Robust.Shared.GameObjects;
using Spartan;

namespace Content.Atmosia.Server.ModularComputers;

[ByRefEvent]
public readonly record struct ConfigureComputerHardwareEvent(List<DeviceAttachment> Devices);

[ByRefEvent]
public readonly record struct ComputerStoppedEvent;
