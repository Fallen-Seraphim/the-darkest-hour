using System.Linq;
using System.Numerics;
using Content.Shared._DarkestHour.Assault;
using Content.Shared._DarkestHour.Squads;
using Robust.Client.Graphics;
using Content.Client._DarkestHour.UI;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;

namespace Content.Client.Lobby.UI;

// DarkestHour: keep the existing job selectors and their playtime/loadout checks.
public sealed partial class HumanoidProfileEditor
{
    private void BuildServiceCards()
    {
        var cards = new BoxContainer { SeparationOverride = 6 };
        var other = new BoxContainer { SeparationOverride = 6 };
        var group = new ButtonGroup();
        foreach (var (key, mode) in _dhModes)
        {
            var index = mode.Host.GetPositionInParent();
            var faction = DHIsFactionMode(key);
            var button = new Button
            {
                HorizontalExpand = true,
                ToggleMode = true,
                Group = group,
                Pressed = index == Math.Clamp(_dhSelectedMode, 0, _dhModes.Count - 1),
                ToolTip = Loc.GetString(key),
            };
            button.OnPressed += _ => _dhModeTabs!.CurrentTab = index;
            if (!faction)
            {
                button.Text = Loc.GetString(key);
                other.AddChild(button);
                continue;
            }

            var column = new BoxContainer
            {
                Orientation = BoxContainer.LayoutOrientation.Vertical,
                HorizontalExpand = true,
                MouseFilter = MouseFilterMode.Ignore,
            };
            column.AddChild(new ServiceFlag(key));
            column.AddChild(new Label
            {
                Text = Loc.GetString(key),
                ClipText = true,
                Align = Label.AlignMode.Center,
                MouseFilter = MouseFilterMode.Ignore,
            });
            button.AddChild(column);
            cards.AddChild(button);
        }
        JobList.AddChild(cards);
        if (other.ChildCount > 0)
            JobList.AddChild(other);
    }

    private void AddSquadSelector(BoxContainer list, string key)
    {
        var faction = key switch
        {
            "dh-jobs-faction-empire" => DHAssaultFaction.Empire,
            "dh-jobs-faction-republic" => DHAssaultFaction.Republic,
            _ => DHAssaultFaction.Expedition,
        };
        var details = Profile?.DHDetails;
        var current = faction switch
        {
            DHAssaultFaction.Empire => details?.EmpireSquad,
            DHAssaultFaction.Republic => details?.RepublicSquad,
            _ => details?.ExpeditionSquad,
        };
        var description = new RichTextLabel { HorizontalExpand = true };
        description.SetMessage(Loc.GetString(key + "-brief"));
        list.AddChild(description);
        var row = new BoxContainer { SeparationOverride = 12 };
        row.AddChild(new Label { Text = Loc.GetString("dh-service-squad") });
        var selector = new OptionButton { HorizontalExpand = true };
        var squads = _prototypeManager.EnumeratePrototypes<DHSquadPrototype>()
            .Where(s => s.Faction == faction).OrderBy(s => s.ID).ToList();
        selector.AddItem(Loc.GetString("dh-service-auto"), 0);
        for (var i = 0; i < squads.Count; i++)
            selector.AddItem(Loc.GetString(squads[i].Name), i + 1);
        selector.SelectId(squads.FindIndex(s => s.ID == current) + 1);
        selector.OnItemSelected += args =>
        {
            if (Profile == null)
                return;
            selector.SelectId(args.Id);
            var id = args.Id == 0 ? null : squads[args.Id - 1].ID;
            var updated = Profile.DHDetails.Clone();
            switch (faction)
            {
                case DHAssaultFaction.Empire: updated.EmpireSquad = id; break;
                case DHAssaultFaction.Republic: updated.RepublicSquad = id; break;
                default: updated.ExpeditionSquad = id; break;
            }
            Profile = Profile.WithDHDetails(updated);
            UpdateDHDetails();
            SetDirty();
        };
        row.AddChild(selector);
        list.AddChild(row);
    }

    private sealed class ServiceFlag : Control
    {
        private readonly Texture _flag;

        public ServiceFlag(string key)
        {
            MinHeight = 88;
            MouseFilter = MouseFilterMode.Ignore;
            _flag = DHServiceFlags.Get(key switch
            {
                "dh-jobs-faction-empire" => DHAssaultFaction.Empire,
                "dh-jobs-faction-republic" => DHAssaultFaction.Republic,
                _ => DHAssaultFaction.Expedition,
            });
        }

        protected override void Draw(DrawingHandleScreen handle)
        {
            var center = PixelSize / 2f;
            var half = new Vector2(1.5f, 1f) * Math.Min(center.Y, center.X / 1.5f);
            handle.DrawTextureRect(_flag, new UIBox2(center - half, center + half));
        }
    }
}
