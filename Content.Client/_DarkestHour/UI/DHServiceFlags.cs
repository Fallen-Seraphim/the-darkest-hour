using Content.Shared._DarkestHour.Assault;
using Robust.Client.Graphics;
using Robust.Client.ResourceManagement;

namespace Content.Client._DarkestHour.UI;

public static class DHServiceFlags
{
    public static Texture Get(DHAssaultFaction side)
    {
        var nation = side switch
        {
            DHAssaultFaction.Empire => "empire",
            DHAssaultFaction.Republic => "republic",
            DHAssaultFaction.Expedition => "onc",
            _ => throw new ArgumentOutOfRangeException(nameof(side)),
        };
        return IoCManager.Resolve<IResourceCache>().GetResource<TextureResource>(
            $"/Textures/_DarkestHour/Interface/Service/{nation}.png").Texture;
    }
}
