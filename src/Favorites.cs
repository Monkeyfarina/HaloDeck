using System.Runtime.InteropServices;
using System.Text.Json;
using System.Diagnostics;
using WindowsTouchBar.Interop;

sealed class Light
{
    public volatile int Level = -1;
    public volatile bool Error;
    public int Busy;
    public void Change(int step)
    {
        if (Interlocked.Exchange(ref Busy, 1) != 0)
            return;
        try
        {
            Level = step == 0 ? KeyboardBacklightAPI.GetCurrentBrightness() : KeyboardBacklightAPI.Adjust(step);
            Error = false;
        }
        catch (Exception ex) { Error = true; Debug.WriteLine(ex); }
        finally { Volatile.Write(ref Busy, 0); }
    }
}
record Entry(string Name, string Path);
record Tile(Entry App, Bitmap Image);
sealed class Favorites
{
    [ComImport, Guid("bcc18b79-ba16-442f-80c4-8a59c30c463b"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface Factory
    {
        void GetImage(Size size, uint flags, out IntPtr bitmap);
    }
    [DllImport("shell32.dll", CharSet = CharSet.Unicode, PreserveSig = false)]
    static extern void SHCreateItemFromParsingName(string path, IntPtr ctx, ref Guid iid, [MarshalAs(UnmanagedType.Interface)] out Factory factory);
    [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr h);
    // Only the known Epic launch target is supported outside AppsFolder.
    internal const string Fortnite = "com.epicgames.launcher://apps/fn%3A4fe75bbc5a674f4f9b356b5c90567da5%3AFortnite?action=launch&silent=true";
    static string EpicBinary => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
        @"Epic Games\Fortnite\FortniteGame\Binaries\Win64\FortniteBootstrapper.exe");
    const string prefix = @"shell:AppsFolder\";
    static string Target(Entry app) => System.IO.Path.IsPathFullyQualified(app.Path) ? app.Path : prefix + app.Path;
    static Bitmap Picture(Entry e)
    {
        if (e.Path == WebexLink.Id) return WebexLink.IconImage();
        try
        {
            if (e.Path == Fortnite)
            {
                using var icon = Icon.ExtractAssociatedIcon(EpicBinary);
                using var bmp = icon?.ToBitmap();
                if (bmp != null) return new Bitmap(bmp,48,48);
            }
            Guid guid = typeof(Factory).GUID;
            SHCreateItemFromParsingName(Target(e), IntPtr.Zero, ref guid, out var factory);
            try
            {
                factory.GetImage(new Size(48, 48), 4, out IntPtr h);
                try
                {
                    using var raw = Image.FromHbitmap(h);
                    var area = new Rectangle(0, 0, raw.Width, raw.Height);
                    var data = raw.LockBits(area, System.Drawing.Imaging.ImageLockMode.ReadOnly, System.Drawing.Imaging.PixelFormat.Format32bppRgb);
                    try
                    {
                        using var argb = new Bitmap(area.Width, area.Height, data.Stride, System.Drawing.Imaging.PixelFormat.Format32bppPArgb, data.Scan0);
                        var result = new Bitmap(argb, 48, 48);
                        for (int x = 5; x < 48; x += 8)
                            for (int y = 5; y < 48; y += 8)
                                if (result.GetPixel(x, y).A > 0)
                                    return result;
                        result.Dispose();
                        return new Bitmap(raw, 48, 48);
                    }
                    finally { raw.UnlockBits(data); }
                }
                finally { DeleteObject(h); }
            }
            finally { Marshal.ReleaseComObject(factory); }
        }
        catch
        {
            var b = new Bitmap(48, 48);
            using var g = Graphics.FromImage(b);
            g.Clear(Color.SteelBlue);
            using var f = new Font("Segoe UI", 22, FontStyle.Bold);
            g.DrawString(e.Name[..1], f, Brushes.White, 5, 2);
            return b;
        }
    }
    static List<Entry> Apps()
    {
        dynamic shell = Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application")!)!;
        dynamic folder = shell.NameSpace("shell:AppsFolder");
        var apps = new List<Entry>();
        if (WebexLink.Available) apps.Add(WebexLink.Item);
        if (File.Exists(EpicBinary)) apps.Add(new Entry("Fortnite", Fortnite));
        foreach (dynamic item in folder.Items())
        {
            try
            {
                string name = item.Name, path = item.Path;
                if (!string.IsNullOrWhiteSpace(name) && !string.IsNullOrWhiteSpace(path))
                    apps.Add(new(name, path));
            }
            catch { }
        }
        return apps.DistinctBy(x => x.Path).OrderBy(x => x.Name).ToList();
    }
    const string file = "preferiti.json";
    public volatile Tile[] Tiles = [];
    public volatile string Note = "";
    int opened;
    readonly object loadGate = new();
    bool loaded, damaged;
    internal static Entry[] Parse(string data)
    {
        var list = JsonSerializer.Deserialize<Entry?[]>(data);
        if (list == null || list.Length > 9 || list.Any(e => e == null ||
            string.IsNullOrWhiteSpace(e.Name) || string.IsNullOrWhiteSpace(e.Path)))
            throw new InvalidDataException("Invalid favorites");
        return list.OfType<Entry>().DistinctBy(e => e.Path, StringComparer.OrdinalIgnoreCase).ToArray();
    }
    static Entry[] ReadEntries(string path)
    {
        if (new FileInfo(path).Length > 1024 * 1024) throw new InvalidDataException("Favorites too large");
        return Parse(File.ReadAllText(path));
    }
    internal void Save(IReadOnlyCollection<Entry> selected)
    {
        var pending = file + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            var json = JsonSerializer.Serialize(selected);
            Parse(json);
            File.WriteAllText(pending, json);
            if (!File.Exists(file)) File.Move(pending, file);
            else File.Replace(pending, file, damaged ? file + ".damaged" : file + ".bak");
            damaged = false;
        }
        finally { if (File.Exists(pending)) File.Delete(pending); }
    }
    volatile Form? picker;
    [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr handle, int command);
    [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr handle);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr handle);
    static void Reveal(Form f)
    {
        if (f.IsDisposed || !f.IsHandleCreated)
            return;
        ShowWindow(f.Handle, 9);
        f.TopMost = true;
        f.BringToFront();
        f.Activate();
        SetForegroundWindow(f.Handle);
        f.TopMost = false;
    }
    public void Edit()
    {
        if (Interlocked.Exchange(ref opened, 1) != 0)
        {
            try
            {
                var active = picker;
                if (active != null)
                    active.BeginInvoke((Action)(() => Reveal(active)));
            }
            catch (InvalidOperationException) { }
            return;
        }
        Sta(() => { try { Note = UiLanguage.T("Sul PC", "On PC"); SelectApps(); Note = ""; } catch (Exception e) { Note = UiLanguage.T("Errore", "Error"); File.WriteAllText("picker-error.log", e.ToString()); } finally { picker = null; Interlocked.Exchange(ref opened, 0); } });
    }
    public static void Sta(Action action)
    {
        var t = new Thread(() => { try { action(); } catch (Exception ex) { Debug.WriteLine(ex); } }) { IsBackground = true };
        t.SetApartmentState(ApartmentState.STA);
        t.Start();
    }
    public void Load(bool test)
    {
        if (test)
        {
            var apps = Apps();
            Tiles = apps.Take(9).Select(x => new Tile(x, Picture(x))).ToArray();
            if (Tiles.Length == 0)
                throw new Exception("No applications");
        }
        else lock (loadGate)
        {
            if (loaded) return;
            try
            {
                if (File.Exists(file)) Tiles = ReadEntries(file).Select(x => new Tile(x, Picture(x))).ToArray();
            }
            catch (Exception e) when (e is IOException or InvalidDataException or JsonException or UnauthorizedAccessException)
            {
                damaged = true;
                Note = UiLanguage.T("Verifica app", "Check apps");
                try
                {
                    if (File.Exists(file + ".bak"))
                        Tiles = ReadEntries(file + ".bak").Select(x => new Tile(x, Picture(x))).ToArray();
                }
                catch (Exception ex) { Debug.WriteLine(ex.Message); }
            }
            loaded = true;
        }
    }
    internal bool Reorder(Tile[] original,int from,int to)
    {
        if(from==to || (uint)from>=original.Length || (uint)to>=original.Length ||
           Interlocked.CompareExchange(ref opened,1,0)!=0)return false;
        try{
            lock(loadGate){
                if(original!=Tiles || damaged || !ReadEntries(file).SequenceEqual(original.Select(t=>t.App)))return false;
                var list=original.ToList();
                list.RemoveAt(from);
                list.Insert(to,original[from]);
                var result=list.ToArray();
                Save(result.Select(t=>t.App).ToArray());
                Tiles=result;
                Note="";
                return true;
            }
        }catch(Exception e) when(e is IOException or UnauthorizedAccessException or InvalidDataException or JsonException){
            Note=UiLanguage.T("Ordine non salvato","Order not saved");return false;
        }finally{Interlocked.Exchange(ref opened,0);}
    }
    public void Tap(int slot,Tile[] tiles)
    {
        if(tiles!=Tiles || Volatile.Read(ref opened)!=0)return;
        if (slot >= 1 && slot <= tiles.Length)
        {
            var app = tiles[slot - 1].App;
            Sta(() =>
            {
                try
                {
                    if (app.Path == WebexLink.Id)
                    {
                        WebexLink.Open();
                        return;
                    }
                    if (app.Path == Fortnite)
                    {
                        Process.Start(new ProcessStartInfo(Fortnite) { UseShellExecute = true });
                        Note = "";
                        return;
                    }
                    dynamic shell = Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application")!)!;
                    dynamic folder = shell.NameSpace("shell:AppsFolder");
                    foreach (dynamic item in folder.Items())
                    {
                        if (string.Equals((string)item.Path, app.Path, StringComparison.OrdinalIgnoreCase))
                        {
                            item.InvokeVerb();
                            Note = "";
                            return;
                        }
                    }
                    Note = UiLanguage.T("Assente", "Missing");
                }
                catch { Note = UiLanguage.T("Errore", "Error"); }
            });
            return;
        }
        Edit();
    }
    public void SelectApps(bool test = false)
    {
        using var form = new Form { Text = UiLanguage.T("Farina Hub  •  App preferite", "Farina Hub  •  Favorite apps"), StartPosition = FormStartPosition.CenterScreen, ClientSize = new Size(540, 600), FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false, Font = new Font("Segoe UI", 11), AutoScaleMode = AutoScaleMode.Dpi };
        var search = new TextBox { PlaceholderText = UiLanguage.T("Cerca tra le app di Windows", "Search Windows apps"), Bounds = new Rectangle(18, 18, 504, 34) };
        var list = new ListBox { Bounds = new Rectangle(18, 64, 504, 450), DrawMode = DrawMode.OwnerDrawFixed, ItemHeight = 43, IntegralHeight = false };
        var label = new Label { Bounds = new Rectangle(18, 520, 510, 30) };
        var done = new Button { Text = UiLanguage.T("Salva", "Save"), Bounds = new Rectangle(392, 555, 130, 36) };
        var cancel = new Button { Text = UiLanguage.T("Annulla", "Cancel"), Bounds = new Rectangle(250, 555, 130, 36), DialogResult = DialogResult.Cancel };
        form.Controls.AddRange([search, list, label, done, cancel]);
        form.CancelButton = cancel;
        if (!test) Load(false);
        var chosen = Tiles.Select(t => t.App).ToList();
        var icons = new Dictionary<Entry, Bitmap>();
        var all = new List<Entry>(chosen);
        void Filter()
        {
            list.BeginUpdate();
            list.Items.Clear();
            foreach (var a in all.Where(x => x.Name.Contains(search.Text, StringComparison.CurrentCultureIgnoreCase)))
                list.Items.Add(a);
            list.EndUpdate();
            label.Text = $"{chosen.Count}/9   ·   " + UiLanguage.T("Seleziona le app in ordine. Un altro clic le rimuove.", "Select apps in order. Click again to remove.");
        }
        list.DrawItem += (_, e) =>
        {
            if (e.Index < 0 || e.Index >= list.Items.Count || list.Items[e.Index] is not Entry a)
                return;
            int index = chosen.IndexOf(a);
            var r = e.Bounds;
            e.Graphics.FillRectangle(index >= 0 ? Brushes.AliceBlue : Brushes.White, r);
            if (!icons.TryGetValue(a, out var icon))
                icons[a] = icon = Picture(a);
            e.Graphics.DrawImage(icon, 10, r.Y + 5, 32, 32);
            TextRenderer.DrawText(e.Graphics, a.Name, form.Font, new Rectangle(53, r.Y, 375, r.Height), Color.FromArgb(22, 33, 45), TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            TextRenderer.DrawText(e.Graphics, index < 0 ? "+" : (index + 1).ToString(), form.Font, new Point(449, r.Y + 11), Color.RoyalBlue);
        };
        void Toggle(int i)
        {
            if (i < 0 || i >= list.Items.Count || list.Items[i] is not Entry a)
                return;
            if (!chosen.Remove(a))
            {
                if (chosen.Count == 9)
                {
                    label.Text = UiLanguage.T("Hai già 9 app. Togli una preferita per fare spazio.", "All 9 slots are full. Remove a favorite to add another.");
                    return;
                }
                chosen.Add(a);
            }
            label.Text = $"{chosen.Count}/9   ·   " + UiLanguage.T("Salva per aggiornare la Touch Bar.", "Save to update your Touch Bar.");
            list.Invalidate();
        }
        int pressed = -1;
        list.MouseDown += (_, e) => pressed = e.Button == MouseButtons.Left ? list.IndexFromPoint(e.Location) : -1;
        list.MouseUp += (_, e) =>
        {
            int index = pressed;
            pressed = -1;
            if (e.Button == MouseButtons.Left && index >= 0 && list.IndexFromPoint(e.Location) == index) Toggle(index);
        };
        list.KeyDown += (_, e) => { if (e.KeyCode == Keys.Space) Toggle(list.SelectedIndex); };
        search.TextChanged += (_, _) => Filter();
        done.Click += (_, _) =>
        {
            try
            {
                var updated = chosen.Select(x => new Tile(x, Picture(x))).ToArray();
                Save(chosen);
                Tiles = updated;
                form.Close();
            }
            catch { label.Text = UiLanguage.T("Salvataggio non riuscito. Riprova.", "Could not save your favorites. Try again."); }
        };
        picker = form;
        label.Text = UiLanguage.T("Caricamento delle applicazioni…", "Loading apps…");
        form.Shown += (_, _) =>
        {
            Reveal(form);
            bool catalogOk = true;
            try { all = chosen.Concat(Apps()).DistinctBy(a => a.Path, StringComparer.OrdinalIgnoreCase).ToList(); }
            catch (Exception ex) { Debug.WriteLine(ex.Message); catalogOk = false; }
            Filter();
            if (!catalogOk) label.Text = UiLanguage.T("Elenco app non disponibile.", "App list unavailable.");
            else if (damaged) label.Text = UiLanguage.T("File danneggiato. Verifica le app prima di salvare.", "Damaged file. Check your apps before saving.");
            search.Focus();
            if (test)
            {
                form.BeginInvoke((Action)(() =>
                {
                    if (!IsWindowVisible(form.Handle) || list.Items.Count < 2)
                    {
                        File.WriteAllText("result.txt", "not visible or no apps");
                        form.Close();
                        return;
                    }
                    int n = list.Items.Count;
                    Toggle(0);
                    Toggle(1);
                    Toggle(0);
                    search.Text = chosen[0].Name;
                    if (list.Items.Count == 0)
                    {
                        File.WriteAllText("result.txt", "filter failed");
                        form.Close();
                        return;
                    }
                    done.PerformClick();
                    var saved = new Favorites();
                    saved.Load(false);
                    File.WriteAllText("result.txt", $"visible={IsWindowVisible(form.Handle)} apps={n} saved={saved.Tiles.Length} match={saved.Tiles.Length == 1 && saved.Tiles[0].App == chosen[0]}");
                }));
            }
        };
        form.Load += (_, _) => form.BeginInvoke((Action)(() => Reveal(form)));
        form.ShowDialog();
        foreach (var b in icons.Values)
            b.Dispose();
    }
}
