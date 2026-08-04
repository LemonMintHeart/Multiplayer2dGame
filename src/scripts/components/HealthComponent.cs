using Godot;

namespace Multiplayer2DGame.scripts.components;

[GlobalClass, Icon("res://addons/at-icons/node/heart.svg")]
public partial class HealthComponent : Node
{
    [Signal] public delegate void DamagedEventHandler(int amount);
    [Signal] public delegate void DiedEventHandler();
    [Signal] public delegate void HealthChangedEventHandler(int currentHealth, int maxHealth);
    
    [Export] public int MaxHealth { get; private set; } = 1;

    private int _currentHealth;

    public int CurrentHealth
    {
        get => _currentHealth;
        set
        {
            _currentHealth = value;
            EmitSignal(nameof(HealthChanged), _currentHealth, MaxHealth);
        }
    }

    public override void _Ready()
    {
        CurrentHealth = MaxHealth;
    }

    public void TakeDamage(int amount)
    {
        CurrentHealth = int.Clamp(CurrentHealth - amount, 0, MaxHealth);
        EmitSignal(nameof(Damaged), amount);

        if (CurrentHealth == 0) {
            EmitSignal(nameof(Died));
        }
    }
    
    public void AddMaxHealth(int amount)
    {
        MaxHealth += amount;
        CurrentHealth = int.Clamp(CurrentHealth + amount, 0, MaxHealth);
    }
}