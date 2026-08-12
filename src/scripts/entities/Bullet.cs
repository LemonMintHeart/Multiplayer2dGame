using Godot;
using Multiplayer2DGame.scripts.components;

namespace Multiplayer2DGame.scripts.entities;

[GlobalClass, Icon("res://addons/at-icons/node2d/bullet.svg")]
public partial class Bullet : Node2D
{
	private const int Speed = 600;
	
	[Export] private Timer _lifeTimer;
	[Export] private HitBoxComponent _hitBoxComponent;
	
	private Vector2 _direction;
	private int _sourcePeerId;
	
	public int Damage = 1;
	public int SourcePeerId;
	
	// Called when the node enters the scene tree for the first time.
	public override void _Ready()
	{
		// 只有服务器端才连接计时器信号，接收信号后同步到客户端销毁子弹
		if (IsMultiplayerAuthority()) {
			_lifeTimer.Timeout += OnLifeTimerTimeout;
			_hitBoxComponent.HitDetected += OnHitHurtBox;
		}

		_hitBoxComponent.HitDamage = Damage;
		_hitBoxComponent.SourcePeerId = SourcePeerId;
	}

	public override void _PhysicsProcess(double delta)
	{
		GlobalPosition += _direction * Speed * (float)delta;
	}
	
	// 初始化子弹
	public void Initialize(Vector2 direction)
	{
		_direction = direction;
		Rotation = direction.Angle();
	}

	// Life计时器结束后调用
	private void OnLifeTimerTimeout()
	{
		QueueFree();
	}

	// 击中受击框组件时调用
	private void OnHitHurtBox(HurtBoxComponent hurtBoxComponent)
	{
		RegisterCollision();
	}

	// 注册碰撞函数
	private void RegisterCollision()
	{
		_hitBoxComponent.IsHitHandled = true;
		QueueFree();
	}
}