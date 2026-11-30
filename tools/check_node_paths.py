#!/usr/bin/env python3
"""Confere os caminhos GetNode() do projeto contra a árvore que Main.cs/SceneFactory.cs
realmente montam. Não roda a engine — modela a árvore a partir do código.

Uso: python3 tools/check_node_paths.py .
"""
import re, sys, pathlib

root = pathlib.Path(sys.argv[1] if len(sys.argv) > 1 else ".")
scripts = {p: p.read_text() for p in root.rglob("Scripts/**/*.cs")}

TREE = {
    "Main": {
        "Background": {"Sky": {}, "Stars": {}},
        "Actors": {"Player": {"CollisionShape2D": {}, "Sprite2D": {}, "Flame": {}}},
        "Sfx": {},
        "HUD": {},
        "Game": {},
    }
}

FACTORY_CHILDREN = {
    "Player": {"CollisionShape2D", "Sprite2D", "Flame"},
    "Enemy": {"CollisionShape2D", "Sprite2D"},
    "PlayerShot": {"CollisionShape2D", "Sprite2D"},
    "EnemyBolt": {"CollisionShape2D", "Sprite2D"},
    "Pickup": {"CollisionShape2D", "Sprite2D"},
    "Explosion": set(),
    "Starfield": set(),
}

RUNTIME_UNDER_ACTORS = {"Enemy", "PlayerShot", "EnemyBolt", "Pickup", "Explosion"}

errors = []

def walk(node, parts):
    cur = node
    for part in parts:
        if part not in cur:
            return False
        cur = cur[part]
    return True

for path, text in scripts.items():
    cls = re.search(r'class (\w+)', text)
    class_name = cls.group(1) if cls else path.stem

    for m in re.finditer(r'(?<!_root\.)GetNode<(\w+)>\"([^\"]+)\"\)', text):
        typ, node_path = m.group(1), m.group(2)

        # Chamado a partir do próprio nó (Player -> "Sprite2D"): caminho relativo.
        if "/" not in node_path and class_name in FACTORY_CHILDREN:
            if node_path not in FACTORY_CHILDREN[class_name]:
                errors.append(f"{path.name} [{class_name}]: filho '{node_path}' não é criado pela SceneFactory")
            continue

        # Chamado a partir da raiz da cena (Main), inclusive via _root.
        if walk(TREE, node_path.split("/")):
            continue

        parts = node_path.split("/")
        if "Actors" in parts:
            idx = parts.index("Actors")
            rest = parts[idx + 1:]
            if rest and rest[0] == "Player" and walk(TREE, ["Main", "Actors", "Player"]):
                continue
            if rest and rest[0] in RUNTIME_UNDER_ACTORS:
                continue

        errors.append(f"{path.name} [{class_name}]: GetNode<{typ}>('{node_path}') não existe")

factory = (root / "Scripts" / "SceneFactory.cs").read_text()
created_names = set(re.findall(r'Name = "(\w+)"', factory))
for entity, children in FACTORY_CHILDREN.items():
    for child in children:
        if child not in created_names:
            errors.append(f"SceneFactory não cria o nó '{child}' esperado em {entity}")

print("== árvore modelada (estática):")
def show(node, indent=0):
    for k, v in node.items():
        print("  " * indent + f"- {k}")
        show(v, indent + 1)
show(TREE)

if errors:
    print(f"\n== {len(errors)} PROBLEMA(S):")
    for e in sorted(set(errors)):
        print("  ! " + e)
    sys.exit(1)

print("\n== OK: todos os caminhos GetNode existem na árvore montada por Main.cs/SceneFactory.cs")
