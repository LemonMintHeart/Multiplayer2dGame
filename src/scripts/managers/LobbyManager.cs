using Godot;
using Godot.Collections;
using Multiplayer2DGame.scripts.utils;

namespace Multiplayer2DGame.scripts.managers;

[GlobalClass, Icon("res://addons/at-icons/node/house.svg")]
public partial class LobbyManager : Node
{
	[Signal] public delegate void SelfPeerReadyEventHandler(int peerId);
	[Signal] public delegate void AllPeersReadyEventHandler();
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
		if (IsMultiplayerAuthority()) {
			Multiplayer.PeerConnected += OnPeerConnected;
		}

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
		SetPeerReady(senderId);
		// 延迟广播：避免在 RPC 处理器内部嵌套调用 Rpc() 导致静默失败
		CallDeferred(Node.MethodName.Rpc, MethodName.SetPeerReady, senderId);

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

	// 设置对等端准备状态
	[Rpc(CallLocal = true, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
	private void SetPeerReady(int peerId)
	{
		if (peerId == Multiplayer.GetUniqueId()) {
			EmitSignal(nameof(SelfPeerReady), peerId);
		}
		
		if (!_readyPeerIds.Contains(peerId)) {
			_readyPeerIds.Add(peerId);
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

	private void OnPeerConnected(long id)
	{
		TryEmitAllPeersReady();
	}
}