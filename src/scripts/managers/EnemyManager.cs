using System.Diagnostics;
using Multiplayer2DGame.scripts.global;
using Godot;
using Multiplayer2DGame.scripts.entities;

namespace Multiplayer2DGame.scripts.managers;

[GlobalClass, Icon("res://addons/at-icons/node/ghost.svg")]
public partial class EnemyManager : Node
{
    private const float BaseRoundTime = 5;
    private const float RoundGrowth = 0.5f;
    private const float BaseEnemySpawnTime = 2;
    private const float Alpha = 0.8f;  // 衰减系数 α
    private const float Beta = 0.25f;  // 缩放系数 β
    private const float Gamma = 2;     // 增长倍数 γ
    
    [Signal] public delegate void RoundChangedEventHandler(int roundNumber);
    [Signal] public delegate void RoundClearedEventHandler();
    [Signal] public delegate void RoundCompletedEventHandler();
    [Signal] public delegate void GameCompletedEventHandler();

    [Export] private UpgradeManager _upgradeManager;
    [Export] private Node _enemySpawnRoot;
    [Export] private Timer _spawnIntervalTimer;
    [Export] private Timer _roundTimer;
    [Export] private ReferenceRect _spawnRect;
    [Export] private int _maxRounds = 15;
    
    private PackedScene _enemyScene = ResourceLoader.Load<PackedScene>("uid://5arje6x6p862");

    private int _roundCount = 1;
    private int _spawnEnemyCount;

    private int RoundCount
    {
        get => _roundCount;
        set
        {
            _roundCount = value;
            EmitSignal(nameof(RoundChanged), _roundCount);
        }
    }

    public override void _Ready()
    {
        Enemy.ExtraMaxHealth = 0;
        
        if (IsMultiplayerAuthority()) {
            GameEvents.Instance.EnemyDied += OnEnemyDied;
            _upgradeManager.AllUpgradeSelected += OnAllUpgradeSelected;
            _spawnIntervalTimer.Timeout += OnSpawnIntervalTimerTimeout;
            _roundTimer.Timeout += OnRoundTimerTimeout;
        }
    }
    
    // 场景销毁时取消订阅，避免旧的 EnemyManager 还接收信号
    public override void _ExitTree()
    {
        if (GameEvents.Instance != null) {
            GameEvents.Instance.EnemyDied -= OnEnemyDied;
        }
    }

    public void StartGame()
    {
        if (IsMultiplayerAuthority()) {
            RoundCount = 1;
            BeginRound();
        }
    }
    
    // 回合开始
    private void BeginRound()
    {
        _roundTimer.WaitTime = BaseRoundTime + (RoundCount-1) * RoundGrowth;
        _roundTimer.Start();

        _spawnIntervalTimer.WaitTime = _roundCount == 1 ? BaseEnemySpawnTime : CalculateEnemySpawnTime((float)_spawnIntervalTimer.WaitTime);
        _spawnIntervalTimer.Start();
        
        PushRoundState();
        Debug.Print($"回合 {RoundCount} 开始 [波次时长：{_roundTimer.WaitTime:F1}] [敌人刷新频率：{_spawnIntervalTimer.WaitTime:F2}] [敌人额外生命值：{Enemy.ExtraMaxHealth}]");
    }

    // 检查回合是否完成
    private bool CheckRoundCompleted()
    {
        if (_roundTimer.IsStopped() && _spawnEnemyCount == 0) {
            return true;
        }
        
        return false;
    }
    
    // 同步回合状态
    public void PushRoundState(int toPeerId = -1)
    {
        if (!IsMultiplayerAuthority())
            return;

        var data = new Godot.Collections.Dictionary
        {
            ["round_timer_is_running"] = !_roundTimer.IsStopped(),
            ["round_timer_time_left"] = _roundTimer.TimeLeft,
            ["round_count"] = RoundCount
        };

        if (toPeerId > -1 && toPeerId != 1) { 
            // 新玩家加入时，只为新玩家同步
            RpcId(toPeerId, MethodName.ApplyRoundState, data);
        } else { 
            // 回合变化时，为所有玩家同步
            Rpc(MethodName.ApplyRoundState, data);
        }
    }

    // 同步回合状态
    [Rpc(CallLocal = false, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void ApplyRoundState(Godot.Collections.Dictionary data)
    {
        // 从字典读取数据并应用
        float waitTime = (float)data["round_timer_time_left"];
        if (waitTime > 0) {
            _roundTimer.WaitTime = waitTime;
        }

        bool roundTimerIsRunning = (bool)data["round_timer_is_running"];
        if (roundTimerIsRunning) {
            _roundTimer.Start();
        }
            
        RoundCount = (int)data["round_count"];
    }

    // 计算敌人生成间隔
    private float CalculateEnemySpawnTime(float x)
    {
        x -= Alpha * Mathf.Log(1f + Beta * x);
        if ((_roundCount-1) % 5 == 0) {
            Enemy.ExtraMaxHealth++;
            x *= Gamma;
        }

        return x;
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

    private void EndRound()
    {
        Debug.Print($"回合 {RoundCount} 结束");
        EmitSignal(nameof(RoundCompleted));
        RoundCount++;
    }
    
    // 游戏胜利
    private async void CompleteGameAsync()
    {
        await ToSignal(GetTree().CreateTimer(2), SceneTreeTimer.SignalName.Timeout);
        EmitSignal(nameof(GameCompleted));
    }
    
    // 当敌人死亡时调用
    private void OnEnemyDied()
    {
        _spawnEnemyCount--;
        
        if (CheckRoundCompleted()) {
            if (_roundCount >= _maxRounds) {
                CompleteGameAsync();
            } else {
                EmitSignal(nameof(RoundCleared));
            }
        }
    }

    // 回合计时器计时结束时调用
    private void OnRoundTimerTimeout()
    {
        _spawnIntervalTimer.Stop();
        
        if (CheckRoundCompleted()) {
            if (_roundCount >= _maxRounds) {
                CompleteGameAsync();
            } else {
                EmitSignal(nameof(RoundCleared));
            }
        }
    }
    
    // 获取回合计时器的剩余事件
    public double GetRoundTimerRemaining()
    {
        return _roundTimer.TimeLeft;
    }
    
    private void OnAllUpgradeSelected()
    {
        EndRound();
        BeginRound();
    }
}