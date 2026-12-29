using System.Drawing.Drawing2D;
using WindowsTouchBar.Events;

// 58 physical pixels, including the outline. Keep a black row at both edges.
internal static class DeckFrame
{
    internal static readonly Color Slate=Color.FromArgb(31,35,42);
    internal static readonly Color Active=Color.FromArgb(48,70,94);
    internal static void Draw(Graphics g,float x,float width,Color tone,bool down=false)
    {
        if(width<12)return;
        static Color Shift(Color c,int offset)=>Color.FromArgb(
            Math.Clamp(c.R+offset,0,255),Math.Clamp(c.G+offset,0,255),Math.Clamp(c.B+offset,0,255));
        if(down)tone=Shift(tone,34);
        var r=new RectangleF(MathF.Round(x)+.5f,1f,MathF.Round(x+width)-MathF.Round(x)-1,57);
        using var path=new GraphicsPath();
        path.AddRoundedRectangle(r,new SizeF(32,32));
        using var body=new LinearGradientBrush(r,Shift(tone,14),Shift(tone,-7),90f);
        using var edge=new LinearGradientBrush(r,Shift(tone,60),Shift(tone,18),90f);
        using var outline=new Pen(edge,1.15f);
        g.FillPath(body,path);
        g.DrawPath(outline,path);
    }

    internal static void Separator(Graphics g,float x)
    {
        using var pen=new Pen(Color.FromArgb(95,139,150,166),1.6f){StartCap=LineCap.Round,EndCap=LineCap.Round};
        g.DrawLine(pen,MathF.Round(x),14,MathF.Round(x),46);
    }
}

// Require a real motion sample before going back from a secondary menu.
// A stray release in a different cell only cancels the tap.
internal struct MenuSwipe
{
    int origin;
    bool moved,drag;
    internal void Begin(int x){origin=x;moved=drag=false;}
    internal bool Consume(int x,int width,bool crossed,TouchEventType type,out bool back){
        int dx=x-origin;
        moved|=crossed || Math.Abs(dx)>width/80;
        drag|=type==TouchEventType.TouchMove && dx>width/80;
        back=drag && dx>=width/16 && type==TouchEventType.TouchUp;
        return moved;
    }
}

// Sliders, the app strip and Fn own their gestures before this recognizer.
internal sealed class PageSwipe(int width)
{
    internal int StartPage { get; private set; }
    internal bool Moved { get; private set; }
    int start, delta;
    int Threshold=>width/16;
    internal void Begin(int page,int x){
        StartPage=page;
        start=x;
        delta=0;
        Moved=false;
    }
    internal void Move(int x,bool crossed){
        delta=x-start;
        Moved|=crossed || Math.Abs(delta)>width/80;
    }
    int Candidate(int page,int back) => page switch{
        >=0 and <=3 => (page+(delta<0?1:3))%4,
        4 when delta>0=>back,
        >=5 and <=9 when delta>0=>0,
        _=>page
    };
    internal int Destination(int page,int back)=>
        Moved && page==StartPage && Math.Abs(delta)>=Threshold?Candidate(page,back):page;
    internal void Draw(Graphics g,int page,int back,Font font,StringFormat fmt,Color accent){
        if(!Moved || page!=StartPage || Math.Abs(delta)<width/45)return;
        int target=Candidate(page,back);
        if(target==page)return;
        string label=target switch{
            0=>"Home",1=>"Media",2=>UiLanguage.T("Stato","Stats"),3=>"F1–12",
            5=>"Video",MusicDeck.Now=>UiLanguage.T("Musica","Music"),_=>"‹"
        };
        bool right=delta>0, ready=Math.Abs(delta)>=Threshold;
        int size=(int)Math.Round(width/(page==0?15d:page==3?13d:12d));
        int left=right?0:width-size;
        g.FillRectangle(Brushes.Black,left,0,size,60);
        DeckFrame.Draw(g,left+4,size-8,ready?DeckFrame.Active:DeckFrame.Slate);
        using var paint=new SolidBrush(ready?accent:Color.Silver);
        g.DrawString(right?"› "+label:label+" ‹",font,paint,new RectangleF(left+5,1,size-10,52),fmt);
        float length=(size-40)*Math.Min(1,Math.Abs(delta)/(float)Threshold);
        g.FillRoundedRectangle(paint,new RectangleF(right?left+20:left+size-20-length,48,length,4),new SizeF(4,4));
    }
}
