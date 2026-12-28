using System.Numerics;
using Content.Shared._DarkestHour.Overwatch;
using Robust.Client.Graphics;

namespace Content.Client._DarkestHour.TacticalMap;

internal enum InkTool { Pan, Pen, Line, Text }

public sealed partial class DHTacticalMapControl
{
    internal static readonly Color[] InkColors =
    [
        Color.FromHex("#E3A440"), Color.FromHex("#7CF0A0"), Color.FromHex("#8FA6C8"),
        Color.FromHex("#F07860"), Color.FromHex("#E8E2D4"), Color.FromHex("#6B8CFF"),
    ];

    internal InkTool Tool;
    internal byte InkColor;
    internal string Caption = "";
    internal List<DHTacticalMark> Published = new();
    internal List<DHTacticalMark> Draft = new();
    internal Action? InkChanged;
    private Vector2? _stroke;
    private Vector2 _cursor;
    private int _strokeIndex;
    internal readonly Stack<int> Undo = new();

    internal void CancelStroke()
    {
        _dragging = false;
        _stroke = null;
    }

    private Vector2 InkPosition(Vector2 pixel)
    {
        var world = FromPixel(pixel);
        if (_terrain.Get(SelectedMap()) is not { } layer)
            return world;
        return Vector2.Clamp(world, new Vector2(layer.Left,layer.Bottom),
            new Vector2(layer.Left + layer.Width, layer.Bottom + layer.Height));
    }

    private void BeginInk(Vector2 pixel)
    {
        if (_terrain.Get(SelectedMap()) == null || Draft.Count >= 256 || _stroke != null)
            return;
        _cursor = InkPosition(pixel);
        _strokeIndex = Draft.Count;
        if (Tool == InkTool.Text)
        {
            var text = Caption.Trim();
            if (text.Length == 0) return;
            Undo.Push(_strokeIndex);
            Draft.Add(new(_cursor, _cursor, InkColor, text[..Math.Min(text.Length,32)]));
            InkChanged?.Invoke();
            return;
        }
        _stroke = _cursor;
    }

    private void MoveInk(Vector2 pixel)
    {
        _cursor = InkPosition(pixel);
        if (Tool != InkTool.Pen || _stroke is not { } last || Draft.Count >= 256 ||
            Vector2.Distance(last, _cursor) * _zoom < 5f) return;
        AddSegment(last);
        _stroke = _cursor;
    }

    private void AddSegment(Vector2 start)
    {
        if (Draft.Count == _strokeIndex)
            Undo.Push(_strokeIndex);
        Draft.Add(new(start, _cursor, InkColor, ""));
        InkChanged?.Invoke();
    }

    private void EndInk(Vector2 pixel)
    {
        if (_stroke is not { } last || _zoom <= 0) { CancelStroke(); return; }
        _cursor = InkPosition(pixel);
        if (Draft.Count < 256 && (last != _cursor || Draft.Count == _strokeIndex))
            AddSegment(last);
        CancelStroke();
    }

    private void DrawInk(DrawingHandleScreen handle)
    {
        foreach (var mark in Published) Paint(mark, 1f);
        foreach (var mark in Draft) Paint(mark, .72f);
        if (_stroke is { } start)
            Paint(new(start, _cursor, InkColor, ""), .6f);

        void Paint(DHTacticalMark mark, float alpha)
        {
            var color = InkColors[mark.Color].WithAlpha(alpha);
            var a = ToPixel(mark.Start);
            var b = ToPixel(mark.End);
            if (mark.Label.Length != 0)
            {
                handle.DrawString(_font, a + Vector2.One, mark.Label, Color.Black);
                handle.DrawString(_font, a, mark.Label, color);
            }
            else if (Vector2.DistanceSquared(a,b) < .01f)
                handle.DrawCircle(a, 3f, color);
            else
            {
                var normal = Vector2.Normalize(new Vector2(a.Y-b.Y, b.X-a.X));
                handle.DrawLine(a,b,color);
                handle.DrawLine(a+normal,b+normal,color);
                handle.DrawLine(a-normal,b-normal,color);
            }
        }
    }
}
