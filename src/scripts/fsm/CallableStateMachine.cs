using System;
using System.Collections.Generic;
using Godot;

namespace Multiplayer2DGame.scripts.fsm;

public class CallableStateMachine<TState> where TState : Enum
{
    private class StateData
    {
        public Callable Normal { get; init; }
        public Callable Enter { get; init; }
        public Callable Leave { get; init; }
    }

    private readonly Dictionary<TState, StateData> _stateDictionary = new Dictionary<TState, StateData>();
    private readonly Stack<TState> _stateStack = new Stack<TState>();
    private TState _currentState;
    private bool _hasCurrentState;

    public void AddStates(TState state, Callable normalStateCallable, Callable enterStateCallable, Callable leaveStateCallable)
    {
        _stateDictionary[state] = new StateData
        {
            Normal = normalStateCallable,
            Enter = enterStateCallable,
            Leave = leaveStateCallable
        };
    }

    public void SetInitialState(TState state)
    {
        if (_stateDictionary.ContainsKey(state))
        {
            SetState(state);
        }
        else
        {
            GD.PushWarning($"未知状态：{state}");
        }
    }

    public void Update()
    {
        if (_hasCurrentState && _stateDictionary.TryGetValue(_currentState, out var data))
        {
            data.Normal.Call();
        }
    }

    // 普通切换：离开当前状态，进入新状态
    public void ChangeState(TState state)
    {
        if (_stateDictionary.ContainsKey(state))
        {
            TState captureState = state;
            Callable.From(() => SetState(captureState)).CallDeferred();
        }
        else
        {
            GD.PushWarning($"未知状态：{state}");
        }
    }

    // 推入状态：暂停当前状态，压入栈中，进入新状态
    public void PushState(TState state)
    {
        if (_stateDictionary.ContainsKey(state))
        {
            TState captureState = state;
            Callable.From(() => PushStateDeferred(captureState)).CallDeferred();
        }
        else
        {
            GD.PushWarning($"未知状态：{state}");
        }
    }

    // 弹出状态：恢复到栈中保存的上一个状态
    public void PopState()
    {
        if (_stateStack.Count > 0)
        {
            Callable.From(() => PopStateDeferred()).CallDeferred();
        }
        else
        {
            GD.PushWarning("状态栈为空，无法弹出");
        }
    }

    private void SetState(TState state)
    {
        if (_hasCurrentState && _stateDictionary.TryGetValue(_currentState, out var currentData))
        {
            if (currentData.Leave.Method != null)
                currentData.Leave.Call();
        }

        _currentState = state;
        _hasCurrentState = true;

        if (_stateDictionary.TryGetValue(state, out var newData))
        {
            if (newData.Enter.Method != null)
                newData.Enter.Call();
        }
    }

    private void PushStateDeferred(TState state)
    {
        // 暂停当前状态（调用 Leave 但保留在栈中）
        if (_hasCurrentState && _stateDictionary.TryGetValue(_currentState, out var currentData))
        {
            if (currentData.Leave.Method != null)
                currentData.Leave.Call();
        }

        // 当前状态压入栈
        _stateStack.Push(_currentState);

        // 进入新状态
        _currentState = state;
        _hasCurrentState = true;

        if (_stateDictionary.TryGetValue(state, out var newData))
        {
            if (newData.Enter.Method != null)
                newData.Enter.Call();
        }
    }

    private void PopStateDeferred()
    {
        // 离开当前状态
        if (_hasCurrentState && _stateDictionary.TryGetValue(_currentState, out var currentData))
        {
            if (currentData.Leave.Method != null)
                currentData.Leave.Call();
        }

        // 从栈中恢复上一个状态
        _currentState = _stateStack.Pop();
        _hasCurrentState = true;

        // 重新进入恢复的状态
        if (_stateDictionary.TryGetValue(_currentState, out var restoredData))
        {
            if (restoredData.Enter.Method != null)
                restoredData.Enter.Call();
        }
    }
}