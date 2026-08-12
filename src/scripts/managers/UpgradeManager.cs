using System;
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
	private static UpgradeManager Instance { get; set; }
	
	[Signal] public delegate void UpgradesCompletedEventHandler();
	
	[Export] private EnemyManager _enemyManager;
	[Export] private Array<UpgradeResource> _availableUpgrades;
	[Export] private Node2D _spawnRoot;
	[Export] private Marker2D _spawnPosition;
	
	private PackedScene _upgradeOptionScene = ResourceLoader.Load<PackedScene>("uid://drobbco3f1ps8");
	
	private Dictionary<int, Array<UpgradeResource>> _peerUpgradeOptions = new Dictionary<int, Array<UpgradeResource>>();
	private Dictionary<int, Dictionary<string, int>> _peerUpgradesAcquired = new Dictionary<int, Dictionary<string, int>>();
	
	private Array<int> _outstandingPeersToUpgrade = new Array<int>();
	
	public static bool PeerHasUpgrade(int peerId, string upgradeId)
	{
		return GetPeerUpgradeCount(peerId, upgradeId) > 0;
	}

	public static int GetPeerUpgradeCount(int peerId, string upgradeId)
	{
		if (!IsInstanceValid(Instance)) return 0;
		
		if (!Instance._peerUpgradesAcquired.TryGetValue(peerId, out Dictionary<string, int> upgrades)) return 0;

		if (!upgrades.TryGetValue(upgradeId, out int count)) return 0;

		return count;
	}
	
	public override void _Ready()
	{
		if (Instance == null) {
			Instance = this;
		} else {
			GD.PushWarning("UpgradeManager 已存在单例！");
		}
		
		if (IsMultiplayerAuthority()) {
			Multiplayer.PeerDisconnected += OnPeerDisconnected;
		}
		
		_enemyManager.RoundCleared += OnRoundCleared;
	}

	private void GenerateUpgradeOptions()
	{
		_peerUpgradeOptions.Clear();
		
		Array<int> allPeers = MultiplayerUtil.GetAllPeers(GetTree());

		foreach (int connectedPeerId in allPeers) {
			_outstandingPeersToUpgrade.Add(connectedPeerId);
			
			Array<UpgradeResource> availableUpgradesCopy = new Array<UpgradeResource>(_availableUpgrades);
			availableUpgradesCopy.Shuffle();

			Array<UpgradeResource> chosenUpgrades = availableUpgradesCopy.Slice(0, 3);
			_peerUpgradeOptions.Add(connectedPeerId, chosenUpgrades);

			Array<UpgradeOption> upgradeOptions = CreateUpgradeOptionNodes(chosenUpgrades);

			Array<Dictionary> selectedUpgrades = new Array<Dictionary>();
			for (int i = 0; i < upgradeOptions.Count; i++) {
				UpgradeOption upgradeOption = upgradeOptions[i];
				UpgradeResource upgradeResource = (chosenUpgrades[i] as UpgradeResource);

				upgradeOptions[i].SetPeerIdFilter(connectedPeerId);
				long uid = ResourceUid.CreateId(); 
				upgradeOptions[i].Name = uid.ToString();
				
				selectedUpgrades.Add(new Dictionary {
					["id"] = upgradeResource.ID,
					["name"] = upgradeOption.Name
				});
				
				upgradeOptions[i].Visible = connectedPeerId == MultiplayerPeer.TargetPeerServer;
			}

			if (connectedPeerId != MultiplayerPeer.TargetPeerServer) {
				RpcId(connectedPeerId, MethodName.SetUpgradeOptions, selectedUpgrades);
			}
		}
	}
	
	[Rpc(CallLocal = true, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
	private void SetUpgradeOptions(Array<Dictionary> selectedUpgrades)
	{
		Array<UpgradeResource> upgradeResources = new Array<UpgradeResource>();

		foreach (Dictionary upgrade in selectedUpgrades) {
			UpgradeResource upgradeResource = _availableUpgrades.Cast<UpgradeResource>().FirstOrDefault(item => item.ID == (string)upgrade["id"]);
			upgradeResources.Add(upgradeResource);
		}

		Array<UpgradeOption> upgradeOptionNodes = CreateUpgradeOptionNodes(upgradeResources);

		if (upgradeOptionNodes.Count == selectedUpgrades.Count) {
			for (int i = 0; i < upgradeOptionNodes.Count; i++) {
				upgradeOptionNodes[i].Name = (string)selectedUpgrades[i]["name"];
			}
		} else {
			GD.PushWarning("upgradeOptionNodes 与 upgradeNames 长度不一致！");
		}
	}
	
	private Array<UpgradeOption> CreateUpgradeOptionNodes(Array<UpgradeResource> upgradeResources)
	{
		Array<UpgradeOption> result = new Array<UpgradeOption>();
		int initialX = -96, differenceX = 96;

		for (int i = 0; i < upgradeResources.Count; i++) {
			UpgradeOption upgradeOption = _upgradeOptionScene.Instantiate<UpgradeOption>();
			
			upgradeOption.SetUpgradeIndex(i);
			upgradeOption.SetUpgradeResource(upgradeResources[i]);
			
			// 设置升级选项属性
			upgradeOption.GlobalPosition = _spawnPosition.GlobalPosition;
			upgradeOption.GlobalPosition += Vector2.Right * (initialX + i * differenceX);

			_spawnRoot.AddChild(upgradeOption);
			upgradeOption.PlayIn(i * 0.15f);
			upgradeOption.Selected += OnUpgradeOptionSelected;
			
			result.Add(upgradeOption);
		}

		return result;
	}
	
	private void handleUpgradeSelected(int upgradeIndex, int forPeerId)
	{
		if (!_outstandingPeersToUpgrade.Contains(forPeerId)) return;

		if (!_peerUpgradesAcquired.ContainsKey(forPeerId)) {
			_peerUpgradesAcquired[forPeerId] = new Dictionary<string, int>();
		}

		Dictionary<string, int> upgradeDictionary = _peerUpgradesAcquired[forPeerId];
		UpgradeResource chosenUpgrade = _peerUpgradeOptions[forPeerId][upgradeIndex];

		int upgradeCount = 0;
		if (upgradeDictionary.ContainsKey(chosenUpgrade.ID)) {
			upgradeCount = upgradeDictionary[chosenUpgrade.ID];
		}
		
		upgradeDictionary[chosenUpgrade.ID] = upgradeCount + 1;
		
		_outstandingPeersToUpgrade.Remove(forPeerId);
		TryEmitUpgradesCompleted();
		
		GD.Print($"对等端 {forPeerId} 已选择id为 {_peerUpgradeOptions[forPeerId][upgradeIndex].ID} 的升级");
	}

	private void TryEmitUpgradesCompleted()
	{
		if (!IsMultiplayerAuthority()) return;
		
		if (CheckUpgradesComplete()) {
			EmitSignal(nameof(UpgradesCompleted));
		}
	}

	private bool CheckUpgradesComplete()
	{
		return _outstandingPeersToUpgrade.Count == 0;
	}

	private void OnRoundCleared()
	{
		GenerateUpgradeOptions();
	}
	
	private void OnUpgradeOptionSelected(int index, int forPeerId)
	{
		handleUpgradeSelected(index, forPeerId);
	}
	
	private void OnPeerDisconnected(long peerId)
	{
		int id = (int)peerId;
		
		if (_outstandingPeersToUpgrade.Contains(id)) {
			_outstandingPeersToUpgrade.Remove(id);
			TryEmitUpgradesCompleted();
		}
	}
}