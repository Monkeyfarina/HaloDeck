using System.Diagnostics;
using System.IO.Pipes;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Text;
using System.Text.Json;
using Microsoft.Win32.SafeHandles;

// Optional, local-only NTPods interoperability. No installer, pairing, driver,
// telemetry, microphone, raw Bluetooth or arbitrary control passthrough.
internal sealed record PodsState(string Name,string Id,int Mode,bool Off,bool Voice,bool Personal)
{
    internal static PodsState? Parse(string json,OutputInfo route){
        if(!route.Pods || route.Endpoint.Length==0)return null;
        using var doc=JsonDocument.Parse(json,new JsonDocumentOptions{MaxDepth=20});
        var r=doc.RootElement;
        string Read(string k)=>r.TryGetProperty(k,out var v)&&v.ValueKind==JsonValueKind.String?v.GetString()!:"";
        bool Yes(string k)=>r.TryGetProperty(k,out var v)&&v.ValueKind==JsonValueKind.True;
        bool Flag(string k)=>r.TryGetProperty(k,out var v)&&v.ValueKind is JsonValueKind.True or JsonValueKind.False;
        var name=Read("dev_name").Trim();
        if(Read("event")!="state" || !Yes("connected") || (r.TryGetProperty("link_stale",out _) && (!Flag("link_stale") || Yes("link_stale"))) || Yes("anc_unconfirmed")
            || (Flag("audio_owned") && !Yes("audio_owned")) || Yes("mic_recording") || Yes("mic_uplink_active")
            || !Flag("conversational_awareness") || !Flag("adaptive_volume") || !Flag("allow_off")
            || name.Length is < 7 or > 120 || !name.Contains("AirPods Pro",StringComparison.OrdinalIgnoreCase)
            || !(route.Title.Equals(name,StringComparison.OrdinalIgnoreCase)
                || route.Title.EndsWith("("+name+")",StringComparison.OrdinalIgnoreCase))
            || !r.TryGetProperty("anc",out var a) || !a.TryGetInt32(out int mode) || mode is <1 or >4)return null;
        var id=Read("device_id");
        if(id.Length>128 || id.Any(char.IsControl))return null;
        return new(name,id,mode,Yes("allow_off"),Yes("conversational_awareness"),Yes("adaptive_volume"));
    }
    internal string? Command(int key) => key switch{
        >=1 and <=4 when key!=Mode && (key!=1 || Off) => Id=="" ?
            JsonSerializer.Serialize(new{cmd="set_anc",mode=key}):
            JsonSerializer.Serialize(new{cmd="set_anc",mode=key,device_id=Id}),
        5=>JsonSerializer.Serialize(new{cmd="set_feature",feature=40,on=!Voice}),
        6=>JsonSerializer.Serialize(new{cmd="set_feature",feature=38,on=!Personal}),
        _=>null
    };
    internal bool Confirms(int key,PodsState other)=>Name==other.Name && Id==other.Id && (key switch{
        >=1 and <=4 => other.Mode==key, 5=>other.Voice!=Voice,6=>other.Personal!=Personal,_=>false
    });
}

internal sealed class PodsLink
{
    internal static readonly PodsLink Shared=new();
    [DllImport("kernel32.dll",SetLastError=true)]
    static extern bool GetNamedPipeServerProcessId(SafePipeHandle file,out int pid);
    static bool SameService(NamedPipeClientStream events,NamedPipeClientStream commands){
        if(!GetNamedPipeServerProcessId(events.SafePipeHandle,out int pid) ||
           !GetNamedPipeServerProcessId(commands.SafePipeHandle,out int cmd) || pid!=cmd)return false;
        using var owner=Process.GetProcessById(pid);
        using var self=Process.GetCurrentProcess();
        return owner.SessionId==self.SessionId && owner.ProcessName.Equals("ntpodsd",StringComparison.OrdinalIgnoreCase);
    }
    sealed record Reading(string Endpoint,PodsState? State,long Expires);
    volatile Reading? latest;
    int busy;
    long next;
    internal bool Busy=>Volatile.Read(ref busy)!=0;
    internal PodsState? Current(OutputInfo d,long now)=>d.Pods && latest is {} r && r.Endpoint==d.Endpoint && r.Expires>now?r.State:null;
    internal bool Unavailable(OutputInfo d,long now)=>latest is {} r && r.Endpoint==d.Endpoint && r.State==null && r.Expires>now;
    internal void Refresh(OutputInfo d,long now,Func<bool> active){
        if(!d.Pods || d.Endpoint.Length==0 || MusicServices.InCall){latest=null;next=0;return;}
        if(now<Interlocked.Read(ref next) && latest?.Endpoint==d.Endpoint)return;
        Request(d,0,null,active);
    }
    internal void Request(OutputInfo d,int key,PodsState? before,Func<bool> active){
        if(!d.Pods || d.Endpoint.Length==0 || MusicServices.InCall || (key!=0 && before?.Command(key)==null)
            || Interlocked.CompareExchange(ref busy,1,0)!=0)return;
        Interlocked.Exchange(ref next,Environment.TickCount64+3200);
        _=Task.Run(async()=>{
            PodsState? found=null;
            bool Safe()=>active() && !MusicServices.InCall && Earbuds.Route.Endpoint==d.Endpoint;
            try{
                if(!Safe())return;
                using var expiry=new CancellationTokenSource(key==0?1000:2400);
                var token=expiry.Token;
                using var ev=new NamedPipeClientStream(".","NTPods-events",PipeDirection.In,PipeOptions.Asynchronous,TokenImpersonationLevel.Identification);
                using var cmd=new NamedPipeClientStream(".","NTPods-cmds",PipeDirection.Out,PipeOptions.Asynchronous,TokenImpersonationLevel.Identification);
                await ev.ConnectAsync(90,token);
                await cmd.ConnectAsync(140,token);
                if(!SameService(ev,cmd) || !Safe())return;
                async Task Send(string line)=>await cmd.WriteAsync(Encoding.UTF8.GetBytes(line+"\n"),token);
                await Send("{\"cmd\":\"get_state\"}");
                var buffer=new byte[4096];
                using var line=new MemoryStream();
                bool sent=false;
                for(int total=0;total<524288 && Safe();){
                    int n=await ev.ReadAsync(buffer,token);
                    if(n==0)return;
                    total+=n;
                    for(int i=0;i<n;i++){
                        if(buffer[i]!=10){
                            if(line.Length>=131072)return;
                            line.WriteByte(buffer[i]);continue;
                        }
                        var message=Encoding.UTF8.GetString(line.GetBuffer(),0,(int)line.Length);
                        line.SetLength(0);
                        var state=PodsState.Parse(message,d);
                        if(state==null){
                            // A disconnect invalidates the snapshot. Do not send on a later reconnect.
                            using var packet=JsonDocument.Parse(message);
                            if(packet.RootElement.TryGetProperty("event",out var kind) && kind.GetString()=="state")return;
                            continue;
                        }
                        if(key==0){found=state;return;}
                        if(sent){
                            if(before!.Confirms(key,state)){found=state;return;}
                            continue;
                        }
                        if(before!=state || !Safe() || !Earbuds.Selected(d))return;
                        await Send(state.Command(key)!);
                        sent=true;
                    }
                }
            }catch(Exception e) when (e is IOException or TimeoutException or OperationCanceledException or
                UnauthorizedAccessException or ArgumentException or InvalidOperationException or JsonException or
                System.ComponentModel.Win32Exception or NotSupportedException){}
            finally{
                if(Safe())latest=new(d.Endpoint,found,Environment.TickCount64+(found==null?17000:6500));
                if(found==null)Interlocked.Exchange(ref next,Environment.TickCount64+(key==0?15000:1600));
                Volatile.Write(ref busy,0);
            }
        });
    }
}
