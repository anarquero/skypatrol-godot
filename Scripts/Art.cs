using Godot;
using System.Collections.Generic;

// Os sprites do original são pixel maps (arrays de strings + paleta). Em vez de guardar
// PNGs no repositório, guardamos exatamente os mesmos mapas e montamos a textura na
// memória. Fica fiel ao site e o repo é só texto.
public static class Art
{
    public const string Ship = "ship";
    public const string Drone = "drone";
    public const string Heavy = "heavy";

    private static readonly Dictionary<string, Texture2D> Cache = new();

    private static readonly string[] PlaneRows =
    {
        "............p............",
        "...........ppp...........",
        "...........pWp...........",
        "..........ppWWp..........",
        "..........pWWWp..........",
        "..........pCCWp..........",
        ".........ppCCCWp.........",
        ".........pWCCWWp.........",
        "....p....pWWWWYp....p....",
        "....pp..ppWYYYpWp..pp....",
        "....pYp.ppWYOpWWp.pYp....",
        "...ppYYpppWYOpWWppYYpp...",
        "...pWYYpWpWWOpWWpWYYWp...",
        "..ppWYYpWWWWpWWWWpYYWpp..",
        "..pWWYpWWYYWpWYYWWpYWWp..",
        ".ppWYYpWYOYpppYOYWpYYWpp.",
        ".pWWWYpOOYpppppYOOpYWWWp.",
        "ppYOWWYOOYpDDDpYOOYWWOYpp",
        "pYOOWWYYOppDDDpOYYWWOOOYp",
        "pOOpppppOOpSSSpOOpppppOOp",
        "ppp....ppOpSSSpOpp....ppp",
        "........pppSSSppp........",
        "..........ppppp..........",
        "...........OOO...........",
    };

    private static readonly Dictionary<char, string> PlanePalette = new()
    {
        ['p'] = "#252538", ['W'] = "#fff3cf", ['Y'] = "#ffcf79", ['O'] = "#f67d58",
        ['D'] = "#605470", ['S'] = "#342f4c", ['C'] = "#a4eee1",
    };

    private static readonly string[] DroneRows =
    {
        "....pp...pp....",
        "...pRPp.pPRp...",
        "..pRPPpppPPRp..",
        ".pPRPpWWWpPRPp.",
        "ppPPppWCWppPPpp",
        "pRPWppWCWppWPRp",
        "pRPPPPWWWPPPPRp",
        ".pRPPPPPPPPPRp.",
        "..ppROpppORpp..",
        "...pOp...pOp...",
        "....p.....p....",
    };

    private static readonly Dictionary<char, string> DronePalette = new()
    {
        ['p'] = "#281d3a", ['R'] = "#d65875", ['P'] = "#9d568e", ['W'] = "#f8ade0",
        ['C'] = "#fff2cc", ['O'] = "#ffbf73",
    };

    private static readonly string[] HeavyRows =
    {
        "...pp.............pp...",
        "..pGGp...........pGGp..",
        "..pWGpp...ppp...ppGWp..",
        ".pGWWGp..pWGWp..pGWWGp.",
        "ppGWGGpppGWWWGpppGGWGpp",
        "pGWGGGppGWWCWWGppGGGWWp",
        "pGWGFGppGWCCCWGppGFGWWp",
        "pGFGFFGGGWWCWWGGGFFGFGp",
        ".pPFGFGGGGWWWGGGGFGFPp.",
        ".ppPFFPPGGGGGGGPPFFPpp.",
        "..ppOOppPPFFFPppOOpp...",
        "...pOp..ppppppp..pOp...",
        "....p.............p....",
    };

    private static readonly Dictionary<char, string> HeavyPalette = new()
    {
        ['p'] = "#282039", ['G'] = "#9970ac", ['W'] = "#e4abd8", ['C'] = "#fff1cf",
        ['F'] = "#66558c", ['P'] = "#513b64", ['O'] = "#fd9d75",
    };

    public static Texture2D Get(string name)
    {
        if (Cache.TryGetValue(name, out Texture2D? cached) && cached != null)
            return cached;

        (string[] rows, Dictionary<char, string> palette) = name switch
        {
            Drone => (DroneRows, DronePalette),
            Heavy => (HeavyRows, HeavyPalette),
            _ => (PlaneRows, PlanePalette),
        };

        var tex = Build(rows, palette);
        Cache[name] = tex;
        return tex;
    }

    private static Texture2D Build(string[] rows, Dictionary<char, string> palette)
    {
        int w = rows[0].Length;
        int h = rows.Length;
        var img = Image.CreateEmpty(w, h, false, Image.Format.Rgba8);
        img.Fill(new Color(0, 0, 0, 0));

        for (int y = 0; y < h; y++)
        {
            string row = rows[y];
            for (int x = 0; x < w && x < row.Length; x++)
            {
                if (palette.TryGetValue(row[x], out string? hex))
                    img.SetPixel(x, y, new Color(hex));
            }
        }
        return ImageTexture.CreateFromImage(img);
    }
}
