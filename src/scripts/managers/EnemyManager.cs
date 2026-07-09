using System;
using Godot;
using Multiplayer2DGame.scripts.entities;

namespace Multiplayer2DGame.scripts.managers;

public partial class EnemyManager : Node
{
    [Export] private Node _enemySpawnRoot;
    [Export] private Timer _spawnIntervalTimer;
    [Export] private ReferenceRect _spawnRect;
    
    private PackedScene _enemyScene = ResourceLoader.Load<PackedScene>("uid://5arje6x6p862");
    
    public override void _Ready()
    {
        if (IsMultiplayerAuthority()) {
            _spawnIntervalTimer.Timeout += OnSpawnIntervalTimerTimeout;
        }
    }

    // SpawnInterval计时器计时结束时调用
    private void OnSpawnIntervalTimerTimeout()
    {
        SpawnEnemy();
    }

    // 生成敌人
    private void SpawnEnemy()
    {
        Enemy enemy = (Enemy)_enemyScene.Instantiate();
        enemy.GlobalPosition = GetRandomSpawnPosition();
        _enemySpawnRoot.AddChild(enemy, true);
    }
    
    // 获取敌人生成位置
    private Vector2 GetRandomSpawnPosition()
    {
        RandomNumberGenerator rng = new RandomNumberGenerator();
        float x = rng.RandfRange(0, _spawnRect.Size.X);
        float y = rng.RandfRange(0, _spawnRect.Size.Y);

        return _spawnRect.GlobalPosition + new Vector2(x, y);
    }
}