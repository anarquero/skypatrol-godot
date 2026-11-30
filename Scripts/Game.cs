using Godot;
using System.Collections.Generic;

namespace SkyPatrol;

// Porte do arcade web "云上巡航 — Sky Patrol".
// A lógica (constantes, ondas, inimigos, drops, colisões) segue o original linha a linha;
// os números estão em Scripts/Config.cs.
public partial class Game : Node2D
{
    public enum Mode { Intro, Playing, Paused, GameOver }

    private sealed class Enemy
    {
        public float X, Y, Origin, Age, Speed, Phase, FireTimer, Flash;
        public int Hp, MaxHp;
        public float Size;
        public EnemyType Type;
    }

    private enum EnemyType { Scout, Heavy, Boss }

    private struct Shot { public float X, Y, Vx; public bool Used; }
    private struct Bolt { public float X, Y, Vx, Vy; public bool Used; }
    private struct Item { public float X, Y; public bool Shield; public bool Used; }
    private struct Dust { public float X, Y, Vx, Vy, Ttl, Life, Size; public Color Color; }

    private readonly RandomNumberGenerator _rng = new();

    private Mode _mode = Mode.Intro;
    private float _w, _h;
    private float _score;
    private int _best;
    private int _lives;
    private float _time, _nextWave, _nextEnemy, _nextShot;
    private int _wave, _kills;
    private Enemy? _boss;

    private readonly List<Enemy> _enemies = new();
    private readonly List<Shot> _shots = new();
    private readonly List<Bolt> _bolts = new();
    private readonly List<Item> _items = new();
    private readonly List<Dust> _dust = new();

    private Vector2 _player;
    private float _tilt, _invincible, _boost;

    // Mouse/toque: seguir o ponteiro (o original deixa arrastar no celular).
    private bool _pointerHeld;
    private Vector2 _pointerTarget;
    private readonly Vector2 _pointerOffset = Vector2.Zero;

    private HUD _hud = null!;
    private Texture2D _shipTex = null!, _droneTex = null!, _heavyTex = null!;
    private Texture2D? _skyTex;
    private float _skyH;

    // Estrelas com o mesmo LCG do original (mesmo céu, sempre igual).
    private struct Star { public float X, Y, Size, Brightness, Speed; }
    private Star[] _stars = System.Array.Empty<Star>();

    public override void _Ready()
    {
        _rng.Randomize();
        _shipTex = Art.Get(Art.Ship);
        _droneTex = Art.Get(Art.Drone);
        _heavyTex = Art.Get(Art.Heavy);

        var cfg = new ConfigFile();
        if (cfg.Load("user://skypatrol.cfg") == Error.Ok)
        {
            _best = (int)cfg.GetValue("score", "best", 0);
            Sfx.Instance!.Enabled = (bool)cfg.GetValue("audio", "on", true);
        }

        _hud = GetNode<HUD>("HUD");
        _hud.RestartPressed += StartGame;
        _hud.PausePressed += TogglePause;
        _hud.SoundPressed += ToggleSound;

        BuildStars();
        Resize();
        GetViewport().SizeChanged += Resize;
        _hud.SetBest(_best);
        _hud.SetLives(Config.StartLives);
        _hud.SetScore(0);
        _hud.ShowIntro();
        _mode = Mode.Intro;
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

    private void Resize()
    {
        Vector2 size = GetViewportRect().Size;
        float oldW = Mathf.Max(1f, _w), oldH = Mathf.Max(1f, _h);
        _w = Mathf.Max(1f, size.X);
        _h = Mathf.Max(1f, size.Y);

        // O céu é uma tira de 1 px de largura esticada: refaz só quando a altura muda.
        if (_skyTex == null || !Mathf.IsEqualApprox(_skyH, _h))
        {
            _skyTex = BuildSky();
            _skyH = _h;
        }

        if (oldW > 1f)
        {
            _player.X = Mathf.Clamp(_player.X * _w / oldW, Config.PlayerClampX, _w - Config.PlayerClampX);
            _player.Y = Mathf.Clamp(_player.Y * _h / oldH, Config.PlayerClampYTop, _h - Config.PlayerClampYBottom);
            foreach (var e in _enemies) { e.X *= _w / oldW; e.Y *= _h / oldH; e.Origin *= _w / oldW; }
            for (int i = 0; i < _shots.Count; i++) { var s = _shots[i]; s.X *= _w / oldW; s.Y *= _h / oldH; _shots[i] = s; }
            for (int i = 0; i < _bolts.Count; i++) { var b = _bolts[i]; b.X *= _w / oldW; b.Y *= _h / oldH; _bolts[i] = b; }
            for (int i = 0; i < _items.Count; i++) { var it = _items[i]; it.X *= _w / oldW; it.Y *= _h / oldH; _items[i] = it; }
        }
        _pointerHeld = false;
        QueueRedraw();
    }

    // Gradiente vertical do céu, gerado uma vez em uma imagem 1 x altura.
    private Texture2D BuildSky()
    {
        int bands = Mathf.Max(2, (int)_h);
        var img = Image.CreateEmpty(1, bands, false, Image.Format.Rgba8);
        Color top = new("#111d38"), mid = new("#243858"), bottom = new("#687187");
        for (int y = 0; y < bands; y++)
        {
            float t = (float)y / (bands - 1);
            img.SetPixel(0, y, t < 0.64f ? top.Lerp(mid, t / 0.64f) : mid.Lerp(bottom, (t - 0.64f) / 0.36f));
        }
        return ImageTexture.CreateFromImage(img);
    }

    // ---------------- Fluxo de jogo ----------------

    private void StartGame()
    {
        _score = 0;
        _lives = Config.StartLives;
        _time = 0f;
        _wave = 1;
        _nextWave = Config.WaveDuration;
        _nextEnemy = Config.FirstEnemyDelay;
        _nextShot = 0f;
        _kills = 0;
        _boss = null;
        _enemies.Clear(); _shots.Clear(); _bolts.Clear(); _items.Clear(); _dust.Clear();
        _player = new Vector2(_w * Config.StartX, _h * Config.StartY);
        _tilt = 0f; _invincible = 0f; _boost = 0f;
        _pointerHeld = false;
        _mode = Mode.Playing;
        _hud.HideOverlays();
        _hud.SetScore(0);
        _hud.SetLives(_lives);
        _hud.ShowWave(Fmt("Onda {0}", _wave));
        Sfx.StartGame();
    }

    private void TogglePause()
    {
        if (_mode == Mode.Playing)
        {
            _mode = Mode.Paused;
            _pointerHeld = false;
            _hud.ShowPaused();
        }
        else if (_mode == Mode.Paused)
        {
            _mode = Mode.Playing;
            _hud.HideOverlays();
        }
    }

    private void ToggleSound()
    {
        var sfx = Sfx.Instance!;
        sfx.Enabled = !sfx.Enabled;
        SavePrefs();
        _hud.SetSound(sfx.Enabled);
        if (sfx.Enabled) Sfx.WaveBlip();
    }

    private void SavePrefs()
    {
        var cfg = new ConfigFile();
        cfg.SetValue("audio", "on", Sfx.Instance!.Enabled);
        cfg.SetValue("score", "best", _best);
        cfg.Save("user://skypatrol.cfg");
    }

    private void GameOver()
    {
        _mode = Mode.GameOver;
        _pointerHeld = false;
        _hud.ShowGameOver(Fmt("Placar {0} · recorde {1}", (int)_score, _best));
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
        if (_mode != Mode.Playing && _mode != Mode.Paused) return;

        if (@event is InputEventKey k && k.Pressed && !k.Echo &&
            (k.Keycode == Key.Escape || k.Keycode == Key.P))
        {
            TogglePause();
            GetViewport().SetInputAsHandled();
            return;
        }

        if (_mode != Mode.Playing) return;

        if (@event is InputEventMouseButton mb && mb.ButtonIndex == MouseButton.Left)
        {
            _pointerHeld = mb.Pressed;
            if (mb.Pressed) _pointerTarget = mb.Position;
            GetViewport().SetInputAsHandled();
        }
        else if (@event is InputEventMouseMotion mm && _pointerHeld)
        {
            _pointerTarget = mm.Position;
        }
        // Toque: o Godot converte em eventos de mouse.
    }

    public override void _Notification(int what)
    {
        if (what == NotificationApplicationFocusOut && _mode == Mode.Playing)
            TogglePause();
    }

    // ---------------- Loop ----------------

    public override void _Process(double delta)
    {
        float dt = Mathf.Min(Config.MaxDt, (float)delta);
        if (_mode == Mode.Playing)
            Update(dt);
        QueueRedraw();
    }

    private void Update(float dt)
    {
        _time += dt;

        if (_time > _nextWave && _boss == null)
        {
            _wave++;
            _nextWave = _time + Config.WaveDuration;
            bool bossWave = _wave % Config.BossEveryNWaves == 0;
            _hud.ShowWave(bossWave ? "Boss chegando" : Fmt("Onda {0}", _wave));
            if (bossWave) SpawnEnemy(EnemyType.Boss);
        }

        UpdatePlayer(dt);

        if (_time > _nextEnemy)
        {
            float heavyChance = Mathf.Min(Config.HeavyChanceMax, Config.HeavyChanceBase + _wave * Config.HeavyChancePerWave);
            SpawnEnemy(_rng.Randf() < heavyChance ? EnemyType.Heavy : EnemyType.Scout);
            float baseGap = _boss != null
                ? Config.SpawnIntervalDuringBoss
                : Mathf.Max(Config.SpawnIntervalMin, Config.SpawnIntervalBase - _wave * Config.SpawnIntervalPerWave);
            _nextEnemy = _time + baseGap * _rng.RandfRange(0.75f, 1.25f);
        }

        // Tiros do jogador
        for (int i = 0; i < _shots.Count; i++)
        {
            var s = _shots[i];
            s.Y -= dt * Config.ShotSpeed;
            s.X += s.Vx * dt;
            _shots[i] = s;
        }

        for (int ei = 0; ei < _enemies.Count; ei++)
        {
            var e = _enemies[ei];
            e.Age += dt;
            e.Flash = Mathf.Max(0f, e.Flash - dt);

            if (e.Type == EnemyType.Boss)
            {
                e.Y = Mathf.Min(_h * Config.BossStopAt, e.Y + e.Speed * dt);
                e.X = _w / 2f + Mathf.Sin(e.Age * Config.BossSwayFreq) * _w * Config.BossSwayFactor;
            }
            else
            {
                e.Y += e.Speed * dt;
                e.X = Mathf.Clamp(e.Origin + Mathf.Sin(e.Age * Config.EnemySwayFreq + e.Phase) * Config.EnemySway, 15f, _w - 15f);
            }

            e.FireTimer -= dt;
            if (e.FireTimer <= 0f && e.Y > 22f && e.Y < _h * 0.69f)
            {
                FireEnemy(e);
                e.FireTimer = e.Type == EnemyType.Boss
                    ? Config.BossFireCooldown
                    : _rng.RandfRange(1.6f, 3.3f) / Mathf.Min(1.55f, _wave * 0.19f + 0.8f);
            }

            // Tiro acerta inimigo
            for (int i = 0; i < _shots.Count; i++)
            {
                var s = _shots[i];
                if (s.Used) continue;
                if (Mathf.Abs(s.X - e.X) > e.Size * 0.45f) continue;
                if (Mathf.Abs(s.Y - e.Y) > e.Size * 0.33f + 4f) continue;
                s.Used = true;
                _shots[i] = s;
                e.Hp--;
                e.Flash = 0.09f;
                if (e.Hp <= 0) { Destroy(e); break; }
            }

            if (e.Hp > 0 && DistSq(e.X, e.Y, _player.X, _player.Y) < Mathf.Pow(e.Size * 0.36f + 8f, 2))
            {
                Hurt();
                if (e.Type != EnemyType.Boss)
                {
                    e.Hp = 0;
                    Explode(e.X, e.Y, 15);
                }
            }
        }

        for (int i = 0; i < _bolts.Count; i++)
        {
            var b = _bolts[i];
            b.X += b.Vx * dt;
            b.Y += b.Vy * dt;
            if (DistSq(b.X, b.Y, _player.X, _player.Y) < Config.BoltRadius * Config.BoltRadius)
            {
                b.Used = true;
                Hurt();
            }
            _bolts[i] = b;
        }

        for (int i = 0; i < _items.Count; i++)
        {
            var it = _items[i];
            it.Y += dt * Config.ItemFallSpeed;
            if (_lives > 0 && !it.Used && DistSq(it.X, it.Y, _player.X, _player.Y) < Config.ItemRadius * Config.ItemRadius)
            {
                it.Used = true;
                if (it.Shield) _lives = Mathf.Min(Config.MaxLives, _lives + 1);
                else _boost = Config.BoostTime;
                Explode(it.X, it.Y, 14, cold: true);
                _hud.SetLives(_lives);
                Sfx.Pickup();
            }
            _items[i] = it;
        }

        for (int i = 0; i < _dust.Count; i++)
        {
            var p = _dust[i];
            p.X += p.Vx * dt;
            p.Y += p.Vy * dt;
            p.Ttl -= dt;
            _dust[i] = p;
        }

        _shots.RemoveAll(s => s.Used || s.Y < -20f);
        _enemies.RemoveAll(e => e.Hp <= 0 || e.Y > _h + 65f);
        _bolts.RemoveAll(b => b.Used || b.X < -20f || b.X > _w + 20f || b.Y < -20f || b.Y > _h + 20f);
        _items.RemoveAll(i => i.Used || i.Y > _h + 20f);
        _dust.RemoveAll(p => p.Ttl <= 0f);

        if (_lives <= 0) GameOver();
    }

    private void UpdatePlayer(float dt)
    {
        float oldX = _player.X;

        bool wantsKeys =
            Input.IsPhysicalKeyPressed(Key.A) || Input.IsPhysicalKeyPressed(Key.D) ||
            Input.IsPhysicalKeyPressed(Key.W) || Input.IsPhysicalKeyPressed(Key.S) ||
            Input.IsPhysicalKeyPressed(Key.Left) || Input.IsPhysicalKeyPressed(Key.Right) ||
            Input.IsPhysicalKeyPressed(Key.Up) || Input.IsPhysicalKeyPressed(Key.Down);

        if (wantsKeys) _pointerHeld = false;

        if (_pointerHeld)
        {
            Vector2 target = _pointerTarget + _pointerOffset;
            target.X = Mathf.Clamp(target.X, Config.PlayerClampX, _w - Config.PlayerClampX);
            target.Y = Mathf.Clamp(target.Y, Config.PlayerClampYTop, _h - Config.PlayerClampYBottom);
            float k = 1f - Mathf.Exp(-dt * 28f);
            _player = _player.Lerp(target, k);
        }
        else
        {
            float dx = (Input.IsPhysicalKeyPressed(Key.D) || Input.IsPhysicalKeyPressed(Key.Right) ? 1f : 0f)
                     - (Input.IsPhysicalKeyPressed(Key.A) || Input.IsPhysicalKeyPressed(Key.Left) ? 1f : 0f);
            float dy = (Input.IsPhysicalKeyPressed(Key.S) || Input.IsPhysicalKeyPressed(Key.Down) ? 1f : 0f)
                     - (Input.IsPhysicalKeyPressed(Key.W) || Input.IsPhysicalKeyPressed(Key.Up) ? 1f : 0f);
            float len = Mathf.Max(1f, Mathf.Sqrt(dx * dx + dy * dy)); // diagonal não acelera
            float step = Config.PlayerSpeed * dt / len;
            _player.X = Mathf.Clamp(_player.X + dx * step, Config.PlayerClampX, _w - Config.PlayerClampX);
            _player.Y = Mathf.Clamp(_player.Y + dy * step, Config.PlayerClampYTop, _h - Config.PlayerClampYBottom);
        }

        float targetTilt = Mathf.Clamp((_player.X - oldX) * 0.025f, -0.22f, 0.22f);
        _tilt += (targetTilt - _tilt) * Mathf.Min(1f, dt * 13f);
        _invincible = Mathf.Max(0f, _invincible - dt);
        _boost = Mathf.Max(0f, _boost - dt);

        // Tiro automático
        _nextShot -= dt;
        if (_nextShot <= 0f)
        {
            bool boosted = _boost > 0f;
            float[] lanes = boosted ? new[] { -1f, 0f, 1f } : new[] { 0f };
            foreach (float lane in lanes)
                _shots.Add(new Shot { X = _player.X + lane * 9f, Y = _player.Y - 17f, Vx = lane * 45f });
            _nextShot = boosted ? Config.ShotCooldownBoost : Config.ShotCooldown;
            Sfx.Shoot();
        }
    }

    private void SpawnEnemy(EnemyType type)
    {
        bool boss = type == EnemyType.Boss;
        bool heavy = type == EnemyType.Heavy;
        int hp = boss ? 48 + _wave * 3
                : heavy ? 5 + (int)Mathf.Floor(_wave / 4f)
                : 2;
        float x = boss ? _w / 2f : _rng.RandfRange(44f, _w - 44f);
        var e = new Enemy
        {
            X = x, Origin = x,
            Y = boss ? -75f : -26f,
            Type = type,
            Hp = hp, MaxHp = hp,
            Age = 0f,
            Size = boss ? Mathf.Min(_w * Config.BossSizeFactor, Config.BossMaxSize)
                 : heavy ? Config.HeavySize : Config.ScoutSize,
            Speed = boss ? Config.BossSpeed
                  : (heavy ? _rng.RandfRange(Config.HeavySpeedMin, Config.HeavySpeedMax)
                           : _rng.RandfRange(Config.ScoutSpeedMin, Config.ScoutSpeedMax)) + _wave * Config.WaveSpeedBonus,
            Phase = _rng.RandfRange(0f, 6f),
            FireTimer = boss ? Config.BossFirstFire : _rng.RandfRange(1.2f, 2.9f),
        };
        _enemies.Add(e);
        if (boss) _boss = e;
    }

    private void FireEnemy(Enemy e)
    {
        float aim = Mathf.Atan2(_player.Y - e.Y, _player.X - e.X);
        float speed = Mathf.Min(Config.BoltSpeedMax, Config.BoltSpeedBase + _wave * Config.BoltSpeedPerWave);
        float[] spread = e.Type == EnemyType.Boss ? Config.BossSpread
                       : e.Type == EnemyType.Heavy ? Config.HeavySpread
                       : new[] { 0f };
        foreach (float offset in spread)
        {
            _bolts.Add(new Bolt
            {
                X = e.X,
                Y = e.Y + e.Size * 0.22f,
                Vx = Mathf.Cos(aim + offset) * speed,
                Vy = Mathf.Sin(aim + offset) * speed,
            });
        }
    }

    private void Destroy(Enemy e)
    {
        bool boss = e.Type == EnemyType.Boss;
        if (boss) _boss = null;
        Explode(e.X, e.Y, boss ? 66 : 21);
        _kills++;
        AddScore(boss ? Config.ScoreBoss : e.Type == EnemyType.Heavy ? Config.ScoreHeavy : Config.ScoreScout);
        if (boss) _hud.ShowWave("Boss derrubado");
        if (boss || _kills % 10 == 0)
            _items.Add(new Item
            {
                X = e.X, Y = e.Y,
                Shield = _lives < Config.MaxLives && (boss || _kills % 20 == 0),
            });
        if (boss) Sfx.KillBoss(); else Sfx.HitEnemy();
    }

    private void Hurt()
    {
        if (_invincible > 0f) return;
        _lives--;
        _invincible = Config.InvincibleTime;
        _boost = 0f;
        Explode(_player.X, _player.Y, 25, cold: true);
        _hud.SetLives(Mathf.Max(0, _lives));
        Sfx.Hurt();
    }

    private void Explode(float x, float y, int amount, bool cold = false)
    {
        Color[] shades = cold
            ? new[] { new Color("#c8f6d9"), new Color("#8edfd2"), new Color("#edf2bf") }
            : new[] { new Color("#fff1be"), new Color("#ffad6b"), new Color("#e87375"), new Color("#d17dba") };
        for (int i = 0; i < amount; i++)
        {
            float angle = _rng.RandfRange(0f, Mathf.Tau);
            float speed = _rng.RandfRange(25f, 195f);
            float ttl = _rng.RandfRange(0.22f, 0.67f);
            _dust.Add(new Dust
            {
                X = x, Y = y,
                Vx = Mathf.Cos(angle) * speed,
                Vy = Mathf.Sin(angle) * speed,
                Ttl = ttl, Life = ttl,
                Size = _rng.RandfRange(1.8f, 5.5f),
                Color = shades[i % shades.Length],
            });
        }
    }

    private static float DistSq(float ax, float ay, float bx, float by)
    {
        float dx = ax - bx, dy = ay - by;
        return dx * dx + dy * dy;
    }

    private static string Fmt(string fmt, params object[] args) => string.Format(fmt, args);

    // ---------------- Desenho ----------------

    public override void _Draw()
    {
        DrawSky(_mode == Mode.Intro ? 0f : _time);
        if (_mode == Mode.Intro) return;

        // tiros do jogador
        foreach (var s in _shots)
        {
            DrawRect(new Rect2(Mathf.Round(s.X - 3f), Mathf.Round(s.Y - 8f), 6f, 13f), new Color("#81c5a0"));
            DrawRect(new Rect2(Mathf.Round(s.X - 1.5f), Mathf.Round(s.Y - 9f), 3f, 10f), new Color("#eeffc5"));
        }

        // inimigos
        foreach (var e in _enemies)
        {
            Texture2D tex = e.Type == EnemyType.Scout ? _droneTex : _heavyTex;
            float h = e.Size * tex.GetHeight() / tex.GetWidth();
            DrawTextureRect(tex,
                new Rect2(Mathf.Round(e.X - e.Size / 2f), Mathf.Round(e.Y - h / 2f), e.Size, h),
                false);
            if (e.Flash > 0f)
            {
                DrawRect(new Rect2(Mathf.Round(e.X - e.Size * 0.17f), Mathf.Round(e.Y - 2f), e.Size * 0.34f, 4f),
                    new Color("#fff0ce99"));
            }
        }

        // barra do boss
        if (_boss != null)
        {
            float bw = Mathf.Min(_w * 0.44f, 270f);
            DrawRect(new Rect2(_w / 2f - bw / 2f, 15f, bw, 5f), new Color("#402e50"));
            DrawRect(new Rect2(_w / 2f - bw / 2f, 15f, bw * _boss.Hp / _boss.MaxHp, 5f), new Color("#f78d9a"));
        }

        // tiros inimigos
        foreach (var b in _bolts)
        {
            DrawRect(new Rect2(b.X - 5f, b.Y - 5f, 10f, 10f), new Color("#b5618e"));
            DrawRect(new Rect2(b.X - 3f, b.Y - 3f, 6f, 6f), new Color("#ff9ab1"));
            DrawRect(new Rect2(b.X - 1f, b.Y - 1f, 2f, 2f), new Color("#fff0d3"));
        }

        // itens
        foreach (var it in _items)
        {
            bool shield = it.Shield;
            DrawRect(new Rect2(it.X - 9f, it.Y - 9f, 18f, 18f), new Color(shield ? "#8c5b45" : "#4b8472"));
            DrawRect(new Rect2(it.X - 7f, it.Y - 7f, 14f, 14f), new Color(shield ? "#ffb178" : "#d9ef8d"));
            DrawRect(new Rect2(it.X - 1.5f, it.Y - 5f, 3f, 10f), new Color("#273a45"));
            DrawRect(new Rect2(it.X - 5f, it.Y - 1.5f, 10f, 3f), new Color("#273a45"));
        }

        // nave (pisca quando invencível, como no original)
        bool blink = _invincible <= 0f || ((int)(_time * 15f)) % 2 == 0;
        if (_lives > 0 && blink)
        {
            float size = Config.ShipSize;
            float h = size * _shipTex.GetHeight() / _shipTex.GetWidth();
            float flameLen = (4.5f + Mathf.Sin(_time * 36f) * 1.55f) * size / 25f;
            DrawSetTransform(_player, _tilt);
            DrawRect(new Rect2(-size * 0.084f, size * 0.383f, size * 0.168f, flameLen), new Color("#f47353"));
            DrawRect(new Rect2(-size * 0.046f, size * 0.423f, size * 0.092f, flameLen * 1.12f), new Color("#ffcb78"));
            DrawRect(new Rect2(-size * 0.024f, size * 0.44f, size * 0.048f, flameLen * 0.56f), new Color("#ffefb0"));
            DrawTextureRect(_shipTex, new Rect2(-size / 2f, -size / 2f, size, h), false);
            DrawSetTransform(Vector2.Zero, 0f);
        }

        // partículas
        foreach (var p in _dust)
        {
            Color c = p.Color;
            c.A = Mathf.Min(1f, p.Ttl * 4f);
            DrawRect(new Rect2(p.X, p.Y, p.Size, p.Size), c);
        }
    }

    private void DrawSky(float t)
    {
        if (_skyTex != null)
            DrawTextureRect(_skyTex, new Rect2(0, 0, _w, _h), false);

        // estrelas descendo
        foreach (var s in _stars)
        {
            float y = Mathf.PosMod(s.Y * _h + t * s.Speed, _h);
            Color c = s.Brightness < 0.4f ? new Color("#8794ae")
                    : s.Brightness < 0.8f ? new Color("#c2c4c1")
                    : new Color("#f8e7bd");
            c.A = 0.45f + 0.37f * s.Brightness;
            DrawRect(new Rect2(Mathf.Round(s.X * _w), Mathf.Round(y), s.Size * 1.3f, s.Size * 1.3f), c);
        }

        // bancos de nuvem em blocos (3 camadas, como no original)
        DrawCloudRow(0, 5f, 0.80f, new[] { "#202a4a", "#283752", "#344462", "#455471" }, t);
        DrawCloudRow(1, 7f, 0.873f, new[] { "#273957", "#344965", "#445773", "#596a82" }, t);
        DrawCloudRow(2, 9f, 0.946f, new[] { "#354863", "#49617a", "#60788c", "#809498" }, t);
    }

    private void DrawCloudRow(int row, float cell, float horizonFactor, string[] colors, float t)
    {
        float horizon = _h * horizonFactor;
        float shift = t * (0.5f + row * 0.3f);
        float bottom = _h + 5f;
        Color[] cols = new Color[colors.Length];
        for (int i = 0; i < colors.Length; i++) cols[i] = new Color(colors[i]);

        for (float x = 0; x < _w + cell; x += cell)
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
