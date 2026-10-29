using Content.Atmosia.Server.ModularComputers.Components;
using Content.Shared.Examine;
using Robust.Shared.ContentPack;
using Robust.Shared.Containers;
using Robust.Shared.GameObjects;
using Robust.Shared.IoC;
using Robust.Shared.Localization;
using Robust.Shared.Utility;

namespace Content.Atmosia.Server.ModularComputers.Systems;

public sealed partial class ModularPartSystem : EntitySystem
{
    [Dependency] private IResourceManager _resources = default!;
    [Dependency] private SharedContainerSystem _containers = default!;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<ModularDiskComponent, ComponentInit>(OnDiskInit);
        SubscribeLocalEvent<ModularMemoryComponent, ExaminedEvent>(OnMemoryExamined);
        SubscribeLocalEvent<ModularCpuComponent, ExaminedEvent>(OnCpuExamined);
        SubscribeLocalEvent<ModularDiskComponent, ExaminedEvent>(OnDiskExamined);
        SubscribeLocalEvent<ModularMotherboardComponent, ExaminedEvent>(OnMotherboardExamined);
    }

    private void OnDiskInit(EntityUid uid, ModularDiskComponent disk, ComponentInit args)
    {
        if (disk.Data != null)
            return;
        disk.Data = [];
        if (disk.Image is not { } image)
            return;
        if (!_resources.TryContentFileRead(image, out var stream))
        {
            Log.Error($"Missing disk image: {image}");
            return;
        }
        using (stream)
        using (var buffer = new MemoryStream())
        {
            stream.CopyTo(buffer);
            disk.Data = buffer.ToArray();
        }
    }

    private void OnMemoryExamined(EntityUid uid, ModularMemoryComponent memory, ExaminedEvent args)
    {
        args.PushText(Loc.GetString("spartan-memory-examine", ("capacity", ByteHelpers.FormatBytes(memory.Capacity))));
    }

    private void OnCpuExamined(EntityUid uid, ModularCpuComponent cpu, ExaminedEvent args)
    {
        args.PushText(Loc.GetString("spartan-cpu-examine", ("clockrate", FormatClockRate(cpu.ClockRate))));
    }

    private static string FormatClockRate(uint clockRate)
    {
        double rate = clockRate;
        string[] units = ["Hz", "kHz", "MHz", "GHz"];
        var unit = 0;
        while (rate >= 1000 && unit < units.Length - 1)
        {
            rate /= 1000;
            ++unit;
        }
        return $"{rate:0.##} {units[unit]}";
    }

    private EntityUid? SlotItem(EntityUid uid, string slot)
    {
        return _containers.TryGetContainer(uid, slot, out var container) && container.ContainedEntities.Count == 1
            ? container.ContainedEntities[0] : null;
    }

    private void OnMotherboardExamined(EntityUid uid, ModularMotherboardComponent board, ExaminedEvent args)
    {
        var cpuReady = false;
        if (SlotItem(uid, board.CpuSlot) is { } cpuEntity && TryComp<ModularCpuComponent>(cpuEntity, out var cpu))
        {
            args.PushText(Loc.GetString("spartan-motherboard-cpu", ("clockrate", FormatClockRate(cpu.ClockRate))));
            cpuReady = cpu.ClockRate > 0 && !string.IsNullOrEmpty(cpu.BootRom.CanonPath)
                       && _resources.ContentFileExists(cpu.BootRom);
        }
        else
            args.PushText(Loc.GetString("spartan-motherboard-cpu-empty"));

        var count = 0;
        long capacity = 0;
        foreach (var slot in board.MemorySlots.Distinct())
        {
            if (SlotItem(uid, slot) is not { } module || !TryComp<ModularMemoryComponent>(module, out var memory))
                continue;
            ++count;
            capacity += memory.Capacity;
        }
        args.PushText(Loc.GetString("spartan-motherboard-memory", ("count", count),
            ("capacity", ByteHelpers.FormatBytes(capacity))));
        if (cpuReady && capacity > 0)
            args.PushMarkup(Loc.GetString("spartan-motherboard-ready"));
    }

    private void OnDiskExamined(EntityUid uid, ModularDiskComponent disk, ExaminedEvent args)
    {
        args.PushText(Loc.GetString(disk.Data is { Length: > 0 } ? "spartan-disk-examine-written" : "spartan-disk-examine-empty"));
    }
}
