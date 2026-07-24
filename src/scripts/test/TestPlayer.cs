using System.Diagnostics;
using Godot;

namespace Multiplayer2DGame.scripts.test;

public partial class TestPlayer : CharacterBody2D
{
	public override void _PhysicsProcess(double delta)
	{
		var xd = Input.GetAxis("move_left", "move_right");
		var yd = Input.GetAxis("move_up", "move_down");

		Velocity = new Vector2(xd, yd) * 20;
		MoveAndSlide();
	}
}