using System;
using System.IO;
using System.Linq;
using System.Diagnostics;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using static UiLanguage;
using IO=System.IO.Path;

internal sealed partial class FeatureCenter
{
    void Buttons(params (string title,Action go)[] actions){
        var wrap=new WrapPanel{Margin=new(0,8,0,2)};body.Children.Add(wrap);
        foreach(var a in actions)wrap.Children.Add(ActionButton(a.title,a.go));
    }
    void Options(string title,string[] values,int chosen,Action<int> change){
        Section(title);
        var box=new ComboBox{ItemsSource=values,SelectedIndex=chosen,MinWidth=215,Padding=new(10,6,10,6),
            HorizontalAlignment=HorizontalAlignment.Left,FontSize=14};
        System.Windows.Automation.AutomationProperties.SetName(box,title);
        box.SelectionChanged+=(_,_)=>{if(box.SelectedIndex>=0 && current.HasValue && Features.On(current.Value))change(box.SelectedIndex);};
        body.Children.Add(box);
    }
    TextBox Editor(string value,int length=2000){
        var edit=new TextBox{Text=value,AcceptsReturn=true,TextWrapping=TextWrapping.Wrap,Height=100,
            Background=Paper,Foreground=Ink,CaretBrush=Ink,Padding=new(10),BorderBrush=Line,FontSize=14,
            MaxLength=length,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
        body.Children.Add(edit);return edit;
    }
    TextBlock? results;
    static readonly string[] profiles=["eco","mid","stock"];
    static string Profile(string mode)=>mode=="eco"?"Desktop":mode=="mid"?T("Bilanciato","Balanced"):"Gaming";
    void Detail(Mod id){
        var p=Features.Settings;
        bool virtualOnly=!HaloEngine.Physical && !HaloEngine.DesktopOpen;
        var start=ActionButton(virtualOnly?T("Apri barra virtuale","Open virtual bar"):T("Mostra sulla Touch Bar","Show on Touch Bar"),()=>{
            if(MusicServices.InCall){Status(T("Riunione in corso.","In a meeting."));return;}
            if(virtualOnly){
                if(!Features.On(Mod.Simulator)){Visit(Mod.Simulator);return;}
                HaloEngine.OpenDesktop("",false);
            }
            DeskTools.ShowFeature(id);WindowState=WindowState.Minimized;
        },true);
        start.HorizontalAlignment=HorizontalAlignment.Left;start.Margin=new(0,10,0,5);
        if(id is not (Mod.Connect or Mod.Studio or Mod.Simulator or Mod.Flow or Mod.Themes))body.Children.Add(start);
        results=Paragraph("");
        void Tip(string it,string en)=>body.Children.Add(Paragraph(T(it,en)));
        void Trigger(string command)=>Execute(id,command);
        switch(id){
            case Mod.Power:
                Tip("Desktop limita lo stato massimo CPU al 55% a batteria e 75% in carica. Bilanciato usa 80% e 100%. Gaming ripristina il piano originale. Sono limiti Windows, non watt misurati.",
                    "Desktop caps maximum CPU state at 55% on battery and 75% on AC. Balanced uses 80% and 100%. Gaming restores your original plan. These are Windows limits, not measured watts.");
                Buttons(profiles.Select(m=>(Profile(m),(Action)(()=>Trigger(m)))).ToArray());
                if(Energy.Owned)Tip("Per disattivare FarinaPower torna a Gaming.","Return to Gaming before disabling FarinaPower.");
                break;
            case Mod.Health:case Mod.Battery:case Mod.Thermal:case Mod.Network:case Mod.Drivers:
                if(id==Mod.Battery)Tip("La stima locale richiede almeno due minuti e due punti di scarica. Nel frattempo usiamo la stima di Windows, quando disponibile.","Local estimates need two minutes and two percentage points of discharge. Windows estimates are used while waiting, when available.");
                if(id==Mod.Thermal){
                    Tip("La zona termica ACPI può essere diversa dalla CPU. Se il firmware non la espone, non ci saranno avvisi. Nessun controllo delle ventole.","An ACPI zone can differ from the CPU. Alerts require a firmware sensor. Fans remain unchanged.");
                    Options(T("Avviso sulla Home","Home alert"),["70 °C","75 °C","80 °C","85 °C","90 °C","95 °C"],(p.Warning-70)/5,i=>Save(p with{Warning=70+5*i}));
                }
                Buttons((T("Controlla ora","Check now"),()=>Trigger("inspect")));
                if(id==Mod.Network)Buttons(("Ping router",()=>Trigger("ping")));
                break;
            case Mod.Recovery:
                Tip("Salva solo interruttori, ordine e configurazione delle funzioni. Esclude preferiti, cronologia e file personali.","Backs up switches, layout and module settings only. Favorites, history and personal files are excluded.");
                Buttons((T("Crea backup","Create backup"),()=>Trigger("backup")),(T("Ripristina…","Restore…"),()=>Trigger("restore")));
                break;
            case Mod.Studio:Studio();break;
            case Mod.Themes:
                Options(T("Accento della barra","Touch Bar accent"),[T("Segui app","Follow app"),"Windows",T("Menta","Mint"),T("Iris","Iris"),T("Ambra","Amber")],p.Theme,i=>Save(p with{Theme=i}));
                break;
            case Mod.Flow:
                Options(T("Quando","When"),["ChatGPT / Codex",T("Gioco","Game"),"Office / PDF","Browser",T("Collego l'alimentatore","Plug in"),T("Passo a batteria","Switch to battery")],p.FlowTrigger,i=>Save(p with{FlowTrigger=i}));
                var targets=Features.All.Where(f=>Features.SafeFlow(f.Id)).ToArray();
                Options(T("Mostra","Show"),targets.Select(x=>x.Title).ToArray(),Array.FindIndex(targets,x=>(int)x.Id==p.FlowTarget),i=>Save(p with{FlowTarget=(int)targets[i].Id}));
                Tip("La pagina scelta deve essere attiva. Le riunioni hanno sempre priorità.","The chosen page must be enabled. Meetings always take priority.");
                break;
            case Mod.Simulator:
                if(HaloEngine.Physical)Tip("La barra fisica è già attiva. Qui vedi le tue pagine in miniatura. Lo zoom si applica alla barra virtuale su PC.","Your hardware bar is active. The preview below uses demo data. Zoom applies to virtual bars on PC.");
                else Buttons((HaloEngine.DesktopOpen?T("Chiudi barra","Close bar"):T("Apri barra","Open bar"),()=>{
                    if(HaloEngine.DesktopOpen)HaloEngine.CloseDesktop();else HaloEngine.OpenDesktop("",false);
                    Visit(id);
                }));
                Options("Zoom",["75%","100%","125%","150%"],(p.Zoom-75)/25,i=>Save(p with{Zoom=75+25*i}));
                PreviewStrip();break;
            case Mod.AI:
                Tip("I modelli restano qui finché scegli Copia. Incolla e invia tu nell'app.","Templates stay here until you choose Copy. Paste and send in the app yourself.");
                Buttons(("ChatGPT",()=>Quick(id,"chat")),("Codex",()=>Quick(id,"code")));
                var template=Editor(T("Riassumi in cinque punti e proponi le prossime azioni.","Summarize in five points and suggest next steps."));
                prompt=template;
                Buttons((T("Sintesi","Summary"),()=>Trigger("summary")),(T("Revisione","Review"),()=>Trigger("review")),(T("Copia","Copy"),()=>Copy(template.Text)));break;
            case Mod.Translate:
                Tip("Scrivi o incolla qui. Il pulsante copia il testo e apre Google Traduttore. Sarai tu a incollarlo sul sito.","Type or paste here. The button copies your text and opens Google Translate. You decide whether to paste it on the site.");
                var edit=Editor("");var languages=new[]{"it","en","fr","de","es","pt","ja"};
                string language=Italian?"en":"it";
                Options(T("Lingua di destinazione","Translate to"),["Italiano","English","Français","Deutsch","Español","Português","日本語"],Italian?1:0,i=>language=languages[i]);
                Buttons((T("Copia e apri il sito","Copy and open website"),()=>{if(Copy(edit.Text))Web("https://translate.google.com/?sl=auto&tl="+language+"&op=translate");}));
                break;
            case Mod.Plugins:
                Tip("Crea fino a 20 collegamenti. Sono ammesse solo pagine locali già abilitate. Non vengono eseguiti programmi.","Create up to 20 links. Only enabled local pages are allowed. No programs are executed.");
                body.Children.Add(Paragraph(string.Join("   ·   ",Features.All.Where(x=>Features.SafeFlow(x.Id)).Select(x=>x.Id))));
                string json=AddOnPages.Example;
                try{var file=new FileInfo(AddOnPages.FileName);if(file.Exists && file.Length<=8192 && !file.Attributes.HasFlag(FileAttributes.ReparsePoint))json=File.ReadAllText(file.FullName);}catch{}
                var source=Editor(json,8192);
                Buttons((T("Controlla e salva","Validate and save"),()=>{
                    try{var items=AddOnPages.Parse(source.Text);Features.Atomic(AddOnPages.FileName,source.Text);Status(T("Pagine disponibili  ·  ","Available pages  ·  ")+items.Length);}
                    catch{Status(T("Controlla il formato JSON, i nomi e le pagine.","Check JSON, labels and page names."));}
                }));break;
            case Mod.Updates:
                Tip("Controllo giornaliero su GitHub quando FarinaBook è aperto. Verifica gli installer con il checksum pubblicato. Installazione manuale.","Checks GitHub daily while FarinaBook is running. Compares installers with the published checksum. Installation remains manual.");
                Buttons((T("Controlla","Check"),()=>Trigger("check")),(T("Verifica installer…","Check installer…"),()=>Trigger("verify")),("GitHub",()=>Web(ReleaseCheck.Page)));
                results.Text=ReleaseCheck.Message;break;
            case Mod.Connect:
                Tip("Solo su una rete privata di cui ti fidi. Connessione HTTP locale non cifrata per 5 minuti. Chi ha il codice può controllare la musica. Non creare eccezioni firewall.","Use only on a trusted private network. Local, unencrypted HTTP for 5 minutes. Anyone with the code can control music. Do not add firewall exceptions.");
                Buttons((T("Avvia per 5 minuti","Start for 5 minutes"),()=>Trigger("remote")),(T("Interrompi","Stop"),()=>{Remote.Stop();results.Text="";}));break;
            case Mod.Island:case Mod.Charge:
                Tip("Solo in Home, senza coprire i comandi di una riunione. Il primo tocco chiude l'avviso.","On Home only. Meeting controls stay visible. The first tap dismisses the notice.");
                Buttons((T("Prova in Home","Preview on Home"),()=>{if(!MusicServices.InCall){if(id==Mod.Charge)SurfaceEffects.Charging();else SurfaceEffects.Note("FarinaBook  ·  "+DateTime.Now.ToString("HH:mm"));}}));break;
            case Mod.Spectrum:Tip("Analisi temporanea dell'uscita audio solo a pagina aperta. Nessun file audio, microfono o trasmissione.","Temporary analysis of audio output only with this page open. No audio files, microphone or transmission.");break;
            case Mod.Dock:Tip("Le schede usano solo il nome dell'app. I titoli delle finestre non vengono salvati.","Cards use only app names. Window titles are never stored.");break;
            case Mod.Files:Tip("Più recente seleziona il file in Download senza eseguirlo.","Most recent selects the item in Downloads without running it.");break;
            case Mod.Game:Tip("Il timer parte con un gioco riconosciuto o con Sessione. Nessun comando inviato ai giochi.","Session timing starts with recognized games or via Session. No game controls are sent.");break;
            case Mod.Browser:case Mod.Discord:Tip("I comandi richiedono la finestra corretta in primo piano e le scorciatoie predefinite.","Requires the matching foreground window and default keyboard shortcuts.");break;
            case Mod.Clips:Tip("Win + V apre il pannello di Windows. FarinaBook non legge gli appunti.","Win + V opens the Windows picker. FarinaBook does not read clipboard contents.");break;
            default:
                var labels=FeatureActions.Items(id).Select(a=>a.Title).ToArray();
                if(labels.Length>0)body.Children.Add(Paragraph(string.Join("    ·    ",labels)));break;
        }
        body.Children.Add(results);
    }
    TextBox? prompt;
    bool Copy(string text){
        if(string.IsNullOrWhiteSpace(text))return false;
        Clipboard.SetText(text);Status(T("Copiato.","Copied."));return true;
    }
    static void Web(string url)=>Process.Start(new ProcessStartInfo(url){UseShellExecute=true});
    void Studio(){
        var order=Features.Layout(Features.Settings).ToArray();
        body.Children.Add(Paragraph(T("Trascina la maniglia o usa le frecce. Ogni pagina contiene cinque schede.","Drag a handle or use arrows. Each page holds five cards.")));
        void Move(int from,int to){
            if(from==to || from<0 || to<0 || from>=order.Length || to>=order.Length)return;
            var list=order.ToList();list.RemoveAt(from);list.Insert(to,order[from]);
            Save(Features.Settings with{Order=list.Select(m=>(int)m).ToArray()});
        }
        int dragging=-1;
        foreach(var (id,i) in order.Select((v,i)=>(v,i))){
            if(i%5==0)Section(T("Pagina ","Page ")+(i/5+1));
            var row=new DockPanel{Margin=new(6,5,6,5)};
            var handle=Label("\uE700",16,Accent,false,true);handle.Margin=new(10,0,15,0);handle.Cursor=Cursors.SizeAll;
            Point? down=null;
            handle.MouseLeftButtonDown+=(_,e)=>down=e.GetPosition(handle);
            handle.MouseMove+=(_,e)=>{
                if(e.LeftButton!=MouseButtonState.Pressed){down=null;return;}
                if(down is not {} p || (e.GetPosition(handle)-p).Length<6)return;
                down=null;
                try{dragging=i;DragDrop.DoDragDrop(handle,new DataObject("FarinaBook.Module",i.ToString()),DragDropEffects.Move);}catch{}finally{dragging=-1;}
            };
            Dock(row,handle,System.Windows.Controls.Dock.Left);
            foreach(var delta in new[]{1,-1}){
                var arrow=ActionButton(delta>0?"↓":"↑",()=>Move(i,i+delta));arrow.Margin=new(2,0,2,0);
                arrow.IsEnabled=i+delta>=0 && i+delta<order.Length;arrow.Opacity=arrow.IsEnabled?1:.32;
                arrow.ToolTip=delta>0?T("Sposta giù","Move down"):T("Sposta su","Move up");Dock(row,arrow,System.Windows.Controls.Dock.Right);
            }
            row.Children.Add(Label(Features.Get(id).Title,14,Ink,true));
            var item=Box(row,Paper);item.Margin=new(0,1,0,2);item.AllowDrop=true;
            item.DragOver+=(_,e)=>{e.Handled=true;e.Effects=dragging>=0 && e.Data.GetDataPresent("FarinaBook.Module",false)?DragDropEffects.Move:DragDropEffects.None;if(e.Effects!=DragDropEffects.None)item.Background=Tint;};
            item.DragLeave+=(_,_)=>item.Background=Paper;
            item.Drop+=(_,e)=>{item.Background=Paper;if(dragging>=0 && e.Data.GetDataPresent("FarinaBook.Module",false))Move(dragging,i);};
            body.Children.Add(item);
        }
        Buttons((T("Ordine iniziale","Reset order"),()=>Save(Features.Settings with{Order=[]})));
    }
}
