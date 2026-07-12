using System.Diagnostics;
using Godot;
using Multiplayer2DGame.scripts.components;

namespace Multiplayer2DGame.scripts.entities;

public partial class Player : CharacterBody2D
{
	[Export] public PlayerInputSynchronizerComponent InputSynchronizer { get; set; } // 玩家输入同步组件
	[Export] private HealthComponent _healthComponent;
	[Export] private AnimationPlayer _animationPlayer;
	[Export] private Node2D _visuals;
	[Export] private Node2D _weaponRoot;
	[Export] private Timer _fireRateTimer;

	private PackedScene _bulletScene = ResourceLoader.Load<PackedScene>("uid://5o1sqv3stj82");
	
	public int InputMultiAuthority { get; set; } // 输入权限

	public override void _Ready()
	{
		// 设置输入权限
		InputSynchronizer.SetMultiplayerAuthority(InputMultiAuthority);

		if (IsMultiplayerAuthority()) {
			_healthComponent.Died += OnDied;
		}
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
				TryFire();
			}
		}
		
		// 所有对等端实时更新
		UpdateAimPosition();
	}

	// 更新瞄准位置
	private void UpdateAimPosition()
	{
		// 武器瞄准
		Vector2 aimDirection = InputSynchronizer.AimDirection;
		Vector2 aimPosition = _weaponRoot.GlobalPosition + aimDirection;
		_visuals.Scale = aimDirection.X > 0 ? new Vector2(1, 1) : new Vector2(-1, 1);
		_weaponRoot.LookAt(aimPosition);
	}

	private void TryFire()
	{
		if (!_fireRateTimer.IsStopped()) return;
		
		// 创建子弹
		CreateBullet();
		
		// 播放开火动画
		Rpc(MethodName.PlayFireAnimation);
	}

	private void CreateBullet()
	{
		Bullet bullet = (Bullet)_bulletScene.Instantiate();
		bullet.GlobalPosition = _weaponRoot.GlobalPosition;
		bullet.Initialize(InputSynchronizer.AimDirection);
		GetParent().AddChild(bullet,true); // 第二个参数为true：会为节点生成一个有效的节点名称
		_fireRateTimer.Start();
	}

	[Rpc(CallLocal = true, TransferMode = MultiplayerPeer.TransferModeEnum.Unreliable)]
	private void PlayFireAnimation()
	{
		if (_animationPlayer.IsPlaying()) {
			_animationPlayer.Stop();
		}
		_animationPlayer.Play("fire");
	}

	private void OnDied()
	{
		Debug.Print("玩家死亡");
	}
}