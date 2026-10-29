using System.Numerics;
using Robust.Shared.GameObjects;
using Robust.Shared.GameStates;
using Robust.Shared.Maths;
using Robust.Shared.Serialization;
using Robust.Shared.Serialization.Manager.Attributes;

namespace Content.Atmosia.Shared.ModularComputers;

[RegisterComponent, NetworkedComponent]
public sealed partial class FrameDIndicatorsComponent : Component
{
    [DataField]
    public List<FrameDIndicator> Lights = new();
}

[DataDefinition]
public sealed partial class FrameDIndicator
{
    [DataField(required: true)]
    public uint Port;

    [DataField(required: true)]
    public string Layer = string.Empty;

    [DataField]
    public Vector2 Offset;
}

[Serializable, NetSerializable]
public sealed class FrameDIndicatorColors : ICloneable
{
    public Dictionary<string, Color> Colors = new();

    public FrameDIndicatorColors() { }

    public FrameDIndicatorColors(Dictionary<string, Color> colors)
    {
        Colors = colors;
    }

    public object Clone() => new FrameDIndicatorColors(new Dictionary<string, Color>(Colors));
}

[Serializable, NetSerializable]
public enum FrameDIndicatorVisuals : byte { Colors }
