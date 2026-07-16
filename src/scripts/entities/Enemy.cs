using System.Threading.Tasks;
using Multiplayer2DGame.scripts.global;
using Godot;
using Multiplayer2DGame.scripts.components;
using Multiplayer2DGame.scripts.fsm;

namespace Multiplayer2DGame.scripts.entities;

public partial class Enemy : CharacterBody2D
{
    private enum EnemyState
    {
        Spawn,
        Normal
    }
    
    [Export] private HealthComponent _healthComponent;
    [Export] private Timer _targetAcquisitionTimer;
    [Export] private Node2D _visuals;
    
    private CallableStateMachine<EnemyState> _stateMachine;

    private Vector2 _targetPosition;

    public override void _Ready()
    {
        // 只有服务器端才处理碰撞逻辑，接收信号后同步到客户端
        if (IsMultiplayerAuthority()) {
            _targetAcquisitionTimer.Timeout += OnTargetAcquisitionTimerTimeout;
            _healthComponent.Died += OnDied;
        }
        
        InitializeStateMachine();
    }

    public override void _PhysicsProcess(double delta)
    {
        _stateMachine.Update();
        
        if (IsMultiplayerAuthority()) {
            MoveAndSlide();
        }
    }
    
    #region 状态机
    // 初始化状态机
    private void InitializeStateMachine()
    {
        _stateMachine = new CallableStateMachine<EnemyState>();
		
        // 添加生成状态
        _stateMachine.AddStates(EnemyState.Spawn, new Callable(this, nameof(ProcessSpawn)), new Callable(this, nameof(EnterSpawn)), new Callable());
        // 添加普通状态
        _stateMachine.AddStates(EnemyState.Normal, new Callable(this, nameof(ProcessNormal)), new Callable(this, nameof(EnterNormal)), new Callable());
        
        _stateMachine.SetInitialState(EnemyState.Spawn);
    }

    private async void EnterSpawn()
    {
        await PlaySpawnAnimationAsync();
        _stateMachine.ChangeState(EnemyState.Normal);
    }

    private void ProcessSpawn() { }

    private void EnterNormal()
    {
        if (IsMultiplayerAuthority()) {
            AcquireTarget();
        }
    }

    private void ProcessNormal()
    {
        if (IsMultiplayerAuthority()) {
            Velocity = GlobalPosition.DirectionTo(_targetPosition) * 50;    
        }
        
        Flip();
    }
    #endregion
    
    // 播放生成动画
    private async Task PlaySpawnAnimationAsync()
    {
        Tween tween = CreateTween();
        tween.TweenProperty(_visuals, "scale", Vector2.One, 0.4f)
            .From(Vector2.Zero)
            .SetEase(Tween.EaseType.Out)
            .SetTrans(Tween.TransitionType.Back);

        // 等待补间动画完成
        await ToSignal(tween, Tween.SignalName.Finished);
    }

    // 水平翻转
    private void Flip()
    {
        _visuals.Scale = _targetPosition.X > GlobalPosition.X ? new Vector2(1, 1) : new Vector2(-1, 1);
    }
    
    // TargetAcquisitionTimer计时器计时结束后调用
    private void OnTargetAcquisitionTimerTimeout()
    {
        AcquireTarget();
    }

    // 查询目标位置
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

    // 敌人死亡时调用
    private void OnDied()
    {
        GameEvents.Instance.EmitEnemyDied();
        QueueFree();
    }
}