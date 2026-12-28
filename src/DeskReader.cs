using Windows.Data.Pdf;
using Windows.Storage;
using Windows.Storage.Streams;

// A single local reader. The Touch Bar sees only page numbers and a window handle.
// No document names, thumbnails or history are written by this reader.
internal sealed class DeskReader : Form
{
    internal sealed record Snapshot(nint Window, int Page, int Count, int Mark, bool Wide);
    internal static volatile Snapshot? Current;
    static volatile DeskReader? instance;
    static int opening;
    readonly PdfDocument document;
    readonly Panel surface=new(){Dock=DockStyle.Fill,AutoScroll=true,BackColor=Color.FromArgb(22,24,29)};
    readonly PictureBox view=new(){SizeMode=PictureBoxSizeMode.Zoom};
    readonly Label counter=new(){AutoSize=false,Width=134,Height=38,TextAlign=ContentAlignment.MiddleCenter};
    readonly FlowLayoutPanel strip=new(){Dock=DockStyle.Bottom,Height=54,WrapContents=false,Padding=new Padding(8,6,0,0),BackColor=Color.FromArgb(32,35,41)};
    readonly System.Windows.Forms.Timer resize=new(){Interval=140};
    readonly object thumbGate=new();
    Bitmap? thumb;
    int displayedThumb, wantedThumb;
    bool previewing;
    int page=1, mark, request;
    bool wide, loading, done;
    static string T(string it,string en)=>UiLanguage.T(it,en);

    internal static void Open()
    {
        if (instance is { } existing) { existing.Post(()=>{if(existing.WindowState==FormWindowState.Minimized)existing.WindowState=FormWindowState.Normal;existing.Activate();}); return; }
        if (Interlocked.Exchange(ref opening,1)!=0) return;
        Favorites.Sta(() => {
            try {
                using var pick=new OpenFileDialog{Title=T("Apri per la lettura","Open for reading"),Filter="PDF|*.pdf",CheckFileExists=true,RestoreDirectory=true,AddToRecent=false,Multiselect=false};
                if(pick.ShowDialog()!=DialogResult.OK) return;
                var file=new FileInfo(pick.FileName);
                if(file.Length is < 1 or > 268435456 || file.Extension.ToLowerInvariant()!=".pdf") throw new InvalidDataException();
                var doc=Task.Run(()=>LoadPdf(file.FullName)).GetAwaiter().GetResult();
                using var reader=new DeskReader(doc);
                instance=reader;
                Application.Run(reader);
            } catch {
                MessageBox.Show(T("Non riesco ad aprire il PDF. Usa un documento senza password fino a 256 MB.","Use a PDF without a password, up to 256 MB."),"FarinaBook");
            } finally { Current=null; instance=null; Volatile.Write(ref opening,0); }
        });
    }

    static async Task<PdfDocument> LoadPdf(string path)
    {
        var doc=await PdfDocument.LoadFromFileAsync(await StorageFile.GetFileFromPathAsync(path));
        if (doc.IsPasswordProtected || doc.PageCount is 0 or > 100000) throw new InvalidDataException();
        return doc;
    }

    static async Task<Bitmap> Render(PdfDocument doc,int page,int width)
    {
        using var source=doc.GetPage((uint)(page-1));
        double ratio=source.Size.Height/source.Size.Width;
        if(!double.IsFinite(ratio) || ratio is < .02 or > 50) throw new InvalidDataException();
        width=Math.Max(1,Math.Min(Math.Clamp(width,240,2400),(int)(3200/ratio)));
        using var buffer=new InMemoryRandomAccessStream();
        await source.RenderToStreamAsync(buffer,new PdfPageRenderOptions{DestinationWidth=(uint)width,DestinationHeight=(uint)Math.Max(1,Math.Round(width*ratio))});
        buffer.Seek(0);
        using var input=buffer.AsStreamForRead();
        using var image=Image.FromStream(input);
        return new Bitmap(image);
    }
    // At most one small preview is rendered at a time. Never capture the desktop.
    internal static void Preview(Snapshot target,int number)
    {
        var reader=instance;
        if(reader==null || Current?.Window!=target.Window || number<1 || number>target.Count)return;
        reader.Post(()=>reader.PreviewPage(number));
    }
    async void PreviewPage(int number)
    {
        wantedThumb=number;
        if(previewing || done || loading || number==displayedThumb)return;
        previewing=true;
        try {
            while(!done && !loading && wantedThumb!=displayedThumb){
                int target=wantedThumb;
                await Task.Delay(45);
                if(done || loading || target!=wantedThumb)continue;
                using var raw=await Render(document,target,240);
                if(done || target!=wantedThumb) continue;
                SetThumbnail(raw,target);
            }
        } catch { } finally {previewing=false;}
    }
    void SetThumbnail(Bitmap full,int number)
    {
        double scale=Math.Min(62d/full.Width,46d/full.Height);
        var small=new Bitmap(full,Math.Max(1,(int)(full.Width*scale)),Math.Max(1,(int)(full.Height*scale)));
        lock(thumbGate){
            thumb?.Dispose();
            thumb=small;
            displayedThumb=number;
        }
    }
    internal static void DrawThumbnail(Graphics g,Snapshot target,int number,float center)
    {
        var reader=instance;
        if(reader==null || Current?.Window!=target.Window || WorkContext.GetForegroundWindow()!=target.Window)return;
        lock(reader.thumbGate){
            if(reader.thumb is not { } image || reader.displayedThumb!=number)return;
            g.DrawImageUnscaled(image,(int)(center-image.Width/2f),30-image.Height/2);
        }
    }
    internal static async Task Check()
    {
        // Generate a temporary three-page fixture, independent of user documents.
        var text=new System.Text.StringBuilder("%PDF-1.4\n");
        var offsets=new List<int>();
        void Obj(string value){
            offsets.Add(text.Length);
            text.Append($"{offsets.Count} 0 obj\n{value}\nendobj\n");
        }
        Obj("<< /Type /Catalog /Pages 2 0 R >>");
        Obj("<< /Type /Pages /Count 3 /Kids [3 0 R 5 0 R 7 0 R] >>");
        foreach(var color in new[]{"1 0 0","0 1 0","0 0 1"}){
            Obj($"<< /Type /Page /Parent 2 0 R /MediaBox [0 0 400 300] /Resources << >> /Contents {offsets.Count+2} 0 R >>");
            string stream=$"{color} rg 0 0 400 300 re f\n";
            Obj($"<< /Length {stream.Length} >>\nstream\n{stream}endstream");
        }
        int xref=text.Length;
        text.Append("xref\n0 9\n0000000000 65535 f \n");
        foreach(var offset in offsets)text.Append($"{offset:D10} 00000 n \n");
        text.Append($"trailer\n<< /Size 9 /Root 1 0 R >>\nstartxref\n{xref}\n%%EOF\n");
        string file=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString("N")+".pdf");
        try {
            File.WriteAllText(file,text.ToString(),System.Text.Encoding.ASCII);
            await Verify(file);
        } finally {File.Delete(file);}
    }
    static async Task Verify(string path)
    {
        var doc=await LoadPdf(path);
        if(doc.PageCount!=3)throw new InvalidDataException("Test document");
        using var first=await Render(doc,1,400);
        using var last=await Render(doc,3,400);
        if(first.Width!=400 || first.GetPixel(200,150).ToArgb()==last.GetPixel(200,150).ToArgb()) throw new InvalidDataException("PDF output");
    }

    void Post(Action action)
    {
        try { if(IsHandleCreated && !done) BeginInvoke((Action)(()=>{if(!done)action();})); }
        catch(InvalidOperationException) { }
    }
    internal static void Send(Snapshot target,int command,int number=0)
    {
        var reader=instance;
        reader?.Post(()=>{
            if(Current?.Window!=target.Window || reader.Handle!=target.Window || Form.ActiveForm!=reader) return;
            reader.Execute(command,number);
        });
    }
    void Publish()
    {
        counter.Text=$"{page}  /  {document.PageCount}"+(mark>0 ? $"    ★ {mark}" : "");
        Current=new(Handle,page,(int)document.PageCount,mark,wide);
    }
    void Execute(int command,int number=0)
    {
        if(done)return;
        switch(command){
            case 1:number=page-1;break;
            case 2:number=page+1;break;
            case 3:wide=!wide;number=page;break;
            case 4:mark=mark==page ? 0 : page;Publish();return;
            case 5:if(mark==0)return;number=mark;break;
            case 6:WindowState=WindowState==FormWindowState.Maximized?FormWindowState.Normal:FormWindowState.Maximized;return;
            case 0:break;
            default:return;
        }
        page=Math.Clamp(number,1,(int)document.PageCount);
        RefreshPage();
    }
    async void RefreshPage()
    {
        if(done || !IsHandleCreated || WindowState==FormWindowState.Minimized)return;
        Publish();
        request++;
        if(loading)return;
        loading=true;
        try{
            while(!done){
                int version=request, width=Math.Max(240,surface.ClientSize.Width-44), height=Math.Max(180,surface.ClientSize.Height-24);
                int number=page;
                double ratio;
                using(var pdf=document.GetPage((uint)(number-1))) ratio=pdf.Size.Height/pdf.Size.Width;
                int dest=wide ? width : Math.Max(1,Math.Min(width,(int)(height/ratio)));
                var image=await Render(document,number,(int)(dest*1.25));
                if(done||version!=request){image.Dispose();continue;}
                var old=view.Image;
                surface.AutoScrollPosition=Point.Empty;
                int h=Math.Clamp((int)(dest*ratio),1,100000);
                view.SetBounds(Math.Max(0,(width+24-dest)/2),Math.Max(12,(height+24-h)/2),dest,h);
                view.Image=image;
                old?.Dispose();
                wantedThumb=number;
                SetThumbnail(image,number);
                Publish();
                break;
            }
        } catch { if(!done){var old=view.Image;view.Image=null;old?.Dispose();counter.Text=T("Pagina non leggibile","Page unavailable");} }
        finally {loading=false;}
    }

    DeskReader(PdfDocument doc)
    {
        document=doc;
        Text="FarinaBook   ·   PDF";
        MinimumSize=new Size(740,420);
        Size=new Size(1080,800);
        StartPosition=FormStartPosition.CenterScreen;
        KeyPreview=true;
        Font=new Font("Segoe UI",10);
        ForeColor=Color.WhiteSmoke;
        BackColor=surface.BackColor;
        Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        Controls.Add(surface);
        Controls.Add(strip);
        surface.Controls.Add(view);
        void Key(string text,int id,int w=82){
            var b=new Button{Text=text,Width=w,Height=34,FlatStyle=FlatStyle.Flat,ForeColor=Color.White,BackColor=Color.FromArgb(49,56,68),TabStop=false};
            b.FlatAppearance.BorderSize=0;
            b.Click+=(_,_)=>Execute(id);
            strip.Controls.Add(b);
        }
        Key("‹",1,48); strip.Controls.Add(counter);Key("›",2,48);
        Key(T("Adatta / Zoom","Fit / Zoom"),3,124); Key(T("★  Segna","★  Mark"),4,92);
        Key(T("Vai a ★","Go to ★"),5); Key(T("Espandi","Expand"),6,94);
        resize.Tick+=(_,_)=>{resize.Stop();RefreshPage();};
        Resize+=(_,_)=>{resize.Stop();resize.Start();};
        Shown+=(_,_)=>RefreshPage();
        KeyDown+=(_,e)=>{
            int cmd=e.KeyCode switch {Keys.Left or Keys.PageUp=>1,Keys.Right or Keys.PageDown=>2,Keys.F11=>6,Keys.Space=>3,_=>-1};
            if(cmd<0)return;
            e.Handled=e.SuppressKeyPress=true;
            Execute(cmd);
        };
        FormClosed+=(_,_)=>{
            done=true;Current=null;resize.Dispose();view.Image?.Dispose();
            lock(thumbGate){thumb?.Dispose();thumb=null;}
        };
    }
}
