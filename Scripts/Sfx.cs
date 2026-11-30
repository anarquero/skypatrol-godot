using Godot;
using System.Collections.Generic;

// Efeitos sonoros sintetizados em runtime (o original usa WebAudio com oscillators).
// Mesma ideia: um "tone" com frequência que cai/sobe e envelope exponencial.
// Não precisa de nenhum arquivo de áudio no repositório.
public partial class Sfx : Node
{
    public static Sfx? Instance { get; private set; }

    private const int SampleRate = 22050;
    private readonly RandomNumberGenerator _rng = new();
    private readonly List<AudioStreamPlayer> _pool = new();
    private int _next;
    public bool Enabled = true;

    public override void _Ready()
    {
        Instance = this;
        ProcessMode = ProcessModeEnum.Always;   // som dos botões funciona com o jogo pausado
        _rng.Randomize();
        // 12 vozes polifônicas: tiros curtos e muitos ao mesmo tempo.
        for (int i = 0; i < 12; i++)
        {
            var p = new AudioStreamPlayer { VolumeDb = -8f, MaxPolyphony = 1 };
            AddChild(p);
            _pool.Add(p);
        }
    }

    /// <summary>Um tom que vai de `from` Hz para `to` Hz em `duration` segundos.</summary>
    public static void Tone(float from, float to, float duration, float volume = 0.065f, WaveShape shape = WaveShape.Triangle)
    {
        Instance?.PlayTone(from, to, duration, volume, shape);
    }

    public enum WaveShape { Triangle, Square, Saw, Sine }

    private void PlayTone(float from, float to, float duration, float volume, WaveShape shape)
    {
        if (!Enabled || duration <= 0f) return;

        int frames = Mathf.Max(2, (int)(SampleRate * duration));
        var data = new byte[frames * 2];
        double phase = 0.0;
        for (int i = 0; i < frames; i++)
        {
            float t = (float)i / frames;
            // mesmo decaimento do original: volume * 0.001^t
            float env = volume * Mathf.Pow(0.001f, t);
            float freq = from * Mathf.Pow(to / from, t);   // exponentialRamp
            phase += freq / SampleRate;
            if (phase > 1.0) phase -= 1.0;
            float s = shape switch
            {
                WaveShape.Square => phase < 0.5 ? 1f : -1f,
                WaveShape.Saw => (float)(phase * 2.0 - 1.0),
                WaveShape.Sine => (float)Mathf.Sin(phase * Mathf.Tau),
                _ => (float)(4.0 * System.Math.Abs(phase - 0.5) - 1.0),
            };
            short v = (short)(Mathf.Clamp(s * env * 32767f, -32767f, 32767f));
            data[i * 2] = (byte)(v & 0xFF);
            data[i * 2 + 1] = (byte)((v >> 8) & 0xFF);
        }

        var player = _pool[_next];
        _next = (_next + 1) % _pool.Count;

        var stream = new AudioStreamWav
        {
            Format = AudioStreamWav.FormatEnum.Format16Bits,
            MixRate = SampleRate,
            Stereo = false,
            Data = data,
        };
        player.Stream = stream;
        player.Play();
    }

    // "Atalhos" com os mesmos valores do jogo original.
    public static void Shoot() => Tone(420, 260, 0.05f, 0.018f, WaveShape.Square);
    public static void HitEnemy() => Tone(160, 55, 0.14f, 0.075f, WaveShape.Square);
    public static void KillBoss() => Tone(260, 700, 0.6f, 0.14f, WaveShape.Triangle);
    public static void Hurt() => Tone(165, 69, 0.28f, 0.12f, WaveShape.Saw);
    public static void Pickup() => Tone(400, 850, 0.2f);
    public static void StartGame() => Tone(260, 650, 0.23f);
    public static void GameOver() => Tone(230, 75, 0.55f, 0.12f, WaveShape.Sine);
    public static void WaveBlip() => Tone(370, 740, 0.17f);
}
