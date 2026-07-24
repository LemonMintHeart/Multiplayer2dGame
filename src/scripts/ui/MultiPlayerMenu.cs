using System.Diagnostics;
using System.Net;
using Godot;
using Multiplayer2DGame.scripts.entities;

namespace Multiplayer2DGame.scripts.ui;

public partial class MultiPlayerMenu : MarginContainer
{
	[Export] private Button _hostButton;
	[Export] private Button _joinButton;
	[Export] private Button _backButton;
	[Export] private LineEdit _playerNameLineEdit;
	[Export] private LineEdit _portLineEdit;
	[Export] private LineEdit _ipAddressLineEdit;
	[Export] private MarginContainer _errorMarginContainer;
	[Export] private Label _clientErrorLabel;
	[Export] private Label _serverErrorLabel;
	[Export] private Label _connectionStatusLabel;
	[Export] private Button _errorConfirmButton;
	
	private PackedScene _mainScene = ResourceLoader.Load<PackedScene>("uid://c377beggcljm8");
	private PackedScene _mainMenuScene = ResourceLoader.Load<PackedScene>("uid://b5ttth2y22gm");
	
	private bool _isConnecting;

	private bool IsConnecting
	{
		get => _isConnecting;
		set
		{
			_isConnecting = value;
			if (_isConnecting) {
				_connectionStatusLabel.Text = $"正在连接----{MultiPlayerConfig.IPAddress}:{MultiPlayerConfig.Port}···";
				_connectionStatusLabel.Visible = true;
			} else {
				_connectionStatusLabel.Visible = false;
			}
		}
	}

	public override void _Ready()
	{
		_hostButton.Pressed += OnHostButtonPressed;
		_joinButton.Pressed += OnJoinButtonPressed;
		_backButton.Pressed += OnBackButtonPressed;
		_errorConfirmButton.Pressed += OnErrorConfirmButtonPressed;

		_playerNameLineEdit.TextChanged += OnTextChanged;
		_portLineEdit.TextChanged += OnTextChanged;
		_ipAddressLineEdit.TextChanged += OnTextChanged;
		
		Multiplayer.ConnectedToServer += OnConnectedToServer;
		Multiplayer.ConnectionFailed += OnConnectionFailed;

		_playerNameLineEdit.Text = MultiPlayerConfig.PlayerName;
		_ipAddressLineEdit.Text = MultiPlayerConfig.IPAddress;
		_portLineEdit.Text = MultiPlayerConfig.Port.ToString();
		
		_hostButton.Disabled = true;
		_joinButton.Disabled = true;
		Validate();

		_errorMarginContainer.Visible = false;
		_connectionStatusLabel.Visible = false;
	}

	private void Validate()
	{
		string portText = _portLineEdit.Text.Trim();
		if (!string.IsNullOrEmpty(portText) && 
		    int.TryParse(portText, out int portNumber) && 
		    portNumber is > 0 and <= 65535) 
		{
			MultiPlayerConfig.Port = portNumber;
		} else {
			MultiPlayerConfig.Port = -1;
		}

		string ipText = _ipAddressLineEdit.Text.Trim();
		if (!string.IsNullOrEmpty(ipText) &&
		    IPAddress.TryParse(ipText, out IPAddress ip) &&
		    ipText.Split('.').Length == 4)
		{
			MultiPlayerConfig.IPAddress = ip.ToString();   // 保存标准格式（如 "192.168.1.1"）
		} else {
			MultiPlayerConfig.IPAddress = string.Empty;
		}
		
		MultiPlayerConfig.PlayerName = _playerNameLineEdit.Text;
		
		_hostButton.Disabled = IsConnecting || MultiPlayerConfig.Port <= 0;
		_joinButton.Disabled = IsConnecting || MultiPlayerConfig.Port <= 0 || string.IsNullOrEmpty(MultiPlayerConfig.IPAddress);
	}

	private void ShowServerError(Error error)
	{
		_errorMarginContainer.Visible = true;
		_serverErrorLabel.Text += $"\n错误代码：{(int)error}";
		_serverErrorLabel.Visible = true;
		_clientErrorLabel.Visible = false;
	}
	
	private void ShowClientError(Error error)
	{
		_errorMarginContainer.Visible = true;
		_clientErrorLabel.Text += $"\n错误代码：{(int)error}";
		_clientErrorLabel.Visible = true;
		_serverErrorLabel.Visible = false;
	}
	
	// 当按下主机按钮时调用
	private void OnHostButtonPressed()
	{
		// 创建ENetMultiplayerPeer实例
		ENetMultiplayerPeer serverPeer = new ENetMultiplayerPeer();
		// 设置服务器监听端口，等待客户端连接
		Error error = serverPeer.CreateServer(MultiPlayerConfig.Port);
		
		if (error != Error.Ok) {
			ShowServerError(error);
			return;
		}
		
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
		Error error = clientPeer.CreateClient(MultiPlayerConfig.IPAddress, MultiPlayerConfig.Port);
		
		if (error != Error.Ok) {
			ShowClientError(error);
			return;
		}

		IsConnecting = true;
		Validate();
		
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

	// 当客户端连接服务器失败时调用
	private void OnConnectionFailed()
	{
		IsConnecting = false;
		Validate();
		ShowClientError(Error.CantConnect);
	}
	
	// 当输入框的文本改变时调用
	private void OnTextChanged(string newText)
	{
		Validate();
	}
	
	// 当按下错误确认按钮时调用
	private void OnErrorConfirmButtonPressed()
	{
		_errorMarginContainer.Visible = false;
	}
}