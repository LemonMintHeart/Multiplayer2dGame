using Godot;
using Multiplayer2DGame.components;

namespace Multiplayer2DGame.Scripts;

public partial class Player : CharacterBody2D
{
	[Export] public PlayerInputSynchronizerComponent InputSync { get; set; } // 玩家输入同步组件
	[Export] private Node2D _weaponRoot;

	public int InputMultiAuth { get; set; } // 输入权限

	public override void _Ready()
	{
		// 设置输入权限
		InputSync.SetMultiplayerAuthority(InputMultiAuth);
	}

	public override void _PhysicsProcess(double delta)
	{
		// 服务器处理同步数据
		if (IsMultiplayerAuthority()) {
			// 玩家移动
			Velocity = InputSync.MoveDirection * 100;
			MoveAndSlide();
		}
		
		// 所有对等端实时更新
		// 武器瞄准
		Vector2 aimPosition = _weaponRoot.GlobalPosition + InputSync.AimDirection;
		_weaponRoot.LookAt(aimPosition);
	}
}