using Godot;

namespace Multiplayer2DGame.scripts;

public partial class Bullet : Node2D
{
	[Export] private Timer _lifeTimer;
	
	private const int Speed = 600;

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

	private void OnLifeTimerTimeout()
	{
		QueueFree();
	}
	
	public void Initialize(Vector2 direction)
	{
		_direction = direction;
		Rotation = direction.Angle();
	}
}