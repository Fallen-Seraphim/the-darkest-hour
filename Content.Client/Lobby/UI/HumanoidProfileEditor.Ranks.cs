using System.Linq;
using System.Numerics;
using Content.Shared._RMC14.Marines.Roles.Ranks;
using Content.Shared.Roles;
using Robust.Client.GameObjects;
using Robust.Client.Graphics;
using Robust.Client.ResourceManagement;
using Robust.Client.UserInterface.Controls;
using Robust.Shared.Utility;

namespace Content.Client.Lobby.UI;

public sealed partial class HumanoidProfileEditor
{
    private readonly List<Action> _rankRows = new();

    private void RefreshRanks()
    {
        foreach (var refresh in _rankRows)
            refresh();
    }

    private BoxContainer? AddRankSelector(BoxContainer row, JobPrototype job)
    {
        var toggle = new Button
        {
            ToggleMode = true,
            SetWidth = 210,
            VerticalAlignment = VAlignment.Center,
            Margin = new Thickness(3, 3, 0, 0),
        };
        row.AddChild(toggle);
        if (job.Ranks is not { Count: > 0 } ranks)
        {
            toggle.Disabled = true;
            toggle.Text = Loc.GetString("dh-rank-select-none");
            return null;
        }

        var list = new BoxContainer
        {
            Orientation = LayoutOrientation.Vertical,
            HorizontalAlignment = HAlignment.Right,
            MinWidth = 340,
            Visible = false,
        };

        void Choose(string? rank)
        {
            if (Profile == null)
                return;

            var details = Profile.DHDetails.Clone();
            if (rank == null)
                details.PreferredRanks.Remove(job.ID);
            else
                details.PreferredRanks[job.ID] = rank;
            Profile = Profile.WithDHDetails(details);
            toggle.Pressed = false;
            list.Visible = false;
            UpdateDHDetails();
            RefreshRanks();
            SetDirty();
        }

        void Refresh()
        {
            if (_playerManager.LocalSession is not { } session || Profile == null)
                return;

            var times = _requirements.GetPlayTimes(session);
            var current = job.ResolveRank(_entManager, _prototypeManager, Profile, times);
            foreach (var child in toggle.Children.Where(child => child != toggle.Label).ToArray())
                toggle.RemoveChild(child);
            toggle.Text = null;
            if (current is { } id)
                FillRankButton(toggle, _prototypeManager.Index(id), true);
            else
                toggle.Text = Loc.GetString("dh-rank-select-locked");

            list.RemoveAllChildren();
            if (!list.Visible)
                return;

            var automatic = new Button
            {
                Text = Loc.GetString("dh-rank-select-auto"),
                ToggleMode = true,
                Pressed = !Profile.DHDetails.PreferredRanks.ContainsKey(job.ID),
            };
            automatic.OnPressed += _ => Choose(null);
            list.AddChild(automatic);
            foreach (var (key, requirements) in ranks.Reverse())
            {
                if (!_prototypeManager.TryIndex(key, out var rank))
                    continue;

                var button = new Button { ToggleMode = true, Pressed = current == key };
                FillRankButton(button, rank);
                var remaining = TimeSpan.Zero;
                if (requirements != null)
                {
                    foreach (var requirement in requirements)
                    {
                        if (requirement.Check(_entManager, _prototypeManager, Profile, times, out _))
                            continue;

                        button.Disabled = true;
                        if (requirement is RoleTimeRequirement role)
                        {
                            var delta = role.Time - times.GetValueOrDefault(role.Role.Id);
                            if (delta > remaining)
                                remaining = delta;
                        }
                    }
                }

                if (button.Disabled)
                {
                    var minutes = (int) Math.Ceiling(remaining.TotalMinutes);
                    button.ToolTip = minutes > 0
                        ? Loc.GetString("dh-rank-select-remaining", ("hours", minutes / 60), ("minutes", minutes % 60))
                        : Loc.GetString("dh-rank-select-locked");
                    button.Modulate = Color.FromHex("#969FAE");
                }
                else
                    button.OnPressed += _ => Choose(key.Id);
                list.AddChild(button);
            }
        }

        toggle.OnToggled += args =>
        {
            list.Visible = args.Pressed;
            Refresh();
        };
        _rankRows.Add(Refresh);
        return list;
    }

    private void FillRankButton(Button button, RankPrototype rank, bool showArrow = false)
    {
        var name = Loc.GetString(rank.Name);
        button.ToolTip = name;
        var line = new BoxContainer { MouseFilter = MouseFilterMode.Ignore, SeparationOverride = 6 };
        if (rank.Insignia is { } badge)
        {
            // The worn state is positioned on a humanoid. Prefer a standalone inventory icon.
            var icon = badge;
            var suffix = badge.RsiState.Replace("equipped-ranks_", "");
            if (IoCManager.Resolve<IResourceCache>().TryGetResource<RSIResource>(
                    SpriteSystem.TextureRoot / badge.RsiPath, out var resource))
            {
                foreach (var state in new[] { "big_" + suffix, suffix, "ranks_" + suffix })
                {
                    if (!resource.RSI.TryGetState(state, out _))
                        continue;
                    icon = new SpriteSpecifier.Rsi(badge.RsiPath, state);
                    break;
                }
            }

            line.AddChild(new TextureRect
            {
                Texture = _sprite.Frame0(icon),
                TextureScale = new Vector2(.875f),
                MouseFilter = MouseFilterMode.Ignore,
            });
        }
        line.AddChild(new Label
        {
            Text = name,
            ClipText = true,
            HorizontalExpand = true,
            MouseFilter = MouseFilterMode.Ignore,
        });
        if (showArrow)
            line.AddChild(new Label { Text = button.Pressed ? "▲" : "▼", MouseFilter = MouseFilterMode.Ignore });
        button.AddChild(line);
    }
}
