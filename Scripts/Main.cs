using Godot;

namespace SkyPatrol;

// Raiz da cena: monta Background + Actors + Player + HUD e entrega ao Game.
// Main.tscn tem uma linha só (script = este). Montar aqui evita um .tscn gigante que
// quebra fácil de editar à mão.
public partial class Main : Node2D
{
    public override void _Ready()
    {
        Textures.LoadAll();

        var background = SceneFactory.CreateBackground();
        AddChild(background);

        var actors = new Node2D { Name = "Actors" };
        AddChild(actors);

        var player = SceneFactory.CreatePlayer();
        actors.AddChild(player);

        var sfx = new Sfx { Name = "Sfx" };
        AddChild(sfx);

        var hud = new HUD { Name = "HUD" };
        AddChild(hud);

        var game = new Game { Name = "Game" };
        AddChild(game);
    }
}
