using Robust.Shared.Utility;
using Content.Client.Audio;
using Content.Shared.CCVar;
using Robust.Client.ResourceManagement;
using Robust.Client.UserInterface.Controls;
using Robust.Client.UserInterface.CustomControls;

namespace Content.Client.Lobby;

public sealed partial class LobbyState
{
    private DefaultWindow? _playerWindow;
    private Action? _updatePlayer;

    private static string TrackTitle(string path)
    {
        var file = new ResPath(path).FilenameWithoutExtension;
        if (!path.StartsWith("/Audio/_DarkestHour/Siege/", StringComparison.Ordinal))
            return file == "shadowinthesilvernebula" ? "Shadow in the Silver Nebula" : file.Replace('_', ' ');

        return file switch
        {
            "01" => "Welcome to the Darkest Hour",
            "02" => "Sector Valden",
            "03" => "Imperial Spear",
            "04" => "Pride of the Colonies",
            "05" => "Republican Dream",
            _ => file
        };
    }

    private void OpenPlayer()
    {
        if (_playerWindow != null)
        {
            _playerWindow.Close();
            return;
        }

        var audio = _contentAudioSystem;
        var window = new DefaultWindow {Title = Loc.GetString("dh-music-title")};
        _playerWindow = window;
        var column = new BoxContainer {Orientation = BoxContainer.LayoutOrientation.Vertical, MinWidth = 430, SeparationOverride = 8};
        window.Contents.AddChild(column);
        var header = new BoxContainer {SeparationOverride = 10};
        column.AddChild(header);
        var cover = new TextureRect {Texture = _resourceCache.GetResource<TextureResource>("/Textures/Logo/siege.png").Texture,
            TextureScale = new System.Numerics.Vector2(.075f)};
        header.AddChild(cover);
        var info = new BoxContainer {Orientation = BoxContainer.LayoutOrientation.Vertical, HorizontalExpand = true};
        header.AddChild(info);
        var albums = new OptionButton();
        albums.AddItem("TDH Soundtrack Vol. 1: Siege");
        albums.AddItem("Colonial Marines Lobby");
        albums.AddItem(Loc.GetString("dh-music-all"));
        albums.AddItem(Loc.GetString("dh-music-stars"));
        var available = audio.Siege.Length > 0;
        albums.SetItemDisabled(0, !available);
        var selected = Math.Clamp(_cfg.GetCVar(CCVars.LobbyAlbum), 0, 3);
        albums.SelectId(!available && selected == 0 ? 1 : selected);
        albums.OnItemSelected += e => { albums.SelectId(e.Id); audio.SelectAlbum(e.Id); };
        info.AddChild(albums);
        var name = new Label {ClipText = true, FontColorOverride = Color.FromHex("#FFBB60")};
        info.AddChild(name);
        var time = new Label();
        info.AddChild(time);
        var tracks = new OptionButton();
        column.AddChild(tracks);
        tracks.OnItemSelected += e => audio.PlayTrack(e.Id);
        IReadOnlyList<string>? displayed = null;
        string? playing = null;
        var seek = new Slider();
        column.AddChild(seek);
        var dragging = false;
        seek.OnGrabbed += _ => dragging = true;
        seek.OnReleased += s => { dragging = false; audio.Seek(s.Value); };
        var buttons = new BoxContainer();
        column.AddChild(buttons);
        Button Add(string text, Action action)
        {
            var button = new Button {Text = text, HorizontalExpand = true};
            button.OnPressed += _ => action();
            buttons.AddChild(button);
            return button;
        }
        var previous = Add("|◀", () => audio.Skip(-1));
        var pause = Add("Ⅱ", audio.PauseSong);
        var next = Add("▶|", () => audio.Skip(1));
        var shuffle = Add(Loc.GetString("dh-music-mix"), audio.ShuffleAlbum);
        var repeat = Add(Loc.GetString("dh-music-loop"), () => audio.Repeat = !audio.Repeat);
        repeat.ToggleMode = true;
        repeat.Pressed = audio.Repeat;
        var star = Add("☆", () =>
        {
            audio.ToggleFavorite();
            displayed = null;
        });
        previous.ToolTip = Loc.GetString("dh-music-previous");
        next.ToolTip = Loc.GetString("dh-music-next");
        star.ToolTip = Loc.GetString("dh-music-stars");
        var volume = new BoxContainer {SeparationOverride = 8};
        column.AddChild(volume);
        var enabled = new CheckBox {Text = Loc.GetString("dh-music-volume"), Pressed = _cfg.GetCVar(CCVars.LobbyMusicEnabled)};
        enabled.OnToggled += e => _cfg.SetCVar(CCVars.LobbyMusicEnabled, e.Pressed);
        volume.AddChild(enabled);
        var slider = new Slider {MaxValue = ContentAudioSystem.LobbyMultiplier, Value = _cfg.GetCVar(CCVars.LobbyMusicVolume), HorizontalExpand = true};
        slider.OnValueChanged += s => _cfg.SetCVar(CCVars.LobbyMusicVolume, s.Value);
        volume.AddChild(slider);

        _updatePlayer = () =>
        {
            var queue = audio.Playlist;
            if (displayed != queue || playing != audio.CurrentSong)
            {
                displayed = queue;
                playing = audio.CurrentSong;
                tracks.Clear();
                name.Text = Loc.GetString(queue.Count == 0 ? "dh-music-empty" : "dh-music-off");
                for (var i = 0; i < queue.Count; i++)
                {
                    var path = queue[i];
                    var title = TrackTitle(path);
                    tracks.AddItem($"{i + 1:00}   {title}", i);
                    if (path != playing)
                        continue;
                    tracks.SelectId(i);
                    name.Text = title;
                }
                cover.Visible = (playing ?? (queue.Count > 0 ? queue[0] : ""))
                    .StartsWith("/Audio/_DarkestHour/Siege/", StringComparison.Ordinal);
                tracks.Disabled = playing == null;
                previous.Disabled = next.Disabled = shuffle.Disabled = playing == null || queue.Count < 2;
                star.Disabled = pause.Disabled = repeat.Disabled = playing == null;
                star.Text = audio.Favorite ? "★" : "☆";
            }
            pause.Text = audio.SongPaused ? "▶" : "Ⅱ";
            if (!dragging)
            {
                seek.MaxValue = Math.Max(1, (float)audio.Duration.TotalSeconds);
                seek.Value = (float)audio.Position.TotalSeconds;
            }
            time.Text = $"{TimeSpan.FromSeconds(seek.Value):mm\\:ss}   /   {audio.Duration:mm\\:ss}";
        };
        _updatePlayer();
        window.OnClose += () => { _updatePlayer = null; _playerWindow = null; };
        window.OpenCentered();
    }
}
