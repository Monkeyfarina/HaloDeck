sealed class AppStrip(int width)
{
    readonly float start = width / 12f, unit = width / 16f;
    float from;
    int initial, count, origin;
    bool moved;
    public float Offset;
    public int Target;
    public int Max => Math.Max(0, count - 4);
    public void Reset(int n)
    {
        count = n;
        Offset = Target = 0;
    }
    public void Step()
    {
        Offset += (Target - Offset) * .38f;
        if (Math.Abs(Target - Offset) < .02f)
            Offset = Target;
    }
    public void Begin(int x)
    {
        initial = x;
        from = Offset;
        moved = false;
        origin = Index(x);
    }
    int Index(int x) => (int)Math.Floor((x - start) / unit + from);
    public int Move(int x, bool up)
    {
        int dx = initial - x;
        moved |= Math.Abs(dx) > 23;
        if (moved)
            Offset = Math.Clamp(from + dx / unit, 0, Max);
        if (!up)
            return -1;
        Target = Math.Clamp((int)Math.Round(Offset), 0, Max);
        if (moved)
        {
            if (Math.Abs(dx) > 36 && Target == (int)Math.Round(from))
                Target = Math.Clamp(Target + Math.Sign(dx), 0, Max);
            return -1;
        }
        return x >= start && x < start + 4 * unit && origin == Index(x) && origin >= 0 && origin < count ? origin + 1 : 0;
    }
    public void Draw(Graphics g, Tile[] tiles, Color accent)
    {
        var state = g.Save();
        g.SetClip(new RectangleF(start, 0, 4 * unit, 60));
        for (int n = 0; n < tiles.Length; n++)
        {
            float x = start + unit * (n + .5f - Offset);
            if (x < start - 25 || x > start + 4 * unit + 25)
                continue;
            g.DrawImage(tiles[n].Image, x - 22, 5, 44, 44);
        }
        if (tiles.Length < 4)
        {
            using var plus = new Pen(accent, 2.7f) { StartCap = System.Drawing.Drawing2D.LineCap.Round, EndCap = System.Drawing.Drawing2D.LineCap.Round };
            float x = start + unit * (tiles.Length + .5f);
            g.DrawLine(plus, x - 10, 28, x + 10, 28);
            g.DrawLine(plus, x, 18, x, 38);
        }
        if (Max > 0)
        {
            float length = 4 * unit - 40;
            using var pen = new Pen(Color.FromArgb(57, 63, 73), 3);
            g.DrawLine(pen, start + 20, 55, start + 20 + length, 55);
            pen.Color = accent;
            float left = start + 20 + length * Offset / count;
            g.DrawLine(pen, left, 55, left + length * 4 / count, 55);
        }
        g.Restore(state);
    }
    public static void Check()
    {
        foreach (int w in new[] { 2008, 2170 })
            for (int n = 1; n <= 9; n++)
            {
                var d = new AppStrip(w);
                d.Reset(n);
                int x = w / 4;
                d.Begin(x);
                if (d.Move(x - 190, true) != -1)
                    throw new Exception("swipe opened app");
                d.Begin(x);
                d.Move(x + 95, false);
                if (d.Move(x, true) != -1)
                    throw new Exception("reversal opened app");
                for (int k = 0; k <= d.Max; k++)
                {
                    d.Offset = d.Target = k;
                    for (int j = 0; j < Math.Min(4, n); j++)
                    {
                        int center = (int)(w / 12f + w / 16f * (j + .5f));
                        d.Begin(center);
                        if (d.Move(center, true) != j + k + 1)
                            throw new Exception("wrong app");
                    }
                }
            }
    }
}
