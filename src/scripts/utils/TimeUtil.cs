using System;
using System.Diagnostics;
using System.Globalization;

namespace Multiplayer2DGame.scripts.utils;

public class TimeUtil
{
    private Stopwatch _stopwatch;
    private float _elapsedSeconds;      // 保存最近一次计时结果
    private bool _hasResult;            // 是否有有效的计时结果

    private TimeUtil() { }

    private static readonly Lazy<TimeUtil> _instance =
        new Lazy<TimeUtil>(() => new TimeUtil());

    public static TimeUtil Instance => _instance.Value;

    // 开始计时（重复调用会重新开始）
    public void StartTimer()
    {
        _stopwatch = Stopwatch.StartNew();
        _hasResult = false;
    }

    // 结束计时，内部保存结果，并返回格式化字符串
    public void StopTimer()
    {
        if (_stopwatch == null) {
            Debug.Print("未开始计时");
            return;
        }
        
        _stopwatch.Stop();
        _elapsedSeconds = (float)_stopwatch.Elapsed.TotalSeconds;
        _stopwatch = null;
        _hasResult = true;
    }
    
    // 获取最近一次计时的原始秒数（字符串）
    public string GetElapsedString() => _hasResult ? FormatTime(_elapsedSeconds) : "无数据";

    // 获取最近一次计时的原始秒数（浮点数）
    public float GetElapsedSeconds() => _hasResult ? _elapsedSeconds : -1f;
    
    // 格式化时间
    private string FormatTime(float seconds)
    {
        return seconds.ToString("F3", CultureInfo.InvariantCulture) + " 秒";
    }
}
