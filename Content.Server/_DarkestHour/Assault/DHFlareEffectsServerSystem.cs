using System.Numerics;
using Robust.Shared.Map;
using Robust.Shared.Physics.Systems;
using Robust.Shared.Random;

namespace Content.Server._DarkestHour.Assault;

/// <summary>
/// Эффекты ЛТЦ (план осады п. 8, решения автора 2026-11-20): в небе у машины ловушки разлетаются со шлейфом дыма,
/// на поверхности под ней — падают яркими точками и ещё 8–10 с горят на земле. Само действие ЛТЦ (срыв наведения
/// ПВО) — в системах челнока и штурмовика.
/// </summary>
public sealed partial class DHFlareEffectsServerSystem : EntitySystem
{
    [Dependency] private SharedPhysicsSystem _physics = default!;
    [Dependency] private IRobustRandom _random = default!;

    private const string AirProto = "DHFlareAir";
    private const string FallingProto = "DHFlareFalling";

    /// <summary>Залп у машины в небе: ловушки разлетаются от корпуса двумя веерами за бортами.</summary>
    public void AirBurst(MapCoordinates center, Vector2 forward, int count = 8)
    {
        for (var i = 0; i < count; i++)
        {
            var lateral = new Vector2(-forward.Y, forward.X);
            var fan = (i / 2 + 1f) / Math.Max(1, count / 2);
            var direction = Vector2.Normalize(lateral * ((i % 2 == 0 ? 1 : -1) * (0.25f + fan))
                - forward * _random.NextFloat(0.65f, 1.15f));
            var flare = Spawn(AirProto, new MapCoordinates(center.Position + direction * 0.8f, center.MapId));
            _physics.SetLinearVelocity(flare, direction * _random.NextFloat(4f, 8f));
        }
    }

    /// <summary>Ловушки падают на поверхность вокруг точки под машиной.</summary>
    public void FallBelow(MapCoordinates center, int count = 6, float spread = 7f)
    {
        for (var i = 0; i < count; i++)
        {
            var offset = new Vector2(_random.NextFloat(-spread, spread), _random.NextFloat(-spread, spread));
            var flare = Spawn(FallingProto, new MapCoordinates(center.Position + offset, center.MapId));
            _physics.SetLinearVelocity(flare, _random.NextAngle().ToVec() * _random.NextFloat(0.3f, 1.2f));
        }
    }
}
