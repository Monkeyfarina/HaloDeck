using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

internal sealed partial class DeskTools
{
    internal void Draw(Graphics g,int width,int page,long now,float sound,bool muted,int mic,int camera)
    {
        float unit=width/12f;
        g.Clear(Color.Black);
        g.SmoothingMode=SmoothingMode.AntiAlias;
        g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
        using var font=new Font("Segoe UI Semibold",25,GraphicsUnit.Pixel);
        using var small=new Font("Segoe UI Semibold",21,GraphicsUnit.Pixel);
        using var icons=new Font("Segoe Fluent Icons",29,GraphicsUnit.Pixel);
        using var fmt=new StringFormat(StringFormatFlags.NoWrap){Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center,Trimming=StringTrimming.EllipsisCharacter};
        const int ice=0x9CCFFF, mint=0x77E0BF, coral=0xFFA9A0, lilac=0xCDBBFF, gold=0xFFD692, white=0xF5F7FC, gray=0x8391A1;
        Color Rgb(int rgb)=>Color.FromArgb(255,Color.FromArgb(rgb));
        void Fill(RectangleF rect,int rgb,int radius=16){
            if(rect.Width<1)return;
            if(rect.Height==52){DeckFrame.Draw(g,rect.X,rect.Width,Rgb(rgb));return;}
            using var brush=new SolidBrush(Rgb(rgb));
            using var path=new GraphicsPath();
            float d=Math.Min(Math.Min(rect.Width,rect.Height),radius*2);
            path.AddRoundedRectangle(rect,new SizeF(d,d));
            g.FillPath(brush,path);
        }
        void Text(string text,float x,float size,int color,Font face){
            using var fg=new SolidBrush(Rgb(color));
            g.DrawString(text,face,fg,new RectangleF(x,0,size,58),fmt);
        }
        void Key(int x,int span,string name,int color=white,string glyph="",int bg=0x1C2129,bool tight=false){
            var box=new RectangleF(x*unit+4,4,unit*span-8,52);
            Fill(box,start>=x && start<x+span ? 0x384B64 : bg,19);
            bool symbol=glyph!="";
            float reserve=symbol?44:0;
            if(symbol)Text(glyph,box.X+7,44,color,icons);
            Text(name,box.X+reserve+5,box.Width-reserve-10,color,tight?small:font);
        }
        void Slider(float level,int accent){
            var (first,end)=Rail(page);
            float left=first*unit+28, size=(end-first)*unit-56;
            DeckFrame.Draw(g,first*unit+4,(end-first)*unit-8,DeckFrame.Slate);
            Fill(new(left,26,size,8),0x485262,4);
            if(level<0)return;
            float fraction=slide>=0?slide:Math.Clamp(level,0,1);
            Fill(new(left,26,size*fraction,8),accent,4);
            using var halo=new SolidBrush(Color.FromArgb(60,Rgb(accent)));
            float center=left+size*fraction;
            g.FillEllipse(halo,center-19,11,38,38);
            g.FillEllipse(Brushes.White,center-16,14,32,32);
        }
        string Percent(float level)=>level<0?"—":Math.Round(level*100)+"%";
        string charge=(mains?T("Rete","AC"):T("Batteria","Battery"))+"   "+(battery<0?"—":battery+"%");
        if(page==Library){var state=g.Save();g.ScaleTransform(width/2008f,1);DrawLibrary(g,now);g.Restore(state);return;}
        if(page==Office && active.Kind==DeskKind.Assistant){
            var state=g.Save();
            g.ScaleTransform(width/2008f,1);
            DrawAssistant(g,now);
            g.Restore(state);return;
        }
        if(page==Mixer){
            var state=g.Save();
            g.ScaleTransform(width/2008f,1);
            DrawMixer(g,sound,muted);
            g.Restore(state);return;
        }
        Key(0,1,"Home",ice,"\uE72B",0x152536);
        Key(11,1,page==Hub?T("Menù","Menu"):T("Strumenti","Tools"),ice,"",0x152536);
        switch(page){
            case Hub:
                Key(1,2,T("Apri PDF","Open PDF"),coral,"\uEA90",0x351D23);
                Key(3,2,"Mixer",mint,"\uE9E9",0x112E2C);
                Key(5,2,"Focus   "+(Badge(now)??"25:00"),lilac,"\uE916",0x29233E);
                if(!Features.On(Mod.Game))Key(7,2,T("Funzioni","Features"),ice,"\uE950",0x152536);
                else Key(7,2,T("Gioco","Gaming"),gold,"\uE7FC",0x32281C);
                Key(9,2,T("Prima della call","Before the call"),ice,"\uE714",0x132A3C);
                break;
            case Focus:
                long remaining=timer.Remaining(now);
                Key(1,2,"25 min",mint,"\uE916",0x11302B);
                Key(3,2,"50 min",ice,"\uE916",0x162B40);
                Key(5,2,remaining==0?T("Completato","Complete"):FocusTimer.Clock(remaining),lilac,
                    remaining>0 && timer.Running?"\uE769":"\uE768",0x302744);
                Fill(new(5*unit+18,50,(2*unit-36)*remaining/(timer.Minutes*60000f),3),lilac,2);
                Key(7,2,T("Pausa  5 min","Break  5 min"),gold,"\uE823",0x352A1C);
                Key(9,2,T("Azzera","Reset"),white,"\uE72C");
                break;
            case Office:
                var keys=WorkContext.KeysFor(active.Kind);
                int brand=active.Kind switch{DeskKind.Excel=>0x12392F,DeskKind.Word=>0x15365B,_=>0x482522};
                string product=active.Kind switch{DeskKind.Slides=>"PPT",DeskKind.Present=>"LIVE",DeskKind.Pdf=>"PDF",DeskKind.Browser=>"Web",_=>active.Kind.ToString()};
                Key(0,1,product,white,"\uE72B",brand,active.Kind==DeskKind.Discord);
                for(int j=0;j<keys.Length;j++)Key(1+j*2,2,keys[j].Caption,j<2?ice:white,"",j<2?0x162B40:0x1C2129);
                if(noticeUntil>now)Key(5,2,notice,gold);
                break;
            case Game:
                Key(1,2,FocusTimer.Clock(Math.Max(0,now-gameAt)),gold,"\uE7FC",0x32281C);
                Key(3,2,(battery<0?"—":battery+"%")+"   ·   "+Diagnostics.cpu,battery is >=0 and <20?coral:mint,mains?"\uE945":"\uE83F",0x112E2C,true);
                Slider(sound,mint);
                Key(9,2,"Mixer   "+(muted?T("Muto","Mute"):Percent(sound)),ice,"\uE767",0x152536);
                break;
            case Reader:
                Key(1,1,T("Prima","Prev"),ice,"\uE76B");
                if(book==null) Key(2,2,"PDF",coral,"\uEA90",0x351D23);
                else {
                    int number=slide>=0?PageAt(slide,book.Count):book.Page;
                    if(number!=previewPage){previewPage=number;DeskReader.Preview(book,number);}
                    Fill(new(2*unit+5,4,unit*2-10,52),0x351D23,18);
                    DeskReader.DrawThumbnail(g,book,number,unit*2+48);
                    Text($"{number}  /  {book.Count}",unit*2+83,unit*2-100,coral,font);
                }
                Slider(book==null?-1:(book.Page-1f)/Math.Max(1,book.Count-1),coral);
                Key(8,1,T("Dopo","Next"),ice,"\uE76C");
                Key(9,1,T("Segna","Mark"),gold,book?.Mark==book?.Page?"\uE735":"\uE734",0x32281C);
                Key(10,1,book?.Mark>0?T("Vai a ","Go to ")+book.Mark:"—",gold);
                break;
            case BeforeCall:
                Key(1,2,mic<0?"Mic  —":mic==1?T("Mic  attivo","Mic  on"):T("Mic  muto","Mic  mute"),mic==1?mint:gold,"\uE720");
                Key(3,2,camera<0?"Cam  —":camera==1?T("Cam  disponibile","Cam  available"):T("Cam  disattivata","Cam  disabled"),camera==1?ice:gold,"\uE714");
                Slider(sound,ice);
                Key(9,2,WebexLink.Available?"Webex":T("Imposta in Win+A","Set in Win+A"),WebexLink.Available?mint:gray,"\uE8A7",0x112E2C);
                break;
        }
    }

    internal static void Preview()
    {
        var tools=new DeskTools{battery=83,gameAt=0,book=new(1,18,42,9,false),active=new(DeskKind.Excel,1)};
        tools.timer.Set(25,0,true);
        tools.mixer.Channels=[new("demo","Brave",.57f,false),new("demo2","Webex",.85f,false)];
        Diagnostics.LoadCpu(34);
        for(int page=Hub;page<=BeforeCall;page++){
            using var image=new Bitmap(2008,60);
            using(var g=Graphics.FromImage(image))tools.Draw(g,2008,page,218000,.46f,false,0,1);
            image.Save($"tool-{page}.png",ImageFormat.Png);
        }
        tools.Section(null);tools.RefreshLibrary(218000);
        using(var library=new Bitmap(2008,60)){
            using(var g=Graphics.FromImage(library))tools.Draw(g,2008,Library,218000,.46f,false,0,1);
            library.Save("tool-20.png",ImageFormat.Png);
        }
        foreach(var mode in new[]{DeskKind.Browser,DeskKind.Discord}){
            tools.active=new(mode,1);
            using var image=new Bitmap(2008,60);
            using(var g=Graphics.FromImage(image))tools.Draw(g,2008,Office,218000,.46f,false,0,1);
            image.Save($"tool-{mode}.png",ImageFormat.Png);
        }
        foreach(var mod in new[]{Mod.Windows,Mod.AI,Mod.Desktops,Mod.Output}){
            tools.Section(mod);tools.RefreshLibrary(218000);
            using var image=new Bitmap(2008,60);
            using(var g=Graphics.FromImage(image))tools.Draw(g,2008,Library,long.MaxValue,.46f,false,0,1);
            image.Save($"tool-{mod}.png",ImageFormat.Png);
        }
        tools.active=new(DeskKind.Assistant,1);
        using var sample=new Bitmap(2008,60);
        using var draw=Graphics.FromImage(sample);
        foreach(bool code in new[]{false,true}){
            tools.codeTools=code;
            tools.Draw(draw,2008,Office,218000,.46f,false,0,1);
            sample.Save(code?"tool-codex.png":"tool-chatgpt.png",ImageFormat.Png);
        }
        draw.Clear(Color.Black);
        tools.DrawMixer(draw,.46f,false,new OutputInfo("AirPods Pro",true,false,46,false,2,48000){Endpoint="demo"});
        sample.Save("tool-mixer-pods.png",ImageFormat.Png);
        draw.Clear(Color.Black);
        tools.mixer.Channels=[];
        tools.DrawMixer(draw,.46f,true,OutputInfo.Empty);
        sample.Save("tool-mixer-idle.png",ImageFormat.Png);
    }
}
