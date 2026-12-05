using System.Numerics;
using Content.Shared._DarkestHour.Rastar;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;
using Robust.Client.UserInterface.CustomControls;
using Robust.Shared.Utility;

namespace Content.Client._DarkestHour.Rastar;

public sealed class DHRastarEvolutionBoundUserInterface(EntityUid owner, Enum uiKey) : BoundUserInterface(owner, uiKey)
{
    private DHRastarEvolutionWindow? _window;

    protected override void Open()
    {
        base.Open();
        _window = this.CreateWindow<DHRastarEvolutionWindow>();
        _window.OnChoose += choice => SendMessage(new DHRastarEvolutionSelectMessage(choice));
    }

    protected override void UpdateState(BoundUserInterfaceState state)
    {
        base.UpdateState(state);
        if (state is DHRastarEvolutionState evolution)
            _window?.UpdateState(evolution);
    }
}

public sealed class DHRastarEvolutionWindow : DefaultWindow
{
    public event Action<DHRastarEvolutionChoice>? OnChoose;

    private readonly Label _status = new();
    private readonly BoxContainer _entries = new() { Orientation = BoxContainer.LayoutOrientation.Vertical, SeparationOverride = 5 };
    private readonly Dictionary<DHRastarEvolutionChoice, (Button Button, DHRastarEvolutionStage Stage, int Cost)> _buttons = new();
    private DHRastarEvolutionStage? _stage;
    private DHRastarForm? _form;

    public DHRastarEvolutionWindow()
    {
        Title = Loc.GetString("dh-rastar-evolution-title");
        MinSize = new Vector2(420, 480);
        var root = new BoxContainer
        {
            Orientation = BoxContainer.LayoutOrientation.Vertical,
            SeparationOverride = 6,
            Margin = new Thickness(8),
        };
        root.AddChild(_status);
        root.AddChild(new Label { Text = Loc.GetString("dh-rastar-evolution-requirement") });
        var scroll = new ScrollContainer { HScrollEnabled = false, VerticalExpand = true };
        scroll.AddChild(_entries);
        root.AddChild(scroll);
        Contents.AddChild(root);
    }

    public void UpdateState(DHRastarEvolutionState state)
    {
        _status.Text = state.HasMind
            ? Loc.GetString("dh-rastar-evolution-status", ("tier", (int) state.Stage), ("biomass", state.Biomass))
            : Loc.GetString("dh-rastar-evolution-no-mind", ("tier", (int) state.Stage));
        if (_stage == state.Stage && _form == state.Form)
        {
            RefreshButtons(state);
            return;
        }

        _stage = state.Stage;
        _form = state.Form;
        _entries.RemoveAllChildren();
        _buttons.Clear();
        AddHeading("dh-rastar-evolution-tier-one");
        AddChoice(DHRastarEvolutionStage.Stricken, DHRastarEvolutionChoice.Mature, "mature");
        AddHeading("dh-rastar-evolution-tier-two");
        AddChoice(DHRastarEvolutionStage.Mature, DHRastarEvolutionChoice.Ram, "ram");
        AddChoice(DHRastarEvolutionStage.Mature, DHRastarEvolutionChoice.Hunter, "hunter");
        AddChoice(DHRastarEvolutionStage.Mature, DHRastarEvolutionChoice.Sprayer, "sprayer");
        AddChoice(DHRastarEvolutionStage.Mature, DHRastarEvolutionChoice.Sporebearer, "sporebearer");
        AddHeading("dh-rastar-evolution-tier-three");
        AddChoice(DHRastarEvolutionStage.Specialized, DHRastarEvolutionChoice.Resilience, "resilience");
        var power = state.Form switch
        {
            DHRastarForm.Ram => "power-ram",
            DHRastarForm.Hunter => "power-hunter",
            DHRastarForm.Sprayer => "power-sprayer",
            DHRastarForm.Sporebearer => "power-sporebearer",
            _ => "power",
        };
        AddChoice(DHRastarEvolutionStage.Specialized, DHRastarEvolutionChoice.Power, power);
        RefreshButtons(state);
    }

    private void RefreshButtons(DHRastarEvolutionState state)
    {
        foreach (var (_, entry) in _buttons)
            entry.Button.Disabled = !state.HasMind || state.Stage != entry.Stage || state.Biomass < entry.Cost;
    }

    private void AddHeading(string text)
    {
        _entries.AddChild(new Label { Text = Loc.GetString(text) });
    }

    private void AddChoice(DHRastarEvolutionStage stage,
        DHRastarEvolutionChoice choice, string key)
    {
        DHRastarEvolution.TryGetCost(stage, choice, out var cost);
        var button = new Button
        {
            Text = Loc.GetString("dh-rastar-evolution-choice",
                ("name", Loc.GetString($"dh-rastar-evolution-{key}")), ("cost", cost)),
            ToolTip = Loc.GetString($"dh-rastar-evolution-{key}-desc"),
            HorizontalExpand = true,
        };
        button.OnPressed += _ => OnChoose?.Invoke(choice);
        _entries.AddChild(button);
        _buttons.Add(choice, (button, stage, cost));
        var description = new RichTextLabel();
        description.SetMessage(FormattedMessage.FromUnformatted(Loc.GetString($"dh-rastar-evolution-{key}-desc")));
        _entries.AddChild(description);
    }
}
