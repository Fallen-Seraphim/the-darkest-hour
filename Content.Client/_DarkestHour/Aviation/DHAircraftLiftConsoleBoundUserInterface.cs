using Content.Shared._DarkestHour.Aviation;
using Robust.Client.UserInterface;

namespace Content.Client._DarkestHour.Aviation;

/// <summary>Компьютер лифта авиации: выбор машины из ангара (решение автора 2026-12-03).</summary>
public sealed partial class DHAircraftLiftConsoleBoundUserInterface : BoundUserInterface
{
    private DHAircraftLiftConsoleWindow? _window;

    public DHAircraftLiftConsoleBoundUserInterface(EntityUid owner, Enum uiKey) : base(owner, uiKey)
    {
    }

    protected override void Open()
    {
        base.Open();

        _window = this.CreateWindow<DHAircraftLiftConsoleWindow>();
        _window.Title = EntMan.GetComponent<MetaDataComponent>(Owner).EntityName;
        _window.OnRaise += aircraft => SendMessage(new DHAircraftLiftRaiseMessage(aircraft));
        _window.OnLower += () => SendMessage(new DHAircraftLiftLowerMessage());

        if (State is DHAircraftLiftConsoleState state)
            _window.UpdateState(state);
    }

    protected override void UpdateState(BoundUserInterfaceState state)
    {
        base.UpdateState(state);

        if (state is DHAircraftLiftConsoleState cast)
            _window?.UpdateState(cast);
    }
}
