using Godot;

namespace SkyPatrol;

// Tiro inimigo: Area2D reto que acerta o CharacterBody2D do jogador.
public partial class EnemyBolt : Area2D
{
    public Vector2 Velocity;

    private Sprite2D _sprite = null!;
    private Vector2 _arena;
    private bool _used;

    public override void _Ready()
    {
        CollisionLayer = 8;   // tiros inimigos
        CollisionMask = 1;    // corpo do jogador
        Monitoring = true;
        Monitorable = false;

        _sprite = GetNode<Sprite2D>("Sprite2D");
        _sprite.Texture = Textures.Get(Textures.EnemyBolt);
        float s = 10f / Mathf.Max(1f, _sprite.Texture.GetWidth());
        _sprite.Scale = new Vector2(s, s);
        _arena = GetViewportRect().Size;

        BodyEntered += OnBodyEntered;
    }

    public override void _PhysicsProcess(double delta)
    {
        Position += Velocity * (float)delta;
        if (Position.X < -20f || Position.X > _arena.X + 20f ||
            Position.Y < -20f || Position.Y > _arena.Y + 20f)
            QueueFree();
    }

    private void OnBodyEntered(Node2D body)
    {
        if (_used || body is not Player player) return;
        _used = true;
        player.TakeDamage();
        QueueFree();
    }
}
