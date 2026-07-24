using System.Diagnostics;
using Godot;

namespace Multiplayer2DGame.scripts.ui;

public partial class MainMenu : Control
{
	private const int Port = 3000;
	
	// [Export] private Button _hostButton;
	// [Export] private Button _joinButton;
	[Export] private Button _singlePlayerButton;
	[Export] private Button _multiPlayerButton;
	[Export] private Button _quitButton;
	

	private PackedScene _mainScene = ResourceLoader.Load<PackedScene>("uid://c377beggcljm8");
	
	// 初始化
	public override void _Ready()
	{
		// 连接信号
		// _hostButton.Pressed += OnHostPressed;
		// _joinButton.Pressed += OnJoinPressed;
		_singlePlayerButton.Pressed += OnSinglePlayerButtonPressed;
		_multiPlayerButton.Pressed += OnMultiPlayerButtonPressed;
		_quitButton.Pressed += OnQuitButtonPressed;
		Multiplayer.ConnectedToServer += OnConnectedToServer;
	}
	
	private void OnSinglePlayerButtonPressed()
	{
		GetTree().ChangeSceneToPacked(_mainScene);
	}
	
	private void OnMultiPlayerButtonPressed()
	{
		
	}
	
	private void OnQuitButtonPressed()
	{
		GetTree().Quit();
	}
	

	// 当按下主机按钮时调用
	private void OnHostPressed()
	{
		// 创建ENetMultiplayerPeer实例
		ENetMultiplayerPeer serverPeer = new ENetMultiplayerPeer();
		// 设置服务器监听端口，等待客户端连接
		serverPeer.CreateServer(Port);
		// 将网络对等端设为服务器，开启网络服务
		Multiplayer.MultiplayerPeer = serverPeer;
		// 加载主场景
		GetTree().ChangeSceneToPacked(_mainScene);
	}
	
	// 当按下加入按钮时调用
	private void OnJoinPressed()
	{
		// 创建ENetMultiplayerPeer实例
		ENetMultiplayerPeer clientPeer = new ENetMultiplayerPeer();
		// 设置服务器监听端口，连接到服务端
		clientPeer.CreateClient("127.0.0.1", Port);
		// 将网络对等端设为客户端，开启网络服务
		Multiplayer.MultiplayerPeer = clientPeer;
	}
	
	// 当客户端连接到服务器时调用
	private void OnConnectedToServer()
	{
		Debug.Print($"客户端（id={Multiplayer.GetUniqueId()}）已连接到服务器");
		// 加载主场景                                                                                                               
		GetTree().ChangeSceneToPacked(_mainScene);
	}
}