using System;
using System.IO;
using System.Diagnostics;
using System.Text.Json;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using System.Threading;
using System.Threading.Tasks;
using System.Runtime.InteropServices;
using Microsoft.Win32;
using static UiLanguage;
using IO=System.IO.Path;

internal sealed partial class FeatureCenter
{
    internal static bool Quick(Mod id,string cmd){
        if(!Features.On(id) || MusicServices.InCall)return true;
        try{
            if(id==Mod.AI && cmd is "chat" or "code"){
                if(AssistantKeys.Installed)DeskTools.OpenAI(cmd=="code");else Features.Toast(T("App non trovata","App not found"));
                return true;
            }
            if(id==Mod.Capture && cmd=="editor"){
                Process.Start(new ProcessStartInfo(IO.Combine(Environment.SystemDirectory,"SnippingTool.exe")){UseShellExecute=false});
                return true;
            }
            if(id!=Mod.Files || cmd is not ("docs" or "desk" or "downloads" or "latest"))return false;
            string folder=cmd switch{
                "docs"=>Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
                "desk"=>Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
                _=>Downloads()
            };
            if(!IO.IsPathFullyQualified(folder) || folder.StartsWith(@"\\") || !Directory.Exists(folder))throw new IOException();
            var info=new ProcessStartInfo(IO.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows),"explorer.exe")){UseShellExecute=false};
            if(cmd=="latest"){
                var recent=new DirectoryInfo(folder).EnumerateFiles().Where(f=>
                    (f.Attributes&(FileAttributes.Hidden|FileAttributes.ReparsePoint|FileAttributes.System))==0 &&
                    !f.Extension.Equals(".crdownload",StringComparison.OrdinalIgnoreCase)).MaxBy(f=>f.LastWriteTimeUtc);
                if(recent==null)throw new IOException();
                info.Arguments="/select,\""+recent.FullName+"\"";
            }else info.ArgumentList.Add(folder);
            if(!MusicServices.InCall && Features.On(id))Process.Start(info);
            return true;
        }catch{Features.Toast(T("Elemento non disponibile","Item unavailable"));return true;}
    }
    [DllImport("shell32.dll")]static extern int SHGetKnownFolderPath(in Guid id,uint flags,nint token,out nint value);
    static string Downloads(){
        Guid guid=new("374DE290-123F-4565-9164-39C4925E467B");
        if(SHGetKnownFolderPath(guid,0,0,out var ptr)!=0)throw new IOException();
        try{return Marshal.PtrToStringUni(ptr)??"";}finally{Marshal.FreeCoTaskMem(ptr);}
    }
    void PreviewStrip(){
        int offset=0;
        var image=new Image{Height=57,Stretch=System.Windows.Media.Stretch.Uniform,HorizontalAlignment=HorizontalAlignment.Stretch};
        body.Children.Add(image);
        void PaintPage(int shift){
            int pages=Math.Max(1,(Features.Layout(Features.Settings).Count()+4)/5);
            offset=(offset+pages+shift)%pages;
            using var stream=new MemoryStream(DeskTools.PreviewTools(offset));
            var bitmap=new BitmapImage();bitmap.BeginInit();bitmap.CacheOption=BitmapCacheOption.OnLoad;
            bitmap.StreamSource=stream;bitmap.EndInit();bitmap.Freeze();image.Source=bitmap;
            Status($"{offset+1} / {pages}");
        }
        PaintPage(0);
        Buttons(("‹",()=>PaintPage(-1)),("›",()=>PaintPage(1)));
    }
    bool Confirm(string question)=>MessageBox.Show(this,question,"FarinaBook",MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)==MessageBoxResult.Yes;
    async Task ObserveSession(TextBlock block,string code){
        while(!disposed && results==block && block.Text==code){
            if(!Remote.Running){block.Text=T("Sessione terminata.","Session ended.");return;}
            await Task.Delay(1500);
        }
    }
    bool working;
    internal async void Execute(Mod id,string cmd){
        if(working){Status(T("Attendi il completamento del controllo.","Wait for the current check to finish."));return;}
        if(!Features.On(id) || current!=id || disposed || results==null)return;
        if(MusicServices.InCall){Status(T("Riunione in corso.","In a meeting."));return;}
        var target=results;
        working=true;
        const string backup="suite-preferences.backup.json";
        try{
            if(Quick(id,cmd))return;
            if(id==Mod.AI && prompt!=null){
                if(cmd=="review")prompt.Text=T("Rivedi il codice. Indica rischi, casi limite e test utili.","Review this code for risks, edge cases and useful tests.");
                if(cmd=="summary")prompt.Text=T("Riassumi in cinque punti e proponi le prossime azioni.","Summarize in five points and suggest next steps.");
                if(cmd=="draft")prompt.Clear();
                prompt.Focus();return;
            }
            if(id==Mod.Recovery){
                if(cmd=="backup"){
                    if(File.Exists(backup) && !Confirm(T("Sostituire il backup locale precedente?","Replace the previous local backup?")))return;
                    Features.Atomic(backup,JsonSerializer.Serialize(Features.Settings));
                    if(Features.Read(backup).Enabled!=Features.Settings.Enabled)throw new IOException();
                    Status(T("Backup locale verificato.","Local backup verified."));
                }else if(cmd=="restore"){
                    var saved=Features.Read(backup);
                    if(Energy.Owned && (saved.Enabled&Features.Bit(Mod.Power))==0){Status(T("Torna prima a Gaming.","Return to Gaming first."));return;}
                    var added=Features.All.Where(a=>!Features.On(a.Id)&&(saved.Enabled&Features.Bit(a.Id))!=0).Select(a=>a.Title).ToArray();
                    string extra=added.Length>0?"\n\n"+T("Si riattivano anche ","Also enables ")+string.Join(", ",added):"";
                    if(Confirm(T("Sostituire le preferenze attuali con il backup locale?","Replace current preferences with your local backup?")+extra))Save(saved);
                }
                return;
            }
            if(id==Mod.Connect && cmd=="remote"){
                target.Text=Remote.Start();
                if(Remote.Running){
                    var original=target.Text;
                    _=ObserveSession(target,original);
                }
                return;
            }
            if(id==Mod.Translate)return;
            target.Text=T("Controllo in corso…","Checking…");
            string message="";
            if(id==Mod.Power && profiles.Contains(cmd)){
                if(!Confirm(T("Cambiare il profilo Windows in ","Switch Windows to ")+Profile(cmd)+"?")){target.Text="";return;}
                message=await Task.Run(()=>Energy.Change(cmd));
                if(!disposed && current==id){Visit(id);Status(message);}
                return;
            }
            if(id==Mod.Updates){
                string? file=null;
                if(cmd=="verify"){
                    var picker=new OpenFileDialog{Filter="FarinaBook|FarinaBook-Setup.exe",CheckFileExists=true,RestoreDirectory=true};
                    if(picker.ShowDialog(this)!=true){target.Text="";return;}
                    file=picker.FileName;
                }
                message=await ReleaseCheck.Check(file);
            }else if(cmd is "inspect" or "ping")message=await Task.Run(()=>Diagnostics.Inspect(id,cmd=="ping"));
            if(!disposed && Features.On(id) && current==id)target.Text=message;
        }catch{
            if(!disposed && current==id)target.Text=T("Operazione non disponibile. Controlla i requisiti e riprova.","Operation unavailable. Check requirements and try again.");
        }finally{working=false;}
    }
}

internal static class CenterService
{
    static readonly CancellationTokenSource stop=new();
    static long next;
    static int revision;
    internal static void Changed(){Interlocked.Increment(ref revision);if(!Features.On(Mod.Updates))Interlocked.Exchange(ref next,0);}
    internal static void Start(){
        try{
            SystemEvents.SessionSwitch+=Lock;
            SystemEvents.PowerModeChanged+=Power;
        }catch(InvalidOperationException){}
        _=Task.Run(async ()=>{
            int observed=-1;
            long sample=0;
            while(!stop.IsCancellationRequested){
                try{
                    int r=Volatile.Read(ref revision);
                    long now=Environment.TickCount64;
                    if(now>=sample||r!=observed){
                        observed=r;sample=now+12000;
                        if(Features.On(Mod.Thermal)||Features.On(Mod.Battery)||Features.On(Mod.Health)||Features.On(Mod.Charge)||
                            Features.On(Mod.Island)||Features.On(Mod.Flow))Diagnostics.Tick();
                    }
                    if(Features.On(Mod.Updates) && !MusicServices.InCall && now>=Interlocked.Read(ref next)){
                        Interlocked.Exchange(ref next,now+86400000);
                        await ReleaseCheck.Check(null);
                    }
                }catch{}
                await Task.Delay(3000,stop.Token);
            }
        });
    }
    static void Lock(object? _,SessionSwitchEventArgs e){if(e.Reason==SessionSwitchReason.SessionLock)Remote.Stop();}
    static void Power(object? _,PowerModeChangedEventArgs e){if(e.Mode==PowerModes.Suspend)Remote.Stop();else Changed();}
    internal static void Stop(){
        try{SystemEvents.SessionSwitch-=Lock;SystemEvents.PowerModeChanged-=Power;}catch(InvalidOperationException){}
        stop.Cancel();Remote.Stop();
    }
}
