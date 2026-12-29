using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

// The music demo uses sample tiles. Only the explicit --home-preview command
// reads local favorites, and exports icons without names, paths or link targets.
internal static class HomePreview
{
    internal static void Local(){
        var favorites=new Favorites();
        favorites.Load(false);
        var tiles=favorites.Tiles;
        using var bitmap=new Bitmap(2008,60);
        using var g=Graphics.FromImage(bitmap);
        g.SmoothingMode=SmoothingMode.AntiAlias;
        var strip=new AppStrip(bitmap.Width);
        strip.Reset(tiles.Length);
        foreach(string variant in new[]{"local","pods","scroll"}){
            strip.Offset=strip.Target=variant=="scroll"?strip.Max:0;
            g.Clear(Color.Black);
            HomeBar.Draw(g,bitmap.Width,Color.FromArgb(135,197,247),strip,tiles,"",-1,null,
                false,1,1,false,false,.39f,false,variant=="pods");
            bitmap.Save($"home-{variant}.png",ImageFormat.Png);
        }
        foreach(var tile in tiles)tile.Image.Dispose();
    }
    internal static Bitmap Album(){
        var art=new Bitmap(54,54);
        using var g=Graphics.FromImage(art);
        g.SmoothingMode=SmoothingMode.AntiAlias;
        using var sky=new LinearGradientBrush(new Rectangle(0,0,54,54),Color.MidnightBlue,Color.Coral,65);
        g.FillRectangle(sky,0,0,54,54);
        g.FillEllipse(Brushes.Moccasin,13,10,26,26);
        for(int i=0;i<7;i++)g.DrawLine(Pens.MediumVioletRed,0,25+i*3,54,22+i*3);
        g.FillPolygon(Brushes.MidnightBlue,[new Point(0,28),new Point(26,41),new Point(54,21),new Point(54,54),new Point(0,54)]);
        return art;
    }
    internal static void Draw(Graphics g,Bitmap picture){
        using var glyph=new Font("Segoe Fluent Icons",26,FontStyle.Regular,GraphicsUnit.Pixel);
        using var fmt=new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center};
        string[] icons=["\uE774","\uE714","\uE8D6","\uE8E5","\uE7FC"];
        Color[] colors=[Color.Coral,Color.DeepSkyBlue,Color.MediumSeaGreen,Color.Goldenrod,Color.MediumPurple];
        var tiles=new Tile[5];
        for(int i=0;i<tiles.Length;i++){
            var image=new Bitmap(44,44);
            using var tile=Graphics.FromImage(image);
            tile.SmoothingMode=SmoothingMode.AntiAlias;
            using var fill=new LinearGradientBrush(new Rectangle(0,0,44,44),colors[i],ControlPaint.Dark(colors[i]),65f);
            tile.FillRoundedRectangle(fill,new Rectangle(1,1,42,42),new Size(23,23));
            tile.DrawString(icons[i],glyph,Brushes.White,22,22,fmt);
            tiles[i]=new Tile(new Entry("demo",""),image);
        }
        var strip=new AppStrip(2008);strip.Reset(5);
        foreach(bool active in new[]{true,false}){
            g.Clear(Color.Black);
            HomeBar.Draw(g,2008,Color.FromArgb(141,205,255),strip,tiles,"",-1,null,false,1,1,false,false,.62f,active,active);
            picture.Save(active?"home-playing.png":"home.png",ImageFormat.Png);
        }
        foreach(var tile in tiles)tile.Image.Dispose();
    }
}
