using System;
using System.Globalization;
using Godot;
using Multiplayer2DGame.scripts.entities;
using Multiplayer2DGame.scripts.managers;

namespace Multiplayer2DGame.scripts.ui;

public partial class GameUI : CanvasLayer
{
    [Export] private EnemyManager _enemyManager;
    [Export] private LobbyManager _lobbyManager;
    // 回合信息UI
    [Export] private Label _roundLabel;
    [Export] private Label _timerLabel;
    // 准备信息UI
    [Export] private VBoxContainer _readyVBoxContainer;
    [Export] private Label _readyLabel;
    [Export] private Label _notReadyLabel;
    [Export] private Label _tipLabel;
    [Export] private Label _readyCountLabel;
    // 玩家信息UI
    [Export] private VBoxContainer _roundVBoxContainer;
    [Export] private Label _playerNameLabel;
    [Export] private ProgressBar _healthProgressBar;

    public override void _Ready()
    {
        _enemyManager.RoundChanged += OnRoundBegin;
        _lobbyManager.SelfPeerReady += OnSelfPeerReady;
        _lobbyManager.LobbyClosed += OnLobbyClosed;
        _lobbyManager.PeerReadyStatesChanged += OnPeerReadyStatesChanged;

        bool isSinglePlayer = Multiplayer.MultiplayerPeer is OfflineMultiplayerPeer;
        
        InitView(isSinglePlayer);
    }
    
    public override void _Process(double delta)
    {
        _timerLabel.Text = Math.Ceiling(_enemyManager.GetRoundTimerRemaining()).ToString(CultureInfo.CurrentCulture);
    }

    private void InitView(bool isSinglePlayer)
    {
        if (isSinglePlayer) {
            _readyVBoxContainer.Visible = false;
            _roundVBoxContainer.Visible = true;
        } else {
            _readyVBoxContainer.Visible = true;
            _roundVBoxContainer.Visible = false;
            _notReadyLabel.Visible = true;
            _readyLabel.Visible = false;
        }
    }

    public void ConnectPlayer(Player player)
    {
        Callable.From(() =>
        {
            player.HealthComponent.HealthChanged += OnHealthChanged;
            
            if (Multiplayer.MultiplayerPeer is OfflineMultiplayerPeer) {
                _playerNameLabel.Text = "玩家";
            } else {
                _playerNameLabel.Text = player.DisplayName;
            }
            
            OnHealthChanged(player.HealthComponent.CurrentHealth, player.HealthComponent.MaxHealth);
        }).CallDeferred();
    }
    
    private void OnSelfPeerReady(int peerId)
    {
        _readyLabel.Visible = true;
        _notReadyLabel.Visible = false;
        _tipLabel.Visible = false;
    }
    
    private void OnPeerReadyStatesChanged(int readyPeers, int totalPeers)
    {
        _readyCountLabel.Text = $"{readyPeers}/{totalPeers} 已准备";
    }
    
    private void OnLobbyClosed()
    {
        _readyVBoxContainer.Visible = false;
        _roundVBoxContainer.Visible = true;
    }

    private void OnRoundBegin(int roundNumber)
    {
        _roundLabel.Text = $"回合 {roundNumber}";
    }
    
    private void OnHealthChanged(int currentHealth, int maxHealth)
    {
        if (maxHealth != 0) {
            _healthProgressBar.Value = (float)currentHealth / maxHealth;
            
        } else {
            _healthProgressBar.Value = 0;
            GD.PushError("最大生命值为0！");
        }
    }
}