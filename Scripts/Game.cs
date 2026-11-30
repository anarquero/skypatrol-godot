using Godot;
using System.Collections.Generic;

namespace SkyPatrol;

// Orquestra a partida. Não desenha nada: cria instâncias de Player/Enemy/PlayerShot/
// EnemyBolt/Pickup/Explosion, conta ondas e pontuação.
public partial class Game : Node2D
{
    public enum Mode { Intro, Playing, Paused, GameOver }

    private Mode _mode = Mode.Intro;
    private float _score;
    private int _best;
    private float _time, _nextWave, _nextEnemy, _nextShot;
    private int _wave, _kills;
    private Enemy? _boss;

    private readonly RandomNumberGenerator _rng = new();

    private Node2D _root = null!;
    private Player _player = null!;
    private Node2D _actors = null!;
    private HUD _hud = null!;
    private Starfield _background = null!;
    private bool _pointerHeld;
    private Vector2 _pointerTarget;

    private static readonly Color[] WarmShades =
        { new("#fff1be"), new("#ffad6b"), new("#e87375"), new("#d17dba") };
    private static readonly Color[] ColdShades =
        { new("#c8f6d9"), new("#8edfd2"), new("#edf2bf") };

    public override void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always;   // para o Esc despausar
        _rng.Randomize();

        _root = GetParent<Node2D>();
        _background = _root.GetNode<Starfield>("Background/Stars");
        _actors = _root.GetNode<Node2D>("Actors");
        _player = _root.GetNode<Player>("Actors/Player");
        _hud = _root.GetNode<HUD>("HUD");

        _hud.RestartPressed += StartGame;
        _hud.PausePressed += TogglePause;
        _hud.SoundPressed += ToggleSound;

        _player.Damaged += OnPlayerDamaged;
        _player.Died += OnPlayerDied;

        var cfg = new ConfigFile();
        if (cfg.Load("user://skypatrol.cfg") == Error.Ok)
        {
            _best = (int)cfg.GetValue("score", "best", 0);
            if (Sfx.Instance != null)
                Sfx.Instance.Enabled = (bool)cfg.GetValue("audio", "on", true);
        }

        _hud.SetBest(_best);
        _hud.SetLives(Config.StartLives);
        _hud.SetScore(0);
        _hud.ShowIntro();
        _player.Visible = false;
        _mode = Mode.Intro;

        WarnMissingAssets();
    }

    private void WarnMissingAssets()
    {
        var missing = new List<string>();
        foreach (string key in new[]
                 {
                     Textures.Player, Textures.Scout, Textures.Heavy, Textures.Boss,
                     Textures.PlayerShot, Textures.EnemyBolt, Textures.ItemShield,
                     Textures.ItemPower, Textures.PlayerFlame, Textures.Explosion,
                 })
            if (!Textures.Has(key)) missing.Add(key);

        if (missing.Count > 0)
            GD.Print($"[SkyPatrol] {missing.Count} sprite(s) sem PNG em assets/ (placeholders no lugar): {string.Join(", ", missing)}");
        else
            GD.Print("[SkyPatrol] Todos os sprites de assets/ carregados.");
    }

    // ---------------- Fluxo ----------------

    private void StartGame()
    {
        // Limpa tudo que sobrou da partida anterior, menos o jogador.
        foreach (Node child in _actors.GetChildren())
            if (child != _player) child.QueueFree();

        _score = 0;
        _time = 0f;
        _wave = 1;
        _nextWave = Config.WaveDuration;
        _nextEnemy = Config.FirstEnemyDelay;
        _nextShot = 0f;
        _kills = 0;
        _boss = null;
        _pointerHeld = false;

        _player.Visible = true;
        _player.ResetForNewRun(new Vector2(Config.ArenaW * Config.StartX, Config.ArenaH * Config.StartY));
        _background.Attract = false;
        _background.ResetClock();

        _mode = Mode.Playing;
        GetTree().Paused = false;
        _hud.HideOverlays();
        _hud.HideBossBar();
        _hud.SetScore(0);
        _hud.SetLives(_player.Lives);
        _hud.ShowWave($"Onda {_wave}");
        Sfx.StartGame();
    }

    private void TogglePause()
    {
        if (_mode == Mode.Playing)
        {
            _mode = Mode.Paused;
            _pointerHeld = false;
            GetTree().Paused = true;
            _hud.ShowPaused();
        }
        else if (_mode == Mode.Paused)
        {
            _mode = Mode.Playing;
            GetTree().Paused = false;
            _hud.HideOverlays();
        }
    }

    private void ToggleSound()
    {
        if (Sfx.Instance == null) return;
        Sfx.Instance.Enabled = !Sfx.Instance.Enabled;
        SavePrefs();
        _hud.SetSound(Sfx.Instance.Enabled);
        if (Sfx.Instance.Enabled) Sfx.WaveBlip();
    }

    private void SavePrefs()
    {
        var cfg = new ConfigFile();
        cfg.SetValue("audio", "on", Sfx.Instance?.Enabled ?? true);
        cfg.SetValue("score", "best", _best);
        cfg.Save("user://skypatrol.cfg");
    }

    private void OnPlayerDamaged()
    {
        Explode(_player.Position, 25, cold: true);
        _hud.SetLives(_player.Lives);
        Sfx.Hurt();
    }

    private void OnPlayerDied()
    {
        _mode = Mode.GameOver;
        _pointerHeld = false;
        _hud.HideBossBar();
        _hud.ShowGameOver($"Placar {(int)_score} · recorde {_best}");
        Sfx.GameOver();
    }

    private void AddScore(int amount)
    {
        _score += amount;
        if (_score > _best)
        {
            _best = (int)_score;
            SavePrefs();
            _hud.SetBest(_best);
        }
        _hud.SetScore((int)_score);
    }

    // ---------------- Entrada ----------------

    public override void _UnhandledInput(InputEvent @event)
    {
        if (_mode == Mode.Playing || _mode == Mode.Paused)
        {
            if (@event is InputEventKey k && k.Pressed && !k.Echo &&
                (k.Keycode == Key.Escape || k.Keycode == Key.P))
            {
                TogglePause();
                GetViewport().SetInputAsHandled();
                return;
            }
        }

        if (_mode != Mode.Playing) return;

        if (@event is InputEventMouseButton mb && mb.ButtonIndex == MouseButton.Left)
        {
            _pointerHeld = mb.Pressed;
            if (mb.Pressed) _pointerTarget = mb.Position;
        }
        else if (@event is InputEventMouseMotion mm && _pointerHeld)
        {
            _pointerTarget = mm.Position;
        }
    }

    public override void _Notification(int what)
    {
        if (what == NotificationApplicationFocusOut && _mode == Mode.Playing)
            TogglePause();
    }

    // ---------------- Loop ----------------

    public override void _Process(double delta)
    {
        if (_mode != Mode.Playing) return;
        float dt = Mathf.Min(Config.MaxDt, (float)delta);
        _time += dt;

        UpdatePointer();
        UpdateWaves(dt);
        UpdateEnemies(dt);
    }

    private void UpdatePointer()
    {
        _player.PointerActive = _pointerHeld;
        if (!_pointerHeld) return;
        _player.PointerTarget = new Vector2(
            Mathf.Clamp(_pointerTarget.X, Config.PlayerClampX, Config.ArenaW - Config.PlayerClampX),
            Mathf.Clamp(_pointerTarget.Y, Config.PlayerClampYTop, Config.ArenaH - Config.PlayerClampYBottom));
    }

    private void UpdateWaves(float dt)
    {
        if (_time > _nextWave && _boss == null)
        {
            _wave++;
            _nextWave = _time + Config.WaveDuration;
            bool bossWave = _wave % Config.BossEveryNWaves == 0;
            _hud.ShowWave(bossWave ? "Boss chegando" : $"Onda {_wave}");
            if (bossWave) SpawnEnemy(EnemyType.Boss);
        }

        if (_time > _nextEnemy)
        {
            float heavyChance = Mathf.Min(Config.HeavyChanceMax,
                Config.HeavyChanceBase + _wave * Config.HeavyChancePerWave);
            SpawnEnemy(_rng.Randf() < heavyChance ? EnemyType.Heavy : EnemyType.Scout);
            float gap = _boss != null
                ? Config.SpawnIntervalDuringBoss
                : Mathf.Max(Config.SpawnIntervalMin, Config.SpawnIntervalBase - _wave * Config.SpawnIntervalPerWave);
            _nextEnemy = _time + gap * _rng.RandfRange(0.75f, 1.25f);
        }

        // Tiro automático.
        _nextShot -= dt;
        if (_nextShot <= 0f)
        {
            FirePlayerShot();
            _nextShot = _player.IsBoosting ? Config.ShotCooldownBoost : Config.ShotCooldown;
        }
    }

    private void UpdateEnemies(float dt)
    {
        foreach (Node node in _actors.GetChildren())
        {
            if (node is not Enemy enemy || enemy.Hp <= 0) continue;

            enemy.FireTimer -= dt;
            if (enemy.FireTimer <= 0f && enemy.Position.Y > 22f && enemy.Position.Y < Config.ArenaH * 0.69f)
            {
                FireEnemyBolt(enemy);
                enemy.FireTimer = enemy.Type == EnemyType.Boss
                    ? Config.BossFireCooldown
                    : _rng.RandfRange(1.6f, 3.3f) / Mathf.Min(1.55f, _wave * 0.19f + 0.8f);
            }

            if (enemy.Type == EnemyType.Boss)
                _hud.ShowBossBar(enemy.Hp, enemy.MaxHp);

            // Colisão de contato: raio efetivo do original (size * 0.36 + 8).
            float r = enemy.Size * 0.36f + 8f;
            if (_player.Position.DistanceSquaredTo(enemy.Position) >= r * r) continue;

            _player.TakeDamage();
            if (enemy.Type != EnemyType.Boss)
                enemy.Kill();   // o sinal Died cuida da explosão e do placar
        }
    }

    private void FirePlayerShot()
    {
        float[] lanes = _player.IsBoosting ? new[] { -1f, 0f, 1f } : new[] { 0f };
        foreach (float lane in lanes)
        {
            var shot = SceneFactory.CreatePlayerShot();
            _actors.AddChild(shot);
            shot.Position = _player.Position + new Vector2(lane * 9f, -17f);
            shot.Velocity = new Vector2(lane * 45f, -Config.ShotSpeed);
        }
        Sfx.Shoot();
    }

    private void SpawnEnemy(EnemyType type)
    {
        bool boss = type == EnemyType.Boss;
        bool heavy = type == EnemyType.Heavy;

        int hp = boss ? (int)Config.BossHpBase + _wave * (int)Config.BossHpPerWave
               : heavy ? (int)Config.HeavyHpBase + (int)Mathf.Floor(_wave / Config.HeavyHpPerWaveDiv)
               : (int)Config.ScoutHp;

        float size = boss ? Mathf.Min(Config.ArenaW * Config.BossSizeFactor, Config.BossMaxSize)
                   : heavy ? Config.HeavySize : Config.ScoutSize;

        float speed = boss ? Config.BossSpeed
                    : (heavy ? _rng.RandfRange(Config.HeavySpeedMin, Config.HeavySpeedMax)
                             : _rng.RandfRange(Config.ScoutSpeedMin, Config.ScoutSpeedMax))
                      + _wave * Config.WaveSpeedBonus;

        float x = boss ? Config.ArenaW / 2f : _rng.RandfRange(44f, Config.ArenaW - 44f);

        var enemy = SceneFactory.CreateEnemy();
        _actors.AddChild(enemy);
        enemy.Position = new Vector2(x, boss ? -75f : -26f);
        enemy.Setup(type, size, hp, speed, _rng.RandfRange(0f, 6f),
            boss ? Config.BossFirstFire : _rng.RandfRange(1.2f, 2.9f));
        enemy.Died += OnEnemyDied;
        if (boss) _boss = enemy;
    }

    private void OnEnemyDied(Enemy enemy, int score)
    {
        bool boss = enemy.Type == EnemyType.Boss;
        Explode(enemy.Position, boss ? 66 : 21, cold: false);
        _kills++;
        AddScore(score);

        if (boss)
        {
            _boss = null;
            _hud.HideBossBar();
            _hud.ShowWave("Boss derrubado");
            Sfx.KillBoss();
        }
        else
        {
            Sfx.HitEnemy();
        }

        if (boss || _kills % 10 == 0)
            DropItem(enemy.Position, boss);
    }

    private void DropItem(Vector2 at, bool fromBoss)
    {
        bool shield = _player.Lives < Config.MaxLives && (fromBoss || _kills % 20 == 0);
        var item = SceneFactory.CreatePickup(shield ? ItemKind.Shield : ItemKind.Power);
        _actors.AddChild(item);
        item.Position = at;
        item.Collected += _ =>
        {
            Explode(item.Position, 14, cold: true);
            _hud.SetLives(_player.Lives);
            Sfx.Pickup();
        };
    }

    private void FireEnemyBolt(Enemy enemy)
    {
        float aim = Mathf.Atan2(_player.Position.Y - enemy.Position.Y, _player.Position.X - enemy.Position.X);
        float speed = Mathf.Min(Config.BoltSpeedMax, Config.BoltSpeedBase + _wave * Config.BoltSpeedPerWave);
        float[] spread = enemy.Type == EnemyType.Boss ? Config.BossSpread
                       : enemy.Type == EnemyType.Heavy ? Config.HeavySpread
                       : new[] { 0f };

        foreach (float offset in spread)
        {
            var bolt = SceneFactory.CreateEnemyBolt();
            _actors.AddChild(bolt);
            bolt.Position = enemy.Position + new Vector2(0, enemy.Size * 0.22f);
            bolt.Velocity = new Vector2(Mathf.Cos(aim + offset), Mathf.Sin(aim + offset)) * speed;
        }
    }

    private void Explode(Vector2 at, int amount, bool cold)
    {
        var fx = SceneFactory.CreateExplosion(amount, cold ? ColdShades : WarmShades, cold);
        _actors.AddChild(fx);
        fx.Position = at;
    }
}
