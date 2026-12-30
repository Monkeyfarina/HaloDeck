using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Linq;
using System.Net;
using WindowsTouchBar.Events;

// Run only inside Regression's temporary directory. No power changes, network, key presses or captures.
internal sealed partial class FeatureCenter
{
    internal static void CheckModules(Action<bool,string> require){
        var baseline=Features.Settings;
        var all=baseline with{Enabled=uint.MaxValue};
        const string file="suite-v1.json";
        try{
            require(Features.All.Length==32 && Features.All.Select((a,i)=>(int)a.Id==i).All(x=>x),"all 32 module ids");
            require(Features.All.Select(x=>x.Title).Distinct().Count()==32 && Features.Bit(Mod.Updates)==0x80000000 && Features.Bit((Mod)32)==0,"bit mask");
            require(new[]{Mod.Connect,Mod.Spectrum,Mod.Updates,Mod.Clips,Mod.Capture,Mod.Translate,Mod.Files,Mod.Plugins,Mod.Discord}.All(id=>!Features.On(id)),"opt-in defaults");
            require(Features.Layout(all).Distinct().Count()==32 && !Features.Layout(all with{Enabled=0}).Any(),"all on/off");
            require(Features.Layout(all with{Order=[9,2,12]}).Take(3).SequenceEqual(new[]{Mod.Desktops,Mod.Thermal,Mod.Emoji}),"studio order");
            foreach(var mod in Features.All){
                var mask=all with{Enabled=uint.MaxValue^Features.Bit(mod.Id)};
                require(Features.Layout(mask).Count()==31 && !Features.Layout(mask).Contains(mod.Id),"independent switch "+mod.Id);
            }
            Features.Save(all with{Order=[1,3,7],Theme=2});Features.Load();
            require(Features.On(Mod.Updates) && Features.Settings.Order.SequenceEqual(new[]{1,3,7}) && Features.Settings.Theme==2,"persist settings");
            Features.Save(baseline);
            require(Features.Read(file+".bak").Enabled==uint.MaxValue,"previous settings retained");
            foreach(var bad in new[]{baseline with{Order=[3,3]},baseline with{Version=3},baseline with{Order=[32]},baseline with{FlowTarget=(int)Mod.Connect},baseline with{Zoom=0}}){
                bool failed=false;try{Features.Save(bad);}catch(InvalidDataException){failed=true;}
                require(failed && Features.Read(file).Enabled==baseline.Enabled && Features.Settings.Enabled==baseline.Enabled,"reject invalid preferences");
            }
            File.WriteAllText(file,"{");Features.Load();
            require(Features.Settings.Enabled==Features.Defaults,"corrupt file falls back safely");
            Features.Save(all);
            require(AddOnPages.Parse(AddOnPages.Example).Length==3,"safe add-on");
            foreach(string blocked in new[]{"Connect","Capture","Updates","Translate","AI;run","Power","Spectrum","99","3"}){
                bool rejected=false;try{AddOnPages.Parse("[{\"label\":\"test\",\"page\":\""+blocked+"\"}]");}catch{rejected=true;}
                require(rejected,"block add-on "+blocked);
            }
            require(ReleaseCheck.Parse("v1.2.3")!=null && ReleaseCheck.Parse("v1.2.3/../abc")==null &&
                ReleaseCheck.Matches("sha256:"+new string('a',64),new string('A',64)) &&
                !ReleaseCheck.Matches(null,"aaa") && !ReleaseCheck.Matches("sha256:"+new string('a',64),new string('b',64)),"release version and digest");
            require(Diagnostics.Local(IPAddress.Parse("192.168.3.4")) && Diagnostics.Local(IPAddress.Parse("172.31.0.5")) &&
                !Diagnostics.Local(IPAddress.Parse("172.32.0.2")) && !Diagnostics.Local(IPAddress.Any) && !Diagnostics.Local(IPAddress.Loopback),"local interface only");
            var here=IPAddress.Parse("192.168.1.20");
            require(Remote.SameNetwork(here,24,IPAddress.Parse("192.168.1.6")) && !Remote.SameNetwork(here,24,IPAddress.Parse("192.168.2.1")),"remote requires local subnet");
            require(!Remote.SameNetwork(here,25,IPAddress.Parse("192.168.1.200")) && !Remote.SameNetwork(here,24,here) &&
                !Remote.SameNetwork(here,0,IPAddress.Parse("10.0.0.3")) && !Remote.SameNetwork(here,24,IPAddress.IPv6Loopback),"remote rejects incorrect prefixes or address family");
            require(Remote.Command("GET /play HTTP/1.1")==Controls.None && Remote.Command("POST /stop HTTP/1.1")==Controls.None &&
                Remote.Command("POST /play HTTP/1.1")==Controls.Toggle && Remote.Command("POST /next HTTP/1.1")==Controls.Next &&
                Remote.Command("POST /previous HTTP/1.1")==Controls.Prev,"media allowlist");
            require(Energy.Caps("eco")== (55,75) && Energy.Caps("mid")== (80,100),"conservative software profiles");
            var trend=new Discharge();
            require(trend.Observe(90,false,0)<0 && trend.Observe(89,false,60000)<0 && trend.Observe(88,false,120000)==88 &&
                trend.Observe(88,true,130000)<0 && trend.Observe(85,false,180000)<0 && trend.Observe(80,false,900000)<0,"battery samples, AC reset and suspend");
            require(DeskTools.FeatureCell(109)==0 && DeskTools.FeatureCell(110)==1 && DeskTools.FeatureCell(220)==2 &&
                DeskTools.FeatureCell(1670)==7 && DeskTools.FeatureCell(2007)==9 && DeskTools.FeatureCell(2008)==-1,"strip bounds");
            require(DeskTools.ItemIndex(4,0,1,false)==0 && DeskTools.ItemIndex(2,0,1,false)==-1 &&
                DeskTools.ItemIndex(2,0,1,true)==0 && DeskTools.ItemIndex(5,5,9,false)==8,"center short toolbars");
            foreach(int n in new[]{1,2,3,4,5,6,7,8,9,10}){
                int offset=n>5?5:0;
                var cells=Enumerable.Range(220,1450).Select(x=>DeskTools.ItemIndex(DeskTools.Hit(x,n,offset),offset,n,false)).ToArray();
                var first=Array.FindIndex(cells,c=>c>=0);
                int last=Array.FindLastIndex(cells,c=>c>=0);
                require(first==cells.Length-1-last && Enumerable.Range(offset,n-offset).All(i=>cells.Count(x=>x==i)==290),"symmetric targets "+n);
            }
            require(DeskTools.MediaPage(DeskTools.Office,true)==0 && DeskTools.MediaPage(DeskTools.Office,false)==DeskTools.Office
                && DeskTools.MediaPage(10,true)==10,"browser gives way to music, preserve calls");
            require(DeskTools.SamplesCpu(DeskTools.Game) && DeskTools.SamplesCpu(DeskTools.Library) && !DeskTools.SamplesCpu(0),"sample CPU only when needed");
            require(WorkContext.KeysFor(DeskKind.Browser).Length==5 && WorkContext.KeysFor(DeskKind.Discord).Length==5 &&
                !new WorkContext(DeskKind.Browser,0).Send(1) && !WorkContext.InsertEmoji(0,"x"),"foreground safety");
            var tools=new DeskTools();long time=25000;
            int page=0;
            void Tick(bool fn=false,bool meeting=false){page=tools.Tick(page,time+=900,fn,meeting,false,false);}
            void Finger(TouchEventType kind,int x){page=tools.Touch(page,kind,x,2008,time+=50,null!);}
            void TapKey(int x){Finger(TouchEventType.TouchDown,x);Finger(TouchEventType.TouchUp,x);}
            DeskTools.ShowFeature();Tick(true);require(page==0,"Fn holds current page");Tick();
            require(page==DeskTools.Library && tools.Selected==null,"library opens after Fn");
            int priorLayout=tools.Epoch;
            Finger(TouchEventType.TouchDown,1500);Finger(TouchEventType.TouchMove,900);Finger(TouchEventType.TouchUp,850);
            require(tools.Index==5 && tools.Selected==null,"swipe without invoking");
            require(tools.Epoch>priorLayout,"invalidate queued events after horizontal swipe");
            priorLayout=tools.Epoch;
            TapKey(300);require(tools.Epoch>priorLayout,"invalidate queued events on a new module");require(tools.Selected==Mod.Browser,"module on page two");
            TapKey(150);require(tools.Selected==null && tools.Index==5,"back preserves page");
            DeskTools.ShowFeature(Mod.Spectrum);Tick();
            require(tools.Listening(page) && !tools.Listening(3) && !tools.Listening(10),"spectrum lifecycle");
            Meeting.Current=CallState.Sample;
            require(!tools.Listening(page),"spectrum off in call");Meeting.Current=null;
            Features.Save(baseline);Tick();
            require(tools.Selected==null && !tools.Listening(page),"disable active module");
            DeskTools.ShowFeature(Mod.Spectrum);Tick();require(tools.Selected==null,"block disabled shortcut");
            DeskTools.ShowFeature(Mod.Emoji);Tick(false,true);Tick();
            require(tools.Selected==null,"clear stale request on meeting");
            Finger(TouchEventType.TouchDown,400);Features.Save(all);Finger(TouchEventType.TouchUp,400);
            require(!tools.Touching && tools.Selected==null,"cancel in-flight touches when settings change");
            Tick();TapKey(30);require(page==0,"library home");
            var window=new FeatureCenter(false);
            window.search.Text="FarinaPower";
            require(window.body.Children.OfType<Border>().Count()==1,"search filter");
            window.search.Clear();
            require(window.body.Children.OfType<Border>().Count()==32,"all cards visible");
            foreach(var f in Features.All){
                window.Visit(f.Id);
                var size=new Size(780,570);window.root.Measure(size);window.root.Arrange(new Rect(size));window.root.UpdateLayout();
                require(window.heading.Text==f.Title && window.body.Children.Count>2 && window.root.DesiredSize.Width<=780,"render detail "+f.Title);
            }
            window.Visit(null);
            var card=window.body.Children.OfType<Border>().Skip(1).First();
            ((Button)((DockPanel)card.Child).Children[0]).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            require(!Features.On(Mod.Health) && Features.On(Mod.Power),"toggle actual UI");
            window.Group(-2);
            require(window.body.Children.OfType<Border>().Count()==31,"enabled-only filter");
            window.Close();
        }finally{
            Meeting.Current=null;
            Features.Save(baseline);
        }
    }
}
