using NAudio.CoreAudioApi;
using Windows.Media.Control;
using Session = Windows.Media.Control.GlobalSystemMediaTransportControlsSession;
using Manager = Windows.Media.Control.GlobalSystemMediaTransportControlsSessionManager;
using Status = Windows.Media.Control.GlobalSystemMediaTransportControlsSessionPlaybackStatus;

sealed class Sound : IDisposable
{
    MMDevice? device;
    public float Level = -1;
    public bool Muted;
    public void Refresh()
    {
        try
        {
            using var enumerator = new MMDeviceEnumerator();
            var next = enumerator.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia);
            device?.Dispose();
            device = next;
            var v = device.AudioEndpointVolume;
            Level = v.MasterVolumeLevelScalar;
            Muted = v.Mute;
        }
        catch { Level = -1; }
    }
    public void Set(float level)
    {
        try
        {
            if (device == null || Level < 0)
                return;
            var v = device.AudioEndpointVolume;
            v.MasterVolumeLevelScalar = Math.Clamp(level, 0, 1);
            Level = v.MasterVolumeLevelScalar;
        }
        catch { Refresh(); }
    }
    public void Toggle()
    {
        try
        {
            if (device != null && Level >= 0)
            {
                var v = device.AudioEndpointVolume;
                v.Mute = !v.Mute;
                Muted = v.Mute;
            }
        }
        catch { Refresh(); }
    }
    public void Dispose() => device?.Dispose();
}
record Track(Session? Source, string Id, bool Playing, bool Seek, double Start, double End, double Position, double Rate, long Stamp)
{
    public bool Auto { get; init; } = true;
    public double Now => Math.Clamp(Position + (Playing ? (Environment.TickCount64 - Stamp) * Rate / 1000 : 0), Start, End);
    public static Track Empty = new(null, "", false, false, 0, 0, 0, 0, 0);
}
sealed class Player
{
    public volatile Track Current = Track.Empty;
    public readonly object Gate = new();
    public Bitmap? Art;
    public string Title = "";
    public volatile bool Available;
    public long Rejected;
    public async Task Watch(CancellationToken stop)
    {
        Manager? manager = null;
        string last = "";
        int counter = 0;
        while (!stop.IsCancellationRequested)
        {
            try
            {
                manager ??= await Manager.RequestAsync();
                Available = true;
                var s = manager.GetCurrentSession();
                int Rank(Session? candidate)
                {
                    try
                    {
                        if (candidate == null)
                            return -1;
                        var info = candidate.GetPlaybackInfo();
                        if (info.PlaybackStatus != Status.Playing)
                            return 0;
                        if (info.PlaybackType == Windows.Media.MediaPlaybackType.Video)
                            return 4;
                        string app = candidate.SourceAppUserModelId.ToLowerInvariant();
                        if (new[] { "chrome", "msedge", "firefox", "brave", "opera", "vlc", "youtube" }.Any(app.Contains))
                            return 3;
                        return info.PlaybackType == Windows.Media.MediaPlaybackType.Music ? 1 : 2;
                    }
                    catch { return -1; }
                }
                int best = Rank(s);
                foreach (var candidate in manager.GetSessions())
                {
                    int score = Rank(candidate);
                    if (score > best)
                    {
                        s = candidate;
                        best = score;
                    }
                }
                if (s == null)
                {
                    Current = Track.Empty;
                    last = "";
                }
                else
                {
                    var p = s.GetPlaybackInfo();
                    var t = s.GetTimelineProperties();
                    if (p.PlaybackStatus is Status.Stopped or Status.Closed)
                    {
                        Current = Track.Empty;
                        last = "";
                        await Task.Delay(450);
                        continue;
                    }
                    bool live = p.PlaybackStatus == Status.Playing;
                    double start = Math.Max(0, t.StartTime.TotalSeconds), end = Math.Max(start, t.EndTime.TotalSeconds);
                    double speed = p.PlaybackRate ?? 1;
                    double elapsed = (DateTimeOffset.UtcNow - t.LastUpdatedTime).TotalSeconds;
                    double pos = t.Position.TotalSeconds + (live && elapsed >= 0 && elapsed < 86400 ? elapsed * speed : 0);
                    string source = s.SourceAppUserModelId;
                    if (counter++ % 3 == 0 || last == "" || !last.StartsWith(source + "|"))
                    {
                        try
                        {
                            var m = await s.TryGetMediaPropertiesAsync();
                            string id = source + "|" + m.Title + "|" + m.Artist;
                            if (last != id)
                            {
                                last = id;
                                lock (Gate)
                                {
                                    Title = m.Title;
                                    Art?.Dispose();
                                    Art = null;
                                }
                                if (m.Thumbnail != null)
                                    try
                                    {
                                        using var stream = await m.Thumbnail.OpenReadAsync();
                                        if (stream.Size > 0 && stream.Size < 10000000)
                                        {
                                            using var input = stream.AsStreamForRead();
                                            using var image = Image.FromStream(input);
                                            var small = new Bitmap(image, new Size(Math.Clamp((int)(52.0 * image.Width / image.Height), 32, 104), 52));
                                            lock (Gate)
                                                Art = small;
                                        }
                                    }
                                    catch { }
                            }
                        }
                        catch { last = source + "|"; }
                    }
                    Current = new(s, last, live, p.Controls.IsPlaybackPositionEnabled && end > start, start, end, Math.Clamp(pos, start, end), speed, Environment.TickCount64)
                    {
                        Auto = best != 1
                    };
                }
            }
            catch { Current = Track.Empty; manager = null; last = ""; }
            await Task.Delay(450);
        }
    }
    public async Task SeekTo(Track track, double seconds)
    {
        try
        {
            if (Current.Id != track.Id || !track.Seek || track.Source == null)
                return;
            var t = track.Source.GetTimelineProperties();
            double lo = Math.Max(track.Start, t.MinSeekTime.TotalSeconds), hi = t.MaxSeekTime.TotalSeconds > lo ? Math.Min(track.End, t.MaxSeekTime.TotalSeconds) : track.End;
            if (await track.Source.TryChangePlaybackPositionAsync(TimeSpan.FromSeconds(Math.Clamp(seconds, lo, hi)).Ticks))
                return;
        }
        catch { }
        Interlocked.Exchange(ref Rejected, Environment.TickCount64 + 2500);
    }
}
