using Godot;
using Godot.Collections;
using Multiplayer2DGame.resources.upgrade;
using Multiplayer2DGame.scripts.entities;

namespace Multiplayer2DGame.scripts.managers;

[GlobalClass, Icon("res://addons/at-icons/node/arrow_up.svg")]
public partial class UpgradeManager : Node
{
	[Export] private EnemyManager _enemyManager;
	[Export] private Array<UpgradeResource> _availableUpgrades;
	[Export] private Node2D _spawnRoot;
	[Export] private Marker2D _spawnPosition;
	
	private PackedScene _upgradeOptionScene = ResourceLoader.Load<PackedScene>("uid://drobbco3f1ps8");
	
	public override void _Ready()
	{
		_enemyManager.RoundCleared += OnRoundCleared;
	}
	
	private void OnRoundCleared()
	{
		UpgradeOption upgradeOption = _upgradeOptionScene.Instantiate<UpgradeOption>();
		upgradeOption.GlobalPosition = _spawnPosition.GlobalPosition;
		_spawnRoot.AddChild(upgradeOption);
	}
}