using Content.Server._DarkestHour.Recon;
using Content.Shared._DarkestHour.Clothing.ModularArmor;
using Content.Shared.Mobs.Systems;
using Content.Shared.Popups;
using Robust.Shared.Physics.Components;
using Robust.Shared.Timing;

namespace Content.Server._DarkestHour.Clothing.ModularArmor;

/// <summary>
/// Модуль маскировки брони (решение автора 2026-12-03; снайперы и разведка, вместо маскхалатов): пока включён и в
/// запасе что-то есть, носитель скрыт от приборов (<see cref="DHCamoCloakedComponent"/>, глазами — мерцающий силуэт).
/// Запас ~3 минуты: стоя тает медленно, шагом — втрое быстрее, бег срывает маскировку; выключенный восполняется.
/// Выстрел раскрывает на ~5 с (DHConcealmentSystem).
/// </summary>
public sealed partial class DHCamoModuleSystem : EntitySystem
{
    [Dependency] private DHModularArmorSystem _armor = default!;
    [Dependency] private MobStateSystem _mobState = default!;
    [Dependency] private SharedPopupSystem _popup = default!;
    [Dependency] private IGameTiming _timing = default!;

    /// <summary>Шагом запас тает во столько раз быстрее, чем стоя.</summary>
    private const float WalkDrain = 3f;

    /// <summary>Скорость, с которой носитель идёт (а не стоит), м/с.</summary>
    private const float WalkSpeed = 0.3f;

    /// <summary>Скорость бега: маскировка срывается, м/с.</summary>
    private const float RunSpeed = 3.3f;

    private static readonly TimeSpan Interval = TimeSpan.FromSeconds(0.25);
    private TimeSpan _nextUpdate;
    private TimeSpan _nextDirty;

    private readonly List<EntityUid> _stale = new();

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        var now = _timing.CurTime;
        if (now < _nextUpdate)
            return;

        _nextUpdate = now + Interval;
        var seconds = (float) Interval.TotalSeconds;
        var dirty = now >= _nextDirty;
        if (dirty)
            _nextDirty = now + TimeSpan.FromSeconds(1);

        var query = EntityQueryEnumerator<DHArmorSpecialComponent>();
        while (query.MoveNext(out var module, out var special))
        {
            if (special.Kind != DHArmorSpecialKind.Camo)
                continue;

            var wearer = WearerOf(module);
            if (special.Active && wearer is { } user && _mobState.IsAlive(user))
            {
                var speed = TryComp<PhysicsComponent>(user, out var physics) ? physics.LinearVelocity.Length() : 0f;
                if (speed > RunSpeed)
                {
                    _armor.SetLifeSupport((module, special), false);
                    _popup.PopupEntity(Loc.GetString("dh-armor-camo-broken-run"), user, user, PopupType.MediumCaution);
                }
                else
                {
                    special.Reserve = MathF.Max(0f, special.Reserve - seconds * (speed > WalkSpeed ? WalkDrain : 1f));
                    if (special.Reserve <= 0f)
                    {
                        _armor.SetLifeSupport((module, special), false);
                        _popup.PopupEntity(Loc.GetString("dh-armor-camo-depleted"), user, user, PopupType.MediumCaution);
                    }
                }
            }
            else
            {
                if (special.Active)
                    _armor.SetLifeSupport((module, special), false);

                special.Reserve = MathF.Min(special.MaxReserve, special.Reserve + special.Recharge * seconds);
            }

            if (dirty)
                Dirty(module, special);

            if (special.Active && wearer is { } hidden)
                EnsureComp<DHCamoCloakedComponent>(hidden);
        }

        // Метка маскировки — только на носителе включённого модуля.
        _stale.Clear();
        var cloaked = EntityQueryEnumerator<DHCamoCloakedComponent>();
        while (cloaked.MoveNext(out var uid, out _))
        {
            if (!WearsActiveCamo(uid))
                _stale.Add(uid);
        }

        foreach (var uid in _stale)
        {
            RemComp<DHCamoCloakedComponent>(uid);
        }
    }

    private bool WearsActiveCamo(EntityUid uid)
    {
        var query = EntityQueryEnumerator<DHArmorSpecialComponent>();
        while (query.MoveNext(out var module, out var special))
        {
            if (special.Kind == DHArmorSpecialKind.Camo && special.Active && WearerOf(module) == uid)
                return true;
        }

        return false;
    }

    /// <summary>Носитель брони, в слоте спецсистемы которой стоит модуль.</summary>
    private EntityUid? WearerOf(EntityUid module)
    {
        var suit = Transform(module).ParentUid;
        if (!HasComp<DHModularArmorComponent>(suit) || !_armor.IsSpecialOf(suit, module))
            return null;

        return _armor.GetWearer(suit);
    }
}
