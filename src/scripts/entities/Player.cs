using Godot;
using Multiplayer2DGame.scripts.components;
using Multiplayer2DGame.scripts.main;
using Multiplayer2DGame.scripts.managers;

namespace Multiplayer2DGame.scripts.entities;

[GlobalClass, Icon("res://addons/at-icons/node2d/person_body.svg")]
public partial class Player : CharacterBody2D
{
	private const float BaseFireRate = 0.25f;
	private const int BaseBulletDamage = 1;
	private const float BaseMovementSpeed = 100;
	
	[Signal]
	public delegate void PlayerDiedEventHandler();
	
	[Export] public PlayerInputSynchronizerComponent InputSynchronizer { get; set; } // 玩家输入同步组件
	[Export] public HealthComponent HealthComponent { get; private set; }
	[Export] private AnimationPlayer _bodyAnimationPlayer;
	[Export] private AnimationPlayer _weaponAnimationPlayer;
	[Export] private Node2D _visuals;
	[Export] private Node2D _weaponRoot;
	[Export] private Timer _fireRateTimer;
	[Export] private Marker2D _barrelPosition;
	[Export] private HurtBoxComponent _hurtBoxComponent;
	[Export] private CollisionShape2D _activationCollisionShape;
	
	[Export] private Label _playerNameLabel;

	private PackedScene _bulletScene = ResourceLoader.Load<PackedScene>("uid://5o1sqv3stj82");
	private PackedScene _muzzleFlashScene = ResourceLoader.Load<PackedScene>("uid://beuujk5188e2g");
	private PackedScene _groundParticlesScene = ResourceLoader.Load<PackedScene>("uid://chytgj4xilsce");
	
	private bool _isDying;
	
	public int InputMultiAuthority { get; set; } // 输入权限
	public string DisplayName { get; set; }
	public bool IsRespawn { get; set; }

	public override void _Ready()
	{
		if (IsMultiplayerAuthority()) {
			HealthComponent.Died += OnDiedAsync;
			_hurtBoxComponent.HurtReceived += OnHurtReceived;

			if (IsRespawn) {
				HealthComponent.CurrentHealth = 1;
			}
		}
		
		// 设置输入权限
		InputSynchronizer.SetMultiplayerAuthority(InputMultiAuthority);
		
		// 设置当前玩家的激活区域为开启状态
		_activationCollisionShape.Disabled = !InputSynchronizer.IsMultiplayerAuthority();

		// 判断是否显示玩家名称
		if (Multiplayer.MultiplayerPeer is OfflineMultiplayerPeer || // 如果是单人游戏
		    InputSynchronizer.IsMultiplayerAuthority()) // 如果是多人游戏中的当前玩家
		{
			_playerNameLabel.Visible = false; // 不显示名称
		} else { // 如果是多人游戏中的其他玩家
			_playerNameLabel.Text = DisplayName; // 显示名称
		}
	}

	public override void _Process(double delta)
	{
		// 播放角色动画
		if (Mathf.IsZeroApprox(InputSynchronizer.MoveDirection.LengthSquared())) {
			_bodyAnimationPlayer.Play("RESET");
		} else {
			_bodyAnimationPlayer.Play("run");
		}
	}

	public override void _PhysicsProcess(double delta)
	{
		// 服务器处理同步数据
		if (IsMultiplayerAuthority()) {
			// 玩家移动
			Vector2 targetVelocity = InputSynchronizer.MoveDirection * GetMovementSpeed();
			float weight = 1f - Mathf.Exp(-25f * (float)delta);
			Velocity = Velocity.Lerp(targetVelocity, weight);
			MoveAndSlide();
			// 玩家射击
			if (InputSynchronizer.IsAttackPressed) {
				TryFire();
			}
		}
		
		// 所有对等端实时更新
		UpdateAimPosition();
	}

	private float GetFireRate()
	{
		int fireRateUpgradeCount = UpgradeManager.GetPeerUpgradeCount(InputSynchronizer.GetMultiplayerAuthority(), "fire_rate");

		return BaseFireRate * (1 - fireRateUpgradeCount * 0.1f);
	}

	private int GetBulletDamage()
	{
		int damageCount = UpgradeManager.GetPeerUpgradeCount(InputSynchronizer.GetMultiplayerAuthority(), "damage");

		return BaseBulletDamage + damageCount;
	}

	private float GetMovementSpeed()
	{
		int movementUpgradeCount = UpgradeManager.GetPeerUpgradeCount(InputSynchronizer.GetMultiplayerAuthority(), "movement_speed");

		float speedModifier = 1 + movementUpgradeCount * 0.15f;

		return BaseMovementSpeed * speedModifier;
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
		
		// 播放枪口火焰特效
		Rpc(MethodName.PlayMuzzleFlashEffect);
		
		// 相机抖动
		RpcId(InputMultiAuthority, MethodName.ShakeCamera);
	}

	private void CreateBullet()
	{
		Bullet bullet = (Bullet)_bulletScene.Instantiate();
		bullet.GlobalPosition = _barrelPosition.GlobalPosition;
		bullet.Damage = GetBulletDamage();
		bullet.SourcePeerId = InputSynchronizer.GetMultiplayerAuthority();
		
		bullet.Initialize(InputSynchronizer.AimDirection);
		GetParent().AddChild(bullet,true); // 第二个参数为true：会为节点生成一个有效的节点名称
		_fireRateTimer.WaitTime = GetFireRate();
		_fireRateTimer.Start();
	}

	[Rpc(CallLocal = true, TransferMode = MultiplayerPeer.TransferModeEnum.Unreliable)]
	private void PlayFireAnimation()
	{
		if (_weaponAnimationPlayer.IsPlaying()) {
			_weaponAnimationPlayer.Stop();
		}
		_weaponAnimationPlayer.Play("fire");
	}

	[Rpc(CallLocal = true, TransferMode = MultiplayerPeer.TransferModeEnum.Unreliable)]
	private void PlayMuzzleFlashEffect()
	{
		GpuParticles2D muzzleFlash = (GpuParticles2D)_muzzleFlashScene.Instantiate();
		muzzleFlash.GlobalPosition = _barrelPosition.GlobalPosition;
		muzzleFlash.Rotation = _barrelPosition.GlobalRotation;
		GetParent().AddChild(muzzleFlash);
	}
	
	[Rpc(MultiplayerApi.RpcMode.AnyPeer, CallLocal = true)]
	private void ShakeCamera()
	{
		GameCamera.Shake(1);
	}
	
	[Rpc(CallLocal = true, TransferMode = MultiplayerPeer.TransferModeEnum.Unreliable)]
	private void PlayHurtEffects()
	{
		if (InputSynchronizer.IsMultiplayerAuthority()) {
			ShakeCamera();
		}
		SpawnGroundParticles();
		
		_hurtBoxComponent.DisableCollisions = true;
		
		Tween tween = CreateTween();
		tween.SetLoops(5);
		tween.TweenProperty(_visuals, "visible", false, 0.1f);
		tween.TweenProperty(_visuals, "visible", true, 0.1f);

		tween.Finished += () => _hurtBoxComponent.DisableCollisions = false;
	}
	
	// 生成玩家受伤后地面粒子
	private void SpawnGroundParticles()
	{
		GpuParticles2D groundParticles = (GpuParticles2D)_groundParticlesScene.Instantiate();
		groundParticles.GlobalPosition = GlobalPosition;
        
		Node2D background = Main.BackgroundMask;
		if (IsInstanceValid(background)) {
			background.AddChild(groundParticles);
		} else {
			GD.PushWarning("粒子未找到背景根节点！");
			GetParent().AddChild(groundParticles);
		}
	}
	
	[Rpc(CallLocal = true, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
	private void Die()
	{
		kill();
	}

	public void kill()
	{
		if (!IsMultiplayerAuthority()) return;
		
		_isDying = true;
		
		Visible = false;
		SetPhysicsProcess(false);
		InputSynchronizer.PublicVisibility = false;
	}

	private void OnHurtReceived()
	{
		Rpc(MethodName.PlayHurtEffects);
	}

	private async void OnDiedAsync()
	{
		Rpc(MethodName.Die);
		await ToSignal(GetTree().CreateTimer(0.5f), SceneTreeTimer.SignalName.Timeout);
		
		EmitSignal(nameof(PlayerDied));
		CallDeferred(Node.MethodName.QueueFree);
	}
}