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
    const string prefix = @"shell:AppsFolder\";
    static string Target(Entry app) => System.IO.Path.IsPathFullyQualified(app.Path) ? app.Path : prefix + app.Path;
    static Bitmap Picture(Entry e)
    {
        try
        {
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
        else if (File.Exists(file))
        {
            var list = JsonSerializer.Deserialize<Entry[]>(File.ReadAllText(file)) ?? [];
            Tiles = list.Take(9).Select(x => new Tile(x, Picture(x))).ToArray();
        }
    }
    public void Tap(int slot)
    {
        var tiles = Tiles;
        if (slot >= 1 && slot <= tiles.Length)
        {
            var app = tiles[slot - 1].App;
            Sta(() =>
            {
                try
                {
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
        using var form = new Form { Text = UiLanguage.T("HaloDeck  •  App preferite", "HaloDeck  •  Favorite apps"), StartPosition = FormStartPosition.CenterScreen, ClientSize = new Size(540, 600), FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false, Font = new Font("Segoe UI", 11), AutoScaleMode = AutoScaleMode.Dpi };
        var search = new TextBox { PlaceholderText = UiLanguage.T("Cerca tra le app di Windows", "Search Windows apps"), Bounds = new Rectangle(18, 18, 504, 34) };
        var list = new ListBox { Bounds = new Rectangle(18, 64, 504, 450), DrawMode = DrawMode.OwnerDrawFixed, ItemHeight = 43, IntegralHeight = false };
        var label = new Label { Bounds = new Rectangle(18, 520, 510, 30) };
        var done = new Button { Text = UiLanguage.T("Salva", "Save"), Bounds = new Rectangle(392, 555, 130, 36) };
        var cancel = new Button { Text = UiLanguage.T("Annulla", "Cancel"), Bounds = new Rectangle(250, 555, 130, 36), DialogResult = DialogResult.Cancel };
        form.Controls.AddRange([search, list, label, done, cancel]);
        form.CancelButton = cancel;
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
        list.MouseUp += (_, e) => { if (e.Button == MouseButtons.Left) Toggle(list.IndexFromPoint(e.Location)); };
        list.KeyDown += (_, e) => { if (e.KeyCode == Keys.Space) Toggle(list.SelectedIndex); };
        search.TextChanged += (_, _) => Filter();
        done.Click += (_, _) =>
        {
            try
            {
                var updated = chosen.Select(x => new Tile(x, Picture(x))).ToArray();
                File.WriteAllText(file + ".tmp", JsonSerializer.Serialize(chosen));
                File.Move(file + ".tmp", file, true);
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
            all = chosen.Concat(Apps()).DistinctBy(a => a.Path).ToList();
            Filter();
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
