using Godot;

namespace SkyPatrol;

// Carrega as texturas de assets/. O Ju coloca os PNGs lá; se algum faltar, cai no
// placeholder (pixel map do original, mesma paleta) e avisa no Output — assim o jogo
// roda antes de todos os arquivos existirem.
public static class Textures
{
    public struct Slot
    {
        public string Name;
        public string File;
        public Texture2D? Texture;
        public bool FromFile;
    }

    private static readonly System.Collections.Generic.Dictionary<string, Slot> Slots = new();
    private static readonly System.Collections.Generic.HashSet<Texture2D> Fallbacks = new();

    public const string Player = "player";
    public const string PlayerFlame = "player_flame";
    public const string Scout = "enemy_scout";
    public const string Heavy = "enemy_heavy";
    public const string Boss = "enemy_boss";
    public const string PlayerShot = "shot_player";
    public const string EnemyBolt = "shot_enemy";
    public const string ItemShield = "item_shield";
    public const string ItemPower = "item_power";
    public const string Explosion = "explosion";

    // Nome do arquivo esperado em assets/ para cada chave. Troque aqui se quiser outro nome.
    private static readonly (string key, string file)[] Expected =
    {
        (Player, "player.png"),
        (PlayerFlame, "player_flame.png"),
        (Scout, "enemy_scout.png"),
        (Heavy, "enemy_heavy.png"),
        (Boss, "enemy_boss.png"),
        (PlayerShot, "shot_player.png"),
        (EnemyBolt, "shot_enemy.png"),
        (ItemShield, "item_shield.png"),
        (ItemPower, "item_power.png"),
        (Explosion, "explosion.png"),
    };

    public static void LoadAll()
    {
        Slots.Clear();
        Fallbacks.Clear();
        foreach (var (key, file) in Expected)
        {
            string path = $"res://assets/{file}";
            bool exists = ResourceLoader.Exists(path);
            Texture2D? tex = exists ? ResourceLoader.Load<Texture2D>(path) : null;
            if (exists && tex == null)
                GD.PushWarning($"[SkyPatrol] assets/{file} existe mas não carregou como textura (import pendente?).");

            bool fromFile = tex != null;
            if (tex == null)
                tex = Fallback(key);

            Slots[key] = new Slot { Name = key, File = file, Texture = tex, FromFile = fromFile };
        }
    }

    public static Texture2D Get(string key)
    {
        if (Slots.Count == 0) LoadAll();
        if (Slots.TryGetValue(key, out Slot s) && s.Texture != null)
            return s.Texture;
        GD.PushError($"[SkyPatrol] Textura desconhecida '{key}'.");
        return Fallback(key);
    }

    public static bool Has(string key) => Slots.TryGetValue(key, out Slot s) && s.FromFile;

    // ---------------- Placeholders (pixel maps do jogo original) ----------------

    private static readonly string[] PlaneRows =
    {
        "............p............", "...........ppp...........", "...........pWp...........",
        "..........ppWWp..........", "..........pWWWp..........", "..........pCCWp..........",
        ".........ppCCCWp.........", ".........pWCCWWp.........", "....p....pWWWWYp....p....",
        "....pp..ppWYYYpWp..pp....", "....pYp.ppWYOpWWp.pYp....", "...ppYYpppWYOpWWppYYpp...",
        "...pWYYpWpWWOpWWpWYYWp...", "..ppWYYpWWWWpWWWWpYYWpp..", "..pWWYpWWYYWpWYYWWpYWWp..",
        ".ppWYYpWYOYpppYOYWpYYWpp.", ".pWWWYpOOYpppppYOOpYWWWp.", "ppYOWWYOOYpDDDpYOOYWWOYpp",
        "pYOOWWYYOppDDDpOYYWWOOOYp", "pOOpppppOOpSSSpOOpppppOOp", "ppp....ppOpSSSpOpp....ppp",
        "........pppSSSppp........", "..........ppppp..........", "...........OOO...........",
    };
    private static readonly System.Collections.Generic.Dictionary<char, string> PlanePalette = new()
    {
        ['p'] = "#252538", ['W'] = "#fff3cf", ['Y'] = "#ffcf79", ['O'] = "#f67d58",
        ['D'] = "#605470", ['S'] = "#342f4c", ['C'] = "#a4eee1",
    };

    private static readonly string[] DroneRows =
    {
        "....pp...pp....", "...pRPp.pPRp...", "..pRPPpppPPRp..", ".pPRPpWWWpPRPp.",
        "ppPPppWCWppPPpp", "pRPWppWCWppWPRp", "pRPPPPWWWPPPPRp", ".pRPPPPPPPPPRp.",
        "..ppROpppORpp..", "...pOp...pOp...", "....p.....p....",
    };
    private static readonly System.Collections.Generic.Dictionary<char, string> DronePalette = new()
    {
        ['p'] = "#281d3a", ['R'] = "#d65875", ['P'] = "#9d568e", ['W'] = "#f8ade0",
        ['C'] = "#fff2cc", ['O'] = "#ffbf73",
    };

    private static readonly string[] HeavyRows =
    {
        "...pp.............pp...", "..pGGp...........pGGp..", "..pWGpp...ppp...ppGWp..",
        ".pGWWGp..pWGWp..pGWWGp.", "ppGWGGpppGWWWGpppGGWGpp", "pGWGGGppGWWCWWGppGGGWWp",
        "pGWGFGppGWCCCWGppGFGWWp", "pGFGFFGGGWWCWWGGGFFGFGp", ".pPFGFGGGGWWWGGGGFGFPp.",
        ".ppPFFPPGGGGGGGPPFFPpp.", "..ppOOppPPFFFPppOOpp...", "...pOp..ppppppp..pOp...",
        "....p.............p....",
    };
    private static readonly System.Collections.Generic.Dictionary<char, string> HeavyPalette = new()
    {
        ['p'] = "#282039", ['G'] = "#9970ac", ['W'] = "#e4abd8", ['C'] = "#fff1cf",
        ['F'] = "#66558c", ['P'] = "#513b64", ['O'] = "#fd9d75",
    };

    private static Texture2D Fallback(string key)
    {
        Texture2D tex = key switch
        {
            Player => FromMap(PlaneRows, PlanePalette),
            PlayerFlame => Solid(6, 12, new Color("#ffcb78")),
            Scout => FromMap(DroneRows, DronePalette),
            Heavy => FromMap(HeavyRows, HeavyPalette),
            Boss => FromMap(HeavyRows, HeavyPalette),
            PlayerShot => Solid(6, 13, new Color("#eeffc5")),
            EnemyBolt => Solid(10, 10, new Color("#ff9ab1")),
            ItemShield => Solid(18, 18, new Color("#ffb178")),
            ItemPower => Solid(18, 18, new Color("#d9ef8d")),
            Explosion => Solid(12, 12, new Color("#fff1be")),
            _ => Solid(8, 8, new Color("#ff00ff")),
        };
        Fallbacks.Add(tex);
        return tex;
    }

    private static Texture2D FromMap(string[] rows, System.Collections.Generic.Dictionary<char, string> palette)
    {
        int w = rows[0].Length, h = rows.Length;
        var img = Image.CreateEmpty(w, h, false, Image.Format.Rgba8);
        img.Fill(new Color(0, 0, 0, 0));
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w && x < rows[y].Length; x++)
                if (palette.TryGetValue(rows[y][x], out string? hex))
                    img.SetPixel(x, y, new Color(hex));
        return ImageTexture.CreateFromImage(img);
    }

    private static Texture2D Solid(int w, int h, Color color)
    {
        var img = Image.CreateEmpty(w, h, false, Image.Format.Rgba8);
        img.Fill(color);
        return ImageTexture.CreateFromImage(img);
    }
}
