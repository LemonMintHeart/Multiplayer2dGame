using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using Godot;

namespace Multiplayer2DGame.scripts.ui;

public partial class MultiPlayerMenu : MarginContainer
{
	[Export] private Button _hostButton;
	[Export] private Button _joinButton;
	[Export] private Button _backButton;
	[Export] private LineEdit _playerNameLineEdit;
	[Export] private LineEdit _portLineEdit;
	[Export] private LineEdit _ipAddressLineEdit;
	
	private PackedScene _mainScene = ResourceLoader.Load<PackedScene>("uid://c377beggcljm8");
	private PackedScene _mainMenuScene = ResourceLoader.Load<PackedScene>("uid://b5ttth2y22gm");
	
	private int _port = 3000;
	private string _ipAddress = "127.0.0.1";
	
	// Called when the node enters the scene tree for the first time.
	public override void _Ready()
	{
		_hostButton.Pressed += OnHostButtonPressed;
		_joinButton.Pressed += OnJoinButtonPressed;
		_backButton.Pressed += OnBackButtonPressed;

		_playerNameLineEdit.TextChanged += OnTextChanged;
		_portLineEdit.TextChanged += OnTextChanged;
		_ipAddressLineEdit.TextChanged += OnTextChanged;
		
		Multiplayer.ConnectedToServer += OnConnectedToServer;
		
		_hostButton.Disabled = true;
		_joinButton.Disabled = true;
		Validate();
	}
	
	private void Validate()
	{
		string portText = _portLineEdit.Text.Trim();
		if (!string.IsNullOrEmpty(portText) && 
		    int.TryParse(portText, out int portNumber) && 
		    portNumber is > 0 and <= 65535) 
		{
			_port = portNumber;
		} else {
			_port = -1;
		}

		string ipText = _ipAddressLineEdit.Text.Trim();
		if (!string.IsNullOrEmpty(ipText) &&
		    IPAddress.TryParse(ipText, out IPAddress ip) &&
		    ipText.Split('.').Length == 4)
		{
			_ipAddress = ip.ToString();   // 保存标准格式（如 "192.168.1.1"）
		} else {
			_ipAddress = string.Empty;
		}
		
		_hostButton.Disabled = _port <= 0;
		_joinButton.Disabled = _port <= 0 || string.IsNullOrEmpty(_ipAddress);
	}
	
	// 当按下主机按钮时调用
	private void OnHostButtonPressed()
	{
		// 创建ENetMultiplayerPeer实例
		ENetMultiplayerPeer serverPeer = new ENetMultiplayerPeer();
		// 设置服务器监听端口，等待客户端连接
		serverPeer.CreateServer(_port);
		// 将网络对等端设为服务器，开启网络服务
		Multiplayer.MultiplayerPeer = serverPeer;
		// 加载主场景
		GetTree().ChangeSceneToPacked(_mainScene);
	}
	
	// 当按下加入按钮时调用
	private void OnJoinButtonPressed()
	{
		// 创建ENetMultiplayerPeer实例
		ENetMultiplayerPeer clientPeer = new ENetMultiplayerPeer();
		// 设置服务器监听端口，连接到服务端
		clientPeer.CreateClient(_ipAddress, _port);
		// 将网络对等端设为客户端，开启网络服务
		Multiplayer.MultiplayerPeer = clientPeer;
	}
	
	// 当按下返回按钮时调用
	private void OnBackButtonPressed()
	{
		GetTree().ChangeSceneToPacked(_mainMenuScene);
	}
	
	// 当客户端连接到服务器时调用
	private void OnConnectedToServer()
	{
		Debug.Print($"客户端（id={Multiplayer.GetUniqueId()}）已连接到服务器");
		// 加载主场景                                                                                                               
		GetTree().ChangeSceneToPacked(_mainScene);
	}
	
	// 当输入框的文本改变时调用
	private void OnTextChanged(string newText)
	{
		Validate();
	}
}