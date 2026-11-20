using Game.Core.Session;
using Godot;

namespace Game.Gameplay.Services;

/// <summary>
/// Autoload: state that outlives any one scene. For now just the story/dialogue flags,
/// which the dialogue runner reads and writes and the save file stores.
/// </summary>
public partial class GameState : Node
{
    public const string NodePath = "/root/GameState";

    public FlagStore Flags { get; } = new();

    public static GameState Of(Node anyNode) => anyNode.GetNode<GameState>(NodePath);
}
