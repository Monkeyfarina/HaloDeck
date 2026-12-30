using System.Text.Json;

internal enum Mod {
    Power,Health,Thermal,Battery,Network,Drivers,Recovery,
    Dock,Windows,Desktops,Files,Capture,Emoji,Clips,Browser,
    Island,Spectrum,Cinema,Discord,Output,Game,
    AI,Translate,Flow,Studio,Widgets,Charge,Themes,Connect,Plugins,Simulator,Updates
}

internal sealed record AddOn(Mod Id,int Group,string Icon,string Title,string It,string En,bool Default=true){
    internal string Description=>UiLanguage.T(It,En);
}
internal record SuitePrefs {
    public int Version {get;init;}=1;
    public uint Enabled {get;init;}=Features.Defaults;
    public int[] Order {get;init;}=[];
    public int Theme {get;init;}
    public int FlowTrigger {get;init;}
    public int FlowTarget {get;init;}=(int)Mod.Widgets;
    public int Warning {get;init;}=85;
    public int Zoom {get;init;}=100;
}
internal static class Features {
    internal const int Page=20;
    internal static readonly AddOn[] All=[
        new(Mod.Power,0,"\uE945","FarinaPower","Tre profili, con ritorno al piano originale.","Three profiles with a return to the original plan."),
        new(Mod.Health,0,"\uE95E","Mac Health","Salute batteria, memoria, GPU e dischi.","Battery health, memory, GPU and drives."),
        new(Mod.Thermal,0,"\uE9CA","Thermal Guardian","Avvisi locali sui sensori esposti da Windows.","Local alerts from available Windows thermal sensors.",false),
        new(Mod.Battery,0,"\uE83F","Battery Intelligence","Stima basata sul consumo durante l'uso.","Estimate based on observed discharge."),
        new(Mod.Network,0,"\uE701","Network Doctor","Stato rete, errori e latenza al router.","Link status, errors and latency to the router."),
        new(Mod.Drivers,0,"\uE950","Boot Camp Doctor","Controlla driver Apple e anomalie dei dispositivi.","Inspect Apple drivers and device issues."),
        new(Mod.Recovery,0,"\uE777","Recovery Center","Salva e ripristina le preferenze della suite.","Save and restore suite preferences."),
        new(Mod.Dock,1,"\uECA5","Smart Dock","Passa alle finestre aperte dalla Touch Bar.","Switch open windows from the Touch Bar."),
        new(Mod.Windows,1,"\uE8A7","Window Manager","Affianca, ingrandisci o sposta la finestra attiva.","Snap, maximize or move the active window."),
        new(Mod.Desktops,1,"\uE7F4","Desktop Switcher","Cambia scrivania o apri Visualizzazione attività.","Switch desktops or open Task View."),
        new(Mod.Files,1,"\uE8B7","Quick Files","Cartelle e download recenti, solo su richiesta.","Folders and recent downloads, on demand.",false),
        new(Mod.Capture,1,"\uE722","Screenshot Studio","Cattura, registra e annota con Windows.","Capture, record and annotate with Windows.",false),
        new(Mod.Emoji,1,"\uE76E","Emoji Bar","Emoji, GIF e simboli nel campo attivo.","Emoji, GIFs and symbols in the active field."),
        new(Mod.Clips,1,"\uE77F","Clipboard","Apri la cronologia protetta da Windows.","Open the Windows clipboard picker.",false),
        new(Mod.Browser,1,"\uE774","Browser Mode","Schede, segnalibri e navigazione contestuale.","Contextual tabs, bookmarks and navigation."),
        new(Mod.Island,2,"\uE7F4","Dynamic Island","Avvisi brevi su Home per audio e batteria.","Short audio and battery notices on Home."),
        new(Mod.Spectrum,2,"\uE9D9","Sound Visualizer","Spettro dell'uscita audio solo a pagina aperta.","Output spectrum only while viewing the page.",false),
        new(Mod.Cinema,2,"\uE714","Cinema Mode","Riduci la luce della barra durante i video.","Dim the bar while watching video.",false),
        new(Mod.Discord,2,"\uE8F2","Discord Mode","Microfono, audio e navigazione in Discord.","Mic, audio and navigation in Discord.",false),
        new(Mod.Output,2,"\uE767","Audio Switch","Scegli l'uscita audio e apri il mixer.","Choose an audio output and open the mixer."),
        new(Mod.Game,2,"\uE7FC","Gaming Mode","Tempo di gioco, carico, batteria e mixer.","Session time, load, battery and mixer."),
        new(Mod.AI,3,"\uE945","AI Pro","ChatGPT, Codex e modelli di prompt modificabili.","ChatGPT, Codex and editable prompt templates."),
        new(Mod.Translate,3,"\uE8C1","Touch Bar Translator","Rivedi il testo e scegli la lingua prima di tradurre.","Review text and pick a language before translation.",false),
        new(Mod.Flow,3,"\uE8AB","FarinaFlow","Apri una pagina al cambio di contesto.","Show a page when your context changes.",false),
        new(Mod.Studio,4,"\uE790","FarinaStudio","Trascina le funzioni per comporre la tua barra.","Drag tools into your own bar layout."),
        new(Mod.Widgets,4,"\uE787","Touch Bar Widgets","Ora, batteria, data, focus e meteo di Windows.","Time, battery, date, focus and Windows weather."),
        new(Mod.Charge,4,"\uE945","Charging Animation","Animazione al collegamento dell'alimentatore.","Animate when external power connects."),
        new(Mod.Themes,4,"\uE790","Adaptive Themes","Colori per app o accento di Windows.","App colors or Windows accent.",false),
        new(Mod.Connect,5,"\uE8EA","FarinaConnect","Telecomando temporaneo per la rete locale.","Temporary remote for your local network.",false),
        new(Mod.Plugins,5,"\uE74C","Plugin SDK","Pagine JSON locali con azioni consentite.","Local JSON pages with permitted commands.",false),
        new(Mod.Simulator,5,"\uE7F4","Touch Bar Simulator","Barra virtuale regolabile su Windows.","Adjustable virtual bar on Windows."),
        new(Mod.Updates,5,"\uE895","Auto Update","Avvisa delle release GitHub e verifica il pacchetto.","Check GitHub releases and verify the package.",false)
    ];
    internal static bool SafeFlow(Mod id)=>id is Mod.Widgets or Mod.Health or Mod.Battery or Mod.Windows or Mod.Desktops or Mod.Output or Mod.AI or Mod.Emoji;
    internal static uint Bit(Mod id)=>(uint)id<32?1u<<(int)id:0;
    internal static readonly uint Defaults=All.Where(x=>x.Default).Aggregate(0u,(m,f)=>m|Bit(f.Id));
    static volatile SuitePrefs current=new();
    internal static SuitePrefs Settings=>current;
    internal static bool On(Mod id)=>(current.Enabled&Bit(id))!=0;
    internal static AddOn Get(Mod id)=>All[(int)id];
    static readonly Mod[] favorites=[Mod.Dock,Mod.Windows,Mod.Desktops,Mod.Widgets,Mod.Output,Mod.Browser,Mod.AI,Mod.Game,Mod.Emoji,Mod.Studio];
    internal static IEnumerable<Mod> Layout(SuitePrefs s)=>s.Order.Where(i=>(uint)i<32)
        .Select(i=>(Mod)i).Concat(favorites).Concat(All.Select(a=>a.Id)).Distinct().Where(id=>(s.Enabled&Bit(id))!=0);
    internal static SuitePrefs Read(string file){
        if(new FileInfo(file).Length>8192)throw new InvalidDataException();
        var p=JsonSerializer.Deserialize<SuitePrefs>(File.ReadAllText(file));
        if(p==null || p.Version!=1 || p.Order==null || p.Order.Length>32 ||
            p.Order.Any(i=>(uint)i>=32) || p.Order.Distinct().Count()!=p.Order.Length ||
            p.Theme is <0 or >4 || p.Warning is <55 or >100 || p.Zoom is <75 or >150 ||
            !SafeFlow((Mod)p.FlowTarget) || (uint)p.FlowTrigger>5)throw new InvalidDataException();
        return p;
    }
    const string file="suite-v1.json";
    static readonly object gate=new();
    internal static void Load(){
        try{current=File.Exists(file)?Read(file):new();}catch{current=new();}
    }
    internal static void Atomic(string target,string value){
        string temp=target+"."+Guid.NewGuid().ToString("N")+".tmp";
        try{File.WriteAllText(temp,value);File.Move(temp,target,true);}
        finally{if(File.Exists(temp))File.Delete(temp);}
    }
    internal static void Save(SuitePrefs value){
        lock(gate){
            string temp=file+"."+Guid.NewGuid().ToString("N")+".tmp";
            try{
                File.WriteAllText(temp,JsonSerializer.Serialize(value));
                var checkedValue=Read(temp);
                if(File.Exists(file))File.Replace(temp,file,file+".bak");
                else File.Move(temp,file);
                current=checkedValue;
            }finally{if(File.Exists(temp))File.Delete(temp);}
        }
    }
    internal static Action<Mod?>? Center;
    internal static Action<Mod,string>? Execute;
    internal static Action<Action>? OnUi;
    internal static volatile ModInfo Readings=new("—","—","—");
    internal sealed record ModInfo(string Battery,string Thermal,string Ram);
    internal static void Run(Mod id,string command=""){
        if(!On(id) || MusicServices.InCall)return;
        OnUi?.Invoke(()=>{if(On(id) && !MusicServices.InCall)Execute?.Invoke(id,command);});
    }
    internal static void Manage(Mod? id=null)=>OnUi?.Invoke(()=>Center?.Invoke(id));
    internal static volatile string Message="";
    internal static long Until;
    internal static void Toast(string text,int duration=2300){
        Message=text;Interlocked.Exchange(ref Until,Environment.TickCount64+duration);
    }
}
