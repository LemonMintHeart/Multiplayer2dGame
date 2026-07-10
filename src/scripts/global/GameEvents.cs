using Godot;

namespace Multiplayer2DGame.scripts.global;

public partial class GameEvents : Node
{
    [Signal]
    public delegate void EnemyDiedEventHandler();

    // 提供一个静态实例访问器
    public static GameEvents Instance { get; private set; }

    public override void _EnterTree()
    {
        Instance = this;
    }

    public override void _ExitTree()
    {
        Instance = null;
    }

    public void EmitEnemyDied()
    {
        EmitSignal(nameof(EnemyDied));
    }
}