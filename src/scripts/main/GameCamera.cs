using Godot;

namespace Multiplayer2DGame.scripts.main;

public partial class GameCamera : Camera2D
{
	private const float NoiseGrowth = 666;
	private const float ShakeDecayRate = 10;

	private static GameCamera Instance { get; set; }
	
	[Export] private FastNoiseLite _noiseTexture;
	[Export] private float _shakeStrength = 12;

	private float _noiseOffsetX;
	private float _noiseOffsetY;
	private float _currentShakePercentage;
	
	public override void _EnterTree()
	{
		Instance = this;
	}
	
	public override void _Process(double delta)
	{
		if (_currentShakePercentage == 0) return;
		
		_noiseOffsetX += NoiseGrowth * (float)delta;
		_noiseOffsetY += NoiseGrowth * (float)delta;

		float offsetSampleX = _noiseTexture.GetNoise2D(_noiseOffsetX, 0);
		float offsetSampleY = _noiseTexture.GetNoise2D(0, _noiseOffsetY);

		Offset = new Vector2(offsetSampleX, offsetSampleY) * _shakeStrength * _currentShakePercentage * _currentShakePercentage;
		
		_currentShakePercentage = Mathf.Max(_currentShakePercentage - ShakeDecayRate * (float)delta, 0);
	}
	
	public override void _ExitTree()
	{
		Instance = null;
	}

	public static void Shake(float shakePercentage)
	{
		Instance._currentShakePercentage = shakePercentage;
	}
}