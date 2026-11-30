using Godot;

namespace SkyPatrol;

public enum ItemKind { Shield, Power }

// Item que cai devagar; o jogador pega ao encostar.
public partial class Pickup : Area2D
{
    [Signal] public delegate void CollectedEventHandler(ItemKind kind);

    public ItemKind Kind;

    private Sprite2D _sprite = null!;
    private float _arenaH;
    private bool _used;

    public override void _Ready()
    {
        CollisionLayer = 16;
        CollisionMask = 1;   // jogador
        Monitoring = true;
        Monitorable = false;

        _sprite = GetNode<Sprite2D>("Sprite2D");
        _sprite.Texture = Textures.Get(Kind == ItemKind.Shield ? Textures.ItemShield : Textures.ItemPower);
        float s = 18f / Mathf.Max(1f, _sprite.Texture.GetWidth());
        _sprite.Scale = new Vector2(s, s);
        _arenaH = GetViewportRect().Size.Y;

        BodyEntered += OnBodyEntered;
    }

    public override void _PhysicsProcess(double delta)
    {
        Position += new Vector2(0, Config.ItemFallSpeed * (float)delta);
        if (Position.Y > _arenaH + 20f) QueueFree();
    }

    private void OnBodyEntered(Node2D body)
    {
        if (_used || body is not Player player) return;
        _used = true;
        if (Kind == ItemKind.Shield) player.Heal();
        else player.GrantBoost();
        EmitSignal(SignalName.Collected, (int)Kind);
        QueueFree();
    }
}
