using Godot;
using Multiplayer2DGame.components;

namespace Multiplayer2DGame.Scripts;

public partial class Player : CharacterBody2D
{
	public PlayerInputSynchronizerComponent InputSync { get; set; } // 玩家输入同步组件

	public int InputMultiAuth { get; set; } // 输入权限

	public override void _Ready()
	{
		// 初始化节点
		InputSync = GetNode<PlayerInputSynchronizerComponent>("Components/PlayerInputSynchronizerComponent");

		// 设置输入权限
		InputSync.SetMultiplayerAuthority(InputMultiAuth);

		// 设置是否运行PhysicsProcess方法，只有服务器才执行移动逻辑
		SetPhysicsProcess(IsMultiplayerAuthority());
	}

	public override void _PhysicsProcess(double delta)
	{
		Velocity = InputSync.Direction * 100;
		MoveAndSlide();
	}
}