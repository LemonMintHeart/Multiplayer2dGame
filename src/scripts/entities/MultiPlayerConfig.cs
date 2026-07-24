using System.Diagnostics;
using Godot;

namespace Multiplayer2DGame.scripts.entities;

public partial class MultiPlayerConfig : Node
{
    public static string PlayerName { get; set; } = string.Empty;
    public static string IPAddress { get; set; } = "127.0.0.1";
    public static int Port { get; set; } = 3000;
}