using System;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Security.Cryptography;
using Windows.Networking.Connectivity;
using static UiLanguage;

// Optional, short-lived music control. No URL input, filesystem, track data or keyboard access.
internal static class Remote
{
    static CancellationTokenSource? active;
    internal static bool Running=>Volatile.Read(ref active)!=null;
    internal static void Stop(){
        var run=Interlocked.Exchange(ref active,null);
        try{run?.Cancel();}catch(ObjectDisposedException){}
    }
    static bool Allowed(IPAddress ip){
        try{
            var profile=NetworkInformation.GetInternetConnectionProfile();
            if(profile?.NetworkAdapter==null || profile.NetworkSecuritySettings.NetworkAuthenticationType is (NetworkAuthenticationType.Open80211 or NetworkAuthenticationType.None or NetworkAuthenticationType.Unknown) &&
                profile.IsWlanConnectionProfile)return false;
            var adapter=Diagnostics.Interface();
            if(adapter==null || !Guid.TryParse(adapter.Id,out var id) || id!=profile.NetworkAdapter.NetworkAdapterId)return false;
            // Accept only Windows networks explicitly marked Private (not Public or Domain).
            return Private(adapter.GetIPProperties().GetIPv4Properties().Index) && adapter.GetIPProperties().UnicastAddresses.Any(u=>u.Address.Equals(ip));
        }catch{return false;}
    }
    static bool Private(int index){
        using var search=new System.Management.ManagementObjectSearcher(@"root\StandardCimv2",
            "SELECT NetworkCategory FROM MSFT_NetConnectionProfile WHERE InterfaceIndex="+index);
        search.Options.Timeout=TimeSpan.FromSeconds(2);
        using var rows=search.Get();
        foreach(System.Management.ManagementObject row in rows)using(row)return Convert.ToInt32(row["NetworkCategory"])==1;
        return false;
    }
    internal static bool SameNetwork(IPAddress host,int prefix,IPAddress client){
        if(!Diagnostics.Local(host)||!Diagnostics.Local(client) || prefix is <8 or >31 || host.Equals(client))return false;
        var a=host.GetAddressBytes();var b=client.GetAddressBytes();
        for(int i=0;i<4;i++){
            int keep=Math.Clamp(prefix-8*i,0,8);
            if((a[i]>>(8-keep))!=(b[i]>>(8-keep)))return false;
        }
        return true;
    }
    internal static string Start(){
        Stop();
        if(!Features.On(Mod.Connect) || MusicServices.InCall)return "";
        var address=Diagnostics.Interface()?.GetIPProperties().UnicastAddresses.FirstOrDefault(a=>Diagnostics.Local(a.Address));
        if(address==null || address.PrefixLength is <8 or >31 || !Allowed(address.Address))return T("Occorre una rete privata compatibile.","A compatible private network is required.");
        var ip=address.Address;
        string pin=RandomNumberGenerator.GetInt32(100_000_000,1_000_000_000).ToString();
        var host=new TcpListener(ip,0){ExclusiveAddressUse=true};
        host.Start(2);
        var run=new CancellationTokenSource(TimeSpan.FromMinutes(5));
        active=run;
        string origin="http://"+host.LocalEndpoint;
        _=Task.Run(()=>Serve(host,run,ip,address.PrefixLength,origin,pin));
        return origin+"   ·   "+T("Codice ","Code ")+pin+"   ·   "+T("Scade alle ","Expires at ")+DateTime.Now.AddMinutes(5).ToString("HH:mm");
    }
    internal static Controls Command(string request)=>request switch{
        "POST /previous HTTP/1.1"=>Controls.Prev,"POST /play HTTP/1.1"=>Controls.Toggle,
        "POST /next HTTP/1.1"=>Controls.Next,_=>Controls.None
    };
    static async Task Serve(TcpListener host,CancellationTokenSource run,IPAddress ip,int subnetBits,string origin,string pin){
        var token=run.Token;
        IPAddress? peer=null;
        int denied=0;
        long last=0;
        using var cancel=token.Register(host.Stop);
        try{
            while(!token.IsCancellationRequested && Features.On(Mod.Connect) && !MusicServices.InCall && denied<5){
                using var poll=CancellationTokenSource.CreateLinkedTokenSource(token);
                poll.CancelAfter(900);
                TcpClient accepted;
                try{accepted=await host.AcceptTcpClientAsync(poll.Token);}
                catch(OperationCanceledException){continue;}
                using var client=accepted;
                if(client.Client.RemoteEndPoint is not IPEndPoint source || !SameNetwork(ip,subnetBits,source.Address) ||
                    peer!=null && !peer.Equals(source.Address))continue;
                using var timeout=CancellationTokenSource.CreateLinkedTokenSource(token);
                timeout.CancelAfter(1700);
                try{
                    using var stream=client.GetStream();
                    byte[] bytes=new byte[4096];int count=0;
                    while(count<bytes.Length){
                        int n=await stream.ReadAsync(bytes.AsMemory(count),timeout.Token);
                        if(n==0)break;
                        count+=n;if(bytes.AsSpan(0,count).IndexOf("\r\n\r\n"u8)>=0)break;
                    }
                    var text=Encoding.ASCII.GetString(bytes,0,count);
                    if(!text.EndsWith("\r\n\r\n",StringComparison.Ordinal))continue;
                    var headers=text.Split("\r\n");
                    if(!headers.Contains("Host: "+origin[7..],StringComparer.OrdinalIgnoreCase))continue;
                    if(token.IsCancellationRequested || MusicServices.InCall || !Features.On(Mod.Connect))break;
                    bool home=headers[0]=="GET / HTTP/1.1";
                    var action=Command(headers[0]);
                    string status="200 OK",body=home?Page:"";
                    if(!home){
                        if(action==Controls.None || !headers.Contains("Origin: "+origin,StringComparer.OrdinalIgnoreCase))continue;
                        if(!headers.Contains("X-Farina: "+pin,StringComparer.OrdinalIgnoreCase)){denied++;status="403 Forbidden";}
                        else{
                            if(!Allowed(ip) || token.IsCancellationRequested || MusicServices.InCall || !Features.On(Mod.Connect))break;
                            peer=source.Address;
                            var player=MusicServices.Shared;var track=player.Current;
                            if(!track.Music || !player.CanSend(track,action) || Environment.TickCount64-last<650)status="409 Conflict";
                            else{last=Environment.TickCount64;player.Send(track,action);}
                        }
                    }
                    var data=Encoding.UTF8.GetBytes(body);
                    string prefix=$"HTTP/1.1 {status}\r\nConnection: close\r\nContent-Type: text/html; charset=utf-8\r\nContent-Length: {data.Length}\r\nCache-Control: no-store\r\nReferrer-Policy: no-referrer\r\nContent-Security-Policy: default-src 'none'; script-src 'unsafe-inline'; style-src 'unsafe-inline'; connect-src 'self'; frame-ancestors 'none'; form-action 'none'\r\n\r\n";
                    await stream.WriteAsync(Encoding.ASCII.GetBytes(prefix),timeout.Token);
                    if(data.Length>0)await stream.WriteAsync(data,timeout.Token);
                }catch{}
            }
        }catch{}finally{cancel.Dispose();host.Stop();Interlocked.CompareExchange(ref active,null,run);run.Dispose();}
    }
    const string Page="""
<!doctype html><meta name="viewport" content="width=device-width,initial-scale=1"><title>FarinaBook</title>
<style>body{color:#edf4ff;background:#15191f;font:16px system-ui;text-align:center;padding-top:16vh}input,button{padding:18px;border:0;border-radius:20px;font-size:23px;background:#282f3e;color:white}input{letter-spacing:4px;text-align:center;width:224px}button{width:82px;height:76px}button:nth-of-type(2){background:#a1e5d1;color:#102334}p{color:#a7bfde}</style>
<h1>FarinaBook</h1><input type=password inputmode=numeric maxlength=9 placeholder="PIN" autocomplete=off>
<p><button aria-label="Previous" data-act=previous>⏮</button> <button aria-label="Play / Pause" data-act=play>⏯</button> <button aria-label="Next" data-act=next>⏭</button></p><p id=state>Music · 5 min</p>
<script>const i=document.querySelector('input'),s=document.querySelector('#state');for(let b of document.querySelectorAll('button'))b.onclick=async()=>{if(!/^\d{9}$/.test(i.value)){i.focus();return}try{let r=await fetch('/'+b.dataset.act,{method:'POST',headers:{'X-Farina':i.value}});s.textContent=r.ok?'✓':r.status===403?'PIN ?':'Music unavailable'}catch{s.textContent='Offline'}};</script>
""";
}
