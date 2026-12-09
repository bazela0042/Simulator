#nullable disable
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;
using QueueSim;   // Engines/SimulationEngine.cs

// =====================================================================
//  SIMULATOR WINDOW
//  Self-contained: does NOT depend on the old purple "Theme" class.
// =====================================================================
namespace QueueingTheoryCalculator
{
    // ------------------------------------------------------------------
    //  Palette + reusable styling helpers
    // ------------------------------------------------------------------
    internal static class SimUI
    {
        // Surfaces
        public static readonly Color Bg = ColorTranslator.FromHtml("#F4F6FA");
        public static readonly Color Card = ColorTranslator.FromHtml("#FFFFFF");
        public static readonly Color Tint = ColorTranslator.FromHtml("#EAF0F9");
        public static readonly Color Border = ColorTranslator.FromHtml("#DCE3ED");

        // Primary
        public static readonly Color Navy = ColorTranslator.FromHtml("#172B55");
        public static readonly Color Royal = ColorTranslator.FromHtml("#2455A4");
        public static readonly Color Hover = ColorTranslator.FromHtml("#1D4890");
        public static readonly Color Gold = ColorTranslator.FromHtml("#D5A83B");

        // Metric colours
        public static readonly Color Arrival = ColorTranslator.FromHtml("#2455A4");
        public static readonly Color Service = ColorTranslator.FromHtml("#159B83");
        public static readonly Color Utilization = ColorTranslator.FromHtml("#23856D");
        public static readonly Color Queue = ColorTranslator.FromHtml("#D5A83B");
        public static readonly Color Waiting = ColorTranslator.FromHtml("#E58A32");
        public static readonly Color Probability = ColorTranslator.FromHtml("#8657C8");

        // Secondary text (soft navy-grey)
        public static readonly Color Muted = Color.FromArgb(96, 108, 130);

        private static readonly Dictionary<string, Font> _fonts = new Dictionary<string, Font>();

        public static Font F(float size, FontStyle style = FontStyle.Regular)
        {
            string key = size.ToString(CultureInfo.InvariantCulture) + "|" + (int)style;
            Font f;
            if (!_fonts.TryGetValue(key, out f))
            {
                f = new Font("Segoe UI", size, style);
                _fonts[key] = f;
            }
            return f;
        }

        public static GraphicsPath RoundRect(Rectangle r, int rad)
        {
            int d = rad * 2;
            var p = new GraphicsPath();
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        // Rounded corners for flat controls (buttons)
        public static void Round(Control c, int r)
        {
            Action apply = () =>
            {
                if (c.Width > 2 && c.Height > 2)
                    using (var p = RoundRect(new Rectangle(0, 0, c.Width, c.Height), r))
                        c.Region = new Region(p);
            };
            c.SizeChanged += (s, e) => apply();
            apply();
        }

        // ---- labels ----
        public static Label Lbl(string text, int x, int y)
        {
            return new Label
            {
                Text = text,
                AutoSize = true,
                Location = new Point(x, y),
                ForeColor = Muted,
                Font = F(10, FontStyle.Bold),
                BackColor = Color.Transparent
            };
        }

        public static Label Heading(string text, int x, int y)
        {
            return new Label
            {
                Text = text,
                AutoSize = true,
                Location = new Point(x, y),
                ForeColor = Navy,
                Font = F(10, FontStyle.Bold),
                BackColor = Color.Transparent
            };
        }

        // ---- inputs ----
        public static TextBox Box(int x, int y, int w)
        {
            return new TextBox
            {
                Location = new Point(x, y),
                Width = w,
                BorderStyle = BorderStyle.FixedSingle,
                BackColor = Tint,
                ForeColor = Navy,
                Font = F(11, FontStyle.Bold)
            };
        }

        public static ComboBox Combo(int x, int y, int w, params string[] items)
        {
            var c = new ComboBox
            {
                Location = new Point(x, y),
                Width = w,
                DropDownStyle = ComboBoxStyle.DropDownList,
                FlatStyle = FlatStyle.Flat,
                BackColor = Tint,
                ForeColor = Navy,
                Font = F(11, FontStyle.Bold)
            };
            c.Items.AddRange(items);
            if (items.Length > 0) c.SelectedIndex = 0;
            return c;
        }

        // ---- buttons ----
        public static Button PrimaryButton(string text)
        {
            var b = new Button
            {
                Text = text,
                Size = new Size(346, 50),
                FlatStyle = FlatStyle.Flat,
                BackColor = Royal,
                ForeColor = Color.White,
                Font = F(11, FontStyle.Bold),
                Cursor = Cursors.Hand,
                UseVisualStyleBackColor = false
            };
            b.FlatAppearance.BorderSize = 0;
            b.FlatAppearance.MouseOverBackColor = Hover;
            b.FlatAppearance.MouseDownBackColor = Navy;
            Round(b, 7);
            return b;
        }

        public static Button SecondaryButton(string text)
        {
            var b = new Button
            {
                Text = text,
                Size = new Size(346, 40),
                FlatStyle = FlatStyle.Flat,
                BackColor = Card,
                ForeColor = Navy,
                Font = F(10, FontStyle.Bold),
                Cursor = Cursors.Hand,
                UseVisualStyleBackColor = false
            };
            b.FlatAppearance.BorderSize = 1;
            b.FlatAppearance.BorderColor = Border;
            b.FlatAppearance.MouseOverBackColor = Tint;
            b.FlatAppearance.MouseDownBackColor = Tint;
            Round(b, 7);
            return b;
        }

        // ---- data grid ----
        public static void StyleGrid(DataGridView g)
        {
            g.ReadOnly = true;
            g.AllowUserToAddRows = false;
            g.AllowUserToDeleteRows = false;
            g.AllowUserToResizeRows = false;
            g.RowHeadersVisible = false;
            g.BackgroundColor = Card;
            g.BorderStyle = BorderStyle.None;
            g.GridColor = Border;
            g.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
            g.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
            g.EnableHeadersVisualStyles = false;
            g.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            g.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            g.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            g.ColumnHeadersHeight = 38;
            g.RowTemplate.Height = 28;

            var h = g.ColumnHeadersDefaultCellStyle;
            h.BackColor = Navy;
            h.ForeColor = Color.White;
            h.Font = F(9.5f, FontStyle.Bold);
            h.Alignment = DataGridViewContentAlignment.MiddleCenter;
            h.SelectionBackColor = Navy;
            h.SelectionForeColor = Color.White;

            var d = g.DefaultCellStyle;
            d.BackColor = Card;
            d.ForeColor = Navy;
            d.Font = F(9.5f);
            d.Alignment = DataGridViewContentAlignment.MiddleCenter;
            d.SelectionBackColor = Royal;
            d.SelectionForeColor = Color.White;

            var a = g.AlternatingRowsDefaultCellStyle;
            a.BackColor = Bg;
            a.ForeColor = Navy;
            a.SelectionBackColor = Royal;
            a.SelectionForeColor = Color.White;
        }
    }

    // ------------------------------------------------------------------
    //  Card panel: white surface, subtle border, rounded corners
    // ------------------------------------------------------------------
    internal class SimCard : Panel
    {
        public int Radius = 8;

        public SimCard()
        {
            DoubleBuffered = true;
            ResizeRedraw = true;
            BackColor = SimUI.Card;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            if (Width < 4 || Height < 4) return;

            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var path = SimUI.RoundRect(new Rectangle(0, 0, Width - 1, Height - 1), Radius))
            {
                // paint the area outside the rounded shape with the parent colour
                using (var outer = new Region(new Rectangle(0, 0, Width, Height)))
                {
                    outer.Exclude(path);
                    Color pc = Parent != null ? Parent.BackColor : SimUI.Bg;
                    using (var b = new SolidBrush(pc)) g.FillRegion(b, outer);
                }
                using (var pen = new Pen(SimUI.Border)) g.DrawPath(pen, path);
            }
        }
    }

    // ------------------------------------------------------------------
    //  KPI card: title + big value + coloured accent stripe
    // ------------------------------------------------------------------
    internal class SimKpiCard : SimCard
    {
        private readonly Label lblTitle, lblValue, lblUnit;
        private readonly Color accent;

        public SimKpiCard(string title, Color accent)
        {
            this.accent = accent;
            Size = new Size(200, 90);

            lblTitle = new Label
            {
                Text = title,
                AutoSize = false,
                AutoEllipsis = true,
                Location = new Point(26, 10),
                Size = new Size(164, 20),
                Font = SimUI.F(9),
                ForeColor = SimUI.Muted,
                BackColor = Color.Transparent,
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };
            lblValue = new Label
            {
                Text = "—",
                AutoSize = false,
                Location = new Point(26, 32),
                Size = new Size(164, 36),
                Font = SimUI.F(20, FontStyle.Bold),
                ForeColor = SimUI.Navy,
                BackColor = Color.Transparent,
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };
            lblUnit = new Label
            {
                Text = "",
                AutoSize = false,
                Location = new Point(26, 68),
                Size = new Size(164, 16),
                Font = SimUI.F(8.5f),
                ForeColor = SimUI.Muted,
                BackColor = Color.Transparent
            };
            Controls.Add(lblTitle);
            Controls.Add(lblValue);
            Controls.Add(lblUnit);
        }

        public void SetValue(string text, float size = 20f)
        {
            lblValue.Font = SimUI.F(size, FontStyle.Bold);
            lblValue.Text = text;
        }

        public void SetUnit(string unit)
        {
            lblUnit.Text = unit;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var p = SimUI.RoundRect(new Rectangle(12, 16, 4, Math.Max(8, Height - 32)), 2))
            using (var b = new SolidBrush(accent))
                g.FillPath(b, p);
        }
    }

    // ------------------------------------------------------------------
    //  Small geometric brand mark (queue dots + server block)
    // ------------------------------------------------------------------
    internal class SimBrandMark : Control
    {
        public SimBrandMark()
        {
            SetStyle(ControlStyles.SupportsTransparentBackColor | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
            BackColor = Color.Transparent;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var path = SimUI.RoundRect(new Rectangle(0, 0, Width - 1, Height - 1), 9))
            using (var navy = new SolidBrush(SimUI.Navy))
                g.FillPath(navy, path);

            int cy = Height / 2;
            using (var white = new SolidBrush(Color.White))
            using (var gold = new SolidBrush(SimUI.Gold))
            {
                g.FillEllipse(white, 8, cy - 3, 6, 6);
                g.FillEllipse(white, 17, cy - 3, 6, 6);
                using (var p = SimUI.RoundRect(new Rectangle(26, cy - 8, 8, 16), 2))
                    g.FillPath(gold, p);
            }
        }
    }

    // ------------------------------------------------------------------
    //  Distribution editor: type + up to two parameters
    // ------------------------------------------------------------------
    internal class DistEditor : Panel
    {
        private readonly ComboBox cmb;
        private readonly Label l1, l2, lMode;
        private readonly TextBox t1, t2;
        private readonly RadioButton rbRate, rbMeanIn;      // Poisson arrival / Exponential service toggle: "Enter rate value" | "Enter mean value"
        private bool loadingMode;
        private readonly bool isArrival;
        private bool loadingTypes;      // true while the type list is being rebuilt (no events / no default reset)
        private string unitPlural = "minutes", unitSingular = "minute";   // global time unit (labels only)

        // raised whenever the type or any value changes
        public event EventHandler Changed;

        public DistEditor(string title, bool allowPoisson)
        {
            isArrival = allowPoisson;
            Size = new Size(318, 194);
            BackColor = Color.Transparent;

            string[] types = allowPoisson
                ? new[] { "Poisson", "Gamma", "Normal", "Uniform" }
                : new[] { "Exponential", "Gamma", "Normal", "Uniform" };

            Controls.Add(SimUI.Lbl("Distribution type", 0, 0));
            cmb = SimUI.Combo(0, 18, 318, types);
            l1 = SimUI.Lbl("", 0, 56);
            t1 = SimUI.Box(0, 74, 318);
            l2 = SimUI.Lbl("", 0, 108);
            t2 = SimUI.Box(0, 126, 318);

            // rate / mean toggle: sits in the unused second-parameter slot (Poisson and Exponential have one parameter)
            lMode = SimUI.Lbl("Input type", 0, 108);
            rbRate = new RadioButton
            {
                Text = "Enter rate value", AutoSize = true, Location = new Point(0, 128),
                Font = SimUI.F(10), ForeColor = SimUI.Navy, BackColor = Color.Transparent,
                Cursor = Cursors.Hand, Checked = isArrival       // default: arrival = rate
            };
            rbMeanIn = new RadioButton
            {
                Text = "Enter mean value", AutoSize = true, Location = new Point(160, 128),
                Font = SimUI.F(10), ForeColor = SimUI.Navy, BackColor = Color.Transparent,
                Cursor = Cursors.Hand, Checked = !isArrival      // default: service = mean
            };

            Controls.AddRange(new Control[] { cmb, l1, t1, l2, t2, lMode, rbRate, rbMeanIn });
            EventHandler modeChanged = (s, e) =>
            {
                if (!((RadioButton)s).Checked) return;      // react only to the button that became selected
                if (loadingMode) return;
                // keep the number meaningful: rate <-> mean are reciprocals
                double v;
                if (P(t1, out v) && v > 0)
                {
                    loadingMode = true;
                    t1.Text = Math.Round(1.0 / v, 6).ToString("0.######", CultureInfo.InvariantCulture);
                    loadingMode = false;
                }
                ApplyLabels();
                RaiseChanged();
            };
            rbRate.CheckedChanged += modeChanged;
            rbMeanIn.CheckedChanged += modeChanged;
            cmb.SelectedIndexChanged += (s, e) => { if (loadingTypes) return; ApplyType(); RaiseChanged(); };
            t1.TextChanged += (s, e) => RaiseChanged();
            t2.TextChanged += (s, e) => RaiseChanged();
            ApplyType();
        }

        private void RaiseChanged()
        {
            if (Changed != null) Changed(this, EventArgs.Empty);
        }

        private string TypeName
        {
            get { return cmb.SelectedItem.ToString(); }
        }

        // true when the user chose "Enter mean value" (only meaningful for Poisson / Exponential)
        private bool MeanMode
        {
            get { return rbMeanIn.Checked; }
        }

        private bool IsMarkov      // rate/mean toggle: Poisson and Exponential
        {
            get { return TypeName == "Poisson" || TypeName == "Exponential"; }
        }

        // Restricts the dropdown to the distributions allowed by the chosen queue model.
        // If the current type is still allowed it stays selected (values are kept); otherwise the first allowed type is selected.
        public void SetAllowedTypes(params string[] types)
        {
            bool same = cmb.Items.Count == types.Length;
            for (int i = 0; same && i < types.Length; i++)
                if (cmb.Items[i].ToString() != types[i]) same = false;
            if (same) return;

            string cur = cmb.SelectedItem == null ? null : cmb.SelectedItem.ToString();
            int keep = Array.IndexOf(types, cur);

            loadingTypes = true;
            cmb.Items.Clear();
            cmb.Items.AddRange(types);
            cmb.SelectedIndex = keep >= 0 ? keep : 0;
            loadingTypes = false;

            if (keep < 0) ApplyType();      // new type => its own labels and default values
            RaiseChanged();
        }

        // true when "Poisson" is selected (drives the stopping condition: Poisson => AutoCp, others => end time T)
        public bool IsPoisson
        {
            get { return TypeName == "Poisson"; }
        }

        private void ApplyType()
        {
            ApplyLabels();
            ApplyDefaults();
        }

        // Global time unit: only the labels change, the numbers/engine stay the same
        public void SetUnit(string plural, string singular)
        {
            unitPlural = plural;
            unitSingular = singular;
            ApplyLabels();
        }

        private void ApplyLabels()
        {
            bool two = true;
            switch (TypeName)
            {
                case "Poisson":
                    l1.Text = MeanMode ? "Mean inter-arrival time (" + unitPlural + ")"
                                       : "Arrival Rate (λ) per " + unitSingular;
                    two = false; break;
                case "Exponential":      // service only
                    l1.Text = MeanMode ? "Mean service time (" + unitPlural + ")"
                                       : "Service Rate (μ) per " + unitSingular;
                    two = false; break;
                case "Gamma": l1.Text = "Shape (k)"; l2.Text = "Scale (θ) in " + unitPlural; break;
                case "Normal": l1.Text = "Mean Time (μ) in " + unitPlural; l2.Text = "Standard Deviation (σ) in " + unitPlural; break;
                case "Uniform": l1.Text = "Minimum Time (a) in " + unitPlural; l2.Text = "Maximum Time (b) in " + unitPlural; break;
            }
            l2.Visible = t2.Visible = two;
            lMode.Visible = rbRate.Visible = rbMeanIn.Visible = IsMarkov;      // toggle only for Poisson / Exponential
        }

        // Default parameter values for the selected distribution type
        // (arrival: mean inter-arrival 5 -> lambda 0.2 ; service: mean 4 -> mu 0.25)
        private void ApplyDefaults()
        {
            string a = "", b = "";
            if (isArrival)
            {
                switch (TypeName)
                {
                    case "Poisson": a = "5"; break;
                    case "Gamma": a = "2"; b = "2.5"; break;
                    case "Normal": a = "5"; b = "1"; break;
                    case "Uniform": a = "2"; b = "8"; break;
                }
            }
            else
            {
                switch (TypeName)
                {
                    case "Exponential": a = MeanMode ? "4" : "0.25"; break;
                    case "Gamma": a = "2"; b = "2"; break;
                    case "Normal": a = "4"; b = "1"; break;
                    case "Uniform": a = "2"; b = "6"; break;
                }
            }
            t1.Text = a;
            t2.Text = b;
        }

        public void ClearInputs()
        {
            ApplyDefaults();
        }

        private static bool P(TextBox t, out double v)
        {
            return double.TryParse(t.Text.Trim(), NumberStyles.Float,
                CultureInfo.InvariantCulture, out v) && !double.IsNaN(v) && !double.IsInfinity(v);
        }

        public bool TryGet(out DistributionSpec d, out string err)
        {
            d = null;
            err = null;
            double a, b = 0;

            if (!P(t1, out a) || (t2.Visible && !P(t2, out b)))
            {
                err = "Enter valid numbers for all parameters.";
                return false;
            }

            switch (TypeName)
            {
                case "Poisson":
                    d = new DistributionSpec { Type = DistType.Poisson, InputIsMean = MeanMode, Mean = MeanMode ? a : 0, Rate = MeanMode ? 0 : a };
                    break;
                case "Exponential":
                    d = new DistributionSpec { Type = DistType.Exponential, InputIsMean = MeanMode, Mean = MeanMode ? a : 0, Rate = MeanMode ? 0 : a, IsService = true };
                    break;
                case "Gamma": d = new DistributionSpec { Type = DistType.Gamma, Shape = a, Scale = b }; break;
                case "Normal": d = new DistributionSpec { Type = DistType.Normal, Mean = a, StdDev = b }; break;
                default: d = new DistributionSpec { Type = DistType.Uniform, Min = a, Max = b }; break;
            }
            return true;
        }
    }

    // [PRIORITY] list entry for the custom server-order picker
    internal class ServerItem
    {
        public int Number;
        public ServerItem(int n) { Number = n; }
        public override string ToString() { return "Server " + Number; }
    }

    // ------------------------------------------------------------------
    //  Main simulator window
    // ------------------------------------------------------------------
    public class SimulatorForm : Form
    {
        // configuration inputs
        private ComboBox cmbModel, cmbUnit;
        private TextBox txtServers, txtStopVal;
        private Label lblStopVal, lblError;
        private Label lblStopMode;
        private DistEditor arrival, service;
        private Button runBtn, clearBtn;

        // [PRIORITY] scheduling inputs
        private RadioButton rbFcfs, rbPriority;
        private SimCard cardSched, cardPrio, cardSrv;
        private ComboBox cmbLevels, cmbAssign, cmbSrvMode;
        private TextBox txtLevels;
        private Label lblCustLevels, lblAssign, lblProbTotal, lblSrvOrder;
        private Panel probPanel;
        private readonly List<TextBox> probBoxes = new List<TextBox>();
        private ListBox lstServers;
        private Button btnSrvUp, btnSrvDown;

        // layout containers
        private Panel side, footer, cardStop;
        private List<Control> sideCards = new List<Control>();

        // dashboard
        private DataGridView grid;
        private Label gridTitle;
        private Label sModel, sServers, sCust, sSched;
        private SimulationResult lastResult;
        private SimulationConfig lastConfig;
        private PriorityMeasuresPanel measuresPanel;
        private SimCard gridCardRef;

        // inline visuals under the results table
        private SimRunGantt ganttView;
        private SimRunChart chWait, chIa, chTat, chQueue;
        private Panel rightPanel, scrollPanel;
        private readonly List<Control> inlineVisuals = new List<Control>();

        public SimulatorForm()
        {
            Text = "Queueing Research Studio - Simulator";
            StartPosition = FormStartPosition.CenterScreen;
            AutoScaleMode = AutoScaleMode.None;
            MinimumSize = new Size(1120, 720);
            Size = new Size(1360, 860);
            BackColor = SimUI.Bg;
            ForeColor = SimUI.Navy;
            Font = SimUI.F(10);

            Panel right = BuildDashboard();
            Panel left = BuildSidebar();

            Controls.Add(right);   // Fill first
            Controls.Add(left);    // Left docked afterwards

            // ---- centered simulator header with Back button at the upper-left ----
            var mainHeader = new Panel
            {
                Dock = DockStyle.Top,
                Height = 108,
                BackColor = SimUI.Navy
            };
            mainHeader.Paint += (s, e) =>
            {
                if (mainHeader.Width <= 0 || mainHeader.Height <= 0) return;

                using (var brush = new SolidBrush(SimUI.Navy))
                    e.Graphics.FillRectangle(brush, mainHeader.ClientRectangle);

                // Draw the heading relative to the panel's CURRENT width.
                // This keeps it centered even when the form is resized.
                var titleRect = new Rectangle(0, 7, mainHeader.ClientSize.Width, 30);
                var subtitleRect = new Rectangle(0, 40, mainHeader.ClientSize.Width, 23);
                var detailRect = new Rectangle(0, 67, mainHeader.ClientSize.Width, 23);

                TextRenderer.DrawText(
                    e.Graphics, "QUEUEING RESEARCH STUDIO", SimUI.F(18, FontStyle.Bold),
                    titleRect, Color.White,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);

                TextRenderer.DrawText(
                    e.Graphics, "Simulation Module", SimUI.F(12),
                    subtitleRect, Color.White,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);

                TextRenderer.DrawText(
                    e.Graphics, "Queueing Models  |  Discrete Event Simulation", SimUI.F(10),
                    detailRect, Color.FromArgb(201, 212, 234),
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);

                using (var brush = new SolidBrush(SimUI.Gold))
                    e.Graphics.FillRectangle(brush, 0, mainHeader.Height - 3, mainHeader.Width, 3);
            };

            var btnBack = new Button
            {
                Text = "\u2190 Back",
                Left = 24,
                Top = 6,
                Width = 100,
                Height = 32,
                FlatStyle = FlatStyle.Flat,
                BackColor = SimUI.Royal,
                ForeColor = Color.White,
                Font = SimUI.F(10, FontStyle.Bold),
                Cursor = Cursors.Hand,
                UseVisualStyleBackColor = false
            };
            btnBack.FlatAppearance.BorderSize = 0;
            btnBack.FlatAppearance.MouseOverBackColor = SimUI.Hover;
            btnBack.FlatAppearance.MouseDownBackColor = SimUI.Navy;
            btnBack.Click += (s, e) => Close();
            mainHeader.Controls.Add(btnBack);

            // Heading text is painted by mainHeader.Paint so it always centers
            // against the full available header width at every window size.
            btnBack.BringToFront();
            Controls.Add(mainHeader);

            // After the first layout pass, anchor both scrollable areas at the top.
            // This prevents WinForms from retaining an incorrect initial AutoScroll offset.
            Shown += (s, e) =>
            {
                if (scrollPanel != null)
                {
                    scrollPanel.AutoScrollPosition = Point.Empty;
                    scrollPanel.PerformLayout();
                }
                if (side != null)
                {
                    side.AutoScrollPosition = Point.Empty;
                    side.PerformLayout();
                }
            };

            ResetResults();
        }

        // =============================================================
        //  SIDEBAR
        // =============================================================
        private Panel BuildSidebar()
        {
            var sideHost = new Panel { Dock = DockStyle.Left, Width = 400, BackColor = SimUI.Tint };
            var border = new Panel { Dock = DockStyle.Right, Width = 1, BackColor = SimUI.Border };

            side = new Panel { Dock = DockStyle.Fill, BackColor = SimUI.Tint, AutoScroll = true };
            side.AutoScrollMargin = new Size(0, 16);

            // ---------- sidebar section title ----------
            side.Controls.Add(new Label
            {
                Text = "SIMULATION CONFIGURATION",
                AutoSize = false,
                Location = new Point(18, 16),
                Size = new Size(346, 28),
                Font = SimUI.F(11, FontStyle.Bold),
                ForeColor = SimUI.Navy,
                BackColor = Color.Transparent,
                TextAlign = ContentAlignment.MiddleLeft
            });

            // ---------- footer (buttons always visible) ----------
            footer = new Panel { Dock = DockStyle.Bottom, Height = 130, BackColor = SimUI.Tint };
            footer.Paint += (s, e) =>
            {
                using (var p = new Pen(SimUI.Border))
                    e.Graphics.DrawLine(p, 0, 0, footer.Width, 0);
            };

            lblError = new Label
            {
                Size = new Size(346, 56),
                AutoSize = false,
                ForeColor = Color.FromArgb(0xB4, 0x5F, 0x10),
                BackColor = Color.FromArgb(0xFD, 0xF1, 0xE3),
                Font = SimUI.F(9),
                Padding = new Padding(10, 6, 10, 6),
                Visible = false
            };
            runBtn = SimUI.PrimaryButton("RUN SIMULATION  →");
            runBtn.Click += RunSimulation;
            clearBtn = SimUI.SecondaryButton("Clear");
            clearBtn.Click += (s, e) =>
            {
                cmbUnit.SelectedIndex = 1;                     // back to Minutes
                arrival.ClearInputs();
                service.ClearInputs();
                txtStopVal.Text = "100";
                txtLevels.Text = "6";
                cmbSrvMode.SelectedIndex = 0;                  // back to Default Server Priority
                lstServers.Items.Clear();
                RebuildServerList();                           // Server 1..c in default order
                for (int i = 0; i < probBoxes.Count; i++) probBoxes[i].Text = DefaultProb(i, probBoxes.Count);     // [PRIORITY]
                UpdateProbTotal();
                grid.Rows.Clear();
                lastResult = null;
                lastConfig = null;
                HideInlineVisuals();
                HideError();
                ResetResults();
            };
            footer.Controls.Add(lblError);
            footer.Controls.Add(runBtn);
            footer.Controls.Add(clearBtn);

            // ---------- Section 0: Scheduling mode [PRIORITY] ----------
            cardSched = new SimCard { Size = new Size(346, 106) };
            cardSched.Controls.Add(SimUI.Heading("SCHEDULING MODE", 14, 12));
            rbFcfs = new RadioButton
            {
                Text = "Without Priority (FCFS)",
                AutoSize = true,
                Location = new Point(14, 42),
                Font = SimUI.F(10),
                ForeColor = SimUI.Navy,
                BackColor = Color.Transparent,
                Cursor = Cursors.Hand,
                Checked = true
            };
            rbPriority = new RadioButton
            {
                Text = "With Priority (Preemptive)",
                AutoSize = true,
                Location = new Point(14, 70),
                Font = SimUI.F(10),
                ForeColor = SimUI.Navy,
                BackColor = Color.Transparent,
                Cursor = Cursors.Hand
            };
            cardSched.Controls.Add(rbFcfs);
            cardSched.Controls.Add(rbPriority);

            // ---------- Section A: Queue configuration ----------
            var cardQ = new SimCard { Size = new Size(346, 202) };
            cardQ.Controls.Add(SimUI.Heading("QUEUE CONFIGURATION", 14, 12));
            cardQ.Controls.Add(SimUI.Lbl("Queue model", 14, 40));
            cmbModel = SimUI.Combo(14, 58, 318, "M/M/1", "M/G/1", "G/G/1", "M/M/c", "M/G/c", "G/G/c");
            cardQ.Controls.Add(cmbModel);
            cardQ.Controls.Add(SimUI.Lbl("Number of servers (c)", 14, 96));
            txtServers = SimUI.Box(14, 114, 318);
            txtServers.Text = "1";
            txtServers.Enabled = false;
            cardQ.Controls.Add(txtServers);
            cardQ.Controls.Add(SimUI.Lbl("Time unit (applies to all inputs and results)", 14, 148));
            cmbUnit = SimUI.Combo(14, 166, 318, "Seconds", "Minutes", "Hours");
            cmbUnit.SelectedIndex = 1;      // default: Minutes
            cardQ.Controls.Add(cmbUnit);

            // ---------- Section A2: Priority configuration [PRIORITY] ----------
            cardPrio = new SimCard { Size = new Size(346, 200), Visible = false };
            cardPrio.Controls.Add(SimUI.Heading("PRIORITY CONFIGURATION", 14, 12));
            cardPrio.Controls.Add(SimUI.Lbl("Number of priority levels  (1 = highest)", 14, 40));
            cmbLevels = SimUI.Combo(14, 58, 318, "2 Levels", "3 Levels", "4 Levels", "5 Levels", "Custom");
            lblCustLevels = SimUI.Lbl("Custom number of levels (2 - " + Module2.MaxPriorityLevels + ")", 14, 96);
            txtLevels = SimUI.Box(14, 114, 318);
            txtLevels.Text = "6";      // default for "Custom number of levels"
            lblAssign = SimUI.Lbl("Priority assignment", 14, 96);
            cmbAssign = SimUI.Combo(14, 114, 318, "Random (equal probability)", "Custom probability");
            probPanel = new Panel { Width = 318, Height = 0, BackColor = Color.Transparent, Visible = false };
            cardPrio.Controls.AddRange(new Control[] { cmbLevels, lblCustLevels, txtLevels, lblAssign, cmbAssign, probPanel });

            // ---------- Section A3: Server superiority [PRIORITY] ----------
            cardSrv = new SimCard { Size = new Size(346, 106), Visible = false };
            cardSrv.Controls.Add(SimUI.Heading("SERVER SUPERIORITY", 14, 12));
            cardSrv.Controls.Add(SimUI.Lbl("How would you like to configure Server Superiority?", 14, 40));
            cmbSrvMode = SimUI.Combo(14, 58, 318, "Default Server Priority", "Custom Server Priority");
            lblSrvOrder = SimUI.Lbl("Order of preference (top = highest)", 14, 96);
            lstServers = new ListBox
            {
                Location = new Point(14, 116),
                Size = new Size(226, 140),
                Font = SimUI.F(10),
                ForeColor = SimUI.Navy,
                BackColor = SimUI.Card,
                BorderStyle = BorderStyle.FixedSingle,
                IntegralHeight = false
            };
            btnSrvUp = SimUI.SecondaryButton("▲ Up");
            btnSrvUp.Size = new Size(80, 32);
            btnSrvUp.Font = SimUI.F(9, FontStyle.Bold);
            btnSrvUp.Location = new Point(252, 116);
            btnSrvDown = SimUI.SecondaryButton("▼ Down");
            btnSrvDown.Size = new Size(80, 32);
            btnSrvDown.Font = SimUI.F(9, FontStyle.Bold);
            btnSrvDown.Location = new Point(252, 154);
            cardSrv.Controls.AddRange(new Control[] { cmbSrvMode, lblSrvOrder, lstServers, btnSrvUp, btnSrvDown });

            // ---------- Section B: Arrival process ----------
            var cardA = new SimCard { Size = new Size(346, 248) };
            cardA.Controls.Add(SimUI.Heading("ARRIVAL PROCESS", 14, 12));
            arrival = new DistEditor("ARRIVAL PROCESS", true) { Location = new Point(14, 40) };
            cardA.Controls.Add(arrival);

            // ---------- Section C: Service process ----------
            var cardS = new SimCard { Size = new Size(346, 248) };
            cardS.Controls.Add(SimUI.Heading("SERVICE PROCESS", 14, 12));
            service = new DistEditor("SERVICE PROCESS", false) { Location = new Point(14, 40) };
            cardS.Controls.Add(service);

            // ---------- Section D: Stopping condition ----------
            // No combo box: Poisson arrival => AutoCp only, any other arrival => Simulation End Time (T) only.
            var cardStopCtl = new SimCard { Size = new Size(346, 156) };
            cardStop = cardStopCtl;
            cardStop.Controls.Add(SimUI.Heading("SIMULATION STOPPING CONDITION", 14, 12));
            cardStop.Controls.Add(SimUI.Lbl("Stopping condition", 14, 40));
            lblStopMode = SimUI.Lbl("", 14, 62);
            lblStopMode.Font = SimUI.F(10f, FontStyle.Bold);
            cardStop.Controls.Add(lblStopMode);
            lblStopVal = SimUI.Lbl("", 14, 96);
            txtStopVal = SimUI.Box(14, 114, 318);
            cardStop.Controls.Add(lblStopVal);
            cardStop.Controls.Add(txtStopVal);

            // ---------- event wiring (all controls exist now) ----------
            cmbModel.SelectedIndexChanged += (s, e) =>
            {
                bool multi = cmbModel.SelectedIndex >= 3;
                txtServers.Enabled = multi;
                if (!multi) txtServers.Text = "1";
                else if (txtServers.Text.Trim() == "1") txtServers.Text = "2";   // default for multi-server models
                UpdateSchedulingUI();
                ApplyModelDistRules();
                ApplyStopUI();
            };
            txtServers.TextChanged += (s, e) => RebuildServerList();

            rbFcfs.CheckedChanged += (s, e) => UpdateSchedulingUI();
            rbPriority.CheckedChanged += (s, e) => UpdateSchedulingUI();
            cmbLevels.SelectedIndexChanged += (s, e) => { RebuildProbRows(); LayoutPriorityCard(); };
            txtLevels.TextChanged += (s, e) => { RebuildProbRows(); LayoutPriorityCard(); };
            cmbAssign.SelectedIndexChanged += (s, e) => LayoutPriorityCard();
            cmbSrvMode.SelectedIndexChanged += (s, e) => LayoutServerCard();
            btnSrvUp.Click += (s, e) => SortServers(true);      // Up   = descending: highest server number is the most preferred
            btnSrvDown.Click += (s, e) => SortServers(false);   // Down = ascending : Server 1 is the most preferred

            arrival.Changed += (s, e) => ApplyStopUI();      // arrival type decides the stopping condition
            cmbUnit.SelectedIndexChanged += (s, e) => ApplyUnit();

            sideCards.AddRange(new Control[] { cardSched, cardQ, cardPrio, cardSrv, cardA, cardS, cardStop });
            foreach (var c in sideCards) side.Controls.Add(c);

            // assemble: Fill first, then edge-docked panels
            sideHost.Controls.Add(side);
            sideHost.Controls.Add(border);
            sideHost.Controls.Add(footer);

            RebuildProbRows();
            RebuildServerList();
            LayoutPriorityCard();
            LayoutServerCard();
            ApplyModelDistRules();
            ApplyStopUI();
            ApplyUnit();
            Reflow();
            LayoutFooter();
            return sideHost;
        }

        // Model compatibility rules (model index: 0 M/M/1, 1 M/G/1, 2 G/G/1, 3 M/M/c, 4 M/G/c, 5 G/G/c)
        //   M arrival  : Poisson                                     G arrival : Gamma, Normal, Uniform
        //   M service  : Exponential                                 G service : Gamma, Normal, Uniform
        //   Exponential arrival is removed. Service is never Poisson.
        private void ApplyModelDistRules()
        {
            if (cmbModel == null || arrival == null || service == null) return;
            int m = cmbModel.SelectedIndex;
            bool mArrival = (m == 0 || m == 1 || m == 3 || m == 4);
            bool mService = (m == 0 || m == 3);

            arrival.SetAllowedTypes(mArrival
                ? new[] { "Poisson" }
                : new[] { "Gamma", "Normal", "Uniform" });
            service.SetAllowedTypes(mService
                ? new[] { "Exponential" }
                : new[] { "Gamma", "Normal", "Uniform" });
        }

        // ---- global time unit (labels only; the simulation maths is unit-free) ----
        private string UnitPlural
        {
            get { int i = cmbUnit == null ? 1 : cmbUnit.SelectedIndex; return i == 0 ? "seconds" : i == 2 ? "hours" : "minutes"; }
        }
        private string UnitSingular
        {
            get { int i = cmbUnit == null ? 1 : cmbUnit.SelectedIndex; return i == 0 ? "second" : i == 2 ? "hour" : "minute"; }
        }
        private string UnitShort
        {
            get { int i = cmbUnit == null ? 1 : cmbUnit.SelectedIndex; return i == 0 ? "sec" : i == 2 ? "hr" : "min"; }
        }

        private void ApplyUnit()
        {
            if (arrival != null) arrival.SetUnit(UnitPlural, UnitSingular);
            if (service != null) service.SetUnit(UnitPlural, UnitSingular);
            UpdateStopLabel();
        }

        private void UpdateStopLabel()
        {
            ApplyStopUI();
        }

        // M/M/1, M/G/1, M/M/c, M/G/c : AutoCp only (no input box). G/G/1, G/G/c: Simulation End Time (T) only.
        private void ApplyStopUI()
        {
            if (arrival == null || lblStopMode == null || lblStopVal == null || txtStopVal == null) return;
            bool poisson = cmbModel != null && SimulationConfig.IsCpModel((QueueModel)cmbModel.SelectedIndex);   // M/M/1, M/G/1, M/M/c, M/G/c => CP only
            lblStopMode.Text = poisson ? "AutoCp (CP reaches 0.9999 / 1.0)" : "Simulation End Time (T) only";
            lblStopVal.Text = poisson
                ? "Customers = rows in the Poisson table"
                : "Simulation end time (T) in " + UnitPlural;
            txtStopVal.Visible = !poisson;
            if (!poisson && string.IsNullOrWhiteSpace(txtStopVal.Text)) txtStopVal.Text = "100";
        }

        // Stacks the visible sidebar cards (accounts for current scroll position)
        private void Reflow()
        {
            int y = 54 + side.AutoScrollPosition.Y;
            int x = 18 + side.AutoScrollPosition.X;
            foreach (var c in sideCards)
            {
                if (!c.Visible) continue;       // [PRIORITY] hidden cards take no space
                c.Location = new Point(x, y);
                y += c.Height + 12;
            }
        }

        // =============================================================
        //  [PRIORITY] scheduling UI helpers
        // =============================================================
        private bool PriorityMode
        {
            get { return rbPriority != null && rbPriority.Checked; }
        }

        // Shows/hides the priority and server-superiority cards
        private void UpdateSchedulingUI()
        {
            if (cardPrio == null || cardSrv == null || cmbModel == null || side == null) return;
            bool pri = PriorityMode;
            bool multi = cmbModel.SelectedIndex >= 3;
            cardPrio.Visible = pri;
            cardSrv.Visible = pri && multi;      // single-server models always use Server 1
            LayoutPriorityCard();
            LayoutServerCard();
        }

        private bool TryGetLevels(out int levels)
        {
            int idx = cmbLevels.SelectedIndex;
            if (idx >= 0 && idx < 4) { levels = idx + 2; return true; }
            return int.TryParse(txtLevels.Text.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out levels)
                   && levels >= 2 && levels <= Module2.MaxPriorityLevels;
        }

        // Default priority probabilities: equal split in whole percents that total exactly 100 (e.g. 3 levels -> 34 / 33 / 33)
        private static string DefaultProb(int i, int L)
        {
            int baseP = 100 / L, extra = 100 - baseP * L;
            return (baseP + (i < extra ? 1 : 0)).ToString(CultureInfo.InvariantCulture);
        }

        // One "Priority k | [ ] %" row per level, plus a Total row. Keeps already-typed values.
        private void RebuildProbRows()
        {
            if (probPanel == null || cmbLevels == null) return;

            var old = probBoxes.Select(b => b.Text).ToList();
            var oldCtl = probPanel.Controls.Cast<Control>().ToList();
            probPanel.Controls.Clear();
            foreach (var c in oldCtl) c.Dispose();
            probBoxes.Clear();
            lblProbTotal = null;

            int L;
            if (!TryGetLevels(out L))
            {
                probPanel.Height = 0;
                return;
            }

            for (int i = 0; i < L; i++)
            {
                probPanel.Controls.Add(new Label
                {
                    Text = "Priority " + (i + 1) + (i == 0 ? "  (highest)" : ""),
                    AutoSize = true,
                    Location = new Point(0, i * 30 + 5),
                    Font = SimUI.F(9.5f),
                    ForeColor = SimUI.Navy,
                    BackColor = Color.Transparent
                });
                var tb = SimUI.Box(176, i * 30, 100);
                tb.Text = (old.Count == L) ? old[i] : DefaultProb(i, L);   // keep typed values only if the level count is unchanged
                tb.TextChanged += (s, e) => UpdateProbTotal();
                probBoxes.Add(tb);
                probPanel.Controls.Add(tb);
                probPanel.Controls.Add(new Label
                {
                    Text = "%",
                    AutoSize = true,
                    Location = new Point(282, i * 30 + 5),
                    Font = SimUI.F(9.5f),
                    ForeColor = SimUI.Muted,
                    BackColor = Color.Transparent
                });
            }

            probPanel.Controls.Add(new Label
            {
                Text = "Total",
                AutoSize = true,
                Location = new Point(0, L * 30 + 5),
                Font = SimUI.F(9.5f, FontStyle.Bold),
                ForeColor = SimUI.Navy,
                BackColor = Color.Transparent
            });
            lblProbTotal = new Label
            {
                AutoSize = false,
                Location = new Point(176, L * 30 + 3),
                Size = new Size(100, 22),
                Font = SimUI.F(10, FontStyle.Bold),
                ForeColor = SimUI.Navy,
                BackColor = Color.Transparent
            };
            probPanel.Controls.Add(lblProbTotal);
            probPanel.Height = L * 30 + 30;
            UpdateProbTotal();
        }

        private void UpdateProbTotal()
        {
            if (lblProbTotal == null) return;
            double sum = 0;
            foreach (var b in probBoxes)
            {
                double v;
                if (double.TryParse(b.Text.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out v)
                    && !double.IsNaN(v) && !double.IsInfinity(v))
                    sum += v;
            }
            lblProbTotal.Text = sum.ToString("0.##", CultureInfo.InvariantCulture) + " %";
        }

        // Positions the controls of the priority card according to the current choices
        private void LayoutPriorityCard()
        {
            if (cardPrio == null || cmbAssign == null) return;

            int y = 96;
            bool custom = cmbLevels.SelectedIndex == 4;
            lblCustLevels.Visible = txtLevels.Visible = custom;
            if (custom)
            {
                lblCustLevels.Location = new Point(14, y);
                txtLevels.Location = new Point(14, y + 18);
                y += 52;
            }

            lblAssign.Location = new Point(14, y);
            cmbAssign.Location = new Point(14, y + 18);
            y += 58;

            bool prob = cmbAssign.SelectedIndex == 1;
            probPanel.Visible = prob && probPanel.Height > 0;
            if (probPanel.Visible)
            {
                probPanel.Location = new Point(14, y);
                y += probPanel.Height + 4;
            }

            cardPrio.Height = y + 8;
            Reflow();
        }

        // Rebuilds the custom server-order list (Server 1..c in default order)
        private void RebuildServerList()
        {
            if (lstServers == null) return;
            int c;
            if (!int.TryParse(txtServers.Text.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out c)
                || c < 1 || c > 500)
            {
                lstServers.Items.Clear();
                return;
            }
            if (lstServers.Items.Count == c) return;          // same server count -> keep the custom order

            lstServers.BeginUpdate();
            lstServers.Items.Clear();
            for (int i = 1; i <= c; i++) lstServers.Items.Add(new ServerItem(i));
            lstServers.EndUpdate();
            if (lstServers.Items.Count > 0) lstServers.SelectedIndex = 0;
        }

        private void LayoutServerCard()
        {
            if (cardSrv == null || cmbSrvMode == null) return;
            bool custom = cmbSrvMode.SelectedIndex == 1;
            lblSrvOrder.Visible = lstServers.Visible = btnSrvUp.Visible = btnSrvDown.Visible = custom;
            cardSrv.Height = custom ? 270 : 106;
            Reflow();
        }

        // Up   -> descending order (e.g. Server 3, 2, 1): the highest-numbered server has the top superiority
        // Down -> ascending order  (e.g. Server 1, 2, 3): Server 1 has the top superiority (default)
        private void SortServers(bool descending)
        {
            if (lstServers.Items.Count == 0) return;

            var items = lstServers.Items.Cast<ServerItem>().ToList();
            items = descending
                ? items.OrderByDescending(x => x.Number).ToList()
                : items.OrderBy(x => x.Number).ToList();

            lstServers.BeginUpdate();
            lstServers.Items.Clear();
            foreach (var it in items) lstServers.Items.Add(it);
            lstServers.EndUpdate();
            lstServers.SelectedIndex = 0;
        }

        private void LayoutFooter()
        {
            int y = 14;
            if (lblError.Visible)
            {
                lblError.Location = new Point(18, y);
                y += lblError.Height + 10;
            }
            runBtn.Location = new Point(18, y);
            y += runBtn.Height + 8;
            clearBtn.Location = new Point(18, y);
            y += clearBtn.Height + 14;
            footer.Height = y;
        }

        private void ShowError(string m)
        {
            lblError.Text = m;
            lblError.Visible = true;
            LayoutFooter();
        }

        private void HideError()
        {
            if (lblError.Visible)
            {
                lblError.Visible = false;
                LayoutFooter();
            }
        }

        // =============================================================
        //  DASHBOARD (right side)
        // =============================================================
        private Panel BuildDashboard()
        {
            // Scroll host: when the window is too small for the dashboard, a vertical
            // (and, only if needed, horizontal) scrollbar appears on the right side.
            var scroller = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = SimUI.Bg,
                AutoScroll = true,
                AutoScrollMinSize = new Size(700, 900)
            };
            var right = new Panel { Dock = DockStyle.Top, Height = 900, BackColor = SimUI.Bg, Padding = new Padding(26, 22, 26, 22) };
            scroller.Controls.Add(right);
            rightPanel = right;
            scrollPanel = scroller;

            // ---- results table card (Fill) ----
            var gridCard = new SimCard { Dock = DockStyle.Top, Height = 470, Padding = new Padding(10, 0, 10, 12) };
            gridCard.BackColor = SimUI.Card;
            gridCardRef = gridCard;

            grid = new DataGridView { Dock = DockStyle.Fill };
            SimUI.StyleGrid(grid);
            grid.ColumnHeadersHeight = 66;
            grid.ColumnHeadersDefaultCellStyle.Font = SimUI.F(8.5f, FontStyle.Bold);
            grid.ColumnHeadersDefaultCellStyle.Padding = new Padding(2, 4, 2, 4);
            grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            grid.ColumnHeadersDefaultCellStyle.WrapMode = DataGridViewTriState.True;
            BuildGridColumns(true, false, false);      // default arrival = Poisson, 1 server, FCFS

            gridTitle = new Label
            {
                Dock = DockStyle.Top,
                Height = 42,
                Text = "CUSTOMER SIMULATION RESULTS",
                Font = SimUI.F(10, FontStyle.Bold),
                ForeColor = SimUI.Navy,
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(6, 0, 0, 0),
                BackColor = Color.Transparent
            };
            gridCard.Controls.Add(grid);
            gridCard.Controls.Add(gridTitle);

            // ---- summary card ----
            var summary = BuildSummaryCard();


            // ---- headings ----
            var resultsHeading = new Panel { Dock = DockStyle.Top, Height = 70, BackColor = SimUI.Bg };
            resultsHeading.Controls.Add(new Label
            {
                Text = "SIMULATION RESULTS",
                AutoSize = true,
                Location = new Point(0, 14),
                Font = SimUI.F(11, FontStyle.Bold),
                ForeColor = SimUI.Navy,
                BackColor = Color.Transparent
            });
            resultsHeading.Controls.Add(new Label
            {
                Text = "Performance overview and customer-level simulation data",
                AutoSize = true,
                Location = new Point(1, 38),
                Font = SimUI.F(9.5f),
                ForeColor = SimUI.Muted,
                BackColor = Color.Transparent
            });

            var pageHeader = new Panel { Dock = DockStyle.Top, Height = 80, BackColor = Color.FromArgb(235, 241, 250) };
            pageHeader.Controls.Add(new Label
            {
                Text = "Queueing Simulation Dashboard",
                AutoSize = true,
                Location = new Point(0, 0),
                Font = SimUI.F(19, FontStyle.Bold),
                ForeColor = SimUI.Navy,
                BackColor = Color.Transparent
            });
            pageHeader.Controls.Add(new Label
            {
                Text = "Configure the queue model, arrival and service processes, then run the simulation.",
                AutoSize = true,
                Location = new Point(2, 40),
                Font = SimUI.F(9.5f),
                ForeColor = SimUI.Muted,
                BackColor = Color.Transparent
            });
            pageHeader.Controls.Add(new Panel { BackColor = SimUI.Gold, Location = new Point(2, 68), Size = new Size(44, 3) });


            // add: Fill first, then Top panels (last added = top-most)
            // inline visuals (added bottom-first): graphs line by line, then the Gantt chart, then the results table
            inlineVisuals.Clear();
            chQueue = new SimRunChart { Dock = DockStyle.Top, Height = 360, Visible = false };
            chTat = new SimRunChart { Dock = DockStyle.Top, Height = 360, Visible = false };
            chIa = new SimRunChart { Dock = DockStyle.Top, Height = 360, Visible = false };
            chWait = new SimRunChart { Dock = DockStyle.Top, Height = 360, Visible = false };
            ganttView = new SimRunGantt { Dock = DockStyle.Top, Visible = false };
            // Keep a consistent 12px gap between result cards without stacking
            // separate Dock=Top spacer panels (which can accumulate in WinForms).
            gridCard.Margin = new Padding(0, 0, 0, 12);
            chQueue.Margin = new Padding(0, 0, 0, 12);
            chTat.Margin = new Padding(0, 0, 0, 12);
            chIa.Margin = new Padding(0, 0, 0, 12);
            chWait.Margin = new Padding(0, 0, 0, 12);
            ganttView.Margin = new Padding(0, 0, 0, 12);

            measuresPanel = new PriorityMeasuresPanel { Dock = DockStyle.Top, Visible = false, Margin = new Padding(0, 0, 0, 12) };
            inlineVisuals.AddRange(new Control[] { chQueue, chTat, chIa, chWait, ganttView, measuresPanel });
            right.Controls.Add(chQueue);
            right.Controls.Add(chTat);
            right.Controls.Add(chIa);
            right.Controls.Add(chWait);
            right.Controls.Add(ganttView);
            right.Controls.Add(measuresPanel);
            right.Controls.Add(gridCard);
            right.Controls.Add(new Panel { Dock = DockStyle.Top, Height = 12, BackColor = SimUI.Bg });
            right.Controls.Add(summary);
            right.Controls.Add(new Panel { Dock = DockStyle.Top, Height = 4, BackColor = SimUI.Bg });
            right.Controls.Add(resultsHeading);
            right.Controls.Add(pageHeader);
            return scroller;
        }

        // Results-table columns depend on the arrival distribution, server count and scheduling mode
        //   Poisson     : Customer #, [Priority], CP, Lookup, Mins, Inter-arrival, Arrival, Service, [Server #], Start, End, Turnaround, Waiting, Response, [Segments]
        //   Non-Poisson : Cust #,     [Priority], RN, Inter-arrival, Arrival, Service, [Server #], Start, End, Turnaround, Waiting, Response, [Segments]
        private void BuildGridColumns(bool poisson, bool multiServer, bool priority)
        {
            grid.Columns.Clear();
            string u = " (" + UnitShort + ")";
            Action<string, string> add = (key, head) =>
            {
                int idx = grid.Columns.Add(key, head);
                grid.Columns[idx].MinimumWidth = 80;
                grid.Columns[idx].SortMode = DataGridViewColumnSortMode.NotSortable;
            };
            add("Cust", poisson ? "Customer #" : "Cust #");
            if (priority) add("Priority", "Priority");
            if (poisson)
            {
                add("CP", "Cumulative Prob. (CP)");
                add("Lookup", "Prob. Lookup");
                add("LookupMins", "No. of Mins Between Arrival" + u);
                add("InterArrival", "Inter-arrival" + u);
            }
            else
            {
                add("InterArrival", "Inter-arrival Time" + u);
            }
            add("Arrival", "Arrival" + u);
            add("Service", "Service" + u);
            if (multiServer) add("Server", "Server #");
            add("Start", "Service Start" + u);
            add("End", "Service End" + u);
            add("Turnaround", "Turnaround" + u);
            add("Wait", "Waiting" + u);
            add("Response", "Response" + u);
            if (priority)
            {
                // A preempted customer is served in several pieces: Start = first piece, End = last piece,
                // so Start + Service != End for them. This column lists every piece.
                add("Segments", "Service Segments" + u);
                var sc = grid.Columns[grid.Columns.Count - 1];
                sc.MinimumWidth = 170;
                sc.FillWeight = 260;
            }
        }

        // "[6.15-7.38]  [11.26-11.35]"  (with the server number in front when there is more than one server)
        private static string SegmentText(CustomerRecord x, bool multiServer)
        {
            if (x.Segments == null || x.Segments.Count == 0) return "";
            return string.Join("  ", x.Segments.Select(s =>
                (multiServer ? "C" + s.Server + " " : "") +
                "[" + s.Start.ToString("F2", CultureInfo.InvariantCulture) + "-" + s.End.ToString("F2", CultureInfo.InvariantCulture) + "]"));
        }

        // Random numbers are shown as 0.000 - 0.999 (truncated, never rounded up to 1.000)
        private static string RnText(double rn)
        {
            return (Math.Floor(rn * 1000.0) / 1000.0).ToString("F3", CultureInfo.InvariantCulture);
        }

        // Sizes the right-hand content to what is visible so the dashboard scrolls vertically
        private void FitRight()
        {
            if (rightPanel == null || scrollPanel == null) return;
            int h = rightPanel.Padding.Vertical;
            foreach (Control c in rightPanel.Controls) if (c.Visible) h += c.Height;
            rightPanel.Height = h;
            scrollPanel.AutoScrollMinSize = new Size(700, h);
        }

        private void HideInlineVisuals()
        {
            foreach (var v in inlineVisuals) v.Visible = false;
            FitRight();
        }

        private void ShowInlineVisuals(SimulationResult r, SimulationConfig c)
        {
            if (ganttView == null) return;
            measuresPanel.SetData(r, c, UnitShort);
            ganttView.SetData(r, c, UnitShort);
            FillSimCharts(r, c);
            foreach (var v in inlineVisuals) v.Visible = true;
            FitRight();
            ganttView.Invalidate();
        }

        private static void FillPerCustomer(SimRunChart ch, SimulationResult r, Func<CustomerRecord, double> value,
            string title, string yTitle, string legend, Color color, string unit)
        {
            bool bars = r.Customers.Count <= 120;
            ch.Clear();
            ch.Columns = bars;
            ch.StepLine = false;
            ch.LineColor = color;
            foreach (var cust in r.Customers)
            {
                if (bars) ch.Labels.Add("C" + cust.Id); else ch.Xs.Add(cust.Arrival);
                ch.Ys.Add(value(cust));
            }
            ch.Title = title;
            ch.XTitle = bars ? "Customer" : "Simulation time (" + unit + ")";
            ch.YTitle = yTitle + " (" + unit + ")";
            ch.LegendText = legend;
            ch.Invalidate();
        }

        private void FillSimCharts(SimulationResult r, SimulationConfig c)
        {
            string u = UnitShort;
            FillPerCustomer(chWait, r, x => x.WaitInQueue, "Waiting Time per Customer", "Waiting time", "Waiting Time", Color.FromArgb(229, 138, 50), u);
            FillPerCustomer(chIa, r, x => x.InterArrival, "Inter-arrival Time per Customer", "Inter-arrival time", "Inter-arrival Time", Color.FromArgb(40, 120, 208), u);
            FillPerCustomer(chTat, r, x => x.TimeInSystem, "Turnaround Time per Customer", "Time in system", "Turnaround Time", Color.FromArgb(134, 87, 200), u);

            // queue length over time (step line)
            var ev = new List<Tuple<double, int>>();
            foreach (var cust in r.Customers)
            {
                ev.Add(Tuple.Create(cust.Arrival, +1));
                if (c.Scheduling == SchedulingMode.Priority && cust.Segments != null)
                {
                    foreach (var seg in cust.Segments)
                    {
                        ev.Add(Tuple.Create(seg.Start, -1));
                        if (seg.End < cust.Departure) ev.Add(Tuple.Create(seg.End, +1));
                    }
                }
                else ev.Add(Tuple.Create(cust.StartService, -1));
            }
            ev.Sort((a, b) => a.Item1.CompareTo(b.Item1));
            chQueue.Clear();
            chQueue.Columns = false;
            chQueue.StepLine = true;
            chQueue.LineColor = Color.FromArgb(214, 77, 99);
            chQueue.Xs.Add(0); chQueue.Ys.Add(0);
            int q = 0, ei = 0;
            while (ei < ev.Count)
            {
                double t = ev[ei].Item1; int delta = 0;
                while (ei < ev.Count && Math.Abs(ev[ei].Item1 - t) <= 1e-12) delta += ev[ei++].Item2;
                q = Math.Max(0, q + delta);
                chQueue.Xs.Add(t); chQueue.Ys.Add(q);
            }
            chQueue.Title = "Queue Length over Time";
            chQueue.XTitle = "Simulation time (" + u + ")";
            chQueue.YTitle = "Customers in queue";
            chQueue.LegendText = "Queue Length";
            chQueue.Invalidate();
        }

        private SimCard BuildSummaryCard()
        {
            var card = new SimCard { Dock = DockStyle.Top, Height = 110, Size = new Size(800, 110) };
            card.Dock = DockStyle.Top;
            card.Controls.Add(SimUI.Heading("SIMULATION SUMMARY", 18, 14));

            var tbl = new TableLayoutPanel
            {
                Location = new Point(18, 44),
                Size = new Size(764, 48),
                ColumnCount = 4,
                RowCount = 1,
                BackColor = Color.Transparent,
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom
            };
            for (int i = 0; i < 4; i++) tbl.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25f));
            tbl.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

            sModel = AddPair(tbl, 0, 0, "Queue Model");
            sServers = AddPair(tbl, 1, 0, "Number of Servers");
            sCust = AddPair(tbl, 2, 0, "Customers Served");
            sSched = AddPair(tbl, 3, 0, "Scheduling");          // [PRIORITY]

            card.Controls.Add(tbl);
            return card;
        }

        private static Label AddPair(TableLayoutPanel t, int col, int row, string key)
        {
            var p = new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent, Margin = new Padding(0) };
            p.Controls.Add(new Label
            {
                Text = key,
                AutoSize = true,
                Location = new Point(0, 2),
                Font = SimUI.F(9),
                ForeColor = SimUI.Muted,
                BackColor = Color.Transparent
            });
            var v = new Label
            {
                Text = "—",
                AutoSize = false,
                AutoEllipsis = true,
                Location = new Point(0, 22),
                Size = new Size(170, 24),
                Font = SimUI.F(12, FontStyle.Bold),
                ForeColor = SimUI.Navy,
                BackColor = Color.Transparent,
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };
            p.Controls.Add(v);
            t.Controls.Add(p, col, row);
            return v;
        }

        // Puts every KPI / summary value back to its empty state
        private void ResetResults()
        {
            sModel.Text = sServers.Text = sCust.Text = sSched.Text = "—";
            gridTitle.Text = "CUSTOMER SIMULATION RESULTS";
        }

        private static bool Num(TextBox t, out double v)
        {
            return double.TryParse(t.Text.Trim(), NumberStyles.Float,
                CultureInfo.InvariantCulture, out v) && !double.IsNaN(v) && !double.IsInfinity(v);
        }

        // =============================================================
        //  RUN
        // =============================================================
        private void RunSimulation(object sender, EventArgs e)
        {
            HideError();

            string err;
            DistributionSpec a, s;

            if (!arrival.TryGet(out a, out err)) { ShowError("Arrival: " + err); return; }
            if (!service.TryGet(out s, out err)) { ShowError("Service: " + err); return; }

            int servers = 1;
            if (cmbModel.SelectedIndex >= 3 &&
                (!int.TryParse(txtServers.Text.Trim(), NumberStyles.Integer,
                    CultureInfo.InvariantCulture, out servers) || servers < 1 || servers > 500))
            {
                ShowError("Number of servers (c) must be a whole number between 1 and 500.");
                return;
            }

            var cfg = new SimulationConfig
            {
                Model = (QueueModel)cmbModel.SelectedIndex,
                Servers = servers,
                Arrival = a,
                Service = s,
            };

            // ---- [PRIORITY] scheduling options ----
            bool priority = PriorityMode;
            if (priority)
            {
                int levels;
                if (!TryGetLevels(out levels))
                {
                    ShowError("Number of priority levels must be a whole number between 2 and " + Module2.MaxPriorityLevels + ".");
                    return;
                }
                cfg.Scheduling = SchedulingMode.Priority;
                cfg.PriorityLevels = levels;

                if (cmbAssign.SelectedIndex == 1)
                {
                    cfg.PriorityAssign = PriorityAssignMode.Custom;
                    var probs = new double[levels];
                    double sum = 0;
                    for (int i = 0; i < levels; i++)
                    {
                        double v;
                        if (i >= probBoxes.Count || !double.TryParse(probBoxes[i].Text.Trim(), NumberStyles.Float,
                                CultureInfo.InvariantCulture, out v) || double.IsNaN(v) || double.IsInfinity(v) || v < 0)
                        {
                            ShowError("Enter a probability (0 - 100) for every priority level.");
                            return;
                        }
                        probs[i] = v;
                        sum += v;
                    }
                    if (Math.Abs(sum - 100.0) > 1e-6)
                    {
                        ShowError("Priority probabilities must total exactly 100% (currently " +
                                  sum.ToString("0.######", CultureInfo.InvariantCulture) + "%).");
                        return;
                    }
                    cfg.PriorityProbabilities = probs;
                }
                else
                {
                    cfg.PriorityAssign = PriorityAssignMode.EqualProbability;
                }

                // Server superiority: single-server models always use Server 1
                if (servers > 1 && cmbSrvMode.SelectedIndex == 1)
                {
                    if (lstServers.Items.Count != servers)
                    {
                        ShowError("Server priority must list every server exactly once.");
                        return;
                    }
                    cfg.ServerOrder = lstServers.Items.Cast<ServerItem>().Select(x => x.Number - 1).ToArray();
                }
            }

            // ---- stopping condition ----
            // Poisson arrival: AutoCp only. Nothing to read here; the engine sets cfg.AutoCpCustomers = rows in the Poisson table.
            // Other arrivals : Simulation End Time (T) only.
            if (cfg.Stop == StopMode.SimulationEndTime)
            {
                double tEnd;
                if (!double.TryParse(txtStopVal.Text.Trim(), NumberStyles.Float,
                        CultureInfo.InvariantCulture, out tEnd) || double.IsNaN(tEnd) || double.IsInfinity(tEnd) || tEnd <= 0)
                {
                    ShowError("Enter a positive value for the simulation end time (T).");
                    return;
                }
                cfg.EndTime = tEnd;
            }

            SimulationResult r;
            try
            {
                Module2.Validate(cfg);
                r = Module2.Run(cfg);
            }
            catch (ConfigException ex)
            {
                ShowError(ex.Message);
                return;
            }

            // Save the exact successful run for the visualization windows.
            lastResult = r;
            lastConfig = cfg;
            ShowInlineVisuals(r, cfg);

            // ---- grid (cap rows shown for speed) ----
            bool poissonArr = cfg.Arrival.Type == DistType.Poisson;
            bool multiSrv = cfg.Servers > 1;
            BuildGridColumns(poissonArr, multiSrv, priority);
            grid.Rows.Clear();
            foreach (var x in r.Customers.Take(2000))
            {
                var cells = new List<object>();
                cells.Add(x.Id);
                if (priority) cells.Add(x.Priority);
                if (poissonArr)
                {
                    cells.Add(x.CumProb.ToString("F4", CultureInfo.InvariantCulture));
                    cells.Add(x.Lookup.ToString("F4", CultureInfo.InvariantCulture));
                    cells.Add(x.LookupMinutes);
                }
                cells.Add(x.InterArrival.ToString("F2"));
                cells.Add(x.Arrival.ToString("F2"));
                cells.Add(x.ServiceTime.ToString("F2"));
                if (multiSrv) cells.Add(x.ServerLabel);
                cells.Add(x.StartService.ToString("F2"));
                cells.Add(x.Departure.ToString("F2"));
                cells.Add(x.TimeInSystem.ToString("F2"));
                cells.Add(x.WaitInQueue.ToString("F2"));
                cells.Add(x.ResponseTime.ToString("F2"));
                if (priority) cells.Add(SegmentText(x, multiSrv));
                grid.Rows.Add(cells.ToArray());
            }

            // fit the results card to the rows actually shown (no big empty gap before Performance Measures)
            {
                int shown = Math.Min(r.Customers.Count, 2000);
                int minW = 0;
                foreach (DataGridViewColumn col in grid.Columns) minW += col.MinimumWidth;
                int hbar = minW > grid.Width ? 20 : 0;      // room for a horizontal scrollbar if columns overflow
                gridCardRef.Height = Math.Min(470, 42 + grid.ColumnHeadersHeight + shown * grid.RowTemplate.Height + 12 + 4 + hbar);
                FitRight();
            }

            gridTitle.Text = "CUSTOMER SIMULATION RESULTS" +
                (r.Customers.Count > 2000 ? "   (first 2000 shown)" : "") +
                (priority ? "   |   Preemptions: " + r.TotalPreemptions : "");

            // ---- results ----
            // Summary card
            sModel.Text = cmbModel.SelectedItem.ToString();
            sServers.Text = cfg.Servers.ToString();
            sCust.Text = r.Customers.Count.ToString();
            sSched.Text = priority ? "Priority (L=" + cfg.PriorityLevels + ")" : "FCFS";

        }
    }

    // Inline "Performance Measures" card shown above the charts
    internal class PriorityMeasuresPanel : SimCard
    {
        private readonly Label title;
        private readonly MeasuresTable table;
        private const int TitleH = 42;

        public PriorityMeasuresPanel()
        {
            BackColor = SimUI.Card;
            Padding = new Padding(10, 0, 10, 12);
            title = new Label
            {
                Dock = DockStyle.Top,
                Height = TitleH,
                Text = "PERFORMANCE MEASURES",
                Font = SimUI.F(10, FontStyle.Bold),
                ForeColor = SimUI.Navy,
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(6, 0, 0, 0),
                BackColor = Color.Transparent
            };
            table = new MeasuresTable { Dock = DockStyle.Fill };
            Controls.Add(table);
            Controls.Add(title);
        }

        public void SetData(SimulationResult r, SimulationConfig c, string unit = "min")
        {
            table.Clear();
            Color cTotal = Color.FromArgb(91, 125, 184);
            table.AddRow("Total Customers", r.Customers.Count.ToString(), cTotal);
            table.AddRow("Customers Served", r.Customers.Count(x => x.Departure > 0).ToString(), SimUI.Utilization);
            table.AddRow("Average Waiting Time", r.AvgWait.ToString("F4") + " " + unit, SimUI.Waiting);
            table.AddRow("Average Service Time", r.AvgService.ToString("F4") + " " + unit, SimUI.Service);
            table.AddRow("Average Turnaround Time (Time in System)", r.AvgTimeInSystem.ToString("F4") + " " + unit, SimUI.Royal);
            table.AddRow("Probability of Waiting", (r.ProbWait * 100).ToString("F2") + "%", SimUI.Probability);
            table.AddRow("Server Utilization", string.Join(", ", r.ServerUtilization.Select((u, i) => "S" + (i + 1) + ": " + (u * 100).ToString("F2") + "%")), SimUI.Utilization);
            table.AddRow("Average Interarrival Time", r.AvgInterArrival.ToString("F4") + " " + unit, SimUI.Arrival);
            table.AddRow("Server Utilization Factor", r.UtilizationFactor.ToString("F4"), SimUI.Utilization);
            table.AddRow("Simulation Time", r.EndClock.ToString("F4") + " " + unit, SimUI.Queue);

            // ---- priority mode only ----
            if (c.Scheduling == SchedulingMode.Priority)
            {
                table.AddSection("Priority-Wise Performance Measures", SimUI.Gold);
                AddPerPriority("Average Waiting Time (Per Priority)", r.PriAvgWait, unit, SimUI.Waiting);
                AddPerPriority("Average Service Time (Per Priority)", r.PriAvgService, unit, SimUI.Service);
                AddPerPriority("Average Time in System (Per Priority)", r.PriAvgTimeInSystem, unit, SimUI.Royal);
            }
            table.Invalidate();
            Height = TitleH + table.TotalHeight + Padding.Bottom + 6;
        }

        // one label row, then one row per priority level (1 = highest)
        private void AddPerPriority(string label, double[] values, string unit, Color accent)
        {
            table.AddSection(label, accent, true);
            if (values == null) return;
            for (int p = 0; p < values.Length; p++)
                table.AddRow("Priority " + (p + 1), double.IsNaN(values[p]) ? "\u2014" : values[p].ToString("F4") + " " + unit, accent);
        }
    }

    // Custom-painted two-column table: light tinted rows, centred bold text, larger font
    internal class MeasuresTable : Control
    {
        public const int RowH = 38, HeaderH = 42;
        private const float Split = 0.55f;

        private class Row { public string Name, Value; public bool Span, LeftAligned; public Color Accent; }
        private readonly List<Row> rows = new List<Row>();
        private readonly ToolTip tip = new ToolTip();
        private int tipRow = -1;
        private int rowCounter;                       // alternates the tint of normal rows

        public MeasuresTable()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Color.White;
        }

        public int TotalHeight { get { return HeaderH + rows.Count * RowH + 2; } }

        public void Clear() { rows.Clear(); rowCounter = 0; }
        public void AddRow(string name, string value, Color accent)
        {
            rows.Add(new Row { Name = name, Value = value, Accent = accent, Span = false });
        }
        public void AddSection(string name, Color accent, bool leftAligned = false)
        {
            rows.Add(new Row { Name = name, Value = "", Accent = accent, Span = true, LeftAligned = leftAligned });
        }

        // mixes a colour with white: t = 0 -> colour, t = 1 -> white
        private static Color Tint(Color c, double t)
        {
            return Color.FromArgb(
                (int)(c.R + (255 - c.R) * t),
                (int)(c.G + (255 - c.G) * t),
                (int)(c.B + (255 - c.B) * t));
        }
        private static Color Deepen(Color c, double f)
        {
            return Color.FromArgb((int)(c.R * f), (int)(c.G * f), (int)(c.B * f));
        }

        private static void DrawCentered(Graphics g, string text, Font f, Color col, Rectangle rc)
        {
            using (var sf = new StringFormat())
            using (var br = new SolidBrush(col))
            {
                sf.Alignment = StringAlignment.Center;
                sf.LineAlignment = StringAlignment.Center;
                sf.Trimming = StringTrimming.EllipsisCharacter;
                sf.FormatFlags = StringFormatFlags.NoWrap;
                rc.Inflate(-8, 0);
                g.DrawString(text, f, br, rc, sf);
            }
        }

        private static void DrawLeft(Graphics g, string text, Font f, Color col, Rectangle rc)
        {
            using (var sf = new StringFormat())
            using (var br = new SolidBrush(col))
            {
                sf.Alignment = StringAlignment.Near;
                sf.LineAlignment = StringAlignment.Center;
                sf.Trimming = StringTrimming.EllipsisCharacter;
                sf.FormatFlags = StringFormatFlags.NoWrap;
                rc.Inflate(-20, 0);
                g.DrawString(text, f, br, rc, sf);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(Color.White);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            int w = Width;
            int split = (int)(w * Split);
            Font fHead = SimUI.F(11.5f, FontStyle.Bold);
            Font fBold = SimUI.F(11f, FontStyle.Bold);

            // ---- header ----
            var hr = new Rectangle(0, 0, w, HeaderH);
            using (var br = new LinearGradientBrush(hr, Color.FromArgb(226, 237, 252), Color.FromArgb(203, 221, 246), 90f))
                g.FillRectangle(br, hr);
            using (var pen = new Pen(SimUI.Royal, 2))
                g.DrawLine(pen, 0, HeaderH - 1, w, HeaderH - 1);
            using (var pen = new Pen(Color.FromArgb(170, 195, 232), 1))
                g.DrawLine(pen, split, 8, split, HeaderH - 8);
            DrawCentered(g, "MEASURE", fHead, SimUI.Navy, new Rectangle(0, 0, split, HeaderH - 2));
            DrawCentered(g, "VALUE", fHead, SimUI.Navy, new Rectangle(split, 0, w - split, HeaderH - 2));

            // ---- rows (blue and white only) ----
            Color lightBlue = Color.FromArgb(234, 242, 252);
            Color bandBlue = Color.FromArgb(200, 219, 245);
            Color medBlue = Color.FromArgb(70, 120, 195);
            Color lineBlue = Color.FromArgb(205, 221, 243);
            int n = 0;
            for (int i = 0; i < rows.Count; i++)
            {
                var row = rows[i];
                int y = HeaderH + i * RowH;
                var rr = new Rectangle(0, y, w, RowH);

                if (row.Span)
                {
                    n = 0;
                    using (var br = new SolidBrush(bandBlue))
                        g.FillRectangle(br, rr);
                    using (var br = new SolidBrush(medBlue))
                        g.FillRectangle(br, 0, y, 6, RowH);
                    if (row.LeftAligned)
                        DrawLeft(g, row.Name, fBold, SimUI.Navy, rr);
                    else
                        DrawCentered(g, row.Name, fBold, SimUI.Navy, rr);
                }
                else
                {
                    using (var br = new SolidBrush(n % 2 == 0 ? Color.White : lightBlue))
                        g.FillRectangle(br, rr);
                    using (var br = new SolidBrush(medBlue))
                        g.FillRectangle(br, 0, y, 4, RowH);
                    using (var pen = new Pen(lineBlue, 1))
                        g.DrawLine(pen, split, y + 6, split, y + RowH - 7);
                    DrawCentered(g, row.Name, fBold, SimUI.Navy, new Rectangle(4, y, split - 4, RowH));
                    DrawCentered(g, row.Value, fBold, SimUI.Royal, new Rectangle(split, y, w - split, RowH));
                    n++;
                }
                using (var pen = new Pen(lineBlue, 1))
                    g.DrawLine(pen, 0, y + RowH - 1, w, y + RowH - 1);
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int i = e.Y < HeaderH ? -1 : (e.Y - HeaderH) / RowH;
            if (i >= rows.Count) i = -1;
            if (i == tipRow) return;
            tipRow = i;
            tip.SetToolTip(this, i < 0 ? "" : (rows[i].Value.Length == 0 ? rows[i].Name : rows[i].Name + ": " + rows[i].Value));
        }
    }

    // ------------------------------------------------------------------
    //  Inline result visuals (shown under the results table).
    // ------------------------------------------------------------------
    internal static class SimRunGfx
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
        public static double NiceStep(double raw)
        {
            if (raw <= 0) return 1;
            double p = Math.Pow(10, Math.Floor(Math.Log10(raw)));
            double f = raw / p;
            double n = f <= 1 ? 1 : f <= 2 ? 2 : f <= 5 ? 5 : 10;
            return n * p;
        }
        public static string Num(double v) { return v.ToString("0.##", CultureInfo.InvariantCulture); }
    }

    // Step line / straight line / column chart
    internal class SimRunChart : Control
    {
        public bool Columns;                 // true = bars
        public bool StepLine = true;         // line mode: true = step, false = straight segments
        public string Title = "", XTitle = "", YTitle = "", LegendText = "";
        public Color LineColor = SimUI.Royal;
        public List<double> Xs = new List<double>();
        public List<double> Ys = new List<double>();
        public List<string> Labels = new List<string>();

        public SimRunChart()
        {
            DoubleBuffered = true;
            ResizeRedraw = true;
            BackColor = Color.White;
        }

        public void Clear()
        {
            Xs.Clear(); Ys.Clear(); Labels.Clear(); LegendText = "";
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(SimUI.Bg);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            using (var bg = new SolidBrush(Color.White))
                SimRunGfx.Fill(g, bg, new RectangleF(0.5f, 0.5f, Width - 2f, Height - 2f), 10);
            using (var pb = new Pen(SimUI.Border))
                SimRunGfx.Stroke(g, pb, new RectangleF(0.5f, 0.5f, Width - 2f, Height - 2f), 10);

            using (var fTitle = new Font("Segoe UI", 11f, FontStyle.Bold))
            using (var fSmall = new Font("Segoe UI", 8.5f))
            using (var bText = new SolidBrush(SimUI.Navy))
            using (var bMuted = new SolidBrush(SimUI.Muted))
            using (var bLine = new SolidBrush(LineColor))
            using (var gridPen = new Pen(Color.FromArgb(110, SimUI.Border)))
            using (var axisPen = new Pen(SimUI.Muted, 1.2f))
            {
                var sz = g.MeasureString(Title, fTitle);
                g.DrawString(Title, fTitle, bText, (Width - sz.Width) / 2, 8);

                if (LegendText != "")
                {
                    var ls0 = g.MeasureString(LegendText, fSmall);
                    float lx = (Width - (22 + ls0.Width)) / 2;
                    SimRunGfx.Fill(g, bLine, new RectangleF(lx, 35, 16, 10), 3);
                    g.DrawString(LegendText, fSmall, bText, lx + 22, 31);
                }

                var plot = new RectangleF(65, 58, Width - 65 - 25, Height - 58 - 60);
                if (plot.Width < 50 || plot.Height < 50 || Ys.Count == 0) return;

                double maxY = Ys.Max();
                if (maxY <= 0) maxY = 1;
                double step = SimRunGfx.NiceStep(maxY * 1.05 / 5);
                double yMax = Math.Ceiling(maxY * 1.05 / step) * step;

                for (double v = 0; v <= yMax + step / 2; v += step)
                {
                    float y = plot.Bottom - (float)(v / yMax) * plot.Height;
                    g.DrawLine(gridPen, plot.Left, y, plot.Right, y);
                    string t = SimRunGfx.Num(v);
                    var ts = g.MeasureString(t, fSmall);
                    g.DrawString(t, fSmall, bText, plot.Left - ts.Width - 4, y - ts.Height / 2);
                }
                g.DrawLine(axisPen, plot.Left, plot.Top, plot.Left, plot.Bottom);
                g.DrawLine(axisPen, plot.Left, plot.Bottom, plot.Right, plot.Bottom);

                if (!Columns)
                {
                    double xMin = Xs.Min(), xMax = Xs.Max();
                    if (xMax - xMin < 1e-9) xMax = xMin + 1;
                    double xStep = SimRunGfx.NiceStep((xMax - xMin) / 8);
                    float lastLabelRight = float.MinValue;

                    Func<double, float> px = x => plot.Left + (float)((x - xMin) / (xMax - xMin)) * plot.Width;
                    Func<double, float> py = y => plot.Bottom - (float)(y / yMax) * plot.Height;

                    for (double x = Math.Ceiling(xMin / xStep) * xStep; x <= xMax + 1e-9; x += xStep)
                    {
                        float xx = px(x);
                        g.DrawLine(gridPen, xx, plot.Top, xx, plot.Bottom);
                        string t = SimRunGfx.Num(x);
                        var ts = g.MeasureString(t, fSmall);
                        if (xx - ts.Width / 2 > lastLabelRight)
                        {
                            g.DrawString(t, fSmall, bText, xx - ts.Width / 2, plot.Bottom + 6);
                            lastLabelRight = xx + ts.Width / 2;
                        }
                    }

                    var pts = new List<PointF>();
                    if (StepLine)
                    {
                        float prevY = py(0);
                        for (int i = 0; i < Xs.Count; i++)
                        {
                            float xx = px(Xs[i]);
                            pts.Add(new PointF(xx, prevY));
                            prevY = py(Ys[i]);
                            pts.Add(new PointF(xx, prevY));
                        }
                    }
                    else
                    {
                        for (int i = 0; i < Xs.Count; i++) pts.Add(new PointF(px(Xs[i]), py(Ys[i])));
                    }
                    using (var pen = new Pen(LineColor, 2.5f))
                    {
                        if (pts.Count > 1) g.DrawLines(pen, pts.ToArray());
                        else if (pts.Count == 1) g.FillEllipse(bLine, pts[0].X - 3, pts[0].Y - 3, 6, 6);
                    }
                }
                else
                {
                    int n = Ys.Count;
                    float slot = plot.Width / n;
                    float barW = Math.Max(2f, slot * 0.7f);
                    int every = Math.Max(1, n / 20);

                    for (int i = 0; i < n; i++)
                    {
                        float h = (float)(Ys[i] / yMax) * plot.Height;
                        float x = plot.Left + i * slot + (slot - barW) / 2;
                        g.FillRectangle(bLine, x, plot.Bottom - h, barW, h);

                        if (i % every == 0 && i < Labels.Count)
                        {
                            var ls = g.MeasureString(Labels[i], fSmall);
                            g.DrawString(Labels[i], fSmall, bText, x + barW / 2 - ls.Width / 2, plot.Bottom + 6);
                        }
                    }
                }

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

    // Gantt chart: one lane per server, service bars, stacked waiting strips, interruption markers, zoom + pan
    internal class SimRunGantt : Control
    {
        private sealed class WaitItem
        {
            public int Id, Priority, Row;
            public double Start, End;
            public bool AfterPreempt;
        }

        private SimulationResult result;
        private SimulationConfig config;
        private readonly List<WaitItem> waits = new List<WaitItem>();
        private int queueRows, hiddenWaits;

        // visible time window (zoom / pan)
        private double maxT = 1, viewT0, viewT1 = 1;
        private bool dragging;
        private int dragX;
        private double dragT0;

        private RectangleF plotRect, btnIn, btnOut, btnReset;
        private readonly List<KeyValuePair<RectangleF, string>> hits = new List<KeyValuePair<RectangleF, string>>();
        private readonly ToolTip tip = new ToolTip();
        private string lastTip = "";
        public string TimeUnit = "min";

        private const double Eps = 1e-9;
        private const double MaxZoom = 400;
        private const int LaneH = 64, TopH = 56, BottomH = 56, LeftW = 124;
        private const int RowH = 17, MaxQueueRows = 10, QueuePadTop = 10, QueuePadBottom = 8;

        private static readonly Color IntColor = Color.FromArgb(214, 69, 65);

        public SimRunGantt()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Height = TopH + LaneH + BottomH;
        }

        public void SetData(SimulationResult r, SimulationConfig c, string unit = "min")
        {
            result = r; config = c; TimeUnit = unit;
            BuildWaits();
            maxT = Math.Max(0.01, r.EndClock) * 1.02;       // small right margin so the last bar is never cut off
            viewT0 = 0; viewT1 = maxT;
            Height = ComputeHeight();
            Invalidate();
        }

        private int ComputeHeight()
        {
            int servers = Math.Max(1, config != null ? config.Servers : 1);
            int q = queueRows > 0 ? QueuePadTop + queueRows * RowH + QueuePadBottom : 0;
            return TopH + 4 + servers * LaneH + q + BottomH;
        }

        // ---------- waiting periods, packed into rows so they never overlap ----------
        private void BuildWaits()
        {
            waits.Clear(); queueRows = 0; hiddenWaits = 0;
            if (result == null || config == null) return;
            bool priority = config.Scheduling == SchedulingMode.Priority;

            var raw = new List<WaitItem>();
            foreach (var cust in result.Customers)
            {
                if (priority && cust.Segments != null && cust.Segments.Count > 0)
                {
                    double t = cust.Arrival;
                    bool after = false;
                    foreach (var sg in cust.Segments)
                    {
                        if (sg.Start > t + Eps)
                            raw.Add(new WaitItem { Id = cust.Id, Priority = cust.Priority, Start = t, End = sg.Start, AfterPreempt = after });
                        t = sg.End;
                        after = true;
                    }
                }
                else if (cust.StartService > cust.Arrival + Eps)
                {
                    raw.Add(new WaitItem { Id = cust.Id, Priority = cust.Priority, Start = cust.Arrival, End = cust.StartService });
                }
            }

            raw.Sort((a, b) => { int k = a.Start.CompareTo(b.Start); return k != 0 ? k : a.Id.CompareTo(b.Id); });

            var rowEnd = new List<double>();
            foreach (var w in raw)
            {
                int row = -1;
                for (int i = 0; i < rowEnd.Count; i++)
                    if (rowEnd[i] <= w.Start + Eps) { row = i; break; }
                if (row < 0) { row = rowEnd.Count; rowEnd.Add(0); }
                rowEnd[row] = w.End;
                w.Row = row;
                if (row < MaxQueueRows) waits.Add(w); else hiddenWaits++;
            }
            queueRows = Math.Min(MaxQueueRows, rowEnd.Count);
        }

        // ---------- zoom / pan ----------
        private double TimeAt(float x)
        {
            return viewT0 + (x - plotRect.Left) / Math.Max(1f, plotRect.Width) * (viewT1 - viewT0);
        }

        private void SetView(double t0, double t1)
        {
            double span = t1 - t0;
            if (t0 < 0) { t0 = 0; t1 = span; }
            if (t1 > maxT) { t1 = maxT; t0 = maxT - span; }
            viewT0 = Math.Max(0, t0);
            viewT1 = Math.Min(maxT, t1);
            Invalidate();
        }

        private void ZoomBy(double factor, double anchor)
        {
            double span = viewT1 - viewT0;
            double ns = Math.Min(maxT, Math.Max(maxT / MaxZoom, span * factor));
            double f = span > 0 ? (anchor - viewT0) / span : 0.5;
            double t0 = anchor - f * ns;
            SetView(t0, t0 + ns);
        }

        private void ResetView() { viewT0 = 0; viewT1 = maxT; Invalidate(); }
        private bool IsZoomed { get { return (viewT1 - viewT0) < maxT - 1e-9; } }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left || result == null) return;
            Focus();
            double mid = (viewT0 + viewT1) / 2;
            if (btnIn.Contains(e.X, e.Y)) { ZoomBy(0.6, mid); return; }
            if (btnOut.Contains(e.X, e.Y)) { ZoomBy(1.0 / 0.6, mid); return; }
            if (btnReset.Contains(e.X, e.Y)) { ResetView(); return; }
            if (plotRect.Contains(e.X, e.Y) && IsZoomed)
            {
                dragging = true; dragX = e.X; dragT0 = viewT0;
                Cursor = Cursors.SizeWE;
                tip.SetToolTip(this, ""); lastTip = "";
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (dragging) { dragging = false; Cursor = Cursors.Default; }
        }

        protected override void OnMouseDoubleClick(MouseEventArgs e)
        {
            base.OnMouseDoubleClick(e);
            if (plotRect.Contains(e.X, e.Y)) ResetView();
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            if ((ModifierKeys & Keys.Control) == Keys.Control && result != null)
            {
                double anchor = plotRect.Contains(e.X, e.Y) ? TimeAt(e.X) : (viewT0 + viewT1) / 2;
                ZoomBy(e.Delta > 0 ? 0.8 : 1.25, anchor);
                return;
            }
            // plain wheel: let the dashboard scroll as usual
            Control p = Parent;
            while (p != null && !(p is ScrollableControl && ((ScrollableControl)p).AutoScroll)) p = p.Parent;
            var sc = p as ScrollableControl;
            if (sc != null)
            {
                Point pos = sc.AutoScrollPosition;
                sc.AutoScrollPosition = new Point(-pos.X, -pos.Y - e.Delta);
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (dragging)
            {
                double span = viewT1 - viewT0;
                double dt = (dragX - e.X) / Math.Max(1.0, (double)plotRect.Width) * span;
                SetView(dragT0 + dt, dragT0 + dt + span);
                return;
            }

            bool onBtn = btnIn.Contains(e.X, e.Y) || btnOut.Contains(e.X, e.Y) || btnReset.Contains(e.X, e.Y);
            Cursor = onBtn ? Cursors.Hand : Cursors.Default;

            string txt = "";
            if (!onBtn)
                for (int i = hits.Count - 1; i >= 0; i--)
                    if (hits[i].Key.Contains(e.X, e.Y)) { txt = hits[i].Value; break; }
            if (txt != lastTip) { lastTip = txt; tip.SetToolTip(this, txt); }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) tip.Dispose();
            base.Dispose(disposing);
        }

        // ---------- helpers ----------
        // maps a time range to x pixels clamped just outside the plot; false when completely off screen
        private static bool XRange(Func<double, float> px, RectangleF plot, double a, double b, out float x1, out float x2)
        {
            x1 = px(a); x2 = px(b);
            if (x2 < plot.Left - 2 || x1 > plot.Right + 2) return false;
            x1 = Math.Max(x1, plot.Left - 20);
            x2 = Math.Min(x2, plot.Right + 20);
            if (x2 - x1 < 2f) x2 = x1 + 2f;
            return true;
        }

        // writes the longest label that fits inside the bar (e.g. "C4 P2", then "C4", then "4")
        private static void DrawFittingLabel(Graphics g, RectangleF r, string[] options, Font f, Brush b, StringFormat sf)
        {
            foreach (var t in options)
            {
                if (string.IsNullOrEmpty(t)) continue;
                float w = g.MeasureString(t, f, PointF.Empty, StringFormat.GenericTypographic).Width;
                if (r.Width >= w + 6) { g.DrawString(t, f, b, r, sf); return; }
            }
        }

        private static string F2(double v) { return v.ToString("0.00", CultureInfo.InvariantCulture); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
            g.Clear(SimUI.Bg);
            hits.Clear();

            var panel = new RectangleF(0.5f, 0.5f, Width - 2, Height - 2);
            using (var bPanel = new SolidBrush(Color.White)) SimRunGfx.Fill(g, bPanel, panel, 10);
            using (var pPanel = new Pen(SimUI.Border)) SimRunGfx.Stroke(g, pPanel, panel, 10);
            if (result == null || config == null) return;

            bool priority = config.Scheduling == SchedulingMode.Priority;
            int servers = Math.Max(1, config.Servers);
            double span = Math.Max(1e-9, viewT1 - viewT0);

            float lanesH = servers * LaneH;
            float queueH = queueRows > 0 ? QueuePadTop + queueRows * RowH + QueuePadBottom : 0;
            var plot = new RectangleF(LeftW, TopH + 4, Math.Max(100, Width - LeftW - 24), lanesH + queueH);
            plotRect = plot;
            float qTop = plot.Top + lanesH;
            Func<double, float> px = t => plot.Left + (float)((t - viewT0) / span) * plot.Width;

            using (var fSmall = new Font("Segoe UI", 8.5f))
            using (var fSmallB = new Font("Segoe UI", 8.5f, FontStyle.Bold))
            using (var fBar = new Font("Segoe UI", 8f, FontStyle.Bold))
            using (var fTiny = new Font("Segoe UI", 7f, FontStyle.Bold))
            using (var fLane = new Font("Segoe UI", 10.5f, FontStyle.Bold))
            using (var fTitle = new Font("Segoe UI", 11f, FontStyle.Bold))
            using (var bText = new SolidBrush(SimUI.Navy))
            using (var bMuted = new SolidBrush(SimUI.Muted))
            using (var bBarText = new SolidBrush(Color.White))
            using (var bWaitText = new SolidBrush(Color.FromArgb(104, 58, 6)))
            using (var bSvc = new SolidBrush(Color.FromArgb(36, 100, 180)))
            using (var bResume = new SolidBrush(Color.FromArgb(21, 155, 131)))
            using (var bWait = new SolidBrush(Color.FromArgb(244, 184, 96)))
            using (var bIdle = new SolidBrush(Color.FromArgb(226, 232, 240)))
            using (var bQueueBg = new SolidBrush(Color.FromArgb(253, 246, 234)))
            using (var bInt = new SolidBrush(IntColor))
            using (var bWhite = new SolidBrush(Color.White))
            using (var gridPen = new Pen(Color.FromArgb(170, Color.White)))
            using (var gridPenQ = new Pen(Color.FromArgb(236, 226, 208)))
            using (var tickPen = new Pen(Color.FromArgb(150, 160, 178)))
            using (var intPen = new Pen(IntColor, 1.6f) { DashStyle = DashStyle.Dash })
            using (var barEdge = new Pen(Color.White, 1.2f))
            using (var sfCenter = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center, FormatFlags = StringFormatFlags.NoWrap })
            using (var sfHint = new StringFormat { Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap })
            {
                // ---------- title + legend ----------
                g.DrawString("Gantt Chart — Service Timeline", fTitle, bText, 18, 8);
                float lx = 18;
                Action<Brush, string> leg = (b, t) =>
                {
                    SimRunGfx.Fill(g, b, new RectangleF(lx, 36, 16, 10), 3);
                    g.DrawString(t, fSmall, bText, lx + 20, 31);
                    lx += 20 + g.MeasureString(t, fSmall).Width + 14;
                };
                leg(bSvc, priority ? "Initial Service" : "Service");
                if (priority) leg(bResume, "Resumed Service");
                leg(bWait, "Waiting Time");
                leg(bIdle, "Idle Time");
                if (priority)
                {
                    g.FillPolygon(bInt, new[] { new PointF(lx, 36), new PointF(lx + 12, 36), new PointF(lx + 6, 46) });
                    g.DrawString("Interrupted", fSmall, bText, lx + 16, 31);
                }

                // zoom buttons (top right)
                btnReset = new RectangleF(Width - 18 - 52, 8, 52, 22);
                btnIn = new RectangleF(btnReset.Left - 6 - 26, 8, 26, 22);
                btnOut = new RectangleF(btnIn.Left - 6 - 26, 8, 26, 22);
                Action<RectangleF, string> btn = (r, t) =>
                {
                    SimRunGfx.Fill(g, bWhite, r, 5);
                    using (var pb = new Pen(SimUI.Border)) SimRunGfx.Stroke(g, pb, r, 5);
                    g.DrawString(t, fSmallB, bText, r, sfCenter);
                };
                btn(btnOut, "−");
                btn(btnIn, "+");
                btn(btnReset, "Reset");

                // ---------- lane backgrounds + server labels ----------
                for (int s = 0; s < servers; s++)
                {
                    float top = plot.Top + s * LaneH;
                    SimRunGfx.Fill(g, bIdle, new RectangleF(plot.Left, top + 3, plot.Width, LaneH - 6), 6);
                    g.DrawString("Server " + (s + 1), fLane, bText, 18, top + LaneH / 2f - 18);
                    if (result.ServerUtilization != null && s < result.ServerUtilization.Length)
                        g.DrawString("Busy " + (result.ServerUtilization[s] * 100).ToString("0.#", CultureInfo.InvariantCulture) + "%",
                            fSmall, bMuted, 18, top + LaneH / 2f + 3);
                }

                // ---------- waiting section background + label ----------
                if (queueRows > 0)
                {
                    SimRunGfx.Fill(g, bQueueBg, new RectangleF(plot.Left, qTop + 3, plot.Width, queueH - 6), 6);
                    g.DrawString("Waiting", fLane, bText, 18, qTop + QueuePadTop - 2);
                    g.DrawString("one strip per wait", fSmall, bMuted, 18, qTop + QueuePadTop + 16);
                }

                // ---------- everything below is clipped to the plot ----------
                g.SetClip(plot);

                // grid
                double step = SimRunGfx.NiceStep(span / Math.Max(2.0, plot.Width / 80.0));
                long k0 = (long)Math.Ceiling(viewT0 / step - 1e-9);
                for (long k = k0; k * step <= viewT1 + 1e-9; k++)
                {
                    float x = px(k * step);
                    g.DrawLine(gridPen, x, plot.Top, x, qTop);
                    if (queueRows > 0) g.DrawLine(gridPenQ, x, qTop, x, plot.Bottom);
                }

                // service bars
                foreach (var cust in result.Customers)
                {
                    var segs = new List<Tuple<int, double, double>>();   // server, start, end
                    if (priority && cust.Segments != null)
                    {
                        foreach (var sg in cust.Segments)
                            if (sg.End > sg.Start + 1e-12) segs.Add(Tuple.Create(sg.Server, sg.Start, sg.End));
                    }
                    else if (cust.Departure > cust.StartService + 1e-12)
                        segs.Add(Tuple.Create(cust.Server, cust.StartService, cust.Departure));
                    if (segs.Count == 0) continue;

                    string info = "Customer " + cust.Id + (priority ? "  (Priority " + cust.Priority + ")" : "") + "\n"
                        + "Arrival " + F2(cust.Arrival) + "   Departure " + F2(cust.Departure) + "\n"
                        + "Wait " + F2(cust.WaitInQueue) + "   Service " + F2(cust.ServiceTime)
                        + (priority ? "   Preemptions " + cust.Preemptions : "");

                    string full = "C" + cust.Id + (priority ? " P" + cust.Priority : "");
                    string[] labels = { full, "C" + cust.Id, cust.Id.ToString(CultureInfo.InvariantCulture) };

                    for (int j = 0; j < segs.Count; j++)
                    {
                        float x1, x2;
                        if (!XRange(px, plot, segs[j].Item2, segs[j].Item3, out x1, out x2)) continue;
                        int lane = Math.Min(servers, Math.Max(1, segs[j].Item1)) - 1;
                        float top = plot.Top + lane * LaneH;
                        var sr = new RectangleF(x1, top + 14, x2 - x1, LaneH - 28);

                        SimRunGfx.Fill(g, (priority && j > 0) ? bResume : bSvc, sr, 5);
                        SimRunGfx.Stroke(g, barEdge, sr, 5);

                        var vis = RectangleF.Intersect(sr, plot);
                        if (vis.Width > 0) DrawFittingLabel(g, vis, labels, fBar, bBarText, sfCenter);

                        string segInfo = info + (segs.Count > 1
                            ? "\nSlice " + (j + 1) + "/" + segs.Count + ":  " + F2(segs[j].Item2) + " → " + F2(segs[j].Item3) + "  (Server " + segs[j].Item1 + ")"
                            : "");
                        hits.Add(new KeyValuePair<RectangleF, string>(vis.Width > 0 ? vis : sr, segInfo));
                    }

                    // interruption markers (red dashed line + triangle) at the end of every non-final slice
                    if (priority)
                    {
                        foreach (var sg in cust.Segments)
                        {
                            if (sg.End <= sg.Start + 1e-12 || sg.End >= cust.Departure - 1e-12) continue;
                            float mx = px(sg.End);
                            if (mx < plot.Left - 6 || mx > plot.Right + 6) continue;
                            int lane = Math.Min(servers, Math.Max(1, sg.Server)) - 1;
                            float top = plot.Top + lane * LaneH;
                            g.DrawLine(intPen, mx, top + 10, mx, top + LaneH - 14);
                            g.FillPolygon(bInt, new[] { new PointF(mx - 5, top + 3), new PointF(mx + 5, top + 3), new PointF(mx, top + 11) });
                        }
                    }
                }

                // waiting strips (stacked rows, never overlapping)
                foreach (var w in waits)
                {
                    float x1, x2;
                    if (!XRange(px, plot, w.Start, w.End, out x1, out x2)) continue;
                    float y = qTop + QueuePadTop + w.Row * RowH;
                    var wr = new RectangleF(x1, y, x2 - x1, RowH - 4);
                    SimRunGfx.Fill(g, bWait, wr, 4);

                    var vis = RectangleF.Intersect(wr, plot);
                    if (vis.Width > 0)
                        DrawFittingLabel(g, vis, new[] { "C" + w.Id, w.Id.ToString(CultureInfo.InvariantCulture) }, fTiny, bWaitText, sfCenter);

                    string wi = "Customer " + w.Id + (priority ? "  (Priority " + w.Priority + ")" : "") + "\n"
                        + (w.AfterPreempt ? "Waiting to resume: " : "Waiting: ") + F2(w.Start) + " → " + F2(w.End)
                        + "   (" + F2(w.End - w.Start) + " " + TimeUnit + ")";
                    hits.Add(new KeyValuePair<RectangleF, string>(vis.Width > 0 ? vis : wr, wi));
                }

                g.ResetClip();

                // ---------- time axis ----------
                for (long k = k0; k * step <= viewT1 + 1e-9; k++)
                {
                    float x = px(k * step);
                    if (x < plot.Left - 1 || x > plot.Right + 1) continue;
                    g.DrawLine(tickPen, x, plot.Bottom + 1, x, plot.Bottom + 5);
                    string lbl = SimRunGfx.Num(k * step);
                    var ls = g.MeasureString(lbl, fSmall);
                    g.DrawString(lbl, fSmall, bText, x - ls.Width / 2, plot.Bottom + 6);
                }
                g.DrawString("Time (" + TimeUnit + ")", fSmallB, bMuted, 18, plot.Bottom + 6);

                // mini scrollbar showing which part of the whole timeline is visible
                if (IsZoomed)
                {
                    var track = new RectangleF(plot.Left, plot.Bottom + 26, plot.Width, 5);
                    SimRunGfx.Fill(g, bIdle, track, 2);
                    float tx = track.Left + (float)(viewT0 / maxT) * track.Width;
                    float tw = Math.Max(8f, (float)((viewT1 - viewT0) / maxT) * track.Width);
                    using (var bThumb = new SolidBrush(SimUI.Royal))
                        SimRunGfx.Fill(g, bThumb, new RectangleF(tx, track.Top, tw, track.Height), 2);
                }

                // footer hint
                string hint = (priority ? "Red ▼ = interrupted by a higher-priority customer.   " : "")
                    + "Hover a bar for details.   Zoom: + / − or Ctrl + wheel.   Pan: drag.   Double-click: reset."
                    + (hiddenWaits > 0 ? "   (" + hiddenWaits + " more waiting strips not drawn)" : "");
                g.DrawString(hint, fSmall, bMuted, new RectangleF(plot.Left, plot.Bottom + 34, plot.Width, 16), sfHint);
            }
        }
    }
}