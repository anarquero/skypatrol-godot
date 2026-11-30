using Godot;

namespace SkyPatrol;

// HUD 100% em código (sem .tscn para a UI): mais fácil de ler no diff e de mudar depois.
public partial class HUD : CanvasLayer
{
    public event System.Action? RestartPressed;
    public event System.Action? PausePressed;
    public event System.Action? SoundPressed;

    private Label _score = null!, _best = null!, _wave = null!;
    private Control _intro = null!, _overlay = null!;
    private Label _overlayTitle = null!, _overlayDetail = null!;
    private Button _overlayButton = null!, _pauseButton = null!, _soundButton = null!;
    private ProgressBar _bossBar = null!;
    private readonly Label[] _lifeIcons = new Label[3];
    private bool _overlayIsPause = true;

    public override void _Ready()
    {
        Layer = 10;
        ProcessMode = ProcessModeEnum.Always;   // os botões precisam funcionar com o jogo pausado
        BuildTopBar();
        BuildBossBar();
        BuildIntro();
        BuildOverlay();
        SetSound(true);
        HideBossBar();
    }

    private static Label MakeLabel(string text, int size, Color color) => new()
    {
        Text = text,
        LabelSettings = new LabelSettings { FontSize = size, FontColor = color },
        HorizontalAlignment = HorizontalAlignment.Left,
    };

    private static Button MakeButton(string text, int size = 18)
    {
        var b = new Button
        {
            Text = text,
            CustomMinimumSize = new Vector2(190, 46),
            FocusMode = Control.FocusModeEnum.None,
        };
        var sb = new StyleBoxFlat
        {
            BgColor = new Color("#dbea88"),
            BorderColor = new Color("#334238"),
            BorderWidthBottom = 3, BorderWidthTop = 3, BorderWidthLeft = 3, BorderWidthRight = 3,
            CornerRadiusTopLeft = 8, CornerRadiusTopRight = 8,
            CornerRadiusBottomLeft = 8, CornerRadiusBottomRight = 8,
            ContentMarginLeft = 14, ContentMarginRight = 14,
            ContentMarginTop = 8, ContentMarginBottom = 8,
        };
        var hover = (StyleBoxFlat)sb.Duplicate();
        hover.BgColor = new Color("#eaf8a6");
        var pressed = (StyleBoxFlat)sb.Duplicate();
        pressed.BgColor = new Color("#c9d97a");
        b.AddThemeStyleboxOverride("normal", sb);
        b.AddThemeStyleboxOverride("hover", hover);
        b.AddThemeStyleboxOverride("pressed", pressed);
        b.AddThemeColorOverride("font_color", new Color("#1d2a24"));
        b.AddThemeColorOverride("font_hover_color", new Color("#1d2a24"));
        b.AddThemeColorOverride("font_pressed_color", new Color("#1d2a24"));
        b.AddThemeFontSizeOverride("font_size", size);
        return b;
    }

    private void BuildTopBar()
    {
        var bar = new HBoxContainer
        {
            AnchorLeft = 0f, AnchorTop = 0f, AnchorRight = 1f, AnchorBottom = 0f,
            OffsetLeft = 18f, OffsetTop = 14f, OffsetRight = -18f, OffsetBottom = 60f,
        };
        bar.AddThemeConstantOverride("separation", 24);
        AddChild(bar);

        var scoreBox = new VBoxContainer();
        scoreBox.AddChild(MakeLabel("PLACAR", 12, new Color("#9fb0a8")));
        _score = MakeLabel("00000", 30, new Color("#fff3cf"));
        scoreBox.AddChild(_score);
        bar.AddChild(scoreBox);

        var bestBox = new VBoxContainer();
        bestBox.AddChild(MakeLabel("RECORDE", 12, new Color("#9fb0a8")));
        _best = MakeLabel("00000", 20, new Color("#dbea88"));
        bestBox.AddChild(_best);
        bar.AddChild(bestBox);

        bar.AddChild(new Control { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill });

        _wave = MakeLabel("", 16, new Color("#dbea88"));
        _wave.HorizontalAlignment = HorizontalAlignment.Right;
        _wave.CustomMinimumSize = new Vector2(220, 0);
        bar.AddChild(_wave);

        var livesBar = new HBoxContainer();
        livesBar.AddThemeConstantOverride("separation", 6);
        for (int i = 0; i < _lifeIcons.Length; i++)
        {
            _lifeIcons[i] = MakeLabel("◆", 22, new Color("#ff925d"));
            livesBar.AddChild(_lifeIcons[i]);
        }
        bar.AddChild(livesBar);

        _pauseButton = MakeButton("Pausa", 14);
        _pauseButton.CustomMinimumSize = new Vector2(92, 38);
        _pauseButton.Pressed += () => PausePressed?.Invoke();
        bar.AddChild(_pauseButton);

        _soundButton = MakeButton("Som", 14);
        _soundButton.CustomMinimumSize = new Vector2(88, 38);
        _soundButton.Pressed += () => SoundPressed?.Invoke();
        bar.AddChild(_soundButton);
    }

    private void BuildBossBar()
    {
        _bossBar = new ProgressBar
        {
            AnchorLeft = 0.5f, AnchorRight = 0.5f, AnchorTop = 0f, AnchorBottom = 0f,
            OffsetLeft = -135, OffsetRight = 135, OffsetTop = 82, OffsetBottom = 90,
            ShowPercentage = false,
            MaxValue = 100, Value = 100,
            Visible = false,
        };
        var bg = new StyleBoxFlat { BgColor = new Color("#402e50"), CornerRadiusTopLeft = 2, CornerRadiusTopRight = 2, CornerRadiusBottomLeft = 2, CornerRadiusBottomRight = 2 };
        var fill = new StyleBoxFlat { BgColor = new Color("#f78d9a"), CornerRadiusTopLeft = 2, CornerRadiusTopRight = 2, CornerRadiusBottomLeft = 2, CornerRadiusBottomRight = 2 };
        _bossBar.AddThemeStyleboxOverride("background", bg);
        _bossBar.AddThemeStyleboxOverride("fill", fill);
        AddChild(_bossBar);
    }

    private void BuildIntro()
    {
        _intro = new VBoxContainer
        {
            AnchorLeft = 0.5f, AnchorTop = 0.5f, AnchorRight = 0.5f, AnchorBottom = 0.5f,
            OffsetLeft = -330, OffsetRight = 330, OffsetTop = -190, OffsetBottom = 190,
            Alignment = BoxContainer.AlignmentMode.Center,
        };
        _intro.AddThemeConstantOverride("separation", 14);
        AddChild(_intro);

        var title = MakeLabel("SKY PATROL", 56, new Color("#fff3cf"));
        title.HorizontalAlignment = HorizontalAlignment.Center;
        _intro.AddChild(title);

        var sub = MakeLabel("云上巡航 · porte em Godot / C#", 18, new Color("#a4eee1"));
        sub.HorizontalAlignment = HorizontalAlignment.Center;
        _intro.AddChild(sub);

        var rules = MakeLabel("Desvie da chuva de tiros e derrube os drones.\nO tiro é automático: só importa para onde você voa.",
            20, new Color("#e8ece3"));
        rules.HorizontalAlignment = HorizontalAlignment.Center;
        _intro.AddChild(rules);

        var controls = MakeLabel("WASD / setas · mouse ou toque para arrastar · Esc pausa",
            16, new Color("#9fb0a8"));
        controls.HorizontalAlignment = HorizontalAlignment.Center;
        _intro.AddChild(controls);

        var center = new CenterContainer();
        var start = MakeButton("Começar", 22);
        start.CustomMinimumSize = new Vector2(240, 54);
        start.Pressed += () => RestartPressed?.Invoke();
        center.AddChild(start);
        _intro.AddChild(center);
    }

    private void BuildOverlay()
    {
        _overlay = new VBoxContainer
        {
            AnchorLeft = 0.5f, AnchorTop = 0.5f, AnchorRight = 0.5f, AnchorBottom = 0.5f,
            OffsetLeft = -260, OffsetRight = 260, OffsetTop = -110, OffsetBottom = 110,
            Alignment = BoxContainer.AlignmentMode.Center,
            Visible = false,
        };
        _overlay.AddThemeConstantOverride("separation", 12);
        AddChild(_overlay);

        var panel = new PanelContainer();
        panel.AddThemeStyleboxOverride("panel", new StyleBoxFlat
        {
            BgColor = new Color("#141c1acc"),
            BorderColor = new Color("#44565c"),
            BorderWidthTop = 1, BorderWidthBottom = 1, BorderWidthLeft = 1, BorderWidthRight = 1,
            CornerRadiusTopLeft = 10, CornerRadiusTopRight = 10,
            CornerRadiusBottomLeft = 10, CornerRadiusBottomRight = 10,
            ContentMarginLeft = 28, ContentMarginRight = 28,
            ContentMarginTop = 22, ContentMarginBottom = 22,
        });
        var col = new VBoxContainer();
        col.AddThemeConstantOverride("separation", 12);
        panel.AddChild(col);

        _overlayTitle = MakeLabel("", 32, new Color("#fff3cf"));
        _overlayTitle.HorizontalAlignment = HorizontalAlignment.Center;
        col.AddChild(_overlayTitle);

        _overlayDetail = MakeLabel("", 17, new Color("#dbea88"));
        _overlayDetail.HorizontalAlignment = HorizontalAlignment.Center;
        col.AddChild(_overlayDetail);

        var center = new CenterContainer();
        _overlayButton = MakeButton("Continuar", 20);
        _overlayButton.Pressed += () =>
        {
            if (_overlayIsPause) PausePressed?.Invoke();
            else RestartPressed?.Invoke();
        };
        center.AddChild(_overlayButton);
        col.AddChild(center);

        _overlay.AddChild(panel);
    }

    // ---- API chamada pelo Game ----

    public void SetScore(int score) => _score.Text = score.ToString("D5");
    public void SetBest(int best) => _best.Text = best.ToString("D5");

    public void SetLives(int lives)
    {
        for (int i = 0; i < _lifeIcons.Length; i++)
            _lifeIcons[i].Modulate = i < lives ? Colors.White : new Color(1f, 1f, 1f, 0.18f);
    }

    public void SetSound(bool on)
    {
        if (_soundButton != null) _soundButton.Text = on ? "Som on" : "Som off";
    }

    public void ShowBossBar(float hp, float maxHp)
    {
        _bossBar.Visible = true;
        _bossBar.MaxValue = Mathf.Max(1, maxHp);
        _bossBar.Value = hp;
    }

    public void HideBossBar() => _bossBar.Visible = false;

    public void ShowWave(string text)
    {
        _wave.Text = text;
        var tween = CreateTween();
        _wave.Modulate = Colors.White;
        tween.TweenInterval(1.2f);
        tween.TweenProperty(_wave, "modulate:a", 0.35f, 0.4f);
    }

    public void ShowIntro()
    {
        _intro.Visible = true;
        _overlay.Visible = false;
        _wave.Text = "";
        _pauseButton.Text = "Pausa";
    }

    public void HideOverlays()
    {
        _intro.Visible = false;
        _overlay.Visible = false;
        _pauseButton.Text = "Pausa";
    }

    public void ShowPaused()
    {
        _overlayIsPause = true;
        _overlayTitle.Text = "Pausa";
        _overlayDetail.Text = "Esc ou o botão abaixo para voltar";
        _overlayButton.Text = "Continuar";
        _overlay.Visible = true;
        _pauseButton.Text = "Voltar";
    }

    public void ShowGameOver(string detail)
    {
        _overlayIsPause = false;
        _overlayTitle.Text = "Fim de jogo";
        _overlayDetail.Text = detail;
        _overlayButton.Text = "Jogar de novo";
        _overlay.Visible = true;
    }
}
