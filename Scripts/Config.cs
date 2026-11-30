// Valores tirados do jogo original (game.js) — NÃO são chute.
// Se quiser rebalancear, mexa aqui: é o único lugar com números de gameplay de tiro/onda.
public static class Config
{
    // --- Jogador ---
    public const float PlayerSpeed = 360f;          // px/s no teclado
    public const float PlayerRadius = 13f;          // colisão com tiros inimigos
    public const float PlayerClampX = 20f;
    public const float PlayerClampYTop = 23f;
    public const float PlayerClampYBottom = 22f;    // medido a partir do fundo
    public const float InvincibleTime = 1.35f;      // s após tomar dano
    public const float ShipSize = 42f;
    public const float StartX = 0.5f, StartY = 0.79f;

    // --- Tiro do jogador (automático) ---
    public const float ShotSpeed = 660f;
    public const float ShotCooldown = 0.153f;
    public const float ShotCooldownBoost = 0.106f;
    public const float BoostTime = 8f;              // duração do item "power"

    // --- Vida / pontuação ---
    public const int StartLives = 3;
    public const int MaxLives = 3;
    public const int ScoreScout = 100;
    public const int ScoreHeavy = 250;
    public const int ScoreBoss = 1400;

    // --- Inimigos ---
    public const float ScoutSize = 35f;
    public const float HeavySize = 53f;
    public const float BossMaxSize = 126f;
    public const float BossSizeFactor = 0.33f;
    public const float ScoutSpeedMin = 68f, ScoutSpeedMax = 119f;
    public const float HeavySpeedMin = 41f, HeavySpeedMax = 65f;
    public const float BossSpeed = 75f;
    public const float WaveSpeedBonus = 3f;         // + por onda
    public const float EnemySway = 36f;             // amplitude do seno horizontal
    public const float EnemySwayFreq = 2.1f;
    public const float BossSwayFactor = 0.24f;      // fração da largura
    public const float BossSwayFreq = 0.72f;
    public const float BossStopAt = 0.21f;          // fração da altura

    // --- Tiro inimigo ---
    public const float BoltSpeedBase = 111f;
    public const float BoltSpeedPerWave = 9f;
    public const float BoltSpeedMax = 207f;
    public const float BoltRadius = 13f;
    public static readonly float[] BossSpread = { -0.57f, -0.285f, 0f, 0.285f, 0.57f };
    public static readonly float[] HeavySpread = { -0.21f, 0.21f };

    // --- Ondas ---
    public const float WaveDuration = 17f;
    public const int BossEveryNWaves = 4;
    public const float FirstEnemyDelay = 0.74f;
    public const float HeavyChanceBase = 0.13f;
    public const float HeavyChancePerWave = 0.07f;
    public const float HeavyChanceMax = 0.68f;
    public const float SpawnIntervalBase = 1.12f;
    public const float SpawnIntervalPerWave = 0.087f;
    public const float SpawnIntervalMin = 0.29f;
    public const float SpawnIntervalDuringBoss = 3.1f;

    // --- Itens ---
    public const float ItemFallSpeed = 74f;
    public const float ItemRadius = 23f;

    // --- Boss ---
    public const float BossHpBase = 48f;
    public const float BossHpPerWave = 3f;
    public const float HeavyHpBase = 5f;
    public const float HeavyHpPerWaveDiv = 4f;      // +1 HP a cada 4 ondas
    public const float ScoutHp = 2f;
    public const float BossFireCooldown = 1.02f;
    public const float BossFirstFire = 1.8f;

    // --- Arena ---
    public const float ArenaW = 1280f;
    public const float ArenaH = 720f;
    public const float MaxDt = 1f / 30f;            // o original trava o dt em 0.033
}
