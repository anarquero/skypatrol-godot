using Godot;

namespace SkyPatrol;

// Monta a árvore de nós em código para as entidades. Assim o Ju não precisa de 6 .tscn
// e eu não invento arquivos de cena que podem não abrir — e a estrutura é exatamente a
// que ele pediu: CharacterBody2D -> CollisionShape2D (com shape) + Sprite2D.
public static class SceneFactory
{
    public static Player CreatePlayer()
    {
        var body = new Player { Name = "Player" };

        var shape = new CollisionShape2D { Name = "CollisionShape2D" };
        // Círculo de 13 px, o mesmo raio de colisão do original.
        shape.Shape = new CircleShape2D { Radius = Config.PlayerRadius };
        body.AddChild(shape);

        var sprite = new Sprite2D { Name = "Sprite2D", TextureFilter = CanvasItem.TextureFilterEnum.Nearest };
        body.AddChild(sprite);

        var flame = new Sprite2D { Name = "Flame", TextureFilter = CanvasItem.TextureFilterEnum.Nearest, ZIndex = -1 };
        body.AddChild(flame);

        return body;
    }

    public static Enemy CreateEnemy()
    {
        var area = new Enemy { Name = "Enemy", Monitorable = true, Monitoring = true };
        var shape = new CollisionShape2D { Name = "CollisionShape2D" };
        shape.Shape = new CircleShape2D { Radius = 14f };
        area.AddChild(shape);
        var sprite = new Sprite2D { Name = "Sprite2D", TextureFilter = CanvasItem.TextureFilterEnum.Nearest };
        area.AddChild(sprite);
        return area;
    }

    public static PlayerShot CreatePlayerShot()
    {
        var area = new PlayerShot { Name = "PlayerShot", Monitorable = true, Monitoring = true };
        var shape = new CollisionShape2D { Name = "CollisionShape2D" };
        // A colisão do original era um retângulo de 6 x 13.
        shape.Shape = new RectangleShape2D { Size = new Vector2(6f, 13f) };
        area.AddChild(shape);
        var sprite = new Sprite2D { Name = "Sprite2D", TextureFilter = CanvasItem.TextureFilterEnum.Nearest };
        area.AddChild(sprite);
        return area;
    }

    public static EnemyBolt CreateEnemyBolt()
    {
        var area = new EnemyBolt { Name = "EnemyBolt", Monitorable = true, Monitoring = true };
        var shape = new CollisionShape2D { Name = "CollisionShape2D" };
        shape.Shape = new CircleShape2D { Radius = 5f };
        area.AddChild(shape);
        var sprite = new Sprite2D { Name = "Sprite2D", TextureFilter = CanvasItem.TextureFilterEnum.Nearest };
        area.AddChild(sprite);
        return area;
    }

    public static Pickup CreatePickup(ItemKind kind)
    {
        var area = new Pickup { Name = "Pickup", Kind = kind, Monitorable = true, Monitoring = true };
        var shape = new CollisionShape2D { Name = "CollisionShape2D" };
        shape.Shape = new RectangleShape2D { Size = new Vector2(18f, 18f) };
        area.AddChild(shape);
        var sprite = new Sprite2D { Name = "Sprite2D", TextureFilter = CanvasItem.TextureFilterEnum.Nearest };
        area.AddChild(sprite);
        return area;
    }

    public static Explosion CreateExplosion(int amount, Color[] colors, bool cold)
    {
        var fx = new Explosion { Name = "Explosion" };
        fx.Setup(amount, colors, cold);
        return fx;
    }

    // Fundo: TextureRect com gradiente vertical + Node2D das estrelas/nuvens por cima.
    public static Node2D CreateBackground()
    {
        var root = new Node2D { Name = "Background" };

        var gradient = new Gradient
        {
            Colors = new[] { new Color("#111d38"), new Color("#243858"), new Color("#687187") },
            Offsets = new[] { 0f, 0.64f, 1f },
        };
        var gradientTexture = new GradientTexture2D
        {
            Gradient = gradient,
            Width = 2,
            Height = 256,
            FillFrom = new Vector2(0.5f, 0f),
            FillTo = new Vector2(0.5f, 1f),
        };

        var sky = new TextureRect
        {
            Name = "Sky",
            Texture = gradientTexture,
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.Scale,
            TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        root.AddChild(sky);
        sky.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);

        var stars = new Starfield { Name = "Stars" };
        root.AddChild(stars);

        return root;
    }
}
