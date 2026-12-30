using WindowsTouchBar.Events;
using System.Drawing.Drawing2D;

internal sealed partial class DeskTools
{
    internal const int Library=Features.Page;
    static int wantedMod=-1;
    internal static void ShowFeature(Mod? id=null){
        if(MusicServices.InCall || (id.HasValue && !Features.On(id.Value)))return;
        Interlocked.Exchange(ref wantedMod,id.HasValue?(int)id.Value:32);
    }
    Mod? section;
    int offset,parentOffset;
    internal int Index=>offset;
    internal Mod? Selected=>section;
    internal bool InBrowser=>active.Kind==DeskKind.Browser;
    internal static bool SamplesCpu(int page)=>page is 2 or Library or Game;
    internal static int MediaPage(int page,bool browser)=>page==Office && browser?0:page;
    static int pendingAI;
    static long untilAI;
    long nextAI;
    internal static void OpenAI(bool code){
        if(!Features.On(Mod.AI) || MusicServices.InCall)return;
        Interlocked.Exchange(ref untilAI,Environment.TickCount64+7000);
        Interlocked.Exchange(ref pendingAI,code?2:1);
        AssistantKeys.Open();
    }
    bool ActivateAI(long now){
        if(Volatile.Read(ref pendingAI)==0 || now<nextAI)return false;
        nextAI=now+200;
        if(!Features.On(Mod.AI) || now>Interlocked.Read(ref untilAI)){Interlocked.Exchange(ref pendingAI,0);return false;}
        var current=WorkContext.Read();
        if(current.Kind!=DeskKind.Assistant)return false;
        active=current;codeTools=Interlocked.Exchange(ref pendingAI,0)==2;Epoch++;autoPage=true;return true;
    }
    long fetchAt;
    SuitePrefs? layout;
    internal sealed record TileAction(string Title,string Command,string Icon="",nint Window=0);
    TileAction[] tiles=[];
    TileAction? touched;
    nint target;
    int swipeOrigin;
    internal static int FeatureCell(int x)=>x switch{
        <0 or >=2008=>-1,<110=>0,<220=>1,<1670=>2+(x-220)/290,<1780=>7,<1890=>8,_=>9
    };
    void Section(Mod? id){
        section=id;offset=0;fetchAt=0;tiles=[];Epoch++;
        target=WorkContext.GetForegroundWindow();
    }
    void RefreshLibrary(long now){
        if(section.HasValue && !Features.On(section.Value)){Section(null);offset=parentOffset;}
        if(layout!=Features.Settings){layout=Features.Settings;fetchAt=0;Epoch++;}
        if(now<fetchAt)return;
        if(section==null && tiles.Length>0 && fetchAt!=0)return;
        fetchAt=now+(section==Mod.Dock?1100:900);
        var next=section is {} id?FeatureActions.Items(id):
            Features.Layout(layout).Select(m=>new TileAction(Features.Get(m).Title,"#"+(int)m,Features.Get(m).Icon)).ToArray();
        if(next.Length!=tiles.Length || next.Where((a,i)=>a.Command!=tiles[i].Command || a.Window!=tiles[i].Window).Any())Epoch++;
        tiles=next;
        offset=Math.Min(offset,Math.Max(0,(tiles.Length-1)/5*5));
    }
    internal static int ItemIndex(int key,int offset,int length,bool spectrum){
        if(key is <2 or >6)return -1;
        int n=Math.Min(5,Math.Max(0,length-offset));
        int index=key-2-(spectrum?0:(5-n)/2);
        return (uint)index<(uint)n?offset+index:-1;
    }
    internal static int CenterShift(int length,int offset)=>length-offset is 2 or 4?145:0;
    internal static int Hit(int x,int length,int offset){
        if(x is <220 or >=1670)return FeatureCell(x);
        int shifted=x-CenterShift(length,offset);
        return shifted<220?10:FeatureCell(shifted);
    }
    TileAction? Item(int key)=>tiles.ElementAtOrDefault(ItemIndex(key,offset,tiles.Length,section==Mod.Spectrum));
    void Scroll(int sign){
        int pages=Math.Max(1,(tiles.Length+4)/5);
        int next=((offset/5+pages+sign)%pages)*5;
        if(next!=offset){offset=next;Epoch++;}
    }
    int LibraryTouch(TouchEventType type,int x,long now){
        int key=Hit(x,tiles.Length,offset);
        if(type==TouchEventType.TouchDown){
            if(now<Features.Until){Features.Until=0;Cancel();return Library;}
            Cancel();pressedPage=Library;start=key;pressedAt=now;swipeOrigin=x;menuSwipe.Begin(x);
            touched=Item(key);
            target=WorkContext.GetForegroundWindow();
        }
        if(start<0 || pressedPage!=Library || key<0 || now-pressedAt>8000 || MusicServices.InCall ||
            layout!=Features.Settings){Cancel();return Library;}
        if(menuSwipe.Consume(x,2008,key!=start,type,out bool back)){
            if(type==TouchEventType.TouchUp){
                if(Math.Abs(x-swipeOrigin)>124)Scroll(x<swipeOrigin?1:-1);
                Cancel();
            }
            return Library;
        }
        if(type!=TouchEventType.TouchUp)return Library;
        try{
            if(key==0)return 0;
            if(key==1){if(section==null)return 7;Section(null);offset=parentOffset;RefreshLibrary(now);return Library;}
            if(key is 7 or 8){Scroll(key==7?-1:1);return Library;}
            if(key==9){Features.Manage(section);return Library;}
            if(touched==null)return Library;
            var t=touched;
            if(t.Command.StartsWith('#') && int.TryParse(t.Command[1..],out int index) && (uint)index<32){
                var id=(Mod)index;
                if(!Features.On(id))return Library;
                if(now-pressedAt>=630)Features.Manage(id);
                else {if(section==null)parentOffset=offset;Section(id);RefreshLibrary(now);}
                return Library;
            }
            if(section is not {} mod || !Features.On(mod))return Library;
            if(t.Command=="mixer")return Mixer;
            if(t.Command=="focus")return Focus;
            if(t.Command=="manage")Features.Manage(mod);
            else FeatureActions.Perform(mod,t,target);
            fetchAt=0;
            return Library;
        }finally{Cancel();}
    }
    static readonly int[] libraryEdges=[0,110,220,510,800,1090,1380,1670,1780,1890,2008];
    static readonly Color[] tints=[Color.FromArgb(135,218,191),Color.FromArgb(152,202,255),Color.FromArgb(202,177,255),Color.FromArgb(255,195,135),Color.FromArgb(248,168,195),Color.FromArgb(130,219,233)];
    internal static byte[] PreviewTools(int page){
        var tools=new DeskTools();tools.RefreshLibrary(1);
        tools.offset=Math.Clamp(page*5,0,Math.Max(0,(tools.tiles.Length-1)/5*5));
        using var bitmap=new Bitmap(2008,60);
        using(var g=Graphics.FromImage(bitmap))tools.Draw(g,2008,Library,long.MaxValue,0,false,0,0);
        using var buffer=new MemoryStream();bitmap.Save(buffer,System.Drawing.Imaging.ImageFormat.Png);return buffer.ToArray();
    }
    void DrawLibrary(Graphics g,long now){
        using var font=new Font("Segoe UI Semibold",24,GraphicsUnit.Pixel);
        using var small=new Font("Segoe UI Semibold",20,GraphicsUnit.Pixel);
        using var icons=new Font("Segoe Fluent Icons",27,GraphicsUnit.Pixel);
        using var fmt=new StringFormat(StringFormat.GenericTypographic){Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center,
            FormatFlags=StringFormatFlags.NoWrap,Trimming=StringTrimming.EllipsisCharacter};
        void Label(string v,int l,int w,Color color,Font face,int y=30){
            using var brush=new SolidBrush(color);
            g.DrawString(v,face,brush,new RectangleF(l,y-16,w,32),fmt);
        }
        var accent=section is {} id?tints[Features.Get(id).Group]:tints[1];
        for(int i=0;i<10;i++){
            int l=libraryEdges[i]+4,w=libraryEdges[i+1]-libraryEdges[i]-8;
            var item=Item(i);
            if(item==null && i is >=2 and <=6)continue;
            if(item!=null)l+=CenterShift(tiles.Length,offset);
            DeckFrame.Draw(g,l,w,DeckFrame.Slate,start==i);
            if(i==9)Label("\uE713",l,w,accent,icons);
            else if(i==0)Label("\uE80F",l,w,Color.White,icons);
            else if(i==1)Label("\uE72B",l,w,accent,icons);
            else if(i==7)Label("\uE76B",l,w,tiles.Length>5?accent:Color.Gray,icons);
            else if(i==8){
                if(tiles.Length>5)Label($"{offset/5+1}/{(tiles.Length+4)/5} ›",l,w,accent,font);
                else Label("\uE76C",l,w,Color.Gray,icons);
            }
            else if(item!=null){
                var color=accent;
                if(item.Command.StartsWith('#') && int.TryParse(item.Command[1..],out int m) && (uint)m<32)color=tints[Features.Get((Mod)m).Group];
                bool withIcon=item.Icon!="";
                if(withIcon)Label(item.Icon,l+5,46,color,icons);
                int spare=withIcon?52:8;
                Label(item.Title,l+spare,w-spare-9,Color.WhiteSmoke,item.Title.Length>15?small:font);
            }
        }
        if(tiles.Length==0)Label(T("Nessuna voce   ·   Apri le impostazioni","No items   ·   Open settings"),420,1030,Color.Silver,small);
        if(section==Mod.Spectrum && Features.On(Mod.Spectrum))Spectrum.Draw(g,517,1480,now);
        if(now<Features.Until && Features.Message!=""){
            DeckFrame.Draw(g,513,863,DeckFrame.Active);
            Label(Features.Message,522,844,Color.White,font);
        }
    }
    internal bool Listening(int page)=>page==Library && section==Mod.Spectrum && Features.On(Mod.Spectrum) && !MusicServices.InCall;
    internal bool IsAssistant=>active.Kind==DeskKind.Assistant;
    internal bool Disabled(int page)=>page switch{
        Office when IsAssistant=>!Features.On(Mod.AI),
        Office when active.Kind==DeskKind.Browser=>!Features.On(Mod.Browser),
        Office when active.Kind==DeskKind.Discord=>!Features.On(Mod.Discord),
        Game=>!Features.On(Mod.Game),_=>false
    };
    DeskKind flowKind;
    internal int Automate(int page,long now,bool held){
        if(held || MusicServices.InCall)return page;
        var next=Interlocked.Exchange(ref wantedMod,-1);
        if(next is >=0 and <32 && !Features.On((Mod)next))return page;
        if(next>=0){autoPage=false;parentOffset=0;
            Section(next<32?(Mod)next:null);RefreshLibrary(now);return Library;
        }
        return page;
    }
    int FlowTarget(WorkContext next,int page){
        var prior=flowKind;flowKind=next.Kind;
        if(!Features.On(Mod.Flow) || prior==flowKind || page is not (0 or MusicDeck.Now))return -1;
        var cfg=Features.Settings;
        bool match=cfg.FlowTrigger switch{
            0=>flowKind==DeskKind.Assistant,1=>flowKind==DeskKind.Game,
            2=>flowKind is DeskKind.Word or DeskKind.Excel or DeskKind.Slides or DeskKind.Pdf,
            3=>flowKind==DeskKind.Browser,_=>false};
        return match && Features.SafeFlow((Mod)cfg.FlowTarget)?cfg.FlowTarget:-1;
    }
}
