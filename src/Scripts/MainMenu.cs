using System.Diagnostics;
using Godot;

namespace Multiplayer2DGame.scripts;

public partial class MainMenu : Control
{
	private const int PORT = 3000;

	private PackedScene _mainScene = ResourceLoader.Load<PackedScene>("res://src/scenes/main.tscn");
	
	private Button _hostButton;
	private Button _joinButton;
	
	// 初始化
	public override void _Ready()
	{
		// 初始化节点
		_hostButton = GetNode<Button>("HBoxContainer/HostButton");
		_joinButton = GetNode<Button>("HBoxContainer/JoinButton");

		// 连接信号
		_hostButton.Pressed += _onHostPressed;
		_joinButton.Pressed += _onJoinPressed;
		Multiplayer.ConnectedToServer += _onConnectedToServer;
	}

	// 当按下主机按钮时调用
	private void _onHostPressed()
	{
		// 创建ENetMultiplayerPeer实例
		ENetMultiplayerPeer serverPeer = new ENetMultiplayerPeer();
		// 设置服务器监听端口，等待客户端连接
		serverPeer.CreateServer(PORT);
		// 将网络对等端设为服务器，开启网络服务
		Multiplayer.MultiplayerPeer = serverPeer;
		// 加载主场景
		GetTree().ChangeSceneToPacked(_mainScene);
	}
	
	// 当按下加入按钮时调用
	private void _onJoinPressed()
	{
		// 创建ENetMultiplayerPeer实例
		ENetMultiplayerPeer clientPeer = new ENetMultiplayerPeer();
		// 设置服务器监听端口，连接到服务端
		clientPeer.CreateClient("127.0.0.1", PORT);
		// 将网络对等端设为客户端，开启网络服务
		Multiplayer.MultiplayerPeer = clientPeer;
	}
	
	// 当客户端连接到服务器时调用
	private void _onConnectedToServer()
	{
		Debug.Print($"客户端（id={Multiplayer.GetUniqueId()}）已连接到服务器");
		// 加载主场景                                                                                                               
		GetTree().ChangeSceneToPacked(_mainScene);
	}
}