using Godot;
using Multiplayer2DGame.scripts.autoload;

namespace Multiplayer2DGame.scripts.ui;

public partial class PauseMenu : CanvasLayer
{
    [Signal] public delegate void QuitRequestedEventHandler(long peerId);
    
    [Export] private Label _pauseLabel;
    [Export] private Button _resumeButton;
    [Export] private Button _quitButton;
    
    private int _currentPausedPeer = -1;
    
    public override void _Ready()
    {
        _resumeButton.Pressed += OnResumeButtonPressed;
        _quitButton.Pressed += OnQuitButtonPressed;

        if (IsMultiplayerAuthority()) {
            Multiplayer.PeerDisconnected += OnPeerDisconnected;
        }

        Visible = _currentPausedPeer > -1;
    }

    public override void _Input(InputEvent @event)
    {
        if (@event.IsActionPressed("back")) {
            if (GetTree().Paused) {
                RpcId(MultiplayerPeer.TargetPeerServer, MethodName.RequestUnpause);
            } else {
                RpcId(MultiplayerPeer.TargetPeerServer, MethodName.RequestPause);
            }
            GetViewport().SetInputAsHandled();
        }
    }

    public void SyncToNewPeer(int peerId)
    {
        if (!IsMultiplayerAuthority()) return;
        
        if (_currentPausedPeer > -1)
        {
            RpcId(peerId, MethodName.Pause, _currentPausedPeer);
        }
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer, CallLocal = true, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void RequestPause()
    {
        if (_currentPausedPeer > -1) return;
        
        Rpc(MethodName.Pause, Multiplayer.GetRemoteSenderId());
    }

    [Rpc(CallLocal = true, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void Pause(int pausedPeer)
    {
        GetTree().Paused = true;
        Visible = true;
        _currentPausedPeer = pausedPeer;
        Cursor.Instance.SetMode(Cursor.CursorMode.Arrow); // 暂停 → 鼠标指针

        if (_currentPausedPeer == Multiplayer.GetUniqueId()) {
            _pauseLabel.Text = "-暂停中-";
            _resumeButton.Disabled = false;
        } else {
            _pauseLabel.Text = "-等待开始-";
            _resumeButton.Disabled = true;
        }
    }
    
    [Rpc(MultiplayerApi.RpcMode.AnyPeer, CallLocal = true, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void RequestUnpause()
    {
        if (_currentPausedPeer != Multiplayer.GetRemoteSenderId()) return;
        
        Rpc(MethodName.Unpause);
    }

    [Rpc(CallLocal = true, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void Unpause()
    {
        GetTree().Paused = false;
        Visible = false;
        _currentPausedPeer = -1;
        Cursor.Instance.SetMode(Cursor.CursorMode.Crosshair); // 恢复 → 准星
    }
    
    [Rpc(MultiplayerApi.RpcMode.AnyPeer, CallLocal = false, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void RequestQuit()
    {
        EmitSignal(nameof(QuitRequested), Multiplayer.GetRemoteSenderId());
    }
    
    private void OnResumeButtonPressed()
    {
        RpcId(MultiplayerPeer.TargetPeerServer, MethodName.RequestUnpause);
    }
    
    private void OnQuitButtonPressed()
    {
        if (Multiplayer.IsServer()) {
            EmitSignal(nameof(QuitRequested), Multiplayer.GetUniqueId());
        } else {
            RpcId(MultiplayerPeer.TargetPeerServer, MethodName.RequestQuit);
        }
    }

    private void OnPeerDisconnected(long peerId)
    {
        if (_currentPausedPeer == (int)peerId) {
            Rpc(MethodName.Unpause);
        }
    }
}