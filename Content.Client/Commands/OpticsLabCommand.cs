#if DEBUG
using System.IO;
using System.Linq;
using Robust.Client.GameObjects;
using System.Numerics;
using Robust.Client;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;
using Robust.Client.UserInterface.CustomControls;
using Robust.Shared.Console;
using Robust.Shared.ContentPack;
using Robust.Shared.EntitySerialization.Systems;
using Robust.Shared.Graphics;
using Robust.Shared.Map;
using Robust.Shared.Timing;
using Robust.Shared.Utility;
using SixLabors.ImageSharp;

namespace Content.Client.Commands;

public sealed partial class OpticsLabCommand : IConsoleCommand
{
    [Dependency] private IBaseClient _client = default!;
    [Dependency] private IEntityManager _entities = default!;
    [Dependency] private IUserInterfaceManager _ui = default!;
    public string Command => "tdhoptics";
    public string Description => "Offline TDH rendering test";
    public string Help => "tdhoptics [field]";

    public void Execute(IConsoleShell shell, string argStr, string[] args)
    {
        if (_client.RunLevel != ClientRunLevel.Initialize)
            return;

        _client.StartSinglePlayer();
        if (!_entities.System<MapLoaderSystem>().TryLoadMap(new ResPath("/Maps/Test/tdh_optics.yml"), out var map, out _))
        {
            _client.StopSinglePlayer();
            return;
        }

        _entities.System<SharedMapSystem>().InitializeMap(map.Value.Comp.MapId);
        // Offline map deserialization can leave client-only sprite layers empty.
        var sprites = _entities.System<SpriteSystem>();
        var query = _entities.AllEntityQueryEnumerator<SpriteComponent, MetaDataComponent>();
        while (query.MoveNext(out var uid, out var sprite, out var meta))
        {
            if (!sprite.AllLayers.Any() && meta.EntityPrototype is { } proto &&
                proto.ID.StartsWith("TDHOptics", StringComparison.Ordinal) &&
                proto.Components["Sprite"].Component is SpriteComponent source)
                sprites.CopySprite((EntityUid.Invalid, source), (uid, sprite));
        }

        var field = args is ["field"];
        if (field)
            ShowFieldKit(map.Value.Comp.MapId, sprites);
        var view = new LabView(map.Value.Comp.MapId, field);
        _ui.StateRoot.AddChild(view);
        LayoutContainer.SetAnchorPreset(view, LayoutContainer.LayoutPreset.Wide);
    }

    private void ShowFieldKit(MapId map, SpriteSystem sprites)
    {
        var query = _entities.AllEntityQueryEnumerator<SpriteComponent, MetaDataComponent>();
        while (query.MoveNext(out var uid, out var sprite, out var meta))
        {
            if (meta.EntityPrototype?.ID is "TDHOpticsMarine32" or "TDHOpticsMarine64" or "TDHOpticsHybrid64"
                or "TDHOpticsKit32" or "TDHOpticsKit64")
                sprites.SetVisible((uid, sprite), false);
        }

        string[] factions = ["imp", "rep", "onk"];
        string[] guns = ["ir17", "rmar_as_m15_18", "sr1"];
        for (var row = 0; row < 3; row++)
        for (var column = 0; column < 8; column++)
        {
            var faction = factions[row];
            var gun = guns[row];
            var x = 1.65f + column % 4 * 1.22f + (column >= 4 ? 9 : 0);
            var uid = _entities.SpawnEntity(null, new MapCoordinates(x, 5f - row * 1.5f, map));
            var sprite = _entities.EnsureComponent<SpriteComponent>(uid);
            sprite.EnableDirectionOverride = true;
            sprite.DirectionOverride = column switch
            {
                4 => Direction.North,
                5 => Direction.East,
                6 => Direction.West,
                _ => Direction.South
            };
            void Add(string path, string state, bool glow = false)
            {
                sprites.AddLayer((uid, sprite), new PrototypeLayerData
                {
                    RsiPath = $"_DarkestHour/{path}.rsi",
                    State = state,
                    Shader = glow ? "unshaded" : null
                }, null);
            }

            if (column == 7)
            {
                Add($"Objects/Weapons/Guns/{gun}", "icon");
                continue;
            }

            foreach (var part in new[] {"l_leg", "r_leg", "l_foot", "r_foot", "torso", "l_arm", "r_arm", "l_hand", "r_hand", "head"})
                Add("Mobs/Human/parts", part is "torso" or "head" ? part + (column == 1 ? "_f" : "_m") : part);
            sprites.AddLayer((uid, sprite), new PrototypeLayerData
            {
                RsiPath = "Mobs/Customization/eyes.rsi",
                State = "eyes",
                Color = Robust.Shared.Maths.Color.FromHex("#547481")
            }, null);
            Add($"Clothing/FieldKit/{faction}/uniformfatigues", "equipped-INNERCLOTHING");
            if (column == 0)
                continue;
            var armor = $"Clothing/OuterClothing/ModularArmor/MB4/{faction}_mb4";
            Add(armor, "equipped-OUTERCLOTHING");
            if (column == 1)
                continue;
            foreach (var part in new[] {"torso", "arm_left", "arm_right", "leg_left", "leg_right"})
                Add(armor, part);
            var helmet = $"Clothing/Head/ModularArmor/MB4/{faction}_mb4_helmet";
            Add(helmet, "equipped-head");
            Add(helmet, "equipped-head-unshaded", true);
            if (column != 2)
                Add($"Objects/Weapons/Guns/{gun}_inhands", "wielded-inhand-right");
        }
    }

    private sealed partial class LabView(MapId mapId, bool field) : ViewportContainer
    {
        private readonly Robust.Shared.Graphics.Eye _eye = new() { DrawFov = false };
        private float _elapsed;
        private int _frames;
        private int _phase;
        protected override void FrameUpdate(FrameEventArgs args)
        {
            base.FrameUpdate(args);
            if (Viewport == null || PixelSize.X < 100)
                return;
            Viewport.Eye = _eye;
            // Overview, then 32 / 64 / 64 / 32 to reduce warm-up bias.
            var center = _phase switch { 1 or 4 => 3.5f, 2 or 3 => 12.5f, _ => 8f };
            _eye.Position = new MapCoordinates(center, 3.5f, mapId);
            _eye.Zoom = new Vector2(1f / Math.Max(1, Math.Min(PixelSize.X / (_phase is >= 1 and <= 4 ? 256 : 512), PixelSize.Y / (_phase is >= 1 and <= 4 ? 180 : 256))));
            if (_phase >= 5)
                return;
            _elapsed += args.DeltaSeconds;
            if (_elapsed < 2)
                return;
            if (_frames == 0)
                _elapsed = 2;
            _frames++;
            if (_elapsed < 7)
                return;
            var phase = _phase++;
            Robust.Shared.Log.Logger.GetSawmill("optics").Info($"TDH optics {phase} {PixelSize} {(_frames - 1) / (_elapsed - 2):F1} FPS");
            _elapsed = 0;
            _frames = 0;
            if (phase > 2)
                return;

            Viewport.RenderTarget.CopyPixelsToMemory<SixLabors.ImageSharp.PixelFormats.Rgba32>(image =>
            {
                var files = IoCManager.Resolve<IResourceManager>().UserData;
                using var file = files.Open(new ResPath(field ? $"/tdh-field-{phase}.png" : $"/tdh-optics-{phase}.png"), FileMode.Create, FileAccess.Write, FileShare.None);
                image.SaveAsPng(file);
                image.Dispose();
            });
        }
    }
}
#endif
