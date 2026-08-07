using Godot;

namespace Multiplayer2DGame.resources.upgrade;

[GlobalClass]
public partial class UpgradeResource : Resource
{
    [Export] private string _id;
    [Export] private string _displayName;
    [Export(PropertyHint.MultilineText)] private string _description;

    public string ID => _id;
    public string DisplayName => _displayName;
    public string Description => _description;
}