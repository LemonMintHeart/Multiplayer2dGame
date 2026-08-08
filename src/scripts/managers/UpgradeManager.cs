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
	[Signal] public delegate void AllUpgradeSelectedEventHandler();
	
	[Export] private EnemyManager _enemyManager;
	[Export] private Array<UpgradeResource> _availableUpgrades;
	[Export] private Node2D _spawnRoot;
	[Export] private Marker2D _spawnPosition;
	
	private PackedScene _upgradeOptionScene = ResourceLoader.Load<PackedScene>("uid://drobbco3f1ps8");
	
	private Dictionary<int, Array<UpgradeResource>> _peerUpgrades = new Dictionary<int, Array<UpgradeResource>>();

	private Array<int> _upgradablePeer = new Array<int>();
	
	public override void _Ready()
	{
		_enemyManager.RoundCleared += OnRoundCleared;
	}

	private void GenerateUpgradeOptions()
	{
		_peerUpgrades.Clear();
		_upgradablePeer = MultiplayerUtil.GetAllPeers(GetTree());
		
		Array<int> allPeers = MultiplayerUtil.GetAllPeers(GetTree());

		foreach (int connectedPeerId in allPeers) {
			Array<string> selectedUpgrades =
				[_availableUpgrades[0].ID, _availableUpgrades[0].ID, _availableUpgrades[0].ID];
			_peerUpgrades.Add(connectedPeerId, 
				[_availableUpgrades[0], _availableUpgrades[0], _availableUpgrades[0]]);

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
			
			upgradeOption.SetUpgradeIndex(i);
			upgradeOption.SetUpgradeResource(upgradeResources[i]);
			
			upgradeOption.GlobalPosition = _spawnPosition.GlobalPosition;
			upgradeOption.GlobalPosition += Vector2.Right * (initialX + i * differenceX);
			
			_spawnRoot.AddChild(upgradeOption);

			upgradeOption.Selected += OnUpgradeOptionSelected;
		}
	}

	[Rpc(MultiplayerApi.RpcMode.AnyPeer, CallLocal = true, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
	private void NotifyUpgradeSelected(int upgradeIndex)
	{
		int peerId = Multiplayer.GetRemoteSenderId();
		
		if (!IsMultiplayerAuthority()) return;
		if (!_upgradablePeer.Contains(peerId)) return;
		
		GD.Print($"对等端 {peerId} 已选择id为 {_peerUpgrades[peerId][upgradeIndex].ID} 的升级");

		_upgradablePeer.Remove(peerId);
		TryEmitAllUpgradeSelected();
	}

	private void TryEmitAllUpgradeSelected()
	{
		if (!IsMultiplayerAuthority()) return;
		
		if (CheckAllUpgradeSelected()) {
			EmitSignal(nameof(AllUpgradeSelected));
		}
	}

	private bool CheckAllUpgradeSelected()
	{
		return _upgradablePeer.Count == 0;
	}

	private void OnRoundCleared()
	{
		GenerateUpgradeOptions();
	}
	
	private void OnUpgradeOptionSelected(int index)
	{
		RpcId(MultiplayerPeer.TargetPeerServer, MethodName.NotifyUpgradeSelected, index);
	}
}