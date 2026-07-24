using Godot;

namespace Multiplayer2DGame.scripts.ui;

public partial class MainMenu : Control
{
	[Export] private Button _singlePlayerButton;
	[Export] private Button _multiPlayerButton;
	[Export] private Button _quitButton;
	
	private PackedScene _mainScene = ResourceLoader.Load<PackedScene>("uid://c377beggcljm8");
	private PackedScene _multiPlayerMenuScene = ResourceLoader.Load<PackedScene>("uid://bogrs85dut3i7");
	
	// 初始化
	public override void _Ready()
	{
		// 连接信号
		_singlePlayerButton.Pressed += OnSinglePlayerButtonPressed;
		_multiPlayerButton.Pressed += OnMultiPlayerButtonPressed;
		_quitButton.Pressed += OnQuitButtonPressed;
	}
	
	private void OnSinglePlayerButtonPressed()
	{
		GetTree().ChangeSceneToPacked(_mainScene);
	}
	
	private void OnMultiPlayerButtonPressed()
	{
		GetTree().ChangeSceneToPacked(_multiPlayerMenuScene);
	}
	
	private void OnQuitButtonPressed()
	{
		GetTree().Quit();
	}
}