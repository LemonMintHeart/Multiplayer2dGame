using System.Threading.Tasks;
using Multiplayer2DGame.scripts.global;
using Godot;
using Multiplayer2DGame.scripts.components;
using Multiplayer2DGame.scripts.enums;
using Multiplayer2DGame.scripts.fsm;
using Multiplayer2DGame.scripts.main;

namespace Multiplayer2DGame.scripts.entities;

[GlobalClass, Icon("res://addons/at-icons/node2d/skull.svg")]
public partial class Enemy : CharacterBody2D
{
    public static int ExtraMaxHealth = 0;
    
    [Export] private HealthComponent _healthComponent;
    [Export] private Timer _targetAcquisitionTimer;
    [Export] private Timer _attackCooldownTimer;
    [Export] private Timer _chargeTimer;
    [Export] private AnimationPlayer _animationPlayer;
    [Export] private Node2D _visuals;
    [Export] private CollisionShape2D _hitBoxCollisionShape;
    [Export] private HurtBoxComponent _hurtBoxComponent;
    [Export] private Sprite2D _attackAlertSprite;
    
    private PackedScene _impactParticlesScene = ResourceLoader.Load<PackedScene>("uid://d34lp4kelagdg");
    private PackedScene _groundParticlesScene = ResourceLoader.Load<PackedScene>("uid://dxv6184y4etk4");
    
    private CallableStateMachine<EnemyState> _stateMachine;
    private Vector2 _targetPosition;
    private Tween _attackAlertTween;
    private uint _defaultCollisionLayer;
    private uint _defaultCollisionMask;

    private bool _canAttack;
    
    public EnemyState CurrentState
    {
        get => _stateMachine.GetCurrentState();
        set => _stateMachine.ChangeState(value);
    }

    // 在场景刚被实例化，没有添加到场景树之前调用，用于初始化状态机
    // public override void _Notification(int what)
    // {
    //     if (what == NotificationSceneInstantiated) {
    //         InitializeStateMachine();
    //     }
    //     
    //     base._Notification(what);
    // }

    public override void _EnterTree()
    {
        InitializeStateMachine();
    }

    public override void _Ready()
    {
        // 只有服务器端才处理碰撞逻辑，接收信号后同步到客户端
        if (IsMultiplayerAuthority()) {
            _healthComponent.Died += OnDied;
            _hurtBoxComponent.HurtReceived += OnHurtReceived;
            _stateMachine.SetInitialState(EnemyState.Spawn);
        }
        
        _healthComponent.AddMaxHealth(ExtraMaxHealth);
        
        _defaultCollisionLayer = CollisionLayer;
        _defaultCollisionMask = CollisionMask;
        _attackAlertSprite.Scale = Vector2.Zero;
    }

    public override void _PhysicsProcess(double delta)
    {
        _stateMachine.Update();
        
        if (IsMultiplayerAuthority()) {
            MoveAndSlide();
        }
        
        // Debug.Print($"当前状态:{_stateMachine.GetCurrentState()}, 敌人位置:{GlobalPosition.X}, 目标位置:{_targetPosition.X}");
    }
    
    #region 状态机
    // 初始化状态机
    private void InitializeStateMachine()
    {
        // 实例化状态机
        _stateMachine = new CallableStateMachine<EnemyState>();
		
        // 添加生成状态
        _stateMachine.AddStates(EnemyState.Spawn, new Callable(this, MethodName.ProcessSpawn), new Callable(this, MethodName.EnterSpawn), new Callable(this, MethodName.ExitSpawn));
        // 添加普通状态
        _stateMachine.AddStates(EnemyState.Normal, new Callable(this, MethodName.ProcessNormal), new Callable(this, MethodName.EnterNormal), new Callable(this, MethodName.ExitNormal));
        // 添加蓄力状态
        _stateMachine.AddStates(EnemyState.Charge, new Callable(this, MethodName.ProcessCharge), new Callable(this, MethodName.EnterCharge), new Callable(this, MethodName.ExitCharge));
        // 添加攻击状态
        _stateMachine.AddStates(EnemyState.Attack, new Callable(this, MethodName.ProcessAttack), new Callable(this, MethodName.EnterAttack), new Callable(this, MethodName.ExitAttack));
        
        // 注册普通=>蓄力条件
        _stateMachine.AddTransition(EnemyState.Normal, EnemyState.Charge, new Callable(this, nameof(CanNormalToCharge)));
        // 注册蓄力=>攻击条件
        _stateMachine.AddTransition(EnemyState.Charge, EnemyState.Attack, new Callable(this, nameof(CanChargeToAttack)));
        // 注册攻击=>普通条件
        _stateMachine.AddTransition(EnemyState.Attack, EnemyState.Normal, new Callable(this, nameof(CanAttackToNormal)));
    }

    // 注册状态
    private async void EnterSpawn()
    {
        _hitBoxCollisionShape.Disabled = true;
        await PlaySpawnAnimationAsync();
        _stateMachine.ChangeState(EnemyState.Normal);
    }

    private void ProcessSpawn() { }

    private void ExitSpawn()
    {
        _hitBoxCollisionShape.Disabled = false;
    }

    private void EnterNormal()
    {
        if (IsMultiplayerAuthority()) {
            AcquireTarget();
            _targetAcquisitionTimer.Start();
        }
        
        // 播放动画
        _animationPlayer.Play("run");
    }

    private void ProcessNormal()
    {
        if (IsMultiplayerAuthority()) {
            Velocity = GlobalPosition.DirectionTo(_targetPosition) * 50;
            if (_targetAcquisitionTimer.IsStopped()) {
                AcquireTarget();
                _targetAcquisitionTimer.Start();
            }

            _canAttack = _attackCooldownTimer.IsStopped() || GlobalPosition.DistanceTo(_targetPosition) <= 32;
            _stateMachine.ChangeState(EnemyState.Charge);
        }
        
        Flip();
    }

    private void ExitNormal()
    {
        _animationPlayer.Play("RESET");
    }
    
    private void EnterCharge()
    {
        if (IsMultiplayerAuthority()) {
            AcquireTarget();
            _chargeTimer.Start();
        }

        // 显示攻击预警（RPC 同步到所有端）
        Rpc(MethodName.RpcShowAttackAlert);
    }

    private void ProcessCharge()
    {
        if (IsMultiplayerAuthority()) {
            Velocity = Velocity.Lerp(Vector2.Zero, 1.0f - Mathf.Exp(-15f * (float)GetProcessDeltaTime()));
            _stateMachine.ChangeState(EnemyState.Attack);
        }
    }

    private void ExitCharge()
    {
        // 关闭攻击预警（RPC 同步到所有端）
        Rpc(MethodName.RpcHideAttackAlert);
    }
    
    [Rpc(CallLocal = true, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void RpcShowAttackAlert()
    {
        if (_attackAlertTween != null && _attackAlertTween.IsValid()) {
            _attackAlertTween.Kill();
        }
        _attackAlertTween = CreateTween();
        _attackAlertTween.TweenProperty(_attackAlertSprite, "scale", Vector2.One, 0.2f)
            .SetEase(Tween.EaseType.Out)
            .SetTrans(Tween.TransitionType.Back);
    }

    [Rpc(CallLocal = true, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void RpcHideAttackAlert()
    {
        if (_attackAlertTween != null && _attackAlertTween.IsValid()) {
            _attackAlertTween.Kill();
        }
        _attackAlertTween = CreateTween();
        _attackAlertTween.TweenProperty(_attackAlertSprite, "scale", Vector2.Zero, 0.2f)
            .SetEase(Tween.EaseType.In)
            .SetTrans(Tween.TransitionType.Back);
    }

    private void EnterAttack()
    {
        if (IsMultiplayerAuthority()) {
            CollisionLayer = 0;
            CollisionMask = 1 << 0;
            Velocity = GlobalPosition.DirectionTo(_targetPosition) * 300;
        }
    }

    private void ProcessAttack()
    {
        if (IsMultiplayerAuthority()) {
            Velocity = Velocity.Lerp(Vector2.Zero, 1.0f - Mathf.Exp(-4f * (float)GetProcessDeltaTime()));
            _stateMachine.ChangeState(EnemyState.Normal);
        }
    }

    private void ExitAttack()
    {
        if (IsMultiplayerAuthority()) {
            CollisionLayer = _defaultCollisionLayer;
            CollisionMask = _defaultCollisionMask;
            _attackCooldownTimer.Start();
        }
    }
    
    // 注册条件
    private bool CanNormalToCharge() => _canAttack && GlobalPosition.DistanceTo(_targetPosition) <= 150;

    private bool CanChargeToAttack() => _chargeTimer.IsStopped();

    private bool CanAttackToNormal() => Velocity.Length() <= 25;
    #endregion
    
    // 播放生成动画
    private async Task PlaySpawnAnimationAsync()
    {
        Tween tween = CreateTween();
        tween.TweenProperty(_visuals, "scale", Vector2.One, 0.4f)
            .From(Vector2.Zero)
            .SetTrans(Tween.TransitionType.Back)
            .SetEase(Tween.EaseType.Out);

        // 等待补间动画完成
        await ToSignal(tween, Tween.SignalName.Finished);
    }

    // 水平翻转
    private void Flip()
    {
        _visuals.Scale = _targetPosition.X > GlobalPosition.X ? new Vector2(1, 1) : new Vector2(-1, 1);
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
    
    // 敌人受击时调用
    private void OnHurtReceived()
    {
        Rpc(MethodName.SpawnHitParticles);
    }

    // 生成敌人受击粒子
    [Rpc(CallLocal = true, TransferMode = MultiplayerPeer.TransferModeEnum.Unreliable)]
    private void SpawnHitParticles()
    {
        GpuParticles2D hitParticles = (GpuParticles2D)_impactParticlesScene.Instantiate();
        hitParticles.GlobalPosition = _hurtBoxComponent.GlobalPosition;
        GetParent().AddChild(hitParticles);
    }

    // 敌人死亡时调用
    private void OnDied()
    {
        Rpc(MethodName.SpawnGroundParticles);
        GameEvents.Instance.EmitEnemyDied();
        QueueFree();
    }
    
    // 生成敌人死亡后地面粒子
    [Rpc(CallLocal = true, TransferMode = MultiplayerPeer.TransferModeEnum.Unreliable)]
    private void SpawnGroundParticles()
    {
        GpuParticles2D groundParticles = (GpuParticles2D)_groundParticlesScene.Instantiate();
        groundParticles.GlobalPosition = GlobalPosition;
        
        Node2D background = Main.BackgroundMask;
        if (IsInstanceValid(background)) {
            background.AddChild(groundParticles);
        } else {
            GD.PushWarning("粒子未找到背景根节点！");
            GetParent().AddChild(groundParticles);
        }
    }
}