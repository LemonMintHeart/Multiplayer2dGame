using Godot;
using Multiplayer2DGame.scripts.entities;

namespace Multiplayer2DGame.scripts.main;

public partial class Test : Node
{
	[Export] private Node2D _ySortRoot;
	[Export] private Marker2D _playerSpawnPosition;
	[Export] private Marker2D _enemySpawnPosition;
	
	private PackedScene _playerScene = ResourceLoader.Load<PackedScene>("uid://m3ndd2v02wry");
	private PackedScene _enemyScene = ResourceLoader.Load<PackedScene>("uid://5arje6x6p862");
	
	// Called when the node enters the scene tree for the first time.
	public override void _Ready()
	{
		Player player = (Player)_playerScene.Instantiate();
		player.Name = "player";
		player.GlobalPosition = _playerSpawnPosition.GlobalPosition;
		player.InputMultiAuthority = 1;
		_ySortRoot.AddChild(player, true);
		
		Enemy enemy = (Enemy)_enemyScene.Instantiate();
		enemy.Name = "Enemy";
		enemy.GlobalPosition = _enemySpawnPosition.GlobalPosition;
		_ySortRoot.AddChild(enemy, true);
	}
}