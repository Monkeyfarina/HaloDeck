using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

// The favorite is an opaque identifier. The invitation is never a shell argument,
// a log field, or part of the portable favorites JSON.
internal static class WebexLink
{
    internal const string Id = "farinabook:webex";
    const string FileName = "webex.bin";
    static long next;
    static int editing;
    static string T(string it, string en) => UiLanguage.T(it,en);
    internal static Entry Item => new(T("Webex · Riunione","Webex · Meeting"), Id);
    internal static bool Available => File.Exists(FileName);
    internal static bool Valid(string? value) => value != null && value.Length < 350 &&
        Regex.IsMatch(value, @"\Ahttps://([a-z0-9][a-z0-9-]{0,62})\.webex\.com/\1/j\.php\?MTID=m[0-9a-fA-F]{32}\z", RegexOptions.CultureInvariant);

    internal static string? Read()
    {
        try {
            if (new FileInfo(FileName).Length is <1 or >4096) return null;
            byte[] data = ProtectedData.Unprotect(File.ReadAllBytes(FileName),null,DataProtectionScope.CurrentUser);
            try {
                string address=Encoding.UTF8.GetString(data);
                return Valid(address) ? address : null;
            } finally { CryptographicOperations.ZeroMemory(data); }
        } catch { return null; }
    }

    internal static void Save(string address)
    {
        if (!Valid(address)) throw new InvalidDataException("Webex link");
        var data=Encoding.UTF8.GetBytes(address);
        string tmp=FileName+"."+Guid.NewGuid().ToString("N")+".tmp";
        try {
            File.WriteAllBytes(tmp, ProtectedData.Protect(data,null,DataProtectionScope.CurrentUser));
            File.Move(tmp,FileName,true);
        } finally {
            CryptographicOperations.ZeroMemory(data);
            if (File.Exists(tmp)) File.Delete(tmp);
        }
    }

    internal static Bitmap IconImage()
    {
        foreach (var root in new[]{Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData)+@"\Programs",
                                     Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles)})
        {
            try {
                string app=Path.Combine(root,"Cisco Spark","CiscoCollabHost.exe");
                if (!File.Exists(app)) continue;
                using var icon=Icon.ExtractIcon(app,0,48);
                if (icon==null) continue;
                using var raw=icon.ToBitmap();
                return new Bitmap(raw,48,48);
            } catch { }
        }
        var image=new Bitmap(48,48);
        using var g=Graphics.FromImage(image);
        g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        using var bg=new SolidBrush(Color.FromArgb(22,108,139));
        g.FillEllipse(bg,1,1,46,46);
        using var font=new Font("Segoe UI Semibold",28,GraphicsUnit.Pixel);
        g.DrawString("W",font,Brushes.White,5,4);
        return image;
    }

    internal static void Open()
    {
        long now=Environment.TickCount64, prior=Interlocked.Read(ref next);
        if (now<prior || Interlocked.CompareExchange(ref next, now+3500, prior)!=prior) return;
        try {
            string? address=Read();
            if(address==null) {
                MessageBox.Show(T("Imposta un link Webex da Win+A → Strumenti.","Set a Webex link in Win+A → Tools."),"FarinaBook");
                return;
            }
            using var process=Process.Start(new ProcessStartInfo(address){UseShellExecute=true});
        } catch {
            MessageBox.Show(T("Il browser predefinito non ha aperto il link.","The default browser could not open the link."),"FarinaBook");
        }
    }
    internal static void Configure()
    {
        if(Interlocked.Exchange(ref editing,1)!=0) return;
        Favorites.Sta(() => {
            try {
                using var form=new Form{Text="FarinaBook   ·   Webex",ClientSize=new Size(500,192),FormBorderStyle=FormBorderStyle.FixedDialog,
                    StartPosition=FormStartPosition.CenterScreen,MaximizeBox=false,MinimizeBox=false,AutoScaleMode=AutoScaleMode.Dpi,Font=new Font("Segoe UI",10)};
                var note=new Label{Bounds=new Rectangle(16,12,470,52),Text=T("Incolla un link di invito Webex con MTID. Dopo il salvataggio scegli Webex · Riunione tra i preferiti.","Paste a Webex invitation with MTID. After saving, select Webex · Meeting in Favorites.")};
                var field=new TextBox{Bounds=new Rectangle(16,72,468,32),MaxLength=350,UseSystemPasswordChar=true,PlaceholderText="https://….webex.com/…/j.php?MTID=…"};
                var save=new Button{Bounds=new Rectangle(366,130,118,36),Text=T("Salva","Save"),Enabled=false};
                var remove=new Button{Bounds=new Rectangle(16,130,150,36),Text=T("Rimuovi link","Remove link"),Enabled=Available};
                var cancel=new Button{Bounds=new Rectangle(239,130,118,36),Text=T("Annulla","Cancel"),DialogResult=DialogResult.Cancel};
                form.CancelButton=cancel;
                field.TextChanged+=(_,_)=>save.Enabled=Valid(field.Text.Trim());
                save.Click+=(_,_)=>{try { Save(field.Text.Trim()); form.Close(); }catch {note.Text=T("Salvataggio non riuscito.","Could not save.");}};
                remove.Click+=(_,_)=>{
                    if(MessageBox.Show(form,T("Rimuovere il link salvato?","Remove saved link?"),"Webex",MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.Yes) return;
                    try {File.Delete(FileName);form.Close();}catch {note.Text=T("Rimozione non riuscita.","Could not remove.");}
                };
                form.Controls.AddRange([note,field,remove,cancel,save]);
                form.ShowDialog();
            } finally { Volatile.Write(ref editing,0); }
        });
    }
}
