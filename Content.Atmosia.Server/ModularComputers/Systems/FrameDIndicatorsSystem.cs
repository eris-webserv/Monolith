using Content.Atmosia.Server.ModularComputers.Components;
using Content.Atmosia.Server.ModularComputers.Devices;
using Content.Atmosia.Shared.ModularComputers;
using Robust.Shared.GameObjects;
using Robust.Shared.IoC;
using Robust.Shared.Maths;
using Spartan;

namespace Content.Atmosia.Server.ModularComputers.Systems;

public sealed partial class FrameDIndicatorsSystem : EntitySystem
{
    [Dependency] private SharedAppearanceSystem _appearance = default!;

    public override void Initialize()
    {
        base.Initialize();
        UpdatesAfter.Add(typeof(ModularServerSystem));
        SubscribeLocalEvent<FrameDIndicatorsComponent, ConfigureComputerHardwareEvent>(OnConfigure);
        SubscribeLocalEvent<FrameDIndicatorsComponent, ComputerStoppedEvent>(OnStopped);
        SubscribeLocalEvent<FrameDIndicatorsComponent, ComponentStartup>(OnStartup);
    }

    private void OnConfigure(EntityUid uid, FrameDIndicatorsComponent indicators, ref ConfigureComputerHardwareEvent args)
    {
        var runtime = EnsureComp<FrameDIndicatorsRuntimeComponent>(uid);
        runtime.Devices.Clear();
        runtime.Pixels.Clear();
        foreach (var light in indicators.Lights)
        {
            var device = new FrameDLed();
            runtime.Devices.Add(light.Layer, device);
            args.Devices.Add(new DeviceAttachment(light.Port, device));
        }
        Publish(uid, indicators, runtime);
    }

    private void OnStartup(EntityUid uid, FrameDIndicatorsComponent indicators, ComponentStartup args)
    {
        Publish(uid, indicators, EnsureComp<FrameDIndicatorsRuntimeComponent>(uid));
    }

    private void OnStopped(EntityUid uid, FrameDIndicatorsComponent indicators, ref ComputerStoppedEvent args)
    {
        if (!TryComp<FrameDIndicatorsRuntimeComponent>(uid, out var runtime)) return;
        runtime.Devices.Clear();
        runtime.Pixels.Clear();
        Publish(uid, indicators, runtime);
    }

    private void Publish(EntityUid uid, FrameDIndicatorsComponent indicators, FrameDIndicatorsRuntimeComponent runtime)
    {
        var colors = new Dictionary<string, Color>();
        foreach (var light in indicators.Lights)
        {
            var pixel = runtime.Devices.TryGetValue(light.Layer, out var device) ? device.Pixel : 0x000000ff;
            runtime.Pixels[light.Layer] = pixel;
            colors.Add(light.Layer, new Color((byte)(pixel >> 24), (byte)(pixel >> 16), (byte)(pixel >> 8), (byte)pixel));
        }
        _appearance.SetData(uid, FrameDIndicatorVisuals.Colors, new FrameDIndicatorColors(colors));
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);
        var query = EntityQueryEnumerator<FrameDIndicatorsComponent, FrameDIndicatorsRuntimeComponent>();
        while (query.MoveNext(out var uid, out var indicators, out var runtime))
        {
            if (runtime.Devices.Any(pair => !runtime.Pixels.TryGetValue(pair.Key, out var pixel) || pixel != pair.Value.Pixel))
                Publish(uid, indicators, runtime);
        }
    }
}
