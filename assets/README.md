# assets/ — onde vão os PNGs

O código carrega as texturas desta pasta **pelo nome do arquivo**. Enquanto um arquivo
não existir, o jogo usa um placeholder (o pixel map do original) e avisa no Output:

```
[SkyPatrol] 4 sprite(s) sem PNG em assets/ (placeholders no lugar): enemy_boss, ...
```

## Arquivos esperados

| Arquivo | Usado por | Tamanho de jogo | Dica |
|---|---|---|---|
| `player.png` | nave do jogador | 42 px de largura | pixel art, apontando para cima |
| `player_flame.png` | chama do motor | pequeno | fica abaixo da nave; opcional |
| `enemy_scout.png` | drone comum | 35 px | o mais frequente na tela |
| `enemy_heavy.png` | drone pesado | 53 px | lê melhor se for mais "gordo" que o scout |
| `enemy_boss.png` | boss (a cada 4ª onda) | até 126 px | também alimenta a barra de vida |
| `shot_player.png` | tiro do jogador | 6 px de largura | verde claro no original |
| `shot_enemy.png` | tiro inimigo | 10 px | rosa/magenta no original |
| `item_shield.png` | item de escudo | 18 px | |
| `item_power.png` | item de tiro triplo | 18 px | |
| `explosion.png` | partícula de explosão | 12 px | uma partícula; a engine multiplica |

Nomes diferentes? Troque a tabela `Expected` em `Scripts/Textures.cs`.

## Importação no Godot

1. Copie os PNGs para cá.
2. Abra o projeto no Godot — ele importa sozinho e gera `*.png.import`.
3. **Filter = Nearest** para pixel art (o projeto já força isso em
   `rendering/textures/canvas_textures/default_texture_filter=0`, e cada `Sprite2D`
   também é marcado como `Nearest` no código).
4. Fundo transparente. A escala de jogo é aplicada por código conforme a tabela acima,
   então qualquer resolução serve — a proporção é preservada pela largura.
