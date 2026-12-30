using System.Drawing.Drawing2D;
using WindowsTouchBar.Events;

internal sealed partial class DeskTools
{
    // Home | mute | system level | output | previous | app mute | app level | next | tools
    static readonly int[] mixerEdges=[0,110,310,885,1045,1140,1388,1803,1898,2008];
    OutputInfo? mixerShown;
    OutputInfo mixerDown=OutputInfo.Empty;
    string deviceDown="";
    bool muteDown;
    internal void PrepareMixer(long now)=>mixer.Refresh(now);
    internal static int MixerCell(int x){
        if(x<0 || x>=mixerEdges[^1])return -1;
        for(int i=1;i<mixerEdges.Length;i++)if(x<mixerEdges[i])return i-1;
        return -1;
    }
    static int RailLeft(int key)=>mixerEdges[key]+30;
    static int RailRight(int key)=>mixerEdges[key+1]-93;
    // The percentage is read-only. A swipe may still reach the end of the rail.
    internal static bool MixerRailStart(int k,int x)=>k is 2 or 6 && x>=RailLeft(k)-18 && x<=RailRight(k)+18;
    internal static float MixerLevel(int key,int x)=>Math.Clamp((x-RailLeft(key))/(float)(RailRight(key)-RailLeft(key)),0f,1f);
    int MixerTouch(TouchEventType type,int x,long now,Sound sound){
        int key=MixerCell(x);
        if(type==TouchEventType.TouchDown){
            Cancel();
            menuSwipe.Begin(x);
            if(key is 2 or 6 && !MixerRailStart(key,x))return Mixer;
            start=key;pressedPage=Mixer;pressedAt=now;
            channel=mixer.Selected;
            mixerDown=mixerShown??Earbuds.Route;
            deviceDown=sound.Endpoint;
            muteDown=sound.Muted;
        }
        if(start<0 || key<0 || pressedPage!=Mixer || now-pressedAt>8000 || MusicServices.InCall){
            Cancel();return Mixer;
        }
        if(start!=0 && start!=8 && (!mixerDown.SameDestination(Earbuds.Route) ||
           sound.Endpoint!=deviceDown || channel?.Key!=mixer.Selected?.Key)){
            Cancel();return Mixer;
        }
        bool up=type==TouchEventType.TouchUp;
        if(start is 2 or 6){
            // A drag never changes its target, even on a fast pass over the other fader.
            if(x<mixerEdges[start]-18 || x>=mixerEdges[start+1]+18 ||
               (start==6 && channel==null)){Cancel();return Mixer;}
            slide=MixerLevel(start,x);
            if(start==2 && sound.Level>=0 && deviceDown.Length>0 &&
               (mixerDown.Endpoint=="" || mixerDown.Endpoint==deviceDown) && Math.Abs(sound.Level-slide)>.0005f)
                sound.Set(slide);
            if(up){
                if(start==6)mixer.Apply(channel?.Key,slide);
                Cancel();
            }
            return Mixer;
        }
        if(menuSwipe.Consume(x,2008,key!=start,type,out bool back)){
            if(up)Cancel();
            return back?0:Mixer;
        }
        if(!up)return Mixer;
        try{
            switch(key){
                case 0:return 0;
                case 1:
                    if(sound.Level>=0 && sound.Muted==muteDown && deviceDown!="" &&
                        (mixerDown.Endpoint=="" || mixerDown.Endpoint==deviceDown))sound.Toggle();
                    break;
                case 3:return HomeBar.UsePods(mixerDown,false)?MusicDeck.Ears:MusicDeck.Now;
                case 4:case 7:mixer.Move(key==4?-1:1);break;
                case 5:if(channel!=null)mixer.Apply(channel.Key,null);break;
                case 8:return Hub;
            }
            return Mixer;
        }finally{Cancel();}
    }
    void DrawMixer(Graphics g,float level,bool mute,OutputInfo? demo=null){
        var output=demo??Earbuds.Route;
        mixerShown=output;
        var app=mixer.Selected;
        bool buds=HomeBar.UsePods(output,false);
        Color blue=Color.FromArgb(151,209,255),green=Color.FromArgb(119,233,200),
            red=Color.FromArgb(255,154,144),dim=Color.FromArgb(148,157,174),white=Color.WhiteSmoke;
        using var font=new Font("Segoe UI Semibold",24,GraphicsUnit.Pixel);
        using var icon=new Font("Segoe Fluent Icons",29,GraphicsUnit.Pixel);
        using var small=new Font("Segoe UI Semibold",20,GraphicsUnit.Pixel);
        using var fmt=new StringFormat(StringFormat.GenericTypographic){Alignment=StringAlignment.Center,
            LineAlignment=StringAlignment.Center,FormatFlags=StringFormatFlags.NoWrap,Trimming=StringTrimming.EllipsisCharacter};
        int Mid(int k)=>(mixerEdges[k]+mixerEdges[k+1])/2;
        void Text(string s,float center,float width,Color color,Font face,int y=30){
            using var brush=new SolidBrush(color);
            g.DrawString(s,face,brush,new RectangleF(center-width/2,y-17,width,34),fmt);
        }
        void Label(int k,string s,bool muted,Color tone){
            int left=mixerEdges[k],w=mixerEdges[k+1]-left;
            Text(muted?"\uE74F":"\uE767",left+36,49,muted?red:tone,icon);
            Text(s,Mid(k)+21,w-72,muted?red:white,s.Length>11?small:font);
        }
        void Fader(int k,float value,Color tone,bool muted){
            if(value<0){Text("—",Mid(k),120,dim,font);return;}
            if(start==k && slide>=0)value=slide;
            value=Math.Clamp(value,0,1);
            int l=RailLeft(k),r=RailRight(k);
            float pos=l+(r-l)*value;
            if(muted)tone=dim;
            using var pen=new Pen(Color.FromArgb(74,83,98),10){StartCap=LineCap.Round,EndCap=LineCap.Round};
            g.DrawLine(pen,l,30,r,30);
            pen.Color=tone;
            if(pos>l)g.DrawLine(pen,l,30,pos,30);
            using var halo=new SolidBrush(Color.FromArgb(70,tone));
            g.FillEllipse(halo,pos-21,9,42,42);
            g.FillEllipse(Brushes.White,pos-16,14,32,32);
            Text(Math.Round(value*100)+"%",r+53,72,tone,font);
        }
        for(int k=0;k<9;k++){
            var bg=k==1?Color.FromArgb(21,41,62):k==5 && app!=null?Color.FromArgb(18,45,43):DeckFrame.Slate;
            DeckFrame.Draw(g,mixerEdges[k]+4,mixerEdges[k+1]-mixerEdges[k]-8,bg,start==k);
        }
        Text("\uE80F",Mid(0),80,white,icon);
        Label(1,T("Sistema","System"),mute,blue);
        Fader(2,level,blue,mute);
        if(buds){
            var save=g.Save();g.TranslateTransform(Mid(3),30);g.ScaleTransform(1.22f,1.22f);
            HomeBar.PodsIcon(g,blue);g.Restore(save);
        }else Text("\uE8D6",Mid(3),100,blue,icon);
        var arrow=mixer.Channels.Length>1?green:dim;
        Text("\uE76B",Mid(4),70,arrow,icon);
        if(app!=null){
            Label(5,app.Name,app.Muted,green);
            Fader(6,app.Level,green,app.Muted);
        }else{
            Text(T("App audio","Audio apps"),Mid(5),214,dim,font);
            Text(T("Nessuna app in riproduzione","No audio playing"),Mid(6),380,dim,font);
        }
        Text("\uE76C",Mid(7),70,arrow,icon);
        Text("\uE9E9",Mid(8),90,white,icon);
    }
}
