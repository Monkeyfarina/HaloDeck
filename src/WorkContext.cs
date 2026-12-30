using System.Runtime.InteropServices;
using System.Diagnostics;
using System.Text;
using System.Text.RegularExpressions;

internal enum DeskKind { None, Reader, Pdf, Word, Excel, Slides, Present, Game, Assistant, Browser, Discord }
internal readonly record struct WorkContext(DeskKind Kind,nint Window)
{
    internal static readonly WorkContext Empty=new(DeskKind.None,0);
    [DllImport("user32.dll")] internal static extern nint GetForegroundWindow();
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(nint window,out int pid);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int GetWindowTextW(nint window,StringBuilder title,int length);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int GetClassNameW(nint window,StringBuilder name,int length);
    [DllImport("user32.dll")] static extern short GetAsyncKeyState(int key);
    [DllImport("user32.dll",SetLastError=true)] static extern uint SendInput(uint count,Input[] inputs,int size);
    // Windows x64 INPUT layout. No hooks or background key delivery.
    [StructLayout(LayoutKind.Explicit,Size=40)]
    struct Input {
        [FieldOffset(0)] internal uint Type;
        [FieldOffset(8)] internal ushort Key;
        [FieldOffset(10)] internal ushort Scan;
        [FieldOffset(12)] internal uint Flags;
    }
    internal static bool IsGame(string name) => name.ToLowerInvariant() is
        "fortniteclient-win64-shipping" or "league of legends" or "valorant-win64-shipping"
        or "cs2" or "rocketleague" or "overwatch" or "r5apex" or "eldenring" or "gta5" or "gta5_enhanced";
    internal const string AssistantFamily="OpenAI.Codex_2p2nqsd0c76g0";
    [DllImport("kernel32.dll",CharSet=CharSet.Unicode,ExactSpelling=true)]
    static extern int GetPackageFamilyName(nint process,ref uint length,StringBuilder family);
    static string Family(Process proc){
        uint length=128;
        var name=new StringBuilder((int)length);
        return GetPackageFamilyName(proc.Handle,ref length,name)==0?name.ToString():"";
    }
    static bool IsBrowser(string name)=> name is "brave" or "chrome" or "msedge";
    internal static DeskKind Classify(string app,string cls,string heading="",string family="")
    {
        app=app.ToLowerInvariant();
        if (IsGame(app)) return DeskKind.Game;
        if(app is "chatgpt" or "codex" && cls=="Chrome_WidgetWin_1" && family==AssistantFamily)
            return DeskKind.Assistant;
        if (app=="winword" && cls=="OpusApp") return DeskKind.Word;
        if (app=="excel" && cls=="XLMAIN") return DeskKind.Excel;
        if (app=="powerpnt" && cls=="PPTFrameClass") return DeskKind.Slides;
        if (app=="powerpnt" && cls=="screenClass") return DeskKind.Present;
        if ((app is "acrord32" or "acrobat" or "sumatrapdf") && cls!="#32770" &&
            heading.Contains(".pdf",StringComparison.OrdinalIgnoreCase)) return DeskKind.Pdf;
        if(IsBrowser(app) && cls=="Chrome_WidgetWin_1" &&
           Regex.IsMatch(heading,@"\.pdf(?:\s+[-–—]\s+(?:Brave|Google Chrome|Microsoft Edge))?\s*$",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant))
            return DeskKind.Pdf;
        return DeskKind.None;
    }
    internal static WorkContext Read()
    {
        try {
            var h=GetForegroundWindow();
            if(h==0)return Empty;
            if(DeskReader.Current?.Window==h)return new(DeskKind.Reader,h);
            GetWindowThreadProcessId(h,out int pid);
            if(pid<=0)return Empty;
            using var proc=Process.GetProcessById(pid);
            var app=proc.ProcessName.ToLowerInvariant();
            if(IsGame(app))return new(DeskKind.Game,h);
            bool assistant=app is "chatgpt" or "codex";
            if(!assistant && !IsBrowser(app) && app is not ("discord" or "firefox" or "winword" or "excel" or "powerpnt" or "acrord32" or "acrobat" or "sumatrapdf")) return Empty;
            var cls=new StringBuilder(128);
            GetClassNameW(h,cls,cls.Capacity);
            // Only inspect a viewer's PDF suffix in memory. Never log document or tab names.
            var title=new StringBuilder(512);
            if(IsBrowser(app) || app is "acrobat" or "acrord32" or "sumatrapdf") GetWindowTextW(h,title,title.Capacity);
            var kind=Classify(app,cls.ToString(),title.ToString(),assistant?Family(proc):"");
            if(kind==DeskKind.None){
                if(Features.On(Mod.Discord) && app=="discord" && cls.ToString()=="Chrome_WidgetWin_1")kind=DeskKind.Discord;
                if(Features.On(Mod.Browser) && ((IsBrowser(app)&&cls.ToString()=="Chrome_WidgetWin_1") ||
                    (app=="firefox" && cls.ToString()=="MozillaWindowClass")))kind=DeskKind.Browser;
            }
            return kind==DeskKind.None ? Empty : new(kind,h);
        } catch {return Empty;}
    }
    internal readonly record struct Shortcut(string Caption,ushort Key,ushort Modifier=0,ushort Extra=0);
    const ushort Ctrl=17, Shift=16;
    static readonly Shortcut[] pdf=[new("‹ Pagina",33),new("Pagina ›",34),new("Riduci",109,Ctrl),new("Ingrandisci",107,Ctrl),new("Cerca",70,Ctrl)];
    static readonly Shortcut[] word=[new("‹ Pagina",33),new("Pagina ›",34),new("Copia",67,Ctrl),new("Incolla",86,Ctrl),new("Revisione",118)];
    static readonly Shortcut[] excel=[new("‹ Foglio",33,Ctrl),new("Foglio ›",34,Ctrl),new("Modifica",113),new("Funzione",114,Shift),new("Vai a",116)];
    static readonly Shortcut[] slides=[new("‹ Slide",33),new("Slide ›",34),new("Da inizio",116),new("Da qui",116,Shift),new("Revisione",118)];
    static readonly Shortcut[] present=[new("‹ Indietro",33),new("Avanti ›",34),new("Inizio",36),new("Ultima",35),new("Fine",27)];
    static readonly Shortcut[] pdfEn=[new("‹ Page",33),new("Page ›",34),new("Zoom out",109,Ctrl),new("Zoom in",107,Ctrl),new("Find",70,Ctrl)];
    static readonly Shortcut[] wordEn=[new("‹ Page",33),new("Page ›",34),new("Copy",67,Ctrl),new("Paste",86,Ctrl),new("Spelling",118)];
    static readonly Shortcut[] excelEn=[new("‹ Sheet",33,Ctrl),new("Sheet ›",34,Ctrl),new("Edit",113),new("Function",114,Shift),new("Go to",116)];
    static readonly Shortcut[] slidesEn=[new("‹ Slide",33),new("Slide ›",34),new("From start",116),new("From here",116,Shift),new("Spelling",118)];
    static readonly Shortcut[] presentEn=[new("‹ Back",33),new("Next ›",34),new("First",36),new("Last",35),new("End",27)];
    internal static Shortcut[] KeysFor(DeskKind kind)=>kind==DeskKind.Browser?
        [new("‹ Tab",33,Ctrl),new("Tab ›",34,Ctrl),new("+ Tab",84,Ctrl),new(UiLanguage.T("Riapri","Reopen"),84,Ctrl,Shift),new(UiLanguage.T("Preferito","Bookmark"),68,Ctrl)]:
        kind==DeskKind.Discord?[new("Mic",77,Ctrl,Shift),new("Audio",68,Ctrl,Shift),new("‹ "+UiLanguage.T("Canale","Channel"),38,18),new(UiLanguage.T("Canale","Channel")+" ›",40,18),new(UiLanguage.T("Cerca","Find"),75,Ctrl)]:
        !UiLanguage.Italian ? kind switch {
        DeskKind.Word=>wordEn,DeskKind.Excel=>excelEn,DeskKind.Slides=>slidesEn,DeskKind.Present=>presentEn,DeskKind.Pdf=>pdfEn,_=>[]
    } : kind switch {
        DeskKind.Word=>word,DeskKind.Excel=>excel,DeskKind.Slides=>slides,DeskKind.Present=>present,DeskKind.Pdf=>pdf,_=>[]
    };
    internal bool Send(int index,bool codex=false)
    {
        var list=Kind==DeskKind.Assistant?AssistantKeys.For(codex):KeysFor(Kind);
        if (Kind==DeskKind.Assistant && !Features.On(Mod.AI))return false;
        if ((uint)index>=list.Length || Window==0 || MusicServices.InCall || Read()!=this) return false;
        return Chord(list[index]);
    }
    internal static bool InsertEmoji(nint h,string value){
        if(h==0||value is not ("👍" or "❤️" or "😂" or "🔥")||Read().Kind==DeskKind.Game)return false;
        foreach(int key in new[]{1,2,16,17,18,91,92})if(GetAsyncKeyState(key)<0)return false;
        var strokes=value.SelectMany(c=>new[]{new Input{Type=1,Scan=c,Flags=4},new Input{Type=1,Scan=c,Flags=6}}).ToArray();
        return h==GetForegroundWindow() && Features.On(Mod.Emoji) && !MusicServices.InCall &&
            SendInput((uint)strokes.Length,strokes,Marshal.SizeOf<Input>())==strokes.Length;
    }
    internal bool Chord(Shortcut cmd){
        if(Window==0 || Window!=GetForegroundWindow() || MusicServices.InCall || Read().Kind==DeskKind.Game)return false;
        foreach(int key in new[]{1,2,16,17,18,91,92})if(GetAsyncKeyState(key)<0)return false;
        if(GetAsyncKeyState(cmd.Key)<0)return false;
        static Input Stroke(ushort key,bool up) => new(){Type=1,Key=key,Flags=(up?2u:0u)+(key is >=33 and <=40 or 91 ? 1u:0u)};
        Input[] strokes=cmd.Extra!=0 ?
            [Stroke(cmd.Modifier,false),Stroke(cmd.Extra,false),Stroke(cmd.Key,false),Stroke(cmd.Key,true),Stroke(cmd.Extra,true),Stroke(cmd.Modifier,true)] :
            cmd.Modifier==0 ? [Stroke(cmd.Key,false),Stroke(cmd.Key,true)] :
            [Stroke(cmd.Modifier,false),Stroke(cmd.Key,false),Stroke(cmd.Key,true),Stroke(cmd.Modifier,true)];
        return GetForegroundWindow()==Window && !MusicServices.InCall &&
            SendInput((uint)strokes.Length,strokes,Marshal.SizeOf<Input>())==strokes.Length;
    }
}

internal sealed class FocusTimer
{
    internal int Minutes {get; private set;}=25;
    internal bool Running {get; private set;}
    internal bool Started {get; private set;}
    long left=25*60000L, anchor;
    internal long Remaining(long now)=>Math.Max(0,left-(Running ? Math.Max(0,now-anchor) : 0));
    internal void Set(int minutes,long now,bool run)
    {
        Minutes=Math.Clamp(minutes,1,180);
        left=Minutes*60000L;
        anchor=now;
        Started=Running=run;
    }
    internal void Toggle(long now)
    {
        left=Remaining(now);
        if(left==0) {Set(Minutes,now,true);return;}
        anchor=now; Running=!Running; Started=true;
    }
    internal static string Clock(long milliseconds)
    {
        long seconds=(Math.Max(0,milliseconds)+999)/1000;
        return $"{seconds/60:00}:{seconds%60:00}";
    }
}
