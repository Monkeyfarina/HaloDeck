using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;

partial class FarinaBook
{
    CallState? drawnCall;
    TextBlock? clock;
    void FollowCall(IntPtr h, bool quick)
    {
        MeetingMonitor.Tick(h, quick || (dock && h==new System.Windows.Interop.WindowInteropHelper(this).Handle));
        if (!dock || dragging || Mouse.Captured!=null || Mouse.LeftButton==MouseButtonState.Pressed || popup>0) return;
        var call = Meeting.Current;
        if(page==10) {
            if (drawnCall != call) {
                if(call==null && drawnCall!=null) Navigate(0);
                else Draw();
            } else if(clock!=null && call?.Joined==true) clock.Text = call.Time;
        } else if (page==0 && call!=null && drawnCall?.Id!=call.Id) Navigate(10);
    }

    void MeetingPanel()
    {
        var call = drawnCall = Meeting.Current;
        clock=null;
        if(call==null) {
            var info=Box(root,14,ry,328,108,7,C(card),true);
            Dot(info,14,20,false);
            Text(info,T("In attesa di una riunione","Waiting for a meeting"),33,13,14,ink,true);
            Text(info,"Webex   ·   Meet   ·   Teams   ·   Zoom",14,44,13,sub);
            Text(info,T("Apri l’anteprima o la chiamata in primo piano.","Bring the lobby or call to the front."),14,71,13,sub);
            ry+=119;
            Text(root,T("Estensione per Brave, Chrome ed Edge","Brave, Chrome and Edge extension"),16,ry,13,ink,true);
            ry+=28;
            Text(root,T("1. Apri Estensioni e attiva la modalità sviluppatore.","1. Open Extensions and turn on Developer mode."),16,ry,13,sub);
            ry+=23;
            Text(root,T("2. Scegli Carica estensione non pacchettizzata.","2. Choose Load unpacked."),16,ry,13,sub);
            ry+=23;
            Text(root,T("3. Seleziona la cartella e ricarica la scheda.","3. Pick this folder and reload your tab."),16,ry,13,sub);
            ry+=34;
            Row(T("Estensione","Extension"),T("Apri cartella","Open folder"),()=>{
                if (MeetingBridge.Register(false)!=0) throw new IOException(T("Collegamento non riuscito.","Could not register the browser connection."));
                Process.Start(new ProcessStartInfo(MeetingBridge.Folder){ UseShellExecute=true });
            });
            return;
        }
        var header=Box(root,14,ry,328,44,6,C(card),true);
        Dot(header,14,18,call.Joined);
        Text(header,call.Service+(call.Pip ? "   ·   PiP" : ""),32,10,15,ink,true);
        clock=Text(header,call.Joined ? call.Time : T("Prima di entrare","Before joining"),163,12,13,sub,true,147);
        clock.TextAlignment=TextAlignment.Right;
        ry+=53;
        void Tile(int n,CallKey key,string glyph,string label)
        {
            bool enabled=call.Has(key), on=call.Active(key);
            var button=Box(root,14+(n%2)*168,ry+(n/2)*50,160,43,6,C(card),true);
            string color=on ? accent : sub;
            var icon=Text(button,glyph,11,11,17,color,false,0,true);
            if(key==CallKey.Hand) icon.FontFamily=new System.Windows.Media.FontFamily("Segoe UI Symbol");
            Text(button,label,37,11,13,ink,on,117);
            if(!enabled) ((Border)button.Parent).Opacity=.44;
            else { Hot(button); Click(button,()=>Meeting.Send(call,key),label); }
        }
        string ToggleText(CallKey key,string name) => name + (!call.Has(key) ? "" : call.Active(key) ? "  ·  On" : "  ·  Off");
        Tile(0,CallKey.Mic,call.Active(CallKey.Mic)?"\uE720":"\uEC54",ToggleText(CallKey.Mic,"Mic"));
        Tile(1,CallKey.Cam,"\uE714",ToggleText(CallKey.Cam,"Video"));
        Tile(2,CallKey.Share,"\uE72D",call.Active(CallKey.Share)?T("Interrompi","Stop sharing"):T("Condividi","Share"));
        Tile(3,CallKey.Hand,"\u270B",call.Active(CallKey.Hand)?T("Abbassa mano","Lower hand"):T("Alza mano","Raise hand"));
        Tile(4,CallKey.People,"\uE716",T("Partecipanti","Participants"));
        Tile(5,CallKey.Chat,"\uE8BD","Chat");
        Tile(6,CallKey.React,"\uE76E",T("Reazioni","Reactions"));
        Tile(7,CallKey.Captions,"\uE7F0",ToggleText(CallKey.Captions,T("Sottotitoli","Captions")));
        ry+=200;
        Range(T("Volume di sistema","System volume"),volume,0,100,n=>Sound(false,n),true);
        if (!call.Has(CallKey.Leave)) return;
        var end=Box(root,14,ry,328,44,6,C(dark?"57252D":"FCE7EA"));
        var progress=Box(end,0,39,0,4,2,C("D83B48"));
        var label=Text(end,T("Tieni premuto per uscire   ·   1,2 s","Hold to leave   ·   1.2 s"),0,11,14,dark?"FFB4B9":"A21B32",true,328);
        label.TextAlignment=TextAlignment.Center;
        var border=(Border)end.Parent;
        border.Cursor=Cursors.Hand;
        long start=0;
        var timer=new DispatcherTimer {Interval=TimeSpan.FromMilliseconds(33)};
        timer.Tick+=(_,_)=>{
            long held=Environment.TickCount64-start;
            var current=Meeting.Current;
            if(held>8000 || !border.IsVisible || current?.Id!=call.Id || !current.Has(CallKey.Leave)) { border.ReleaseMouseCapture(); timer.Stop(); return; }
            ((Border)progress.Parent).Width=328*Math.Clamp(held/(double)Meeting.Hold,0,1);
            if(held>=Meeting.Hold) label.Text=T("Rilascia per uscire","Release to leave");
        };
        border.MouseLeftButtonDown+=(_,e)=>{
            e.Handled=true;
            if(!border.CaptureMouse()) return;
            start=Environment.TickCount64;
            timer.Start();
        };
        border.MouseMove+=(_,e)=>{
            if (border.IsMouseCaptured && !new Rect(border.RenderSize).Contains(e.GetPosition(border))) border.ReleaseMouseCapture();
        };
        border.LostMouseCapture+=(_,_)=>{
            timer.Stop();
            ((Border)progress.Parent).Width=0;
            label.Text=T("Tieni premuto per uscire   ·   1,2 s","Hold to leave   ·   1.2 s");
        };
        border.MouseLeftButtonUp+=(_,e)=>{
            if(!border.IsMouseCaptured) return;
            e.Handled=true;
            border.ReleaseMouseCapture();
            if(new Rect(border.RenderSize).Contains(e.GetPosition(border)))
                Meeting.Send(call,CallKey.Leave,Environment.TickCount64-start);
        };
        ry+=52;
    }
}
