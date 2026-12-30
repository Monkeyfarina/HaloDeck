using WindowsTouchBar.Events;
using System.Drawing.Drawing2D;
using RepeatMode=Windows.Media.MediaPlaybackAutoRepeatMode;

internal sealed class MusicDeck
{
    internal const int Now=18,Ears=19;
    internal static Track Sample=>new(null,"demo",true,true,0,234,86,1,Environment.TickCount64){
        Service="Spotify",Name="Afterglow",Artist="Studio Session",Music=true,Shuffle=true,Allowed=(Controls)31
    };
    internal static void Preview(){
        using var sound=new Sound{Level=.48f};
        var player=new Player();
        using var picture=new Bitmap(2008,60);
        using var g=Graphics.FromImage(picture);
        g.SmoothingMode=SmoothingMode.AntiAlias;
        g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
        Earbuds.Route=new("AirPods Pro",true,false,48,false,2,48000){Endpoint="demo"};
        var panel=new PodsPanel();
        foreach(var tab in Enum.GetValues<PodsPanel.Tab>()){
            g.Clear(Color.Black);
            panel.Draw(g,sound,Environment.TickCount64,true,tab);
            picture.Save($"pods-{tab}.png",System.Drawing.Imaging.ImageFormat.Png);
        }
        g.Clear(Color.Black);
        panel.Draw(g,sound,Environment.TickCount64,true,PodsPanel.Tab.Listening,new("AirPods Pro","",2,true,true,false));
        picture.Save("pods-bridge-demo.png",System.Drawing.Imaging.ImageFormat.Png);
        HomePreview.Draw(g,picture);
        using var album=HomePreview.Album();
        player.Art=album;
        player.Current=Sample;
        foreach(int page in new[]{Now,Ears}){
            g.Clear(Color.Black);
            new MusicDeck().Draw(g,page,player,Sample,sound,Environment.TickCount64,true);
            picture.Save($"music-{page}.png",System.Drawing.Imaging.ImageFormat.Png);
        }
        Earbuds.Route=OutputInfo.Empty;
        g.Clear(Color.Black);
        new MusicDeck().Draw(g,Now,player,Sample,sound,Environment.TickCount64,true);
        picture.Save("music-speaker.png",System.Drawing.Imaging.ImageFormat.Png);
    }
    static readonly int[] edges=[0,110,572,692,827,947,1544,1654,1764,2008];
    readonly PodsPanel pods=new();
    internal void OpenPods(){ Cancel();pods.Open(); }
    static readonly Controls[] commands=[0,0,Controls.Prev,Controls.Toggle,Controls.Next,0,Controls.Shuffle,Controls.Repeat,0];
    internal bool Touching=>cell>=0 || pods.Touching;
    MenuSwipe menuSwipe;
    int cell=-1,pageDown;
    OutputInfo? displayed;
    OutputInfo outputDown=OutputInfo.Empty;
    long began;
    float preview;
    Track seen=Track.Empty;

    internal void Cancel(){cell=-1;seen=Track.Empty;pods.Cancel();}
    internal void Leave(){Cancel();pods.Close();}
    internal static int Hit(int x,int page){
        if(page==Ears)return PodsPanel.Hit(PodsPanel.Tab.Main,x);
        int[] stops=edges;
        if(x<0 || x>=2008)return -1;
        for(int i=1;i<stops.Length;i++)if(x<stops[i])return i-1;
        return -1;
    }
    internal static float Ratio(int x,int page)=>page==Now?Math.Clamp((x-1041f)/409,0,1):Math.Clamp((x-1480f)/308,0,1);
    internal void Expire(long now){pods.Expire(now);if(cell>=0 && now-began>8000)Cancel();}
    internal int Touch(int page,int x,TouchEventType type,long now,Player player,Track track,Sound sound)
    {
        if(page==Ears){
            int next=pods.Touch(x,type,now,sound);
            if(next==0)player.Pinned=null;
            return next;
        }
        int key=Hit(x,page);
        if(type==TouchEventType.TouchDown){
            menuSwipe.Begin(x);
            outputDown=displayed??Earbuds.Route;
            cell=key;pageDown=page;began=now;seen=track;
        }
        if(cell<0 || key<0 || page!=pageDown || MusicServices.InCall || now-began>8000 ||
          (page==Now && !seen.Same(track))){Cancel();return page;}
        if(cell==5 && key!=cell){Cancel();return page;}
        if(cell!=5 && menuSwipe.Consume(x,2008,key!=cell,type,out bool back)){
            if(type==TouchEventType.TouchUp)Cancel();
            if(back){player.Pinned=null;return 0;}
            return page;
        }
        preview=Ratio(x,page);
        if(type!=TouchEventType.TouchUp)return page;
        try{
            if(cell==0){player.Pinned=null;return 0;}
            if(cell==1){
                if(track.Source==null)MusicServices.Open(0);
                else if(now-began>=700)player.Pinned=null;
                else player.Cycle(track);
            }
            if(cell==5 && track.Seek && player.Rejected<=now)_=player.SeekTo(track,track.Start+preview*(track.End-track.Start));
            if(cell==8){
                var output=Earbuds.Route;
                if(!outputDown.SameDestination(output))return Now;
                // Only the live renderer can start a proximity scan, after the transition.
                return HomeBar.UsePods(output,MusicServices.InCall)?Ears:4;
            }
            if(commands[cell]!=0)player.Send(seen,commands[cell]);
            return Now;
        }finally{Cancel();}
    }
    internal void Draw(Graphics g,int page,Player player,Track track,Sound sound,long now,bool demo=false)
    {
        if(page==Ears){pods.Draw(g,sound,now,demo);return;}
        var ink=Color.FromArgb(244,247,252);
        var dim=Color.FromArgb(158,170,188);
        var muted=Color.FromArgb(85,94,110);
        var accent=track.Service switch{
            "Spotify"=>Color.FromArgb(53,226,137),"Apple Music" or "YouTube Music"=>Color.FromArgb(255,111,132),
            "Amazon Music"=>Color.FromArgb(85,222,252),"Deezer"=>Color.FromArgb(197,156,255),
            _=>Color.FromArgb(127,193,255)};
        using var font=new Font("Segoe UI",19f,FontStyle.Regular,GraphicsUnit.Pixel);
        using var bold=new Font("Segoe UI Semibold",23f,FontStyle.Regular,GraphicsUnit.Pixel);
        using var icons=new Font("Segoe Fluent Icons",31,FontStyle.Regular,GraphicsUnit.Pixel);
        using var fmt=new StringFormat(StringFormat.GenericTypographic){Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center,Trimming=StringTrimming.EllipsisCharacter,FormatFlags=StringFormatFlags.NoWrap};
        var stops=edges;
        void Text(string s,float x,float y,float width,Color color,Font f,bool left=false){
            using var brush=new SolidBrush(color);
            fmt.Alignment=left?StringAlignment.Near:StringAlignment.Center;
            g.DrawString(s,f,brush,new RectangleF(x,y-15,width,30),fmt);
        }
        void Label(int i,string s,Color color,Font f)=>Text(s,stops[i]+6,29,stops[i+1]-stops[i]-12,color,f);
        void Plate(int i,bool active=false){
            var tint=Color.FromArgb(17+accent.R/8,22+accent.G/8,30+accent.B/8);
            DeckFrame.Draw(g,stops[i]+4,stops[i+1]-stops[i]-8,active?tint:DeckFrame.Slate,cell==i);
        }
        void Slider(float l,float r,double ratio,bool enabled){
            float x=l+(r-l)*(float)Math.Clamp(ratio,0,1);
            using var a=new Pen(Color.FromArgb(73,80,93),7){StartCap=LineCap.Round,EndCap=LineCap.Round};
            using var b=new Pen(enabled?accent:dim,7){StartCap=LineCap.Round,EndCap=LineCap.Round};
            g.DrawLine(a,l,30,r,30);g.DrawLine(b,l,30,x,30);
            if(enabled)g.FillEllipse(Brushes.White,x-13,17,26,26);
        }
        for(int i=0;i<stops.Length-1;i++)Plate(i,page==Now && (i==1 || i==3 || i==6 && track.Shuffle || i==7 && track.Repeat!=RepeatMode.None));
        Label(0,"\uE80F",ink,icons);
        bool have=track.Source!=null || demo;
        lock(player.Gate){
            if(player.Art!=null && player.Current.Same(track)){
                var state=g.Save();
                using var clip=new GraphicsPath();
                clip.AddRoundedRectangle(new RectangleF(121,4,52,52),new SizeF(10,10));g.SetClip(clip);
                g.DrawImage(player.Art,new RectangleF(121,4,52,52));g.Restore(state);
            }else Text("\uE8D6",119,30,53,accent,icons);
        }
        string name=have && track.Name!=""?track.Name:have?track.Service:UiLanguage.T("Apri Spotify","Open Spotify");
        string sub=have?track.Service+(player.Sessions.Length>1?"  ⇄":"")+(track.Artist==""?"":"  ·  "+track.Artist):UiLanguage.T("Altri servizi in Win+A","More services in Win+A");
        if(player.Denied>now || player.Rejected>now)sub=UiLanguage.T("Comando non disponibile","Command unavailable");
        Text(name,182,17,370,ink,bold,true);Text(sub,182,41,370,accent,font,true);
        void Button(int i,string glyph,bool on=false)=>Label(i,glyph,(track.Allowed&commands[i])==0?muted:on?accent:ink,icons);
        Button(2,"\uE892");Button(3,track.Playing?"\uE769":"\uE768",true);Button(4,"\uE893");
        if(track.End>track.Start){
            double value=cell==5 && track.Seek?preview:(track.Now-track.Start)/(track.End-track.Start);
            Text(MusicServices.Time(value*(track.End-track.Start)),954,30,79,ink,font);
            Slider(1041,1450,value,track.Seek);
            Text(MusicServices.Time(track.End-track.Start),1458,30,80,dim,font);
        }else Label(5,have?UiLanguage.T("In ascolto","Now playing"):"Win+A  ·  "+UiLanguage.T("Musica","Music"),dim,font);
        Button(6,"\uE8B1",track.Shuffle);
        Button(7,track.Repeat==RepeatMode.Track?"\uE8ED":"\uE8EE",track.Repeat!=RepeatMode.None);
        // The entire last key opens the active output's volume control.
        displayed=Earbuds.Route;
        bool buds=HomeBar.UsePods(displayed,MusicServices.InCall);
        var tone=sound.Muted?Color.FromArgb(255,111,104):buds?accent:ink;
        if(buds){
            var saved=g.Save();
            g.TranslateTransform(1835,30);
            g.ScaleTransform(1.26f,1.26f);
            HomeBar.PodsIcon(g,tone);
            g.Restore(saved);
        }else Text(sound.Muted?"\uE74F":"\uE767",1798,30,74,tone,icons);
        Text(sound.Muted?UiLanguage.T("Muto","Mute"):sound.Level<0?"—":Math.Round(sound.Level*100)+"%",1876,30,108,tone,bold);
    }
}

