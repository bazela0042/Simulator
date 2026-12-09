#nullable disable
using System.Collections.Generic;
using System.Drawing.Drawing2D;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using System;

namespace HistoricalModule
{
    // ==================================================================
    //  THEME (colour palette)
    // ==================================================================
    static class Theme
    {
        static Color H(string hex) { return ColorTranslator.FromHtml(hex); }

        // ---- DOW University palette ----
        public static Color Ivory = H("#F4F6FA");       // main background (off white)
        public static Color Card = H("#FFFFFF");        // cards
        public static Color Input = H("#FFFFFF");       // grid / inputs
        public static Color Plum = H("#FFFFFF");        // inner panels, charts (white)
        public static Color Sage = Plum;
        public static Color Tint = H("#EAF0F9");        // light blue tint (inactive tabs, total rows)
        public static Color DarkPurple = H("#172B55");  // primary navy (header, table headers)
        public static Color Royal = H("#2455A4");       // secondary royal blue (active tab)
        public static Color RoyalDark = H("#1D4890");   // active tab hover
        public static Color Gold = H("#D5A83B");        // highlight
        public static Color Forest = H("#172B55");      // headings (navy)
        public static Color Terra = Gold;               // main buttons (gold)
        public static Color Muted = H("#64748B");       // secondary text (grey)
        public static Color Amber = H("#B8892A");
        public static Color Danger = H("#C0393B");      // error red

        // ---- Border / text ----
        public static Color Border = H("#DCE3EC");
        public static Color Hair = Border;
        public static Color Charcoal = H("#172B55");    // main text (dark navy)
        public static Color PalePink = Charcoal;

        // ---- KPI / metric accents ----
        public static Color Arrival = H("#2455A4");     // Server 1 (royal blue)
        public static Color Service = H("#159B83");     // Server 2 (teal)
        public static Color Utilization = H("#23856D"); // success green
        public static Color QueueLq = H("#D5A83B");
        public static Color WaitWq = H("#E58A32");
        public static Color Probability = H("#8657C8");
        public static Color SensWq = H("#D64D63");
        public static Color SensLq = H("#2878D0");

        // ---- Gantt colours ----
        public static Color GanttService1 = H("#2455A4");
        public static Color GanttService2 = H("#159B83");
        public static Color GanttWaiting = H("#F4B860");
        public static Color GanttIdle = H("#DCE3EC");

        // ---- Graph colours (each graph has its own colour) ----
        public static Color ChArrival = H("#2878D0");
        public static Color ChWaiting = H("#E58A32");
        public static Color ChService = H("#159B83");
        public static Color ChTat = H("#8657C8");
        public static Color ChQueue = H("#D64D63");
        public static Color ChUtil = H("#C49A24");
        public static Color ChThroughput = H("#269B55");

        // ---- Extra ----
        public static Color ToggleHover = H("#DCE6F5");
        public static Color ButtonText = H("#172B55");
        public static Color RunHover = H("#C69A2E");
        public static Color ErrorText = H("#C0393B");
        public static Color ErrorBg = H("#FBECEC");
        public static Color HeaderSub = H("#C9D4EA");
    }

    // ==================================================================
    //  UI TOOLKIT : rounded drawing helpers + custom controls
    // ==================================================================
    static class Gfx
    {
        public static GraphicsPath Round(RectangleF r, float rad)
        {
            float d = Math.Min(rad * 2f, Math.Min(r.Width, r.Height));
            var p = new GraphicsPath();
            if (d <= 0.5f) { p.AddRectangle(r); return p; }
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        public static void Fill(Graphics g, Brush b, RectangleF r, float rad)
        {
            using (var p = Round(r, rad)) g.FillPath(b, p);
        }

        public static void Stroke(Graphics g, Pen pen, RectangleF r, float rad)
        {
            using (var p = Round(r, rad)) g.DrawPath(pen, p);
        }
    }

    class BufferedPanel : Panel
    {
        public BufferedPanel() { DoubleBuffered = true; ResizeRedraw = true; }
    }

    class FastGrid : DataGridView
    {
        public FastGrid() { DoubleBuffered = true; }
    }

    // ---------- Card : white rounded section container with header ----------
    class Card : Panel
    {
        public const int BodyTop = 84;
        public string Title = "", Subtitle = "";
        public Color Accent = Theme.Gold;

        public Card()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.Card;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
            g.Clear(Theme.Ivory);

            var r = new RectangleF(0.5f, 0.5f, Width - 2f, Height - 2f);
            using (var br = new SolidBrush(Theme.Card)) Gfx.Fill(g, br, r, 12);
            using (var pen = new Pen(Theme.Border)) Gfx.Stroke(g, pen, r, 12);

            float tx = 38;
            using (var br = new SolidBrush(Accent)) Gfx.Fill(g, br, new RectangleF(22, 18, 5, 30), 2.5f);

            using (var fT = new Font("Segoe UI", 14f, FontStyle.Bold))
            using (var fS = new Font("Segoe UI", 9f))
            using (var bT = new SolidBrush(Theme.Forest))
            using (var bS = new SolidBrush(Theme.Muted))
            using (var sf = new StringFormat { Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap })
            {
                g.DrawString(Title, fT, bT, new RectangleF(tx, 12, Width - tx - 24, 28), sf);
                g.DrawString(Subtitle, fS, bS, new RectangleF(tx, 42, Width - tx - 24, 20), sf);
            }

            using (var pen = new Pen(Theme.Border))
                g.DrawLine(pen, 22, BodyTop - 12, Width - 22, BodyTop - 12);
        }
    }

    // ---------- Chip : rounded label ----------
    class Chip : Control
    {
        public Color Fore, Fill;
        bool dot;
        readonly Font font;

        public bool Dot { get { return dot; } set { dot = value; Recalc(); Invalidate(); } }

        public Chip(string text, Color fore, Color fill, float size = 10f, bool bold = true)
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.SupportsTransparentBackColor | ControlStyles.ResizeRedraw, true);
            BackColor = Color.Transparent;
            Fore = fore; Fill = fill;
            font = new Font("Segoe UI", size, bold ? FontStyle.Bold : FontStyle.Regular);
            Margin = new Padding(0, 0, 10, 0);
            Text = text;
            Recalc();
        }

        public void Set(string text, Color fore, Color fill)
        {
            Text = text; Fore = fore; Fill = fill;
            Recalc();
            Invalidate();
        }

        void Recalc()
        {
            var s = TextRenderer.MeasureText(Text ?? "", font, new Size(int.MaxValue, int.MaxValue), TextFormatFlags.NoPrefix);
            Size = new Size(s.Width + 28 + (dot ? 16 : 0), s.Height + 14);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var r = new RectangleF(0, 0, Width - 1, Height - 1);
            using (var br = new SolidBrush(Fill)) Gfx.Fill(g, br, r, Height / 2f);
            int off = 0;
            if (dot)
            {
                using (var br = new SolidBrush(Fore)) g.FillEllipse(br, 13, Height / 2f - 4, 8, 8);
                off = 14;
            }
            TextRenderer.DrawText(g, Text, font, new Rectangle(off, 0, Width - off, Height), Fore,
                TextFormatFlags.VerticalCenter | TextFormatFlags.HorizontalCenter | TextFormatFlags.NoPrefix);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) font.Dispose();
            base.Dispose(disposing);
        }
    }

    // ---------- PillButton : tab / button ----------
    //  Primary = gold button | Active = royal blue + white text | normal = light bg + navy text
    class PillButton : Control
    {
        public bool Primary, Active, Flat;
        bool hover;
        readonly Font font;

        public PillButton(string text, float size = 9.5f)
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.SupportsTransparentBackColor | ControlStyles.ResizeRedraw, true);
            BackColor = Color.Transparent;
            Cursor = Cursors.Hand;
            Text = text;
            font = new Font("Segoe UI", size, FontStyle.Bold);
            var s = TextRenderer.MeasureText(text, font, new Size(int.MaxValue, int.MaxValue), TextFormatFlags.NoPrefix);
            Size = new Size(s.Width + 32, 32);
        }

        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Color fill, fore;
            if (Primary) { fill = hover ? Theme.RunHover : Theme.Gold; fore = Theme.ButtonText; }
            else if (Active) { fill = hover ? Theme.RoyalDark : Theme.Royal; fore = Color.White; }
            else { fill = hover ? Theme.ToggleHover : Theme.Tint; fore = Theme.Charcoal; }

            var r = new RectangleF(0, 0, Width - 1, Height - 1);
            using (var br = new SolidBrush(fill)) Gfx.Fill(g, br, r, 7);
            if (!Primary && !Active)
                using (var pen = new Pen(Theme.Border)) Gfx.Stroke(g, pen, r, 7);
            TextRenderer.DrawText(g, Text, font, ClientRectangle, fore,
                TextFormatFlags.VerticalCenter | TextFormatFlags.HorizontalCenter | TextFormatFlags.NoPrefix);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) font.Dispose();
            base.Dispose(disposing);
        }
    }

    // ---------- StatTile : KPI tile ----------
    class StatTile : Control
    {
        public string Caption = "", Value = "", Hint = "";
        public Color Accent = Theme.Royal;
        public float ValueSize = 22f;

        public StatTile()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
            g.Clear(Theme.Card);
            var r = new RectangleF(0.5f, 0.5f, Width - 2, Height - 2);
            using (var br = new SolidBrush(Color.White)) Gfx.Fill(g, br, r, 10);
            using (var pen = new Pen(Theme.Border)) Gfx.Stroke(g, pen, r, 10);
            using (var br = new SolidBrush(Accent))
                Gfx.Fill(g, br, new RectangleF(10, 16, 4, Height - 32), 2);

            using (var fC = new Font("Segoe UI", 9.5f, FontStyle.Bold))
            using (var fV = new Font("Segoe UI", ValueSize, FontStyle.Bold))
            using (var fH = new Font("Segoe UI", 8.5f))
            using (var bC = new SolidBrush(Theme.Charcoal))
            using (var bV = new SolidBrush(Accent))
            using (var bH = new SolidBrush(Theme.Muted))
            using (var sf = new StringFormat { Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap })
            {
                g.DrawString(Caption, fC, bC, new RectangleF(26, 10, Width - 34, 20), sf);
                g.DrawString(Value, fV, bV, new RectangleF(26, 30, Width - 34, ValueSize * 1.9f), sf);
                if (Hint != "")
                    g.DrawString(Hint, fH, bH, new RectangleF(26, Height - 28, Width - 34, 18), sf);
            }
        }
    }

    // ---------- KeyValuePanel ----------
    class KeyValuePanel : Control
    {
        class KV { public string K, V; public Color C; }

        public string Title = "";
        public Color Accent = Theme.Royal;
        readonly List<KV> rows = new List<KV>();
        const int HeadH = 44, RowH = 30;

        public KeyValuePanel()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Height = HeadH + 8;
        }

        public void Add(string key, string value, Color color = default(Color))
        {
            rows.Add(new KV { K = key, V = value, C = color });
            Height = HeadH + rows.Count * RowH + 8;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
            g.Clear(Theme.Card);
            var rect = new RectangleF(0.5f, 0.5f, Width - 2, Height - 2);
            using (var br = new SolidBrush(Color.White)) Gfx.Fill(g, br, rect, 10);
            using (var pen = new Pen(Theme.Border)) Gfx.Stroke(g, pen, rect, 10);

            using (var bAccent = new SolidBrush(Accent))
            using (var fT = new Font("Segoe UI", 11f, FontStyle.Bold))
            using (var fK = new Font("Segoe UI", 10f))
            using (var fV = new Font("Segoe UI", 10.5f, FontStyle.Bold))
            using (var bKey = new SolidBrush(Theme.Muted))
            using (var pSep = new Pen(Theme.Border))
            using (var sfL = new StringFormat { LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap })
            using (var sfR = new StringFormat { Alignment = StringAlignment.Far, LineAlignment = StringAlignment.Center, FormatFlags = StringFormatFlags.NoWrap })
            {
                Gfx.Fill(g, bAccent, new RectangleF(16, (HeadH - 18) / 2f, 4, 18), 2);
                g.DrawString(Title, fT, bAccent, new RectangleF(30, 0, Width - 40, HeadH), sfL);
                g.DrawLine(pSep, 16, HeadH, Width - 16, HeadH);

                for (int i = 0; i < rows.Count; i++)
                {
                    float y = HeadH + 4 + i * RowH;
                    if (i > 0) g.DrawLine(pSep, 16, y, Width - 16, y);
                    g.DrawString(rows[i].K, fK, bKey, new RectangleF(20, y, Width * 0.5f, RowH), sfL);
                    using (var bv = new SolidBrush(rows[i].C.IsEmpty ? Theme.Charcoal : rows[i].C))
                        g.DrawString(rows[i].V, fV, bv, new RectangleF(Width * 0.3f, y, Width * 0.7f - 20, RowH), sfR);
                }
            }
        }
    }

    // ---------- DecisionPanel : PASS / FAIL ----------
    class DecisionPanel : Control
    {
        public Color Accent = Theme.Utilization;
        public bool Pass;
        public string Message = "";

        public DecisionPanel()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
            g.Clear(Theme.Card);
            var rect = new RectangleF(0.5f, 0.5f, Width - 2, Height - 2);
            using (var br = new SolidBrush(Color.White)) Gfx.Fill(g, br, rect, 10);
            using (var pen = new Pen(Theme.Border)) Gfx.Stroke(g, pen, rect, 10);

            using (var bAccent = new SolidBrush(Accent))
            using (var fT = new Font("Segoe UI", 11f, FontStyle.Bold))
            using (var fB = new Font("Segoe UI", 15f, FontStyle.Bold))
            using (var fM = new Font("Segoe UI", 10.5f))
            using (var bWhite = new SolidBrush(Color.White))
            using (var bMsg = new SolidBrush(Theme.Charcoal))
            using (var pSep = new Pen(Theme.Border))
            using (var sfC = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            using (var sfL = new StringFormat { LineAlignment = StringAlignment.Center })
            {
                Gfx.Fill(g, bAccent, new RectangleF(16, 13, 4, 18), 2);
                g.DrawString("Decision", fT, bAccent, new RectangleF(30, 0, Width - 40, 44), sfL);
                g.DrawLine(pSep, 16, 44, Width - 16, 44);

                string badge = Pass ? "PASS – Accept H₀" : "FAIL – Reject H₀";
                var bs = g.MeasureString(badge, fB);
                var br2 = new RectangleF(20, 60, bs.Width + 40, 46);
                Gfx.Fill(g, bAccent, br2, 23);
                g.DrawString(badge, fB, bWhite, br2, sfC);

                g.DrawString(Message, fM, bMsg, new RectangleF(20, 120, Width - 40, Height - 126));
            }
        }
    }

    // ==================================================================
    //  SimpleChart : apna chart control (step line + column bars)
    // ==================================================================
    class SimpleChart : Control
    {
        public bool Columns;                               // false = step line, true = bars
        public string Title = "", XTitle = "", YTitle = "", LegendText = "";
        public Color LineColor = Theme.Royal;
        public List<double> Xs = new List<double>();       // step line ke liye
        public List<double> Ys = new List<double>();
        public List<string> Labels = new List<string>();   // bars ke labels
        public List<Color> PointColors = new List<Color>();// bars ke alag colours (optional)
        public bool ShowValues;
        public double FixedYMax = double.NaN;

        public SimpleChart()
        {
            DoubleBuffered = true;
            ResizeRedraw = true;
            BackColor = Color.White;
        }

        public void Clear()
        {
            Xs.Clear(); Ys.Clear(); Labels.Clear(); PointColors.Clear();
            ShowValues = false; FixedYMax = double.NaN; LegendText = "";
        }

        static double NiceStep(double raw)
        {
            if (raw <= 0) return 1;
            double p = Math.Pow(10, Math.Floor(Math.Log10(raw)));
            double f = raw / p;
            double n = f <= 1 ? 1 : f <= 2 ? 2 : f <= 5 ? 5 : 10;
            return n * p;
        }

        static string Num(double v) { return v.ToString("0.##", CultureInfo.InvariantCulture); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(Color.White);
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            using (var pb = new Pen(Theme.Border))
                Gfx.Stroke(g, pb, new RectangleF(0.5f, 0.5f, Width - 2f, Height - 2f), 10);

            using (var fTitle = new Font("Segoe UI", 11f, FontStyle.Bold))
            using (var fSmall = new Font("Segoe UI", 8.5f))
            using (var bText = new SolidBrush(Theme.Charcoal))
            using (var bMuted = new SolidBrush(Theme.Muted))
            using (var bTitle = new SolidBrush(Theme.Charcoal))
            using (var bLine = new SolidBrush(LineColor))
            using (var gridPen = new Pen(Color.FromArgb(110, Theme.Border)))
            using (var axisPen = new Pen(Theme.Muted, 1.2f))
            {
                // title
                var sz = g.MeasureString(Title, fTitle);
                g.DrawString(Title, fTitle, bTitle, (Width - sz.Width) / 2, 8);

                // legend (title ke neeche)
                if (LegendText != "")
                {
                    var ls0 = g.MeasureString(LegendText, fSmall);
                    float lx = (Width - (22 + ls0.Width)) / 2;
                    Gfx.Fill(g, bLine, new RectangleF(lx, 35, 16, 10), 3);
                    g.DrawString(LegendText, fSmall, bText, lx + 22, 31);
                }

                var plot = new RectangleF(65, 58, Width - 65 - 25, Height - 58 - 60);
                if (plot.Width < 50 || plot.Height < 50 || Ys.Count == 0) return;

                // ---- Y scale ----
                double maxY = Ys.Max();
                if (maxY <= 0) maxY = 1;
                double yMax;
                double step;
                if (!double.IsNaN(FixedYMax)) { yMax = FixedYMax; step = yMax / 5; }
                else { step = NiceStep(maxY * 1.05 / 5); yMax = Math.Ceiling(maxY * 1.05 / step) * step; }

                for (double v = 0; v <= yMax + step / 2; v += step)
                {
                    float y = plot.Bottom - (float)(v / yMax) * plot.Height;
                    g.DrawLine(gridPen, plot.Left, y, plot.Right, y);
                    string t = Num(v);
                    var ts = g.MeasureString(t, fSmall);
                    g.DrawString(t, fSmall, bText, plot.Left - ts.Width - 4, y - ts.Height / 2);
                }
                g.DrawLine(axisPen, plot.Left, plot.Top, plot.Left, plot.Bottom);
                g.DrawLine(axisPen, plot.Left, plot.Bottom, plot.Right, plot.Bottom);

                if (!Columns)
                {
                    // ---- STEP LINE ----
                    double xMin = Xs.Min(), xMax = Xs.Max();
                    if (xMax - xMin < 1e-9) xMax = xMin + 1;
                    double xStep = NiceStep((xMax - xMin) / 8);

                    Func<double, float> px = x => plot.Left + (float)((x - xMin) / (xMax - xMin)) * plot.Width;
                    Func<double, float> py = y => plot.Bottom - (float)(y / yMax) * plot.Height;

                    for (double x = Math.Ceiling(xMin / xStep) * xStep; x <= xMax + 1e-9; x += xStep)
                    {
                        float xx = px(x);
                        g.DrawLine(gridPen, xx, plot.Top, xx, plot.Bottom);
                        string t = Num(x);
                        var ts = g.MeasureString(t, fSmall);
                        g.DrawString(t, fSmall, bText, xx - ts.Width / 2, plot.Bottom + 6);
                    }

                    var pts = new List<PointF>();
                    float prevY = py(0);
                    for (int i = 0; i < Xs.Count; i++)
                    {
                        float xx = px(Xs[i]);
                        pts.Add(new PointF(xx, prevY));       // pehle seedha upar/neeche
                        prevY = py(Ys[i]);
                        pts.Add(new PointF(xx, prevY));
                    }
                    using (var pen = new Pen(LineColor, 2.5f))
                        if (pts.Count > 1) g.DrawLines(pen, pts.ToArray());
                }
                else
                {
                    // ---- COLUMN BARS ----
                    int n = Ys.Count;
                    float slot = plot.Width / n;
                    float barW = Math.Max(2f, slot * 0.7f);
                    int every = Math.Max(1, n / 20);          // labels kam dikhao

                    for (int i = 0; i < n; i++)
                    {
                        float h = (float)(Ys[i] / yMax) * plot.Height;
                        float x = plot.Left + i * slot + (slot - barW) / 2;
                        Color c = i < PointColors.Count ? PointColors[i] : LineColor;
                        using (var br = new SolidBrush(c))
                            g.FillRectangle(br, x, plot.Bottom - h, barW, h);

                        if (ShowValues)
                        {
                            string vt = Ys[i].ToString("0.0", CultureInfo.InvariantCulture);
                            var vs = g.MeasureString(vt, fSmall);
                            g.DrawString(vt, fSmall, bTitle, x + barW / 2 - vs.Width / 2, plot.Bottom - h - vs.Height);
                        }
                        if (i % every == 0 && i < Labels.Count)
                        {
                            var ls = g.MeasureString(Labels[i], fSmall);
                            g.DrawString(Labels[i], fSmall, bText, x + barW / 2 - ls.Width / 2, plot.Bottom + 6);
                        }
                    }
                }

                // axis titles
                var xs = g.MeasureString(XTitle, fSmall);
                g.DrawString(XTitle, fSmall, bMuted, plot.Left + (plot.Width - xs.Width) / 2, Height - xs.Height - 6);

                var st = g.Save();
                g.TranslateTransform(14, plot.Top + plot.Height / 2);
                g.RotateTransform(-90);
                var ysz = g.MeasureString(YTitle, fSmall);
                g.DrawString(YTitle, fSmall, bMuted, -ysz.Width / 2, -ysz.Height / 2);
                g.Restore(st);
            }
        }
    }

    // ==================================================================
    //  GanttChart : Server 1 / Server 2 service timeline
    // ==================================================================
    class GanttChart : Control
    {
        public List<Patient> Items = new List<Patient>();
        public double Lo, Hi;
        public bool Clock;

        readonly List<KeyValuePair<RectangleF, string>> hits = new List<KeyValuePair<RectangleF, string>>();
        readonly ToolTip tip = new ToolTip();
        string lastTip = "";

        public GanttChart()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        }

        public void SetData(List<Patient> items, double lo, double hi, bool clock)
        {
            Items = items; Lo = lo; Hi = hi; Clock = clock;
            Invalidate();
        }

        string TimeText(double t)
        {
            if (!Clock) return t.ToString("0", CultureInfo.InvariantCulture);
            double m = t - Math.Floor(t / 1440.0) * 1440.0;
            int mm = (int)Math.Round(m);
            return ((mm / 60) % 24).ToString("00") + ":" + (mm % 60).ToString("00");
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            string txt = "";
            for (int i = hits.Count - 1; i >= 0; i--)
                if (hits[i].Key.Contains(e.X, e.Y)) { txt = hits[i].Value; break; }
            if (txt != lastTip) { lastTip = txt; tip.SetToolTip(this, txt); }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
            g.Clear(Theme.Card);
            hits.Clear();

            var panel = new RectangleF(0.5f, 0.5f, Width - 2, Height - 2);
            using (var bPanel = new SolidBrush(Color.White)) Gfx.Fill(g, bPanel, panel, 10);
            using (var pPanel = new Pen(Theme.Border)) Gfx.Stroke(g, pPanel, panel, 10);

            using (var fSmall = new Font("Segoe UI", 8.5f))
            using (var fBar = new Font("Segoe UI", 7.5f, FontStyle.Bold))
            using (var fLane = new Font("Segoe UI", 10.5f, FontStyle.Bold))
            using (var bText = new SolidBrush(Theme.Charcoal))
            using (var bMuted = new SolidBrush(Theme.Muted))
            using (var bBarText = new SolidBrush(Color.White))
            using (var bSvc1 = new SolidBrush(Theme.GanttService1))
            using (var bSvc2 = new SolidBrush(Theme.GanttService2))
            using (var bWait = new SolidBrush(Theme.GanttWaiting))
            using (var bIdle = new SolidBrush(Theme.GanttIdle))
            using (var gridPen = new Pen(Color.FromArgb(160, Color.White)))
            using (var sfCenter = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            {
                // legend (top-left)
                float lx = 18;
                Action<Brush, string> leg = (b, t) =>
                {
                    Gfx.Fill(g, b, new RectangleF(lx, 14, 16, 10), 3);
                    g.DrawString(t, fSmall, bText, lx + 20, 10);
                    lx += 20 + g.MeasureString(t, fSmall).Width + 18;
                };
                leg(bSvc1, "Server 1 Service");
                leg(bSvc2, "Server 2 Service");
                leg(bWait, "Waiting Time");
                leg(bIdle, "Idle Time");

                var plot = new RectangleF(124, 40, Width - 124 - 24, Height - 40 - 38);
                if (plot.Width < 100 || plot.Height < 60 || Hi <= Lo || Items == null) return;
                float laneH = plot.Height / 2f;
                Func<double, float> px = t => plot.Left + (float)((t - Lo) / (Hi - Lo)) * plot.Width;

                // lanes (grey = idle time)
                Color[] laneColors = { Theme.GanttService1, Theme.GanttService2 };
                for (int i = 0; i < 2; i++)
                {
                    Gfx.Fill(g, bIdle, new RectangleF(plot.Left, plot.Top + i * laneH + 2, plot.Width, laneH - 4), 6);
                    float cy = plot.Top + i * laneH + laneH / 2f;
                    using (var br = new SolidBrush(laneColors[i])) g.FillEllipse(br, 18, cy - 17, 9, 9);
                    g.DrawString("Server " + (i + 1), fLane, bText, 32, cy - 24);
                    g.DrawString("Counter C" + (i + 1), fSmall, bMuted, 32, cy - 2);
                }

                // time grid
                double[] steps = { 5, 10, 15, 20, 30, 60, 120, 240 };
                double step = steps[steps.Length - 1];
                foreach (double sv in steps) if ((Hi - Lo) / sv <= 14) { step = sv; break; }
                for (double t = Math.Ceiling(Lo / step) * step; t <= Hi + 1e-9; t += step)
                {
                    float x = px(t);
                    g.DrawLine(gridPen, x, plot.Top, x, plot.Bottom);
                    string lbl = TimeText(t);
                    var ls = g.MeasureString(lbl, fSmall);
                    g.DrawString(lbl, fSmall, bText, x - ls.Width / 2, plot.Bottom + 8);
                }

                // bars
                foreach (var p in Items)
                {
                    int lane = p.Counter == "C1" ? 0 : 1;
                    float top = plot.Top + lane * laneH;
                    string info = p.Id + "  ·  Server " + (lane + 1) + "\n"
                        + "Arrival " + TimeText(p.Arrival) + "   Start " + TimeText(p.Start) + "   End " + TimeText(p.End) + "\n"
                        + "Wait " + Analyzer.F(p.Wait) + " min   Service " + Analyzer.F(p.Service) + " min";

                    if (p.Start > p.Arrival)
                    {
                        float wx1 = px(p.Arrival), wx2 = px(p.Start);
                        var wr = new RectangleF(wx1, top + laneH - 26, Math.Max(2f, wx2 - wx1), 10);
                        Gfx.Fill(g, bWait, wr, 3);
                        hits.Add(new KeyValuePair<RectangleF, string>(wr, info));
                    }

                    float sx1 = px(p.Start), sx2 = px(p.End);
                    float bh = Math.Max(14f, laneH - 46f);
                    var sr = new RectangleF(sx1, top + 9, Math.Max(2f, sx2 - sx1), bh);
                    Gfx.Fill(g, lane == 0 ? bSvc1 : bSvc2, sr, 5);
                    using (var pn = new Pen(Color.White, 1.2f)) Gfx.Stroke(g, pn, sr, 5);
                    if (sr.Width >= 30) g.DrawString(p.Id, fBar, bBarText, sr, sfCenter);
                    hits.Add(new KeyValuePair<RectangleF, string>(sr, info));
                }
            }
        }
    }

    class SessionInfo
    {
        public string Label;
        public List<Patient> Items;
        public double Lo, Hi;
    }

    // ==================================================================
    //  UI : HistoricalForm
    //  Dashboard pehli screen hai. Baqi sections navigation toggles se
    //  (ek waqt mein ek hi section dikhta hai). Calculations Logic folder
    //  (ExcelLoader / Analyzer) mein hain - yahan sirf dikhaya jata hai.
    // ==================================================================
    class HistoricalForm : Form
    {
        BufferedPanel header, navBar;
        Panel logoHost;
        PictureBox logoBox;
        Label lblTitle, lblName, lblSub;
        Chip statusChip, excelChip;
        FlowLayoutPanel navFlow;
        PillButton btnReload;
        FlowLayoutPanel flow;

        HistoricalResults R;
        SimpleChart chart;
        GanttChart gantt;
        List<SessionInfo> sessions = new List<SessionInfo>();
        List<PillButton> chartButtons = new List<PillButton>();

        // navigation views : har toggle ke apne cards
        static readonly string[] viewNames = { "Dashboard", "Records", "KPIs", "Gantt", "Charts", "Arrival", "Service", "Servers", "Events" };
        Dictionary<string, List<Control>> views = new Dictionary<string, List<Control>>();
        Dictionary<string, PillButton> navButtons = new Dictionary<string, PillButton>();
        List<Control> cur;

        static string F(double v) { return Analyzer.F(v); }
        static string F4(double v) { return Analyzer.F4(v); }
        static string F0(double v) { return v.ToString("0", CultureInfo.InvariantCulture); }
        static string Clk(double v) { return Analyzer.Clock(v); }

        static string Hm24(double minOfDay)
        {
            int m = (int)Math.Round(minOfDay);
            return ((m / 60) % 24).ToString("00") + ":" + (m % 60).ToString("00");
        }

        static string Hm12(double minOfDay)
        {
            int m = (int)Math.Round(minOfDay);
            int h = m / 60, mm = m % 60;
            string ap = (h >= 12 && h < 24) ? "PM" : "AM";
            int h12 = h % 12; if (h12 == 0) h12 = 12;
            return h12 + ":" + mm.ToString("00") + " " + ap;
        }

        public HistoricalForm()
        {
            Text = "Historical Data Analysis - M/G/2";
            Size = new Size(1300, 880);
            MinimumSize = new Size(1000, 650);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Theme.Ivory;
            ForeColor = Theme.Charcoal;
            Font = new Font("Segoe UI", 10f);

            // ---- scrolling area (Fill pehle add karo) ----
            flow = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                AutoScroll = true,
                BackColor = Theme.Ivory,
                Padding = new Padding(0, 16, 0, 28)
            };
            flow.SizeChanged += (s, e) => ResizeCards();
            Controls.Add(flow);

            // ---- nav bar (tabs) ----
            navBar = new BufferedPanel { Dock = DockStyle.Top, Height = 52, BackColor = Color.White };
            navFlow = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                WrapContents = false,
                AutoScroll = false,
                BackColor = Color.White,
                Padding = new Padding(24, 10, 0, 0)
            };
            navBar.Controls.Add(navFlow);
            navBar.Paint += (s, e) =>
            {
                using (var pen = new Pen(Theme.Border))
                    e.Graphics.DrawLine(pen, 0, navBar.Height - 1, navBar.Width, navBar.Height - 1);
            };
            Controls.Add(navBar);

            // ---- header (navy) ----
            header = new BufferedPanel { Dock = DockStyle.Top, Height = 108, BackColor = Theme.DarkPurple };
            header.Paint += (s, e) =>
            {
                if (header.Width <= 0 || header.Height <= 0) return;
                using (var br = new SolidBrush(Theme.DarkPurple))
                    e.Graphics.FillRectangle(br, header.ClientRectangle);
                using (var br = new SolidBrush(Theme.Gold))
                    e.Graphics.FillRectangle(br, 0, header.Height - 3, header.Width, 3);
            };

            // logo (left side) - Assets\DowLogo.png
            logoHost = new Panel { BackColor = Color.White, Size = new Size(76, 76), Location = new Point(24, 14), Padding = new Padding(5) };
            logoBox = new PictureBox { Dock = DockStyle.Fill, SizeMode = PictureBoxSizeMode.Zoom, BackColor = Color.White };
            logoHost.Controls.Add(logoBox);
            LoadLogo();

            int tx = logoHost.Right + 18;
            lblTitle = new Label
            {
                Text = "DUHS PHARMACY QUEUE",
                BackColor = Color.Transparent,
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 18f, FontStyle.Bold),
                AutoSize = true,
                UseMnemonic = false,
                Location = new Point(tx, 12)
            };
            lblName = new Label
            {
                Text = "Historical Data Analysis",
                BackColor = Color.Transparent,
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 12f),
                AutoSize = true,
                UseMnemonic = false,
                Location = new Point(tx, 46)
            };
            lblSub = new Label
            {
                Text = "M/G/2 Queueing Model  |  2 Servers  |  General Pharmacy",
                BackColor = Color.Transparent,
                ForeColor = Theme.HeaderSub,
                Font = new Font("Segoe UI", 10f),
                AutoSize = true,
                UseMnemonic = false,
                Location = new Point(tx, 74)
            };

            // right side : validation status, excel status, reload button
            statusChip = new Chip("Checking...", Theme.Muted, Color.White, 9.5f) { Dot = true };
            excelChip = new Chip("Excel Not Loaded", Theme.Muted, Color.White, 9.5f) { Dot = true };
            btnReload = new PillButton("⟳  Reload Excel", 10f) { Primary = true };
            btnReload.Size = new Size(150, 38);
            btnReload.Click += (s, e) => RunAnalysis();

            header.Controls.AddRange(new Control[] { logoHost, lblTitle, lblName, lblSub, statusChip, excelChip, btnReload });
            header.Resize += (s, e) => { LayoutHeader(); header.Invalidate(); };
            Controls.Add(header);
            LayoutHeader();

            // ---- top navigation bar (Back) : sab se upar ----
            // LauncherForm Historical kholte waqt khud ko Hide() karta hai aur
            // FormClosed par Show() karta hai, isliye Close() se launcher wapas aata hai.
            var topBar = new BufferedPanel { Dock = DockStyle.Top, Height = 46, BackColor = Theme.DarkPurple };
            topBar.Paint += (s, e) =>
            {
                using (var pen = new Pen(Color.FromArgb(60, 255, 255, 255)))
                    e.Graphics.DrawLine(pen, 0, topBar.Height - 1, topBar.Width, topBar.Height - 1);
            };

            var btnBack = new Button
            {
                Text = "\u2190 Back",
                Left = 24,
                Top = 6,
                Width = 100,
                Height = 34,
                FlatStyle = FlatStyle.Flat,
                BackColor = Theme.Royal,
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 10f, FontStyle.Bold),
                Cursor = Cursors.Hand,
                UseVisualStyleBackColor = false
            };
            btnBack.FlatAppearance.BorderSize = 0;
            btnBack.FlatAppearance.MouseOverBackColor = Theme.RoyalDark;
            btnBack.FlatAppearance.MouseDownBackColor = Theme.DarkPurple;
            btnBack.Click += (s, e) => Close();
            topBar.Controls.Add(btnBack);

            var lblNavTitle = new Label
            {
                Text = "Queueing Research Studio",
                BackColor = Color.Transparent,
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 11f, FontStyle.Bold),
                AutoSize = true,
                UseMnemonic = false,
                Location = new Point(144, 11)
            };
            topBar.Controls.Add(lblNavTitle);
            Controls.Add(topBar);

            Load += (s, e) => RunAnalysis();
        }

        void LayoutHeader()
        {
            int right = header.Width - 28;
            btnReload.Left = right - btnReload.Width;
            btnReload.Top = (header.Height - 3 - btnReload.Height) / 2;
            excelChip.Left = btnReload.Left - 12 - excelChip.Width;
            excelChip.Top = (header.Height - 3 - excelChip.Height) / 2;
            statusChip.Left = excelChip.Left - 10 - statusChip.Width;
            statusChip.Top = excelChip.Top;
        }

        // DOW logo: <exe folder>\Assets\DowLogo.png (nahi mila to simple "DOW" badge)
        void LoadLogo()
        {
            string[] names = { "DowLogo.png", "DowLogo.jpg", "dow_logo.png", "logo.png" };
            foreach (string n in names)
            {
                string p = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Assets", n);
                if (!File.Exists(p)) continue;
                try
                {
                    using (var fs = new FileStream(p, FileMode.Open, FileAccess.Read))
                    using (var img = Image.FromStream(fs))
                        logoBox.Image = new Bitmap(img);
                    return;
                }
                catch { }
            }

            var bmp = new Bitmap(128, 128);
            using (var g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
                g.Clear(Color.White);
                using (var br = new SolidBrush(Theme.DarkPurple))
                using (var f = new Font("Segoe UI", 34f, FontStyle.Bold))
                using (var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                    g.DrawString("DOW", f, br, new RectangleF(0, 0, 128, 104), sf);
                using (var br = new SolidBrush(Theme.Gold))
                    g.FillRectangle(br, 24, 104, 80, 6);
            }
            logoBox.Image = bmp;
        }

        // ------------------------------------------------------------
        //  Excel padho -> analyse karo -> dashboard banao
        // ------------------------------------------------------------
        void RunAnalysis()
        {
            ClearFlow();
            // Excel file: <exe folder>\Data\HistoricalData.xlsx
            string path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Data", "HistoricalData.xlsx");
            SetExcel(File.Exists(path));
            try
            {
                var patients = ExcelLoader.Load(path);          // read + validate
                R = Analyzer.Analyse(patients);                 // calculations

                SetStatus("Data Validated", Theme.Utilization);
                BuildDashboard();
                BuildNav();
                ShowView("Dashboard");
            }
            catch (InvalidDataException ex)
            {
                ShowError(ex.Message);
            }
            catch (Exception ex)
            {
                ShowError("Unexpected error: " + ex.Message);
            }
            ResizeCards();
        }

        void SetStatus(string text, Color color)
        {
            statusChip.Set(text, color, Color.White);
            LayoutHeader();
        }

        void SetExcel(bool loaded)
        {
            excelChip.Set(loaded ? "Excel Loaded" : "Excel Not Loaded", loaded ? Theme.Utilization : Theme.Danger, Color.White);
            LayoutHeader();
        }

        void ShowError(string msg)
        {
            SetStatus("Data Invalid", Theme.Danger);

            Begin("Error");
            var card = NewCard("Processing stopped", "Please fix the Excel file and press Reload Excel", 190, Theme.Danger);
            card.Controls.Add(new Label
            {
                Text = msg,
                ForeColor = Theme.ErrorText,
                BackColor = Theme.Card,
                Font = new Font("Segoe UI", 11f),
                AutoSize = false,
                UseMnemonic = false,
                Location = new Point(24, Card.BodyTop),
                Size = new Size(card.Width - 48, 80),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            });
            ShowView("Error");
        }

        void ClearFlow()
        {
            flow.Controls.Clear();
            foreach (var v in views.Values)
                foreach (var c in v) c.Dispose();
            views.Clear();
            cur = null;

            while (navFlow.Controls.Count > 0)
            {
                var c = navFlow.Controls[0];
                navFlow.Controls.Remove(c);
                c.Dispose();
            }
            navButtons.Clear();

            chartButtons.Clear();
            sessions.Clear();
            chart = null;
            gantt = null;
        }

        // Har card ki width window ke hisaab se
        void ResizeCards()
        {
            foreach (Control c in flow.Controls)
                c.Width = Math.Max(600, flow.ClientSize.Width - c.Margin.Horizontal);
        }

        int CardWidth()
        {
            return Math.Max(600, flow.ClientSize.Width - 48);
        }

        // ---------- navigation (toggles) ----------
        void BuildNav()
        {
            navFlow.Controls.Clear();
            navButtons.Clear();
            foreach (string n in viewNames)
            {
                string name = n;
                var b = new PillButton(name, 9.5f) { Margin = new Padding(0, 0, 8, 0) };
                b.Click += (s, e) => ShowView(name);
                navFlow.Controls.Add(b);
                navButtons[name] = b;
            }
        }

        // Sirf selected section ke cards flow mein dikhao
        void ShowView(string name)
        {
            if (!views.ContainsKey(name)) return;

            flow.SuspendLayout();
            flow.Controls.Clear();                  // Clear dispose nahi karta, cards bache rehte hain
            foreach (var c in views[name]) flow.Controls.Add(c);
            ResizeCards();
            flow.ResumeLayout(true);
            flow.AutoScrollPosition = new Point(0, 0);

            foreach (var kv in navButtons)
            {
                kv.Value.Active = kv.Key == name;
                kv.Value.Invalidate();
            }
        }

        void Begin(string name)
        {
            cur = new List<Control>();
            views[name] = cur;
        }

        // ------------------------------------------------------------
        //  Har toggle ke cards
        // ------------------------------------------------------------
        void BuildDashboard()
        {
            Begin("Dashboard");                     // Distribution Summary -> KPI Summary -> Server Summary
            AddDistributionCard();
            AddKpiCard("Key Performance Indicators (KPIs)",
                "Observed from historical data · times in minutes · traffic intensity ρ = λ / (c · μ) with c = 2 servers");
            AddServerSummaryCard(true);

            Begin("Records");
            AddRecordsCard();

            Begin("KPIs");
            AddKpiCard("KPI Analysis", "Complete KPI results · times in minutes · traffic intensity ρ = λ / (c · μ) with c = 2 servers");
            AddKpiExtraCard();

            Begin("Gantt");
            AddGanttCard();

            Begin("Charts");
            AddChartsCard();

            Begin("Arrival");
            AddArrivalReport();

            Begin("Service");
            AddServiceReport();

            Begin("Servers");
            AddServerSummaryCard(false);
            AddServerChartCard();

            Begin("Events");
            AddEventsCard();
        }

        string ObservationText()
        {
            int days = R.Patients.Select(p => p.Day).Distinct().Count();
            string s = "General Pharmacy of DUHS · " + days + (days == 1 ? " day" : " days") + " · " + R.N + " patients";
            if (ExcelLoader.ClockTimes)
            {
                var wins = new List<string>();
                foreach (var grp in R.Patients.GroupBy(p => p.Session))
                {
                    double off = (grp.First().Day - 1) * 1440.0;
                    double firstA = grp.Min(p => p.Arrival) - off;
                    double lastA = grp.Max(p => p.Arrival) - off;
                    double lo = Math.Floor(firstA / 60.0) * 60.0;
                    double hi = Math.Ceiling(lastA / 60.0) * 60.0;
                    if (hi <= lastA) hi += 60;
                    string w = Hm12(lo) + " - " + Hm12(hi);
                    if (!wins.Contains(w)) wins.Add(w);
                }
                s += " · Hours: " + string.Join("  |  ", wins);
            }
            return s;
        }

        // ---------- Dashboard : Distribution and Parameters Summary ----------
        void AddDistributionCard()
        {
            var card = NewCard("Distribution and Parameters Summary", ObservationText(), 360);

            var a = new KeyValuePanel { Title = "Arrival Distribution", Accent = Theme.Arrival };
            a.Add("Distribution", "Poisson");
            a.Add("Interarrival Model", "Exponential");
            a.Add("Lambda per 6-minute block", F4(R.LambdaBlock));
            a.Add("Lambda per minute", F4(R.Lambda), Theme.Utilization);
            a.Add("Block Width", F(R.BlockWidth) + " minutes");
            a.Add("Number of Blocks", R.BlockCount.ToString());

            var s = new KeyValuePanel { Title = "Service Distribution", Accent = Theme.Service };
            s.Add("Distribution", "Gamma");
            s.Add("Shape Parameter (k)", F4(R.GammaAlpha));
            s.Add("Scale Parameter (θ)", F4(R.GammaBeta));
            s.Add("Mean Service Time", F4(R.MeanService) + " min");
            s.Add("Mu (per minute)", F4(R.Mu), Theme.Utilization);
            s.Add("Variance", F4(R.Variance));

            var row = SideBySide(card, Card.BodyTop, a, s);
            card.Height = Card.BodyTop + row.Height + 24;
        }

        // ---------- Customer table ----------
        void AddRecordsCard()
        {
            var card = NewCard("Customer Records",
                "Interarrival = arrival − previous arrival (same session) · Waiting = TAT − Service · Time in System = end − arrival · Response Time = start − arrival",
                Card.BodyTop + 540);
            var g = MakeGrid(new[] { "Patient ID", "Day", "Counter", "Arrival Time", "Service Start Time", "Service End Time",
                                     "Interarrival Time", "Waiting Time", "Service Time", "Time in System", "Response Time" }, 520, card);
            foreach (var p in R.Patients)
            {
                int i = g.Rows.Add(p.Id, p.Day, p.Counter, Clk(p.Arrival), Clk(p.Start), Clk(p.End),
                                   p.FirstOfSession ? "-" : F(p.InterArrival), F(p.Wait), F(p.Service), F(p.TAT), F(p.Response));
                g.Rows[i].Cells[2].Style.ForeColor = p.Counter == "C1" ? Theme.Arrival : Theme.Service;
                if (p.Wait > 1e-9) g.Rows[i].Cells[7].Style.ForeColor = Theme.WaitWq;
            }
        }

        // ---------- KPIs (Dashboard summary + KPIs toggle) ----------
        void AddKpiCard(string title, string subtitle)
        {
            var card = NewCard(title, subtitle, Card.BodyTop + 234);
            var t = NewTileTable(3, 2, 108);
            t.Location = new Point(14, Card.BodyTop);
            t.Width = card.Width - 28;
            t.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;

            int waited = (int)Math.Round(R.PctWaiting * R.N / 100.0);
            t.Controls.Add(Tile("Server Utilization", F(R.UtilOverall) + " %", R.UtilOverall >= 90 ? Theme.Danger : Theme.Utilization, "busy time ÷ observed time (both servers)"), 0, 0);
            t.Controls.Add(Tile("Traffic Intensity (ρ)", F4(R.Rho), Theme.Probability, "λ ÷ (2 × μ) = " + F4(R.Lambda) + " ÷ (2 × " + F4(R.Mu) + ")"), 1, 0);
            t.Controls.Add(Tile("Average Waiting Time", F(R.AvgWait) + " min", Theme.WaitWq, "mean of (start − arrival)"), 2, 0);
            t.Controls.Add(Tile("Average Service Time", F(R.AvgService) + " min", Theme.Service, "mean of (end − start)"), 0, 1);
            t.Controls.Add(Tile("Average Time in System", F(R.AvgTat) + " min", Theme.SensLq, "mean of (departure − arrival)"), 1, 1);
            t.Controls.Add(Tile("Percentage of Customers Waiting", F(R.PctWaiting) + " %", Theme.QueueLq, waited + " of " + R.N + " customers waited"), 2, 1);
            card.Controls.Add(t);
        }

        // KPIs toggle : baqi KPI results (sab existing values)
        void AddKpiExtraCard()
        {
            var card = NewCard("Additional KPI Results", "Queue, utilization and rate results from the same historical data", 300);

            var q = new KeyValuePanel { Title = "Queue Metrics", Accent = Theme.Probability };
            q.Add("Average Queue Length (Lq)", F(R.Lq) + " customers");
            q.Add("Average Number in System (L)", F(R.L) + " customers");
            q.Add("Maximum Queue Length", R.MaxQueue.ToString() + " customers");
            q.Add("Throughput", F4(R.Throughput) + " / min");

            var u = new KeyValuePanel { Title = "Utilization", Accent = Theme.Utilization };
            u.Add("Server 1 (C1)", F(R.UtilC1) + " %", R.UtilC1 >= 90 ? Theme.Danger : Theme.Utilization);
            u.Add("Server 2 (C2)", F(R.UtilC2) + " %", R.UtilC2 >= 90 ? Theme.Danger : Theme.Utilization);
            u.Add("Overall Utilization", F(R.UtilOverall) + " %", R.UtilOverall >= 90 ? Theme.Danger : Theme.Utilization);
            u.Add("Traffic Intensity (ρ)", F4(R.Rho));

            var r = new KeyValuePanel { Title = "Rates and Observation", Accent = Theme.Arrival };
            r.Add("Arrival Rate (λ)", F4(R.Lambda) + " / min");
            r.Add("Service Rate (μ)", F4(R.Mu) + " / min");
            r.Add("Total Customers", R.N.ToString());
            r.Add("Observed Time", F(R.TotalTime) + " min");

            var row = SideBySide(card, Card.BodyTop, q, u, r);
            card.Height = Card.BodyTop + row.Height + 24;
        }

        // ---------- Gantt ----------
        void AddGanttCard()
        {
            var card = NewCard("Gantt Chart — Service Timeline",
                "Server 1 (C1) and Server 2 (C2) · blue / teal = service · orange = waiting in queue · grey = idle · hover a bar for details",
                Card.BodyTop + 372);

            sessions.Clear();
            foreach (var grp in R.Patients.GroupBy(p => p.Session).OrderBy(x => x.Key))
            {
                var items = grp.ToList();
                double off = (items[0].Day - 1) * 1440.0;
                double minArr = items.Min(p => p.Arrival);
                double maxEnd = items.Max(p => p.End);
                double lo = Math.Floor((minArr - off) / 60.0) * 60.0 + off;
                double hi = Math.Ceiling((maxEnd - off) / 60.0) * 60.0 + off;
                if (hi <= maxEnd) hi = maxEnd + 5;
                string span = ExcelLoader.ClockTimes ? Hm24(lo - off) + " - " + Hm24(hi - off) : F(lo) + " - " + F(hi);
                sessions.Add(new SessionInfo
                {
                    Items = items,
                    Lo = lo,
                    Hi = hi,
                    Label = "Day " + items[0].Day + "  ·  " + span + "  ·  " + items.Count + " patients"
                });
            }

            var cb = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.White,
                ForeColor = Theme.Charcoal,
                Font = new Font("Segoe UI", 10f),
                Width = 330,
                Location = new Point(card.Width - 330 - 24, 18),
                Anchor = AnchorStyles.Top | AnchorStyles.Right
            };
            foreach (var s in sessions) cb.Items.Add(s.Label);

            gantt = new GanttChart
            {
                Location = new Point(16, Card.BodyTop),
                Size = new Size(card.Width - 32, 350),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };
            card.Controls.Add(cb);
            card.Controls.Add(gantt);

            cb.SelectedIndexChanged += (s, e) =>
            {
                int i = cb.SelectedIndex;
                if (i < 0 || i >= sessions.Count || gantt == null) return;
                gantt.SetData(sessions[i].Items, sessions[i].Lo, sessions[i].Hi, ExcelLoader.ClockTimes);
            };
            if (cb.Items.Count > 0) cb.SelectedIndex = 0;
        }

        // ---------- Historical charts ----------
        string[] chartNames = { "Arrival", "Waiting", "Service", "TAT", "Queue", "Utilization", "Throughput" };

        void AddChartsCard()
        {
            var card = NewCard("Historical Charts",
                "Arrival · Waiting · Service · TAT · Queue · Utilization · Throughput",
                Card.BodyTop + 462);

            int x = 16;
            for (int i = 0; i < chartNames.Length; i++)
            {
                int idx = i;
                var b = new PillButton(chartNames[i], 9.5f);
                b.Location = new Point(x, Card.BodyTop);
                b.Click += (s, e) => ShowChart(idx);
                card.Controls.Add(b);
                chartButtons.Add(b);
                x += b.Width + 8;
            }

            chart = new SimpleChart
            {
                Location = new Point(16, Card.BodyTop + 46),
                Size = new Size(card.Width - 32, 390),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };
            card.Controls.Add(chart);

            ShowChart(0);
        }

        void ShowChart(int idx)
        {
            for (int i = 0; i < chartButtons.Count; i++)
            {
                chartButtons[i].Active = i == idx;
                chartButtons[i].Invalidate();
            }
            FillChart(chart, idx);
        }

        // Ek chart control mein data bharo (Charts, Arrival, Service, Servers sab yahi use karte hain)
        void FillChart(SimpleChart c, int idx)
        {
            c.Clear();
            var ps = R.Patients;
            string timeAxis = ExcelLoader.ClockTimes ? "Time (minutes since Day 1, 00:00)" : "Time";

            switch (idx)
            {
                case 0: // Arrival trend (cumulative arrivals)
                    c.Columns = false; c.LineColor = Theme.ChArrival;
                    for (int i = 0; i < ps.Count; i++) { c.Xs.Add(ps[i].Arrival); c.Ys.Add(i + 1); }
                    c.Title = "Arrival Trend (cumulative patient arrivals)"; c.XTitle = timeAxis; c.YTitle = "Patients arrived";
                    c.LegendText = "Arrival Trend";
                    break;
                case 1:
                    PerPatient(c, Theme.ChWaiting, p => p.Wait);
                    c.Title = "Waiting Time per Patient"; c.XTitle = "Patient"; c.YTitle = "Waiting time (min)";
                    c.LegendText = "Waiting Time";
                    break;
                case 2:
                    PerPatient(c, Theme.ChService, p => p.Service);
                    c.Title = "Service Time per Patient"; c.XTitle = "Patient"; c.YTitle = "Service time (min)";
                    c.LegendText = "Service Time";
                    break;
                case 3:
                    PerPatient(c, Theme.ChTat, p => p.TAT);
                    c.Title = "Turnaround Time per Patient"; c.XTitle = "Patient"; c.YTitle = "Time in system (min)";
                    c.LegendText = "Time in System (TAT)";
                    break;
                case 4: // Queue length over time
                    c.Columns = false; c.LineColor = Theme.ChQueue;
                    foreach (var e in R.Events) { c.Xs.Add(e.Time); c.Ys.Add(e.Queue); }
                    c.Title = "Queue Length over Time"; c.XTitle = timeAxis; c.YTitle = "Patients in queue";
                    c.LegendText = "Queue Length";
                    break;
                case 5: // Utilization C1 vs C2
                    c.Columns = true; c.LineColor = Theme.ChUtil;
                    c.Labels.Add("Server 1 (C1)"); c.Ys.Add(R.UtilC1); c.PointColors.Add(Theme.ChUtil);
                    c.Labels.Add("Server 2 (C2)"); c.Ys.Add(R.UtilC2); c.PointColors.Add(Theme.ChUtil);
                    c.ShowValues = true;
                    c.FixedYMax = 100;
                    c.Title = "Server Utilization (%)"; c.XTitle = "Server"; c.YTitle = "Utilization %";
                    c.LegendText = "Server Utilization";
                    break;
                case 6: // Throughput (cumulative departures)
                    c.Columns = false; c.LineColor = Theme.ChThroughput;
                    var ends = ps.Select(p => p.End).OrderBy(v => v).ToList();
                    for (int i = 0; i < ends.Count; i++) { c.Xs.Add(ends[i]); c.Ys.Add(i + 1); }
                    c.Title = "Throughput (cumulative patients served)"; c.XTitle = timeAxis; c.YTitle = "Patients served";
                    c.LegendText = "Throughput";
                    break;
            }
            c.Invalidate();
        }

        // Har patient ka ek bar
        void PerPatient(SimpleChart c, Color color, Func<Patient, double> value)
        {
            c.Columns = true;
            c.LineColor = color;
            foreach (var p in R.Patients) { c.Labels.Add(p.Id); c.Ys.Add(value(p)); }
        }

        // ---------- Arrival toggle : Poisson ----------
        void AddArrivalReport()
        {
            var d = new KeyValuePanel { Title = "Distribution Details", Accent = Theme.Arrival };
            d.Add("Arrival Distribution", "Poisson");
            d.Add("Interarrival Model", "Exponential");
            d.Add("Total Number of Arrivals", R.N.ToString());
            d.Add("Block Width", F(R.BlockWidth) + " minutes");
            d.Add("Number of Blocks", R.BlockCount.ToString());
            d.Add("Lambda (6-minute block)", F4(R.LambdaBlock) + " patients / block");
            d.Add("Lambda (per minute)", F4(R.Lambda) + " patients / minute", Theme.Utilization);

            AddChiReport("Arrival Distribution: Poisson",
                "Observed and Expected Frequency Table: Chi-Square Goodness-of-Fit Test for Poisson Distribution",
                "The 6-minute arrival counts follow a Poisson distribution.",
                new List<Control> { d }, R.ArrivalTest,
                new[] { "Bin", "Observed (O)", "Probability P(bin)", "Expected (n × p)", "Chi-Square ((O−E)²/E)" }, 0);
        }

        // ---------- Service toggle : Gamma ----------
        void AddServiceReport()
        {
            var d = new KeyValuePanel { Title = "Distribution Details", Accent = Theme.Service };
            d.Add("Service Distribution", "Gamma");
            d.Add("Method", "Method of Moments");
            d.Add("Shape formula", "k = mean² ÷ variance");
            d.Add("Scale formula", "θ = variance ÷ mean");

            var p = new KeyValuePanel { Title = "Calculated Parameters", Accent = Theme.Utilization };
            p.Add("Mean Service Time", F4(R.MeanService) + " min");
            p.Add("Mu (per minute)", F4(R.Mu) + " patients / minute", Theme.Utilization);
            p.Add("Variance", F4(R.Variance));
            p.Add("Shape (k)", F4(R.GammaAlpha));
            p.Add("Scale (θ)", F4(R.GammaBeta));

            AddChiReport("Service Distribution: Gamma",
                "Observed and Expected Frequency Table: Chi-Square Goodness-of-Fit Test for Gamma Distribution",
                "The service time data follows a Gamma distribution.",
                new List<Control> { d, p }, R.ServiceTest,
                new[] { "Bins (Merged)", "Observed Frequency", "Probability", "Expected Frequency", "Chi-Square" }, 2);
        }

        // Common layout for a chi-square report card (+ related graph at the bottom)
        void AddChiReport(string title, string tableTitle, string h0,
                          List<Control> infoPanels, ChiResult cr, string[] cols, int chartIdx)
        {
            var card = NewCard(title, "Chi-Square Goodness-of-Fit Test · significance level α = 0.05", 600);
            int y = Card.BodyTop;

            var row1 = SideBySide(card, y, infoPanels.ToArray());
            y += row1.Height + 20;

            if (cr.Rows.Count == 0)
            {
                card.Controls.Add(NoteLabel(cr.Note, y));
                y += 56;
                y = AddReportChart(card, y, chartIdx);
                card.Height = y + 8;
                return;
            }

            // table
            card.Controls.Add(new Label
            {
                Text = tableTitle,
                ForeColor = Theme.Charcoal,
                BackColor = Theme.Card,
                Font = new Font("Segoe UI", 10.5f, FontStyle.Bold),
                AutoSize = true,
                UseMnemonic = false,
                Location = new Point(18, y)
            });
            y += 30;
            int gridH = Math.Min(340, 38 + (cr.Rows.Count + 1) * 30 + 6);
            var g = MakeGrid(cols, gridH, card, y);
            foreach (var r in cr.Rows)
                g.Rows.Add(r.Label, F0(r.Observed), F4(r.Prob), F(r.Expected), F4(r.Part));
            int idx = g.Rows.Add("Total", F0(cr.Rows.Sum(x => x.Observed)), F4(cr.Rows.Sum(x => x.Prob)),
                                 F(cr.Rows.Sum(x => x.Expected)), F4(cr.ChiSquare));
            g.Rows[idx].DefaultCellStyle.BackColor = Theme.Tint;
            g.Rows[idx].DefaultCellStyle.ForeColor = Theme.Charcoal;
            g.Rows[idx].DefaultCellStyle.Font = new Font("Segoe UI", 10f, FontStyle.Bold);
            y += gridH + 16;

            // hypothesis
            card.Controls.Add(new Label
            {
                Text = "(H₀):  " + h0,
                ForeColor = Theme.Charcoal,
                BackColor = Theme.Card,
                Font = new Font("Segoe UI", 10.5f, FontStyle.Italic),
                AutoSize = true,
                UseMnemonic = false,
                Location = new Point(18, y)
            });
            y += 36;

            if (!cr.Valid)
            {
                card.Controls.Add(NoteLabel(cr.Note, y));
                y += 56;
                y = AddReportChart(card, y, chartIdx);
                card.Height = y + 8;
                return;
            }

            // result + decision
            Color accent = cr.Pass ? Theme.Utilization : Theme.Danger;
            var res = new KeyValuePanel { Title = "Chi-Square Test Result", Accent = accent };
            res.Add("Calculated χ²", F4(cr.ChiSquare));
            res.Add("Tabulated (Critical) χ²", F4(cr.Critical));
            res.Add("Degrees of Freedom (df)", cr.Df.ToString());
            res.Add("Significance Level (α)", "0.05");

            var dec = new DecisionPanel
            {
                Accent = accent,
                Pass = cr.Pass,
                Height = res.Height,
                Message = cr.Pass
                    ? "Decision: Calculated χ² is less than tabulated χ². Therefore, H₀ is accepted."
                    : "Decision: Calculated χ² is greater than tabulated χ². Therefore, H₀ is rejected."
            };

            var row2 = SideBySide(card, y, res, dec);
            y += row2.Height + 20;
            y = AddReportChart(card, y, chartIdx);
            card.Height = y + 8;
        }

        // Arrival / Service section ka apna graph
        int AddReportChart(Card card, int y, int chartIdx)
        {
            var c = new SimpleChart
            {
                Location = new Point(16, y),
                Size = new Size(card.Width - 32, 340),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };
            FillChart(c, chartIdx);
            card.Controls.Add(c);
            return y + 340 + 16;
        }

        Label NoteLabel(string text, int y)
        {
            return new Label
            {
                Text = text,
                BackColor = Theme.ErrorBg,
                ForeColor = Theme.ErrorText,
                AutoSize = true,
                UseMnemonic = false,
                Padding = new Padding(12, 7, 12, 7),
                Location = new Point(18, y)
            };
        }

        // ---------- Servers (Dashboard summary + Servers toggle) ----------
        void AddServerSummaryCard(bool dashboard)
        {
            var card = NewCard(dashboard ? "Detailed Performance Summary" : "Server-wise Performance",
                "Server 1 (C1) and Server 2 (C2) shown separately · times in minutes", 400);
            var a = ServerPanel(R.Srv1, Theme.Arrival, dashboard);
            var b = ServerPanel(R.Srv2, Theme.Service, dashboard);
            var row = SideBySide(card, Card.BodyTop, a, b);
            card.Height = Card.BodyTop + row.Height + 24;
        }

        KeyValuePanel ServerPanel(ServerStat s, Color accent, bool dashboard)
        {
            var p = new KeyValuePanel { Title = s.Name + "  –  Counter " + s.Counter, Accent = accent };
            p.Add("Customers Served", s.Served.ToString());
            if (dashboard)
            {
                p.Add("Average Wait Time", F(s.AvgWait) + " min");
                p.Add("Maximum Wait Time", F(s.MaxWait) + " min");
                p.Add("Customers Waited", s.Waited.ToString());
            }
            else
            {
                p.Add("Customers Waited", s.Waited.ToString());
                p.Add("Average Wait Time", F(s.AvgWait) + " min");
                p.Add("Maximum Wait Time", F(s.MaxWait) + " min");
            }
            p.Add("Busy Time", F(s.Busy) + " min");
            p.Add("Utilization", F(s.Util) + " %", s.Util >= 90 ? Theme.Danger : Theme.Utilization);
            return p;
        }

        // Servers toggle : existing server comparison chart (Utilization C1 vs C2)
        void AddServerChartCard()
        {
            var card = NewCard("Server Comparison", "Utilization of Server 1 (C1) vs Server 2 (C2)", Card.BodyTop + 360);
            var c = new SimpleChart
            {
                Location = new Point(16, Card.BodyTop),
                Size = new Size(card.Width - 32, 340),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };
            FillChart(c, 5);
            card.Controls.Add(c);
        }

        // ---------- Event list ----------
        void AddEventsCard()
        {
            var card = NewCard("Historical Event List",
                "Complete event timeline with updated system condition after every event",
                Card.BodyTop + 540);
            var g = MakeGrid(new[] { "Event Time", "Event Type", "Customer ID", "Description", "Queue Length", "Server Status", "Customers in System" }, 520, card);
            g.Columns[3].FillWeight = 220;
            g.Columns[3].MinimumWidth = 190;
            g.Columns[5].FillWeight = 140;
            g.Columns[5].MinimumWidth = 130;
            foreach (var e in R.Events)
                g.Rows.Add(Clk(e.Time), e.Kind, e.P.Id, e.Description, e.Queue, e.ServerStatus, e.InSystem);
        }

        // ============================================================
        //  UI helper functions
        // ============================================================
        Card NewCard(string title, string subtitle, int height, Color? accent = null)
        {
            var card = new Card
            {
                Title = title,
                Subtitle = subtitle,
                Accent = accent ?? Theme.Gold,
                Height = height,
                Width = CardWidth(),
                Margin = new Padding(24, 0, 24, 18)
            };
            cur.Add(card);
            return card;
        }

        // Controls ko ek row mein barabar width ke saath rakhta hai
        TableLayoutPanel SideBySide(Panel card, int y, params Control[] items)
        {
            int h = items.Max(c => c.Height);
            var tl = new TableLayoutPanel
            {
                Location = new Point(16, y),
                Size = new Size(card.Width - 32, h),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
                ColumnCount = items.Length,
                RowCount = 1,
                BackColor = Theme.Card
            };
            tl.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
            for (int i = 0; i < items.Length; i++)
            {
                tl.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / items.Length));
                items[i].Dock = DockStyle.Fill;
                items[i].Margin = new Padding(0, 0, i < items.Length - 1 ? 14 : 0, 0);
                tl.Controls.Add(items[i], i, 0);
            }
            card.Controls.Add(tl);
            return tl;
        }

        DataGridView MakeGrid(string[] columns, int height, Panel parent, int top = Card.BodyTop)
        {
            var g = new FastGrid
            {
                Location = new Point(16, top),
                Size = new Size(parent.Width - 32, height),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AllowUserToResizeRows = false,
                AllowUserToOrderColumns = false,
                RowHeadersVisible = false,
                MultiSelect = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                BackgroundColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle,
                CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal,
                ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None,
                GridColor = Theme.Border,
                EnableHeadersVisualStyles = false,
                ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing,
                ColumnHeadersHeight = 40,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                ScrollBars = ScrollBars.Both,
                RowTemplate = { Height = 30 }
            };
            g.ColumnHeadersDefaultCellStyle.BackColor = Theme.DarkPurple;
            g.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
            g.ColumnHeadersDefaultCellStyle.SelectionBackColor = Theme.DarkPurple;
            g.ColumnHeadersDefaultCellStyle.SelectionForeColor = Color.White;
            g.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
            g.ColumnHeadersDefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
            g.DefaultCellStyle.BackColor = Color.White;
            g.DefaultCellStyle.ForeColor = Theme.Charcoal;
            g.DefaultCellStyle.SelectionBackColor = Theme.ToggleHover;
            g.DefaultCellStyle.SelectionForeColor = Theme.Charcoal;
            g.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
            g.DefaultCellStyle.Padding = new Padding(4, 0, 4, 0);
            g.AlternatingRowsDefaultCellStyle.BackColor = Theme.Ivory;
            g.AlternatingRowsDefaultCellStyle.SelectionBackColor = Theme.ToggleHover;
            g.AlternatingRowsDefaultCellStyle.SelectionForeColor = Theme.Charcoal;

            foreach (string c in columns)
            {
                int i = g.Columns.Add(c, c);
                g.Columns[i].SortMode = DataGridViewColumnSortMode.NotSortable;
                g.Columns[i].MinimumWidth = 90;      // tang window par horizontal scroll aaye
            }
            parent.Controls.Add(g);
            return g;
        }

        TableLayoutPanel NewTileTable(int cols, int rows, int rowHeight)
        {
            var t = new TableLayoutPanel
            {
                ColumnCount = cols,
                RowCount = rows,
                Height = rows * rowHeight,
                Width = CardWidth(),
                BackColor = Theme.Card
            };
            for (int c = 0; c < cols; c++) t.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / cols));
            for (int r = 0; r < rows; r++) t.RowStyles.Add(new RowStyle(SizeType.Percent, 100f / rows));
            return t;
        }

        StatTile Tile(string caption, string value, Color accent, string hint = "")
        {
            return new StatTile
            {
                Caption = caption,
                Value = value,
                Hint = hint,
                Accent = accent,
                Dock = DockStyle.Fill,
                Margin = new Padding(6)
            };
        }
    }
}
