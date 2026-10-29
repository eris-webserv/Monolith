using Content.Atmosia.Server.ModularComputers.Devices;
using Robust.Shared.GameObjects;

namespace Content.Atmosia.Server.ModularComputers.Components;

[RegisterComponent]
public sealed partial class FrameDIndicatorsRuntimeComponent : Component
{
    public readonly Dictionary<string, FrameDLed> Devices = new();
    public readonly Dictionary<string, uint> Pixels = new();
}
