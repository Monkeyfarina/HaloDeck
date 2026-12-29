using WindowsTouchBar.Events;
using System.Drawing.Drawing2D;

internal enum BarAction { Content, Cancel, Escape }

// A 2170-wide panel has room for a dedicated Escape key in the 162 pixels
// preceding the standard 2008-pixel canvas. Input uses exactly the same origin.
internal sealed class BarLayout
{
    internal const int Compact=2008, Wide=2170, Height=60;
    internal int Width { get; }
    internal int Origin { get; }
    internal int ContentWidth => Width-Origin;
    internal bool Held { get; private set; }
    bool cancelled = true;
    IntPtr escapeTarget;
    long escapeDown;
    internal BarLayout(int width,int height,bool needsEscape=false)
    {
        if(width is <1800 or >4096 || height!=Height) throw new ArgumentOutOfRangeException(nameof(width),"Invalid Touch Bar dimensions");
        Width=width;
        Origin=width==Wide || needsEscape ? Wide-Compact : 0;
    }
    internal void Cancel() { Held=false; cancelled=true; escapeTarget=IntPtr.Zero; }
    internal static bool AcceptFrame(int shownPage, int currentPage, bool stopping) =>
        !stopping && shownPage == currentPage;
    internal BarAction Route(int x,TouchEventType type,IntPtr target=default,long tick=0)
    {
        if (x<0 || x>=Width) { Cancel(); return BarAction.Cancel; }
        if(type==TouchEventType.TouchDown) {
            cancelled=false;
            Held=x<Origin;
            if (Held) { escapeTarget=target; escapeDown=tick; }
        }
        if(cancelled || Held!=(x<Origin)) { Cancel(); return BarAction.Cancel; }
        if(!Held) {
            if (type==TouchEventType.TouchUp) cancelled=true;
            return BarAction.Content;
        }
        if (target==IntPtr.Zero || target!=escapeTarget || tick-escapeDown is <0 or >5000) {
            Cancel();
            return BarAction.Cancel;
        }
        if(type!=TouchEventType.TouchUp) return BarAction.Cancel;
        Cancel();
        return BarAction.Escape;
    }
    internal void Compose(Bitmap destination, Bitmap content)
    {
        if (destination.Width!=Width || content.Width!=ContentWidth || destination.Height!=Height || content.Height!=Height)
            throw new InvalidOperationException("Touch Bar canvas mismatch");
        using var g=Graphics.FromImage(destination);
        g.Clear(Color.Black);
        g.DrawImageUnscaled(content,Origin,0);
        if(Origin==0) return;
        g.SmoothingMode=SmoothingMode.AntiAlias;
        g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
        var box=new Rectangle(4,1,Origin-8,58);
        DeckFrame.Draw(g,box.X,box.Width,Held?DeckFrame.Active:DeckFrame.Slate);
        using var font=new Font("Segoe UI Semibold",27,GraphicsUnit.Pixel);
        using var fmt=new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center};
        g.DrawString("esc",font,Brushes.White,box,fmt);
    }
}
