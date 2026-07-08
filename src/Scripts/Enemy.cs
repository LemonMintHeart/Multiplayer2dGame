using System.Diagnostics;
using Godot;

namespace Multiplayer2DGame.scripts;

public partial class Enemy : CharacterBody2D
{
    [Export] private Area2D _area2D;

    private int _currentHealth = 5;

    public override void _Ready()
    {
        // 只有服务器端才处理碰撞逻辑，接收信号后同步到客户端
        if (IsMultiplayerAuthority()) {
            _area2D.AreaEntered += OnAreaEntered;
        }
        
    }

    private void OnAreaEntered(Area2D otherArea2D)
    {
        if (otherArea2D.Owner is Bullet bullet) {
            bullet.RegisterCollision();
            HandleHit();
        }
    }

    private void HandleHit()
    {
        _currentHealth -= 1;
        if (_currentHealth <= 0) {
            QueueFree();
        }
    }
}