using NAudio.CoreAudioApi;
using Windows.Devices.Bluetooth.Advertisement;
using Windows.Storage.Streams;

internal sealed record OutputInfo(string Title, bool Pods, bool InputPods, int Volume, bool Muted, int Channels, int Hz)
{
    internal static readonly OutputInfo Empty=new("—",false,false,-1,false,0,0);
    internal string Endpoint {get;init;}="";
    internal string Format=>Hz<=0?"—":$"{Channels} ch · {Hz/1000d:0.#} kHz";
    internal bool SameDestination(OutputInfo? other)=>other!=null &&
        Endpoint==other.Endpoint && Pods==other.Pods && (Volume>=0)==(other.Volume>=0);
    internal static bool IsPods(string? name)=>name?.Contains("AirPods",StringComparison.OrdinalIgnoreCase)==true;
}

internal static class Earbuds
{
    internal static volatile OutputInfo Route=OutputInfo.Empty;
    internal static volatile bool PauseOnExit;
    static long checkAt;
    static OutputInfo lastValid=OutputInfo.Empty;
    static long lastAt,formatAt;
    internal static bool ShouldPause(OutputInfo prior,OutputInfo next,bool enabled,bool call,Track track) =>
        enabled && prior.Pods && !next.Pods && next.Volume>=0 && !call && track.Playing && track.Music;
    internal static void Refresh(Player owner)
    {
        long now=Environment.TickCount64;
        if(now<checkAt)return;
        checkAt=now+(PauseOnExit?920:2800);
        try{
            using var manager=new MMDeviceEnumerator();
            using var d=manager.GetDefaultAudioEndpoint(DataFlow.Render,Role.Multimedia);
            bool pods=OutputInfo.IsPods(d.FriendlyName);
            bool mic=false;
            try{
                using var input=manager.GetDefaultAudioEndpoint(DataFlow.Capture,Role.Communications);
                mic=OutputInfo.IsPods(input.FriendlyName);
            }catch{}
            int hz=lastValid.Hz,channels=lastValid.Channels;
            if(lastValid.Endpoint!=d.ID || now>=formatAt){
                hz=channels=0;
                formatAt=now+20000;
                try{
                    using var client=d.AudioClient;
                    var format=client.MixFormat;
                    hz=format.SampleRate;channels=format.Channels;
                }catch{}
            }
            var v=d.AudioEndpointVolume;
            var next=new OutputInfo(MusicServices.Clean(d.FriendlyName),pods,mic,(int)Math.Round(v.MasterVolumeLevelScalar*100),v.Mute,channels,hz){Endpoint=d.ID};
            var prior=now-lastAt<15000?lastValid:OutputInfo.Empty;
            lastAt=now;
            Route=lastValid=next;
            var track=owner.Current;
            if(ShouldPause(prior,next,PauseOnExit,MusicServices.InCall,track))owner.Send(track,Controls.Pause);
        }catch{Route=OutputInfo.Empty;}
    }
    internal static bool Selected(OutputInfo seen){
        if(!seen.Pods || seen.Endpoint.Length==0 || MusicServices.InCall)return false;
        try{
            using var manager=new MMDeviceEnumerator();
            using var d=manager.GetDefaultAudioEndpoint(DataFlow.Render,Role.Multimedia);
            return seen.Endpoint==d.ID && OutputInfo.IsPods(d.FriendlyName);
        }catch{return false;}
    }
    internal static bool CanAdjust(OutputInfo seen,OutputInfo current,bool call)=>
        !call && seen.Pods && current.Pods && seen.Volume>=0 && current.Volume>=0 &&
        seen.Endpoint.Length>0 && seen.Endpoint==current.Endpoint;
    internal static void AdjustPods(OutputInfo seen,int? level){
        if(!CanAdjust(seen,Route,MusicServices.InCall))return;
        try{
            using var manager=new MMDeviceEnumerator();
            using var d=manager.GetDefaultAudioEndpoint(DataFlow.Render,Role.Multimedia);
            if(seen.Endpoint!=d.ID || !OutputInfo.IsPods(d.FriendlyName) || MusicServices.InCall)return;
            var v=d.AudioEndpointVolume;
            if(level.HasValue)v.MasterVolumeLevelScalar=Math.Clamp(level.Value,0,100)/100f;
            else if(v.Mute==seen.Muted)v.Mute=!seen.Muted;
            checkAt=0;
        }catch{}
    }
    internal static void SetVolume(OutputInfo seen,int level){
        try{
            using var manager=new MMDeviceEnumerator();
            using var d=manager.GetDefaultAudioEndpoint(DataFlow.Render,Role.Multimedia);
            if(seen.Volume<0 || d.ID!=seen.Endpoint || MusicServices.InCall)return;
            d.AudioEndpointVolume.MasterVolumeLevelScalar=Math.Clamp(level,0,100)/100f;
            checkAt=0;
        }catch{}
    }
}

// Read only the public proximity header. No pairing, connection, payload logging or
// stored device identifiers. A nearby Pro 2 cannot be authenticated by this data.
internal sealed record PodLevels(int Left,int Right,int Case,bool LPower,bool RPower,bool CPower)
{
    internal static PodLevels? Read(ReadOnlySpan<byte> bytes)
    {
        if(bytes.Length!=27 || bytes[0]!=7 || bytes[1]!=25 || bytes[3] is not (0x14 or 0x24) || bytes[4]!=0x20)return null;
        static int Value(int n)=>n<=10?n*10:-1;
        int a=Value(bytes[6]&15),b=Value(bytes[6]>>4),box=Value(bytes[7]&15);
        if(a<0 && b<0 && box<0)return null;
        bool first=(bytes[5]&32)!=0,ca=(bytes[7]&16)!=0,cb=(bytes[7]&32)!=0;
        return new(first?a:b,first?b:a,box,first?ca:cb,first?cb:ca,(bytes[7]&64)!=0);
    }
    static string Level(int value,bool charge)=>value<0?"—":$"{value}%"+(charge?" +":"");
    internal string L=>Level(Left,LPower);
    internal string R=>Level(Right,RPower);
    internal string Box=>Level(Case,CPower);
}
internal static class NearbyPods
{
    static int busy;
    sealed record Reading(PodLevels? Result,long Expires,bool Multiple,bool Blocked);
    static volatile Reading? latest;
    internal static bool Scanning=>Volatile.Read(ref busy)!=0;
    internal static void Open(){
        if(Earbuds.Route.Pods && (latest is not {} r || r.Expires<=Environment.TickCount64))Scan();
    }
    internal static PodLevels? Values=>latest is {} r && r.Expires>Environment.TickCount64?r.Result:null;
    internal static string State{
        get{
            if(Scanning)return UiLanguage.T("Ricerca…","Scanning…");
            if(latest is not {} r || r.Expires<=Environment.TickCount64)return UiLanguage.T("Cerca Pro 2","Find Pro 2");
            if(r.Blocked)return UiLanguage.T("BLE non disponibile","BLE unavailable");
            if(r.Multiple)return UiLanguage.T("Più coppie vicine","Several nearby");
            return r.Result==null?UiLanguage.T("Apri la custodia","Open case"):UiLanguage.T("Pro 2 vicine · stima","Nearby Pro 2 · est.");
        }
    }
    internal static void Scan(){
        if(MusicServices.InCall || Interlocked.Exchange(ref busy,1)!=0)return;
        latest=null;
        _=Task.Run(async ()=>{
            BluetoothLEAdvertisementWatcher? watcher=null;
            object gate=new();
            var signals=new Dictionary<ulong,(byte Model,byte Side,PodLevels Data)>();
            void Seen(BluetoothLEAdvertisementWatcher sender,BluetoothLEAdvertisementReceivedEventArgs args){
                try{
                    if(args.RawSignalStrengthInDBm is < -68 or > 0)return;
                    foreach(var ad in args.Advertisement.GetManufacturerDataByCompanyId(76)){
                        if(ad.Data.Length!=27)continue;
                        using var data=DataReader.FromBuffer(ad.Data);
                        var bytes=new byte[27];data.ReadBytes(bytes);
                        if(PodLevels.Read(bytes) is not {} decoded)continue;
                        lock(gate){
                            if(signals.Count<3)signals[args.BluetoothAddress]=(bytes[3],bytes[5],decoded);
                        }
                    }
                }catch{}
            }
            try{
                watcher=new(){ScanningMode=BluetoothLEScanningMode.Passive};
                watcher.Received+=Seen;
                watcher.Start();
                await Task.Delay(7500);
                bool fail=watcher.Status!=BluetoothLEAdvertisementWatcherStatus.Started;
                lock(gate){
                    var levels=Combine(signals.Values.ToArray());
                    latest=new(fail?null:levels,Environment.TickCount64+45000,signals.Count>1 && levels==null,fail);
                    signals.Clear();
                }
            }catch{latest=new(null,Environment.TickCount64+12000,false,true);}
            finally{
                try{if(watcher!=null){watcher.Received-=Seen;watcher.Stop();}}catch{}
                Volatile.Write(ref busy,0);
            }
        });
    }
    // Buds may advertise separately. Do not mix partial data or report the
    // loudest device when two sets are nearby.
    internal static PodLevels? Combine((byte Model,byte Side,PodLevels Data)[] signals){
        if(signals.Length==1)return signals[0].Data;
        if(signals.Length!=2)return null;
        var a=signals[0];var b=signals[1];
        return a.Model==b.Model && ((a.Side^b.Side)&32)!=0 && a.Data==b.Data ? a.Data:null;
    }
}

