using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Diagnostics;
using RepeatMode=Windows.Media.MediaPlaybackAutoRepeatMode;
partial class FarinaBook
{
    long musicTick;
    string musicState="";
    Track? coverTrack;
    BitmapImage? musicImage;
    void RefreshMusic(){
        if(!IsVisible || page is not (0 or 12 or 13 or 15) || popup>0 || dragging || writing || Mouse.Captured!=null ||
           Mouse.LeftButton==MouseButtonState.Pressed || Environment.TickCount64<musicTick)return;
        if(page!=0 && Meeting.Current!=null){Navigate(10);return;}
        musicTick=Environment.TickCount64+800;
        if(page==15){
            var route=Earbuds.Route;
            var now=Environment.TickCount64;
            var link=PodsLink.Shared;
            if(!testing)link.Refresh(route,now,()=>listeningOpen);
            string state=$"{route.Endpoint}/{route.Pods}/{link.Current(route,now)}/{link.Unavailable(route,now)}/{link.Busy}/{MusicServices.InCall}";
            if(state!=musicState){musicState=state;Draw();}
            return;
        }
        var player=MusicServices.Shared;
        var t=player.Current;
        if(page==0){
            var side=t.Music && !MusicServices.InCall?"music"+t.Id:"idle";
            if(musicState!=side){musicState=side;Draw();}
            return;
        }
        var key=page==12?$"{t.Id}/{t.Playing}/{(int)t.Now}/{t.Allowed}/{t.Shuffle}/{t.Repeat}/{player.Countdown}/{player.Sessions.Length}/{player.Pinned!=null}/{player.Denied>Environment.TickCount64}/{player.Rejected>Environment.TickCount64}/{Earbuds.Route.Pods}":
            $"{Earbuds.Route}/{NearbyPods.State}/{NearbyPods.Values}/{SpotifyPresets.State}/{SpotifyPresets.Enabled}";
        if(key!=musicState){musicState=key;Draw();}
    }
    void SetCover(Canvas tile,Track t,int margin,int size)
    {
        var p=MusicServices.Shared;
        if(!t.Same(coverTrack) || musicImage==null){
            musicImage=null;coverTrack=t;
            try{
                lock(p.Gate){
                    if(!testing && p.Art!=null && p.Current.Same(t)){
                        using var data=new System.IO.MemoryStream();
                        p.Art.Save(data,System.Drawing.Imaging.ImageFormat.Png);
                        data.Position=0;
                        var img=new BitmapImage();
                        img.BeginInit();img.CacheOption=BitmapCacheOption.OnLoad;img.StreamSource=data;img.EndInit();img.Freeze();musicImage=img;
                    }
                }
            }catch{}
        }
        if(musicImage!=null)((Border)tile.Parent).Background=new ImageBrush(musicImage){Stretch=Stretch.UniformToFill};
        else Text(tile,"\uE8D6",margin,margin,size,dark?"54E597":"13734F",false,0,true);
    }
    void MusicPanel()
    {
        var p=MusicServices.Shared;
        var t=testing?MusicDeck.Sample:p.Current;
        bool active=(testing || t.Source!=null) && !MusicServices.InCall;
        var box=Box(root,14,ry,328,184,9,C(card),true);
        var tile=Box(box,13,13,53,53,7,C(dark?"174230":"E2F8EE"));
        SetCover(tile,active?t:Track.Empty,13,26);
        string title=!active?MusicServices.InCall?T("Riunione attiva","Meeting active"):T("Apri Spotify","Open Spotify"):t.Name==""?t.Service:t.Name;
        Text(box,title,78,15,15,ink,true,232);
        string info=active?t.Service+(t.Artist!=""?"  ·  "+t.Artist:""):T("Scegli un servizio","Pick a music service");
        if(p.Denied>Environment.TickCount64 || p.Rejected>Environment.TickCount64)info=T("Comando non disponibile","Command unavailable");
        Text(box,info,78,40,13,sub,false,231);
        if(!active && !MusicServices.InCall)Click(tile,()=>MusicServices.Open(0),"Spotify");
        if(t.End>t.Start && t.Seek && active){
            int duration=(int)Math.Clamp(t.End-t.Start,1,359999);
            Slide(box,12,71,302,30,(int)(t.Now-t.Start),0,duration,n=>{if(!MusicServices.InCall)_=p.SeekTo(t,t.Start+n);},false,T("Posizione","Position"),"music",0,98);
            Text(box,MusicServices.Time(duration),256,98,12,sub,false,54).TextAlignment=TextAlignment.Right;
        }else Text(box,active?T("Riproduzione in diretta","Live playback"):T("Controlli disponibili durante l’ascolto","Controls appear during playback"),15,82,13,sub,false,290);
        void Key(int i,Controls command,string glyph,string label,bool selected=false){
            bool ok=active && (t.Allowed&command)!=0;
            var b=Box(box,13+i*61,124,54,45,9,C(i==2?accent:dark?"424242":"F2F4F7"));
            Text(b,glyph,16,11,22,i==2?(dark?"151515":"FFFFFF"):selected?accent:ink,false,0,true);
            if(ok){Hot(b);Click(b,()=>p.Send(t,command),label);}
            else ((Border)b.Parent).Opacity=.37;
        }
        Key(0,Controls.Shuffle,"\uE8B1",T("Casuale","Shuffle"),t.Shuffle);
        Key(1,Controls.Prev,"\uE892",T("Precedente","Previous"));
        Key(2,Controls.Toggle,t.Playing?"\uE769":"\uE768",t.Playing?T("Pausa","Pause"):T("Riproduci","Play"));
        Key(3,Controls.Next,"\uE893",T("Successivo","Next"));
        Key(4,Controls.Repeat,t.Repeat==RepeatMode.Track?"\uE8ED":"\uE8EE",T("Ripeti","Repeat"),t.Repeat!=RepeatMode.None);
        ry+=192;
        if(p.Sessions.Length>1 || p.Pinned!=null){
            Row(T("Cambia lettore","Switch player"),t.Service,()=>p.Cycle(t));
            if(p.Pinned!=null)Row(T("Selezione lettore","Player selection"),T("Torna ad auto","Resume auto"),()=>{p.Pinned=null;Draw();});
        }
        Row(labels[14],T("Apri","Open"),()=>Navigate(14));
        Row(labels[13],Earbuds.Route.Pods?"AirPods":T("Audio","Audio"),()=>{if(!testing)NearbyPods.Open();Navigate(13);});
        if(active || p.Countdown!=""){
            var r=Box(root,14,ry,328,50,5,C(card),true);
            string clock=p.Countdown;
            Text(r,clock==""?T("Pausa tra","Pause after"):clock,12,15,13,ink,true,98);
            int i=0;
            foreach(int n in new[]{15,30,60,0}){
                var b=Box(r,112+52*i++,8,46,33,5,C(dark?"464646":"F1F4F8"));
                Text(b,n==0?"Off":n+"′",0,7,13,accent,true,46).TextAlignment=TextAlignment.Center;
                Click(b,()=>{if(n==0||p.Current.Same(t))p.Sleep(n);Draw();},n==0?"Off":n+" min");
            }
            ry+=58;
        }
        if(!MusicServices.InCall && (testing || live || HaloEngine.DesktopOpen))
            Row("Touch Bar",T("Mostra musica","Show music"),()=>DeskTools.Request(MusicDeck.Now));
        Toggle(T("Musica automatica sulla barra","Automatic music page"),MusicServices.Automatic,()=>{MusicServices.Automatic=!MusicServices.Automatic;MusicServices.SaveOptions();Draw();});
    }
    void OutputPanel(){
        var d=testing?new OutputInfo("AirPods Pro",true,false,48,false,2,48000):Earbuds.Route;
        var box=Box(root,14,ry,328,78,7,C(card),true);
        Text(box,"\uE7F6",14,24,28,d.Pods?accent:sub,false,0,true);
        Text(box,d.Title,56,13,14,ink,true,252);
        Text(box,d.Format+(d.Muted?T("  ·  Muto","  ·  Muted"):""),56,40,13,sub,false,252);
        ry+=86;
        Range(T("Volume uscita","Output volume"),d.Volume,0,100,n=>Earbuds.SetVolume(d,n));
        var b=Box(root,14,ry,328,98,7,C(card),true);
        var levels=NearbyPods.Values;
        string[] names=[T("Sinistra","Left"),T("Destra","Right"),T("Custodia","Case")];
        string[] values=[levels?.L??"—",levels?.R??"—",levels?.Box??"—"];
        for(int i=0;i<3;i++){
            Text(b,names[i],i*108,9,12,sub,false,108).TextAlignment=TextAlignment.Center;
            Text(b,values[i],i*108,28,18,ink,true,108).TextAlignment=TextAlignment.Center;
        }
        Text(b,NearbyPods.State,13,66,13,sub,false,190);
        if(!MusicServices.InCall){
            var scan=Box(b,204,58,108,32,5,C(dark?"484848":"F2F4F8"));
            Text(scan,T("Aggiorna","Refresh"),0,6,13,accent,true,108).TextAlignment=TextAlignment.Center;
            Click(scan,NearbyPods.Scan,T("Cerca AirPods Pro 2 vicine per 8 secondi","Look for nearby AirPods Pro 2 for 8 seconds"));
        }
        ry+=106;
        Text(root,T("Stima BLE · avvicina la custodia aperta.","BLE estimate · bring the open case close."),17,ry,12,sub,false,325);ry+=23;
        if(d.Pods && !MusicServices.InCall)
            Row(T("Ascolto AirPods","AirPods listening"),T("Rumore e voce","Noise & voice"),()=>Navigate(15));
        Text(root,d.InputPods?T("Per lo stereo usa il microfono del Mac.","For stereo, use the Mac microphone."):T("Win + Ctrl + V cambia l’uscita audio.","Win + Ctrl + V switches audio output."),17,ry,12,sub,false,325);ry+=29;
        Toggle(T("Pausa se esci dalle AirPods","Pause when leaving AirPods"),Earbuds.PauseOnExit,()=>{Earbuds.PauseOnExit=!Earbuds.PauseOnExit;MusicServices.SaveOptions();Draw();});
        Toggle(T("Preset automatico Spotify","Spotify auto EQ"),SpotifyPresets.Enabled,()=>{SpotifyPresets.Enable(!SpotifyPresets.Enabled);Draw();});
        if(SpotifyPresets.Enabled){
            var target=PresetRoute.Choose(d);
            Row(target==""?T("Altra uscita","Other output"):target,SpotifyPresets.Status(en),SpotifyPresets.State=="error"?SpotifyPresets.Retry:null);
        }
        if(!MusicServices.InCall && (testing || live || HaloEngine.DesktopOpen))
            Row("Touch Bar",T("Mostra AirPods","Show AirPods"),()=>DeskTools.Request(MusicDeck.Ears));
    }
    volatile bool listeningOpen;
    void ListeningPanel(){
        var output=testing?new OutputInfo("AirPods Pro",true,false,48,false,2,48000){Endpoint="preview"}:Earbuds.Route;
        var link=PodsLink.Shared;
        long now=Environment.TickCount64;
        bool usable=HomeBar.UsePods(output,MusicServices.InCall);
        if(usable && !testing)link.Refresh(output,now,()=>listeningOpen);
        var state=usable?link.Current(output,now):null;
        bool waiting=link.Busy || (usable && state==null && !testing && !link.Unavailable(output,now));
        string status=!usable?T("Non attivo","Inactive"):waiting?T("Verifica…","Checking…"):
            state==null?T("Non disponibile","Unavailable"):T("Connesso","Connected");
        Row("NTPods",status);
        void Option(int id,string title){
            bool on=id==5?state?.Voice==true:id==6?state?.Personal==true:state?.Mode==id;
            string label=state==null?"—":on?T("Attivo","On"):id==1 && !state.Off?T("Bloccato","Locked"):T("Off","Off");
            bool enabled=!waiting && state?.Command(id)!=null;
            Row(title,label,enabled?()=> {
                if(!listeningOpen || MusicServices.InCall || Earbuds.Route.Endpoint!=output.Endpoint ||
                    link.Current(output,Environment.TickCount64)!=state)return;
                link.Request(output,id,state,()=>listeningOpen);
                Draw();
            }:null);
        }
        foreach(int id in new[]{2,3,4,1})Option(id,PodsPanel.Mode(id));
        Option(5,T("Conversazione","Conversation"));
        Option(6,T("Volume personale","Personal volume"));
        string help=!usable?T("Seleziona AirPods Pro come uscita.","Select AirPods Pro as your output."):
            state==null?T("Senza NTPods usa lo stelo per il rumore.","Without NTPods use the stem for noise control."):
            T("Stato indicato dal servizio NTPods.","Status reported by the NTPods service.");
        Text(root,help,16,ry+5,12,sub,false,324);ry+=32;
    }
    void ServicesPanel(){
        for(int i=0;i<MusicServices.Catalog.Length;i++){
            int n=i;
            Row(MusicServices.Catalog[n].Name,i==0?T("Apri","Open"):"Web",()=>MusicServices.Open(n));
        }
    }
}
