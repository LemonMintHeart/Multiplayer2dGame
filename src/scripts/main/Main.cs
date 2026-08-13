using System.Diagnostics;
using Godot;
using Godot.Collections;
using Multiplayer2DGame.scripts.autoload;
using Multiplayer2DGame.scripts.entities;
using Multiplayer2DGame.scripts.managers;
using Multiplayer2DGame.scripts.ui;
using Multiplayer2DGame.scripts.utils;

namespace Multiplayer2DGame.scripts.main;

public partial class Main : Node
{
	public static Node2D BackgroundRoot { get; private set; }
	public static Sprite2D BackgroundMask { get; private set; }
	
	[Export] private EnemyManager _enemyManager;
	[Export] private LobbyManager _lobbyManager;
	[Export] private MultiplayerSpawner _spawner;
	[Export] private Marker2D _centerPosition;
	[Export] private Node2D _backgroundRoot;
	[Export] private Sprite2D _backgroundMask;
	[Export] private GameUI _gameUI;
	[Export] private PauseMenu _pauseMenu;
	
	private PackedScene _playerScene = ResourceLoader.Load<PackedScene>("uid://m3ndd2v02wry");
	private PackedScene _mainMenuScene = ResourceLoader.Load<PackedScene>("uid://b5ttth2y22gm");

	private Dictionary<int, Player> _players = new Dictionary<int, Player>();
	private Dictionary<int, string> _playerNames = new Dictionary<int, string>();
	private Array<int> _diedPeerIds = new Array<int>();
	
	// Called when the node enters the scene tree for the first time.
	public override void _Ready()
	{
		Multiplayer.ServerDisconnected += OnServerDisconnected;
		Multiplayer.PeerDisconnected += OnPeerDisconnected;
		_lobbyManager.AllPeersReady += OnAllPeersReady;
		_pauseMenu.QuitRequested += OnQuitRequested;

		BackgroundRoot = _backgroundRoot;
		BackgroundMask = _backgroundMask;
		
		// 为 MultiplayerSpawner 设置自定义生成函数
		_spawner.SpawnFunction = Callable.From((Variant data) =>
		{
			// 解析字典
			// 将 Variant 显式转换为 Godot Dictionary 类型
			Dictionary dict = data.As<Dictionary>();
			// 通过索引器 ["peerId"] 取出对应值，并强制转换为 int 类型
			int peerId = (int)dict["peerId"];
			string playerName = (string)dict["playerName"];
			bool isRespawning = (bool)dict["isRespawning"];

			// 实例化节点
			Player player = (Player)_playerScene.Instantiate();
			player.Name = "player_" + peerId;
			player.DisplayName = playerName;
			player.GlobalPosition = _centerPosition.GlobalPosition;

			// 将玩家节点的网络权威移交给该对等端
			player.InputMultiAuthority = peerId;

			if (IsMultiplayerAuthority()) {
				_enemyManager.RoundCleared += OnRoundCleared;
				_enemyManager.GameCompleted += OnGameCompleted;
				player.PlayerDied += () => OnPlayerDied(peerId);

				player.IsRespawn = isRespawning;
			}

			if (Multiplayer.MultiplayerPeer.GetUniqueId() == peerId) {
				_gameUI.ConnectPlayer(player);
			}

			_players[peerId] = player;
			// 返回 Variant
			return player;
		});
		
		// 向服务器远程调用 peerReady 方法
		RpcId(1, MethodName.PeerReady, MultiPlayerConfig.PlayerName);

		Cursor.Instance.SetMode(Cursor.CursorMode.Crosshair); // 进入游戏场景 → 准星
	}

	public override void _ExitTree()
	{
		// 兜底：无论游戏结束、退出还是断线，离开 Main 场景时切回鼠标
		Cursor.Instance?.SetMode(Cursor.CursorMode.Arrow);
	}

	// Rpc 特性：可以通过 Rpc()、RpcId() 等方法从网络另一端调用
	// MultiplayerApi.RpcMode  （指定谁有权调用这个方法）
	//						 .AnyPeer：任何对等端都可以调用
	//						 .Authority：只有该节点的网络权威端才能调用
	//						 .Server：只有服务器可以调用
	// CallLocal  （控制本地调用时是否也执行该方法体）
	//			= true：所有对等端都会执行该方法
	//			= false：只有远程对等端会执行该方法，调用者自身不执行该方法
	// TransferMode  （设置网络传输的可靠性模式，决定数据包如何发送）
	//			    = MultiplayerPeer.TransferModeEnum.Reliable：可靠传输：保证数据包一定会到达，且按顺序处理
	//			    = MultiplayerPeer.TransferModeEnum.Unreliable：不可靠传输：不保证到达，也不保证顺序
	//			    = MultiplayerPeer.TransferModeEnum.UnreliableOrdered：不可靠但保序：保证先发送的包先被处理，但不保证所有包都到达
	[Rpc(MultiplayerApi.RpcMode.AnyPeer, CallLocal = true, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
	private void PeerReady(string playerName)
	{
		int senderId = Multiplayer.GetRemoteSenderId();
		_playerNames[senderId] = string.IsNullOrEmpty(playerName) ? "玩家_"+senderId : playerName;
		Debug.Print($"对等端 {senderId} 已准备");
		
		// 同步暂停状态
		_pauseMenu.SyncToNewPeer(senderId);
		
		// 实例化玩家
		_spawner.Spawn(new Dictionary {
			["peerId"] = senderId, 
			["playerName"] = _playerNames[senderId],
			["isRespawning"] = false
		});
		
		// 同步回合状态
		_enemyManager.PushRoundState(senderId);
	}

	private void RespawnDeadPeers()
	{
		Array<int> allPeers = MultiplayerUtil.GetAllPeers(GetTree());
		
		foreach (int peerId in _diedPeerIds) {
			if (!allPeers.Contains(peerId)) continue;
			_spawner.Spawn(new Dictionary {
				["peerId"] = peerId, 
				["playerName"] = _playerNames[peerId],
				["isRespawning"] = true
			});
		}
		
		_diedPeerIds.Clear();
	}

	private bool CheckGameOver()
	{
		if (_diedPeerIds == null) {
			return false;
		}
		
		foreach (int peerId in MultiplayerUtil.GetAllPeers(GetTree())) {
			if (!_diedPeerIds.Contains(peerId)) {
				return false;
			}
		}

		return true;
	}

	[Rpc(CallLocal = true, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
	private void EndGame()
	{
		GetTree().Paused = false;
		
		// 关闭服务器
		Multiplayer.MultiplayerPeer.Close();
		Multiplayer.MultiplayerPeer = new OfflineMultiplayerPeer();
		
		// 加载主菜单场景
		GetTree().ChangeSceneToPacked(_mainMenuScene);
	}
	
	[Rpc(CallLocal = true, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
	private void RemovePlayer(int peerId)
	{
		TryRemovePlayer(peerId);

		// 退出方：取消暂停、断开连接、返回主菜单
		if (peerId == Multiplayer.GetUniqueId()) {
			GetTree().Paused = false;
			Multiplayer.MultiplayerPeer.Close();
			Multiplayer.MultiplayerPeer = new OfflineMultiplayerPeer();
			GetTree().ChangeSceneToPacked(_mainMenuScene);
		}
	}

	private void TryRemovePlayer(int peerId)
	{
		if (_players.TryGetValue(peerId, out Player player)) {
			if (IsInstanceValid(player)) {
				player.QueueFree();
			}
			_players.Remove(peerId);
		}
		_playerNames.Remove(peerId);
		_diedPeerIds.Remove(peerId);
	}
	
	private void OnAllPeersReady()
	{
		_lobbyManager.CloseLobby();
		_enemyManager.StartGame();
	}

	private void OnPlayerDied(int peerId)
	{
		_diedPeerIds.Add(peerId);

		if (CheckGameOver()) {
			Rpc(MethodName.EndGame);
		}
	}

	private void OnRoundCleared()
	{
		RespawnDeadPeers();
	}
	
	private void OnServerDisconnected()
	{
		EndGame();
		Debug.Print("游戏结束");
	}

	private void OnPeerDisconnected(long peerId)
	{
		if (!_players.ContainsKey((int)peerId)) return;

		TryRemovePlayer((int)peerId);
	}
	
	private void OnGameCompleted()
	{
		if(!IsInsideTree()) return;
		
		EndGame();
		Debug.Print("游戏胜利");
	}
	
	private void OnQuitRequested(long peerId)
	{
		if (peerId == MultiplayerPeer.TargetPeerServer) {
			// 服务器退出 → 结束整场游戏
			Rpc(MethodName.EndGame);
		} else {
			// 客户端退出 → 仅移除该客户端玩家
			Rpc(MethodName.RemovePlayer, (int)peerId);
		}
	}
}