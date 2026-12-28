using System.Diagnostics;
using System.IO.Pipes;
using System.Text.Json;
using System.Threading.Channels;
using Microsoft.Win32;
using Microsoft.Win32.SafeHandles;

// Chromium starts a short-lived copy with redirected stdin/stdout. Only opaque
// meeting IDs, bit masks and visibility travel to the current user's main process.
internal static class MeetingBridge
{
    internal const string Origin = "chrome-extension://niimmciohmaagfbhpbakhfljpnlofphe/";
    const string Name = "it.farinabook.meetings";
    static readonly string[] Vendors = [@"Google\Chrome", @"Microsoft\Edge", @"BraveSoftware\Brave-Browser"];
    static readonly string Root = new DirectoryInfo(AppContext.BaseDirectory).Name.Equals("Hardware", StringComparison.OrdinalIgnoreCase)
        ? new DirectoryInfo(AppContext.BaseDirectory).Parent!.FullName : AppContext.BaseDirectory;
    internal static string Folder => Path.Combine(Root,"browser");
    static readonly string Pipe = Name+"."+System.Diagnostics.Process.GetCurrentProcess().SessionId;
    internal static int Register(bool remove)
    {
        try {
            string file=Path.Combine(Root,Name+".json");
            if (!remove) {
                if (!File.Exists(Path.Combine(Folder,"manifest.json"))) return 2;
                var host=new { name=Name, description="FarinaBook Meeting Mode", path=Path.Combine(Root,"FarinaBook.exe"),
                    type="stdio", allowed_origins=new[]{Origin} };
                File.WriteAllText(file,JsonSerializer.Serialize(host));
            }
            foreach(var vendor in Vendors) {
                string key=@"Software\"+vendor+@"\NativeMessagingHosts\"+Name;
                if(remove) {
                    using var old=Registry.CurrentUser.OpenSubKey(key);
                    if (string.Equals(old?.GetValue(null) as string,file,StringComparison.OrdinalIgnoreCase))
                        Registry.CurrentUser.DeleteSubKey(key,false);
                } else {
                    using var k=Registry.CurrentUser.CreateSubKey(key);
                    k.SetValue(null,file);
                }
            }
            if (remove) File.Delete(file);
            return 0;
        } catch { return 1; }
    }

    [DllImport("kernel32.dll")] static extern bool GetNamedPipeClientProcessId(SafePipeHandle handle,out int id);
    [DllImport("kernel32.dll")] static extern bool GetNamedPipeServerProcessId(SafePipeHandle handle,out int id);
    static bool Trusted(int pid)
    {
        using var p=Process.GetProcessById(pid);
        string? path=p.MainModule?.FileName;
        return string.Equals(path,Path.Combine(Root,"FarinaBook.exe"),StringComparison.OrdinalIgnoreCase) ||
            string.Equals(path,Path.Combine(Root,"Hardware","FarinaBook.exe"),StringComparison.OrdinalIgnoreCase);
    }
    internal static async Task<int> Forward(string origin,Guid? test=null)
    {
        if(origin != Origin) return 2;
        try {
            using var pipe = new NamedPipeClientStream(".",test?.ToString() ?? Pipe,PipeDirection.InOut,PipeOptions.Asynchronous|PipeOptions.CurrentUserOnly);
            await pipe.ConnectAsync(1600);
            if(!GetNamedPipeServerProcessId(pipe.SafePipeHandle,out int pid) || !Trusted(pid)) return 3;
            // Console input on Windows may block synchronously, including on EOF.
            var read = Task.Run(() => Console.OpenStandardInput().CopyToAsync(pipe));
            var write = Task.Run(() => pipe.CopyToAsync(Console.OpenStandardOutput()));
            await await Task.WhenAny(read,write);
            return 0;
        } catch { return 1; }
    }
    // Exercise the WinExe stdio handles, framing and both directions with a
    // fresh, unregistered pipe. This never addresses the running suite.
    internal static async Task Check()
    {
        using var limit=new CancellationTokenSource(10000);
        var token=limit.Token;
        string pipeName=Guid.NewGuid().ToString();
        using var pipe=new NamedPipeServerStream(pipeName,PipeDirection.InOut,1,PipeTransmissionMode.Byte,
            PipeOptions.Asynchronous|PipeOptions.CurrentUserOnly);
        var info=new ProcessStartInfo(Path.Combine(AppContext.BaseDirectory,"FarinaBook.exe")) {
            UseShellExecute=false, CreateNoWindow=true, RedirectStandardInput=true, RedirectStandardOutput=true
        };
        info.ArgumentList.Add(Origin);
        info.ArgumentList.Add("--test-pipe");
        info.ArgumentList.Add(pipeName);
        using var client=Process.Start(info)!;
        await pipe.WaitForConnectionAsync(token);
        if (!GetNamedPipeClientProcessId(pipe.SafePipeHandle,out int pid) || pid!=client.Id || !Trusted(pid))
            throw new InvalidDataException("bridge process");
        var server=Serve(pipe,token);
        await Write(client.StandardInput.BaseStream,new {probe=true},token);
        using var ack=JsonDocument.Parse(await Read(client.StandardOutput.BaseStream,token));
        if(!ack.RootElement.GetProperty("connected").GetBoolean()) throw new InvalidDataException("probe");
        string id=Guid.NewGuid().ToString();
        await Write(client.StandardInput.BaseStream,new {id,service="Meet",session=1,caps=19,on=1,
            visible=true,focused=true,pip=false,joined=true},token);
        await Write(client.StandardInput.BaseStream,new {probe=true},token);
        await Read(client.StandardOutput.BaseStream,token);
        MeetingMonitor.Probe();
        using var cmd=JsonDocument.Parse(await Read(client.StandardOutput.BaseStream,token));
        if(cmd.RootElement.GetProperty("key").GetInt32()!=1 || cmd.RootElement.GetProperty("id").GetString()!=id)
            throw new InvalidDataException("wrong command target");
        if(Math.Abs(DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()-cmd.RootElement.GetProperty("sent").GetInt64())>5000)
            throw new InvalidDataException("command timestamp");
        client.StandardInput.Close();
        await client.WaitForExitAsync(token);
        await server.WaitAsync(token);
        if(client.ExitCode!=0) throw new InvalidDataException("bridge exit");
    }
    internal static async Task Listen(CancellationToken token)
    {
        while(!token.IsCancellationRequested) {
            NamedPipeServerStream? listener=null;
            try {
                listener=new NamedPipeServerStream(Pipe,PipeDirection.InOut,12,PipeTransmissionMode.Byte,
                    PipeOptions.Asynchronous|PipeOptions.CurrentUserOnly);
                await listener.WaitForConnectionAsync(token);
                if(!GetNamedPipeClientProcessId(listener.SafePipeHandle,out int pid) || !Trusted(pid)) {
                    listener.Dispose(); continue;
                }
                _=Serve(listener,token);
                listener=null;
            } catch {
                listener?.Dispose();
                if(!token.IsCancellationRequested) await Task.Delay(1500,token);
            }
        }
    }
    internal static async Task<byte[]> Read(Stream stream,CancellationToken token)
    {
        byte[] head=new byte[4];
        await stream.ReadExactlyAsync(head,token);
        int size=BitConverter.ToInt32(head);
        if(size is < 2 or > 4096) throw new InvalidDataException();
        var body=new byte[size];
        await stream.ReadExactlyAsync(body,token);
        return body;
    }
    internal static async Task Write(Stream stream,object data,CancellationToken token)
    {
        var body=JsonSerializer.SerializeToUtf8Bytes(data);
        await stream.WriteAsync(BitConverter.GetBytes(body.Length),token);
        await stream.WriteAsync(body,token);
        await stream.FlushAsync(token);
    }
    static async Task Serve(NamedPipeServerStream pipe,CancellationToken token)
    {
        using var lifetime=CancellationTokenSource.CreateLinkedTokenSource(token);
        var queue=Channel.CreateBounded<object>(8);
        var prefix=Guid.NewGuid().ToString("N")+"/";
        var slots=new HashSet<string>();
        var output=Task.Run(async ()=>{
            try {
                await foreach(var cmd in queue.Reader.ReadAllAsync(lifetime.Token))
                    await Write(pipe,cmd,lifetime.Token);
            } catch { lifetime.Cancel(); }
        });
        try {
            while(!lifetime.IsCancellationRequested) {
                var bytes=await Read(pipe,lifetime.Token);
                using var doc=JsonDocument.Parse(bytes);
                var m=doc.RootElement;
                if (m.TryGetProperty("probe",out var probe) && probe.ValueKind==JsonValueKind.True) {
                    queue.Writer.TryWrite(new { connected=true });
                    continue;
                }
                string id=m.GetProperty("id").GetGuid().ToString();
                string slot=prefix+id;
                if(m.TryGetProperty("closed",out var closed) && closed.GetBoolean()) {
                    slots.Remove(slot);
                    MeetingMonitor.Remove(slot);
                    continue;
                }
                string? service=m.GetProperty("service").GetString();
                if(service is not ("Webex" or "Meet" or "Teams" or "Zoom")) continue;
                int session=m.GetProperty("session").GetInt32(), on=m.GetProperty("on").GetInt32();
                int caps=m.GetProperty("caps").GetInt32();
                if(session<=0 || on is <0 or >511 || caps is <0 or >511) continue;
                if(!slots.Contains(slot) && slots.Count>=12) continue;
                slots.Add(slot);
                MeetingMonitor.Update(slot,slot+"/"+session,service,m.GetProperty("joined").GetBoolean(),
                    m.GetProperty("pip").GetBoolean(),caps,on,m.GetProperty("visible").GetBoolean(),
                    m.GetProperty("focused").GetBoolean(),0,(key,panel)=>
                        queue.Writer.TryWrite(new {id,session,on,key=(int)key,panel,sent=DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()}));
            }
        } catch { /* Invalid frame, browser exit or application shutdown. */ }
        finally {
            foreach(var slot in slots) MeetingMonitor.Remove(slot);
            queue.Writer.TryComplete();
            lifetime.Cancel();
            pipe.Dispose();
            await output;
        }
    }
}
