using System;
using System.Globalization;
using Godot;
using Multiplayer2DGame.scripts.managers;

namespace Multiplayer2DGame.scripts.ui;

public partial class GameUI : CanvasLayer
{
    [Export] private EnemyManager _enemyManager;
    [Export] private Label _roundLabel;
    [Export] private Label _timerLabel;

    public override void _Ready()
    {
        _enemyManager.RoundChanged += OnRoundBegin;
    }

    public override void _Process(double delta)
    {
        _timerLabel.Text = Math.Ceiling(_enemyManager.GetRoundTimerRemaining()).ToString(CultureInfo.CurrentCulture);
    }


    private void OnRoundBegin(int roundNumber)
    {
        _roundLabel.Text = $"回合 {roundNumber}";
    }
}