using System.Diagnostics;
using System.Runtime.InteropServices;
using ModuleKey=DeskTools.TileAction;
using K=WorkContext.Shortcut;
using static UiLanguage;

internal static class FeatureActions
{
    static ModuleKey Pref=>new(T("Configura","Settings"),"manage","\uE713");
    static ModuleKey Mixer=>new("Mixer","mixer","\uE9E9");
    static ModuleKey Info(string text)=>new(text,"info");
    static readonly Dictionary<string,K> chords=new(){
        ["left"]=new("",37,91),["right"]=new("",39,91),["max"]=new("",38,91),["restore"]=new("",40,91),
        ["screen"]=new("",39,91,16),["prev"]=new("",37,91,17),["next"]=new("",39,91,17),
        ["tasks"]=new("",9,91),["create"]=new("",68,91,17),["snip"]=new("",83,91,16),
        ["record"]=new("",82,91,16),["emoji"]=new("",190,91),["clips"]=new("",86,91),
        ["route"]=new("",86,91,17),["weather"]=new("",87,91),["calendar"]=new("",78,91)
    };
    internal static ModuleKey[] Items(Mod id){
        if(!Features.On(id))return [];
        var r=Features.Readings;
        var now=DateTime.Now;
        try{
            switch(id){
                case Mod.Power:return [new("Desktop","eco","\uE945"),new(T("Bilanciato","Balanced"),"mid","\uE9D9"),new("Gaming","stock","\uE7FC"),Pref];
                case Mod.Health:return [Info(Diagnostics.cpu),Info(r.Ram),Info(Diagnostics.Wear),new(T("Diagnosi","Inspect"),"inspect"),Pref];
                case Mod.Battery:return [Info(Diagnostics.Percent()),Info(r.Battery),Info(Diagnostics.Wear),new(T("Analizza","Analyze"),"inspect"),Pref];
                case Mod.Thermal:return [Info(r.Thermal),Info(T("Soglia ","Limit ")+Features.Settings.Warning+" °C"),new(T("Sensori","Sensors"),"inspect"),Pref];
                case Mod.Network:return [Info(Diagnostics.Link),new("Ping router","ping"),new(T("Dettagli","Details"),"inspect"),Pref];
                case Mod.Drivers:return [new(T("Verifica dispositivi","Check devices"),"inspect","\uE950"),Pref];
                case Mod.Recovery:return [new("Backup","backup","\uE74E"),new(T("Ripristina…","Restore…"),"restore"),Pref];
                case Mod.Dock:return Windows();
                case Mod.Windows:return [new(T("Sinistra","Left"),"left","\uE76B"),new(T("Destra","Right"),"right","\uE76C"),new(T("Ingrandisci","Maximize"),"max"),new(T("Riduci","Restore"),"restore"),new(T("Altro monitor","Next screen"),"screen")];
                case Mod.Desktops:return [new("‹ Desktop","prev"),new("Desktop ›","next"),new(T("Panoramica","Task view"),"tasks","\uE7F4"),new("+ Desktop","create")];
                case Mod.Files:return [new("Download","downloads","\uE8B7"),new(T("Documenti","Documents"),"docs"),new("Desktop","desk"),new(T("Più recente","Most recent"),"latest"),Pref];
                case Mod.Capture:return [new(T("Cattura","Snip"),"snip","\uE722"),new(T("Registra area","Record area"),"record","\uE714"),new(T("Editor","Editor"),"editor")];
                case Mod.Emoji:return [new(T("Emoji e GIF","Emoji & GIF"),"emoji","\uE76E"),new("👍","unicode"),new("❤️","unicode"),new("😂","unicode"),new("🔥","unicode")];
                case Mod.Clips:return [new(T("Cronologia Windows","Windows history"),"clips","\uE77F"),Pref];
                case Mod.Browser:case Mod.Discord:
                    return WorkContext.KeysFor(id==Mod.Browser?DeskKind.Browser:DeskKind.Discord).Select((v,i)=>new ModuleKey(v.Caption,"key"+i)).ToArray();
                case Mod.Island:case Mod.Charge:return [new(T("Anteprima","Preview"),"demo","\uE768"),Pref];
                case Mod.Spectrum:return [Mixer];
                case Mod.Cinema:return [Info(T("Video • auto","Video • auto")),Pref];
                case Mod.Output:return [new(T("Cambia uscita","Switch output"),"route","\uE767"),Mixer];
                case Mod.Game:return [new(T("Sessione","Session"),"game","\uE7FC"),Info(Diagnostics.cpu),Info(Diagnostics.Percent()),Mixer,Pref];
                case Mod.AI:return [new("ChatGPT","chat"),new("Codex","code"),new(T("Riassumi","Summarize"),"summary"),new(T("Rivedi codice","Code review"),"review"),new("Prompt","draft")];
                case Mod.Translate:return [new(T("Traduci…","Translate…"),"translate","\uE8C1"),Pref];
                case Mod.Widgets:return [Info(now.ToString("HH:mm")),new(now.ToString("ddd d MMM"),"calendar"),Info(Diagnostics.Percent()),new("Focus","focus"),new(T("Meteo","Weather"),"weather")];
                case Mod.Plugins:return AddOnPages.Load();
                case Mod.Updates:return [new(T("Cerca release","Check releases"),"check"),Pref];
                default:return [new(Features.Get(id).Title,"manage",Features.Get(id).Icon)];
            }
        }catch{return [Pref];}
    }

    delegate bool Each(nint h,nint param);
    [DllImport("user32.dll")]static extern bool EnumWindows(Each handler,nint p);
    [DllImport("user32.dll")]static extern nint GetShellWindow();
    [DllImport("user32.dll")]static extern bool IsWindowVisible(nint h);
    [DllImport("user32.dll")]static extern bool IsIconic(nint h);
    [DllImport("user32.dll")]static extern bool ShowWindowAsync(nint h,int command);
    [DllImport("user32.dll")]static extern bool SetForegroundWindow(nint h);
    [DllImport("user32.dll")]static extern int GetWindowTextLengthW(nint h);
    [DllImport("user32.dll")]static extern uint GetWindowThreadProcessId(nint h,out int pid);
    [DllImport("dwmapi.dll")]static extern int DwmGetWindowAttribute(nint h,int attr,out int value,int size);
    static ModuleKey[] Windows(){
        List<ModuleKey> items=[];
        EnumWindows((h,_)=>{
            try{
                if(h==GetShellWindow()||!IsWindowVisible(h)||GetWindowTextLengthW(h)==0||
                    DwmGetWindowAttribute(h,14,out var cloaked,4)==0 && cloaked!=0)return true;
                GetWindowThreadProcessId(h,out int pid);
                if(pid==Environment.ProcessId)return true;
                using var process=Process.GetProcessById(pid);
                var name=process.ProcessName;
                if(name is "ShellExperienceHost" or "TextInputHost" or "ApplicationFrameHost" or "SearchHost")return true;
                int index=items.Count(v=>v.Title==name || v.Title.StartsWith(name+" · "))+1;
                items.Add(new(index==1?name:name+" · "+index,"win"+pid,"\uE8A7",h));
            }catch{}
            return items.Count<40;
        },0);
        return items.Count==0?[Info(T("Nessuna finestra","No windows"))]:items.ToArray();
    }
    internal static void Perform(Mod id,ModuleKey t,nint target){
        if(!Features.On(id)||MusicServices.InCall||t.Command=="info")return;
        bool ok=false;
        try{
            var cmd=t.Command;
            if(id==Mod.Dock){
                GetWindowThreadProcessId(t.Window,out int pid);
                if(pid>0 && cmd=="win"+pid && IsWindowVisible(t.Window)){
                    if(IsIconic(t.Window))ShowWindowAsync(t.Window,9);
                    ok=SetForegroundWindow(t.Window);
                }
            }else if(chords.TryGetValue(cmd,out var key)){
                ok=new WorkContext(DeskKind.None,target).Chord(key);
            }else if(id is Mod.Browser or Mod.Discord){
                var context=new WorkContext(id==Mod.Browser?DeskKind.Browser:DeskKind.Discord,target);
                ok=int.TryParse(cmd[3..],out int i)&&context.Send(i);
            }else if(cmd=="unicode")ok=WorkContext.InsertEmoji(target,t.Title);
            else if(cmd=="game"){DeskTools.Request(DeskTools.Game);return;}
            else if(cmd=="demo"){Features.Toast(id==Mod.Charge?"⚡  "+Diagnostics.Percent():"FarinaBook  ·  "+DateTime.Now.ToString("HH:mm"));return;}
            else{Features.Run(id,cmd);return;}
        }catch{}
        if(!ok)Features.Toast(T("Verifica la finestra attiva","Check the active window"));
    }
}
