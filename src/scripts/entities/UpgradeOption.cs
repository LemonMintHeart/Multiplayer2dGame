using Godot;
using Godot.Collections;
using Multiplayer2DGame.resources.upgrade;
using Multiplayer2DGame.scripts.components;
using Multiplayer2DGame.scripts.main;

namespace Multiplayer2DGame.scripts.entities;

[GlobalClass, Icon("res://addons/at-icons/node2d/gift.svg")]
public partial class UpgradeOption : Node2D
{
    [Signal] public delegate void SelectedEventHandler(int index, int forPeerId);
    
    [Export] private HealthComponent _healthComponent;
    [Export] private HurtBoxComponent _hurtBoxComponent;
    [Export] private AnimationPlayer _animationPlayer;
    [Export] private HitFlashSpriteComponent _hitFlashSpriteComponent;
    
    private PackedScene _impactParticlesScene = ResourceLoader.Load<PackedScene>("uid://d34lp4kelagdg");
    private PackedScene _groundParticlesScene = ResourceLoader.Load<PackedScene>("uid://dxv6184y4etk4");
    
    private UpgradeResource _assignedResource;
    private int _upgradeIndex;
    private int _peerIdFilter = -1; 

    public override void _Ready()
    {
        if (IsMultiplayerAuthority()) {
            Multiplayer.PeerDisconnected += OnPeerDisconnected;
        }
        
        _healthComponent.Died += OnDied;
        _hurtBoxComponent.HurtReceived += OnHurtReceived; 
        
        _hitFlashSpriteComponent.Scale = Vector2.Zero;
        SetPeerIdFilter(_peerIdFilter);
    }

    public void SetUpgradeIndex(int index)
    {
        _upgradeIndex = index;
    }

    public void SetPeerIdFilter(int newPeerId)
    {
        _peerIdFilter = newPeerId;
        _hurtBoxComponent.PeerIdFilter = _peerIdFilter; 
        _hitFlashSpriteComponent.PeerIdFilter = _peerIdFilter;
    }
    
    public void SetUpgradeResource(UpgradeResource upgradeResource)
    {
        _assignedResource = upgradeResource;
    }

    public void PlayIn(float delay = 0f)
    {
        Tween tween = CreateTween();
        tween.TweenInterval(delay);
        tween.TweenCallback(Callable.From(() => _animationPlayer.Play("spawn")));
    }
    
    // 生成升级选项受击粒子
    [Rpc(CallLocal = true, TransferMode = MultiplayerPeer.TransferModeEnum.Unreliable)]
    private void SpawnHitParticles()
    {
        GpuParticles2D hitParticles = (GpuParticles2D)_impactParticlesScene.Instantiate();
        hitParticles.GlobalPosition = _hurtBoxComponent.GlobalPosition;
        GetParent().AddChild(hitParticles);
    }
    
    // 生成敌人死亡后地面粒子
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

    private void Kill()
    {
        SpawnGroundParticles();
        QueueFree();
    }

    private void Despawn()
    {
        _animationPlayer.Play("despawn");
    }

    [Rpc(CallLocal = true, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void KillAll(string killedName)
    {
        Array<Node> upgradeOptions = GetTree().GetNodesInGroup("UpgradeOption");

        foreach (Node node in upgradeOptions) {
            if (node is not UpgradeOption upgradeOption) continue;

            if (upgradeOption._peerIdFilter == _peerIdFilter) {
                if (upgradeOption.Name == killedName) {
                    upgradeOption.Kill();
                } else {
                    upgradeOption.Despawn();
                }
            }
        }
    }
    
    // 升级选项受击时调用
    private void OnHurtReceived()
    {
        RpcId(_peerIdFilter, MethodName.SpawnHitParticles);
    }
    
    private void OnDied()
    {
        EmitSignal(nameof(Selected), _upgradeIndex, _peerIdFilter);
        
        // 仅向服务器和选择升级的客户端发起销毁
        RpcId(MultiplayerPeer.TargetPeerServer, MethodName.KillAll, Name);
        if (_peerIdFilter != MultiplayerPeer.TargetPeerServer) {
            RpcId(_peerIdFilter, MethodName.KillAll, Name);
        }
    }
    
    private void OnPeerDisconnected(long id)
    {
        if ((int)id == _peerIdFilter) {
            Despawn();
        }
    }
}