using Godot;

namespace Multiplayer2DGame.scripts.components;

public partial class HealthComponent : Node
{
    [Signal]
    public delegate void DamagedEventHandler(int amount);
    [Signal]
    public delegate void DiedEventHandler();
    
    [Export] private int _maxHealth = 1;
    
    private int _currentHealth;

    public override void _Ready()
    {
        _currentHealth = _maxHealth;
    }

    public void TakeDamage(int amount)
    {
        _currentHealth = int.Clamp(_currentHealth - amount, 0, _maxHealth);
        EmitSignal(nameof(Damaged), amount);

        if (_currentHealth == 0) {
            EmitSignal(nameof(Died));
        }
    }
}