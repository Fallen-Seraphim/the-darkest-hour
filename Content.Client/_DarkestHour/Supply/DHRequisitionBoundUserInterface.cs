using Content.Shared._DarkestHour.Supply;
using Robust.Client.UserInterface;

namespace Content.Client._DarkestHour.Supply;

public sealed class DHRequisitionBoundUserInterface : BoundUserInterface
{
    private DHRequisitionWindow? _window;

    public DHRequisitionBoundUserInterface(EntityUid owner, Enum uiKey) : base(owner, uiKey)
    {
    }

    protected override void Open()
    {
        base.Open();

        _window = this.CreateWindow<DHRequisitionWindow>();
        _window.OnPrint += (lines, reason, deliverTo) => SendMessage(new DHRequisitionPrintMessage(lines, reason, deliverTo));
    }

    protected override void UpdateState(BoundUserInterfaceState state)
    {
        base.UpdateState(state);

        if (state is DHRequisitionTerminalState terminal)
            _window?.UpdateState(terminal);
    }
}
