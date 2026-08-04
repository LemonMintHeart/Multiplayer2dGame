using Godot;
using Godot.Collections;

namespace Multiplayer2DGame.scripts.managers;

[GlobalClass, Icon("res://addons/at-icons/node/house.svg")]
public partial class LobbyManager : Node
{
	[Signal] public delegate void AllPeersReadyEventHandler();
	
	private Array<int> _readyPeerIds = new Array<int>();

	private bool _isLobbyClosed;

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

	[Rpc(MultiplayerApi.RpcMode.AnyPeer, CallLocal = true, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
	private void RequestPeerReady()
	{
		if (!IsMultiplayerAuthority() || _isLobbyClosed) return;
		
		int senderId = Multiplayer.GetRemoteSenderId();
		
		if (!_readyPeerIds.Contains(senderId)) {
			_readyPeerIds.Add(senderId);
		}
		
		TryEmitAllPeersReady();
	}

	private void TryEmitAllPeersReady()
	{
		if (IsAllPlayersReady()) {
			EmitSignal(nameof(AllPeersReady));
		}
	}

	private bool IsAllPlayersReady()
	{
		Array<int> allPeerIds = new Array<int>(Multiplayer.GetPeers()) { (int)MultiplayerPeer.TargetPeerServer };

		foreach (int peerId in allPeerIds) {
			if (!_readyPeerIds.Contains(peerId)) {
				return false;
			}
		}

		return true;
	}
	
	public void CloseLobby()
	{
		_isLobbyClosed = true;
	}
	
	private void OnPeerConnected(long id)
	{
		TryEmitAllPeersReady();
	}
}