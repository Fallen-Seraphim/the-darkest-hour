using System.Linq;
using Content.Client.Lobby;
using Content.Shared.CCVar;
using Robust.Shared.Audio;
using Robust.Shared.Audio.Components;
using Robust.Shared.Utility;

namespace Content.Client.Audio;

public sealed partial class ContentAudioSystem
{
    private string[] _serverSongs = [];
    public IReadOnlyList<string> Playlist => _lobbyPlaylist ?? Array.Empty<string>();
    public string? CurrentSong => _lobbySoundtrackInfo?.Filename;
    public bool Repeat { get; set; }
    public bool SongPaused { get; private set; }
    public TimeSpan Duration { get; private set; }
    private TimeSpan _pausedAt;
    public TimeSpan Position => SongPaused ? _pausedAt : _lobbySoundtrackInfo is { } song
        ? Duration + _timing.CurTime - song.NextTrackOn : TimeSpan.Zero;

    private string[] Favorites => _configManager.GetCVar(CCVars.LobbyFavorites).Split('|', StringSplitOptions.RemoveEmptyEntries);
    public bool Favorite => CurrentSong is { } song && Favorites.Contains(song);
    public string[] Siege => Enumerable.Range(1,5).Select(i => $"/Audio/_DarkestHour/Siege/0{i}.ogg")
        .Where(path => _resourceCache.ContentFileExists(new ResPath(path))).ToArray();

    public void ToggleFavorite()
    {
        if (CurrentSong is not { } song)
            return;
        var favorites = Favorites.ToHashSet();
        if (!favorites.Add(song))
            favorites.Remove(song);
        _configManager.SetCVar(CCVars.LobbyFavorites, string.Join("|", favorites));
        if (_configManager.GetCVar(CCVars.LobbyAlbum) == 3)
            SelectAlbum(3);
    }

    public void SelectAlbum(int album)
    {
        if (album is < 0 or > 3)
            album = 0;
        var siege = Siege;
        if (album == 0 && siege.Length == 0)
            album = 1;
        else
            _configManager.SetCVar(CCVars.LobbyAlbum, album);
        var all = siege.Concat(_serverSongs).Distinct().ToArray();
        _lobbyPlaylist = album switch
        {
            0 => siege,
            2 => all,
            3 => all.Intersect(Favorites).ToArray(),
            _ => _serverSongs.ToArray()
        };
        EndLobbyMusic();
        if (_state.CurrentState is LobbyState)
            StartLobbyMusic();
    }

    public void ShuffleAlbum()
    {
        if (_lobbyPlaylist is {Length: > 1} songs)
        {
            _lobbyPlaylist = songs.ToArray();
            Random.Shared.Shuffle(_lobbyPlaylist);
            Skip(1);
        }
    }

    public void Skip(int step)
    {
        if (_lobbyPlaylist is not {Length: > 0} songs || CurrentSong is not { } song)
            return;
        var index = (Array.IndexOf(songs, song) + step + songs.Length) % songs.Length;
        PlayTrack(index);
    }

    public void PlayTrack(int index)
    {
        if (_state.CurrentState is not LobbyState || !_configManager.GetCVar(CCVars.LobbyMusicEnabled)
            || _lobbyPlaylist is not { } songs || index < 0 || index >= songs.Length)
            return;

        EndLobbyMusic();
        PlaySoundtrack(songs[index]);
    }

    public void PauseSong()
    {
        if (_lobbySoundtrackInfo is not { } song)
            return;
        _pausedAt = Position;
        SongPaused = !SongPaused;
        _audio.SetState(song.MusicStreamEntityUid, SongPaused ? AudioState.Paused : AudioState.Playing);
        if (!SongPaused)
            _lobbySoundtrackInfo = song with { NextTrackOn = _timing.CurTime + Duration - _pausedAt };
    }

    public void Seek(float seconds)
    {
        if (_lobbySoundtrackInfo is not { } song || !TryComp<AudioComponent>(song.MusicStreamEntityUid, out var audio))
            return;
        seconds = Math.Clamp(seconds, 0f, Math.Max(0f, (float)Duration.TotalSeconds - .1f));
        _audio.SetPlaybackPosition((song.MusicStreamEntityUid, audio), seconds);
        _pausedAt = TimeSpan.FromSeconds(seconds);
        _lobbySoundtrackInfo = song with { NextTrackOn = _timing.CurTime + Duration - _pausedAt };
    }
}
