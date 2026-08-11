using Godot;
using Godot.Collections;
using Multiplayer2DGame.resources.upgrade;
using Multiplayer2DGame.scripts.components;

namespace Multiplayer2DGame.scripts.entities;

[GlobalClass, Icon("res://addons/at-icons/node2d/gift.svg")]
public partial class UpgradeOption : Node2D
{
    [Signal] public delegate void SelectedEventHandler(int index, int forPeerId);
    
    [Export] private HealthComponent _healthComponent;
    [Export] private HurtBoxComponent _hurtBoxComponent;
    
    private UpgradeResource _assignedResource;
    private int _upgradeIndex;
    private int _peerIdFilter; 

    public override void _Ready()
    {
        if (IsMultiplayerAuthority()) {
            Multiplayer.PeerDisconnected += OnPeerDisconnected;
        }
        
        _healthComponent.Died += OnDied;
        
        _hurtBoxComponent.PeerIdFilter = _peerIdFilter; 
    }

    public void SetUpgradeIndex(int index)
    {
        _upgradeIndex = index;
    }

    public void SetPeerIdFilter(int newPeerId)
    {
        _peerIdFilter = newPeerId;
        _hurtBoxComponent.PeerIdFilter = _peerIdFilter; 
    }
    
    public void SetUpgradeResource(UpgradeResource upgradeResource)
    {
        _assignedResource = upgradeResource;
    }

    private void Kill()
    {
        QueueFree();
    }

    [Rpc(CallLocal = true, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void KillAll()
    {
        Array<Node> upgradeOptions = GetTree().GetNodesInGroup("UpgradeOption");

        foreach (Node node in upgradeOptions) {
            if (node is not UpgradeOption upgradeOption) continue;

            if (upgradeOption._peerIdFilter == _peerIdFilter) {
                upgradeOption.Kill();
            }
        }
    }
    
    private void OnDied()
    {
        EmitSignal(nameof(Selected), _upgradeIndex, _peerIdFilter);
        
        // 仅向服务器和选择升级的客户端发起销毁
        RpcId(MultiplayerPeer.TargetPeerServer, MethodName.KillAll);
        if (_peerIdFilter != MultiplayerPeer.TargetPeerServer) {
            RpcId(_peerIdFilter, MethodName.KillAll);
        }
    }
    
    private void OnPeerDisconnected(long id)
    {
        if ((int)id == _peerIdFilter) {
            Kill();
        }
    }
}