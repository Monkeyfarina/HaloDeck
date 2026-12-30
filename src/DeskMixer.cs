using NAudio.CoreAudioApi;
using NAudio.CoreAudioApi.Interfaces;
using System.Diagnostics;

// Access only Windows audio sessions. Keep the session identity stable during a drag.
internal sealed class DeskMixer
{
    internal sealed record Channel(string Key,string Name,float Level,bool Muted);
    internal Channel[] Channels=[];
    internal int Index;
    internal string Endpoint { get; private set; }="";
    internal Channel? Selected=>Index>=0 && Index<Channels.Length?Channels[Index]:null;
    long next;
    internal void Refresh(long now)
    {
        if(now<next)return;
        next=now+1200;
        var found=new List<Channel>();
        Endpoint="";
        try {
            using var enumerator=new MMDeviceEnumerator();
            using var device=enumerator.GetDefaultAudioEndpoint(DataFlow.Render,Role.Multimedia);
            Endpoint=device.ID;
            var all=device.AudioSessionManager.Sessions;
            for(int i=0;i<all.Count && found.Count<40;i++) {
                try {
                    using var item=all[i];
                    uint pid=item.GetProcessID;
                    if(pid==0 || item.State!=AudioSessionState.AudioSessionStateActive)continue;
                    using var process=Process.GetProcessById((int)pid);
                    string name=process.ProcessName;
                    name=name.ToLowerInvariant() switch {
                        "brave"=>"Brave","msedge"=>"Edge","chrome"=>"Chrome","ciscocollabhost"=>"Webex",
                        "ms-teams"=>"Teams","fortniteclient-win64-shipping"=>"Fortnite",_=>name
                    };
                    if(name.Length>15)name=name[..14]+"…";
                    found.Add(new(item.GetSessionInstanceIdentifier,name,item.SimpleAudioVolume.Volume,item.SimpleAudioVolume.Mute));
                } catch { }
            }
        } catch { }
        string? last=Selected?.Key;
        Channels=found.ToArray();
        Index=Math.Max(0,Array.FindIndex(Channels,c=>c.Key==last));
    }
    internal void Move(int delta)
    {
        if(Channels.Length>0)Index=(Index+Channels.Length+delta)%Channels.Length;
    }
    internal bool Apply(string? key,float? level)
    {
        if(key==null || Endpoint=="" || Selected?.Key!=key || MusicServices.InCall)return false;
        try {
            using var enumerator=new MMDeviceEnumerator();
            using var device=enumerator.GetDefaultAudioEndpoint(DataFlow.Render,Role.Multimedia);
            if(device.ID!=Endpoint || MusicServices.InCall)return false;
            var all=device.AudioSessionManager.Sessions;
            for(int i=0;i<all.Count;i++){
                using var item=all[i];
                if(item.State!=AudioSessionState.AudioSessionStateActive || item.GetSessionInstanceIdentifier!=key)continue;
                var gain=item.SimpleAudioVolume;
                if(MusicServices.InCall || (!level.HasValue && gain.Mute!=Selected?.Muted))return false;
                if(level.HasValue)gain.Volume=Math.Clamp(level.Value,0,1);
                else gain.Mute=!gain.Mute;
                Channels[Index]=Channels[Index] with {Level=gain.Volume,Muted=gain.Mute};
                return true;
            }
        } catch { }
        next=0;
        return false;
    }
}
