using Godot;

namespace SkyPatrol;

// Fundo em nós: TextureRect com gradiente (irmão deste nó) + estrelas e bancos de nuvem
// desenhados por cima. Mesma receita do original (LCG seed 1607, hash-noise).
public partial class Starfield : Node2D
{
    private struct Star { public float X, Y, Size, Brightness, Speed; }

    [Export] public bool Attract = false;

    private Star[] _stars = System.Array.Empty<Star>();
    private float _t;
    private Vector2 _size;

    public override void _Ready()
    {
        _size = GetViewportRect().Size;
        BuildStars();
        GetViewport().SizeChanged += OnResized;
    }

    private void OnResized()
    {
        _size = GetViewportRect().Size;
        BuildStars();
    }

    private void BuildStars()
    {
        // randomSource(1607) do original.
        uint seed = 1607;
        float Next() { seed = 1664525u * seed + 1013904223u; return seed / 4294967296f; }
        _stars = new Star[240];
        for (int i = 0; i < _stars.Length; i++)
        {
            _stars[i] = new Star
            {
                X = Next(), Y = Next(),
                Size = 1f + (Next() > 0.87f ? 1f : 0f),
                Brightness = Next(),
                Speed = 6f + Next() * 19f,
            };
        }
    }

    public void ResetClock() => _t = 0f;

    public override void _Process(double delta)
    {
        // No menu as estrelas ficam paradas (Attract), como no original.
        if (!Attract) _t += (float)delta;
        QueueRedraw();
    }

    public override void _Draw()
    {
        _size = GetViewportRect().Size;
        float t = _t;

        foreach (var s in _stars)
        {
            float y = Mathf.PosMod(s.Y * _size.Y + t * s.Speed, _size.Y);
            Color c = s.Brightness < 0.4f ? new Color("#8794ae")
                    : s.Brightness < 0.8f ? new Color("#c2c4c1")
                    : new Color("#f8e7bd");
            c.A = (Attract ? 0.55f : 0.45f) + 0.37f * s.Brightness;
            DrawRect(new Rect2(Mathf.Round(s.X * _size.X), Mathf.Round(y), s.Size * 1.3f, s.Size * 1.3f), c);
        }

        DrawCloudRow(0, 5f, 0.80f, new[] { "#202a4a", "#283752", "#344462", "#455471" }, t);
        DrawCloudRow(1, 7f, 0.873f, new[] { "#273957", "#344965", "#445773", "#596a82" }, t);
        DrawCloudRow(2, 9f, 0.946f, new[] { "#354863", "#49617a", "#60788c", "#809498" }, t);
    }

    private void DrawCloudRow(int row, float cell, float horizonFactor, string[] colors, float t)
    {
        float horizon = _size.Y * horizonFactor;
        float shift = t * (0.5f + row * 0.3f);
        float bottom = _size.Y + 5f;
        Color[] cols = new Color[colors.Length];
        for (int i = 0; i < colors.Length; i++) cols[i] = new Color(colors[i]);

        for (float x = 0; x < _size.X + cell; x += cell)
        {
            float a = Noise((x + shift) / (91f - row * 11f), 11f + row);
            float b = Noise((x + shift) / 40f, 7f + row);
            float top = Mathf.Floor((horizon - (a * a * 62f + b * 18f)) / cell) * cell;
            for (int level = 0; level < cols.Length; level++)
            {
                float y = top + cell * (cols.Length - 1 - level) * 1.6f;
                float hgt = level == 0 ? bottom - y : cell * 1.8f;
                Color c = cols[level];
                c.A = 0.62f;
                DrawRect(new Rect2(x, y, cell + 0.4f, hgt), c);
            }
        }
    }

    // Hash-noise determinístico, igual ao do original.
    private static float Noise(float x, float y)
    {
        static float Node(int a, int b)
        {
            int n = (a ^ 811) * 374761393 + (b ^ 227) * 668265263;
            return (((n ^ (n >> 13) * 1274126177) >> 14) & 8191) / 8191f;
        }
        int ax = Mathf.FloorToInt(x), ay = Mathf.FloorToInt(y);
        float sx = x - ax, sy = y - ay;
        float u = sx * sx * (3f - 2f * sx), v = sy * sy * (3f - 2f * sy);
        float a1 = Node(ax, ay) * (1f - u) + Node(ax + 1, ay) * u;
        float b1 = Node(ax, ay + 1) * (1f - u) + Node(ax + 1, ay + 1) * u;
        return a1 * (1f - v) + b1 * v;
    }
}
