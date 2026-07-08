using Godot;
using Multiplayer2DGame.components;
using Multiplayer2DGame.scripts;

namespace Multiplayer2DGame.Scripts;

public partial class Player : CharacterBody2D
{
	[Export] public PlayerInputSynchronizerComponent InputSynchronizer { get; set; } // 玩家输入同步组件
	[Export] private Node2D _weaponRoot;

	private PackedScene _bulletScene = ResourceLoader.Load<PackedScene>("uid://5o1sqv3stj82");

	private Node _bulletContainer;
	
	public int InputMultiAuthority { get; set; } // 输入权限

	public override void _Ready()
	{
		// 初始化节点
		_bulletContainer = GetTree().CurrentScene.GetNode<Node>("BulletContainer");
		
		// 设置输入权限
		InputSynchronizer.SetMultiplayerAuthority(InputMultiAuthority);
	}

	public override void _Input(InputEvent @event)
	{
		if (@event.IsActionPressed("attack")) {
			CreateBullet();
		}
	}

	public override void _PhysicsProcess(double delta)
	{
		// 服务器处理同步数据
		if (IsMultiplayerAuthority()) {
			// 玩家移动
			Velocity = InputSynchronizer.MoveDirection * 100;
			MoveAndSlide();
		}
		
		// 所有对等端实时更新
		// 武器瞄准
		Vector2 aimPosition = _weaponRoot.GlobalPosition + InputSynchronizer.AimDirection;
		_weaponRoot.LookAt(aimPosition);
	}

	private void CreateBullet()
	{
		Bullet bullet = (Bullet)_bulletScene.Instantiate();
		bullet.GlobalPosition = _weaponRoot.GlobalPosition;
		_bulletContainer.AddChild(bullet);
		bullet.Initialize(InputSynchronizer.AimDirection);
	}
}