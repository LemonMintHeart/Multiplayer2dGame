using Godot;

namespace Multiplayer2DGame.scripts.components;

public partial class HitBoxComponent : Area2D
{
    [Signal]
    public delegate void HitHurtBoxEventHandler(HurtBoxComponent hurtBoxComponent);
    
    public int HitDamage = 1;
    
    
    public void RegisterHitHurtBox(HurtBoxComponent hurtBoxComponent)
    {
        EmitSignal(nameof(HitHurtBox), hurtBoxComponent);
    }
}