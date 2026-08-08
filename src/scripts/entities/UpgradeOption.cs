using Godot;
using Multiplayer2DGame.resources.upgrade;
using Multiplayer2DGame.scripts.components;

namespace Multiplayer2DGame.scripts.entities;

public partial class UpgradeOption : Node2D
{
    [Signal] public delegate void SelectedEventHandler(int index);
    
    [Export] private HealthComponent _healthComponent;
    
    private int _upgradeIndex;
    private UpgradeResource _assignedResource;

    public override void _Ready()
    {
        _healthComponent.Died += OnDied;
    }

    public void SetUpgradeIndex(int index)
    {
        _upgradeIndex = index;
    }
    
    public void SetUpgradeResource(UpgradeResource upgradeResource)
    {
        _assignedResource = upgradeResource;
    }
    
    private void OnDied()
    {
        EmitSignal(nameof(Selected), _upgradeIndex);
    }
}