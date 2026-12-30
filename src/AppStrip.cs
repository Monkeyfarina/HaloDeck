// Keep the drag separate from scrolling. A long hold owns the release,
// even if the user decides to put the tile back in the original place.
sealed class FavoriteDrag(int width)
{
    internal int Source {get;private set;}=-1;
    internal int Target {get;private set;}
    internal bool Active {get;private set;}
    internal int Offset {get;private set;}
    int initial,x,count,edge;
    long began,advance;
    float unit;
    bool home;
    public void Cancel(){Source=-1;Active=false;}
    public void Begin(int page,int position,long now,int n,AppStrip strip){
        Cancel();
        if(page!=0 && page!=6 || page==0 && strip.Offset!=strip.Target)return;
        home=page==0;
        unit=width/(home?(float)HomeBar.Count:12f);
        Offset=home?strip.Target:0;
        int cell=(int)(position/unit)-1;
        if(cell<0 || cell>=(home?4:9) || cell+Offset>=n)return;
        count=n;began=now;initial=x=position;edge=0;
        Source=Target=cell+Offset;
    }
    public void Tick(long now){
        if(Source<0)return;
        if(!Active && now-began>=520)Active=true;
        if(!Active)return;
        float slot=x/unit-1;
        // Time outside the strip cannot count towards the edge dwell.
        int direction=!home || slot<0 || slot>=4 || Math.Abs(initial-x)<=unit*.2f
            ? 0 : slot<.32f?-1:slot>3.68f?1:0;
        if(direction!=edge){edge=direction;advance=now+420;}
        if(edge!=0 && now>=advance){
            Offset=Math.Clamp(Offset+edge,0,Math.Max(0,count-4));
            advance=now+360;
        }
        Target=slot<0 || slot>=(home?4:9)?Source:Math.Clamp(Offset+(int)slot,0,count-1);
    }
    public bool Move(int position,long now){
        if(Source<0)return false;
        if(!Active && (Math.Abs(position-initial)>unit*.13f || (int)(position/unit)!=(int)(initial/unit))){
            Cancel();return false;
        }
        x=position;Tick(now);return Active;
    }
    internal int IndexAt(int i)=>i==Target?Source:i>=Source && i<Target?i+1:i>Target && i<=Source?i-1:i;
    public void Draw(Graphics g,Tile[] tiles,Color accent){
        if(!Active || tiles.Length!=count)return;
        int slots=home?4:9;
        var state=g.Save();
        g.SetClip(new RectangleF(unit,0,slots*unit,60));
        g.FillRectangle(Brushes.Black,unit,0,slots*unit,60);
        for(int i=Offset;i<Math.Min(count,Offset+slots);i++){
            float left=(i-Offset+1)*unit;
            DeckFrame.Draw(g,left+4,unit-8,i==Target?DeckFrame.Active:DeckFrame.Slate);
            if(i!=Target)g.DrawImage(tiles[IndexAt(i)].Image,new Rectangle((int)(left+unit/2)-21,9,42,42));
        }
        float center=Math.Clamp(x,unit+34,(slots+1)*unit-34);
        using var ring=new Pen(accent,2);
        g.DrawRoundedRectangle(ring,new RectangleF(center-31,2,62,55),new SizeF(20,20));
        g.DrawImage(tiles[Source].Image,new Rectangle((int)center-25,5,50,50));
        g.Restore(state);
    }
}

sealed class AppStrip(int width)
{
    readonly float start = width / (float)HomeBar.Count, unit = width / (float)HomeBar.Count;
    float from, released;
    int initial, count, origin;
    bool moved, blocked;
    long began, snapped;
    public float Offset;
    public int Target;
    public int Max => Math.Max(0, count - 4);
    public void Reset(int n)
    {
        count=n;
        released=from=Offset=Target=0;
        moved=blocked=false;
    }
    public void Step(long now)
    {
        if(Offset==Target)return;
        float t=Math.Clamp((now-snapped)/155f,0,1);
        Offset=Target+(released-Target)*(1-t)*(1-t)*(1-t);
        if(Math.Abs(Target-Offset)<.005f)Offset=Target;
    }
    public void Begin(int x,long now=0)
    {
        initial=x;
        began=now;
        from=Offset;
        blocked=Offset!=Target;
        moved=false;
        origin=Index(x);
    }
    int Index(int x) => (int)Math.Floor((x-start)/unit+from);
    public int Move(int x,bool up,long now=0)
    {
        int dx=initial-x;
        moved|=Math.Abs(dx)>unit*.13f;
        blocked|=Index(x)!=origin || x<start || x>=start+4*unit;
        if(moved)Offset=Math.Clamp(from+dx/unit,0,Max);
        if(!up)return -1;
        released=Offset;
        snapped=now;
        Target=(int)MathF.Round(Offset,MidpointRounding.AwayFromZero);
        if(moved){
            // A short flick advances one icon. Long drags snap where the finger stops.
            float threshold=now-began<230?.25f:.41f;
            if(Math.Abs(dx)>=threshold*unit && Target==(int)Math.Round(from))
                Target=Math.Clamp(Target+Math.Sign(dx),0,Max);
            return -1;
        }
        if(blocked || origin<0 || count>0 && origin>count)return -1;
        return count==0 || origin==count?0:origin+1;
    }
    public void Draw(Graphics g, Tile[] tiles, Color accent)
    {
        var state = g.Save();
        g.SetClip(new RectangleF(start+6, 3, 4 * unit-12, 54));
        for (int n = 0; n < tiles.Length; n++)
        {
            float x = start + unit * (n + .5f - Offset);
            if (x < start - 26 || x > start + 4 * unit + 26)
                continue;
            // Keep each icon square, aligned to physical pixels and optically centred.
            int left=(int)Math.Round(x)-26;
            g.DrawImage(tiles[n].Image, new Rectangle(left,4,52,52));
        }
        if (tiles.Length < 4)
        {
            using var plus = new Pen(accent, 2.7f) { StartCap = System.Drawing.Drawing2D.LineCap.Round, EndCap = System.Drawing.Drawing2D.LineCap.Round };
            float x = start + unit * (tiles.Length + .5f);
            g.DrawLine(plus, x - 13, 30, x + 13, 30);
            g.DrawLine(plus, x, 17, x, 43);
        }
        if(Max>0)
        {
            // Centre the indicator in the gap at rest. Back it while an icon passes.
            float left=start+2*unit-26;
            using var track=new SolidBrush(Color.FromArgb(154,8,11,16));
            using var marker=new SolidBrush(accent);
            g.FillRoundedRectangle(track,new RectangleF(left-2,47,56,8),new SizeF(8,8));
            g.FillRoundedRectangle(marker,new RectangleF(left+34*Offset/Max,49,18,4),new SizeF(4,4));
        }
        g.Restore(state);
    }
    public static void Check()
    {
        foreach (int w in new[] { 2008, 2170 })
            for (int n = 1; n <= 9; n++)
            {
                var d = new AppStrip(w);
                d.Reset(n);
                int x = w / 4;
                int edge=2*w/HomeBar.Count;
                d.Begin(edge-4);
                if(d.Move(edge+5,true)!=-1)throw new Exception("edge launched shortcut");
                d.Begin(x,100);
                if(d.Move(x-40,true,200)!=-1 || d.Target!=Math.Min(1,d.Max))throw new Exception("strip flick");
                d.Step(230);
                if(d.Max>0){
                    d.Begin(x,231);
                    if(d.Move(x,true,240)!=-1)throw new Exception("tap during snap");
                }
                d.Step(420);
                if(d.Offset!=d.Target)throw new Exception("strip did not settle");
                d.Reset(n);
                d.Begin(x);
                if (d.Move(x - 190, true) != -1)
                    throw new Exception("swipe opened app");
                d.Begin(x);
                d.Move(x + 95, false);
                if (d.Move(x, true) != -1)
                    throw new Exception("reversal opened app");
                for (int k = 0; k <= d.Max; k++)
                {
                    d.Offset = d.Target = k;
                    for (int j = 0; j < Math.Min(4, n); j++)
                    {
                        int center = (int)(w / (float)HomeBar.Count * (j + 1.5f));
                        d.Begin(center);
                        if (d.Move(center, true) != j + k + 1)
                            throw new Exception("wrong app");
                    }
                }
            }
    }
}
