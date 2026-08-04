using Godot;

namespace Multiplayer2DGame.scripts.components;

[GlobalClass, Icon("res://addons/at-icons/node/joypad.svg")]
public partial class PlayerInputSynchronizerComponent : MultiplayerSynchronizer
{
	[Export] private Node2D _weaponRoot;
	
	public Vector2 MoveDirection { get; private set; }
	public Vector2 AimDirection { get; private set; }
	public bool IsAttackPressed { get; private set; }

	public override void _Ready()
	{
		MoveDirection = Vector2.Zero;
		AimDirection = Vector2.Right;
	}

	// Called every frame. 'delta' is the elapsed time since the previous frame.
	public override void _Process(double delta)
	{
		// 判断当前对等端是否为多人游戏的权威端
		if (IsMultiplayerAuthority()) {
			GatherInput();
		}
	}

	private void GatherInput()
	{
		MoveDirection = Input.GetVector("move_left", "move_right", "move_up", "move_down");
		AimDirection = _weaponRoot.GlobalPosition.DirectionTo(_weaponRoot.GetGlobalMousePosition());
		IsAttackPressed = Input.IsActionPressed("attack");
	}
}