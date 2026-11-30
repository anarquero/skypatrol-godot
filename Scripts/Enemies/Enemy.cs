using Godot;

namespace SkyPatrol;

public enum EnemyType { Scout, Heavy, Boss }

// Inimigo: Area2D (detecta tiro e contato com o jogador) + CollisionShape2D + Sprite2D.
// O Game cria/destrói instâncias; a árvore de nós é montada em SceneFactory.cs.
public partial class Enemy : Area2D
{
    [Signal] public delegate void DiedEventHandler(Enemy enemy, int score);

    public EnemyType Type;
    public int Hp;
    public int MaxHp;
    public float Size;
    public float Speed;
    public float OriginX;
    public float Age;
    public float Phase;
    public float FireTimer;
    public float FlashTime;

    private Sprite2D _sprite = null!;
    private float _w;
    private float _h;
    private bool _dead;

    public override void _Ready()
    {
        CollisionLayer = 4;       // camada de inimigos
        CollisionMask = 2;        // detecta o tiro do jogador
        _sprite = GetNode<Sprite2D>("Sprite2D");
        Vector2 arena = GetViewportRect().Size;
        _w = arena.X;
        _h = arena.Y;
    }

    public void Setup(EnemyType type, float size, int hp, float speed, float phase, float fireTimer)
    {
        Type = type;
        Size = size;
        Hp = hp;
        MaxHp = hp;
        Speed = speed;
        Phase = phase;
        FireTimer = fireTimer;
        Age = 0f;
        OriginX = Position.X;   // o Game posiciona antes de chamar Setup

        Vector2 arena = GetViewportRect().Size;
        _w = arena.X;
        _h = arena.Y;

        _sprite.Texture = Textures.Get(type switch
        {
            EnemyType.Scout => Textures.Scout,
            EnemyType.Heavy => Textures.Heavy,
            _ => Textures.Boss,
        });
        float s = size / Mathf.Max(1f, _sprite.Texture.GetWidth());
        _sprite.Scale = new Vector2(s, s);
    }

    public override void _PhysicsProcess(double delta)
    {
        float dt = Mathf.Min(Config.MaxDt, (float)delta);
        Age += dt;
        if (FlashTime > 0f) FlashTime -= dt;
        Modulate = FlashTime > 0f ? new Color(1.6f, 1.6f, 1.6f) : Colors.White;

        if (Type == EnemyType.Boss)
        {
            Position = new Vector2(
                _w / 2f + Mathf.Sin(Age * Config.BossSwayFreq) * _w * Config.BossSwayFactor,
                Mathf.Min(_h * Config.BossStopAt, Position.Y + Speed * dt));
        }
        else
        {
            Position = new Vector2(
                Mathf.Clamp(OriginX + Mathf.Sin(Age * Config.EnemySwayFreq + Phase) * Config.EnemySway, 15f, _w - 15f),
                Position.Y + Speed * dt);
        }

        // Saiu por baixo: some sem pontuar (mesmo comportamento do original).
        if (Position.Y > _h + 65f) QueueFree();
    }

    /// <summary>Aplica dano e, se zerar, emite Died e se remove. Ignora chamadas repetidas.</summary>
    public void Hit()
    {
        if (_dead) return;
        Hp--;
        FlashTime = 0.09f;
        if (Hp <= 0) Kill();
    }

    public void Kill()
    {
        if (_dead) return;
        _dead = true;
        Hp = 0;
        EmitSignal(SignalName.Died, this, Score());
        QueueFree();
    }

    public int Score() => Type switch
    {
        EnemyType.Boss => Config.ScoreBoss,
        EnemyType.Heavy => Config.ScoreHeavy,
        _ => Config.ScoreScout,
    };
}
