using System.Linq;
using System.Numerics;
using Content.Client._DarkestHour.UI;
using Robust.Shared.Localization;
using Content.Shared._DarkestHour.Shuttles.Rift;
using Robust.Client.Graphics;
using Robust.Client.ResourceManagement;
using Robust.Shared.Utility;
using Robust.Client.UserInterface;
using Robust.Shared.Input;
using Robust.Shared.Prototypes;

namespace Content.Client._DarkestHour.Lobby;

public sealed class DHAtlasGlobe : Control
{
    private static readonly ProtoId<ShaderPrototype> Shader = "DHAtlasGlobe";
    private ShaderInstance? _shader;
    private DHCelestialBody? _body;
    private Vector2 _rotation;
    private bool _drag;
    private string? _key;
    private readonly Font _label = DHFonts.Terminal(IoCManager.Resolve<IResourceCache>(), 11, true);
    private float ScaleFactor => _key switch
    {
        "earth" => 1.59f,
        "luna" => 1.47f,
        "saturn" or "uranus" or "val18-f" or "val24-2" or "sw632" => 2.03f,
        _ => 1.14f,
    };
    private float _zoom = 1;

    public int Layer { get; set; }
    private string? _terrain;
    private bool _hasAir;
    private Texture? _surface;

    public DHAtlasGlobe()
    {
        MouseFilter = MouseFilterMode.Stop;
        RectClipContent = true;
        HorizontalExpand = VerticalExpand = true;
    }

    public void ShowBody(DHCelestialBody body, string? terrain = null, string? surface = null, bool hasAir = false)
    {
        _shader?.Dispose();
        _shader = null;
        _body = body;
        _terrain = terrain;
        _hasAir = hasAir;
        _surface = null;
        const string prefix = "dh-celestial-";
        var key = body.Name.ToString();
        if (surface == null && key.StartsWith(prefix, StringComparison.Ordinal) &&
            key[prefix.Length..].Contains('-') && !key.Contains("-belt") && !key.Contains("-rock"))
            surface = key[prefix.Length..];

        _key = surface;
        ResetView();
        if (surface != null && IoCManager.Resolve<IResourceCache>().TryGetResource<TextureResource>(
                new ResPath($"/Textures/_DarkestHour/Atlas/{surface}.png"), out var resource))
            _surface = resource.Texture;
    }

    private ShaderInstance CreateShader(DHCelestialBody body)
    {
        var shader = IoCManager.Resolve<IPrototypeManager>().Index(Shader).InstanceUnique();
        shader.SetParameter("atlasScale", ScaleFactor);
        shader.SetParameter("urban", _key is "alpha" or "angels" or "vega" or "balion" or "solaris" ? 1f : 0f);
        shader.SetParameter("earth", _key == "earth" ? 1f : 0f);
        shader.SetParameter("broken", _key == "luna" ? 1f : 0f);
        shader.SetParameter("rings", ScaleFactor > 2 || _key == "earth" ? 1f : 0f);
        shader.SetParameter("tilt", _key == "uranus" ? 1.26f : -0.24f);
        var color = body.Color;
        shader.SetParameter("tint", new Vector3(color.R, color.G, color.B));
        shader.SetParameter("mapped", _surface != null ? 1f : 0f);
        shader.SetParameter("seed", (body.Position.X * 0.001f + body.Position.Y * 0.017f + body.Radius) % 97f);
        shader.SetParameter("giant", body.Kind == DHCelestialKind.GasGiant ? 1f : 0f);
        shader.SetParameter("stellar", body.Kind == DHCelestialKind.Star ? 1f : 0f);
        var terrain = _terrain ?? body.Name.ToString() switch
        {
            "dh-celestial-val18-e" => "sea",
            "dh-celestial-val18-d" => "ocean",
            "dh-celestial-val18-b" => "lava",
            "dh-celestial-val18-g" => "ice",
            var key when key.StartsWith("dh-celestial-val7-") && key != "dh-celestial-val7-a" => "ice",
            var key when key.StartsWith("dh-celestial-val24-3") => "ice",
            _ => "rock",
        };
        shader.SetParameter("lava", terrain == "lava" ? 1f : 0f);
        var air = _hasAir;
        shader.SetParameter("air", air ? 1f : 0f);
        return shader;
    }

    public void ResetView()
    {
        _zoom = 1;
        _rotation = _key switch
        {
            "earth" => new Vector2(-0.88f, 0.96f),
            "angels" => new Vector2(-37, 5) * (MathF.PI / 180),
            "vega" => new Vector2(-1, -8) * (MathF.PI / 180),
            "balion" => new Vector2(-78, -12) * (MathF.PI / 180),
            "solaris" => new Vector2(80, -8) * (MathF.PI / 180),
            _ => Vector2.Zero,
        };
        _drag = false;
    }

    protected override void Draw(DrawingHandleScreen handle)
    {
        if (_body == null)
            return;
        var shader = _shader ??= CreateShader(_body);
        var center = PixelSize / 2f;
        var radius = new Vector2(Math.Min(center.X, center.Y) * _zoom);
        shader.SetParameter("rotation", _rotation);
        shader.SetParameter("layerMode", (float)Layer);
        handle.UseShader(shader);
        handle.DrawTextureRect(_surface ?? Texture.White, new UIBox2(center - radius, center + radius));
        handle.UseShader(null);
        if (Layer is 1 or 2)
            return;

        var occupied = new List<UIBox2>();
        switch (_key)
        {
            case "earth":
                Mark(-74.65f, 40.35f, "dh-earth-acropolis", 1);
                Mark(37.617f, 55.75f, "dh-earth-moscow", -1);
                Mark(-149, 64.5f, "dh-earth-unity", -1);
                break;
            case "vega":
                Mark(-1, -8, "dh-city-new-moscow", 1);
                break;
            case "angels":
                Mark(-37, -5, "dh-city-lost-angels", 1);
                Mark(-36, 13, "dh-city-outlands", -1);
                break;
            case "balion":
                Mark(-82, -11, "dh-city-palace", -1);
                Mark(-74, -13, "dh-city-corrapolis", 1);
                break;
            case "solaris":
                Mark(80, -8, "dh-city-new-sun", 1);
                break;
        }

        void Mark(float longitude, float latitude, string id, int side)
        {
            // Invert the shader's two camera rotations. North is negative screen Y.
            var (sinLon, cosLon) = MathF.SinCos(longitude * MathF.PI / 180 - _rotation.X);
            var (sinLat, cosLat) = MathF.SinCos(latitude * MathF.PI / 180);
            var (sinPitch, cosPitch) = MathF.SinCos(_rotation.Y);
            if (cosLat * cosLon * cosPitch + sinLat * sinPitch < 0.035f)
                return;
            var point = center + new Vector2(cosLat * sinLon, cosLat * cosLon * sinPitch - sinLat * cosPitch)
                * radius.X / ScaleFactor;
            if (point.X < 0 || point.X > PixelWidth || point.Y < 0 || point.Y > PixelHeight)
                return;
            var text = Loc.GetString(id);
            var size = handle.GetDimensions(_label, text, UIScale);
            var ink = Color.FromHex("#FFBF79");
            handle.DrawCircle(point, 4 * UIScale, Color.Black);
            handle.DrawCircle(point, 2.5f * UIScale, ink);
            foreach (var dy in new[] { side, -side, side * 2, -side * 2, side * 3 })
            {
                var pos = new Vector2(Math.Clamp(point.X - size.X / 2, 4, Math.Max(4, PixelWidth - size.X - 4)),
                    point.Y + dy * (size.Y + 7) - size.Y / 2);
                var rect = new UIBox2(pos - new Vector2(3, 2), pos + size + new Vector2(3, 2));
                if (rect.Top < 0 || rect.Bottom > PixelHeight || occupied.Any(b => b.Intersects(rect)))
                    continue;
                occupied.Add(rect);
                handle.DrawLine(point, pos + size / 2, ink);
                handle.DrawRect(rect, Color.FromHex("#111925E0"));
                handle.DrawString(_label, pos, text, UIScale, ink);
                break;
            }
        }
    }

    protected override void KeyBindDown(GUIBoundKeyEventArgs args)
    {
        base.KeyBindDown(args);
        if (args.Function != EngineKeyFunctions.UIClick)
            return;
        _drag = true;
        args.Handle();
    }

    protected override void KeyBindUp(GUIBoundKeyEventArgs args)
    {
        base.KeyBindUp(args);
        if (args.Function == EngineKeyFunctions.UIClick)
            _drag = false;
    }

    protected override void MouseMove(GUIMouseMoveEventArgs args)
    {
        base.MouseMove(args);
        if (!_drag)
            return;
        _rotation -= args.Relative * (2.5f / Math.Max(1f, Math.Min(Width, Height) * _zoom));
        _rotation.Y = Math.Clamp(_rotation.Y, -MathF.PI / 2, MathF.PI / 2);
    }

    protected override void MouseWheel(GUIMouseWheelEventArgs args)
    {
        base.MouseWheel(args);
        _zoom = Math.Clamp(_zoom * MathF.Pow(1.13f, args.Delta.Y), 0.65f, 3f);
        args.Handle();
    }

    protected override void ExitedTree()
    {
        _shader?.Dispose();
        _shader = null;
        base.ExitedTree();
    }
}
