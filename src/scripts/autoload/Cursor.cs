using Godot;

namespace Multiplayer2DGame.scripts.autoload;

public partial class Cursor : CanvasLayer
{
	// 指针模式：Arrow = 鼠标指针（菜单/暂停），Crosshair = 准星（游戏内）
	public enum CursorMode
	{
		Arrow,
		Crosshair
	}

	[Export] private Sprite2D _cursorSprite;
	[Export] private Sprite2D _crosshairSprite;

	// 静态单例访问器，与 GameEvents.Instance 保持一致
	public static Cursor Instance { get; private set; }

	public CursorMode Mode { get; private set; } = CursorMode.Arrow;

	public override void _EnterTree()
	{
		Instance = this;
	}

	public override void _ExitTree()
	{
		Instance = null;
	}

	public override void _Ready()
	{
		Input.MouseMode = Input.MouseModeEnum.Hidden;
		SetMode(CursorMode.Arrow); // 默认鼠标指针（主菜单等游戏外场景）
	}

	/// <summary>切换指针样式，由 Main / PauseMenu 在合适的时机调用。</summary>
	public void SetMode(CursorMode mode)
	{
		Mode = mode;
		_cursorSprite.Visible = mode == CursorMode.Arrow;
		_crosshairSprite.Visible = mode == CursorMode.Crosshair;
	}

	public override void _Process(double delta)
	{
		// 两个精灵都跟随鼠标，显示哪个由 SetMode 的可见性决定
		Vector2 mousePos = GetViewport().GetMousePosition();
		_cursorSprite.GlobalPosition = mousePos;
		_crosshairSprite.GlobalPosition = mousePos;
	}
}
