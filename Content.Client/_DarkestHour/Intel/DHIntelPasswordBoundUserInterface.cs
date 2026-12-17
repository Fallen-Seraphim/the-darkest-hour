using System.Numerics;
using Content.Client._DarkestHour.UI;
using Content.Shared._DarkestHour.Intel;
using JetBrains.Annotations;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;
using Robust.Client.UserInterface.CustomControls;

namespace Content.Client._DarkestHour.Intel;

[UsedImplicitly]
public sealed class DHIntelPasswordBoundUserInterface : BoundUserInterface
{
    private DHIntelPasswordWindow? _window;

    public DHIntelPasswordBoundUserInterface(EntityUid owner, Enum uiKey) : base(owner, uiKey)
    {
    }

    protected override void Open()
    {
        base.Open();
        _window = this.CreateWindow<DHIntelPasswordWindow>();
        _window.OnSubmit += code => SendMessage(new DHIntelPasswordMessage(code));
    }

    protected override void UpdateState(BoundUserInterfaceState state)
    {
        base.UpdateState(state);
        if (state is DHIntelPasswordState password)
            _window?.UpdatePrompt(password.Prompt);
    }
}

public sealed class DHIntelPasswordWindow : DefaultWindow
{
    public event Action<string>? OnSubmit;

    private readonly Label _prompt = new();
    private readonly LineEdit _code = new() { HorizontalExpand = true };
    private readonly Button _enter = new();

    public DHIntelPasswordWindow()
    {
        DHFonts.RegisterTerminal(this);
        Title = Loc.GetString("dh-intel-password-ui-title");
        MinSize = new Vector2(320, 120);

        var root = new BoxContainer
        {
            Orientation = BoxContainer.LayoutOrientation.Vertical,
            SeparationOverride = 6,
            Margin = new Thickness(8),
        };
        root.AddChild(_prompt);
        _code.PlaceHolder = Loc.GetString("dh-intel-password-ui-placeholder");
        _code.OnTextEntered += _ => Submit();
        _enter.Text = Loc.GetString("dh-intel-password-ui-enter");
        _enter.OnPressed += _ => Submit();
        var row = new BoxContainer { Orientation = BoxContainer.LayoutOrientation.Horizontal, SeparationOverride = 4 };
        row.AddChild(_code);
        row.AddChild(_enter);
        root.AddChild(row);
        Contents.AddChild(root);
    }

    private void Submit()
    {
        OnSubmit?.Invoke(_code.Text);
        _code.Clear();
    }

    public void UpdatePrompt(string prompt)
    {
        _prompt.Text = prompt;
    }
}
