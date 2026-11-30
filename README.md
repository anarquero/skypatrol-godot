# Sky Patrol — Godot 4.7 / C#

Porte do arcade web **云上巡航 (Sky Patrol)** para Godot 4.7.2 com C#.

> **Este branch (`feat/nodes-and-sprites`) troca a demo "tudo em código" por um jogo
> Godot de verdade**: as entidades são nós (`CharacterBody2D` + `CollisionShape2D` +
> `Sprite2D`, `Area2D`), os sprites vêm de PNGs em `assets/`, e a colisão usa a física
> do Godot em vez de comparação de distância. A `main` mantém a versão anterior, em que
> tudo era desenhado em `_Draw`.

## Como rodar

1. Godot **4.7.2 (.NET)** → *Import* → aponte para esta pasta (`project.godot`).
2. `F5`. (O Godot compila o `.csproj` sozinho na primeira vez; precisa do .NET SDK 8.)

Controles: **WASD / setas**, **mouse ou toque** (arrastar), **Esc/P** pausa.
O tiro é automático, como no original.

## Árvore de nós

Montada em código (`Scripts/Main.cs` + `Scripts/SceneFactory.cs`) para não depender de
um `.tscn` gigante. `Scenes/Main.tscn` tem uma linha só: o script.

```
Main (Node2D)                     Main.cs
├── Background (Node2D)
│   ├── Sky (TextureRect)         gradiente gerado (GradientTexture2D)
│   └── Stars (Starfield)         estrelas + bancos de nuvem (_Draw)
├── Actors (Node2D)               tudo que joga/vive aqui
│   └── Player (CharacterBody2D)  ← o que você pediu
│       ├── CollisionShape2D      CircleShape2D r=13 (recurso de forma)
│       ├── Sprite2D              player.png
│       └── Flame (Sprite2D)      player_flame.png
├── Sfx (Node)                    áudio sintetizado
├── HUD (CanvasLayer)             placar, vidas, overlays, barra do boss
└── Game (Node2D)                 orquestra ondas, spawn, placar
```

Entidades criadas em runtime pela `SceneFactory`, todas `Area2D` + `CollisionShape2D` +
`Sprite2D` dentro de `Actors/`:

| Nó | Colisão | Contra |
|---|---|---|
| `Enemy` | CircleShape2D | recebe tiro (`AreaEntered`) |
| `PlayerShot` | RectangleShape2D 6×13 | detecta `Enemy` |
| `EnemyBolt` | CircleShape2D r=5 | detecta o `CharacterBody2D` do jogador |
| `Pickup` | RectangleShape2D 18×18 | detecta o jogador |
| `Explosion` | — (CPUParticles2D one-shot) | — |

Camadas de física: `1` jogador · `2` tiro do jogador · `4` inimigos · `8` tiros
inimigos · `16` itens.

## Sprites

Coloque os PNGs em **`assets/`** — a tabela completa de nomes e tamanhos está em
[`assets/README.md`](assets/README.md). Enquanto um arquivo não existir, o jogo usa como
placeholder o pixel map do original e **avisa no Output**:

```
[SkyPatrol] 4 sprite(s) sem PNG em assets/ (placeholders no lugar): enemy_boss, ...
```

Trocar nomes de arquivo: array `Expected` em `Scripts/Textures.cs`.

## State machine

`Player` já tem o que uma FSM precisa: `Velocity`, `MoveAndSlide()`,
`TakeDamage()`, `Heal()`, `GrantBoost()`, `InvincibleTime`, `IsBoosting`, e os sinais
`Damaged` / `Died`. O `_PhysicsProcess` de hoje é só input → `Velocity` → `MoveAndSlide`;
depois basta trocar esse trecho por `_state.PhysicsUpdate(delta)`.

## O que veio do original (números em `Scripts/Config.cs`)

| Sistema | Original (JS) |
|---|---|
| Jogador | 360 px/s, clamp 20/23 px, tilt com lerp |
| Tiro | automático, 660 px/s, cadência 0,153 s |
| Boost | 3 tiros em leque, 0,106 s, 8 s |
| Inimigos | scout 2 HP, heavy 5 + onda/4, boss 48 + 3·onda |
| Ondas | a cada 17 s; boss a cada 4ª |
| Spawn | 1,12 − 0,087·onda (mín 0,29 s) ×0,75–1,25 |
| Tiro inimigo | mira no jogador, 111 + 9·onda (máx 207) px/s |
| Drops | a cada 10 kills; escudo só se vida < 3 |
| Vidas | 3, invencibilidade 1,35 s piscando |
| Pontuação | 100 / 250 / 1400 |

## Verificação

```bash
dotnet build                            # compila contra GodotSharp 4.7.2
python3 tools/check_node_paths.py .     # confere os GetNode() contra a árvore montada
```

`tools/check_node_paths.py` existe porque a engine **não roda no ambiente onde este
branch foi escrito**: ele modela a árvore de `Main.cs`/`SceneFactory.cs` e valida cada
caminho de nó usado no código. Ele não substitui abrir no Godot — substitui o "typo em
`GetNode` que só aparece em runtime".

## Estrutura

```
project.godot              configuração da engine
SkyPatrol.csproj           net8.0, Godot.NET.Sdk 4.7.2
Scenes/Main.tscn           uma linha: script = Main.cs
assets/                    ← SEUS PNGs (nomes na tabela)
Scripts/Config.cs          todos os números de balanceamento
Scripts/Main.cs            monta a árvore
Scripts/SceneFactory.cs    cria as entidades em código
Scripts/Game.cs            ondas, spawn, placar
Scripts/HUD.cs             placar, vidas, overlays, barra do boss
Scripts/Textures.cs        carrega assets/ com fallback e aviso
Scripts/Player/Player.cs   CharacterBody2D
Scripts/Enemies/Enemy.cs   Area2D
Scripts/Combat/            PlayerShot, EnemyBolt, Pickup
Scripts/Effects/Explosion.cs
Scripts/World/Starfield.cs fundo (estrelas + nuvens)
Scripts/Sfx.cs             áudio sintetizado
tools/check_node_paths.py  verificador estático de caminhos de nó
```

## Limites conhecidos

- Nunca rodou numa engine real (ver "Verificação"): o primeiro `F5` é seu.
- Sem state machine — é o próximo passo, de propósito seu.
- Sem pooling: tiros e explosões são `QueueFree()` + nova instância.
