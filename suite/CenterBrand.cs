using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Globalization;

internal static class HubBrand
{
    internal const string Name="Farina Hub";
    static BitmapSource Render(FrameworkElement element,int pixels){
        var size=new Size(element.Width,element.Height);
        element.Measure(size);element.Arrange(new Rect(size));element.UpdateLayout();
        var bitmap=new RenderTargetBitmap(pixels,pixels,96*pixels/size.Width,96*pixels/size.Height,PixelFormats.Pbgra32);
        bitmap.Render(element);bitmap.Freeze();return bitmap;
    }
    static byte[] Png(BitmapSource image){
        var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(image));
        using var output=new MemoryStream();png.Save(output);return output.ToArray();
    }
    internal static BitmapSource Icon()=>Render(Mark(40),64);
    // Only called in preview mode. No user windows, favorites or media are sampled.
    internal static void Export(Canvas sample){
        string dir=AppContext.BaseDirectory;
        int[] sizes=[16,20,24,32,40,48,64,96,128,256];
        var icons=sizes.Select(n=>Png(Render(Mark(40),n))).ToArray();
        using(var writer=new BinaryWriter(File.Create(Path.Combine(dir,"hub.ico")))){
            writer.Write((ushort)0);writer.Write((ushort)1);writer.Write((ushort)sizes.Length);
            int offset=6+16*sizes.Length;
            for(int i=0;i<sizes.Length;i++){
                var n=(byte)(sizes[i]%256);
                writer.Write(n);writer.Write(n);writer.Write((ushort)0);
                writer.Write((ushort)1);writer.Write((ushort)32);
                writer.Write(icons[i].Length);writer.Write(offset);offset+=icons[i].Length;
            }
            foreach(var icon in icons)writer.Write(icon);
        }
        var dims=new Size(sample.Width,sample.Height);
        sample.Measure(dims);sample.Arrange(new Rect(dims));sample.UpdateLayout();
        var art=new DrawingVisual();
        static Color Tone(string c)=>(Color)ColorConverter.ConvertFromString("#"+c);
        static Brush Ink(string c)=>new SolidColorBrush(Tone(c));
        using(var pen=art.RenderOpen()){
            void Write(string text,int x,int y,int size,string color,bool bold=false){
                var font=new Typeface(new FontFamily("Segoe UI"),FontStyles.Normal,bold?FontWeights.SemiBold:FontWeights.Normal,FontStretches.Normal);
                pen.DrawText(new FormattedText(text,CultureInfo.InvariantCulture,FlowDirection.LeftToRight,font,size,Ink(color),1),new Point(x,y));
            }
            var back=new LinearGradientBrush(Tone("0A1020"),Tone("192C4B"),18);
            pen.DrawRoundedRectangle(back,null,new Rect(0,0,1680,766),42,42);
            pen.PushClip(new RectangleGeometry(new Rect(0,0,1680,766),42,42));
            void Glow(double x,double y,double radius,string color){
                var flare=new RadialGradientBrush(Tone(color),Tone("002B53B7"));
                pen.DrawEllipse(flare,null,new Point(x,y),radius,radius);
            }
            Glow(1280,235,700,"BB3649D9");Glow(1590,540,470,"8033D0C0");
            pen.PushTransform(new RotateTransform(-32,1320,310));
            for(int i=0;i<17;i++){
                var line=new Pen(Ink(i==6?"8071EECB":"368FACFF"),i==6?2.3:1.55);
                pen.DrawEllipse(null,line,new Point(1320,310),340+22*i,129+17*i);
            }
            pen.Pop();
            pen.DrawImage(Render(Mark(40),128),new Rect(94,75,80,80));
            Write("FarinaBook",198,89,37,"CAE0FF",true);
            Write(Name,83,166,135,"F5F9FF",true);
            bool it=UiLanguage.Italian;
            Write(it?"La Touch Bar del Mac, su Windows.":"Your Mac's Touch Bar on Windows.",94,371,45,"C6D9F8");
            string[] tags=it?["Win + A","32 funzioni","Italiano  /  English"]:["Win + A","32 tools","English  /  Italiano"];
            int[] widths=[155,it?205:160,285];
            int x=95;
            for(int i=0;i<tags.Length;i++){
                pen.DrawRoundedRectangle(Ink("B222354F"),new Pen(Ink("555778A3"),1.3),new Rect(x,483,widths[i],61),17,17);
                Write(tags[i],x+26,493,27,i==0?"87F0D8":"E5EDFF",true);x+=widths[i]+18;
            }
            var area=new Rect(1180,39,dims.Width*1.14,dims.Height*1.14);
            pen.DrawRoundedRectangle(Ink("45050B1D"),null,new Rect(area.X+11,area.Y+15,area.Width,area.Height),17,17);
            pen.DrawRectangle(new VisualBrush(sample),null,area);
            pen.DrawRoundedRectangle(Ink("090C13"),new Pen(Ink("485D7A"),2),new Rect(73,628,1534,87),24,24);
            using var input=new MemoryStream(DeskTools.PreviewTools(0));
            var strip=BitmapFrame.Create(input,BitmapCreateOptions.PreservePixelFormat,BitmapCacheOption.OnLoad);
            pen.DrawImage(strip,new Rect(94,649,1492,1492*60d/2008));
            pen.Pop();
        }
        var output=new RenderTargetBitmap(1680,766,96,96,PixelFormats.Pbgra32);
        output.Render(art);File.WriteAllBytes(Path.Combine(dir,"hub.png"),Png(output));
    }
    internal static FrameworkElement Mark(double size){
        var face=new Canvas{Width=40,Height=40,IsHitTestVisible=false};
        face.Children.Add(new Border {Width=40,Height=40,CornerRadius=new(11),
            Background=new LinearGradientBrush(Color.FromRgb(57,114,242),Color.FromRgb(61,62,182),55)});
        void Stroke(string data,Brush brush){
            face.Children.Add(new System.Windows.Shapes.Path{Data=Geometry.Parse(data),Fill=brush});
        }
        Stroke("M12,9 H31 L28,14 H17 L14,19 H8 Z",Brushes.White);
        Stroke("M11,21 H26 L23,26 H8 Z",Brushes.White);
        Stroke("M8,28 H15 L12,33 H5 Z",new SolidColorBrush(Color.FromRgb(114,244,211)));
        return new Viewbox{Width=size,Height=size,Child=face,IsHitTestVisible=false};
    }
}
