using System.Linq;
using Godot;
using Godot.Collections;
using Multiplayer2DGame.resources.upgrade;
using Multiplayer2DGame.scripts.entities;
using Multiplayer2DGame.scripts.utils;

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

	private void GenerateUpgradeOptions()
	{
		Array<int> allPeers = MultiplayerUtil.GetAllPeers(GetTree());

		foreach (int connectedPeerId in allPeers) {
			Array<string> selectedUpgrades = new Array<string> {
				_availableUpgrades[0].ID, _availableUpgrades[0].ID, _availableUpgrades[0].ID
			};

			RpcId(connectedPeerId, MethodName.SetUpgradeOptions, selectedUpgrades);
		}
	}

	[Rpc(CallLocal = true, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
	private void SetUpgradeOptions(Array<string> upgradeIds)
	{
		Array<UpgradeResource> upgradeResources = new Array<UpgradeResource>();

		foreach (string upgradeId in upgradeIds) {
			UpgradeResource upgradeResource = _availableUpgrades.Cast<UpgradeResource>().FirstOrDefault(item => item.ID == upgradeId);
			upgradeResources.Add(upgradeResource);
		}
		
		ShowUpgradeResources(upgradeResources);
	}

	private void ShowUpgradeResources(Array<UpgradeResource> upgradeResources)
	{
		int initialX = -64, differenceX = 64;

		for (int i = 0; i < upgradeResources.Count; i++) {
			UpgradeOption upgradeOption = _upgradeOptionScene.Instantiate<UpgradeOption>();
			upgradeOption.GlobalPosition = _spawnPosition.GlobalPosition;
			upgradeOption.GlobalPosition += Vector2.Right * (initialX + i * differenceX);
			_spawnRoot.AddChild(upgradeOption);
		}
	}
	
	private void OnRoundCleared()
	{
		GenerateUpgradeOptions();
	}
}