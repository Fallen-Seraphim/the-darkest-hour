using Content.Shared.Actions;
using Content.Shared.Trigger.Components.Effects;
using Robust.Shared.Audio;
using Robust.Shared.GameStates;
using Robust.Shared.Prototypes;

namespace Content.Shared._DarkestHour.Weapons.Ranged.Grenades;

// Гранаты сторон (решение автора 2026-12-04, по образцу RuCM/RMC-14): ручная 30-мм граната универсальная — её
// бросают рукой или заряжают в подствольник (CartridgeAmmo с deleteOnSpawn, снаряд с теми же эффектами); 40-мм
// выстрелы для гранатомётов; обе рвутся на дальности клика или при попадании. Снаряд гранаты взводится после ArmDistance: ближе —
// не рвётся (осечка). Код — DHGrenadeShellSystem, DHUnderbarrelSystem (сервер).

/// <summary>Летящая граната (из подствольника или гранатомёта): взведение, подрыв в воздухе, подрыв при попадании.</summary>
[RegisterComponent]
public sealed partial class DHGrenadeShellComponent : Component
{
    /// <summary>Ближе этого от дула граната не взводится: попадание — осечка.</summary>
    [DataField]
    public float ArmDistance = 2.5f;

    /// <summary>Дальше этого граната рвётся сама (или падает).</summary>
    [DataField]
    public float MaxRange = 24f;

    /// <summary>
    /// Где рвануть: дальность клика (задают гранатомёт и подствольник). 30-мм граната падает и рвётся в точке
    /// прицеливания, 40-мм — рвётся над ней; раньше — если попала во что-то.
    /// </summary>
    [ViewVariables]
    public float? BurstDistance;

    [ViewVariables]
    public System.Numerics.Vector2? Origin;

    [ViewVariables]
    public bool Done;
}

/// <summary>Гранатомёт: передаёт выстрелу дальность клика для подрыва в воздухе.</summary>
[RegisterComponent]
public sealed partial class DHGrenadeLauncherComponent : Component
{
    [DataField]
    public float MaxRange = 24f;
}

/// <summary>
/// Подствольный гранатомёт — обвес в слот рукояти. Граната вставляется в временный слот оружия
/// (ESGunTemporaryItemSlotAttachment, <see cref="Slot"/>); выстрел — действием по точке.
/// </summary>
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class DHUnderbarrelComponent : Component
{
    [DataField]
    public EntProtoId Action = "DHActionUnderbarrelFire";

    [DataField, AutoNetworkedField]
    public EntityUid? ActionEntity;

    /// <summary>Временный слот оружия, куда вставляют гранату.</summary>
    [DataField]
    public string Slot = "dh_underbarrel";

    [DataField]
    public float Speed = 16f;

    [DataField]
    public float MaxRange = 20f;

    [DataField]
    public SoundSpecifier Sound = new SoundPathSpecifier("/Audio/Weapons/Guns/Gunshots/grenade_launcher.ogg");
}

public sealed partial class DHUnderbarrelFireEvent : WorldTargetActionEvent;

/// <summary>Ручная ПТ-граната: при срабатывании бьёт ближайшую технику кумулятивной струёй (снаряд с DHAntiArmor).</summary>
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class DHAntiArmorJetOnTriggerComponent : BaseXOnTriggerComponent
{
    [DataField(required: true), AutoNetworkedField]
    public EntProtoId Jet;

    [DataField, AutoNetworkedField]
    public float Range = 1.5f;
}
