using Content.Atmosia.Shared.ModularComputers;
using Robust.Client.GameObjects;
using Robust.Client.Graphics;
using Robust.Shared.GameObjects;
using Robust.Shared.IoC;
using Robust.Shared.Maths;

namespace Content.Atmosia.Client.ModularComputers;

public sealed partial class FrameDIndicatorsVisualizerSystem : VisualizerSystem<FrameDIndicatorsComponent>
{
    [Dependency] private SharedAppearanceSystem _appearance = default!;

    protected override void OnAppearanceChange(EntityUid uid, FrameDIndicatorsComponent component, ref AppearanceChangeEvent args)
    {
        if (args.Sprite == null)
            return;
        _appearance.TryGetData<FrameDIndicatorColors>(uid, FrameDIndicatorVisuals.Colors, out var state, args.Component);
        foreach (var light in component.Lights)
        {
            var layer = SpriteSystem.LayerMapReserve((uid, args.Sprite), light.Layer);
            SpriteSystem.LayerSetTexture((uid, args.Sprite), layer, Texture.White);
            SpriteSystem.LayerSetOffset((uid, args.Sprite), layer, light.Offset);
            SpriteSystem.LayerSetColor((uid, args.Sprite), layer,
                state != null && state.Colors.TryGetValue(light.Layer, out var color) ? color : Color.Black);
        }
    }
}
