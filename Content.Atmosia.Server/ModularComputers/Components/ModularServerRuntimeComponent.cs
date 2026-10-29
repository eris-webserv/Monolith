using Robust.Shared.GameObjects;

namespace Content.Atmosia.Server.ModularComputers.Components;

[RegisterComponent]
public sealed partial class ModularServerRuntimeComponent : Component
{
    public global::Spartan.Machine? Machine;
    public EntityUid? Motherboard;
    public double PendingCycles;
}
