using Godot;

namespace Multiplayer2DGame.components;

public partial class PlayerInputSynchronizerComponent : MultiplayerSynchronizer
{
	public Vector2 Direction { get; set; }

	public override void _Ready()
	{
		Direction = Vector2.Zero;
	}

	// Called every frame. 'delta' is the elapsed time since the previous frame.
	public override void _Process(double delta)
	{
		// 判断当前对等端是否为多人游戏的权威端
		if (IsMultiplayerAuthority()) {
			_gatherInput();
		}
	}

	private void _gatherInput()
	{
		Direction = Input.GetVector("move_left", "move_right", "move_up", "move_down");
	}
}