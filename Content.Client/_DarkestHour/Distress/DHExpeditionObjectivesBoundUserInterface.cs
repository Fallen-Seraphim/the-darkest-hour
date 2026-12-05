using System.Numerics;
using Content.Shared._DarkestHour.Distress;
using JetBrains.Annotations;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;
using Robust.Client.UserInterface.CustomControls;

namespace Content.Client._DarkestHour.Distress;

[UsedImplicitly]
public sealed class DHExpeditionObjectivesBoundUserInterface(EntityUid owner, Enum uiKey) : BoundUserInterface(owner, uiKey)
{
    private DHExpeditionObjectivesWindow? _window;

    protected override void Open()
    {
        base.Open();
        _window = this.CreateWindow<DHExpeditionObjectivesWindow>();
    }

    protected override void UpdateState(BoundUserInterfaceState state)
    {
        base.UpdateState(state);
        if (state is DHExpeditionObjectivesState objectives)
            _window?.UpdateState(objectives);
    }
}

public sealed class DHExpeditionObjectivesWindow : DefaultWindow
{
    private readonly Label _points = new();
    private readonly Label _recon = new();
    private readonly Label _node = new();
    private readonly Label _landing = new();
    private readonly Label _core = new();

    public DHExpeditionObjectivesWindow()
    {
        Title = Loc.GetString("dh-expedition-objectives-title");
        MinSize = new Vector2(500, 300);
        var root = new BoxContainer
        {
            Orientation = BoxContainer.LayoutOrientation.Vertical,
            SeparationOverride = 12,
            Margin = new Thickness(12),
        };
        root.AddChild(_points);
        root.AddChild(_recon);
        root.AddChild(_node);
        root.AddChild(_landing);
        root.AddChild(_core);
        Contents.AddChild(root);
    }

    public void UpdateState(DHExpeditionObjectivesState state)
    {
        _points.Text = state.Points is { } points
            ? Loc.GetString("dh-expedition-objectives-balance", ("points", points))
            : Loc.GetString("dh-expedition-points-unavailable");
        _recon.Text = Objective("dh-expedition-objective-recon", state.Recon, state.ReconReward,
            Loc.GetString("dh-expedition-objective-pending"));
        _node.Text = Objective("dh-expedition-objective-node", state.Node, state.NodeReward,
            Loc.GetString(state.NodeKnown ? "dh-expedition-objective-node-known" : "dh-expedition-objective-search"));
        var landingStatus = state.Holding
            ? Loc.GetString("dh-expedition-objective-holding", ("seconds", state.HoldSeconds))
            : Loc.GetString("dh-expedition-objective-pending");
        _landing.Text = Objective("dh-expedition-objective-landing", state.Landing, state.LandingReward, landingStatus);
        _core.Text = Objective("dh-expedition-objective-core", state.Core, state.CoreReward,
            Loc.GetString(state.CoreKnown ? "dh-expedition-objective-core-known" : "dh-expedition-objective-search"));
    }

    private static string Objective(string name, bool completed, int reward, string status)
    {
        return Loc.GetString("dh-expedition-objective-row", ("name", Loc.GetString(name)),
            ("status", completed ? Loc.GetString("dh-expedition-objective-complete") : status), ("reward", reward));
    }
}
