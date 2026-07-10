using Godot;

namespace Multiplayer2DGame.scripts.entities;

public partial class Bullet : Node2D
{
	private const int Speed = 600;
	
	[Export] private Timer _lifeTimer;
	
	private Vector2 _direction;
	
	// Called when the node enters the scene tree for the first time.
	public override void _Ready()
	{
		// 只有服务器端才连接计时器信号，接收信号后同步到客户端销毁子弹
		if (IsMultiplayerAuthority()) {
			_lifeTimer.Timeout += OnLifeTimerTimeout;
		}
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

	// 注册碰撞函数
	public void RegisterCollision()
	{
		QueueFree();
	}
}