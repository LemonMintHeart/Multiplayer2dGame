using Godot;

namespace Multiplayer2DGame.scripts.components;

[GlobalClass, Icon("res://addons/at-icons/node2d/box_wireframe.svg")]
public partial class HitBoxComponent : Area2D
{
    [Signal]
    public delegate void HitDetectedEventHandler(HurtBoxComponent hurtBoxComponent);
    
    public int HitDamage { get; set; } = 1;
    public int SourcePeerId;
    public bool IsHitHandled;
    
    public void RegisterHitHurtBox(HurtBoxComponent hurtBoxComponent)
    {
        EmitSignal(nameof(HitDetected), hurtBoxComponent);
    }
}