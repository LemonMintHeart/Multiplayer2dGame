using global::Multiplayer2DGame.scripts.global;
using Godot;
using Multiplayer2DGame.scripts.components;

namespace Multiplayer2DGame.scripts.entities;

public partial class Enemy : CharacterBody2D
{
    [Export] private HealthComponent _healthComponent;
    [Export] private Timer _targetAcquisitionTimer;
    [Export] private Area2D _area2D;

    private Vector2 _targetPosition;

    public override void _Ready()
    {
        // 只有服务器端才处理碰撞逻辑，接收信号后同步到客户端
        if (IsMultiplayerAuthority()) {
            _area2D.AreaEntered += OnAreaEntered;
            _targetAcquisitionTimer.Timeout += OnTargetAcquisitionTimerTimeout;
            _healthComponent.Died += OnDied;
        
            AcquireTarget();
        }
    }

    public override void _PhysicsProcess(double delta)
    {
        Velocity = GlobalPosition.DirectionTo(_targetPosition) * 50;
        MoveAndSlide();
    }
    
    private void HandleHit()
    {
        _healthComponent.TakeDamage(1);
    }

    private void OnTargetAcquisitionTimerTimeout()
    {
        AcquireTarget();
    }

    private void AcquireTarget()
    {
        Godot.Collections.Array<Node> players = GetTree().GetNodesInGroup("Player");
        Player nearestPlayer = null;
        float nearestSquaredDistance = 0f;
        
        if (players.Count == 0) return;
        
        foreach (Node node in players)
        {
            if (node is not Player player) continue;

            if (nearestPlayer == null) {
                nearestPlayer = player;
                nearestSquaredDistance = nearestPlayer.GlobalPosition.DistanceSquaredTo(GlobalPosition);
            } else {
                float playerSquaredDistance = player.GlobalPosition.DistanceSquaredTo(GlobalPosition);
                if (playerSquaredDistance < nearestSquaredDistance) {
                    nearestSquaredDistance = playerSquaredDistance;
                    nearestPlayer = player;
                }
            }
        }

        if (nearestPlayer != null) {
            _targetPosition = nearestPlayer.GlobalPosition;
        }
    }

    private void OnAreaEntered(Area2D otherArea2D)
    {
        if (otherArea2D.Owner is Bullet bullet) {
            bullet.RegisterCollision();
            HandleHit();
        }
    }

    private void OnDied()
    {
        GameEvents.Instance.EmitEnemyDied();
        QueueFree();
    }
}