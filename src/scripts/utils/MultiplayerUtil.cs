using Godot;
using Godot.Collections;

namespace Multiplayer2DGame.scripts.utils;

public static class MultiplayerUtil
{
    public static int GetPeerCount(SceneTree tree)
    {
        return tree.Root.Multiplayer.GetPeers().Length + 1;
    }

    public static Array<int> GetAllPeers(SceneTree tree)
    {
        return new Array<int>(tree.Root.Multiplayer.GetPeers())
        {
            (int)MultiplayerPeer.TargetPeerServer
        };
    }
}
