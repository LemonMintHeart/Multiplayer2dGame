using Godot;

namespace Multiplayer2DGame.scripts.components;

public partial class HurtBoxComponent : Area2D
{
    [Signal]
    public delegate void HurtReceivedEventHandler();
    
    [Export] private HealthComponent _healthComponent;
    
    public override void _Ready()
    {
        if (IsMultiplayerAuthority()) {
            AreaEntered += OnAreaEntered;
        }
    }

    private void HandleHurt(HitBoxComponent hitBoxComponent)
    {
        hitBoxComponent.RegisterHitHurtBox(this);
        _healthComponent.TakeDamage(hitBoxComponent.HitDamage);
        
        EmitSignal(nameof(HurtReceived));
    }

    private void OnAreaEntered(Area2D otherArea)
    {
        if (otherArea is not HitBoxComponent hitBoxComponent) return;

        CallDeferred(nameof(HandleHurt), hitBoxComponent);
    }
}