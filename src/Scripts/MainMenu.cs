using System.Diagnostics;
using Godot;

namespace Multiplayer2DGame.scripts;

public partial class MainMenu : Control
{
	private Button hostButton;
	private Button joinButton;
	
	// Called when the node enters the scene tree for the first time.
	public override void _Ready()
	{
		hostButton = GetNode<Button>("HBoxContainer/HostButton");
		joinButton = GetNode<Button>("HBoxContainer/JoinButton");

		hostButton.Pressed += _onHostPressed;
		joinButton.Pressed += _onJoinPressed;
	}

	public void _onHostPressed()
	{
		Debug.Print("按下“主机”按钮");
	}
	
	public void _onJoinPressed()
	{
		Debug.Print("按下“加入”按钮");
	}
}