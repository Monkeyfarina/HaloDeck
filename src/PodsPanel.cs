using System.Drawing.Drawing2D;
using WindowsTouchBar.Events;

// Each view stays within the headphones page. The left edge always backs out.
internal sealed class PodsPanel
{
    internal enum Tab { Main, Listening, Audio, Battery }
    internal static readonly int[] Main=[0,110,361,645,925,1205,1440,1880,2008];
    static readonly int[] Modes=[0,110,345,555,795,1060,1340,1665,2008];
    static readonly int[] Power=[0,110,415,795,1175,1555,2008];
    static readonly int[] Audio=[0,110,450,785,1100,1260,1440,1880,2008];
    static readonly int[] ModesByKey=[0,0,1,3,4,2,5,6];
    static string T(string it,string en)=>UiLanguage.T(it,en);
    internal static int[] Edges(Tab view)=>view switch{Tab.Listening=>Modes, Tab.Audio=>Audio,Tab.Battery=>Power,_=>Main};
    internal static int Hit(Tab tab,int x){
        if(x<0 || x>=2008)return -1;
        var edge=Edges(tab);
        for(int i=1;i<edge.Length;i++)if(x<edge[i])return i-1;
        return -1;
    }
    readonly PodsLink link=PodsLink.Shared;
    Tab tab;
    MenuSwipe menuSwipe;
    int pressed=-1;
    long down,noticeUntil;
    int generation;
    OutputInfo seen=OutputInfo.Empty;
    PodsState? seenState;
    float preview;
    string notice="";
    internal bool Touching=>pressed>=0;
    internal void Cancel(){pressed=-1;seen=OutputInfo.Empty;seenState=null;}
    internal void Close(){Cancel();Interlocked.Increment(ref generation);tab=Tab.Main;notice="";}
    internal void Open(){
        Close();
        NearbyPods.Open();
    }
    internal void Expire(long now){if(pressed>=0 && now-down>8000)Cancel();}
    void Tip(string s,long now){notice=s;noticeUntil=now+4300;}
    bool Active(int epoch)=>epoch==Volatile.Read(ref generation);
    internal int Touch(int x,TouchEventType type,long now,Sound sound){
        const int stay=MusicDeck.Ears;
        int key=Hit(tab,x);
        var d=Earbuds.Route;
        if(type==TouchEventType.TouchDown){
            menuSwipe.Begin(x);
            pressed=key;down=now;seen=d;seenState=link.Current(d,now);
        }
        if(key<0 || pressed<0 || now-down>8000 || MusicServices.InCall ||
            (pressed!=0 && (seen.Endpoint!=d.Endpoint || seen.Pods!=d.Pods))){Cancel();return stay;}
        bool slider=pressed==6 && tab is Tab.Main or Tab.Audio;
        if(slider && key!=pressed){Cancel();return stay;}
        if(!slider && menuSwipe.Consume(x,2008,key!=pressed,type,out bool back)){
            if(type==TouchEventType.TouchUp)Cancel();
            if(!back)return stay;
            if(tab==Tab.Main){Close();return 0;}
            tab=Tab.Main;notice="";return stay;
        }
        preview=MusicDeck.Ratio(x,stay);
        if(type!=TouchEventType.TouchUp)return stay;
        try{
            if(key==0){
                if(tab==Tab.Main){Close();return 0;}
                tab=Tab.Main;notice="";return stay;
            }
            if(notice!="" && now<noticeUntil){notice="";return stay;}
            if((tab==Tab.Main || tab==Tab.Audio) && key==6){
                if(d.Pods){Earbuds.AdjustPods(seen,(int)Math.Round(preview*100));sound.Refresh();}
                else Tip(T("Seleziona AirPods come uscita audio","Select AirPods as your audio output"),now);
                return stay;
            }
            switch(tab){
                case Tab.Main:
                    switch(key){
                        case 1:
                            if(d.Pods){Earbuds.AdjustPods(seen,null);sound.Refresh();}
                            else Tip(T("Seleziona AirPods come uscita audio","Select AirPods as your audio output"),now);
                            break;
                        case 2:tab=Tab.Listening;break;
                        case 3:tab=Tab.Audio;break;
                        case 4:tab=Tab.Battery;break;
                        case 5:Earbuds.PauseOnExit=!Earbuds.PauseOnExit;MusicServices.SaveOptions();break;
                        case 7:Close();return MusicDeck.Now;
                    }
                    break;
                case Tab.Battery:
                    if(key==5)NearbyPods.Scan();
                    else Tip(T("Stime Bluetooth di prossimità  ·  Apri la custodia accanto al Mac e tocca Aggiorna",
                        "Nearby Bluetooth estimates  ·  Open the case near your Mac and tap Refresh"),now);
                    break;
                case Tab.Audio:
                    if(key==1 || key==2)Tip(T("Formato del mixer Windows  ·  Per lo stereo in chiamata usa il microfono interno del Mac",
                        "Windows mixer format  ·  Use the built-in Mac microphone for stereo during calls"),now);
                    else if(key==3)Tip(T("Audio spaziale Apple e rilevamento della testa richiedono un dispositivo Apple compatibile",
                        "Apple Spatial Audio and head tracking require a compatible Apple device"),now);
                    else if(!d.Pods)Tip(T("Scegli le AirPods in Win + Ctrl + V","Select AirPods in Win + Ctrl + V"),now);
                    else{
                        Earbuds.AdjustPods(seen,key==4?null:d.Volume+(key==5?-5:5));
                        sound.Refresh();
                    }
                    break;
                case Tab.Listening:
                    int action=ModesByKey[key];
                    if(action==0 || seenState==null || link.Current(d,now)!=seenState){
                        Tip(key>=6 ? T("Per queste funzioni apri le impostazioni AirPods su iPhone o Mac",
                            "Open AirPods settings on your iPhone or Mac for these features") :
                            T("Tieni premuto lo stelo per cambiare modalità  ·  Comandi diretti disponibili con NTPods",
                            "Hold the stem to cycle listening modes  ·  Direct controls require NTPods"),now);
                    }else if(action==1 && !seenState.Off){
                        Tip(T("Attiva la modalità No nelle impostazioni AirPods su iPhone o Mac",
                            "Enable the Off listening mode in AirPods settings on iPhone or Mac"),now);
                    }else if(!link.Busy){
                        int epoch=generation;
                        link.Request(d,action,seenState,()=>Active(epoch));
                    }
                    break;
            }
            return stay;
        }finally{Cancel();}
    }
    internal static string Mode(int mode)=>mode switch{
        1=>T("No","Off"),2=>T("Cancellazione","Noise cancellation"),3=>T("Trasparenza","Transparency"),
        4=>T("Adattivo","Adaptive"),5=>T("Rilevamento conversazione","Conversation awareness"),6=>T("Volume personalizzato","Personalized volume"),_=>"—"};
    internal void Draw(Graphics g,Sound sound,long now,bool demo=false,Tab? sampleTab=null,PodsState? sampleState=null){
        var d=Earbuds.Route;
        var view=sampleTab??tab;
        int epoch=generation;
        if(!demo && (view==Tab.Listening || view==Tab.Main))link.Refresh(d,now,()=>Active(epoch));
        var state=demo?sampleState:link.Current(d,now);
        var stops=Edges(view);
        bool ready=d.Pods && d.Volume>=0;
        var ink=Color.FromArgb(245,248,255);
        var blue=Color.FromArgb(144,206,255);
        var dim=Color.FromArgb(174,184,199);
        var grey=Color.FromArgb(126,135,150);
        using var font=new Font("Segoe UI Semibold",23,FontStyle.Regular,GraphicsUnit.Pixel);
        using var small=new Font("Segoe UI",19,FontStyle.Regular,GraphicsUnit.Pixel);
        using var glyph=new Font("Segoe Fluent Icons",30,FontStyle.Regular,GraphicsUnit.Pixel);
        using var fmt=new StringFormat(StringFormat.GenericTypographic){Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center,
            Trimming=StringTrimming.EllipsisCharacter,FormatFlags=StringFormatFlags.NoWrap};
        float Mid(int i)=>(stops[i+1]+stops[i])*.5f;
        void Text(string s,float x,float y,float width,Color c,Font f){
            using var brush=new SolidBrush(c);
            g.DrawString(s,f,brush,new RectangleF(x-width/2,y-14,width,28),fmt);
        }
        void Label(int i,string s,Color c,Font? f=null)=>Text(s,Mid(i),29,stops[i+1]-stops[i]-14,c,f??font);
        void Pair(int i,string a,string b,Color? c=null){
            int w=stops[i+1]-stops[i]-16;
            Text(a,Mid(i),18,w,c??ink,font);Text(b,Mid(i),41,w,c==grey?grey:dim,small);
        }
        void Tile(int i,bool on=false){
            DeckFrame.Draw(g,stops[i]+4,stops[i+1]-stops[i]-8,on?DeckFrame.Active:DeckFrame.Slate,pressed==i);
        }
        Tile(0);
        Label(0,view==Tab.Main?"\uE80F":"\uE72B",ink,glyph);
        if(notice!="" && now<noticeUntil){
            Text(notice,1050,29,1810,ink,font);return;
        }
        string OnOff(bool on)=>on?T("Attivo","On"):T("Disattivato","Off");
        void Volume(){
            float val=pressed==6?preview:Math.Max(0,sound.Level);
            using var a=new Pen(Color.FromArgb(79,87,104),7){StartCap=LineCap.Round,EndCap=LineCap.Round};
            if(!ready){Label(6,T("AirPods non selezionate","Select AirPods as output"),dim);return;}
            g.DrawLine(a,1480,30,1788,30);
            a.Color=sound.Muted?dim:blue;
            float dot=1480+308*Math.Clamp(val,0,1);
            g.DrawLine(a,1480,30,dot,30);
            g.FillEllipse(Brushes.White,dot-13,17,26,26);
            Text(sound.Muted?"\uE74F":Math.Round(val*100)+"%",1832,30,76,ink,sound.Muted?glyph:font);
        }
        switch(view){
            case Tab.Main:
                for(int i=1;i<8;i++)Tile(i,i==1 && ready || i==5 && Earbuds.PauseOnExit);
                var saved=g.Save();g.TranslateTransform(157,30);g.ScaleTransform(1.26f,1.26f);HomeBar.PodsIcon(g,ready?blue:dim);g.Restore(saved);
                Text("AirPods",264,18,170,ink,font);
                Text(ready?(sound.Muted?T("Riattiva","Unmute"):T("Silenzia","Mute")):T("Non in uso","Not in use"),264,41,170,ready?blue:dim,small);
                Pair(2,T("Controllo rumore","Noise control"),state==null?T("Usa lo stelo","Use stem"):Mode(state.Mode),state==null?ink:blue);
                Pair(3,ready && d.Channels==2?"Stereo":T("Audio","Audio"),ready?d.Format:T("Uscita audio","Audio output"));
                Pair(4,T("Batterie","Batteries"),demo?"90%   90%   70%":NearbyPods.Values is {} b?$"{b.L}   {b.R}   {b.Box}":T("Vedi livelli","View levels"));
                Pair(5,T("Pausa al cambio","Pause on switch"),OnOff(Earbuds.PauseOnExit),Earbuds.PauseOnExit?blue:ink);
                Volume();Label(7,"\uE8D6",blue,glyph);break;
            case Tab.Listening:
                Tile(1,ready);
                Pair(1,T("Ascolto","Listening"),link.Busy?T("Verifica…","Checking…"):state!=null?"NTPods":T("NTPods offline","NTPods offline"));
                for(int i=2;i<=7;i++){
                    int k=ModesByKey[i];
                    bool can=state!=null && (k!=1 || state.Off);
                    bool on=state!=null && (k<5?state.Mode==k:k==5?state.Voice:state.Personal);
                    Tile(i,on);
                    if(k<5 && can)Label(i,Mode(k),on?blue:ink);
                    else Pair(i,Mode(k),can?OnOff(on):k>=5?"iPhone  /  Mac":T("Info","Info"),!can?dim:on?blue:ink);
                }
                break;
            case Tab.Audio:
                for(int i=1;i<8;i++)Tile(i);
                Pair(1,ready?(d.Channels==2?"Stereo":d.Channels==1?"Mono":"AirPods"):T("Uscita audio","Audio output"),ready?d.Format:"Win + Ctrl + V");
                Pair(2,T("Microfono","Microphone"),d.InputPods?"AirPods":T("Altra sorgente","Other source"));
                Pair(3,T("Audio spaziale","Spatial Audio"),"iPhone  /  Mac",dim);
                Label(4,sound.Muted?"\uE74F":"\uE767",ready?ink:grey,glyph);
                Label(5,"−",ready?ink:grey);Volume();Label(7,"+",ready?ink:grey);break;
            case Tab.Battery:
                for(int i=1;i<6;i++)Tile(i);
                var power=demo?new PodLevels(90,90,70,false,false,true):NearbyPods.Values;
                Pair(1,"AirPods Pro 2",T("Stima Bluetooth","Bluetooth estimate"));
                Pair(2,T("Sinistra","Left"),power?.L??"—",blue);
                Pair(3,T("Destra","Right"),power?.R??"—",blue);
                Pair(4,T("Custodia","Case"),power?.Box??"—",blue);
                Pair(5,NearbyPods.Scanning?T("Ricerca…","Scanning…"):T("Aggiorna","Refresh"),demo?T("Stima","Estimate"):NearbyPods.State);
                break;
        }
    }
}
