# Sky Patrol — Demo Godot 4.7 / C#

Porte jogável do arcade web **云上巡航 (Sky Patrol)** para Godot 4.7.2 com C#.
O objetivo desta demo é provar o *loop* completo do original dentro da engine, com as
mesmas regras e os mesmos números.

## Como rodar

1. Abra o Godot **4.7.2 (.NET)** → *Import* → aponte para esta pasta (`project.godot`).
2. Na primeira execução o Godot compila o projeto C# sozinho (precisa do .NET SDK 8).
3. `F5`.

Fora do editor, só para checar compilação:

```bash
dotnet build
```

Controles: **WASD / setas**, **mouse ou toque** (arrastar), **Esc/P** pausa.
O tiro é automático, como no original.

## O que foi portado do site

O jogo original é um único HTML com Canvas 2D. Li o `game.js` inteiro e portei:

| Sistema | Original (JS) | Aqui (C#) |
|---|---|---|
| Jogador | 360 px/s, clamp 20/23 px das bordas, tilt com lerp | `Config.PlayerSpeed`, `UpdatePlayer` |
| Tiro | automático, 660 px/s, cadência 0,153 s | `Config.ShotSpeed/ShotCooldown` |
| Boost do item | 3 tiros em leque, cadência 0,106 s, 8 s | `Config.ShotCooldownBoost/BoostTime` |
| Inimigos | scout 2 HP, heavy 5 + onda/4, boss 48 + 3·onda | `SpawnEnemy` |
| Ondas | a cada 17 s; boss a cada 4ª onda | `Config.WaveDuration/BossEveryNWaves` |
| Spawn | base 1,12 − 0,087·onda, mín 0,29 s, ×0,75–1,25 | `Update` |
| Tiro inimigo | mira no jogador, 111 + 9·onda (máx 207) px/s | `FireEnemy` |
| Spread | boss 5 tiros, heavy 2, scout 1 | `Config.BossSpread/HeavySpread` |
| Drops | a cada 10 kills; escudo só se vida < 3 | `Destroy` |
| Vidas | 3, invencibilidade de 1,35 s piscando | `Hurt` |
| Pontuação | 100 / 250 / 1400 + recorde salvo | `AddScore` |
| Estrelas | LCG seed 1607, 240 estrelas | `BuildStars` |
| Nuvens | 3 camadas de bancos com hash-noise | `DrawCloudRow` |

Sprites: os pixel maps do original (mesmas paletas) vivem em `Scripts/Art.cs` e a textura é
montada na memória — o repositório fica só texto, sem PNG binário.
Áudio: sintetizado em runtime (`Sfx.cs`), sem arquivos, imitando os osciladores WebAudio do site.

## O que ficou diferente (de propósito)

- **Sem planeta nem órbitas na tela de início.** O original desenha um planeta em pixel-noise
  com 5 anéis de órbita: é ~1/3 do código de arte e não influencia o jogo. Fora desta demo.
- **Canvas fixo 1280×720 com stretch `canvas_items`.** O site era responsivo e mudava o
  tamanho dos sprites por largura. Aqui o campo é fixo; clamps e spawn já leem `_w/_h`,
  então voltar a ser responsivo é mexer só em `Resize()`.
- **Sfx** não tenta reproduzir os timbres exatos, só a curva (frequência caindo + envelope).
- **HUD em código** (`HUD.cs`) em vez de `.tscn`, para o diff ficar legível.
- **Colisão por distância**, não `Area2D`: é como o original faz e mantém a demo curta.

## Estrutura

```
project.godot         configuração da engine
SkyPatrol.csproj      net8.0, Godot.NET.Sdk 4.7.2
Scenes/Main.tscn      Main (Game) + Sfx + HUD
Scripts/Config.cs     TODOS os números de balanceamento
Scripts/Game.cs       loop, colisões, ondas, desenho
Scripts/HUD.cs        placar, vidas, overlays (intro/pausa/fim)
Scripts/Sfx.cs        áudio sintetizado
Scripts/Art.cs        pixel maps -> textura
```

## Próximos passos naturais

1. Trocar `_Draw` por nós de cena (Sprite2D/Area2D) se o projeto for crescer.
2. Pooling de tiros e partículas (hoje são `List` com `RemoveAll` por frame).
3. Tela de início com o planeta, para fidelidade 100%.
4. `Config.cs` já está isolado: dá para virar `Resource` exportado no Inspector.
