using Godot;

namespace SkyPatrol;

// Tiro do jogador: Area2D que sobe na tela. Ele mesmo aplica o dano no inimigo; quando
// esse dano mata, o Enemy emite Died e o Game cuida de explosão, placar e drop.
public partial class PlayerShot : Area2D
{
    public Vector2 Velocity;

    private Sprite2D _sprite = null!;
    private bool _used;

    public override void _Ready()
    {
        CollisionLayer = 2;   // tiros do jogador
        CollisionMask = 4;    // inimigos
        Monitoring = true;
        Monitorable = false;

        _sprite = GetNode<Sprite2D>("Sprite2D");
        _sprite.Texture = Textures.Get(Textures.PlayerShot);
        float s = 6f / Mathf.Max(1f, _sprite.Texture.GetWidth());
        _sprite.Scale = new Vector2(s, s);

        AreaEntered += OnAreaEntered;
    }

    public override void _PhysicsProcess(double delta)
    {
        Position += Velocity * (float)delta;
        if (Position.Y < -20f) QueueFree();
    }

    private void OnAreaEntered(Area2D area)
    {
        if (_used || area is not Enemy enemy || enemy.Hp <= 0) return;
        _used = true;
        enemy.Hit();
        QueueFree();
    }
}
