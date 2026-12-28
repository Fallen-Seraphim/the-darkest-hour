using Content.Shared._DarkestHour.Stains;
using Robust.Client.GameObjects;
using Robust.Client.Graphics;
using Robust.Client.Player;
using Robust.Shared.Enums;
using Robust.Shared.Prototypes;

namespace Content.Client._DarkestHour.Stains;

public sealed partial class DHHelmetBloodSystem : EntitySystem
{
    [Dependency] private IOverlayManager _overlays = default!;
    [Dependency] private IPlayerManager _player = default!;
    [Dependency] private DHItemStainSystem _stains = default!;

    private DHHelmetBloodOverlay _overlay = default!;

    public override void Initialize()
    {
        base.Initialize();
        _overlay = new DHHelmetBloodOverlay();
        _overlays.AddOverlay(_overlay);
    }

    public override void Shutdown()
    {
        _overlays.RemoveOverlay(_overlay);
        base.Shutdown();
    }

    public override void FrameUpdate(float frameTime)
    {
        var local = _player.LocalEntity;
        if (_overlay.Wearer != local)
        {
            _overlay.Wearer = local;
            _overlay.Strength = 0;
        }

        var active = local is { } uid && _stains.HasBloodyHelmet(uid);
        _overlay.Strength = Math.Clamp(_overlay.Strength + frameTime * (active ? 1.4f : -3f), 0f, 1f);
        _overlay.Age = _overlay.Strength > 0 ? _overlay.Age + frameTime : 0;
    }
}

public sealed partial class DHHelmetBloodOverlay : Overlay
{
    private static readonly ProtoId<ShaderPrototype> ShaderId = "DHHelmetBlood";
    [Dependency] private IEntityManager _entities = default!;
    [Dependency] private IPrototypeManager _prototypes = default!;
    private readonly ShaderInstance _shader;
    public override OverlaySpace Space => OverlaySpace.ScreenSpace;
    public EntityUid? Wearer;
    public float Strength;
    public float Age;

    public DHHelmetBloodOverlay()
    {
        IoCManager.InjectDependencies(this);
        _shader = _prototypes.Index(ShaderId).InstanceUnique();
    }

    protected override bool BeforeDraw(in OverlayDrawArgs args) =>
        Strength > 0 && _entities.TryGetComponent(Wearer, out EyeComponent? eye) &&
        args.Viewport.Eye == eye.Eye;

    protected override void Draw(in OverlayDrawArgs args)
    {
        var bounds = args.ViewportBounds;
        _shader.SetParameter("strength", Strength);
        _shader.SetParameter("age", Age);
        _shader.SetParameter("aspect", (float) bounds.Width / Math.Max(1, bounds.Height));
        var handle = args.ScreenHandle;
        handle.UseShader(_shader);
        handle.DrawTextureRect(Texture.White, bounds);
        handle.UseShader(null);
    }
}
