using Godot;
using Godot.Collections;
using Multiplayer2DGame.scripts.utils;

namespace Multiplayer2DGame.scripts.managers;

[GlobalClass, Icon("res://addons/at-icons/node/house.svg")]
public partial class LobbyManager : Node
{
	[Signal] public delegate void SelfPeerReadyEventHandler(int peerId);
	[Signal] public delegate void AllPeersReadyEventHandler();
	[Signal] public delegate void PeerReadyStatesChangedEventHandler(int readyPeers, int totalPeers);
	[Signal] public delegate void LobbyClosedEventHandler();
	
	private Array<int> _readyPeerIds = new Array<int>();

	private bool _isLobbyClosed;

	public bool IsLobbyClosed
	{
		get => _isLobbyClosed;
		set
		{
			_isLobbyClosed = value;
			if (_isLobbyClosed) {
				EmitSignal(nameof(LobbyClosed));
			}
		}
	}

	public override void _Ready()
	{
		Multiplayer.PeerConnected += OnPeerConnected;
		Multiplayer.PeerDisconnected += OnPeerDisconnected;
		
		CallDeferred(GodotObject.MethodName.EmitSignal, nameof(PeerReadyStatesChanged), _readyPeerIds.Count, MultiplayerUtil.GetPeerCount(GetTree()));

		// 处理单人模式逻辑
		if (Multiplayer.MultiplayerPeer is OfflineMultiplayerPeer) {
			CallDeferred(GodotObject.MethodName.EmitSignal, nameof(AllPeersReady));
		}
	}

	public override void _Input(InputEvent @event)
	{
		if (@event.IsActionPressed("lobby_ready")) {
			Rpc(MethodName.RequestPeerReady);
			GetViewport().SetInputAsHandled();
		}
	}
	
	// Rpc同步添加准备玩家id
	[Rpc(CallLocal = true, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
	private void AddReadyPeer(int peerId)
	{
		if (_readyPeerIds.Contains(peerId)) return;
		
		_readyPeerIds.Add(peerId);
		if (peerId == Multiplayer.GetUniqueId()) {
			EmitSignal(nameof(SelfPeerReady), peerId);
		}
		EmitSignal(nameof(PeerReadyStatesChanged), _readyPeerIds.Count, MultiplayerUtil.GetPeerCount(GetTree()));
	}

	// Rpc同步移除准备玩家id
	[Rpc(CallLocal = true, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
	private void RemoveReadyPeer(int peerId)
	{
		if (!_readyPeerIds.Contains(peerId)) return;

		_readyPeerIds.Remove(peerId);
		EmitSignal(nameof(PeerReadyStatesChanged), _readyPeerIds.Count, MultiplayerUtil.GetPeerCount(GetTree()));
	}
	
	// 同步 _readyPeerIds 数组
	// 服务器：将当前就绪状态推送给指定对等端
	private void PushReadyStates(int toPeerId)
	{
		if (!IsMultiplayerAuthority()) return;
		
		RpcId(toPeerId, MethodName.ApplyReadyStates, _isLobbyClosed, _readyPeerIds);
	}
	
	// 新加入的对等端：接收完整就绪状态，替换本地空数组
	[Rpc(CallLocal = false, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
	private void ApplyReadyStates(bool isLobbyClosed, Array<int> readyPeerIds)
	{
		IsLobbyClosed = isLobbyClosed;
		_readyPeerIds = new Array<int>(readyPeerIds);
		EmitSignal(nameof(PeerReadyStatesChanged), _readyPeerIds.Count, MultiplayerUtil.GetPeerCount(GetTree()));
	}
	
	private void OnPeerConnected(long id)
	{
		int peerId = (int)id;

		// 服务器：向新加入的对等端推送当前就绪状态
		if (IsMultiplayerAuthority() && peerId != Multiplayer.GetUniqueId()) {
			PushReadyStates(peerId);
		}

		// 所有对等端：更新总人数显示
		EmitSignal(nameof(PeerReadyStatesChanged), _readyPeerIds.Count, MultiplayerUtil.GetPeerCount(GetTree()));
	}
	
	private void OnPeerDisconnected(long id)
	{
		int peerId = (int)id;

		if (IsMultiplayerAuthority()) {
			// 主机：通过 RPC 广播移除，所有端（含自己）统一更新 _readyPeerIds
			if (_readyPeerIds.Contains(peerId)) {
				Rpc(MethodName.RemoveReadyPeer, peerId);
			}

			// 判断全员准备 → 关闭大厅/开始游戏 只能由主机发起
			if (!_isLobbyClosed) {
				TryEmitAllPeersReady();
			}
		} else {
			// 非主机客户端：直接从本地数组移除断连的 peer
			_readyPeerIds.Remove(peerId);
		}

		EmitSignal(nameof(PeerReadyStatesChanged), _readyPeerIds.Count, MultiplayerUtil.GetPeerCount(GetTree()));
	}

	// 请求对等端准备
	[Rpc(MultiplayerApi.RpcMode.AnyPeer, CallLocal = true, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
	private void RequestPeerReady()
	{
		if (!IsMultiplayerAuthority() || IsLobbyClosed) return;
		
		int senderId = Multiplayer.GetRemoteSenderId();
		if (senderId == 0) {
			senderId = Multiplayer.GetUniqueId();
		}
		
		// 直接调用：本地立刻更新 _readyPeerIds + 发射 SelfPeerReady 信号 → label 立即更新
		AddReadyPeer(senderId);
		// 延迟广播：避免在 RPC 处理器内部嵌套调用 Rpc() 导致静默失败
		CallDeferred(Node.MethodName.Rpc, MethodName.AddReadyPeer, senderId);

		// 此时 _readyPeerIds 已包含 senderId，一次按 R 即可正确判断
		TryEmitAllPeersReady();
	}

	// 尝试发射 AllPeersReady 信号
	private void TryEmitAllPeersReady()
	{
		if (IsAllPlayersReady()) {
			EmitSignal(nameof(AllPeersReady));
		}
	}

	// 判断是否所有玩家都已准备
	private bool IsAllPlayersReady()
	{
		Array<int> allPeerIds = MultiplayerUtil.GetAllPeers(GetTree());

		foreach (int peerId in allPeerIds) {
			if (!_readyPeerIds.Contains(peerId)) {
				return false;
			}
		}

		return true;
	}
	
	// 关闭准备大厅
	public void CloseLobby()
	{
		IsLobbyClosed = true;
		Rpc(MethodName.NotifyLobbyClosed);
	}

	// 用于通知其他对等端关闭准备大厅
	[Rpc(CallLocal = false, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
	private void NotifyLobbyClosed()
	{
		IsLobbyClosed = true;
	}
}