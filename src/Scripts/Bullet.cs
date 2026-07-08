using Godot;

namespace Multiplayer2DGame.scripts;

public partial class Bullet : Node2D
{
	private const int Speed = 600;

	private Vector2 _direction;
	
	// Called when the node enters the scene tree for the first time.
	public override void _Ready()
	{
	}

	public override void _PhysicsProcess(double delta)
	{
		GlobalPosition += _direction * Speed * (float)delta;
	}

	public void Initialize(Vector2 direction)
	{
		_direction = direction;
		Rotation = direction.Angle();
	}
}