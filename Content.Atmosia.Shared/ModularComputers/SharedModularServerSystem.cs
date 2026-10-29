using Content.Shared.Verbs;
using Robust.Shared.Audio.Systems;
using Robust.Shared.GameObjects;
using Robust.Shared.IoC;
using Robust.Shared.Localization;

namespace Content.Atmosia.Shared.ModularComputers;

public sealed partial class SharedModularServerSystem : EntitySystem
{
    [Dependency] private SharedAudioSystem _audio = default!;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<ModularServerComponent, GetVerbsEvent<InteractionVerb>>(OnVerbs);
    }

    private void OnVerbs(EntityUid uid, ModularServerComponent component, GetVerbsEvent<InteractionVerb> args)
    {
        if (!args.CanAccess || !args.CanInteract || !args.CanComplexInteract)
            return;
        args.Verbs.Add(new InteractionVerb {
            Text = Loc.GetString("spartan-toggle-power"),
            Act = () => {
                _audio.PlayPredicted(component.ClickSound, uid, args.User);
                var ev = new ModularTogglePowerEvent(args.User);
                RaiseLocalEvent(uid, ref ev);
            }
        });
    }
}
