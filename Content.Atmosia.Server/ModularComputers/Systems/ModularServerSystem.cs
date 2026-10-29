using Content.Atmosia.Server.ModularComputers.Components;
using Content.Atmosia.Shared.ModularComputers;
using Content.Server.Construction;
using Content.Shared.Power;
using Content.Shared.Power.EntitySystems;
using Robust.Shared.Audio.Systems;
using Robust.Shared.Containers;
using Robust.Shared.ContentPack;
using Robust.Shared.GameObjects;
using Robust.Shared.IoC;
using Robust.Shared.Timing;
using Spartan;

namespace Content.Atmosia.Server.ModularComputers.Systems;

public sealed partial class ModularServerSystem : EntitySystem
{
    [Dependency] private SharedContainerSystem _containers = default!;
    [Dependency] private SharedPowerReceiverSystem _power = default!;
    [Dependency] private SharedAudioSystem _audio = default!;
    [Dependency] private SharedAppearanceSystem _appearance = default!;
    [Dependency] private IResourceManager _resources = default!;
    [Dependency] private IGameTiming _timing = default!;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<ModularServerComponent, MapInitEvent>(OnMapInit, after: [typeof(ConstructionSystem)]);
        SubscribeLocalEvent<ModularServerComponent, ModularTogglePowerEvent>(OnToggle);
        SubscribeLocalEvent<ModularServerComponent, PowerChangedEvent>(OnPowerChanged);
        SubscribeLocalEvent<ModularServerComponent, AnchorStateChangedEvent>(OnAnchorChanged);
        SubscribeLocalEvent<ModularServerComponent, ComponentShutdown>(OnServerShutdown);
        SubscribeLocalEvent<ModularServerComponent, EntInsertedIntoContainerMessage>(OnInserted);
        SubscribeLocalEvent<ModularServerComponent, EntRemovedFromContainerMessage>(OnRemoved);
        SubscribeLocalEvent<ModularServerRuntimeComponent, ComponentShutdown>(OnRuntimeShutdown);
        SubscribeLocalEvent<ModularMotherboardComponent, EntInsertedIntoContainerMessage>(OnBoardInserted);
        SubscribeLocalEvent<ModularMotherboardComponent, EntRemovedFromContainerMessage>(OnBoardRemoved);
    }

    private EntityUid? Slot(EntityUid uid, string name)
    {
        return _containers.TryGetContainer(uid, name, out var container) && container.ContainedEntities.Count == 1
            ? container.ContainedEntities[0] : null;
    }

    private bool Create(EntityUid uid, ModularServerComponent server, ModularServerRuntimeComponent runtime)
    {
        if (!_containers.TryGetContainer(uid, server.MotherboardContainer, out var parts))
            return false;
        foreach (var entity in parts.ContainedEntities)
        {
            if (!TryComp<ModularMotherboardComponent>(entity, out var board))
                continue;
            if (Slot(entity, board.CpuSlot) is not { } cpuEntity || !TryComp<ModularCpuComponent>(cpuEntity, out var cpu)
                || cpu.ClockRate == 0 || string.IsNullOrEmpty(cpu.BootRom.CanonPath))
                return false;
            ulong memory = 0;
            foreach (var name in board.MemorySlots.Distinct())
                if (Slot(entity, name) is { } module && TryComp<ModularMemoryComponent>(module, out var ram))
                    memory += ram.Capacity;
            if (memory == 0 || memory > 0xfffff000 || !_resources.TryContentFileRead(cpu.BootRom, out var stream))
                return false;
            byte[] rom;
            using (stream)
            using (var buffer = new MemoryStream())
            {
                stream.CopyTo(buffer);
                rom = buffer.ToArray();
            }
            if ((ulong)rom.Length > memory)
                return false;
            var devices = new List<DeviceAttachment>();
            for (var i = 0; i < server.DiskSlots.Count; ++i)
                if (Slot(uid, server.DiskSlots[i]) is { } diskEntity && TryComp<ModularDiskComponent>(diskEntity, out var disk)
                    && disk.Data is { } data)
                    devices.Add(new DeviceAttachment(DiskPort(i), new DiskDevice(data)));
            var configure = new ConfigureComputerHardwareEvent(devices);
            RaiseLocalEvent(uid, ref configure);
            var hardware = new HardwareConfiguration {
                Cpu = new CpuConfiguration { BootRom = rom, ClockRate = cpu.ClockRate },
                MemoryBytes = (uint)memory,
                Devices = devices
            };
            runtime.Machine = new global::Spartan.Machine(hardware);
            runtime.Motherboard = entity;
            runtime.PendingCycles = 0;
            return true;
        }
        return false;
    }

    private static uint DiskPort(int index) => index == 0 ? 1u : (uint)index + 4;

    private void OnMapInit(EntityUid uid, ModularServerComponent server, MapInitEvent args)
    {
        server.PoweredOn = false;
        Dirty(uid, server);
        _appearance.SetData(uid, ModularServerVisuals.Powered, false);
        var runtime = EnsureComp<ModularServerRuntimeComponent>(uid);
        try { if (runtime.Machine == null) Create(uid, server, runtime); }
        catch (Exception error) { Fail(uid, runtime, error); }
    }

    private void OnToggle(EntityUid uid, ModularServerComponent server, ref ModularTogglePowerEvent args)
    {
        var runtime = EnsureComp<ModularServerRuntimeComponent>(uid);
        if (server.PoweredOn) { Stop(uid, runtime); return; }
        if (!_power.IsPowered(uid) || !Transform(uid).Anchored)
            return;
        try
        {
            if (runtime.Machine == null && !Create(uid, server, runtime))
                return;
            var result = runtime.Machine!.Step();
            if (result.state.mode != 3 || result.state.pc == 0)
            {
                Stop(uid, runtime);
                return;
            }
            server.PoweredOn = true;
            Dirty(uid, server);
            _appearance.SetData(uid, ModularServerVisuals.Powered, true);
            _audio.PlayPvs(server.StartupSound, uid);
        }
        catch (Exception error) { Fail(uid, runtime, error); }
    }

    public void Stop(EntityUid uid, ModularServerRuntimeComponent runtime)
    {
        try { runtime.Machine?.Dispose(); }
        catch (Exception error) { Log.Error($"Spartan disposal failed on {uid}: {error}"); }
        finally
        {
            runtime.Machine = null;
            runtime.Motherboard = null;
            runtime.PendingCycles = 0;
            var stopped = new ComputerStoppedEvent();
            RaiseLocalEvent(uid, ref stopped);
            if (TryComp<ModularServerComponent>(uid, out var server))
            {
                server.PoweredOn = false;
                Dirty(uid, server);
                _appearance.SetData(uid, ModularServerVisuals.Powered, false);
            }
        }
    }

    private void Fail(EntityUid uid, ModularServerRuntimeComponent runtime, Exception error)
    {
        Log.Error($"Spartan stopped on {uid}: {error}");
        Stop(uid, runtime);
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);
        var query = EntityQueryEnumerator<ModularServerComponent, ModularServerRuntimeComponent>();
        while (query.MoveNext(out var uid, out var server, out var runtime))
        {
            if (!server.PoweredOn || runtime.Machine is not { } machine)
                continue;
            try
            {
                if (!_power.IsPowered(uid)) { Stop(uid, runtime); continue; }
                machine.SetTime((ulong)(_timing.CurTime.TotalSeconds * 1_000_000));
                runtime.PendingCycles = Math.Min(1_000_000, runtime.PendingCycles + machine.Configuration.Cpu.ClockRate * (double)frameTime);
                var budget = (uint)runtime.PendingCycles;
                if (budget == 0) continue;
                var result = machine.Run(budget);
                runtime.PendingCycles -= result.steps;
                if (result.sleeping != 0) runtime.PendingCycles = 0;
            }
            catch (Exception error) { Fail(uid, runtime, error); }
        }
    }

    private void OnAnchorChanged(EntityUid uid, ModularServerComponent server, ref AnchorStateChangedEvent args)
    {
        if (!args.Anchored && TryComp<ModularServerRuntimeComponent>(uid, out var runtime)) Stop(uid, runtime);
    }

    private void OnPowerChanged(EntityUid uid, ModularServerComponent server, ref PowerChangedEvent args)
    {
        if (!args.Powered && TryComp<ModularServerRuntimeComponent>(uid, out var runtime)) Stop(uid, runtime);
    }

    private void OnServerShutdown(EntityUid uid, ModularServerComponent server, ComponentShutdown args)
    {
        if (TryComp<ModularServerRuntimeComponent>(uid, out var runtime)) Stop(uid, runtime);
    }

    private void OnRuntimeShutdown(EntityUid uid, ModularServerRuntimeComponent runtime, ComponentShutdown args) => Stop(uid, runtime);

    private void OnInserted(EntityUid uid, ModularServerComponent server, EntInsertedIntoContainerMessage args)
    {
        if (args.Container.ID == server.MotherboardContainer && HasComp<ModularMotherboardComponent>(args.Entity))
        {
            var created = EnsureComp<ModularServerRuntimeComponent>(uid);
            try { if (created.Machine == null) Create(uid, server, created); }
            catch (Exception error) { Fail(uid, created, error); }
            return;
        }
        var index = server.DiskSlots.IndexOf(args.Container.ID);
        if (index < 0 || !TryComp<ModularServerRuntimeComponent>(uid, out var runtime) || runtime.Machine == null)
            return;
        if (!TryComp<ModularDiskComponent>(args.Entity, out var disk) || disk.Data is not { } data)
            return;
        try { runtime.Machine.Attach(DiskPort(index), new DiskDevice(data)); }
        catch (Exception error) { Fail(uid, runtime, error); }
    }

    private void OnRemoved(EntityUid uid, ModularServerComponent server, EntRemovedFromContainerMessage args)
    {
        if (!TryComp<ModularServerRuntimeComponent>(uid, out var runtime)) return;
        if (args.Entity == runtime.Motherboard) { Stop(uid, runtime); return; }
        var index = server.DiskSlots.IndexOf(args.Container.ID);
        if (index < 0 || runtime.Machine == null) return;
        try { runtime.Machine.Detach(DiskPort(index)); }
        catch (SpartanException error) when (error.Code == -6) { }
        catch (Exception error) { Fail(uid, runtime, error); }
    }

    private void BoardChanged(EntityUid board)
    {
        var query = EntityQueryEnumerator<ModularServerRuntimeComponent>();
        while (query.MoveNext(out var uid, out var runtime))
            if (runtime.Motherboard == board) Stop(uid, runtime);
    }

    private void OnBoardInserted(EntityUid uid, ModularMotherboardComponent board, EntInsertedIntoContainerMessage args) => BoardChanged(uid);
    private void OnBoardRemoved(EntityUid uid, ModularMotherboardComponent board, EntRemovedFromContainerMessage args) => BoardChanged(uid);

    public override void Shutdown()
    {
        var query = EntityQueryEnumerator<ModularServerRuntimeComponent>();
        while (query.MoveNext(out var uid, out var runtime)) Stop(uid, runtime);
        base.Shutdown();
    }
}
