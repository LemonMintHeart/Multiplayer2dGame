using Godot;
using Multiplayer2DGame.resources.upgrade;
using Multiplayer2DGame.scripts.components;

namespace Multiplayer2DGame.scripts.entities;

[GlobalClass, Icon("res://addons/at-icons/node2d/gift.svg")]
public partial class UpgradeOption : Node2D
{
    [Signal] public delegate void SelectedEventHandler(int index, int forPeerId);
    
    [Export] private HealthComponent _healthComponent;
    [Export] private HurtBoxComponent _hurtBoxComponent;
    
    private UpgradeResource _assignedResource;
    private int _upgradeIndex;
    private int _peerIdFilter; 

    public override void _Ready()
    {
        _healthComponent.Died += OnDied;
        
        _hurtBoxComponent.PeerIdFilter = _peerIdFilter; 
    }

    public void SetUpgradeIndex(int index)
    {
        _upgradeIndex = index;
    }

    public void SetPeerIdFilter(int newPeerId)
    {
        _peerIdFilter = newPeerId;
        _hurtBoxComponent.PeerIdFilter = _peerIdFilter; 
    }
    
    public void SetUpgradeResource(UpgradeResource upgradeResource)
    {
        _assignedResource = upgradeResource;
    }
    
    private void OnDied()
    {
        EmitSignal(nameof(Selected), _upgradeIndex, _peerIdFilter);
    }
}