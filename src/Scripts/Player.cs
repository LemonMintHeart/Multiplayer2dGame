using Godot;
using Multiplayer2DGame.components;
using Multiplayer2DGame.scripts;

namespace Multiplayer2DGame.Scripts;

public partial class Player : CharacterBody2D
{
	[Export] public PlayerInputSynchronizerComponent InputSynchronizer { get; set; } // 玩家输入同步组件
	[Export] private Node2D _weaponRoot;
	[Export] private Timer _fireRateTimer;

	private PackedScene _bulletScene = ResourceLoader.Load<PackedScene>("uid://5o1sqv3stj82");
	
	public int InputMultiAuthority { get; set; } // 输入权限

	public override void _Ready()
	{
		// 设置输入权限
		InputSynchronizer.SetMultiplayerAuthority(InputMultiAuthority);
	}

	public override void _PhysicsProcess(double delta)
	{
		// 服务器处理同步数据
		if (IsMultiplayerAuthority()) {
			// 玩家移动
			Velocity = InputSynchronizer.MoveDirection * 100;
			MoveAndSlide();
			// 玩家射击
			if (InputSynchronizer.IsAttackPressed) {
				TryCreateBullet();
			}
		}
		
		// 所有对等端实时更新
		// 武器瞄准
		Vector2 aimPosition = _weaponRoot.GlobalPosition + InputSynchronizer.AimDirection;
		_weaponRoot.LookAt(aimPosition);
	}

	private void TryCreateBullet()
	{
		if (!_fireRateTimer.IsStopped()) return;
		
		Bullet bullet = (Bullet)_bulletScene.Instantiate();
		bullet.GlobalPosition = _weaponRoot.GlobalPosition;
		bullet.Initialize(InputSynchronizer.AimDirection);
		GetParent().AddChild(bullet,true); // 第二个参数为true：会为节点生成一个有效的节点名称
		_fireRateTimer.Start();
	}
}