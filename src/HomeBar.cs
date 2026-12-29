using System.Drawing.Drawing2D;

// One geometry for drawing, touch routing and the moving four-icon strip.
internal static class HomeBar
{
    internal const int Music=13, Count=15;
    static readonly int[] keys=[0,1,2,2,3,7,4,5,6,Music,12,8,9,10,11];
    internal static int Hit(int x,int width) => x<0 || x>=width ? -1 : keys[(int)((long)x*Count/width)];
    internal static bool UsePods(OutputInfo route,bool inCall) =>
        route.Pods && route.Volume>=0 && route.Endpoint.Length!=0 && !inCall;
    internal static bool OpenMusic(long held,bool blocked)=>!blocked && held>=500;
    internal static void Check(){
        foreach(int width in new[]{2008,2170,1800,1891,4096}){
            for(int i=0;i<Count;i++){
                int x=(int)((i+.5)*width/Count);
                if(Hit(x,width)!=keys[i])throw new Exception("Home geometry");
            }
            if(Hit(width/2,width)!=5 || Hit(-1,width)!=-1 || Hit(width,width)!=-1)throw new Exception("Home bounds");
        }
    }

    internal static void PodsIcon(Graphics g,Color ink){
        using var paint=new SolidBrush(ink);
        using var detail=new SolidBrush(Color.FromArgb(25,30,39));
        for(int side=-1;side<=1;side+=2){
            var save=g.Save();
            g.ScaleTransform(side,1);
            g.TranslateTransform(12.5f,-5.5f);
            g.RotateTransform(-12);
            g.FillRoundedRectangle(paint,new RectangleF(1,-2,7.8f,25),new SizeF(7,7));
            g.FillEllipse(paint,-7,-9,18,18);
            g.FillRoundedRectangle(paint,new RectangleF(-9.5f,-5,5.5f,10),new SizeF(5,5));
            g.FillRoundedRectangle(detail,new RectangleF(4,-5,3.8f,8),new SizeF(3,3));
            g.FillEllipse(detail,-2,-5,3,3);
            g.FillRoundedRectangle(detail,new RectangleF(3,19,4,1.8f),new SizeF(1,1));
            g.Restore(save);
        }
    }

    internal static void Draw(Graphics g,int width,Color accent,AppStrip strip,Tile[] tiles,string note,
        int pressed,string? badge,bool desktop,int mic,int camera,bool busy,bool muted,float level,
        bool playing,bool pods)
    {
        // The panel is 60 px tall. Never stretch a glyph to fill its hit target.
        float step=width/(float)Count;
        int Centre(int index)=>(int)Math.Round((index+.5)*step);
        using var font=new Font("Segoe UI Semibold",26,FontStyle.Regular,GraphicsUnit.Pixel);
        using var fmt=new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center,
            FormatFlags=StringFormatFlags.NoWrap,Trimming=StringTrimming.EllipsisCharacter};
        void Panel(int start,int count)=>DeckFrame.Draw(g,start*step+4,count*step-8,DeckFrame.Slate);
        Panel(0,1);Panel(1,4);Panel(5,5);Panel(10,4);Panel(14,1);
        foreach(int cut in new[]{6,9,11,12,13})DeckFrame.Separator(g,cut*step);
        if(tiles.Length>0)strip.Draw(g,tiles,accent);
        else {
            using var hint=new SolidBrush(accent);
            g.DrawString(note!=""?note:UiLanguage.T("+   Aggiungi preferiti","+   Add favorites"),font,hint,
                new RectangleF(step+12,4,step*4-24,52),fmt);
        }
        using var black=new SolidBrush(Color.Black);
        using var highlight=new SolidBrush(accent);
        for(int i=0;i<Count;i++){
            int j=keys[i];
            if(j is >=1 and <=3)continue;
            var state=g.Save();
            g.TranslateTransform(Centre(i),30);
            bool off=j==9 && mic==0 || j==10 && camera==0 || j==11 && muted;
            bool unknown=j==9 && mic<0 || j==10 && (busy || camera<0);
            Color ink=off ? Color.FromArgb(255,111,104) : unknown ? Color.Silver :
                j==11 && pods || j==0 ? accent : Color.FromArgb(248,249,252);
            if(pressed==j){
                using var ring=new SolidBrush(Color.FromArgb(90,accent));
                g.FillRoundedRectangle(ring,new RectangleF(6-step/2,-26,step-12,52),new SizeF(28,28));
                g.ScaleTransform(.92f,.92f);
            }
            float scale=j switch{0=>1.15f,4 or 6=>1.2f,7 when badge==null=>1.13f,8 when !desktop=>1.09f,
                9=>1.07f,10=>1.17f,11 when pods=>1.26f,11=>1.10f,_=>1f};
            g.ScaleTransform(scale,scale);
            using var b=new SolidBrush(ink);
            using var p=new Pen(ink,3.8f){StartCap=LineCap.Round,EndCap=LineCap.Round,LineJoin=LineJoin.Round};
            switch(j){
                case 0:
                    for(int t=0;t<4;t++){
                        var r=new RectangleF(t%2*22-19,t/2*22-19,16,16);
                        g.FillRoundedRectangle(b,r,new SizeF(10,10));
                    }
                    break;
                case 4: case 6:
                    // Rounded skip triangles, mirrored about the centre of Play.
                    g.ScaleTransform(j==4?-1:1,1);
                    g.FillRoundedRectangle(b,new RectangleF(13,-16,6,32),new SizeF(6,6));
                    using(var arrow=new GraphicsPath()){
                        arrow.AddLine(-18,-13,-18,13);
                        arrow.AddBezier(-18,13,-18,16,-16,17,-13,15);
                        arrow.AddLine(-13,15,9,2.5f);
                        arrow.AddBezier(9,2.5f,11.5f,1,11.5f,-1,9,-2.5f);
                        arrow.AddLine(9,-2.5f,-13,-15);
                        arrow.AddBezier(-13,-15,-16,-17,-18,-16,-18,-13);
                        arrow.CloseFigure();
                        g.FillPath(b,arrow);
                    }
                    break;
                case 5:
                    g.FillEllipse(playing?highlight:b,-27,-27,54,54);
                    if(playing){
                        g.FillRoundedRectangle(black,new RectangleF(-10,-14,7,28),new SizeF(4,4));
                        g.FillRoundedRectangle(black,new RectangleF(3,-14,7,28),new SizeF(4,4));
                    }else{
                        using var play=new GraphicsPath();
                        play.AddLine(-8,-11,-8,11);
                        play.AddBezier(-8,11,-8,14,-6,15,-3,13);
                        play.AddLine(-3,13,13,2.5f);
                        play.AddBezier(13,2.5f,15,1,15,-1,13,-2.5f);
                        play.AddLine(13,-2.5f,-3,-13);
                        play.AddBezier(-3,-13,-6,-15,-8,-14,-8,-11);
                        g.FillPath(black,play);
                    }
                    break;
                case 7:
                    if(badge!=null)g.DrawString(badge,font,b,new RectangleF(-step/2+3,-24,step-6,48),fmt);
                    else{
                        // Two switches read as controls, even on a dimmed panel.
                        for(int row=-1;row<=1;row+=2){
                            var r=new RectangleF(-22,row*11-8,44,16);
                            g.FillRoundedRectangle(b,r,new SizeF(16,16));
                            g.FillEllipse(black,row*12-5.5f,row*11-5.5f,11,11);
                        }
                    }
                    break;
                case Music:
                    // Linked quavers for the dedicated music page.
                    g.FillEllipse(b,-22,5,18,14);
                    g.FillEllipse(b,5,-1,18,14);
                    g.FillPolygon(b,[new PointF(-9,-16),new PointF(23,-22),new PointF(23,-13),new PointF(-9,-7)]);
                    g.FillRectangle(b,-9,-12,5,24);
                    g.FillRectangle(b,18,-18,5,24);
                    break;
                case 12:
                    g.FillEllipse(b,-10,-10,20,20);
                    for(int s=0;s<8;s++){
                        g.DrawLine(p,0,-16,0,-21);
                        g.RotateTransform(45);
                    }
                    break;
                case 8:
                    if(desktop){g.DrawString("Fn",font,b,0,0,fmt);break;}
                    p.Width=3.2f;
                    g.DrawRoundedRectangle(p,new RectangleF(-23,-3,46,22),new SizeF(8,8));
                    for(int k=-2;k<=2;k++){
                        g.DrawLine(p,k*8-1,4,k*8+1,4);
                        g.DrawLine(p,k*7,-10,k*9,-19+Math.Abs(k)*2);
                    }
                    g.DrawLine(p,-10,12,10,12);
                    break;
                case 9:
                    g.FillRoundedRectangle(b,new RectangleF(-8,-21,16,27),new SizeF(16,16));
                    g.DrawArc(p,-14,-9,28,21,0,180);
                    g.DrawLine(p,-14,1.5f,-14,-3);g.DrawLine(p,14,1.5f,14,-3);
                    g.DrawLine(p,0,13,0,20);g.DrawLine(p,-7,20,7,20);
                    break;
                case 10:
                    g.FillRoundedRectangle(b,new RectangleF(-22,-15,31,30),new SizeF(12,12));
                    g.FillPolygon(b,[new PointF(13,-7),new PointF(23,-14),new PointF(23,14),new PointF(13,7)]);
                    break;
                case 11:
                    if(pods){PodsIcon(g,ink);break;}
                    using(var cone=new GraphicsPath()){
                        cone.AddLines([new PointF(-22,-7),new PointF(-14,-7),new PointF(-5,-16)]);
                        cone.AddBezier(-5,-16,-2,-19,0,-18,0,-14);
                        cone.AddLine(0,-14,0,14);
                        cone.AddBezier(0,14,0,18,-2,19,-5,16);
                        cone.AddLines([new PointF(-5,16),new PointF(-14,7),new PointF(-22,7)]);
                        cone.CloseFigure();g.FillPath(b,cone);
                    }
                    if(!muted)for(int a=0;a<3;a++)if(level>=a*.33f){
                        int r=8+a*7;
                        g.DrawArc(p,1-r,-r,2*r,2*r,-47,94);
                    }
                    break;
            }
            if(off){
                if(j==11 && pods)g.ScaleTransform(.88f,.88f);
                using var cut=new Pen(Color.Black,9);
                g.DrawLine(cut,-20,-20,20,20);g.DrawLine(p,-20,-20,20,20);
            }
            if(unknown)g.DrawString("?",font,b,38,0,fmt);
            g.Restore(state);
        }
    }
}
