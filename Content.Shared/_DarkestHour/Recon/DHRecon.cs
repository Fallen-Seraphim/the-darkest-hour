using System.Numerics;
using Content.Shared.DoAfter;
using Robust.Shared.GameStates;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;

namespace Content.Shared._DarkestHour.Recon;

// Разведка и маскировка «Штурма». Переработка 2026-12-03 (claude/scan-camo-design.md): пост РЭР вместо глобального
// скана, генератор маскировочного поля вместо сети, карманный сканер вместо детектора движения, модуль маскировки
// брони вместо маскхалатов. Здесь — общее: скрытые от приборов и цели скана; остальное — DHScan.cs.

/// <summary>
/// Объект скрыт от приборов (решение автора 2026-12-03): маскировочным полем генератора или модулем маскировки брони.
/// Его не видят сканы, РЛС, карманные сканеры и тактическая карта противника; глазами — мерцающий полупрозрачный
/// силуэт, вблизи заметен; сверху (пилот, челнок) — не виден совсем. Ставит и снимает DHConcealmentSystem.
/// </summary>
[RegisterComponent, NetworkedComponent]
public sealed partial class DHCamoHiddenComponent : Component;

/// <summary>Что за объект для скана (подпись контакта).</summary>
[Serializable, NetSerializable]
public enum DHScanTargetKind : byte
{
    AntiOrbital,
    Base,
    Mortar,
    FieldGun,
    Vehicle,
    AntiAir,
}

/// <summary>Объект, который видят сканы РЭР (кроме пехоты: её видно по бойцам).</summary>
[RegisterComponent]
public sealed partial class DHScanTargetComponent : Component
{
    [DataField(required: true)]
    public DHScanTargetKind Kind;

    /// <summary>Чей объект. Не задан — берётся сторона техники (DHVehicle) или того, кто развернул (миномёт).</summary>
    [DataField]
    public Content.Shared._DarkestHour.Assault.DHAssaultFaction? Faction;

    /// <summary>Виден всегда, даже в маскировочном поле (база, бункер ПКО).</summary>
    [DataField]
    public bool AlwaysVisible;
}
