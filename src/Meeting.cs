using WindowsTouchBar.Events;
using System.Drawing.Drawing2D;

[Flags]
internal enum CallKey { Mic=1, Cam=2, Share=4, Hand=8, Leave=16, Chat=32, React=64, People=128, Captions=256 }

internal sealed record CallState(string Id, string Service, bool Joined, bool Pip, CallKey Caps, CallKey On, long Started)
{
    internal static CallState Sample => new("demo","Webex",true,false,(CallKey)511, CallKey.Mic | CallKey.Hand, Environment.TickCount64-252000);
    internal bool Has(CallKey key) => (Caps & key) != 0;
    internal bool Active(CallKey key) => (On & key) != 0;
    internal string Time {
        get {
            var t = TimeSpan.FromMilliseconds(Math.Max(0, Environment.TickCount64 - Started));
            return t.ToString(t.TotalHours >= 1 ? @"hh\:mm\:ss" : @"mm\:ss");
        }
    }
}

// One immutable view shared by the WPF and USB threads. A press targets the state
// visible on pointer down, even if a different meeting takes focus before release.
internal static class Meeting
{
    internal const int Hold = 1800;
    internal static volatile CallState? Current;
    internal static volatile bool InBackground;
    internal static Action<CallState,CallKey>? Dispatch;
    internal static bool Send(CallState? seen, CallKey key, long duration = 0)
    {
        var current = Current;
        if (seen == null || current == null || current.Id != seen.Id || current.Joined != seen.Joined ||
            !current.Has(key) || !seen.Has(key) || seen.Active(key) != current.Active(key) ||
            (key == CallKey.Leave && (!seen.Joined || duration < Hold || duration > 8000))) return false;
        Dispatch?.Invoke(current,key);
        return true;
    }
}

internal sealed class MeetingBar
{
    static readonly int[] edges = [0, 344, 572, 810, 1082, 1306, 1756, 2008];
    static readonly CallKey[] keys = [0, CallKey.Mic, CallKey.Cam, CallKey.Share, CallKey.Hand, 0, CallKey.Leave];
    int pressed = -1;
    long start;
    CallState? seen;
    internal void Cancel() { pressed = -1; seen = null; }
    internal void Sync(CallState call,long now)
    {
        if (pressed<1) return;
        var key=keys[pressed];
        if (seen==null || call.Id!=seen.Id || call.Joined!=seen.Joined || now-start>8000 ||
            (key!=0 && (!call.Has(key) || call.Active(key)!=seen.Active(key)))) Cancel();
    }
    internal void Touch(CallState call, TouchEventType type, int x, int w, long now, Action<float> volume)
    {
        x = x * 2008 / w;
        int cell = Array.FindIndex(edges, edge => x < edge) - 1;
        if (type == TouchEventType.TouchDown) {
            Cancel();
            if (cell < 1 || (cell != 5 && !call.Has(keys[cell]))) return;
            if (cell == 5 && (x < 1380 || x > 1660)) return;
            pressed = cell;
            seen = call;
            start = now;
        }
        Sync(call,now);
        if (pressed < 1) return;
        if (cell != pressed) { Cancel(); return; }
        if (cell == 5) volume(Math.Clamp((x-1380)/280f,0,1));
        if (type == TouchEventType.TouchUp) {
            if (cell != 5) Meeting.Send(seen, keys[cell], now-start);
            Cancel();
        }
    }
    internal void Draw(Graphics g, int w, CallState call, float volume, bool muted, long now)
    {
        Sync(call,now);
        var save = g.Save();
        g.ScaleTransform(w / 2008f, 1);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using var font = new Font("Segoe UI Semibold",25,GraphicsUnit.Pixel);
        using var symbol = new Font("Segoe Fluent Icons",31,GraphicsUnit.Pixel);
        using var hand = new Font("Segoe UI Symbol",30,GraphicsUnit.Pixel);
        using var fmt = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
        void Label(string s, float x, float width, int rgb = 0xF5F7FB, bool icon = false)
        {
            using var brush = new SolidBrush(Color.FromArgb(255,Color.FromArgb(rgb)));
            g.DrawString(s, s=="\u270B" ? hand : icon ? symbol : font, brush, new RectangleF(x,0,width,58), fmt);
        }
        void Pill(int x, int y, int width, int height, int color)
        {
            if (width <= 0) return;
            if(height==52){DeckFrame.Draw(g,x,width,Color.FromArgb(255,Color.FromArgb(color)));return;}
            using var brush = new SolidBrush(Color.FromArgb(255,Color.FromArgb(color)));
            using var path = new GraphicsPath();
            int d = Math.Min(width, height);
            path.AddRoundedRectangle(new Rectangle(x,y,width,height),new Size(d,d));
            g.FillPath(brush,path);
        }
        string T(string it, string en) => UiLanguage.T(it,en);
        Pill(4,4,330,52,0x141E29);
        Pill(23,24,12,12,call.Joined ? 0x58DBB3 : 0xFFCA78);
        Label(call.Service + (call.Pip ? " · PiP" : ""),39,162);
        Label(call.Joined ? call.Time : T("Ingresso","Lobby"),193,130,0xA9CBF3);
        void Key(int i, string glyph, string title)
        {
            var key = keys[i];
            int x = edges[i]+4, width = edges[i+1]-edges[i]-8;
            bool enabled = call.Has(key), on = call.Active(key);
            int color = !enabled ? 0x727882 : i==6 ? 0xFFB8BD : on ? 0x76E2CC : i<=2 ? 0xFFB8BD : 0xB6D7FF;
            Pill(x,4,width,52, pressed==i ? 0x384353 : !enabled ? 0x121417 : i==6 ? 0x551E29 : on ? 0x11312F : 0x20232A);
            Label(glyph,x+11,48,color,true);
            Label(title,x+54,width-68,!enabled ? color : 0xF3F4F7);
            if (i==6 && pressed==6) Pill(x+16,50,(int)((width-32)*Math.Clamp((now-start)/(double)Meeting.Hold,0,1)),4,0xFF8A96);
        }
        Key(1,call.Active(CallKey.Mic) ? "\uE720" : "\uEC54", !call.Has(CallKey.Mic) ? "Mic  —" : call.Active(CallKey.Mic) ? "Mic  ·  On" : "Mic  ·  Off");
        Key(2,"\uE714",!call.Has(CallKey.Cam) ? "Video  —" : call.Active(CallKey.Cam) ? "Video  ·  On" : "Video  ·  Off");
        Key(3,"\uE72D",call.Active(CallKey.Share) ? T("Interrompi","Stop sharing") : T("Condividi","Share"));
        Key(4,"\u270B",call.Active(CallKey.Hand) ? T("Abbassa","Lower hand") : T("Alza mano","Raise hand"));
        DeckFrame.Draw(g,edges[5]+4,edges[6]-edges[5]-8,DeckFrame.Slate);
        Label(muted ? "\uE74F" : "\uE767",1312,60,0xC5D8F7,true);
        Pill(1380,26,280,8,0x363C46);
        if (volume >= 0) {
            int fill = (int)(280 * Math.Clamp(volume,0,1));
            Pill(1380,26,fill,8,0x99C8FF);
            Pill(1364+fill,14,32,32,0xF6F8FF);
        }
        Label(volume < 0 ? "—" : Math.Round(volume*100)+"%",1672,82);
        Key(6,"\uE778",T("Esci","Leave"));
        g.Restore(save);
    }
    internal static void Preview(bool wide)
    {
        using var b = new Bitmap(2008,60);
        using (var g = Graphics.FromImage(b)) {
            g.Clear(Color.Black);
            new MeetingBar().Draw(g,2008,CallState.Sample,.52f,false,Environment.TickCount64);
        }
        using var frame = new Bitmap(wide ? BarLayout.Wide : BarLayout.Compact, BarLayout.Height);
        new BarLayout(frame.Width, frame.Height).Compose(frame, b);
        frame.Save("meeting.png", System.Drawing.Imaging.ImageFormat.Png);
    }
}
