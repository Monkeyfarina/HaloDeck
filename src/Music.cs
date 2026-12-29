using Windows.Media;
using Session=Windows.Media.Control.GlobalSystemMediaTransportControlsSession;
using Status=Windows.Media.Control.GlobalSystemMediaTransportControlsSessionPlaybackStatus;
using RepeatMode=Windows.Media.MediaPlaybackAutoRepeatMode;
using System.Diagnostics;

[Flags]
internal enum Controls { None=0,Prev=1,Toggle=2,Next=4,Shuffle=8,Repeat=16,Pause=32 }

internal static class MusicServices
{
    internal static readonly Player Shared=new();
    internal static volatile bool Automatic=true;
    internal static void LoadOptions(){
        try{
            var value=File.ReadAllText("music.options");
            if(value is "00" or "01" or "10" or "11"){
                Automatic=value[0]=='1';
                Earbuds.PauseOnExit=value[1]=='1';
            }
        }catch(IOException){}catch(UnauthorizedAccessException){}
    }
    internal static void SaveOptions(){
        try{File.WriteAllText("music.options",(Automatic?"1":"0")+(Earbuds.PauseOnExit?"1":"0"));}
        catch(IOException){}catch(UnauthorizedAccessException){}
    }
    internal static readonly (string Name,string Uri)[] Catalog=[
        ("Spotify","https://open.spotify.com/"),("Apple Music","https://music.apple.com/"),
        ("YouTube Music","https://music.youtube.com/"),("Amazon Music","https://music.amazon.com/"),
        ("TIDAL","https://listen.tidal.com/"),("Deezer","https://www.deezer.com/"),
        ("SoundCloud","https://soundcloud.com/"),("Qobuz","https://play.qobuz.com/")
    ];
    internal static void Open(int index)
    {
        if((uint)index>=Catalog.Length)return;
        if(index==0){
            try{
                if(HasSpotify()){
                    Process.Start(new ProcessStartInfo("spotify:"){UseShellExecute=true});return;
                }
                const string app="SpotifyAB.SpotifyMusic_zpdnekdrzrea0!Spotify";
                if(Windows.ApplicationModel.AppInfo.GetFromAppUserModelId(app)!=null){
                    Process.Start(new ProcessStartInfo(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows),"explorer.exe"),@"shell:AppsFolder\"+app));return;
                }
            }catch{}
        }
        try{Process.Start(new ProcessStartInfo(Catalog[index].Uri){UseShellExecute=true});}catch{}
    }
    static bool HasSpotify(){
        using var key=Microsoft.Win32.Registry.ClassesRoot.OpenSubKey("spotify");
        return key?.GetValue("URL Protocol")!=null;
    }
    internal static string Clean(string? value){
        if(string.IsNullOrEmpty(value))return "";
        int n=Math.Min(value.Length,220);
        if(char.IsHighSurrogate(value[n-1]))n--;
        return value[..n].Replace('\r',' ').Replace('\n',' ').Replace('\t',' ').Replace('\0',' ').Trim();
    }
    internal static string Label(string app)
    {
        var key=app.ToLowerInvariant().Replace(" ","").Replace(".","").Replace("-","");
        foreach(var service in Catalog)if(key.Contains(service.Name.Replace(" ","").ToLowerInvariant()))return service.Name;
        if(key.Contains("brave"))return "Brave";
        if(key.Contains("msedge"))return "Edge";
        if(key.Contains("chrome"))return "Chrome";
        if(key.Contains("firefox"))return "Firefox";
        if(key.Contains("itunes"))return "iTunes";
        return UiLanguage.T("Lettore","Player");
    }
    internal static bool IsMusic(string source, MediaPlaybackType? info, MediaPlaybackType? item)
    {
        if(IsSpotify(source))return true;
        if(item==MediaPlaybackType.Video || info==MediaPlaybackType.Video)return false;
        if(item==MediaPlaybackType.Music || info==MediaPlaybackType.Music)return true;
        string label=Label(source);
        return label=="iTunes" || Catalog.Any(e=>e.Name==label);
    }
    internal static bool IsSpotify(string source)=>source.Contains("spotify",StringComparison.OrdinalIgnoreCase);
    internal static int Rank(string app,MediaPlaybackType? type,bool playing){
        if(!playing)return 0;
        if(IsSpotify(app))return 5;
        if(type==MediaPlaybackType.Video)return 4;
        if(Label(app) is "Chrome" or "Edge" or "Brave" or "Firefox" ||
            app.Contains("vlc",StringComparison.OrdinalIgnoreCase) || app.Contains("opera",StringComparison.OrdinalIgnoreCase) ||
            app.Contains("youtube",StringComparison.OrdinalIgnoreCase))return 3;
        return type==MediaPlaybackType.Music?1:2;
    }
    internal static int Destination(int page,Track track,bool call,bool background,bool blocked,bool pinned){
        if(call)return 10;
        if(background)return 0;
        if(!track.Playing || !track.Auto || (blocked && track.Music))return page;
        if(page is 0 or 1 or 2 || page==5 && track.Music || page==MusicDeck.Now && !track.Music && !pinned)
            return track.Music?MusicDeck.Now:5;
        return page;
    }
    internal static string Time(double seconds){
        int n=(int)Math.Clamp(seconds,0,359999);
        return n>=3600?$"{n/3600}:{n/60%60:00}:{n%60:00}":$"{n/60}:{n%60:00}";
    }
    internal static bool InCall=>Meeting.Current!=null || Meeting.InBackground;
}

sealed partial class Player
{
    internal volatile Session[] Sessions=[];
    internal volatile Session? Pinned;
    internal long Denied;
    int busy;
    sealed record StopAfter(Session? Owner,long At);
    volatile StopAfter? timer;
    internal string Countdown=>timer is {} t ? MusicServices.Time(Math.Max(0,t.At-Environment.TickCount64)/1000d):"";
    internal void Sleep(int minutes){
        var s=Current.Source;
        if(minutes==0){timer=null;return;}
        if(minutes is 15 or 30 or 60 && s!=null && !MusicServices.InCall)timer=new(s,Environment.TickCount64+minutes*60000L);
    }
    void ReviewTimer(){
        if(timer is not {} t)return;
        if(!Sessions.Contains(t.Owner!) || Environment.TickCount64>=t.At){
            if(Interlocked.CompareExchange(ref timer,null,t)!=t)return;
            var track=Current;
            if(track.Source==t.Owner && track.Playing && !MusicServices.InCall)Send(track,Controls.Pause);
        }
    }
    internal void ClearArt(){
        lock(Gate){Title="";Art?.Dispose();Art=null;}
    }
    internal void Cycle(Track seen){
        if(MusicServices.InCall || !Current.Same(seen))return;
        var list=Sessions;
        if(list.Length<2){Pinned=null;return;}
        int next=Array.IndexOf(list,seen.Source!)+1;
        Pinned=list[next%list.Length];
    }
    internal static RepeatMode Advance(RepeatMode mode)=>mode switch{
        RepeatMode.None=>RepeatMode.List, RepeatMode.List=>RepeatMode.Track,_=>RepeatMode.None
    };
    internal bool CanSend(Track seen,Controls command){
        var now=Current;
        return !MusicServices.InCall && now.Same(seen) && now.Source!=null &&
          (command==Controls.Pause ? now.Playing : (seen.Allowed & now.Allowed & command)!=0) &&
          (command!=Controls.Toggle || seen.Playing==now.Playing) &&
          (command!=Controls.Shuffle || seen.Shuffle==now.Shuffle) &&
          (command!=Controls.Repeat || seen.Repeat==now.Repeat);
    }
    internal void Send(Track seen,Controls command)
    {
        if(!CanSend(seen,command) || Interlocked.Exchange(ref busy,1)!=0)return;
        _=Task.Run(async ()=>{
            try{
                var s=seen.Source!;
                if(!CanSend(seen,command))return;
                var p=s.GetPlaybackInfo();var c=p.Controls;
                bool playing=p.PlaybackStatus==Status.Playing;
                if(command is Controls.Toggle or Controls.Pause && seen.Playing!=playing)return;
                Windows.Foundation.IAsyncOperation<bool>? op=command switch{
                    Controls.Prev when c.IsPreviousEnabled=>s.TrySkipPreviousAsync(),
                    Controls.Next when c.IsNextEnabled=>s.TrySkipNextAsync(),
                    Controls.Toggle or Controls.Pause when playing && c.IsPauseEnabled=>s.TryPauseAsync(),
                    Controls.Toggle when !playing && c.IsPlayEnabled=>s.TryPlayAsync(),
                    Controls.Toggle when c.IsPlayPauseToggleEnabled=>s.TryTogglePlayPauseAsync(),
                    Controls.Shuffle when c.IsShuffleEnabled && p.IsShuffleActive==seen.Shuffle=>s.TryChangeShuffleActiveAsync(!seen.Shuffle),
                    Controls.Repeat when c.IsRepeatEnabled && p.AutoRepeatMode==seen.Repeat=>s.TryChangeAutoRepeatModeAsync(Advance(seen.Repeat)),
                    _=>null
                };
                if(op!=null && await op.AsTask().WaitAsync(TimeSpan.FromSeconds(3)))return;
                Interlocked.Exchange(ref Denied,Environment.TickCount64+2100);
            }catch{Interlocked.Exchange(ref Denied,Environment.TickCount64+2100);}
            finally{Interlocked.Exchange(ref busy,0);}
        });
    }
}

