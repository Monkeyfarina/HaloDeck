using System.Collections.Concurrent;
using WindowsTouchBar.Events;

// Render on the same thread that owns the form. Never send a click to a background window.
sealed class DesktopBar : Form
{
    readonly PictureBox panel = new() { Dock = DockStyle.Fill, SizeMode = PictureBoxSizeMode.StretchImage };
    protected override bool ShowWithoutActivation => !Enabled;
    public DesktopBar(int width, int height, ConcurrentQueue<TouchEventArgs> input, bool smoke = false)
    {
        if (smoke) Enabled = false;
        Text = "HaloDeck   •   Desktop";
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        TopMost = true;
        StartPosition = FormStartPosition.Manual;
        var area = Screen.PrimaryScreen!.WorkingArea;
        int size = Math.Min(width, area.Width - 48);
        ClientSize = new Size(size, Math.Max(46, size * height / width));
        Location = new Point(area.Left + (area.Width - Width) / 2, area.Bottom - Height - 18);
        Controls.Add(panel);
        bool held = false;
        int last = 0;
        void Send(MouseEventArgs e, TouchEventType type)
        {
            last = Math.Clamp(e.X * width / Math.Max(1, panel.Width), 0, width - 1);
            input.Enqueue(new TouchEventArgs(last, height / 2, type));
        }
        panel.MouseDown += (_, e) => { if (e.Button == MouseButtons.Left) { held = true; Send(e, TouchEventType.TouchDown); } };
        panel.MouseMove += (_, e) => { if (held) Send(e, TouchEventType.TouchMove); };
        panel.MouseUp += (_, e) => { if (held && e.Button == MouseButtons.Left) { held = false; Send(e, TouchEventType.TouchUp); } };
        Show();
    }
    public bool PaintFrame(Bitmap image)
    {
        if (IsDisposed)
            return false;
        panel.Image = image;
        panel.Invalidate();
        Application.DoEvents();
        return !IsDisposed;
    }
}
