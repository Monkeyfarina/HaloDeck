using System.Runtime.InteropServices;
using NAudio.Wave;
using NAudio.Dsp;
using static UiLanguage;

internal sealed class Spectrum:IDisposable
{
    static readonly object gate=new();
    static readonly float[] bands=new float[64];
    static long received;
    static volatile bool available;
    readonly Complex[] samples=new Complex[1024];
    WasapiLoopbackCapture? input;
    long retry;
    string endpoint="";
    internal void Update(bool show,string route=""){
        if(input!=null && (!show||route!=endpoint||!available)){
            if(!available)retry=Environment.TickCount64+2500;
            Dispose();
        }
        if(!show || input!=null || Environment.TickCount64<retry)return;
        try{
            endpoint=route;
            input=new WasapiLoopbackCapture();
            if(input.WaveFormat.BitsPerSample!=32 || input.WaveFormat.Encoding!=WaveFormatEncoding.IeeeFloat)
                throw new NotSupportedException();
            input.DataAvailable+=Data;
            input.RecordingStopped+=(s,_)=>{if(ReferenceEquals(s,input))available=false;};
            available=true;input.StartRecording();
        }catch{Dispose();retry=Environment.TickCount64+8000;}
    }
    void Data(object? sender,WaveInEventArgs e){
        if(sender is not WasapiLoopbackCapture src || !ReferenceEquals(src,input) || !Features.On(Mod.Spectrum) || MusicServices.InCall)return;
        long now=Environment.TickCount64;
        if(now-Interlocked.Read(ref received)<44)return;
        int stride=src.WaveFormat.BlockAlign;
        int count=Math.Min(samples.Length,e.BytesRecorded/stride);
        if(count<64)return;
        Array.Clear(samples);
        for(int i=0;i<count;i++){
            float v=BitConverter.ToSingle(e.Buffer,i*stride);
            samples[i].X=float.IsFinite(v)?v*(float)FastFourierTransform.HannWindow(i,count):0;
        }
        FastFourierTransform.FFT(true,10,samples);
        lock(gate){
            if(!ReferenceEquals(src,input))return;
            Interlocked.Exchange(ref received,now);
            for(int i=0;i<bands.Length;i++){
                int a=(int)Math.Pow(480,i/64d),b=(int)Math.Pow(480,(i+1)/64d);
                float peak=0;
                for(int j=a;j<Math.Max(a+1,b);j++)peak=Math.Max(peak,MathF.Abs(samples[j].X)+MathF.Abs(samples[j].Y));
                bands[i]=Math.Max(bands[i]*.78f,Math.Min(1,MathF.Log10(1+peak*600)/2));
            }
        }
    }
    internal static void Draw(Graphics g,int x,int end,long now){
        using var fill=new SolidBrush(Color.FromArgb(21,27,36));
        g.FillRectangle(fill,x,4,end-x,52);
        if(!available){
            using var font=new Font("Segoe UI",19,GraphicsUnit.Pixel);
            g.DrawString(T("Uscita audio non disponibile","Audio output unavailable"),font,Brushes.LightGray,x+36,16);return;
        }
        using var gradient=new System.Drawing.Drawing2D.LinearGradientBrush(new Point(x,0),new Point(end,0),Color.Aquamarine,Color.FromArgb(175,147,251));
        lock(gate){
            for(int j=0;j<64;j++){
                float h=now-received>380?2:2+bands[j]*43;
                g.FillRectangle(gradient,x+6+(end-x-8)*j/64f,31-h/2,10,h);
            }
        }
    }
    public void Dispose(){
        var src=Interlocked.Exchange(ref input,null);if(src==null)return;
        available=false;src.DataAvailable-=Data;
        try{src.StopRecording();}catch{}
        try{src.Dispose();}catch{}
        lock(gate){Array.Clear(bands);Array.Clear(samples);}
    }
}

internal static class SurfaceEffects
{
    sealed record Flash(string Text,Mod Id,long Start);
    static volatile Flash? info;
    internal static void Charging()=>Note(T("Alimentazione collegata","Power connected")+"   "+Diagnostics.Percent(),Mod.Charge);
    internal static void Note(string text,Mod id=Mod.Island)=>info=new(text,id,Environment.TickCount64);
    internal static bool Visible(int page,long tick)=>page==0 && !MusicServices.InCall && info is {} n &&
        Features.On(n.Id) && tick-n.Start<2400;
    internal static void Clear()=>info=null;
    internal static void Draw(Graphics g,int width,long tick){
        if(info is not {} n)return;
        int left=width/2-300;
        DeckFrame.Draw(g,left,600,Color.FromArgb(25,41,57));
        using var small=new Font("Segoe UI Semibold",23,GraphicsUnit.Pixel);
        using var fmt=new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center,FormatFlags=StringFormatFlags.NoWrap,Trimming=StringTrimming.EllipsisCharacter};
        g.DrawString(n.Text,small,Brushes.White,new RectangleF(left+18,0,564,56),fmt);
        if(n.Id==Mod.Charge)g.FillRectangle(Brushes.Aquamarine,left+25,50,550*Math.Clamp((tick-n.Start)/850f,0,1),3);
    }
    [DllImport("dwmapi.dll")] static extern int DwmGetColorizationColor(out uint color,out bool opaque);
    static long next;
    static Color cached;
    internal static Color Accent(Color fallback,long now){
        if(!Features.On(Mod.Themes))return fallback;
        int theme=Features.Settings.Theme;
        if(theme>=2)return theme switch{2=>Color.Aquamarine,3=>Color.FromArgb(193,165,255),_=>Color.FromArgb(255,195,132)};
        if(now<next)return cached;
        next=now+1200;
        try{
            if(theme==1 && DwmGetColorizationColor(out var rgb,out _)==0){
                Color c=Color.FromArgb((int)(rgb|0xff000000));
                return cached=Color.FromArgb(100+c.R*155/255,100+c.G*155/255,100+c.B*155/255);
            }
            return cached=WorkContext.Read().Kind switch{
                DeskKind.Game or DeskKind.Slides=>Color.PeachPuff,DeskKind.Excel or DeskKind.Assistant=>Color.Aquamarine,
                DeskKind.Browser or DeskKind.Discord=>Color.FromArgb(193,165,255),_=>MusicServices.Shared.Current.Music?Color.LightGreen:fallback};
        }catch{return cached=fallback;}
    }
}
