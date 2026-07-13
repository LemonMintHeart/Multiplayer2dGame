using System.Diagnostics;
using Multiplayer2DGame.scripts.global;
using Godot;
using Multiplayer2DGame.scripts.entities;

namespace Multiplayer2DGame.scripts.managers;

public partial class EnemyManager : Node
{
    private const int BaseRoundTime = 10;
    private const int RoundGrowth = 1;
    private const float BaseEnemySpawnTime = 2;
    private const float EnemySpawnTimeGrowth = 0.15f;
    
    [Signal]
    public delegate void RoundBeginEventHandler(int roundNumber);
    
    [Export] private Node _enemySpawnRoot;
    [Export] private Timer _spawnIntervalTimer;
    [Export] private Timer _roundTimer;
    [Export] private ReferenceRect _spawnRect;
    
    private PackedScene _enemyScene = ResourceLoader.Load<PackedScene>("uid://5arje6x6p862");
    
    private int _roundCount = 1;
    private int _spawnEnemyCount;
    
    public override void _Ready()
    {
        if (IsMultiplayerAuthority()) {
            GameEvents.Instance.EnemyDied += OnEnemyDied;
            _spawnIntervalTimer.Timeout += OnSpawnIntervalTimerTimeout;
            _roundTimer.Timeout += OnRoundTimerTimeout;
            
            BeginRound();
        }
    }
    
    private void BeginRound()
    {
        _roundTimer.WaitTime = BaseRoundTime + (_roundCount-1) * RoundGrowth;
        _roundTimer.Start();
        
        _spawnIntervalTimer.WaitTime = BaseEnemySpawnTime - (_roundCount-1) * EnemySpawnTimeGrowth;
        _spawnIntervalTimer.Start();

        EmitSignal(nameof(RoundBegin), _roundCount);
        Debug.Print($"回合 {_roundCount} 开始 [波次时长：{_roundTimer.WaitTime}] [敌人刷新频率：{_spawnIntervalTimer.WaitTime:F2}]");
    }

    private bool CheckRoundCompleted()
    {
        if (_roundTimer.IsStopped() && _spawnEnemyCount == 0) {
            Debug.Print($"回合 {_roundCount} 结束");
            _roundCount++;
            return true;
        }
        return false;
    }
    
    

    // SpawnInterval计时器计时结束时调用
    private void OnSpawnIntervalTimerTimeout()
    {
        SpawnEnemy();
        _spawnIntervalTimer.Start();
    }

    // 生成敌人
    private void SpawnEnemy()
    {
        Enemy enemy = (Enemy)_enemyScene.Instantiate();
        enemy.GlobalPosition = GetRandomSpawnPosition();
        _enemySpawnRoot.AddChild(enemy, true);
        _spawnEnemyCount++;
    }
    
    // 获取敌人生成位置
    private Vector2 GetRandomSpawnPosition()
    {
        RandomNumberGenerator rng = new RandomNumberGenerator();
        float x = rng.RandfRange(0, _spawnRect.Size.X);
        float y = rng.RandfRange(0, _spawnRect.Size.Y);

        return _spawnRect.GlobalPosition + new Vector2(x, y);
    }
    
    // 当敌人死亡时调用
    private void OnEnemyDied()
    {
        _spawnEnemyCount--;
        
        if (CheckRoundCompleted()) {
            BeginRound();
        }
    }

    // 回合计时器计时结束时调用
    private void OnRoundTimerTimeout()
    {
        _spawnIntervalTimer.Stop();
        
        if (CheckRoundCompleted()) {
            BeginRound();
        }
    }
    
    // 获取回合计时器的剩余事件
    public double GetRoundTimerRemaining()
    {
        return _roundTimer.TimeLeft;
    }
    
}