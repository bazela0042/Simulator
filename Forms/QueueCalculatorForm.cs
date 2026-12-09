using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;

// =====================================================================
//  Forms/QueueCalculatorForm.cs
//  UI only. All maths lives in Engines/QueueCalculatorEngine.cs
// =====================================================================
namespace QueueingTheoryCalculator
{
    // ---------------------------------------------------------------
    // Calculator light theme: Blue / White / Navy / Gold.
    // ---------------------------------------------------------------
    internal static class CalcPalette
    {
        public static readonly Color Bg = ColorTranslator.FromHtml("#F4F6FA");
        public static readonly Color Card = ColorTranslator.FromHtml("#FFFFFF");
        public static readonly Color Tint = ColorTranslator.FromHtml("#EAF0F9");
        public static readonly Color TintHover = ColorTranslator.FromHtml("#DCE6F5");
        public static readonly Color Navy = ColorTranslator.FromHtml("#172B55");
        public static readonly Color Royal = ColorTranslator.FromHtml("#2455A4");
        public static readonly Color Hover = ColorTranslator.FromHtml("#1D4890");
        public static readonly Color Gold = ColorTranslator.FromHtml("#D5A83B");

        public static readonly Color Muted = ColorTranslator.FromHtml("#5F6C84");   // muted grey text
        public static readonly Color Border = ColorTranslator.FromHtml("#D5DCE8");  // subtle grey-blue border
        public static readonly Color Hair = ColorTranslator.FromHtml("#E3E8F1");    // separators / grid lines
        public static readonly Color Track = ColorTranslator.FromHtml("#E6ECF5");   // gauge track

        public static readonly Color ErrBack = ColorTranslator.FromHtml("#FDECEC");
        public static readonly Color ErrText = ColorTranslator.FromHtml("#9B1C1C");
        public static readonly Color ErrBorder = ColorTranslator.FromHtml("#F0B4B4");
        public static readonly Color Danger = ColorTranslator.FromHtml("#B42318");

        // metric colours
        public static readonly Color Arrival = ColorTranslator.FromHtml("#2455A4");
        public static readonly Color Service = ColorTranslator.FromHtml("#159B83");
        public static readonly Color Utilization = ColorTranslator.FromHtml("#23856D");
        public static readonly Color Lq = ColorTranslator.FromHtml("#D5A83B");
        public static readonly Color Wq = ColorTranslator.FromHtml("#E58A32");
        public static readonly Color Probability = ColorTranslator.FromHtml("#8657C8");

        public static void Frame(Graphics g, Control c)
        {
            ControlPaint.DrawBorder(g, c.ClientRectangle, Border, ButtonBorderStyle.Solid);

            // faint bottom edge = soft shadow
            using (var p = new Pen(Color.FromArgb(40, Navy)))
                g.DrawLine(p, 1, c.Height - 2, c.Width - 2, c.Height - 2);
        }
    }

    internal static class CalcUi
    {
        public static Label Lbl(string text, int x, int y)
        {
            return new Label
            {
                Text = text,
                ForeColor = CalcPalette.Muted,
                Font = Theme.F(9f),
                AutoSize = true,
                Location = new Point(x, y)
            };
        }

        public static TextBox Box(int x, int y, int w)
        {
            return new TextBox
            {
                Width = w,
                Location = new Point(x, y),
                BackColor = CalcPalette.Card,
                ForeColor = CalcPalette.Navy,
                BorderStyle = BorderStyle.FixedSingle,
                Font = Theme.F(11)
            };
        }

        public static ComboBox Combo(int x, int y, int w, params string[] items)
        {
            var c = new ComboBox
            {
                Width = w,
                Location = new Point(x, y),
                DropDownStyle = ComboBoxStyle.DropDownList,
                BackColor = CalcPalette.Card,
                ForeColor = CalcPalette.Navy,
                FlatStyle = FlatStyle.Flat,
                Font = Theme.F(10.5f)
            };
            c.Items.AddRange(items);
            c.SelectedIndex = 0;
            return c;
        }
    }

    // ---------------------------------------------------------------
    // Panel with themed border
    // ---------------------------------------------------------------
    public class BorderPanel : Panel
    {

        public BorderPanel()
        {
            DoubleBuffered = true;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            CalcPalette.Frame(e.Graphics, this);
        }
    }

    // ---------------------------------------------------------------
    // Custom report panels
    // ---------------------------------------------------------------
    public class KvPanel : Panel
    {
        private List<string[]> items = new List<string[]>();
        private const int RowH = 50;

        public KvPanel()
        {
            DoubleBuffered = true;
            BackColor = CalcPalette.Card;
        }

        public void SetItems(List<string[]> list)
        {
            items = list;
            int rows = (items.Count + 1) / 2;
            Height = Math.Max(1, rows) * RowH + 4;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;

            using (Font lf = Theme.F(8.5f))
            using (Font vf = Theme.F(11, FontStyle.Bold))
            using (Brush lb = new SolidBrush(CalcPalette.Muted))
            using (Pen hp = new Pen(CalcPalette.Hair))
            {
                int colW = (Width - 2) / 2;

                for (int i = 0; i < items.Count; i++)
                {
                    int col = i % 2, row = i / 2;
                    int x = col * colW + 18;
                    int y = row * RowH + 2;

                    Color vc = items[i].Length > 2
                        ? ColorTranslator.FromHtml(items[i][2])
                        : (CalcPalette.Navy);

                    g.DrawString(items[i][0], lf, lb, x, y + 7);
                    using (Brush vb = new SolidBrush(vc))
                        g.DrawString(items[i][1], vf, vb, x, y + 24);
                    g.DrawLine(hp, col * colW + 10, y + RowH - 1,
                        (col + 1) * colW - 10, y + RowH - 1);
                }
            }

            CalcPalette.Frame(g, this);
        }
    }

    public class MetricStrip : Panel
    {
        private List<string[]> tiles = new List<string[]>();
        public Color[] Colors;

        public MetricStrip()
        {
            DoubleBuffered = true;
            BackColor = CalcPalette.Card;
            Height = 108;
        }

        public void SetTiles(List<string[]> t)
        {
            tiles = t;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            if (tiles.Count == 0) return;

            Graphics g = e.Graphics;
            int gap = 14;
            int tw = (Width - gap * (tiles.Count - 1)) / tiles.Count;

            using (Font lf = Theme.F(8.5f))
            using (Font vf = Theme.F(22, FontStyle.Bold))
            using (Font uf = Theme.F(9))
            using (Brush bg = new SolidBrush(CalcPalette.Card))
            using (Brush lb = new SolidBrush(CalcPalette.Muted))
            using (Pen bp = new Pen(CalcPalette.Border))
            {
                for (int i = 0; i < tiles.Count; i++)
                {
                    int x = i * (tw + gap);
                    Color vc = (Colors != null && i < Colors.Length)
                        ? Colors[i] : (CalcPalette.Navy);

                    g.FillRectangle(bg, x, 0, tw, Height);
                    g.DrawRectangle(bp, x, 0, tw - 1, Height - 1);

                    // accent bar along the top edge of each tile
                    using (Brush ab = new SolidBrush(vc))
                        g.FillRectangle(ab, x, 0, tw, 3);

                    g.DrawString(tiles[i][0], lf, lb, x + 16, 14);
                    using (Brush vb = new SolidBrush(vc))
                        g.DrawString(tiles[i][1], vf, vb, x + 14, 34);
                    g.DrawString(tiles[i][2], uf, lb, x + 16, 78);
                }
            }
        }
    }

    public class GaugePanel : Panel
    {
        public double Rho;

        public GaugePanel()
        {
            DoubleBuffered = true;
            BackColor = CalcPalette.Card;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            using (Font lf = Theme.F(8.5f))
            using (Font bf = Theme.F(14, FontStyle.Bold))
            using (Brush muted = new SolidBrush(CalcPalette.Muted))
            using (Brush forest = new SolidBrush(CalcPalette.Utilization))
            using (Brush track = new SolidBrush(CalcPalette.Track))
            using (Pen trackBorder = new Pen(CalcPalette.Border))
            {
                g.DrawString("Utilization  ρ = λ / (c·μ)", lf, muted, 18, 12);

                string txt = (Rho * 100).ToString("F1",
                    CultureInfo.InvariantCulture) + "%";

                SizeF sz = g.MeasureString(txt, bf);
                g.DrawString(txt, bf, forest, Width - sz.Width - 18, 6);

                Rectangle bar = new Rectangle(18, 46, Width - 38, 16);
                g.FillRectangle(track, bar);

                double u = Math.Max(0, Math.Min(Rho, 1));
                Color fill = Rho > 0.9 ? CalcPalette.Danger :
                             Rho > 0.7 ? CalcPalette.Gold : CalcPalette.Utilization;

                using (Brush fb = new SolidBrush(fill))
                    g.FillRectangle(fb, bar.Left, bar.Top,
                        (int)(bar.Width * u), bar.Height);

                g.DrawRectangle(trackBorder, bar.Left, bar.Top,
                    bar.Width - 1, bar.Height - 1);

                using (Pen p70 = new Pen(CalcPalette.Navy, 1)
                    { DashStyle = DashStyle.Dash })
                {
                    int x70 = bar.Left + (int)(bar.Width * 0.7);
                    int x90 = bar.Left + (int)(bar.Width * 0.9);

                    g.DrawLine(p70, x70, bar.Top - 3, x70, bar.Bottom + 3);
                    g.DrawLine(p70, x90, bar.Top - 3, x90, bar.Bottom + 3);

                    g.DrawString("70%", lf, muted, x70 - 12, bar.Bottom + 5);
                    g.DrawString("90%", lf, muted, x90 - 12, bar.Bottom + 5);
                }

                g.DrawString("0%", lf, muted, bar.Left, bar.Bottom + 5);
                g.DrawString("100%", lf, muted, bar.Right - 28, bar.Bottom + 5);
            }

            CalcPalette.Frame(g, this);
        }
    }

    public class BarChartPanel : Panel
    {
        public double[] Vals;

        public BarChartPanel()
        {
            DoubleBuffered = true;
            BackColor = CalcPalette.Card;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;

            if (Vals == null || Vals.Length == 0)
            {
                CalcPalette.Frame(g, this);
                return;
            }

            g.SmoothingMode = SmoothingMode.AntiAlias;

            using (Font sf = Theme.F(8))
            using (Brush muted = new SolidBrush(CalcPalette.Muted))
            using (Brush bar = new SolidBrush(CalcPalette.Probability))
            using (Pen grid = new Pen(CalcPalette.Hair))
            {
                Rectangle plot = new Rectangle(60, 18, Width - 90, Height - 70);
                double max = Vals.Max() * 1.1;
                if (max <= 0) max = 1;

                for (int i = 0; i <= 4; i++)
                {
                    int y = plot.Bottom - (int)(plot.Height * i / 4.0);
                    g.DrawLine(grid, plot.Left, y, plot.Right, y);

                    string t = (max * i / 4).ToString("F1",
                        CultureInfo.InvariantCulture) + "%";

                    g.DrawString(t, sf, muted, 12, y - 7);
                }

                int n = Vals.Length;
                float slot = plot.Width / (float)n;
                float bw = slot * 0.6f;
                int step = Math.Max(1, (int)Math.Ceiling(n / 12.0));

                for (int i = 0; i < n; i++)
                {
                    float h = (float)(Vals[i] / max * plot.Height);
                    float x = plot.Left + i * slot + (slot - bw) / 2;

                    g.FillRectangle(bar, x, plot.Bottom - h, bw, h);

                    if (i % step == 0)
                        g.DrawString("P(" + i + ")", sf, muted, x - 4, plot.Bottom + 5);
                }

                g.DrawString("Exact state probabilities (M/M models only)",
                    sf, muted, 12, Height - 22);
            }

            CalcPalette.Frame(g, this);
        }
    }

    public class LineChartPanel : Panel
    {
        public double[] X, Y1, Y2;
        public string Unit = "";

        public LineChartPanel()
        {
            DoubleBuffered = true;
            BackColor = CalcPalette.Card;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;

            if (X == null || X.Length < 2)
            {
                CalcPalette.Frame(g, this);
                return;
            }

            g.SmoothingMode = SmoothingMode.AntiAlias;

            using (Font sf = Theme.F(8))
            using (Brush muted = new SolidBrush(CalcPalette.Muted))
            using (Brush terra = new SolidBrush(CalcPalette.Wq))
            using (Brush forest = new SolidBrush(CalcPalette.Lq))
            using (Pen grid = new Pen(CalcPalette.Hair))
            using (Pen p1 = new Pen(CalcPalette.Wq, 2.5f))
            using (Pen p2 = new Pen(CalcPalette.Lq, 2.5f))
            {
                int n = X.Length;
                double m1 = Y1.Max(), m2 = Y2.Max();

                if (m1 <= 0) m1 = 1;
                if (m2 <= 0) m2 = 1;

                Rectangle plot = new Rectangle(60, 46, Width - 90, Height - 100);

                for (int i = 0; i <= 4; i++)
                {
                    int y = plot.Bottom - (int)(plot.Height * i / 4.0);
                    g.DrawLine(grid, plot.Left, y, plot.Right, y);
                }

                PointF[] a = new PointF[n];
                PointF[] b = new PointF[n];

                for (int i = 0; i < n; i++)
                {
                    float x = plot.Left + (float)((X[i] - X[0]) /
                        (X[n - 1] - X[0]) * plot.Width);

                    a[i] = new PointF(x,
                        plot.Bottom - (float)(Y1[i] / m1 * plot.Height));

                    b[i] = new PointF(x,
                        plot.Bottom - (float)(Y2[i] / m2 * plot.Height));
                }

                g.DrawLines(p1, a);
                g.DrawLines(p2, b);

                foreach (int i in new[] { 0, n / 2, n - 1 })
                    g.DrawString(X[i].ToString("F0",
                        CultureInfo.InvariantCulture) + "%", sf, muted,
                        a[i].X - 10, plot.Bottom + 5);

                g.FillRectangle(terra, 18, 18, 10, 10);
                g.DrawString("Wq (" + Unit + "), max " + Theme.Num(m1),
                    sf, muted, 32, 15);

                g.FillRectangle(forest, 270, 18, 10, 10);
                g.DrawString("Lq, max " + Theme.Num(m2), sf, muted, 284, 15);

                g.DrawString("Each line is scaled to its own maximum. Service rate fixed, arrival rate varied.",
                    sf, muted, 18, Height - 22);
            }

            CalcPalette.Frame(g, this);
        }
    }

    // ---------------------------------------------------------------
    // Distribution input panel (reads the text boxes; maths is in DistBuilder)
    // ---------------------------------------------------------------
    public class DistPanel : Panel
    {
        private const int W = 470;

        private static readonly string[] Names =
        {
            "Exponential", "Uniform", "Gamma", "Normal"
        };

        private readonly bool arrival;
        private readonly string baseTitle;
        private readonly Label lblTitle, lblDist, lblUnit;
        private readonly ComboBox cmbDist, cmbUnit;
        private readonly Panel fields;

        private readonly Dictionary<string, TextBox> tb =
            new Dictionary<string, TextBox>();

        private readonly Dictionary<string, string> saved =
            new Dictionary<string, string>();

        private int expType = 0, gammaMode = 0,
            normType = 0, normMode = 0;

        private bool isFixed = false;

        public DistPanel(string title, bool isArrival)
        {
            arrival = isArrival;
            baseTitle = title;

            Size = new Size(W, 400);
            BackColor = Color.Transparent;

            lblTitle = MkLbl(title, 0, 0);
            lblTitle.Font = Theme.F(11, FontStyle.Bold);
            lblTitle.ForeColor = CalcPalette.Navy;

            lblDist = MkLbl("Distribution", 0, 30);
            cmbDist = MkCombo(0, 52, W, Names);

            lblUnit = MkLbl(
                arrival ? "Arrival time unit" : "Service time unit", 0, 95);

            cmbUnit = MkCombo(0, 117, W,
                "Seconds", "Minutes", "Hours");

            fields = new Panel
            {
                Location = new Point(0, 165),
                Size = new Size(W, 235),
                BackColor = Color.Transparent
            };

            Controls.AddRange(new Control[]
            {
                lblTitle, lblDist, cmbDist, lblUnit, cmbUnit, fields
            });

            cmbDist.SelectedIndexChanged += (s, e) => BuildFields();
            BuildFields();
        }

        // style helpers
        private Label MkLbl(string text, int x, int y)
        {
            return CalcUi.Lbl(text, x, y);
        }

        private TextBox MkBox(int x, int y, int w)
        {
            return CalcUi.Box(x, y, w);
        }

        private ComboBox MkCombo(int x, int y, int w, params string[] items)
        {
            return CalcUi.Combo(x, y, w, items);
        }

        public string UnitName
        {
            get { return cmbUnit.SelectedItem?.ToString() ?? "Seconds"; }
        }

        private void UpdateHeight()
        {
            Height = fields.Top + fields.Height + 4;
        }

        public void ClearInputs()
        {
            saved.Clear();
            foreach (TextBox t in tb.Values)
                t.Text = "";
        }

        public void SetFixedExponential(bool fix)
        {
            if (fix == isFixed) return;

            isFixed = fix;
            lblDist.Visible = cmbDist.Visible = !fix;

            int off = fix ? -65 : 0;

            lblUnit.Top = 95 + off;
            cmbUnit.Top = 117 + off;
            fields.Top = 165 + off;

            lblTitle.Text = fix ? baseTitle + " (EXPONENTIAL)" : baseTitle;

            if (fix && cmbDist.SelectedIndex != 0)
                cmbDist.SelectedIndex = 0;

            UpdateHeight();
        }

        private void BuildFields()
        {
            fields.Controls.Clear();
            tb.Clear();

            string w = arrival ? "Interarrival" : "Service";

            string rateLbl =
                (arrival ? "Arrival rate (λ)" : "Service rate (μ)") +
                " - per selected time unit";

            int y = 0;

            switch (cmbDist.SelectedIndex)
            {
                case 0:
                    AddCombo(ref y, "Input type",
                        new[] { "Rate", "Mean " + w + " Time" },
                        expType, i => { expType = i; BuildFields(); });

                    AddField(ref y, "v",
                        expType == 0 ? rateLbl : "Mean " + w + " time");
                    break;

                case 1:
                    AddField(ref y, "a", "Minimum " + w + " time (a)");
                    AddField(ref y, "b", "Maximum " + w + " time (b)");
                    break;

                case 2:
                    AddCombo(ref y, "Gamma input mode",
                        new[] { "Shape + Scale", "Rate + Shape" },
                        gammaMode, i => { gammaMode = i; BuildFields(); });

                    if (gammaMode == 0)
                    {
                        AddField(ref y, "sh", "Shape (α)");
                        AddField(ref y, "sc",
                            "Scale (θ) - in selected time unit");
                    }
                    else
                    {
                        AddField(ref y, "r", rateLbl);
                        AddField(ref y, "sh", "Shape (α)");
                    }
                    break;

                default:
                    AddCombo(ref y, "Input type",
                        new[] { "Mean " + w + " Time", "Rate" },
                        normType, i => { normType = i; BuildFields(); });

                    AddField(ref y, "m",
                        normType == 0 ? "Mean " + w + " time" : rateLbl);

                    AddCombo(ref y, "Spread input",
                        new[] { "Standard Deviation", "Variance" },
                        normMode, i => { normMode = i; BuildFields(); });

                    AddField(ref y, "sd",
                        normMode == 0
                            ? "Standard deviation (σ) - in selected time unit"
                            : "Variance (σ²) - in selected time unit²");
                    break;
            }

            fields.Height = Math.Max(y, 1);
            UpdateHeight();
        }

        private void AddCombo(ref int y, string label,
            string[] items, int sel, Action<int> onChange)
        {
            fields.Controls.Add(MkLbl(label, 0, y));

            var c = MkCombo(0, y + 20, W, items);
            c.SelectedIndex = sel;
            c.SelectedIndexChanged += (s, e) => onChange(c.SelectedIndex);

            fields.Controls.Add(c);
            y += 58;
        }

        private void AddField(ref int y, string key, string label)
        {
            fields.Controls.Add(MkLbl(label, 0, y));

            var t = MkBox(0, y + 20, W);

            if (saved.TryGetValue(key, out string old))
                t.Text = old;

            t.TextChanged += (s, e) => saved[key] = t.Text;

            fields.Controls.Add(t);
            tb[key] = t;
            y += 58;
        }

        private bool Get(string key, out double v)
        {
            v = 0;

            return tb.TryGetValue(key, out TextBox t) &&
                   double.TryParse(t.Text.Trim(), NumberStyles.Float,
                       CultureInfo.InvariantCulture, out v) &&
                   !double.IsNaN(v) && !double.IsInfinity(v);
        }

        // text box value, or null when empty / not a valid number
        private double? G(string key)
        {
            double v;
            return Get(key, out v) ? v : (double?)null;
        }

        public bool TryGetDist(out Dist d, out string err)
        {
            double f = Theme.Sec(UnitName);
            string who = arrival ? "Arrival" : "Service";

            switch (cmbDist.SelectedIndex)
            {
                case 0:
                    return DistBuilder.TryExponential(G("v"), expType == 0, f, who, out d, out err);

                case 1:
                    return DistBuilder.TryUniform(G("a"), G("b"), f, who, out d, out err);

                case 2:
                    if (gammaMode == 0)
                        return DistBuilder.TryGammaShapeScale(G("sh"), G("sc"), f, who, out d, out err);
                    return DistBuilder.TryGammaRateShape(G("sh"), G("r"), f, who, out d, out err);

                default:
                    return DistBuilder.TryNormal(G("m"), G("sd"),
                        normType == 0, normMode == 0, f, who, out d, out err);
            }
        }
    }

    // ---------------------------------------------------------------
    // Main form
    // ---------------------------------------------------------------
    public class QueueCalculatorForm : Form
    {
        private const int MaxServers = 500;
        private const int PageW = 1040;

        private Panel header, cardsRow, arrivalCard, serviceCard,
            serverCard, pnHeading, derivPanel;

        private FlowLayoutPanel page, report;

        private Label lblRightHeader, errorLabel, lblBigServer,
            lblServersIn, metaLabel, derivLabel;

        private Button btnSingle, btnMulti, btnMM, btnMG, btnGG,
            runButton, clearButton;

        private Button btnBack;

        private TextBox txtServers;
        private ComboBox cmbDisplayUnit;

        private DistPanel arrivalPanel, servicePanel;
        private KvPanel kvSummary;
        private MetricStrip metrics;
        private GaugePanel gauge;
        private BarChartPanel pnChart;
        private LineChartPanel sensChart;

        private int serverIdx = 0;
        private int modelIdx = 0;

        private CalcResult last;
        private bool suppressDisplay;

        public QueueCalculatorForm()
        {
            InitializeForm();
            BuildUi();
            RefreshSelection();
        }

        private void InitializeForm()
        {
            Text = "Queueing Research Studio";
            StartPosition = FormStartPosition.CenterScreen;
            AutoScaleMode = AutoScaleMode.None;
            MinimumSize = new Size(1120, 700);
            Size = new Size(1200, 820);
            BackColor = CalcPalette.Bg;
            ForeColor = CalcPalette.Navy;
            Font = Theme.F(10);
        }

        private Label Txt(string text, Font font, Color color, Padding margin)
        {
            return new Label
            {
                Text = text,
                Font = font,
                ForeColor = color,
                AutoSize = true,
                Margin = margin
            };
        }

        private Label Caption(string text)
        {
            return Txt(text, Theme.F(9, FontStyle.Bold),
                CalcPalette.Royal, new Padding(0, 6, 0, 10));
        }

        private Panel Row(int h, int bottom)
        {
            return new Panel
            {
                Width = PageW,
                Height = h,
                Margin = new Padding(0, 0, 0, bottom)
            };
        }

        private Panel Hairline(Padding margin)
        {
            return new Panel
            {
                Width = PageW,
                Height = 1,
                BackColor = CalcPalette.Border,
                Margin = margin
            };
        }

        private Button Toggle(string text, int x, int w, int h, EventHandler click)
        {
            var b = new Button
            {
                Text = text,
                Left = x,
                Top = 0,
                Width = w,
                Height = h,
                FlatStyle = FlatStyle.Flat,
                Font = Theme.F(11, FontStyle.Bold),
                Cursor = Cursors.Hand
            };

            b.FlatAppearance.BorderSize = 1;
            b.FlatAppearance.BorderColor = CalcPalette.Border;
            b.Click += click;

            return b;
        }

        private static void StyleToggle(Button b, bool on)
        {
            b.BackColor = on ? CalcPalette.Royal : CalcPalette.Tint;
            b.ForeColor = on ? Color.White : CalcPalette.Navy;

            b.FlatAppearance.BorderColor = on ? CalcPalette.Royal : CalcPalette.Border;

            b.FlatAppearance.MouseOverBackColor =
                on ? CalcPalette.Hover : CalcPalette.TintHover;
        }

        private Panel SectionHeading(string num, string title)
        {
            var p = new Panel
            {
                Width = PageW,
                Height = 34,
                Margin = new Padding(0, 28, 0, 8)
            };

            p.Controls.Add(new Label
            {
                Text = num,
                ForeColor = CalcPalette.Gold,
                Font = Theme.F(10, FontStyle.Bold),
                AutoSize = true,
                Location = new Point(0, 9)
            });

            p.Controls.Add(new Label
            {
                Text = title,
                ForeColor = CalcPalette.Navy,
                Font = Theme.F(14, FontStyle.Bold),
                AutoSize = true,
                Location = new Point(34, 3)
            });

            // thin underline beneath each section heading
            p.Controls.Add(new Panel
            {
                Width = PageW,
                Height = 1,
                BackColor = CalcPalette.Hair,
                Location = new Point(0, 33)
            });

            return p;
        }

        // -----------------------------------------------------------
        // UI
        // -----------------------------------------------------------
        private void BuildUi()
        {
            page = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                AutoScroll = true,
                BackColor = CalcPalette.Bg
            };

            Controls.Add(page);

            header = new Panel
            {
                Dock = DockStyle.Top,
                Height = 58,
                BackColor = CalcPalette.Navy
            };

            // gold accent line along the bottom of the header
            header.Controls.Add(new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 2,
                BackColor = CalcPalette.Gold
            });

            // Back: LauncherForm hides itself while this form is open and shows
            // itself again from FormClosed, so closing this form returns to it.
            btnBack = new Button
            {
                Text = "\u2190 Back",
                Left = 24,
                Top = 11,
                Width = 100,
                Height = 36,
                FlatStyle = FlatStyle.Flat,
                BackColor = CalcPalette.Royal,
                ForeColor = Color.White,
                Font = Theme.F(10, FontStyle.Bold),
                Cursor = Cursors.Hand
            };

            btnBack.FlatAppearance.BorderSize = 0;
            btnBack.FlatAppearance.MouseOverBackColor = CalcPalette.Hover;
            btnBack.FlatAppearance.MouseDownBackColor = CalcPalette.Navy;
            btnBack.Click += (s, e) => Close();

            header.Controls.Add(btnBack);

            header.Controls.Add(new Label
            {
                Text = "Queueing Research Studio",
                ForeColor = Color.White,
                Font = Theme.F(14, FontStyle.Bold),
                AutoSize = true,
                Location = new Point(144, 15)
            });

            lblRightHeader = new Label
            {
                Text = "QUEUEING ANALYSIS",
                ForeColor = CalcPalette.Tint,
                Font = Theme.F(9),
                AutoSize = true,
                Top = 22
            };

            header.Controls.Add(lblRightHeader);

            header.Resize += (s, e) =>
                lblRightHeader.Left = header.Width - lblRightHeader.Width - 28;

            Controls.Add(header);

            lblRightHeader.Left = header.Width - lblRightHeader.Width - 28;

            page.Resize += (s, e) =>
                page.Padding = new Padding(
                    Math.Max(24, (page.ClientSize.Width - PageW) / 2),
                    22, 24, 50);

            page.Padding = new Padding(
                Math.Max(24, (page.ClientSize.Width - PageW) / 2),
                22, 24, 50);

            page.Controls.Add(Txt(
                "WORKSPACE / 01",
                Theme.F(9, FontStyle.Bold),
                CalcPalette.Gold,
                new Padding(0, 0, 0, 6)));

            page.Controls.Add(Txt(
                "Model your system.",
                Theme.F(26, FontStyle.Bold),
                CalcPalette.Navy,
                new Padding(0, 0, 0, 4)));

            page.Controls.Add(Txt(
                "Configure arrival patterns, service processes and server capacity.",
                Theme.F(10.5f),
                CalcPalette.Muted,
                new Padding(0, 0, 0, 0)));

            page.Controls.Add(Hairline(new Padding(0, 16, 0, 14)));

            // Server type
            page.Controls.Add(Caption("SERVER TYPE"));

            Panel typeRow = Row(46, 14);

            btnSingle = Toggle("Single Server", 0, 200, 46,
                (s, e) => { serverIdx = 0; SelectionChanged(); });

            btnMulti = Toggle("Multi Server", 212, 200, 46,
                (s, e) => { serverIdx = 1; SelectionChanged(); });

            typeRow.Controls.AddRange(new Control[] { btnSingle, btnMulti });
            page.Controls.Add(typeRow);

            // Queue model
            page.Controls.Add(Caption("SELECT QUEUE MODEL"));

            Panel modelRow = Row(50, 22);
            int mw = (PageW - 32) / 3;

            btnMM = Toggle("M/M/1", 0, mw, 50,
                (s, e) => { modelIdx = 0; SelectionChanged(); });

            btnMG = Toggle("M/G/1", mw + 16, mw, 50,
                (s, e) => { modelIdx = 1; SelectionChanged(); });

            btnGG = Toggle("G/G/1", 2 * (mw + 16), mw, 50,
                (s, e) => { modelIdx = 2; SelectionChanged(); });

            modelRow.Controls.AddRange(new Control[] { btnMM, btnMG, btnGG });
            page.Controls.Add(modelRow);

            // System configuration
            page.Controls.Add(Caption("SYSTEM CONFIGURATION"));

            arrivalPanel = new DistPanel("ARRIVAL PROCESS", true);
            servicePanel = new DistPanel("SERVICE PROCESS", false);

            arrivalCard = MakeCard(arrivalPanel);
            serviceCard = MakeCard(servicePanel);

            serviceCard.Left = PageW - serviceCard.Width;

            cardsRow = Row(450, 16);
            cardsRow.Controls.AddRange(new Control[] { arrivalCard, serviceCard });

            page.Controls.Add(cardsRow);

            arrivalPanel.SizeChanged += (s, e) => SyncCards();
            servicePanel.SizeChanged += (s, e) => SyncCards();

            // Server capacity
            serverCard = new BorderPanel
            {
                Width = PageW,
                Height = 120,
                BackColor = CalcPalette.Card,
                Margin = new Padding(0, 0, 0, 18)
            };

            serverCard.Controls.Add(Txt(
                "SERVER CAPACITY",
                Theme.F(9, FontStyle.Bold),
                CalcPalette.Navy,
                Padding.Empty));

            serverCard.Controls[0].Location = new Point(22, 14);

            lblBigServer = new Label
            {
                Text = "01 Server",
                ForeColor = CalcPalette.Royal,
                Font = Theme.F(20, FontStyle.Bold),
                AutoSize = true,
                Location = new Point(20, 36)
            };

            lblServersIn = CalcUi.Lbl("Number of servers (c)", 22, 34);
            txtServers = CalcUi.Box(22, 54, 280);

            Label note = CalcUi.Lbl("FCFS · Infinite capacity", 22, 88);
            note.BackColor = CalcPalette.Tint;
            note.ForeColor = CalcPalette.Royal;
            note.Padding = new Padding(8, 3, 8, 3);

            serverCard.Controls.AddRange(new Control[]
            {
                lblBigServer, lblServersIn, txtServers, note
            });

            page.Controls.Add(serverCard);

            // Actions
            runButton = new Button
            {
                Text = "RUN ANALYSIS →",
                Left = 0,
                Top = 0,
                Width = 872,
                Height = 54,
                FlatStyle = FlatStyle.Flat,
                BackColor = CalcPalette.Royal,
                ForeColor = Color.White,
                Font = Theme.F(11, FontStyle.Bold),
                Cursor = Cursors.Hand
            };

            runButton.FlatAppearance.BorderSize = 0;
            runButton.FlatAppearance.MouseOverBackColor = CalcPalette.Hover;

            runButton.Click += CalculateQueue;

            clearButton = new Button
            {
                Text = "Clear",
                Left = 890,
                Top = 0,
                Width = 150,
                Height = 54,
                FlatStyle = FlatStyle.Flat,
                BackColor = CalcPalette.Card,
                ForeColor = CalcPalette.Navy,
                Font = Theme.F(11, FontStyle.Bold),
                Cursor = Cursors.Hand
            };

            clearButton.FlatAppearance.BorderSize = 1;
            clearButton.FlatAppearance.BorderColor = CalcPalette.Border;
            clearButton.FlatAppearance.MouseOverBackColor = CalcPalette.Tint;
            clearButton.Click += ClearInputs;

            Panel actions = Row(54, 14);
            actions.Controls.AddRange(new Control[] { runButton, clearButton });
            page.Controls.Add(actions);

            errorLabel = new Label
            {
                ForeColor = CalcPalette.ErrText,
                BackColor = CalcPalette.ErrBack,
                Font = Theme.F(10),
                AutoSize = false,
                Width = PageW,
                Height = 50,
                Visible = false,
                Padding = new Padding(14, 14, 14, 0),
                Margin = new Padding(0, 0, 0, 14)
            };

            errorLabel.Paint += (s, e) => ControlPaint.DrawBorder(e.Graphics,
                errorLabel.ClientRectangle, CalcPalette.ErrBorder, ButtonBorderStyle.Solid);

            page.Controls.Add(errorLabel);

            BuildReport();
            page.Controls.Add(report);

            SyncCards();
        }

        private Panel MakeCard(DistPanel dp)
        {
            var card = new BorderPanel
            {
                Width = 504,
                Height = 450,
                BackColor = CalcPalette.Card
            };

            dp.Location = new Point(16, 16);
            card.Controls.Add(dp);

            return card;
        }

        private void SyncCards()
        {
            if (cardsRow == null || arrivalCard == null || serviceCard == null)
                return;

            int h = Math.Max(arrivalPanel.Height, servicePanel.Height) + 34;

            arrivalCard.Height = h;
            serviceCard.Height = h;
            cardsRow.Height = h;
        }

        // -----------------------------------------------------------
        // Report
        // -----------------------------------------------------------
        private void BuildReport()
        {
            report = new FlowLayoutPanel
            {
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Width = PageW,
                Margin = new Padding(0, 20, 0, 0),
                BackColor = Color.Transparent,
                Visible = false
            };

            report.Controls.Add(Hairline(new Padding(0, 0, 0, 22)));

            Panel head = new Panel
            {
                Width = PageW,
                Height = 68,
                Margin = Padding.Empty
            };

            head.Controls.Add(new Label
            {
                Text = "Analysis report",
                ForeColor = CalcPalette.Navy,
                Font = Theme.F(22, FontStyle.Bold),
                AutoSize = true,
                Location = new Point(0, 0)
            });

            metaLabel = new Label
            {
                ForeColor = CalcPalette.Muted,
                Font = Theme.F(9.5f),
                AutoSize = true,
                Location = new Point(2, 44)
            };

            head.Controls.Add(metaLabel);
            head.Controls.Add(CalcUi.Lbl("Display time unit", 860, 8));

            cmbDisplayUnit = CalcUi.Combo(860, 28, 180,
                "Seconds", "Minutes", "Hours");

            cmbDisplayUnit.SelectedIndexChanged += (s, e) =>
            {
                if (!suppressDisplay) ShowResults();
            };

            head.Controls.Add(cmbDisplayUnit);
            report.Controls.Add(head);

            report.Controls.Add(SectionHeading("01", "System performance summary"));

            kvSummary = new KvPanel
            {
                BackColor = CalcPalette.Card,
                Width = PageW,
                Margin = Padding.Empty
            };

            report.Controls.Add(kvSummary);

            report.Controls.Add(SectionHeading("02", "Traffic intensity and utilization"));

            gauge = new GaugePanel
            {
                BackColor = CalcPalette.Card,
                Width = PageW,
                Height = 100,
                Margin = Padding.Empty
            };

            report.Controls.Add(gauge);

            report.Controls.Add(SectionHeading("03", "Queue performance measures"));

            metrics = new MetricStrip
            {
                BackColor = CalcPalette.Bg,
                Width = PageW,
                Margin = Padding.Empty
            };

            report.Controls.Add(metrics);

            pnHeading = SectionHeading("04", "Probability distribution");
            report.Controls.Add(pnHeading);

            pnChart = new BarChartPanel
            {
                BackColor = CalcPalette.Card,
                Width = PageW,
                Height = 270,
                Margin = Padding.Empty
            };

            report.Controls.Add(pnChart);

            report.Controls.Add(SectionHeading("05", "Sensitivity analysis"));

            sensChart = new LineChartPanel
            {
                BackColor = CalcPalette.Card,
                Width = PageW,
                Height = 310,
                Margin = Padding.Empty
            };

            report.Controls.Add(sensChart);

            report.Controls.Add(SectionHeading("06", "Formula derivations"));

            derivPanel = new BorderPanel
            {
                Width = PageW,
                Height = 300,
                BackColor = CalcPalette.Card,
                Margin = Padding.Empty
            };

            derivLabel = new Label
            {
                ForeColor = CalcPalette.Navy,
                Font = new Font("Consolas", 10),
                AutoSize = true,
                MaximumSize = new Size(PageW - 50, 0),
                Location = new Point(20, 16)
            };

            derivPanel.Controls.Add(derivLabel);
            report.Controls.Add(derivPanel);
        }

        // -----------------------------------------------------------
        // Selection state
        // -----------------------------------------------------------
        private bool IsMulti
        {
            get { return serverIdx == 1; }
        }

        private string CurrentModel
        {
            get { return QueueCalculatorEngine.ModelName(modelIdx, IsMulti); }
        }

        private static bool IsMM(string model) { return QueueCalculatorEngine.IsMM(model); }
        private static bool IsMG(string model) { return QueueCalculatorEngine.IsMG(model); }
        private static bool IsGG(string model) { return QueueCalculatorEngine.IsGG(model); }

        private void RefreshSelection()
        {
            StyleToggle(btnSingle, serverIdx == 0);
            StyleToggle(btnMulti, serverIdx == 1);

            string suffix = IsMulti ? "/c" : "/1";

            btnMM.Text = "M/M" + suffix;
            btnMG.Text = "M/G" + suffix;
            btnGG.Text = "G/G" + suffix;

            StyleToggle(btnMM, modelIdx == 0);
            StyleToggle(btnMG, modelIdx == 1);
            StyleToggle(btnGG, modelIdx == 2);

            lblBigServer.Visible = !IsMulti;
            lblServersIn.Visible = txtServers.Visible = IsMulti;

            string model = CurrentModel;

            arrivalPanel.SetFixedExponential(!IsGG(model));
            servicePanel.SetFixedExponential(IsMM(model));
        }

        private void SelectionChanged()
        {
            RefreshSelection();
            errorLabel.Visible = false;
            report.Visible = false;
            last = null;
        }

        private void ClearInputs(object sender, EventArgs e)
        {
            arrivalPanel.ClearInputs();
            servicePanel.ClearInputs();
            txtServers.Text = "";
            errorLabel.Visible = false;
            report.Visible = false;
            last = null;
        }

        // -----------------------------------------------------------
        // Run analysis (validation here, maths in QueueCalculatorEngine)
        // -----------------------------------------------------------
        private void CalculateQueue(object sender, EventArgs e)
        {
            errorLabel.Visible = false;
            report.Visible = false;

            bool multi = IsMulti;
            int c = 1;

            if (multi)
            {
                if (!int.TryParse(txtServers.Text.Trim(),
                    NumberStyles.Integer, CultureInfo.InvariantCulture, out c)
                    || c < 1 || c > MaxServers)
                {
                    ShowError("Number of servers (c) must be a whole number between 1 and " +
                        MaxServers + ".");
                    return;
                }
            }

            if (!arrivalPanel.TryGetDist(out Dist A, out string err) ||
                !servicePanel.TryGetDist(out Dist S, out err))
            {
                ShowError(err);
                return;
            }

            string model = CurrentModel;

            double rho = QueueCalculatorEngine.Utilization(A, S, c);

            if (!QueueCalculatorEngine.IsStable(rho))
            {
                ShowError("System is unstable: ρ = " + Theme.Num(rho) +
                    " (must be less than 1). Steady-state results are not valid.");
                return;
            }

            last = QueueCalculatorEngine.Calculate(model, multi, c, A, S);

            suppressDisplay = true;
            cmbDisplayUnit.SelectedItem = servicePanel.UnitName;
            suppressDisplay = false;

            ShowResults();

            page.PerformLayout();

            int actualTop = report.Top - page.AutoScrollPosition.Y;

            page.AutoScrollPosition =
                new Point(0, Math.Max(0, actualTop - 10));
        }

        // -----------------------------------------------------------
        // Report display
        // -----------------------------------------------------------
        private void ShowResults()
        {
            if (last == null) return;

            string u = cmbDisplayUnit.SelectedItem?.ToString() ?? "Seconds";

            double f = Theme.Sec(u);

            string un = u.ToLower();
            string one = un.TrimEnd('s');

            Dist A = last.A;
            Dist S = last.S;

            bool mm = IsMM(last.Model);
            bool gg = IsGG(last.Model);

            metaLabel.Text = last.Model + "  ·  " +
                (last.Multi ? last.C + " servers" : "single server") +
                "  ·  arrival: " + A.Name +
                "  ·  service: " + S.Name;

            var kv = new List<string[]>
            {
                new[] { "Category", last.Multi ? "Multi Server" : "Single Server" },
                new[] { "Model", last.Model },
                new[] { "Arrival distribution", A.Name },
                new[] { "Service distribution", S.Name },
                new[] { "Mean interarrival time", Theme.Num(A.Mean / f) + " " + un },
                new[] { "Mean service time", Theme.Num(S.Mean / f) + " " + un },
                new[] { "Arrival rate (λ)", Theme.Num(A.Rate * f) + " per " + one, "#2455A4" },
                new[] { "Service rate (μ) - per server", Theme.Num(S.Rate * f) + " per " + one, "#159B83" }
            };

            if (gg)
            {
                kv.Add(new[]
                {
                    "Arrival variance & std deviation",
                    Theme.Num(A.Var / (f * f)) + " " + un + "²  |  " +
                    Theme.Num(A.Sd / f) + " " + un
                });
            }

            if (!mm)
            {
                kv.Add(new[]
                {
                    "Service variance & std deviation",
                    Theme.Num(S.Var / (f * f)) + " " + un + "²  |  " +
                    Theme.Num(S.Sd / f) + " " + un
                });
            }

            if (gg)
            {
                kv.Add(new[]
                {
                    "Arrival variation (Ca² / Ca)",
                    Theme.Num(last.Ca2) + "  (" +
                    Theme.Num(Math.Sqrt(last.Ca2)) + ")"
                });

                kv.Add(new[]
                {
                    "Service variation (Cs² / Cs)",
                    Theme.Num(last.Cs2) + "  (" +
                    Theme.Num(Math.Sqrt(last.Cs2)) + ")"
                });
            }

            kv.Add(new[]
            {
                "Probability system empty (P₀)",
                Theme.Num(last.P0),
                "#8657C8"
            });

            if (last.Multi)
            {
                kv.Add(new[]
                {
                    "Number of servers (c)",
                    last.C.ToString(CultureInfo.InvariantCulture)
                });

                kv.Add(new[]
                {
                    "Probability of waiting (Erlang C)",
                    Theme.Num(last.Pw),
                    "#8657C8"
                });
            }

            kvSummary.SetItems(kv);

            gauge.Rho = last.Rho;
            gauge.Invalidate();

            metrics.Colors = new[]
            {
                CalcPalette.Lq,   // Lq
                CalcPalette.Lq,   // L
                CalcPalette.Wq,   // Wq
                CalcPalette.Wq    // W
            };

            metrics.SetTiles(new List<string[]>
            {
                new[] { "Lq  ·  Average in queue", Theme.Num(last.Lq), "customers" },
                new[] { "L  ·  Average in system", Theme.Num(last.L), "customers" },
                new[] { "Wq  ·  Average wait", Theme.Num(last.Wq / f), un },
                new[] { "W  ·  Time in system", Theme.Num(last.W / f), un }
            });

            pnHeading.Visible = pnChart.Visible = last.Pn != null;

            if (last.Pn != null)
            {
                pnChart.Vals = last.Pn;
                pnChart.Invalidate();
            }

            // sensitivity data comes from the engine
            double[] xs, wqs, lqs;
            QueueCalculatorEngine.Sensitivity(last, f, out xs, out wqs, out lqs);

            sensChart.X = xs;
            sensChart.Y1 = wqs;
            sensChart.Y2 = lqs;
            sensChart.Unit = un;
            sensChart.Invalidate();

            derivLabel.Text = QueueCalculatorEngine.Derivation(last, f, un, v => Theme.Num(v));

            derivPanel.Height =
                derivLabel.GetPreferredSize(new Size(PageW - 50, 0)).Height + 36;

            report.Visible = true;
        }

        private void ShowError(string message)
        {
            errorLabel.Text = message;
            errorLabel.Visible = true;
            report.Visible = false;
        }
    }
}