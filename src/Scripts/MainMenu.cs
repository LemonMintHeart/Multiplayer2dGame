using System.Diagnostics;
using Godot;

namespace Multiplayer2DGame.scripts;

public partial class MainMenu : Control
{
	private const int PORT = 3000;

	private Button hostButton;
	private Button joinButton;
	
	// Called when the node enters the scene tree for the first time.
	public override void _Ready()
	{
		// 初始化节点
		hostButton = GetNode<Button>("HBoxContainer/HostButton");
		joinButton = GetNode<Button>("HBoxContainer/JoinButton");

		// 连接信号
		hostButton.Pressed += _onHostPressed;
		joinButton.Pressed += _onJoinPressed;
		Multiplayer.PeerConnected += _onPeerConnected;
	}

	private void _onHostPressed()
	{
		// 创建ENetMultiplayerPeer实例
		ENetMultiplayerPeer serverPeer = new ENetMultiplayerPeer();
		// 设置服务器监听端口，等待客户端连接
		serverPeer.CreateServer(PORT);
		// 将网络对等节点设为服务器，开启网络服务
		Multiplayer.MultiplayerPeer = serverPeer;
	}
	
	private void _onJoinPressed()
	{
		ENetMultiplayerPeer clientPeer = new ENetMultiplayerPeer();
		clientPeer.CreateClient("127.0.0.1", PORT);
		Multiplayer.MultiplayerPeer = clientPeer;
	}
	
	private void _onPeerConnected(long id)
	{
		Debug.Print($"本机（id={Multiplayer.GetUniqueId()}）已连接到对等节点：id={id}");
	}
}