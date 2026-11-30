using Robust.Shared.Audio;
using Robust.Shared.Analyzers;
using Robust.Shared.GameObjects;
using Robust.Shared.GameStates;
using Robust.Shared.Serialization.Manager.Attributes;
using Robust.Shared.Serialization;

namespace Content.Atmosia.Shared.ModularComputers;

[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class ModularServerComponent : Component
{
    [DataField]
    public string MotherboardContainer = "machine_parts";

    [DataField]
    public List<string> DiskSlots = new() { "disk_0", "disk_1" };

    [DataField, AutoNetworkedField]
    public bool PoweredOn;

    [DataField]
    public SoundSpecifier ClickSound = new SoundPathSpecifier("/Audio/Machines/button.ogg");

    [DataField]
    public SoundSpecifier StartupSound = new SoundPathSpecifier("/Audio/_Atmosia/Machines/server_startup.ogg");
}

[Serializable, NetSerializable]
public enum ModularServerVisuals : byte { Powered }

[ByRefEvent]
public readonly record struct ModularTogglePowerEvent(EntityUid User);
