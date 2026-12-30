using NAudio.CoreAudioApi;
using Windows.Media.Control;
using Session = Windows.Media.Control.GlobalSystemMediaTransportControlsSession;
using Manager = Windows.Media.Control.GlobalSystemMediaTransportControlsSessionManager;
using Status = Windows.Media.Control.GlobalSystemMediaTransportControlsSessionPlaybackStatus;

sealed class Sound : IDisposable
{
    MMDevice? device;
    internal string Endpoint {get; private set;}="";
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
            Endpoint = next.ID;
            var v = device.AudioEndpointVolume;
            Level = v.MasterVolumeLevelScalar;
            Muted = v.Mute;
        }
        catch { Endpoint=""; Level = -1; Muted=false; }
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
    public bool Music { get; init; }
    public string Service { get; init; } = "";
    public string Name { get; init; } = "";
    public string Artist { get; init; } = "";
    public Controls Allowed { get; init; }
    public bool Shuffle { get; init; }
    public Windows.Media.MediaPlaybackAutoRepeatMode Repeat { get; init; }
    public bool Same(Track? other) => other!=null && ReferenceEquals(Source,other.Source) && Id==other.Id;
    public double Now => Math.Clamp(Position + (Playing ? (Environment.TickCount64 - Stamp) * Rate / 1000 : 0), Start, End);
    public static Track Empty = new(null, "", false, false, 0, 0, 0, 0, 0);
}
sealed partial class Player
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
        long readAt=0;
        Session? previous=null;
        string title="",artist="";
        bool isMusic=false;
        while (!stop.IsCancellationRequested)
        {
            Earbuds.Refresh(this);
            try
            {
                manager ??= await Manager.RequestAsync();
                Available = true;
                var sessions=manager.GetSessions().ToArray();
                var s = manager.GetCurrentSession();
                int Rank(Session? candidate)
                {
                    try
                    {
                        if (candidate == null)
                            return -1;
                        var info = candidate.GetPlaybackInfo();
                        if (info.PlaybackStatus is Status.Stopped or Status.Closed) return -1;
                        return MusicServices.Rank(candidate.SourceAppUserModelId,info.PlaybackType,info.PlaybackStatus==Status.Playing);
                    }
                    catch { return -1; }
                }
                var usable=new List<Session>(sessions.Length);
                int best = -1;
                var preferred=s;
                foreach (var candidate in sessions)
                {
                    int score = Rank(candidate);
                    if(score<0)continue;
                    usable.Add(candidate);
                    if (score > best || (score==best && candidate==preferred))
                    {
                        s = candidate;
                        best = score;
                    }
                }
                Sessions=usable.ToArray();
                var pin=Pinned;
                if(pin!=null){
                    if(usable.Contains(pin))s=pin;
                    else Pinned=null;
                }
                if (s == null || best<0)
                {
                    Current = Track.Empty;
                    last = "";
                    previous=null;
                    ClearArt();
                }
                else
                {
                    var p = s.GetPlaybackInfo();
                    var t = s.GetTimelineProperties();
                    if (p.PlaybackStatus is Status.Stopped or Status.Closed)
                    {
                        Current = Track.Empty;
                        last = "";
                        await Task.Delay(600,stop);
                        continue;
                    }
                    bool live = p.PlaybackStatus == Status.Playing;
                    double start = Math.Max(0, t.StartTime.TotalSeconds), end = Math.Max(start, t.EndTime.TotalSeconds);
                    double speed = p.PlaybackRate ?? 1;
                    double elapsed = (DateTimeOffset.UtcNow - t.LastUpdatedTime).TotalSeconds;
                    double pos = t.Position.TotalSeconds + (live && elapsed >= 0 && elapsed < 86400 ? elapsed * speed : 0);
                    string source = s.SourceAppUserModelId;
                    bool changed=previous!=s || Current.Playing!=live || Current.End!=end;
                    if (changed || Environment.TickCount64>=readAt || last=="")
                    {
                        readAt=Environment.TickCount64+(live?1250:3200);
                        if(previous!=s){
                            previous=s;last="";title=artist="";
                            isMusic=MusicServices.IsMusic(source,p.PlaybackType,null);
                            ClearArt();
                        }
                        try
                        {
                            var m = await s.TryGetMediaPropertiesAsync().AsTask(stop).WaitAsync(TimeSpan.FromSeconds(2),stop);
                            title=MusicServices.Clean(m.Title);
                            artist=MusicServices.Clean(m.Artist);
                            isMusic=MusicServices.IsMusic(source,p.PlaybackType,m.PlaybackType);
                            string id = source + "|" + title + "|" + artist;
                            if (last != id || (changed && Art==null))
                            {
                                last = id;
                                lock (Gate)
                                {
                                    Title = title;
                                    Art?.Dispose();
                                    Art = null;
                                }
                                if (m.Thumbnail != null)
                                    try
                                    {
                                        using var stream = await m.Thumbnail.OpenReadAsync().AsTask(stop).WaitAsync(TimeSpan.FromSeconds(2),stop);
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
                        catch { if(last=="")last = source + "|"; }
                    }
                    var c=p.Controls;
                    var allowed=Controls.None;
                    if(c.IsPreviousEnabled)allowed|=Controls.Prev;
                    if(c.IsNextEnabled)allowed|=Controls.Next;
                    if(c.IsPlayPauseToggleEnabled || (live?c.IsPauseEnabled:c.IsPlayEnabled))allowed|=Controls.Toggle;
                    if(c.IsShuffleEnabled && p.IsShuffleActive.HasValue)allowed|=Controls.Shuffle;
                    if(c.IsRepeatEnabled && p.AutoRepeatMode.HasValue)allowed|=Controls.Repeat;
                    Current = new(s, last, live, p.Controls.IsPlaybackPositionEnabled && end > start, start, end, Math.Clamp(pos, start, end), speed, Environment.TickCount64)
                    {
                        Auto = isMusic ? MusicServices.Automatic : best != 1,
                        Music=isMusic, Service=MusicServices.Label(source), Name=title, Artist=artist, Allowed=allowed,
                        Shuffle=p.IsShuffleActive??false,Repeat=p.AutoRepeatMode??Windows.Media.MediaPlaybackAutoRepeatMode.None
                    };
                }
                ReviewTimer();
            }
            catch { Current = Track.Empty; manager = null; last = "";previous=null;Available=false;Sessions=[];ClearArt(); }
            try{await Task.Delay(Current.Playing?460:750,stop);}catch(OperationCanceledException){break;}
        }
        ClearArt();
    }
    public async Task SeekTo(Track track, double seconds)
    {
        try
        {
            if (!Current.Same(track) || !track.Seek || track.Source == null)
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
