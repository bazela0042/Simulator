using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace QueueingTheoryCalculator
{
    // ---------------------------------------------------------------
    // Shared helpers (font, time units, number format)
    // ---------------------------------------------------------------
    internal static class Theme
    {
        public static Font F(float size, FontStyle style = FontStyle.Regular)
        {
            return new Font("Segoe UI", size, style);
        }

        public static double Sec(string unit)
        {
            if (unit == "Minutes") return 60;
            if (unit == "Hours") return 3600;
            return 1;
        }

        public static string Num(double v)
        {
            if (double.IsInfinity(v) || double.IsNaN(v)) return "∞";
            if (v != 0 && Math.Abs(v) < 0.0001)
                return v.ToString("E4", CultureInfo.InvariantCulture);
            return v.ToString("F4", CultureInfo.InvariantCulture);
        }
    }

    // ---------------------------------------------------------------
    // Landing page palette (used ONLY by the landing page)
    // ---------------------------------------------------------------
    internal static class LandingPalette
    {
        public static readonly Color Card = ColorTranslator.FromHtml("#FFFFFF");
        public static readonly Color Tint = ColorTranslator.FromHtml("#EAF0F9");
        public static readonly Color Navy = ColorTranslator.FromHtml("#172B55");
        public static readonly Color Royal = ColorTranslator.FromHtml("#2455A4");
        public static readonly Color Hover = ColorTranslator.FromHtml("#1D4890");
        public static readonly Color Gold = ColorTranslator.FromHtml("#D5A83B");
        public static readonly Color Body = ColorTranslator.FromHtml("#33405C"); // dark navy-grey body text
    }

    internal static class LandingGfx
    {
        public static GraphicsPath Round(RectangleF r, float rad)
        {
            float d = rad * 2f;
            var p = new GraphicsPath();
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }
    }

    // ---------------------------------------------------------------
    // Vector icons (no image files needed)
    // ---------------------------------------------------------------
    internal enum LandingGlyph { Pharmacy, Calculator, Dashboard }

    internal class LandingIcon : Control
    {
        private readonly LandingGlyph glyph;

        public LandingIcon(LandingGlyph glyph, int size)
        {
            this.glyph = glyph;
            SetStyle(ControlStyles.SupportsTransparentBackColor |
                     ControlStyles.UserPaint |
                     ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw, true);
            BackColor = Color.Transparent;
            Size = new Size(size, size);
            TabStop = false;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
            float s = Math.Min(Width, Height) - 1f;

            using (var tint = new SolidBrush(LandingPalette.Tint))
                g.FillEllipse(tint, 0, 0, s, s);

            float t = Math.Max(2f, s / 24f);
            using (var pen = new Pen(LandingPalette.Royal, t) { LineJoin = LineJoin.Round })
            using (var fill = new SolidBrush(LandingPalette.Royal))
            using (var gold = new SolidBrush(LandingPalette.Gold))
            {
                if (glyph == LandingGlyph.Pharmacy)
                {
                    float a = s * 0.46f;
                    var sq = new RectangleF((s - a) / 2f, (s - a) / 2f, a, a);
                    using (var p = LandingGfx.Round(sq, a * 0.18f))
                        g.DrawPath(pen, p);

                    float arm = a * 0.18f, len = a * 0.56f, c = s / 2f;
                    g.FillRectangle(fill, c - arm / 2f, c - len / 2f, arm, len);
                    g.FillRectangle(fill, c - len / 2f, c - arm / 2f, len, arm);
                }
                else if (glyph == LandingGlyph.Calculator)
                {
                    float w = s * 0.40f, h = s * 0.50f;
                    var body = new RectangleF((s - w) / 2f, (s - h) / 2f, w, h);
                    using (var p = LandingGfx.Round(body, 3f))
                        g.DrawPath(pen, p);

                    g.FillRectangle(fill, body.X + w * 0.14f, body.Y + h * 0.12f, w * 0.72f, h * 0.18f);

                    float kw = w * 0.18f, kg = w * 0.09f, kh = h * 0.12f, rg = h * 0.06f;
                    float kx = body.X + w * 0.14f, ky = body.Y + h * 0.40f;
                    for (int r = 0; r < 3; r++)
                        for (int c = 0; c < 3; c++)
                            g.FillRectangle(r == 2 && c == 2 ? gold : fill,
                                kx + c * (kw + kg), ky + r * (kh + rg), kw, kh);
                }
                else
                {
                    float bw = s * 0.10f, gap = s * 0.06f;
                    float total = 3 * bw + 2 * gap;
                    float x0 = (s - total) / 2f;
                    float baseY = s * 0.68f;
                    float[] hs = { s * 0.20f, s * 0.36f, s * 0.27f };

                    for (int i = 0; i < 3; i++)
                        g.FillRectangle(i == 1 ? gold : fill,
                            x0 + i * (bw + gap), baseY - hs[i], bw, hs[i]);

                    g.DrawLine(pen, x0 - s * 0.05f, baseY + t, x0 + total + s * 0.05f, baseY + t);
                }
            }
        }
    }

    // ---------------------------------------------------------------
    // White rounded application card with soft shadow
    // ---------------------------------------------------------------
    internal class LandingCard : Panel
    {
        public const int Pad = 10;          // room around the card for the shadow
        private const int Inner = 22;       // inner padding

        private bool hover;
        private readonly LandingIcon icon;
        private readonly Label titleLabel, descLabel;
        private readonly Button action;

        public LandingCard(LandingGlyph glyph, string title, string description, Button button)
        {
            SetStyle(ControlStyles.SupportsTransparentBackColor |
                     ControlStyles.UserPaint |
                     ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw, true);
            BackColor = Color.Transparent;

            icon = new LandingIcon(glyph, 52) { BackColor = LandingPalette.Card };

            titleLabel = new Label
            {
                Text = title,
                Font = Theme.F(15, FontStyle.Bold),
                ForeColor = LandingPalette.Navy,
                BackColor = LandingPalette.Card,
                AutoSize = false,
                TextAlign = ContentAlignment.MiddleLeft
            };

            descLabel = new Label
            {
                Text = description,
                Font = Theme.F(10),
                ForeColor = LandingPalette.Body,
                BackColor = LandingPalette.Card,
                AutoSize = false,
                TextAlign = ContentAlignment.TopLeft
            };

            action = button;

            Controls.AddRange(new Control[] { icon, titleLabel, descLabel, action });

            MouseEnter += (s, e) => UpdateHover();
            MouseLeave += (s, e) => UpdateHover();
            foreach (Control c in Controls)
            {
                c.MouseEnter += (s, e) => UpdateHover();
                c.MouseLeave += (s, e) => UpdateHover();
            }
        }

        private void UpdateHover()
        {
            bool h = ClientRectangle.Contains(PointToClient(Cursor.Position));
            if (h != hover)
            {
                hover = h;
                Invalidate();
            }
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (action == null) return;

            int x = Pad + Inner;
            int w = Math.Max(10, Width - 2 * (Pad + Inner));
            int y = Pad + Inner;

            icon.Location = new Point(x, y);
            y += icon.Height + 12;

            titleLabel.SetBounds(x, y, w, 28);
            y = titleLabel.Bottom + 12;

            descLabel.SetBounds(x, y, w, 56);

            action.SetBounds(x, Height - Pad - Inner - 40, w, 40);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            var vis = new RectangleF(Pad, Pad, Width - 2 * Pad - 1, Height - 2 * Pad - 1);

            // soft shadow
            for (int i = 7; i >= 1; i--)
            {
                var r = vis;
                r.Inflate(i, i);
                r.Offset(0, 2);
                using (var p = LandingGfx.Round(r, 14 + i))
                using (var b = new SolidBrush(Color.FromArgb(hover ? 8 : 5, 8, 18, 40)))
                    g.FillPath(b, p);
            }

            using (var p = LandingGfx.Round(vis, 14))
            {
                using (var b = new SolidBrush(LandingPalette.Card))
                    g.FillPath(b, p);

                using (var pen = hover
                    ? new Pen(LandingPalette.Gold, 1.6f)
                    : new Pen(Color.FromArgb(48, LandingPalette.Navy), 1f))
                    g.DrawPath(pen, p);
            }

            // small gold accent under the title
            using (var gold = new SolidBrush(LandingPalette.Gold))
                g.FillRectangle(gold, titleLabel.Left, titleLabel.Bottom + 3, 28, 3);
        }
    }

    // ---------------------------------------------------------------
    // Group member tile (name + roll number)
    // ---------------------------------------------------------------
    internal class MemberTile : Control
    {
        private readonly string name, roll;
        private readonly Font nameFont = Theme.F(10, FontStyle.Bold);
        private readonly Font rollFont = Theme.F(9);

        public MemberTile(string name, string roll)
        {
            this.name = name;
            this.roll = roll;
            SetStyle(ControlStyles.SupportsTransparentBackColor |
                     ControlStyles.UserPaint |
                     ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw, true);
            BackColor = Color.Transparent;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;

            var r = new RectangleF(0.5f, 0.5f, Width - 2f, Height - 2f);
            using (var p = LandingGfx.Round(r, 10))
            {
                using (var b = new SolidBrush(Color.FromArgb(238, LandingPalette.Card)))
                    g.FillPath(b, p);
                using (var pen = new Pen(Color.FromArgb(60, LandingPalette.Navy), 1f))
                    g.DrawPath(pen, p);
            }

            using (var gold = new SolidBrush(LandingPalette.Gold))
                g.FillRectangle(gold, 10, 14, 3, Height - 28);

            float nh = nameFont.GetHeight(g), rh = rollFont.GetHeight(g);
            float y = (Height - (nh + rh + 2f)) / 2f;

            using (var navy = new SolidBrush(LandingPalette.Navy))
                g.DrawString(name, nameFont, navy, 20, y);
            using (var royal = new SolidBrush(LandingPalette.Royal))
                g.DrawString(roll, rollFont, royal, 20, y + nh + 2f);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                nameFont.Dispose();
                rollFont.Dispose();
            }
            base.Dispose(disposing);
        }
    }

    // ---------------------------------------------------------------
    // Launcher: first screen with 3 options (redesigned landing page)
    // ---------------------------------------------------------------
    public class LauncherForm : Form
    {
        private const int NavH = 64;
        private const int FootH = 38;
        private const int CardGap = 20;
        private const int CardH = 256;
        private const int MemberH = 58;
        private const int MemberGap = 10;

        private static readonly string[][] Members =
        {
            new[] { "Bazela",            "B23110006020" },
            new[] { "Dia Sabawon",       "B23110006024" },
            new[] { "Ifrah Inayet Khan", "B23110006047" },
            new[] { "Mahnoor Tahir Khan","B23110006062" },
            new[] { "Malaika",           "B23110006063" },
            new[] { "Murtaza Ahmed",     "B23110006126" },
            new[] { "Tooba Shafiq",      "B23110006173" },
            new[] { "Touseef Azhar",     "B23110006174" }
        };

        private readonly Panel content;

        private readonly Font titleLarge = Theme.F(34, FontStyle.Bold);
        private readonly Font titleSmall = Theme.F(28, FontStyle.Bold);

        private Image backgroundImage;
        private Bitmap backdrop;

        // navigation + footer (on the form)
        private readonly Label lblAbout, lblHelp, lblFooter;

        // hero / cards / members (on content)
        private readonly Panel heroRule, memberRule;
        private readonly Label lblTitle, lblInstructor, lblMembers;
        private readonly LandingCard[] cards;
        private readonly MemberTile[] tiles;

        public LauncherForm()
        {
            Text = "Queueing Research Studio";
            StartPosition = FormStartPosition.CenterScreen;
            AutoScaleMode = AutoScaleMode.None;
            MinimumSize = new Size(1120, 700);
            WindowState = FormWindowState.Maximized;
            BackColor = LandingPalette.Navy;   // fallback if the image is missing
            ForeColor = Color.White;
            Font = Theme.F(10);
            DoubleBuffered = true;

            LoadBackground();

            // Content block (hero + cards + members), kept centred
            content = new Panel { BackColor = Color.Transparent };

            // ---------- Top navigation ----------
            lblAbout = NavLink("About");
            lblHelp = NavLink("Help");
            lblAbout.Click += (s, e) => ShowAbout();
            lblHelp.Click += (s, e) => ShowHelp();

            // ---------- Footer ----------
            lblFooter = new Label
            {
                Text = "Queueing Theory  \u2022  Better Decision  \u2022  Smarter Systems",
                ForeColor = LandingPalette.Tint,
                BackColor = Color.Transparent,
                Font = Theme.F(9.5f),
                AutoSize = true
            };

            // ---------- Hero ----------
            heroRule = new Panel
            {
                BackColor = LandingPalette.Gold,
                Size = new Size(56, 3)
            };

            lblTitle = new Label
            {
                Text = "DUHS GENERAL PHARMACY SIMULATION",
                ForeColor = Color.White,
                BackColor = Color.Transparent,
                Font = titleLarge,
                AutoSize = true
            };

            lblInstructor = new Label
            {
                Text = "Submitted to: Dr. Shaista Rais",
                ForeColor = LandingPalette.Tint,
                BackColor = Color.Transparent,
                Font = Theme.F(13),
                AutoSize = true
            };

            // ---------- The three options ----------
            Button shell = MakeOpenButton();
            Button calc = MakeOpenButton();
            Button sim = MakeOpenButton();

            shell.Click += (s, e) => OpenHistoricalModule();
            calc.Click += (s, e) => OpenCalculator();
            sim.Click += (s, e) => OpenSimulator();

            cards = new[]
            {
                new LandingCard(LandingGlyph.Pharmacy, "DUHS Pharmacy Queue",
                    "Analyze pharmacy queue operations at DUHS Hospital.", shell),
                new LandingCard(LandingGlyph.Calculator, "Queueing Calculator",
                    "Calculate queueing performance metrics using analytical models.", calc),
                new LandingCard(LandingGlyph.Dashboard, "Simulator",
                    "Run discrete-event queueing simulations.", sim)
            };

            // ---------- Group members ----------
            lblMembers = new Label
            {
                Text = "GROUP MEMBERS",
                ForeColor = Color.White,
                BackColor = Color.Transparent,
                Font = Theme.F(11, FontStyle.Bold),
                AutoSize = true
            };

            memberRule = new Panel
            {
                BackColor = LandingPalette.Gold,
                Size = new Size(40, 3)
            };

            tiles = new MemberTile[Members.Length];
            for (int i = 0; i < Members.Length; i++)
                tiles[i] = new MemberTile(Members[i][0], Members[i][1]);

            content.Controls.AddRange(new Control[] { heroRule, lblTitle, lblInstructor });
            content.Controls.AddRange(cards);
            content.Controls.Add(lblMembers);
            content.Controls.Add(memberRule);
            content.Controls.AddRange(tiles);

            Controls.Add(content);
            Controls.AddRange(new Control[] { lblAbout, lblHelp, lblFooter });

            Resize += (s, e) => CenterContent();
            Load += (s, e) => CenterContent();
            CenterContent();
        }

        // ---------------------------------------------------------------
        // Layout (keeps the original CenterContent entry point)
        // ---------------------------------------------------------------
        private void CenterContent()
        {
            int cw = ClientSize.Width, ch = ClientSize.Height;
            if (cw <= 0 || ch <= 0) return;

            RebuildBackdrop(cw, ch);

            // navigation
            lblHelp.Location = new Point(cw - 32 - lblHelp.Width, (NavH - lblHelp.Height) / 2);
            lblAbout.Location = new Point(lblHelp.Left - 28 - lblAbout.Width, lblHelp.Top);

            // footer
            lblFooter.Location = new Point((cw - lblFooter.Width) / 2,
                ch - FootH + (FootH - lblFooter.Height) / 2);

            content.SetBounds(0, NavH, cw, Math.Max(0, ch - NavH - FootH));
            LayoutContent();
            Invalidate(true);
        }

        private void LayoutContent()
        {
            int cw = content.Width, chh = content.Height;
            int availW = Math.Min(1160, cw - 48);

            Font wantedTitle = cw >= 1400 ? titleLarge : titleSmall;
            if (lblTitle.Font != wantedTitle) lblTitle.Font = wantedTitle;

            int cardW = Math.Min(380, (availW - 2 * CardGap) / 3);

            int memCols = (tiles.Length <= 7 && availW >= 7 * 140 + 6 * MemberGap) ? 7 : 4;
            int memW = Math.Min(170, (availW - MemberGap * (memCols - 1)) / memCols);
            int memRows = (tiles.Length + memCols - 1) / memCols;
            int memBlockH = memRows * MemberH + (memRows - 1) * MemberGap;

            int heroH = 3 + 14 + lblTitle.Height + 6 + lblInstructor.Height;
            int headingH = lblMembers.Height + 4 + 3 + 12;
            int vgap = 28;
            int total = heroH + vgap + CardH + vgap + headingH + memBlockH;
            if (total > chh - 12) { vgap = 14; total = heroH + vgap + CardH + vgap + headingH + memBlockH; }

            int y = Math.Max(6, (chh - total) / 2);

            // hero
            heroRule.Location = new Point((cw - heroRule.Width) / 2, y);
            y += 3 + 14;
            lblTitle.Location = new Point((cw - lblTitle.Width) / 2, y);
            y += lblTitle.Height + 6;
            lblInstructor.Location = new Point((cw - lblInstructor.Width) / 2, y);
            y += lblInstructor.Height + vgap;

            // cards
            int rowW = 3 * cardW + 2 * CardGap;
            int x0 = (cw - rowW) / 2;
            for (int i = 0; i < cards.Length; i++)
            {
                cards[i].SetBounds(x0 + i * (cardW + CardGap) - LandingCard.Pad,
                    y - LandingCard.Pad,
                    cardW + 2 * LandingCard.Pad,
                    CardH + 2 * LandingCard.Pad);
            }
            y += CardH + vgap;

            // members heading
            lblMembers.Location = new Point((cw - lblMembers.Width) / 2, y);
            y += lblMembers.Height + 4;
            memberRule.Location = new Point((cw - memberRule.Width) / 2, y);
            y += 3 + 12;

            for (int i = 0; i < tiles.Length; i++)
            {
                int row = i / memCols, col = i % memCols;
                int inRow = Math.Min(memCols, tiles.Length - row * memCols);
                int w = inRow * memW + (inRow - 1) * MemberGap;
                int xs = (cw - w) / 2;
                tiles[i].SetBounds(xs + col * (memW + MemberGap),
                    y + row * (MemberH + MemberGap), memW, MemberH);
            }
        }

        // ---------------------------------------------------------------
        // Background: Assets\campus.png + navy overlay (pre-rendered)
        // ---------------------------------------------------------------
        private void LoadBackground()
        {
            try
            {
                string path = FindAsset("campus.png");
                if (path == null) return;

                using (var ms = new MemoryStream(File.ReadAllBytes(path)))
                using (var img = Image.FromStream(ms))
                    backgroundImage = new Bitmap(img);
            }
            catch
            {
                backgroundImage = null; // falls back to plain navy
            }
        }

        private static string FindAsset(string file)
        {
            string[] starts = { AppContext.BaseDirectory, Directory.GetCurrentDirectory() };
            foreach (string start in starts)
            {
                var dir = new DirectoryInfo(start);
                for (int i = 0; i < 7 && dir != null; i++, dir = dir.Parent)
                {
                    string p = Path.Combine(dir.FullName, "Assets", file);
                    if (File.Exists(p)) return p;
                }
            }
            return null;
        }

        private void RebuildBackdrop(int w, int h)
        {
            var bmp = new Bitmap(w, h);
            using (var g = Graphics.FromImage(bmp))
            {
                g.Clear(LandingPalette.Navy);

                if (backgroundImage != null)
                {
                    // "Zoom": cover the whole page, keep aspect ratio
                    float scale = Math.Max((float)w / backgroundImage.Width,
                                           (float)h / backgroundImage.Height);
                    float dw = backgroundImage.Width * scale;
                    float dh = backgroundImage.Height * scale;
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                    g.DrawImage(backgroundImage, (w - dw) / 2f, (h - dh) / 2f, dw, dh);

                    // subtle navy overlay (photo stays visible)
                    using (var ov = new SolidBrush(Color.FromArgb(120, LandingPalette.Navy)))
                        g.FillRectangle(ov, 0, 0, w, h);
                }

                // slim footer
                using (var foot = new SolidBrush(Color.FromArgb(215, LandingPalette.Navy)))
                    g.FillRectangle(foot, 0, h - FootH, w, FootH);
                using (var line = new SolidBrush(Color.FromArgb(120, LandingPalette.Gold)))
                    g.FillRectangle(line, 0, h - FootH, w, 1);
            }

            var old = backdrop;
            backdrop = bmp;
            if (old != null) old.Dispose();
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            if (backdrop == null)
            {
                base.OnPaintBackground(e);
                return;
            }
            e.Graphics.DrawImage(backdrop, 0, 0, backdrop.Width, backdrop.Height);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (backdrop != null) backdrop.Dispose();
                if (backgroundImage != null) backgroundImage.Dispose();
                titleLarge.Dispose();
                titleSmall.Dispose();
            }
            base.Dispose(disposing);
        }

        // ---------------------------------------------------------------
        // Navigation links (About / Help)
        // ---------------------------------------------------------------
        private Label NavLink(string text)
        {
            var l = new Label
            {
                Text = text,
                ForeColor = Color.White,
                BackColor = Color.Transparent,
                Font = Theme.F(11),
                AutoSize = true,
                Cursor = Cursors.Hand
            };
            l.MouseEnter += (s, e) => l.ForeColor = LandingPalette.Gold;
            l.MouseLeave += (s, e) => l.ForeColor = Color.White;
            return l;
        }

        private void ShowAbout()
        {
            var sb = new StringBuilder();
            sb.AppendLine("Queueing Research Studio");
            sb.AppendLine();
            sb.AppendLine("DUHS General Pharmacy Simulation");
            sb.AppendLine("Course: Queueing Theory");
            sb.AppendLine("Submitted to: Dr. Shaista Rais");
            sb.AppendLine();
            sb.AppendLine("Group Members:");
            foreach (var m in Members)
                sb.AppendLine(m[0] + " \u2014 " + m[1]);

            MessageBox.Show(this, sb.ToString(), "About",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void ShowHelp()
        {
            MessageBox.Show(this,
                "DUHS Pharmacy Queue: analyze pharmacy queue operations at DUHS Hospital." + Environment.NewLine + Environment.NewLine +
                "Queueing Calculator: calculate queueing performance metrics using analytical models." + Environment.NewLine + Environment.NewLine +
                "Simulator: run discrete-event queueing simulations." + Environment.NewLine + Environment.NewLine +
                "Click \"Open Tool\" on a card to begin. Closing a tool brings you back to this page.",
                "Help", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private Button MakeOpenButton()
        {
            var b = new Button
            {
                Text = "Open Tool",
                Width = 200,
                Height = 40,
                FlatStyle = FlatStyle.Flat,
                BackColor = LandingPalette.Royal,
                ForeColor = Color.White,
                Font = Theme.F(11, FontStyle.Bold),
                Cursor = Cursors.Hand
            };

            b.FlatAppearance.BorderSize = 0;
            b.FlatAppearance.MouseOverBackColor = LandingPalette.Hover;
            b.FlatAppearance.MouseDownBackColor = LandingPalette.Navy;

            return b;
        }

        private void OpenHistoricalModule()
        {
            var historical = new HistoricalModule.HistoricalForm();
            historical.FormClosed += (s, e) => Show();
            Hide();
            historical.Show();
        }

        private void OpenSimulator()
        {
            var sim = new SimulatorForm();
            sim.FormClosed += (s, e) => Show();
            Hide();
            sim.Show();
        }

        private void OpenCalculator()
        {
            var calc = new QueueCalculatorForm();
            calc.FormClosed += (s, e) => Show();
            Hide();
            calc.Show();
        }
    }
}