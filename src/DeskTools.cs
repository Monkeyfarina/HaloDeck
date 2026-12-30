using WindowsTouchBar.Events;
using System.Drawing.Drawing2D;

internal sealed partial class DeskTools
{
    internal const int Hub=11, Focus=12, Office=13, Game=14, Mixer=15, Reader=16, BeforeCall=17;
    static int wanted;
    internal static volatile bool Automatic=true;
    internal static void Request(int page)
    {
        if(page==Game && !Features.On(Mod.Game))return;
        if(page is Hub or Focus or Game or Mixer or BeforeCall or MusicDeck.Now or MusicDeck.Ears && Meeting.Current==null)
            Interlocked.Exchange(ref wanted,page);
    }
    readonly FocusTimer timer=new();
    readonly DeskMixer mixer;
    internal DeskTools(WorkContext context=default,DeskMixer? sessions=null){
        active=context;
        mixer=sessions??new DeskMixer();
    }
    WorkContext active,pressed;
    DeskReader.Snapshot? book,atDown;
    DeskMixer.Channel? channel;
    MenuSwipe menuSwipe;
    int start=-1, pressedPage, previewPage;
    long pressedAt, scanAt, gameAt, noticeUntil, nextBattery;
    string notice="";
    float slide=-1;
    int battery=-1;
    bool mains;
    bool autoPage;
    internal int Epoch {get; private set;}
    internal bool Touching=>start>=0;
    internal string? Badge(long now)=>timer.Started ? timer.Remaining(now)==0 ? T("Fine","Done") : FocusTimer.Clock(timer.Remaining(now)):null;
    static string T(string it,string en)=>UiLanguage.T(it,en);
    internal static int PageFor(DeskKind kind)=>kind switch {
        DeskKind.Reader=>Reader, DeskKind.Game=>Game, DeskKind.None=>0,_=>Office
    };
    internal void Cancel()
    {
        start=-1;
        slide=-1;
        previewPage=0;
        atDown=null;
        channel=null;
    }
    internal static bool MaySwitch(bool fn,bool meeting,bool background,bool touched,int page) =>
        !fn && !meeting && !background && !touched && page is 0 or 5 or MusicDeck.Now or Office or Reader or Game;
    internal int Tick(int page,long now,bool fn,bool call,bool background,bool pressedKey)
    {
        if(call || background) {Cancel();Interlocked.Exchange(ref pendingAI,0);Interlocked.Exchange(ref wantedMod,-1);Interlocked.Exchange(ref wanted,0); scanAt=0;active=WorkContext.Empty;return page;}
        if(Touching && now-pressedAt>8000)Cancel();
        if(fn || pressedKey || Touching)return page;
        int choice=Interlocked.Exchange(ref wanted,0);
        if(choice!=0){
            autoPage=false;
            if(choice==Game)gameAt=now;
            page=choice;
        }
        if(Disabled(page)){Cancel();page=0;active=WorkContext.Empty;}
        if(ActivateAI(now))return Office;
        page=Automate(page,now,false);
        if(page==Library){RefreshLibrary(now);return page;}
        if(page==Mixer){
            var old=mixer.Selected;
            var endpoint=mixer.Endpoint;
            mixer.Refresh(now);
            if(old?.Key!=mixer.Selected?.Key || endpoint!=mixer.Endpoint)Epoch++;
            return page;
        }
        if(page==Reader)book=DeskReader.Current;
        if(page is Game or BeforeCall && now>=nextBattery){
            nextBattery=now+4000;
            try {
                var power=SystemInformation.PowerStatus;
                battery=power.BatteryLifePercent is >=0 and <=1 ? (int)Math.Round(power.BatteryLifePercent*100) : -1;
                mains=power.PowerLineStatus==PowerLineStatus.Online;
            } catch {battery=-1;}
        }
        if(page is not (0 or 5 or MusicDeck.Now or Reader or Office or Game) && DeskReader.Current==null)return page;
        if(now<scanAt && !(page is Office or Reader && WorkContext.GetForegroundWindow()!=active.Window))return page;
        scanAt=now+550;
        var current=WorkContext.Read();
        if(!Automatic && current.Kind!=DeskKind.Reader) current=WorkContext.Empty;
        if(!MaySwitch(fn,call,background,pressedKey,page) && current.Kind!=DeskKind.Reader)return page;
        if(current.Kind==DeskKind.Game && !Features.On(Mod.Game) || current.Kind==DeskKind.Assistant && !Features.On(Mod.AI) ||
            current.Kind==DeskKind.Browser && page is 5 or MusicDeck.Now)current=WorkContext.Empty;
        int flow=FlowTarget(current,page);
        if(flow>=0 && Features.On((Mod)flow)){Section((Mod)flow);RefreshLibrary(now);return Library;}
        if(active==current && !(page is Office or Reader && current.Kind==DeskKind.None))return page;
        if(active!=current && (page is Reader or Office))Epoch++;
        if(active!=current)codeTools=false;
        if(active!=current && current.Kind==DeskKind.Game)gameAt=now;
        active=current;
        bool managed=page is Office or Reader || (page==Game && autoPage);
        if(!managed && page is not (0 or 5 or MusicDeck.Now) && current.Kind!=DeskKind.Reader)return page;
        int target=PageFor(current.Kind);
        if(target==Reader)book=DeskReader.Current;
        autoPage=target!=0;
        return target!=0?target:managed?0:page;
    }
    internal static int PageAt(float value,int count) => 1+(int)Math.Round(Math.Clamp(value,0,1)*Math.Max(0,count-1));
    internal static (int start,int end) Rail(int page) => page switch{
        Reader=>(4,8),Game=>(5,9),BeforeCall=>(5,9),_=>(0,0)
    };
    internal static float Position(int x,int width,int first,int end)
    {
        var left=width*first/12f+28;
        return Math.Clamp((x-left)/(width*(end-first)/12f-56),0,1);
    }
    static int Cell(int page,int s) => page switch {
        Hub or Focus or Office => s is 0 or 11 ? s : (s-1)/2*2+1,
        Reader=>s==3?2:s,
        Game or BeforeCall=>s is 2 or 4 or 10?s-1:s,
        _=>s
    };
    internal int Touch(int page,TouchEventType type,int x,int width,long now,Sound sound)
    {
        if(Disabled(page)){Cancel();return 0;}
        if(page==Library)return LibraryTouch(type,(int)((long)x*2008/width),now);
        if(page==Office && active.Kind==DeskKind.Assistant)
            return AssistantTouch(type,(int)((long)x*2008/width),now);
        if(page==Mixer)return MixerTouch(type,(int)((long)x*2008/width),now,sound);
        int raw=(int)((long)x*12/width);
        int cell=Cell(page,raw);
        var (left,end)=Rail(page);
        if(type==TouchEventType.TouchDown){
            Cancel();
            menuSwipe.Begin(x);
            start=cell; pressedPage=page; pressedAt=now; pressed=active; atDown=book;
        }
        if(start<0)return page;
        if(pressedPage!=page || now-pressedAt>8000 || Meeting.Current!=null) { Cancel(); return page; }
        bool rail=start>=left && start<end;
        if(!rail && menuSwipe.Consume(x,width,cell!=start,type,out bool back)){
            if(type==TouchEventType.TouchUp)Cancel();
            if(back){autoPage=false;return page==Hub?0:Hub;}
            return page;
        }
        if(rail) {
            if(raw<left-1 || raw>end){ Cancel();return page; }
            slide=Position(x,width,left,end);
            if(page is Game or BeforeCall && sound.Level>=0)sound.Set(slide);
        }
        if(type!=TouchEventType.TouchUp)return page;
        try{
            if(rail){
                if(page==Reader && atDown!=null)DeskReader.Send(atDown,0,PageAt(slide,atDown.Count));
                return page;
            }
            if(cell==0){autoPage=false;return 0;}
            if(cell==11){autoPage=false;return page==Hub?7:Hub;}
            switch(page){
                case Hub:
                    autoPage=false;
                    if(cell==7 && !Features.On(Mod.Game)){Section(null);RefreshLibrary(now);return Library;}
                    if(cell==1){DeskReader.Open();active=WorkContext.Empty;scanAt=0;return 0;}
                    if(cell==7)gameAt=now;
                    return cell switch {3=>Mixer,5=>Focus,7=>Game,9=>BeforeCall,_=>page};
                case Focus:
                    switch(cell){
                        case 1:timer.Set(25,now,true);break;
                        case 3:timer.Set(50,now,true);break;
                        case 5:timer.Toggle(now);break;
                        case 7:timer.Set(5,now,true);break;
                        case 9:timer.Set(timer.Minutes,now,false);break;
                    }
                    break;
                case Office:
                    if(pressed==active && !active.Send((cell-1)/2)){
                        notice=T("Verifica finestra","Check window");noticeUntil=now+1250;scanAt=0;
                    }
                    break;
                case Reader:
                    if(atDown!=null)DeskReader.Send(atDown,cell switch{1=>1,2=>3,8=>2,9=>4,10=>5,_=>-1});
                    break;
                case Game:
                    if(cell==1)gameAt=now;
                    if(cell==9)return Mixer;
                    break;
                case BeforeCall:
                    if(cell==9 && WebexLink.Available) {
                        Favorites.Sta(WebexLink.Open);
                        return 0;
                    }
                    break;
            }
            return page;
        } finally {Cancel();}
    }
}
