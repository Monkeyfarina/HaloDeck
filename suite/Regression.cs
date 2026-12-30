using WindowsTouchBar.Events;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

// Offline checks. Never load the user's data or register a physical device.
partial class FarinaBook
{
    static void CheckPanels(Action<bool,string> require)
    {
        foreach (var model in new[] { "13,2", "13,3", "14,2", "14,3" })
        {
            var profile = TouchBarProfile.Identify("MacBookPro" + model, PanelBinding.VBoxUsb, true);
            require(profile.Family == MacFamily.T1 && profile.Wide && !profile.CanPrepare, "T1 guard " + model);
        }
        foreach (var model in new[] { "13,1", "14,1" })
        {
            var profile = TouchBarProfile.Identify("MacBookPro" + model, PanelBinding.VBoxUsb, false);
            require(profile.Family == MacFamily.NoBar && !profile.Wide && !profile.CanPrepare, "no bar " + model);
        }
        foreach (int family in new[] { 15, 16 })
        for (int id = 1; id <= 4; id++)
        {
            string model = $"MacBookPro{family},{id}";
            var profile = TouchBarProfile.Identify(" " + model + " ", PanelBinding.VBoxUsb, true);
            require(profile.Family == MacFamily.T2 && profile.Model == model &&
                profile.Wide == (family == 15) && profile.CanPrepare, "T2 layout " + model);
            foreach (var binding in new[] { PanelBinding.Unknown, PanelBinding.Missing, PanelBinding.Multiple, PanelBinding.OtherDriver })
                require(!TouchBarProfile.Identify(model, binding, true).CanPrepare, "missing or ambiguous USB " + model);
        }
        var unrecognized = TouchBarProfile.Identify("MacBookPro15,123-private", PanelBinding.Missing, false);
        require(unrecognized.Family == MacFamily.Unknown && !unrecognized.Wide && !unrecognized.Report().Contains("private"), "exact model and redaction");
        require(!TouchBarProfile.Identify(null,PanelBinding.VBoxUsb,true).CanPrepare &&
            !TouchBarProfile.Identify("MacBookPro15,12",PanelBinding.VBoxUsb,true).CanPrepare,"unknown model fails closed");
        using (var json = System.Text.Json.JsonDocument.Parse(unrecognized.Report()))
        {
            var root = json.RootElement;
            require(root.GetProperty("model").GetString()=="Unknown" &&
                root.GetProperty("version").GetString()==HardwareSetup.Version &&
                root.GetProperty("physicalTest").GetString()=="Not run" &&
                root.EnumerateObject().Count()==8,"diagnostics fields");
        }
        require(TouchBarProfile.BindingFor(0,0) == PanelBinding.Missing && TouchBarProfile.BindingFor(1,0) == PanelBinding.OtherDriver &&
            TouchBarProfile.BindingFor(2,1) == PanelBinding.Multiple && TouchBarProfile.BindingFor(1,1) == PanelBinding.VBoxUsb, "one live display");

        const TouchEventType down = TouchEventType.TouchDown, move = TouchEventType.TouchMove, up = TouchEventType.TouchUp;
        var compact = new BarLayout(2008, 60);
        require(compact.Origin == 0 && compact.Route(0, down) == BarAction.Content && compact.Route(2007, up) == BarAction.Content, "physical Esc");
        var wide = new BarLayout(2170, 60);
        require(wide.Origin == 162 && wide.ContentWidth == 2008 && wide.Route(100, up) == BarAction.Cancel, "ignore orphan Esc release");
        require(wide.Route(0, down, 1, 50) == BarAction.Cancel && wide.Held && wide.Route(120, move, 1, 80) == BarAction.Cancel &&
            wide.Route(161, up, 1, 95) == BarAction.Escape && !wide.Held && wide.Route(161, up, 1, 110) == BarAction.Cancel, "Esc once on release");
        wide.Route(25,down,1,100);
        require(wide.Route(25,up,2,200) == BarAction.Cancel,"Esc cannot cross windows");
        wide.Route(25,down,1,100);
        require(wide.Route(25,up,1,6000) == BarAction.Cancel,"stale Esc after sleep");
        wide.Route(25,down);
        require(wide.Route(25,up) == BarAction.Cancel,"no foreground target");
        require(wide.Route(162, down) == BarAction.Content && wide.Route(2169, up) == BarAction.Content, "first and last control");
        wide.Route(161, down,1);
        require(wide.Route(162, move,1) == BarAction.Cancel && wide.Route(161, up,1) == BarAction.Cancel, "slide out of Esc");
        wide.Route(2111, down);
        require(wide.Route(80, up) == BarAction.Cancel, "slide into Esc");
        wide.Route(80, down,1);
        wide.Cancel();
        require(wide.Route(80, up,1) == BarAction.Cancel, "Fn or wake during Esc");
        require(!BarLayout.AcceptFrame(-1,0,false) && !BarLayout.AcceptFrame(0,5,false) &&
            !BarLayout.AcceptFrame(10,10,true) && BarLayout.AcceptFrame(10,10,false),"discard old page and closing input");
        var buffer = new System.Collections.Concurrent.ConcurrentQueue<WindowsTouchBar.Events.TouchEventArgs>();
        var pointer = new DesktopPointer(buffer,60);
        pointer.Send(100,down);
        pointer.Send(100,up);
        pointer.LostCapture();
        require(buffer.Count==2 && buffer.Last().X==100,"normal capture release");
        pointer.Send(50,down);
        pointer.Reset();
        pointer.Send(2000,up);
        require(buffer.Count==1 && buffer.Single().X==-1,"display geometry changed during tap");
        pointer.Send(80,down);
        pointer.LostCapture();
        pointer.Send(60,up);
        require(buffer.Count==1 && buffer.Single().X==-1,"capture lost during tap");
        pointer.Send(1900,down);
        pointer.Send(-1,move);
        pointer.Send(1900,up);
        require(buffer.Count==1 && buffer.Single().X==-1,"leaving surface cancels long press");
        wide.Route(2100, down);
        require(wide.Route(-1, move) == BarAction.Cancel && wide.Route(2121, up) == BarAction.Cancel &&
            wide.Route(2170, down) == BarAction.Cancel, "pointer capture lost");
        require(new BarLayout(2008, 60, true).Origin == 162, "model hint for a nonstandard width");
        foreach (var shape in new[] { (1799,60), (4097,60), (2008,59) })
        {
            bool rejected = false;
            try { _ = new BarLayout(shape.Item1, shape.Item2); } catch (ArgumentOutOfRangeException) { rejected=true; }
            require(rejected, "reject unsupported geometry");
        }
        using var content = new System.Drawing.Bitmap(2008,60);
        using var output = new System.Drawing.Bitmap(2170,60);
        content.SetPixel(0,0,System.Drawing.Color.Lime);
        content.SetPixel(2007,59,System.Drawing.Color.Blue);
        wide.Compose(output, content);
        require(output.GetPixel(162,0).G == 255 && output.GetPixel(2169,59).B == 255 &&
            output.GetPixel(12,30).B > 0, "wide frame has Esc and both content edges");
        var area = new System.Drawing.Rectangle(-1440,-30,1440,840);
        var fit = DesktopBar.Fit(area,2170,60,true);
        require(area.Contains(fit) && fit.Bottom == area.Bottom && fit.Left == area.Left, "secondary display on left");
        require(DesktopBar.Map(new(0,0),fit.Size,2170) == 0 && DesktopBar.Map(new(720,10),fit.Size,2170) == 1085 &&
            DesktopBar.Map(new(1440,10),fit.Size,2170) == -1 && DesktopBar.Map(new(20,fit.Height),fit.Size,2170) == -1 &&
            DesktopBar.Map(new(-1,0),fit.Size,2170) == -1, "desktop pointer bounds and scaling");
    }

    static void CheckTools(Action<bool,string> require)
    {
        var link = "https://example.webex.com/example/j.php?MTID=m"+new string('0',32);
        require(WebexLink.Valid(link),"canonical Webex invitation");
        foreach(string other in new[]{link.Replace("https://","http://"), link+"#",link+" ",link+"&target=other",
            link.Replace(".webex.com",".webex.com.invalid"),link.Replace("/example/","/other/"),
            link.Replace("example.webex.com","other@example.webex.com"),link+"\r\n", "file:///test.exe"})
            require(!WebexLink.Valid(other),"reject unsupported invitations");
        WebexLink.Save(link);
        require(WebexLink.Read()==link && !System.Text.Encoding.UTF8.GetString(File.ReadAllBytes("webex.bin")).Contains(link),"local invitation round trip");
        File.WriteAllBytes("webex.bin",new byte[]{1,2,3});
        require(WebexLink.Read()==null,"invalid protected invitation");
        File.Delete("webex.bin");
        require(!WebexLink.Available && WebexLink.Read()==null,"missing invitation");
        require(WorkContext.Classify("brave","Chrome_WidgetWin_1","demo.pdf - Brave")==DeskKind.Pdf &&
            WorkContext.Classify("chrome","Chrome_WidgetWin_1","demo.pdf.exe - Google Chrome")==DeskKind.None &&
            WorkContext.Classify("msedge","Chrome_WidgetWin_1","demo.pdf - Microsoft Edge")==DeskKind.Pdf,"PDF tab title");
        require(WorkContext.Classify("WINWORD","OpusApp")==DeskKind.Word && WorkContext.Classify("EXCEL","XLMAIN")==DeskKind.Excel &&
            WorkContext.Classify("POWERPNT","PPTFrameClass")==DeskKind.Slides && WorkContext.Classify("POWERPNT","screenClass")==DeskKind.Present,"Office allowlist");
        require(WorkContext.Classify("EXCEL","#32770")==DeskKind.None && WorkContext.Classify("unknown","OpusApp")==DeskKind.None,"no Office keys in dialogs");
        foreach(var game in new[]{"FortniteClient-Win64-Shipping","League of Legends","cs2","VALORANT-Win64-Shipping"}){
            var mode=WorkContext.Classify(game,"");
            require(mode==DeskKind.Game && WorkContext.KeysFor(mode).Length==0 && !new WorkContext(mode,0).Send(0),"no game shortcuts");
        }
        require(WorkContext.KeysFor(DeskKind.Slides)[2].Key==116 && WorkContext.KeysFor(DeskKind.Slides)[3].Modifier==16 &&
            WorkContext.KeysFor(DeskKind.Excel)[0].Modifier==17 && !new WorkContext(DeskKind.Word,0).Send(0),"guard foreground");
        require(!DeskTools.MaySwitch(false,true,false,false,0) && !DeskTools.MaySwitch(false,false,true,false,0) &&
            !DeskTools.MaySwitch(true,false,false,false,0) && !DeskTools.MaySwitch(false,false,false,true,0) &&
            DeskTools.MaySwitch(false,false,false,false,0),"priority for meetings, Fn and drags");
        var tools=new DeskTools();
        using var audio=new Sound();
        int Hit(int p,TouchEventType t,int s,long timestamp)=>tools.Touch(p,t,(int)((s+.5)*2008/12),2008,timestamp,audio);
        const TouchEventType down=TouchEventType.TouchDown,up=TouchEventType.TouchUp,move=TouchEventType.TouchMove;
        foreach(var pair in new[]{(3,DeskTools.Mixer),(5,DeskTools.Focus),(7,DeskTools.Game),(9,DeskTools.BeforeCall)}){
            Hit(DeskTools.Hub,down,pair.Item1,0);
            require(Hit(DeskTools.Hub,up,pair.Item1,75)==pair.Item2,"tools routing");
        }
        Hit(DeskTools.Hub,down,5,0);
        Hit(DeskTools.Hub,move,7,50);
        require(Hit(DeskTools.Hub,up,5,90)==DeskTools.Hub,"cancel across buttons");
        Hit(DeskTools.Focus,down,1,0);
        Hit(DeskTools.Focus,move,2,50);
        require(Hit(DeskTools.Focus,up,3,95)==DeskTools.Hub,"swipe back to tools");
        Hit(DeskTools.Focus,down,1,1);
        Hit(DeskTools.Focus,up,1,100);
        require(tools.Badge(10100)=="24:50","focus time");
        Hit(DeskTools.Focus,down,5,10000);
        Hit(DeskTools.Focus,up,5,10100);
        require(tools.Badge(60100)=="24:50","pause");
        var timer=new FocusTimer();
        timer.Set(5,0,true);
        require(timer.Remaining(299999)==1 && timer.Remaining(320000)==0,"deadline");
        timer.Toggle(320000);
        require(timer.Remaining(320000)==300000,"restart after expiry");
        var mixer=new DeskMixer{Channels=[new("one","Demo",.3f,false),new("two","Demo",.7f,true)]};
        mixer.Move(-1);
        require(mixer.Selected.Key=="two" && !mixer.Apply("one",.99f),"slider does not change a replacement audio session");
        foreach(int width in new[]{2008,2170}){
            require(DeskTools.Position(0,width,4,8)==0 && DeskTools.Position(width,width,4,8)==1 &&
                Math.Abs(DeskTools.Position(width/2,width,4,8)-.5)<.001,"reader slider limits");
        }
        CheckOutputAndAssistant(require);
        require(DeskTools.PageAt(.5f,1)==1 && DeskTools.PageAt(0,100)==1 && DeskTools.PageAt(1,100)==100,"reader page mapping");
    }

    static void CheckOutputAndAssistant(Action<bool,string> require)
    {
        const TouchEventType down=TouchEventType.TouchDown,up=TouchEventType.TouchUp,move=TouchEventType.TouchMove;
        const int mix=DeskTools.Mixer,assistant=DeskTools.Office;
        const string cls="Chrome_WidgetWin_1",package=WorkContext.AssistantFamily;
        require(WorkContext.Classify("ChatGPT",cls,"",package)==DeskKind.Assistant &&
            WorkContext.Classify("Codex",cls,"",package)==DeskKind.Assistant,"official desktop app");
        require(WorkContext.Classify("ChatGPT",cls)==DeskKind.None &&
            WorkContext.Classify("codex","ConsoleWindowClass","",package)==DeskKind.None &&
            WorkContext.Classify("chrome",cls,"ChatGPT")==DeskKind.None &&
            WorkContext.Classify("ChatGPT",cls,"",package+".other")==DeskKind.None,
            "unrelated app or browser must not receive shortcuts");
        var chat=AssistantKeys.For(false);
        var code=AssistantKeys.For(true);
        require(chat.Length==7 && code.Length==7 && chat[3] is {Modifier:17,Extra:16,Key:77} &&
            code[0] is {Modifier:18,Key:51} && code[3] is {Modifier:17,Extra:16,Key:71},"documented Windows bindings");
        require(chat.Concat(code).All(k=>k.Modifier!=0 && k.Key is not (13 or 27 or 46)) &&
            !new WorkContext(DeskKind.Assistant,0).Send(0,true),"no submit or inactive delivery");
        require(Enumerable.Range(0,2008).All(x=>DeskTools.MixerCell(x) is >=0 and <=8 &&
            DeskTools.AssistantCell(x) is >=0 and <=10) && DeskTools.AssistantCell(2008)==-1 &&
            DeskTools.MixerCell(-1)==-1,"panel bounds");
        foreach(var k in new[]{2,6}){
            require(DeskTools.MixerLevel(k,0)==0 && DeskTools.MixerLevel(k,2007)==1,"mixer clamps");
            int first=Enumerable.Range(0,2008).First(x=>DeskTools.MixerCell(x)==k);
            int last=Enumerable.Range(0,2008).Last(x=>DeskTools.MixerCell(x)==k);
            require(!DeskTools.MixerRailStart(k,last-45) && DeskTools.MixerRailStart(k,first+30),"avoid volume spike on percent");
        }
        var channelA=new DeskMixer.Channel("one","Demo",.25f,false);
        var channelB=new DeskMixer.Channel("two","Music",.75f,true);
        var sessions=new DeskMixer{Channels=[channelA,channelB]};
        var panel=new DeskTools(new WorkContext(DeskKind.Assistant,0),sessions);
        using var audio=new Sound();
        int Touch(int page,int x,TouchEventType type,long time=100)=>panel.Touch(page,type,x,2008,time,audio);
        int Tap(int page,int x){
            Touch(page,x,down);
            return Touch(page,x,up,200);
        }
        var previous=Earbuds.Route;
        var call=Meeting.Current;
        try{
            Earbuds.Route=new OutputInfo("Speakers",false,false,39,false,2,48000){Endpoint="test-a"};
            require(Tap(mix,54)==0 && Tap(mix,1960)==DeskTools.Hub && Tap(mix,970)==MusicDeck.Now,"mixer navigation");
            require(Tap(mix,1850)==mix && sessions.Index==1 && Tap(mix,1080)==mix && sessions.Index==0,"next and previous channel");
            Touch(mix,970,down);
            Earbuds.Route=Earbuds.Route with{Pods=true,Endpoint="test-b"};
            require(Touch(mix,970,up)==mix && Tap(mix,970)==MusicDeck.Ears,"output icon keeps original target");
            Touch(mix,845,down);
            require(!panel.Touching,"percentage is not a switch");
            Touch(mix,460,down);
            require(panel.Touching,"system slider starts");
            Touch(mix,1490,move,130);
            require(!panel.Touching && Touch(mix,1490,up,140)==mix && sessions.Selected==channelA,
                "rails are isolated");
            Touch(mix,1500,down);
            sessions.Move(1);
            require(Touch(mix,1630,up)==mix && !panel.Touching && sessions.Selected==channelB,
                "do not target a replacement session");
            Touch(mix,1840,down);
            Meeting.Current=CallState.Sample;
            require(Touch(mix,1840,up)==mix && sessions.Selected==channelB && !panel.Touching,"meeting cancels mixer gesture");
            require(Tap(assistant,1930)==assistant,"block commands while meeting starts");
            Meeting.Current=null;
            require(Tap(assistant,400)==assistant && Tap(assistant,1950)==mix && Tap(assistant,50)==0,"assistant tabs and mixer");
            Touch(assistant,740,down);
            Touch(assistant,900,move,180);
            require(Touch(assistant,932,up,220)==assistant,"swipe from code back to chat");
            Touch(assistant,740,down);
            Touch(assistant,900,move,180);
            require(Touch(assistant,945,up,220)==0,"swipe from chat back home");
            require(Touch(assistant,300,up)==assistant && !panel.Touching,"ignore orphan release");
        }finally{Earbuds.Route=previous;Meeting.Current=call;}
    }
    static void CheckMusic(Action<bool,string> require)
    {
        HomeBar.Check();
        using(var frame=new System.Drawing.Bitmap(2008,60))
        using(var draw=System.Drawing.Graphics.FromImage(frame)){
            draw.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            foreach(var playing in new[]{false,true}){
                draw.Clear(System.Drawing.Color.Black);
                HomeBar.Draw(draw,2008,System.Drawing.Color.LightBlue,new AppStrip(2008),[],"",-1,null,
                    false,1,1,false,false,.6f,playing,false);
                require(frame.GetPixel(38,0).B==0 && frame.GetPixel(38,59).B==0 &&
                    Enumerable.Range(1,58).All(y=>frame.GetPixel(38,y).B>0),"58 painted rows and black edges");
                bool Bright(int x,int y)=>frame.GetPixel(x,y).B>120;
                var spanX=Enumerable.Range(955,99).Where(x=>Bright(x,30)).ToArray();
                var spanY=Enumerable.Range(0,60).Where(y=>Bright(1004,y)).ToArray();
                require(spanX.Length>0 && spanY.Length>0 &&
                    Math.Abs((spanX[^1]-spanX[0])-(spanY[^1]-spanY[0]))<=1 &&
                    Math.Abs(spanX[0]+spanX[^1]-2008)<=1 && Math.Abs(spanY[0]+spanY[^1]-60)<=1,
                    "round centred transport");
                require(Enumerable.Range(0,2008).All(x=>!Bright(x,0) && !Bright(x,59)),"no clipped Home glyphs");
            }
        }
        foreach(int width in new[]{2008,2170}){
            var layout=new BarLayout(width,60);
            int w=layout.ContentWidth;
            int[] map=[0,1,2,2,3,7,4,5,6,HomeBar.Music,12,8,9,10,11];
            require(Enumerable.Range(0,w).All(x=>HomeBar.Hit(x,w)==map[x*15/w]),"all home pixels");
            require(HomeBar.Hit(w/2,w)==5 && HomeBar.Hit(w*19/30,w)==HomeBar.Music,"centre and music");
            var tiles=new AppStrip(w);
            tiles.Reset(6);
            var order=new FavoriteDrag(w);
            order.Begin(0,w/10,0,6,tiles);
            order.Tick(519);
            require(!order.Active && !order.Move(w/4,519),"short swipe scrolls");
            order.Tick(730);
            require(!order.Active,"swipe cannot turn into a drag");
            order.Begin(0,w/10,0,6,tiles);
            order.Tick(520);
            require(order.Move(w/4,620) && order.Source==0 && order.Target==2 &&
                Enumerable.Range(0,6).Select(order.IndexAt).SequenceEqual(new[]{1,2,0,3,4,5}),"drag preview");
            order.Move(w/3-14,655);order.Tick(1100);order.Tick(1500);
            require(order.Offset==2 && order.Target==5,"auto scroll over last favorite");
            order.Move(w/2,1550);
            require(order.Source==order.Target,"leave strip to cancel");
            order.Begin(0,w/10,0,6,tiles);
            order.Tick(550);
            order.Move(w/2,640);
            order.Move(w/3-14,1420);
            require(order.Offset==0 && order.Target==3,"leaving the strip cannot arm edge scroll");
            order.Tick(1841);
            require(order.Offset==1 && order.Target==4,"continuous edge dwell required");
            order.Begin(6,w*11/24,0,6,tiles);
            order.Tick(700);
            require(order.Move(w/8,900) && order.Source==4 && order.Target==0 && order.IndexAt(1)==0,"reorder on full page");
            var swipe=new PageSwipe(w);
            swipe.Begin(0,w/2);
            swipe.Move(w/2-160,true);
            require(swipe.Destination(0,0)==1 && swipe.Destination(3,0)==3,"left swipe and stale page");
            swipe.Move(w/2,false);
            require(swipe.Moved && swipe.Destination(0,0)==0,"reversal cancels tap");
            swipe.Begin(0,w/2);
            swipe.Move(w/2+160,true);
            require(swipe.Destination(0,0)==3,"right to function keys");
            swipe.Begin(7,70);
            swipe.Move(230,true);
            require(swipe.Destination(7,0)==0,"menu back");
            swipe.Begin(4,70);
            swipe.Move(230,true);
            require(swipe.Destination(4,18)==18,"volume back to player");
        }
        require(!HomeBar.OpenMusic(499,false) && HomeBar.OpenMusic(500,false) && !HomeBar.OpenMusic(501,true),"Play touch and hold");
        foreach(var tab in Enum.GetValues<PodsPanel.Tab>()){
            var edges=PodsPanel.Edges(tab);
            require(PodsPanel.Hit(tab,-1)==-1 && PodsPanel.Hit(tab,2008)==-1 &&
                Enumerable.Range(0,edges.Length-1).All(i=>PodsPanel.Hit(tab,edges[i])==i && PodsPanel.Hit(tab,edges[i+1]-1)==i),"pods edges");
        }
        var route=new OutputInfo("Cuffie (AirPods Pro)",true,false,40,false,2,48000){Endpoint="a"};
        require(Earbuds.CanAdjust(route,route,false) && !Earbuds.CanAdjust(route,route,true) &&
            !Earbuds.CanAdjust(route,route with{Endpoint="b"},false) &&
            !Earbuds.CanAdjust(route,route with{Pods=false},false),"protect speaker and call");
        const string packet="""{"event":"state","dev_name":"AirPods Pro","connected":true,"anc":2,"allow_off":false,"conversational_awareness":true,"adaptive_volume":false}""";
        var live=PodsState.Parse(packet,route);
        require(live is {Mode:2,Voice:true,Personal:false} && live.Command(2)==null && live.Command(1)==null &&
            live.Command(9)==null && live.Command(3)=="""{"cmd":"set_anc","mode":3}""","noise commands");
        require(PodsState.Parse(packet.Replace("\"anc\":2","\"anc\":2,\"link_stale\":null"),route)==null &&
            PodsState.Parse(packet.Replace("\"anc\":2","\"anc\":2,\"mic_recording\":true"),route)==null,"reject unknown link or microphone active");
        require(live!.Confirms(5,live with{Voice=false}) && !live.Confirms(5,live) &&
            live.Confirms(6,live with{Personal=true}) && !live.Confirms(6,live with{Id="other",Personal=true}),"service acknowledgement");
        require(live!.Command(5)=="""{"cmd":"set_feature","feature":40,"on":false}""" &&
            live.Command(6)=="""{"cmd":"set_feature","feature":38,"on":true}""","conversation and personalized volume");
        require(PodsState.Parse(packet,route with{Title="Cuffie (AirPods Pro 2)"})==null &&
            PodsState.Parse(packet,route with{Pods=false})==null &&
            PodsState.Parse(packet.Replace("\"anc\":2","\"anc\":2,\"link_stale\":true"),route)==null &&
            PodsState.Parse(packet.Replace("\"anc\":2","\"anc\":0"),route)==null,"reject stale or unknown device");
        require(!live.Confirms(3,live) && live.Confirms(3,live with{Mode=3}) &&
            !live.Confirms(3,live with{Mode=3,Id="changed"}),"wait for headphone feedback");
        using(var quiet=new Sound()){
            var panel=new PodsPanel();
            int Tap(int start,int end){
                panel.Touch(start,TouchEventType.TouchDown,10,quiet);
                return panel.Touch(end,TouchEventType.TouchUp,20,quiet);
            }
            panel.Touch(260,TouchEventType.TouchDown,10,quiet);
            panel.Touch(335,TouchEventType.TouchMove,65,quiet);
            require(panel.Touch(530,TouchEventType.TouchUp,145,quiet)==0,"swipe back without mute");
            require(Tap(500,500)==19 && Tap(50,50)==19 && Tap(50,50)==0,"listen back home");
            require(Tap(30,1940)==19 && Tap(1940,1940)==18,"no cross key");
            require(Tap(1110,1110)==19 && Tap(50,50)==19 && Tap(50,50)==0,"battery back home");
        }
        var eq=new PresetRoute();
        var buds=new OutputInfo("Cuffie (AirPods Pro)",true,false,50,false,2,48000){Endpoint="a"};
        var mac=buds with {Pods=false,Title="Altoparlanti (Apple Audio Device)",Endpoint="b"};
        require(HomeBar.UsePods(buds,false) && !HomeBar.UsePods(mac,false) &&
            !HomeBar.UsePods(OutputInfo.Empty,false) && !HomeBar.UsePods(buds with{Volume=-1},false) &&
            !HomeBar.UsePods(buds,true),"one active Home audio control");
        require(PresetRoute.Choose(buds)==PresetRoute.Buds,"pick AirPods");
        require(PresetRoute.Choose(mac)==PresetRoute.Mac,"pick Mac");
        require(PresetRoute.Choose(mac with{Title="Speakers (Apple Audio Device)"})==PresetRoute.Mac,"English speakers");
        require(PresetRoute.Choose(mac with{Title="USB speakers"})=="" && PresetRoute.Choose(OutputInfo.Empty)=="","ignore other endpoints");
        require(!PresetRoute.Known("Flat") && !PresetRoute.Known("FarinaBook Mac 16 test"),"exact presets");
        require(!eq.Ready(PresetRoute.Mac,0,false,true),"stabilize output");
        require(!eq.Ready(PresetRoute.Mac,3000,true,true),"Webex foreground blocks EQ");
        require(!eq.Ready(PresetRoute.Buds,4000,true,false),"new output during meeting");
        require(!eq.Ready(PresetRoute.Buds,8000,false,false),"wait for Spotify");
        require(!eq.Ready(PresetRoute.Buds,8100,false,true),"delay after focus");
        require(eq.Ready(PresetRoute.Buds,10000,false,true),"apply after meeting");
        eq.Complete(PresetRoute.Buds,true);
        require(!eq.Ready(PresetRoute.Buds,11000,false,true),"no duplicate preset");
        require(!eq.Ready(PresetRoute.Mac,12000,false,true) && eq.Ready(PresetRoute.Mac,15000,false,true),"remove buds");
        eq.Complete(PresetRoute.Mac,false);
        require(!eq.Ready(PresetRoute.Mac,18000,false,true) && eq.Failed,"no retry loop");
        require(!eq.Ready("",19000,false,true) && !eq.Ready("",24000,false,true),"no fallback for HDMI");
        require(!eq.Ready(PresetRoute.Mac,25000,false,true) && !eq.Ready(PresetRoute.Buds,26000,false,true) &&
            !eq.Ready(PresetRoute.Buds,28000,false,true) && eq.Ready(PresetRoute.Buds,30000,false,true),"last output wins");
        require(MusicServices.Label("SpotifyAB.SpotifyMusic_demo!Spotify")=="Spotify","Spotify store");
        require(MusicServices.Label("AppleInc.AppleMusic_win!app")=="Apple Music","Apple Music");
        require(MusicServices.Label("YouTube-Music.exe")=="YouTube Music","YouTube music");
        require(MusicServices.IsMusic("Spotify.exe",null,null),"music fallback");
        require(MusicServices.IsMusic("Spotify.exe",null,Windows.Media.MediaPlaybackType.Video),"Spotify always has a still cover");
        require(!MusicServices.IsMusic("msedge.exe",null,Windows.Media.MediaPlaybackType.Video),"video remains video");
        require(MusicServices.Rank("Spotify.exe",null,true)>MusicServices.Rank("msedge.exe",Windows.Media.MediaPlaybackType.Video,true),"playing Spotify beats video");
        require(MusicServices.Rank("Spotify.exe",null,false)<MusicServices.Rank("brave.exe",null,true),"paused Spotify yields to playback");
        require(MusicServices.Destination(0,MusicDeck.Sample,false,false,false,false)==18,"automatic music");
        require(MusicServices.Destination(18,MusicDeck.Sample,true,false,false,false)==10,"Webex wins");
        require(MusicServices.Destination(18,MusicDeck.Sample,false,true,false,false)==0,"minimized meeting");
        require(MusicServices.Destination(0,MusicDeck.Sample,false,false,true,false)==0,"respect home");
        require(MusicServices.Destination(0,MusicDeck.Sample with {Playing=false},false,false,false,false)==0,"no takeover on pause");
        require(!MusicServices.IsMusic("brave.exe",null,null),"unknown browser retains video page");
        require(MusicServices.IsMusic("chrome.exe",null,Windows.Media.MediaPlaybackType.Music),"browser audio");
        require(MusicServices.Time(3662)=="1:01:02","music time");
        require(MusicServices.Clean("a\r\nb")=="a  b","single line");
        var sample=MusicDeck.Sample;
        var player=new Player{Current=sample};
        var deck=new MusicDeck();
        using var audio=new Sound();
        int Hit(int x,TouchEventType type,long time=15)=>deck.Touch(MusicDeck.Now,x,type,time,player,player.Current,audio);
        require(!player.CanSend(sample,Controls.Next),"no command without session");
        require(Hit(50,TouchEventType.TouchUp)==18,"orphan up");
        Hit(120,TouchEventType.TouchDown);
        Hit(180,TouchEventType.TouchMove,80);
        require(Hit(380,TouchEventType.TouchUp,135)==0,"player swipe back");
        Hit(120,TouchEventType.TouchDown);
        require(Hit(40,TouchEventType.TouchUp)==18,"reject crossing key");
        var previousOutput=Earbuds.Route;
        Earbuds.Route=new OutputInfo("Speakers",false,false,50,false,2,48000){Endpoint="test-speaker"};
        require(Enumerable.Range(1764,244).All(x=>MusicDeck.Hit(x,18)==8),"one output key across both former cells");
        Hit(1800,TouchEventType.TouchDown);
        require(Hit(1800,TouchEventType.TouchUp)==4,"music speaker opens volume");
        Hit(1810,TouchEventType.TouchDown);
        Earbuds.Route=Earbuds.Route with{Endpoint="different-speaker"};
        require(Hit(1810,TouchEventType.TouchUp)==18,"ignore speaker change during tap");
        Hit(1980,TouchEventType.TouchDown);
        Earbuds.Route=new OutputInfo("AirPods",true,false,50,false,2,48000){Endpoint="test-pods"};
        require(Hit(1980,TouchEventType.TouchUp)==18,"ignore output change during tap");
        Hit(1980,TouchEventType.TouchDown);
        require(Hit(1980,TouchEventType.TouchUp)==19,"headphone route from percentage");
        Earbuds.Route=previousOutput;
        Hit(1800,TouchEventType.TouchDown);
        player.Current=sample with {Id="new"};
        require(Hit(1800,TouchEventType.TouchUp)==18,"track changed");
        Hit(1800,TouchEventType.TouchDown);
        require(Hit(1800,TouchEventType.TouchUp,9000)==18,"expired press");
        Hit(1800,TouchEventType.TouchDown);
        Meeting.Current=CallState.Sample;
        require(Hit(1800,TouchEventType.TouchUp)==18,"meeting takes priority");
        Meeting.Current=null;
        require(MusicDeck.Ratio(1041,18)==0 && MusicDeck.Ratio(1450,18)==1,"music geometry");
        require(MusicDeck.Ratio(1480,19)==0 && MusicDeck.Ratio(1788,19)==1,"headphone geometry");
        require(MusicDeck.Hit(-1,18)==-1 && MusicDeck.Hit(2008,19)==-1,"reject outside");
        var pods=new OutputInfo("AirPods",true,false,50,false,2,48000);
        var speakers=pods with{Pods=false};
        require(Earbuds.ShouldPause(pods,speakers,true,false,sample),"pause on output switch");
        require(!Earbuds.ShouldPause(pods,speakers,true,true,sample),"do not pause in meeting");
        require(!Earbuds.ShouldPause(pods,speakers,false,false,sample),"pause opt-in");
        require(!Earbuds.ShouldPause(pods,speakers,true,false,sample with{Music=false}),"no auto pause video");
        byte[] data=new byte[27];data[0]=7;data[1]=25;data[3]=0x14;data[4]=0x20;data[5]=0x15;data[6]=0xa9;data[7]=0xb4;
        var left=PodLevels.Read(data);
        require(left is {Left:100,Right:90,Case:40,LPower:true,RPower:true,CPower:false},"pro 2");
        data[5]=0x75;data[6]=0x9a;
        var right=PodLevels.Read(data);
        require(left==right && NearbyPods.Combine([(20,21,left!),(20,117,right!)])==left,"mirrored buds");
        require(NearbyPods.Combine([(20,21,left!),(20,117,right! with{Right=20})])==null,"mixed pods");
        data[3]=0x24;require(PodLevels.Read(data)==left,"USB C model");
        data[6]=0xff; data[7]=0xff;require(PodLevels.Read(data)==null,"unknown battery");
        data[3]=1;data[6]=0x01;require(PodLevels.Read(data)==null && PodLevels.Read([7])==null,"invalid model or length");
    }

    internal static int Regression()
    {
        testing = true;
        string original = Environment.CurrentDirectory;
        var test = Directory.CreateTempSubdirectory("FarinaBook-check-");
        int count = 0;
        void Require(bool ok, string name)
        {
            if (!ok) throw new InvalidOperationException(name);
            count++;
        }
        try
        {
            Directory.SetCurrentDirectory(test.FullName);
            CheckPanels(Require);
            CheckTools(Require);
            FeatureCenter.CheckModules(Require);
            CheckMusic(Require);
            Require(Swipe.Tests(), "gestures");
            FnOverlay.Check();
            AppStrip.Check();
            Require(MeetingMonitor.Service("Zoom")=="Zoom" && MeetingMonitor.Service("CiscoCollabHost")=="Webex" &&
                MeetingMonitor.Service("MS-Teams")=="Teams" && MeetingMonitor.Service("chrome")==null,"app allowlist");
            var buttons = new MeetingMonitor.Buttons();
            buttons.Add("Disattiva audio (Ctrl+M)",true,null);
            buttons.Add("Start video",true,null);
            buttons.Add("Join meeting",true,null);
            Require(buttons.Recognized && !buttons.Joined && buttons.On==1,"prejoin state");
            buttons.Add("Lascia riunione",true,null);
            Require(buttons.Joined && (buttons.Caps & 511)==19,"Webex IT leave without article");
            buttons.Add("End meeting for all",true,null);
            buttons.Add("Share",false,null);
            buttons.Add("Mute",true,null);
            Require(buttons.Joined && (buttons.Caps & 511)==18,"disabled/ambiguous");
            long now=Environment.TickCount64;
            void Report(string id,bool joined,bool visible,bool focused,bool pip=false) =>
                MeetingMonitor.Update(id,id,"Webex",joined,pip,511,3,visible,focused,0,(_,_)=>{});
            void Select(bool panel=false,bool web=true) => MeetingMonitor.Select(100,panel,web,now);
            Report("a",false,true,true);
            Select();
            Require((int)Meeting.Current.Caps==3,"lobby allowed mask");
            Report("a",true,true,true);
            Select();
            var active=Meeting.Current;
            Report("a",true,true,false);
            MeetingMonitor.Select(0,false,false,now);
            Select(true,false);
            Require(Meeting.Current==active,"Win+A keeps foreground through transient focus loss");
            Select(false,false);
            Require(Meeting.Current==null && Meeting.InBackground,"Home on app switch");
            Select(true,false);
            Require(Meeting.Current==null,"Win+A after switching to another app");
            Report("a",true,true,true);
            Select();
            Report("a",true,true,false);
            MeetingMonitor.Select(101,false,true,now);
            Select(true,false);
            Require(Meeting.Current==null,"other browser window clears previous meeting");
            Report("a",true,false,false,true);
            Select(false,false);
            Require(Meeting.Current?.Pip==true,"PiP");
            Report("secondPip",true,false,false,true);
            Select(false,false);
            Require(Meeting.Current?.Id=="a","second PiP must not steal controls");
            MeetingMonitor.Remove("secondPip");
            Report("b",true,true,true);
            Select();
            Require(Meeting.Current?.Id=="b","foreground priority");
            var bar=new MeetingBar();
            int commands=0;
            Meeting.Dispatch=(_,key)=>commands++;
            void Touch(TouchEventType type,int x,long tick) => bar.Touch(Meeting.Current,type,x,2008,tick,_=>{});
            void Hold(int duration) {
                Touch(TouchEventType.TouchDown,1888,0);
                Touch(TouchEventType.TouchUp,1888,duration);
            }
            Hold(1199);
            Hold(1200);
            Hold(1799);
            Hold(8001);
            Require(commands==0,"reject old threshold, 1799 ms and expired leave");
            Touch(TouchEventType.TouchDown,1888,0);
            Touch(TouchEventType.TouchMove,700,460);
            Touch(TouchEventType.TouchUp,1888,2100);
            Require(commands==0,"short or cancelled leave");
            Touch(TouchEventType.TouchDown,1888,0);
            MeetingMonitor.Update("b","b","Webex",true,false,3,3,true,true,0,(_,_)=>{});
            Select();
            Touch(TouchEventType.TouchMove,1888,1000);
            Report("b",true,true,true);
            Select();
            Touch(TouchEventType.TouchUp,1888,2150);
            Require(commands==0,"leave cancelled when toolbar disappears");
            Hold(1800);
            Require(commands==1,"exactly 1800 ms to leave");
            Touch(TouchEventType.TouchDown,460,0);
            MeetingMonitor.Remove("b");
            Select();
            Touch(TouchEventType.TouchUp,460,300);
            Require(commands==1,"session changed");
            MeetingMonitor.Select(100,false,true,now+6000);
            Require(Meeting.Current==null && !Meeting.InBackground,"heartbeat expired");
            Meeting.Dispatch=null;
            foreach (int length in new[]{-1,0,1,4097}) {
                using var bad=new MemoryStream(BitConverter.GetBytes(length));
                bool rejected=false;
                try { MeetingBridge.Read(bad,CancellationToken.None).GetAwaiter().GetResult(); }
                catch(InvalidDataException) { rejected=true; }
                Require(rejected,"reject invalid message length");
            }
            MeetingBridge.Check().GetAwaiter().GetResult();
            Require(MeetingBridge.Forward("chrome-extension://other/").GetAwaiter().GetResult()==2,"origin");
            var win = new FarinaBook();
            var box = win.Box(win.root, 0, 0, 30, 30, 0, Brushes.Transparent);
            int clicks = 0;
            win.Click(box, () => clicks++, "dummy");
            ((Border)box.Parent).RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, MouseButton.Left)
                { RoutedEvent = UIElement.MouseLeftButtonUpEvent });
            Require(clicks == 0, "orphan mouse-up");
            win.Close();

            var left = new Rect(-1920, -160, 1920, 1040);
            var position = ClampToWorkArea(left, new Point(-1600, 880), 356, 400);
            Require(position == new Point(-1920, 468), "monitor left of primary");
            Require(ClampToWorkArea(left,new Point(-480,0),356,400).Y == -160, "monitor above primary");

            File.WriteAllText("status.txt", "Live 2008x60 frame=100");
            Require(HaloEngine.Status == "", "stale log");
            using (var channel = new PanelLink())
            {
                channel.Online("Live frame=101");
                Require(channel.Status == "Live frame=101", "live heartbeat");
                channel.Offline();
                Require(channel.Status.Length == 0, "transport dropped");
                channel.Reconnect();
                Require(channel.WaitForRetry(CancellationToken.None, 1000) && !channel.TakeReconnect(), "retry consumed once");
                channel.Reconnect();
                Require(channel.TakeReconnect() && !channel.TakeReconnect(), "connected reset");
                channel.Edit(); channel.Edit();
                Require(channel.TakeEdit() && !channel.TakeEdit(), "duplicate picker requests");
                Require(!channel.WaitForRetry(new CancellationToken(true), 1000), "worker stop");
            }
            Require(!File.Exists("reconnect.flag") && !File.Exists("open-favorites.flag"), "no stale commands");

            const string file = "preferiti.json";
            foreach (string input in new[]{"[null]", "{", "null", "[{}]", "[{\"Name\":\"\",\"Path\":\"app\"}]"})
            {
                File.WriteAllText(file, input);
                var favorites = new Favorites();
                favorites.Load(false);
                Require(favorites.Tiles.Length == 0 && favorites.Note != "" && File.ReadAllText(file) == input, "invalid list");
            }
            var store = new Favorites();
            File.Delete(file);
            store.Save([]);
            store.Save([new Entry("Game", global::Favorites.Fortnite)]);
            Require(global::Favorites.Parse(File.ReadAllText(file)).Single().Path == global::Favorites.Fortnite, "Epic favorite");
            Require(File.ReadAllText(file + ".bak") == "[]", "backup");
            File.WriteAllText(file, "{");
            var recovered = new Favorites();
            recovered.Load(false);
            recovered.Save([]);
            Require(File.ReadAllText(file + ".damaged") == "{" && File.ReadAllText(file + ".bak") == "[]", "recovery");
            var apps=new[]{new Entry("one","1"),new Entry("two","2"),new Entry("three","3")};
            store.Save(apps);
            using(var icon=new System.Drawing.Bitmap(2,2)){
                var before=store.Tiles=apps.Select(a=>new Tile(a,icon)).ToArray();
                Require(store.Reorder(before,0,2) && global::Favorites.Parse(File.ReadAllText(file)).Select(e=>e.Name)
                    .SequenceEqual(new[]{"two","three","one"}),"persistent reorder");
                Require(!store.Reorder(before,2,1) && !store.Reorder(store.Tiles,1,1),"stale or unchanged drag");
                Require(global::Favorites.Parse(File.ReadAllText(file+".bak")).SequenceEqual(apps),"reorder backup");
            }
            var queue = new Adjustments();
            var calls = new List<int>();
            Task Apply(bool keys, int n)
            {
                calls.Add(keys ? -n : n);
                if (calls.Count == 1)
                {
                    _ = queue.Set(false, 40, Apply, Fail);
                    _ = queue.Set(true, 10, Apply, Fail);
                    _ = queue.Set(true, 30, Apply, Fail);
                }
                return Task.CompletedTask;
            }
            void Fail(Exception e) => throw new InvalidOperationException("slider queue", e);
            queue.Set(false, 15, Apply, Fail).GetAwaiter().GetResult();
            Require(!queue.Running && calls.SequenceEqual(new[]{15,-30,40}), "both slider targets");
            File.WriteAllText("ready.txt", HardwareSetup.Version);
            Require(!HardwareSetup.Installed(test.FullName), "incomplete build");
            foreach(string name in new[]{"FarinaBook.exe","FarinaBook.dll","HaloDeck.dll","HidSharp.dll","FarinaBook.deps.json","FarinaBook.runtimeconfig.json"})
                File.WriteAllText(name, "fixture");
            Require(HardwareSetup.Installed(test.FullName), "complete manifest");
            File.WriteAllText("ready.txt", "0.8.0");
            Require(!HardwareSetup.Installed(test.FullName), "obsolete marker");
            Console.WriteLine($"Passed {count} checks plus Fn and strip tests.");
            return 0;
        }
        catch (Exception e)
        {
            Console.Error.WriteLine(e);
            return 1;
        }
        finally
        {
            Directory.SetCurrentDirectory(original);
            foreach (var f in test.GetFiles()) f.Delete();
            test.Delete();
        }
    }
}
