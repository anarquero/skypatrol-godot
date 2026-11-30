using Godot;

namespace SkyPatrol;

// Nave do jogador: CharacterBody2D + CollisionShape2D (CircleShape2D) + Sprite2D.
// Movimento arcade: voa em qualquer direção, sem inércia de plataforma. Mesmo assim usa
// Velocity + MoveAndSlide, então o corpo existe de verdade na física — é o ponto de
// partida natural para a state machine que o Ju vai fazer depois.
public partial class Player : CharacterBody2D
{
    [Signal] public delegate void DamagedEventHandler();
    [Signal] public delegate void DiedEventHandler();

    [Export] public float Speed = 360f;
    [Export] public float TiltMax = 0.22f;

    public int Lives { get; private set; } = Config.StartLives;
    public float InvincibleTime { get; private set; }
    public float BoostTime { get; private set; }
    public bool IsBoosting => BoostTime > 0f;

    // O Game escreve aqui a cada frame quando o mouse/toque está segurando.
    public bool PointerActive { get; set; }
    public Vector2 PointerTarget { get; set; }

    private Sprite2D _sprite = null!;
    private Sprite2D _flame = null!;
    private float _tilt;
    private float _t;
    private Vector2 _spriteScale;

    public override void _Ready()
    {
        CollisionLayer = 1;
        CollisionMask = 0;   // dano vem por Area2D, não por contato de corpo

        _sprite = GetNode<Sprite2D>("Sprite2D");
        _flame = GetNode<Sprite2D>("Flame");
        _sprite.Texture = Textures.Get(Textures.Player);
        _flame.Texture = Textures.Get(Textures.PlayerFlame);

        // O sprite original tem ~25 px: escala até o tamanho de jogo pedido em Config.
        float scale = Config.ShipSize / Mathf.Max(1f, _sprite.Texture.GetWidth());
        _spriteScale = new Vector2(scale, scale);
        _sprite.Scale = _spriteScale;

        // A chama fica abaixo do sprite (origem no centro do Sprite2D).
        float halfHeight = _sprite.Texture.GetHeight() * scale * 0.5f;
        _flame.Position = new Vector2(0, halfHeight * 0.85f);
    }

    public override void _PhysicsProcess(double delta)
    {
        float dt = Mathf.Min(Config.MaxDt, (float)delta);
        _t += dt;

        bool wantsKeys = Input.IsPhysicalKeyPressed(Key.A) || Input.IsPhysicalKeyPressed(Key.Left)
                      || Input.IsPhysicalKeyPressed(Key.D) || Input.IsPhysicalKeyPressed(Key.Right)
                      || Input.IsPhysicalKeyPressed(Key.W) || Input.IsPhysicalKeyPressed(Key.Up)
                      || Input.IsPhysicalKeyPressed(Key.S) || Input.IsPhysicalKeyPressed(Key.Down);

        if (PointerActive && !wantsKeys)
        {
            // Suaviza o arrasto (o original interpola com 1 - exp(-dt*28)).
            float k = 1f - Mathf.Exp(-dt * 28f);
            Vector2 next = Position.Lerp(PointerTarget, k);
            Velocity = (next - Position) / Mathf.Max(dt, 0.0001f);
        }
        else
        {
            Vector2 input = Vector2.Zero;
            if (Input.IsPhysicalKeyPressed(Key.A) || Input.IsPhysicalKeyPressed(Key.Left)) input.X -= 1f;
            if (Input.IsPhysicalKeyPressed(Key.D) || Input.IsPhysicalKeyPressed(Key.Right)) input.X += 1f;
            if (Input.IsPhysicalKeyPressed(Key.W) || Input.IsPhysicalKeyPressed(Key.Up)) input.Y -= 1f;
            if (Input.IsPhysicalKeyPressed(Key.S) || Input.IsPhysicalKeyPressed(Key.Down)) input.Y += 1f;
            Velocity = input.LimitLength(1f) * Speed;   // diagonal não acelera
        }

        MoveAndSlide();
        ClampToArena();

        // Inclina ao mover na horizontal.
        float horizontal = Velocity.X / Mathf.Max(1f, Speed);
        float targetTilt = Mathf.Clamp(horizontal * TiltMax, -TiltMax, TiltMax);
        _tilt += (targetTilt - _tilt) * Mathf.Min(1f, dt * 13f);
        _sprite.Rotation = _tilt;
        _flame.Rotation = _tilt;

        // Chama tremendo.
        _flame.Scale = new Vector2(
            _spriteScale.X * (1f + Mathf.Sin(_t * 36f) * 0.10f),
            _spriteScale.Y * (1f + Mathf.Sin(_t * 36f) * 0.22f));

        if (InvincibleTime > 0f)
        {
            InvincibleTime -= dt;
            _sprite.Visible = ((int)(_t * 15f)) % 2 == 0;
        }
        else if (!_sprite.Visible)
        {
            _sprite.Visible = true;
        }

        if (BoostTime > 0f) BoostTime -= dt;
    }

    private void ClampToArena()
    {
        Position = new Vector2(
            Mathf.Clamp(Position.X, Config.PlayerClampX, Config.ArenaW - Config.PlayerClampX),
            Mathf.Clamp(Position.Y, Config.PlayerClampYTop, Config.ArenaH - Config.PlayerClampYBottom));
    }

    public void TakeDamage()
    {
        if (InvincibleTime > 0f || Lives <= 0) return;
        Lives--;
        InvincibleTime = Config.InvincibleTime;
        BoostTime = 0f;
        EmitSignal(SignalName.Damaged);
        if (Lives <= 0) EmitSignal(SignalName.Died);
    }

    public void Heal() => Lives = Mathf.Min(Config.MaxLives, Lives + 1);

    public void GrantBoost() => BoostTime = Config.BoostTime;

    public void ResetForNewRun(Vector2 startPosition)
    {
        Position = startPosition;
        Lives = Config.StartLives;
        InvincibleTime = 0f;
        BoostTime = 0f;
        Velocity = Vector2.Zero;
        _tilt = 0f;
        _sprite.Visible = true;
    }
}
