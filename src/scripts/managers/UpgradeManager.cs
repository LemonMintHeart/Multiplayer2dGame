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
			// Array<string> selectedUpgrades =
			// 	[_availableUpgrades[0].ID, _availableUpgrades[0].ID, _availableUpgrades[0].ID];
			_peerUpgrades.Add(connectedPeerId, 
				[_availableUpgrades[0], _availableUpgrades[0], _availableUpgrades[0]]);

			Array<UpgradeResource> upgradeResources =
				[_availableUpgrades[0], _availableUpgrades[0], _availableUpgrades[0]];

			Array<UpgradeOption> upgradeOptions = CreateUpgradeOptionNodes(upgradeResources);
			// Array<string> upgradeNames = new Array<string>();

			Array<Dictionary> selectedUpgrades = new Array<Dictionary>();
			for (int i = 0; i < upgradeOptions.Count; i++) {
				var upgradeOption = upgradeOptions[i];
				var upgradeResource = upgradeResources[i];
				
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
		int initialX = -64, differenceX = 64;

		for (int i = 0; i < upgradeResources.Count; i++) {
			UpgradeOption upgradeOption = _upgradeOptionScene.Instantiate<UpgradeOption>();
			
			upgradeOption.SetUpgradeIndex(i);
			upgradeOption.SetUpgradeResource(upgradeResources[i]);
			
			// 设置升级选项属性
			upgradeOption.GlobalPosition = _spawnPosition.GlobalPosition;
			upgradeOption.GlobalPosition += Vector2.Right * (initialX + i * differenceX);

			_spawnRoot.AddChild(upgradeOption);
			result.Add(upgradeOption);

			upgradeOption.Selected += OnUpgradeOptionSelected;
		}

		return result;
	}
	
	private void handleUpgradeSelected(int upgradeIndex, int forPeerId)
	{
		if (!_upgradablePeer.Contains(forPeerId)) return;
		
		GD.Print($"对等端 {forPeerId} 已选择id为 {_peerUpgrades[forPeerId][upgradeIndex].ID} 的升级");

		_upgradablePeer.Remove(forPeerId);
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
	
	private void OnUpgradeOptionSelected(int index, int forPeerId)
	{
		handleUpgradeSelected(index, forPeerId);
	}
}