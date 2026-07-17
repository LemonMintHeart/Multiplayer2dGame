using System;
using System.Collections.Generic;
using Godot;

namespace Multiplayer2DGame.scripts.fsm;

public class CallableStateMachine<TState> where TState : Enum
{
    private class StateData
    {
        public Callable Process { get; init; }
        public Callable Enter { get; init; }
        public Callable Exit { get; init; }
    }

    private readonly Dictionary<TState, StateData> _stateDictionary = new Dictionary<TState, StateData>();
    private readonly Dictionary<(TState from, TState to), Callable> _transitions = new Dictionary<(TState, TState), Callable>();
    private readonly Stack<TState> _stateStack = new Stack<TState>();
    private TState _currentState;
    private bool _hasCurrentState;

    // 添加状态
    public void AddStates(TState state, Callable processStateCallable, Callable enterStateCallable, Callable exitStateCallable)
    {
        _stateDictionary[state] = new StateData
        {
            Process = processStateCallable,
            Enter = enterStateCallable,
            Exit = exitStateCallable
        };
    }

    // 添加转换条件：从 from 状态切换到 to 状态时，需要满足 condition
    public void AddTransition(TState from, TState to, Callable condition)
    {
        _transitions[(from, to)] = condition;
    }

    // 设置初始状态
    public void SetInitialState(TState state)
    {
        if (_stateDictionary.ContainsKey(state))
        {
            SetState(state);
        } else
        {
            GD.PushWarning($"未知状态：{state}");
        }
    }
    
    // 获取当前状态
    public TState GetCurrentState() => _currentState;

    // 每帧更新：调用当前状态的Process方法
    public void Update()
    {
        if (_hasCurrentState && _stateDictionary.TryGetValue(_currentState, out var data))
        {
            data.Process.Call();
        }
    }

    // 普通切换：离开当前状态，进入新状态
    public void ChangeState(TState state)
    {
        if (!_stateDictionary.ContainsKey(state))
        {
            GD.PushWarning($"未知状态：{state}");
            return;
        }

        // 检查转换条件
        if (_hasCurrentState)
        {
            var key = (_currentState, state);
            if (_transitions.TryGetValue(key, out var condition))
            {
                bool allowed = condition.Call().AsBool();
                if (!allowed)
                {
                    // GD.PushWarning($"状态转换被拒绝：{_currentState} → {state}");
                    return;
                }
            }
            // 没有定义转换规则，默认允许
        }

        TState captureState = state;
        Callable.From(() => SetState(captureState)).CallDeferred();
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
            Callable.From(PopStateDeferred).CallDeferred();
        }
        else
        {
            GD.PushWarning("状态栈为空，无法弹出");
        }
    }

    private void SetState(TState state)
    {
        // 退出旧状态
        if (_hasCurrentState && _stateDictionary.TryGetValue(_currentState, out var currentData))
        {
            if (currentData.Exit.Method != null)
                currentData.Exit.Call();
        }

        // 更新状态
        _currentState = state;
        _hasCurrentState = true;

        // 进入新状态
        if (_stateDictionary.TryGetValue(state, out var newData))
        {
            if (newData.Enter.Method != null)
                newData.Enter.Call();
        }
    }

    private void PushStateDeferred(TState state)
    {
        // 暂停当前状态（调用 Exit 但保留在栈中）
        if (_hasCurrentState && _stateDictionary.TryGetValue(_currentState, out var currentData))
        {
            if (currentData.Exit.Method != null)
                currentData.Exit.Call();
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
            if (currentData.Exit.Method != null)
                currentData.Exit.Call();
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