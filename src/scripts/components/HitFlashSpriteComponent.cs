using Godot;

namespace Multiplayer2DGame.scripts.components;

[GlobalClass, Icon("res://addons/at-icons/node2d/area.svg")]
public partial class HitFlashSpriteComponent : Sprite2D
{
	[Export] private HealthComponent _healthComponent;

	private Tween _shaderTween;

	public int PeerIdFilter = -1;
	
	public override void _Ready()
	{
		if (IsMultiplayerAuthority()) {
			_healthComponent.Damaged += OnHealthComponentDamaged;
		}
	}
	
	private void OnHealthComponentDamaged(int amount)
	{
		if (PeerIdFilter > -1) {
			RpcId(PeerIdFilter, MethodName.PlayHighlight);
		} else {
			Rpc(MethodName.PlayHighlight);
		}
	}

	[Rpc(CallLocal = true, TransferMode = MultiplayerPeer.TransferModeEnum.Unreliable)]
	private void PlayHighlight()
	{
		if (_shaderTween != null && _shaderTween.IsValid()) {
			_shaderTween.Kill();
		}
		
		_shaderTween = CreateTween();
		_shaderTween.TweenProperty(Material, "shader_parameter/percent", 0, 0.15)
			.From(1)
			.SetTrans(Tween.TransitionType.Quint)
			.SetEase(Tween.EaseType.In);
	}
}