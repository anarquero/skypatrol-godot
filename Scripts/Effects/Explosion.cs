using Godot;

namespace SkyPatrol;

// Explosão: um CPUParticles2D one-shot que se apaga sozinho.
// Substitui a lista de partículas que a versão "tudo em _Draw" desenhava na mão.
public partial class Explosion : CpuParticles2D
{
    public override void _Ready()
    {
        Texture = Textures.Get(Textures.Explosion);
        OneShot = true;
        LocalCoords = false;
        Emitting = true;
        Finished += QueueFree;
    }

    // Valores do original (25/21/66/14 partículas, vida 0.22–0.67 s).
    public void Setup(int amount, Color[] colors, bool cold)
    {
        Amount = Mathf.Max(4, amount);
        Lifetime = 0.55;
        LifetimeRandomness = 0.45;
        Explosiveness = 1f;
        Direction = new Vector2(0, -1);
        Spread = 180f;
        InitialVelocityMin = 25f;
        InitialVelocityMax = 195f;
        Gravity = new Vector2(0, 0);
        ScaleAmountMin = cold ? 1.2f : 1.0f;
        ScaleAmountMax = 3.4f;
        EmissionColors = colors;
    }
}
