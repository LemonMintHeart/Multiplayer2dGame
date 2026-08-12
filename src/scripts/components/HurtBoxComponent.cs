using Godot;

namespace Multiplayer2DGame.scripts.components;

[GlobalClass, Icon("res://addons/at-icons/node2d/box_wireframe.svg")]
public partial class HurtBoxComponent : Area2D
{
    [Signal] public delegate void HurtReceivedEventHandler();
    
    [Export] private HealthComponent _healthComponent;

    public int PeerIdFilter = -1; // -1 表示未配置对等端过滤器
    public bool DisableCollisions;
    
    public override void _Ready()
    {
        if (IsMultiplayerAuthority()) {
            AreaEntered += OnAreaEntered;
        }
    }

    private void HandleHurt(HitBoxComponent hitBoxComponent)
    {
        if (hitBoxComponent.IsHitHandled || DisableCollisions) return;
        
        hitBoxComponent.RegisterHitHurtBox(this);
        _healthComponent.TakeDamage(hitBoxComponent.HitDamage);
        
        EmitSignal(nameof(HurtReceived));
    }

    private void OnAreaEntered(Area2D otherArea)
    {
        if (otherArea is not HitBoxComponent hitBoxComponent) return;
        if (PeerIdFilter > -1 && hitBoxComponent.SourcePeerId != PeerIdFilter) return;

        CallDeferred(nameof(HandleHurt), hitBoxComponent);
    }
}