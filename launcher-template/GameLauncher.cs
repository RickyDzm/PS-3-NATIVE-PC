using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;
using System.Windows.Forms;

namespace Ps3NativeLauncher
{
    internal sealed class GameManifest
    {
        public string title { get; set; }
        public string serial { get; set; }
        public string runner { get; set; }
        public string launcher { get; set; }
        public string gameDir { get; set; }
        public string memcardDir { get; set; }
        public string defaultDisc { get; set; }
        public string biosMode { get; set; }
        public bool defaultWidescreen { get; set; }
        public bool defaultFullscreen { get; set; }
        public int defaultScale { get; set; }
        public bool defaultPgxp { get; set; }
        public bool defaultFastCd { get; set; }
        public string defaultFilter { get; set; }
        public string defaultBackend { get; set; }
        public string defaultController { get; set; }
    }

    internal sealed class UserSettings
    {
        public string discPath { get; set; }
        public bool widescreen { get; set; }
        public bool fullscreen { get; set; }
        public int scale { get; set; }
        public bool pgxp { get; set; }
        public bool fastCd { get; set; }
        public bool audioEnabled { get; set; }
        public string filter { get; set; }
        public string backend { get; set; }
        public string controller { get; set; }
        public string biosMode { get; set; }
        public string fpsMode { get; set; }
        public string language { get; set; }
    }

    internal sealed class GameVisualTheme
    {
        public Color AccentA;
        public Color AccentB;
        public Color Heading;
        public Color Bg;
        public Color Card;
        public Color Input;
        public Color Border;
        public string TitleFont;
        public float BtnRadius;
        public bool IsPill;
        public string Initials;
    }

    internal static class LTheme
    {
        public static Color Bg = Color.FromArgb(11, 15, 26);
        public static Color Card = Color.FromArgb(18, 24, 40);
        public static Color Input = Color.FromArgb(24, 31, 50);
        public static Color InputHover = Color.FromArgb(32, 41, 66);
        public static Color Border = Color.FromArgb(39, 50, 76);
        public static Color BorderLight = Color.FromArgb(74, 96, 140);
        public static readonly Color Text = Color.FromArgb(240, 244, 250);
        public static readonly Color Muted = Color.FromArgb(152, 164, 188);
        public static Color Gold = Color.FromArgb(245, 196, 81);
        public static readonly Color Ok = Color.FromArgb(62, 224, 146);
        public static readonly Color Warn = Color.FromArgb(251, 191, 36);

        private static Color Blend(Color baseC, Color tint, float amount)
        {
            return Color.FromArgb(
                (int)(baseC.R + (tint.R - baseC.R) * amount),
                (int)(baseC.G + (tint.G - baseC.G) * amount),
                (int)(baseC.B + (tint.B - baseC.B) * amount));
        }

        public static GameVisualTheme BuildTheme(string title, string serial)
        {
            Color a, b; string init;
            LookupColors(title, serial, out a, out b, out init);
            string t = (title ?? "").ToLowerInvariant();
            string s = (serial ?? "").ToUpperInvariant();

            string font = "Segoe UI";
            float rad = 10f;
            bool pill = true;
            Color heading = Blend(a, Color.White, 0.35f);

            if (t.Contains("bakusou") || s.Contains("01489") || t.Contains("digimon") || t.Contains("pepsiman") || t.Contains("scooby") || t.Contains("crash bandicoot 2"))
            { font = "Bahnschrift"; rad = 5f; pill = false; }
            else if (t.Contains("harvest moon") || t.Contains("mickey") || t.Contains("dalmatians"))
            { font = "Georgia"; rad = 10f; pill = true; }
            else if (t.Contains("pac-man"))
            { font = "Bahnschrift"; rad = 10f; pill = true; }
            else
            { font = "Trebuchet MS"; rad = 9f; pill = true; }

            if (t.Contains("chicken") || t.Contains("crash bandicoot") || t.Contains("sheep raider") || t.Contains("toy story") || t.Contains("bugs bunny"))
                heading = Color.FromArgb(252, 211, 77); // warm gold accent fitting adventure games
            else if (t.Contains("harvest moon"))
                heading = Color.FromArgb(253, 230, 138);
            else if (t.Contains("tomba"))
                heading = Color.FromArgb(249, 168, 212);
            else if (t.Contains("pepsiman") || t.Contains("bakusou") || t.Contains("digimon"))
                heading = Color.FromArgb(96, 196, 255);
            else if (t.Contains("scooby") || t.Contains("hugo"))
                heading = Color.FromArgb(110, 231, 183);
            else if (t.Contains("lilo"))
                heading = Color.FromArgb(103, 232, 249);
            else if (t.Contains("bug's life"))
                heading = Color.FromArgb(190, 242, 100);
            else if (t.Contains("dalmatians") || t.Contains("mickey"))
                heading = Color.FromArgb(252, 165, 165);

            Color bg = Blend(Color.FromArgb(10, 13, 22), a, 0.06f);
            Color card = Blend(Color.FromArgb(17, 22, 36), a, 0.07f);
            Color inp = Blend(Color.FromArgb(23, 30, 46), b, 0.06f);
            Color bdr = Blend(Color.FromArgb(40, 50, 74), a, 0.16f);

            // Apply globally to LTheme statics so every custom control inherits the game's theme!
            Bg = bg; Card = card; Input = inp; InputHover = Blend(inp, a, 0.18f);
            Border = bdr; BorderLight = Blend(bdr, a, 0.40f); Gold = heading;

            return new GameVisualTheme
            {
                AccentA = a, AccentB = b, Heading = heading,
                Bg = bg, Card = card, Input = inp, Border = bdr,
                TitleFont = font, BtnRadius = rad, IsPill = pill, Initials = init
            };
        }

        public static GraphicsPath Pill(RectangleF r) { return RoundRect(r, Math.Min(r.Width, r.Height) / 2f); }
        public static GraphicsPath RoundRect(RectangleF r, float radius)
        {
            var p = new GraphicsPath();
            float d = radius * 2f;
            if (d > r.Width) d = r.Width;
            if (d > r.Height) d = r.Height;
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        public static void LookupColors(string title, string serial, out Color a, out Color b, out string initials)
        {
            string t = (title ?? "").ToLowerInvariant();
            string s = (serial ?? "").ToUpperInvariant();
            if (t.Contains("bakusou") || s.Contains("01489")) { a = Color.FromArgb(30, 144, 255); b = Color.FromArgb(255, 82, 82); initials = "BK"; return; }
            if (t.Contains("lost in time") || s.Contains("00838")) { a = Color.FromArgb(255, 138, 0); b = Color.FromArgb(90, 168, 255); initials = "BB"; return; }
            if (t.Contains("time busters") || s.Contains("01144")) { a = Color.FromArgb(255, 108, 40); b = Color.FromArgb(148, 86, 255); initials = "BT"; return; }
            if (t.Contains("chicken run") || s.Contains("01304")) { a = Color.FromArgb(238, 174, 38); b = Color.FromArgb(228, 92, 48); initials = "CR"; return; }
            if (t.Contains("crash bandicoot 2") || s.Contains("94154")) { a = Color.FromArgb(255, 118, 24); b = Color.FromArgb(62, 168, 245); initials = "C2"; return; }
            if (t.Contains("warped") || s.Contains("94244")) { a = Color.FromArgb(245, 92, 34); b = Color.FromArgb(252, 198, 48); initials = "C3"; return; }
            if (t.Contains("crash bash") || s.Contains("94570")) { a = Color.FromArgb(250, 148, 22); b = Color.FromArgb(196, 62, 232); initials = "CB"; return; }
            if (t.Contains("crash bandicoot") || s.Contains("94900")) { a = Color.FromArgb(255, 106, 24); b = Color.FromArgb(72, 214, 118); initials = "C1"; return; }
            if (t.Contains("digimon") || s.Contains("01404")) { a = Color.FromArgb(255, 128, 0); b = Color.FromArgb(46, 178, 255); initials = "DG"; return; }
            if (t.Contains("bug's life") || s.Contains("94288")) { a = Color.FromArgb(52, 206, 98); b = Color.FromArgb(164, 218, 56); initials = "BL"; return; }
            if (t.Contains("toy story") || s.Contains("00893")) { a = Color.FromArgb(46, 162, 255); b = Color.FromArgb(250, 204, 48); initials = "TS"; return; }
            if (t.Contains("102 dalmatians") || s.Contains("01152")) { a = Color.FromArgb(236, 72, 92); b = Color.FromArgb(164, 178, 204); initials = "102"; return; }
            if (t.Contains("donald duck") || s.Contains("01242")) { a = Color.FromArgb(36, 144, 255); b = Color.FromArgb(255, 196, 48); initials = "DD"; return; }
            if (t.Contains("lilo") || s.Contains("94646")) { a = Color.FromArgb(0, 184, 244); b = Color.FromArgb(255, 96, 128); initials = "LS"; return; }
            if (t.Contains("harvest moon") || s.Contains("01115")) { a = Color.FromArgb(66, 204, 118); b = Color.FromArgb(245, 192, 66); initials = "HM"; return; }
            if (t.Contains("hugo") || s.Contains("01805")) { a = Color.FromArgb(56, 194, 128); b = Color.FromArgb(118, 134, 255); initials = "H2"; return; }
            if (t.Contains("sheep raider") || s.Contains("01369")) { a = Color.FromArgb(232, 164, 46); b = Color.FromArgb(98, 188, 92); initials = "SR"; return; }
            if (t.Contains("mickey") || s.Contains("00163")) { a = Color.FromArgb(238, 68, 68); b = Color.FromArgb(252, 196, 56); initials = "MK"; return; }
            if (t.Contains("pac-man") || s.Contains("00439")) { a = Color.FromArgb(255, 204, 24); b = Color.FromArgb(255, 112, 32); initials = "PM"; return; }
            if (t.Contains("pepsiman") || s.Contains("01762")) { a = Color.FromArgb(24, 124, 255); b = Color.FromArgb(240, 62, 74); initials = "PS"; return; }
            if (t.Contains("scooby") || s.Contains("01396")) { a = Color.FromArgb(46, 212, 152); b = Color.FromArgb(132, 108, 255); initials = "SD"; return; }
            if (t.Contains("tomba! 2") || s.Contains("94454")) { a = Color.FromArgb(255, 82, 148); b = Color.FromArgb(52, 192, 248); initials = "T2"; return; }
            if (t.Contains("tomba") || s.Contains("94236")) { a = Color.FromArgb(255, 68, 142); b = Color.FromArgb(255, 174, 48); initials = "T1"; return; }
            a = Color.FromArgb(68, 148, 255); b = Color.FromArgb(245, 196, 81);
            initials = title.Length >= 2 ? title.Substring(0, 2).ToUpperInvariant() : "PS";
        }
    }

    internal sealed class LPillBtn : Control
    {
        public Color FillA = LTheme.Input;
        public Color FillB = LTheme.Input;
        public Color BorderColor = LTheme.Border;
        public bool ShowBorder = true;
        public bool IsPill = true;
        public float Radius = 10f;
        private bool _hover, _down;

        public LPillBtn()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw | ControlStyles.UserPaint | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            ForeColor = LTheme.Text;
            Font = new Font("Segoe UI", 8.8f, FontStyle.Bold);
            Cursor = Cursors.Hand;
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; _down = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { _down = true; Invalidate(); base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { _down = false; Invalidate(); base.OnMouseUp(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            var r = new RectangleF(0.5f, 0.5f, Width - 2f, Height - 2f);
            Color cA = _down ? ControlPaint.Dark(FillA, 0.1f) : (_hover ? ControlPaint.Light(FillA, 0.13f) : FillA);
            Color cB = _down ? ControlPaint.Dark(FillB, 0.1f) : (_hover ? ControlPaint.Light(FillB, 0.13f) : FillB);
            using (var path = IsPill ? LTheme.Pill(r) : LTheme.RoundRect(r, Radius))
            using (var lg = new LinearGradientBrush(r, cA, cB, 0f))
            {
                g.FillPath(lg, path);
                if (ShowBorder)
                    using (var pen = new Pen(_hover ? LTheme.BorderLight : BorderColor, 1f))
                        g.DrawPath(pen, path);
            }
            using (var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            using (var tb = new SolidBrush(ForeColor))
                g.DrawString(Text, Font, tb, r, sf);
        }
    }

    internal sealed class LDropdown : Control
    {
        public readonly List<string> Items = new List<string>();
        public Color AccentColor = Color.FromArgb(68, 148, 255);
        private int _selectedIndex;
        private bool _hover;
        public event EventHandler SelectedIndexChanged;

        public int SelectedIndex
        {
            get { return _selectedIndex; }
            set { if (value >= 0 && value < Items.Count) { _selectedIndex = value; Invalidate(); if (SelectedIndexChanged != null) SelectedIndexChanged(this, EventArgs.Empty); } }
        }
        public string SelectedText { get { return (_selectedIndex >= 0 && _selectedIndex < Items.Count) ? Items[_selectedIndex] : ""; } }

        public LDropdown()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw | ControlStyles.UserPaint | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Font = new Font("Segoe UI", 9.0f);
            Size = new Size(216, 30);
            Cursor = Cursors.Hand;
        }

        public void SelectByContains(string needle)
        {
            for (int i = 0; i < Items.Count; i++)
                if (Items[i].IndexOf(needle, StringComparison.OrdinalIgnoreCase) >= 0) { _selectedIndex = i; Invalidate(); return; }
            _selectedIndex = 0;
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnClick(EventArgs e)
        {
            var menu = new ContextMenuStrip { BackColor = LTheme.Card, ForeColor = LTheme.Text, ShowImageMargin = false, Font = Font };
            for (int i = 0; i < Items.Count; i++)
            {
                int idx = i;
                var mi = new ToolStripMenuItem(Items[i])
                {
                    BackColor = idx == _selectedIndex ? LTheme.InputHover : LTheme.Card,
                    ForeColor = idx == _selectedIndex ? AccentColor : LTheme.Text
                };
                mi.Click += (s, ev) => { SelectedIndex = idx; };
                menu.Items.Add(mi);
            }
            menu.Show(this, new Point(0, Height + 2));
            base.OnClick(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            var r = new RectangleF(0.5f, 0.5f, Width - 2f, Height - 2f);
            using (var path = LTheme.RoundRect(r, 6f))
            using (var br = new SolidBrush(_hover ? LTheme.InputHover : LTheme.Input))
            using (var pen = new Pen(_hover ? AccentColor : LTheme.Border, 1f))
            {
                g.FillPath(br, path);
                g.DrawPath(pen, path);
            }
            using (var br = new SolidBrush(LTheme.Text))
            using (var sf = new StringFormat { LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter })
                g.DrawString(SelectedText, Font, br, new RectangleF(10, 0, Width - 30, Height), sf);
            using (var pen = new Pen(LTheme.Muted, 1.5f))
            {
                int cx = Width - 16, cy = Height / 2;
                g.DrawLines(pen, new Point[] { new Point(cx - 4, cy - 2), new Point(cx, cy + 2), new Point(cx + 4, cy - 2) });
            }
        }
    }

    internal sealed class LCheck : Control
    {
        public Color AccentColor = Color.FromArgb(68, 148, 255);
        private bool _checked;
        public event EventHandler CheckedChanged;
        public bool Checked
        {
            get { return _checked; }
            set { if (_checked != value) { _checked = value; Invalidate(); if (CheckedChanged != null) CheckedChanged(this, EventArgs.Empty); } }
        }

        public LCheck()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw | ControlStyles.UserPaint | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Font = new Font("Segoe UI", 8.8f);
            ForeColor = LTheme.Text;
            Size = new Size(165, 24);
            Cursor = Cursors.Hand;
        }

        protected override void OnClick(EventArgs e) { Checked = !Checked; base.OnClick(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            var box = new RectangleF(1f, 4f, 16f, 16f);
            using (var path = LTheme.RoundRect(box, 4f))
            using (var br = new SolidBrush(_checked ? AccentColor : LTheme.Input))
            using (var pen = new Pen(_checked ? AccentColor : LTheme.BorderLight, 1.2f))
            {
                g.FillPath(br, path);
                g.DrawPath(pen, path);
            }
            if (_checked)
            {
                using (var pen = new Pen(Color.White, 2f))
                    g.DrawLines(pen, new PointF[] { new PointF(4.5f, 12f), new PointF(7.5f, 15.2f), new PointF(13.2f, 8.8f) });
            }
            using (var br = new SolidBrush(ForeColor))
            using (var sf = new StringFormat { LineAlignment = StringAlignment.Center })
                g.DrawString(Text, Font, br, new RectangleF(24, 0, Width - 26, Height), sf);
        }
    }

    internal sealed class DeviceCard : Panel
    {
        private readonly string _kind, _title, _sub;
        private readonly bool _ready;
        public DeviceCard(string kind, string title, string sub, bool ready)
        {
            _kind = kind; _title = title; _sub = sub; _ready = ready;
            Size = new Size(134, 48);
            BackColor = Color.Transparent;
            DoubleBuffered = true;
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            Color accent = _ready ? LTheme.Ok : Color.FromArgb(90, 106, 134);
            using (var path = LTheme.RoundRect(new RectangleF(0.5f, 0.5f, Width - 2f, Height - 2f), 10f))
            using (var bg = new SolidBrush(_ready ? Color.FromArgb(190, 14, 44, 38) : Color.FromArgb(180, 18, 24, 38)))
            using (var pen = new Pen(_ready ? LTheme.Ok : LTheme.Border, 1.3f))
            {
                g.FillPath(bg, path);
                g.DrawPath(pen, path);
            }
            // Minimal crisp vector icon
            using (var pen = new Pen(_ready ? LTheme.Ok : LTheme.Muted, 1.5f))
            {
                if (_kind == "kbd")
                {
                    g.DrawRectangle(pen, 12, 16, 26, 16);
                    g.DrawLine(pen, 16, 21, 34, 21);
                    g.DrawLine(pen, 16, 27, 34, 27);
                }
                else if (_kind == "mouse")
                {
                    g.DrawArc(pen, 15, 11, 20, 26, 0, 360);
                    g.DrawLine(pen, 25, 11, 25, 22);
                }
                else
                {
                    g.DrawArc(pen, 12, 16, 28, 16, 0, 360);
                    g.DrawLine(pen, 18, 24, 24, 24);
                    g.DrawLine(pen, 21, 21, 21, 27);
                    g.FillEllipse(_ready ? Brushes.LightGreen : Brushes.Gray, 30, 22, 4, 4);
                }
            }
            using (var fT = new Font("Segoe UI", 8.4f, FontStyle.Bold))
            using (var bT = new SolidBrush(Color.White))
                g.DrawString(_title, fT, bT, 46, 10);
            using (var fS = new Font("Segoe UI", 7.6f))
            using (var bS = new SolidBrush(_ready ? LTheme.Ok : LTheme.Muted))
                g.DrawString(_sub, fS, bS, 46, 27);
            using (var dot = new SolidBrush(accent))
                g.FillEllipse(dot, Width - 16, 9, 8, 8);
        }
    }

    internal static class Ps3DiscInspector
    {
        public static string NormalizeSerial(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            var sb = new StringBuilder();
            foreach (char ch in s.ToUpperInvariant()) if (char.IsLetterOrDigit(ch)) sb.Append(ch);
            return sb.ToString();
        }
        private static string ResolveCueBin(string cuePath)
        {
            try
            {
                string dir = Path.GetDirectoryName(cuePath) ?? "";
                foreach (string line in File.ReadAllLines(cuePath))
                {
                    var m = Regex.Match(line, "FILE\\s+\"([^\"]+)\"", RegexOptions.IgnoreCase);
                    if (m.Success) { string p = Path.Combine(dir, m.Groups[1].Value); if (File.Exists(p)) return p; }
                }
                string sib = Path.ChangeExtension(cuePath, ".bin");
                if (File.Exists(sib)) return sib;
            }
            catch { }
            return cuePath;
        }
        public static string CheckEbootState(string ebootPath)
        {
            try
            {
                if (!File.Exists(ebootPath)) return "missing";
                byte[] hdr = new byte[4];
                using (var fs = new FileStream(ebootPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                    if (fs.Read(hdr, 0, 4) < 4) return "unknown";
                if (hdr[0] == 0x7F && hdr[1] == (byte)'E' && hdr[2] == (byte)'L' && hdr[3] == (byte)'F') return "ELF";
                if (hdr[0] == (byte)'S' && hdr[1] == (byte)'C' && hdr[2] == (byte)'E' && hdr[3] == 0x00) return "SELF";
                return "other";
            }
            catch { return "unknown"; }
        }
        private static string TryReadParamSfoTitleId(string sfoPath)
        {
            try
            {
                if (!File.Exists(sfoPath)) return null;
                byte[] data = File.ReadAllBytes(sfoPath);
                if (data.Length < 20 || data[0] != 0x00 || data[1] != 0x50 || data[2] != 0x53 || data[3] != 0x46) return null;
                uint keyTable = BitConverter.ToUInt32(data, 8);
                uint dataTable = BitConverter.ToUInt32(data, 12);
                uint count = BitConverter.ToUInt32(data, 16);
                if (count > 512) return null;
                for (uint i = 0; i < count; i++)
                {
                    int off = 20 + (int)(i * 16);
                    if (off + 16 > data.Length) break;
                    ushort keyOff = BitConverter.ToUInt16(data, off);
                    ushort fmt = BitConverter.ToUInt16(data, off + 2);
                    uint len = BitConverter.ToUInt32(data, off + 4);
                    uint valOff = BitConverter.ToUInt32(data, off + 12);
                    int ks = (int)keyTable + keyOff;
                    if (ks < 0 || ks >= data.Length) continue;
                    int ke = ks;
                    while (ke < data.Length && data[ke] != 0) ke++;
                    string key = Encoding.UTF8.GetString(data, ks, ke - ks);
                    if (key == "TITLE_ID" && (fmt == 0x0204 || fmt == 0x0004))
                    {
                        int vs = (int)dataTable + (int)valOff;
                        if (vs < 0 || vs >= data.Length) continue;
                        int vl = (int)Math.Min(len, (uint)(data.Length - vs));
                        return Encoding.UTF8.GetString(data, vs, vl).TrimEnd('\0').Trim();
                    }
                }
            }
            catch { }
            return null;
        }
        public static string TryReadSerial(string discPath)
        {
            if (string.IsNullOrEmpty(discPath)) return null;
            // 1. PS3 folder / PARAM.SFO
            try
            {
                if (Directory.Exists(discPath))
                {
                    string[] cands = {
                        Path.Combine(discPath, "PARAM.SFO"),
                        Path.Combine(discPath, "PS3_GAME", "PARAM.SFO")
                    };
                    foreach (var c in cands)
                    {
                        string tid = TryReadParamSfoTitleId(c);
                        if (!string.IsNullOrEmpty(tid)) return tid;
                    }
                }
                else if (File.Exists(discPath) && Path.GetFileName(discPath).Equals("PARAM.SFO", StringComparison.OrdinalIgnoreCase))
                {
                    string tid = TryReadParamSfoTitleId(discPath);
                    if (!string.IsNullOrEmpty(tid)) return tid;
                }
                // 2. Title ID in file/folder name (BLUS/BLES/BLJM/BCUS/BCES/NPUB/NPEB/etc.)
                var fnMatch = Regex.Match(Path.GetFileName(discPath), @"\b([BN][CL][EUJA][SCBSM]\d{5})\b", RegexOptions.IgnoreCase);
                if (fnMatch.Success) return fnMatch.Groups[1].Value.ToUpperInvariant();
            }
            catch { }
            if (!File.Exists(discPath)) return null;
            string dataPath = discPath.EndsWith(".cue", StringComparison.OrdinalIgnoreCase) ? ResolveCueBin(discPath) : discPath;
            if (!File.Exists(dataPath)) return null;
            try
            {
                using (var fs = new FileStream(dataPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                {
                    int[][] layouts = { new[] { 2352, 24 }, new[] { 2048, 0 }, new[] { 2352, 16 } };
                    foreach (var lay in layouts)
                    {
                        int secSize = lay[0], dataOff = lay[1];
                        long pvdPos = (long)16 * secSize + dataOff;
                        if (pvdPos + 2048 > fs.Length) continue;
                        fs.Position = pvdPos;
                        byte[] pvd = new byte[2048];
                        if (fs.Read(pvd, 0, 2048) < 2048) continue;
                        if (Encoding.ASCII.GetString(pvd, 1, 5) != "CD001") continue;
                        int rootLba = BitConverter.ToInt32(pvd, 156 + 2);
                        int rootLen = BitConverter.ToInt32(pvd, 156 + 10);
                        byte[] root = ReadBytes(fs, secSize, dataOff, rootLba, Math.Min(rootLen, 16384));
                        int off = 0;
                        while (off < root.Length)
                        {
                            int len = root[off];
                            if (len == 0) { off = ((off / 2048) + 1) * 2048; continue; }
                            if (off + len > root.Length) break;
                            int nl = root[off + 32];
                            if (nl > 0 && off + 33 + nl <= root.Length && Encoding.ASCII.GetString(root, off + 33, nl).StartsWith("SYSTEM.CNF", StringComparison.OrdinalIgnoreCase))
                            {
                                byte[] cnf = ReadBytes(fs, secSize, dataOff, BitConverter.ToInt32(root, off + 2), Math.Min(BitConverter.ToInt32(root, off + 10), 4096));
                                var m = Regex.Match(Encoding.ASCII.GetString(cnf), @"(SLUS|SLES|SLPS|SCUS|SCES|SCPS|SLPM|SIPS)[_\-\.]?(\d{3})[\.]?(\d{2})", RegexOptions.IgnoreCase);
                                if (m.Success) return m.Groups[1].Value.ToUpperInvariant() + "-" + m.Groups[2].Value + m.Groups[3].Value;
                            }
                            off += len;
                        }
                    }
                }
            }
            catch { }
            return null;
        }
        private static byte[] ReadBytes(FileStream fs, int ss, int doff, int lba, int n)
        {
            byte[] res = new byte[Math.Max(0, n)];
            int w = 0; byte[] buf = new byte[2048];
            while (w < res.Length)
            {
                long pos = (long)lba * ss + doff;
                if (pos + 2048 > fs.Length) break;
                fs.Position = pos;
                int got = fs.Read(buf, 0, 2048);
                if (got <= 0) break;
                int cp = Math.Min(got, res.Length - w);
                Buffer.BlockCopy(buf, 0, res, w, cp);
                w += cp; lba++;
            }
            return res;
        }
    }

    internal sealed class LauncherForm : Form
    {
        private const string AppVersion = "v1.3.2";
        private readonly string _rootDir, _gameDir, _settingsPath;
        private readonly JavaScriptSerializer _json = new JavaScriptSerializer();
        private GameManifest _manifest;
        private UserSettings _settings;
        private Color _accentA, _accentB;
        private string _initials = "PS";
        private GameVisualTheme _vt;
        private Image _banner, _iconImg, _logo;

        private Panel _pageMain, _pageCtrl, _pageCheat;
        private LPillBtn _tabMain, _tabCtrl, _tabCheat;
        private TextBox _discBox;
        private Label _discStatusLbl;
        private LDropdown _gpuBox, _scaleBox, _sharpBox, _biosBox, _ctrlBox, _fpsBox;
        private LCheck _chkWide, _chkFull, _chkPgxp, _chkFastCd, _chkAudio;
        private CheckedListBox _cheatList;
        private readonly List<string> _cheatSections = new List<string>();
        private readonly Dictionary<string, List<Tuple<uint, uint, uint>>> _cheatCodes = new Dictionary<string, List<Tuple<uint, uint, uint>>>(StringComparer.OrdinalIgnoreCase);
        private System.Threading.Thread _cheatThread;
        private volatile bool _cheatRunning;
        private const int CheatDebugPort = 4370;
        private readonly Dictionary<string, string> _binds = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, LPillBtn> _bindButtons = new Dictionary<string, LPillBtn>(StringComparer.OrdinalIgnoreCase);
        private string _capturingBind;
        private Process _gameProc;
        private Timer _hotkeyTimer;
        private bool _f1Registered;
        private QuickMenuForm _quickMenu;

        [System.Runtime.InteropServices.DllImport("user32.dll")]
        private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);
        [System.Runtime.InteropServices.DllImport("user32.dll")]
        private static extern bool UnregisterHotKey(IntPtr hWnd, int id);
        [System.Runtime.InteropServices.DllImport("user32.dll")]
        private static extern IntPtr GetForegroundWindow();
        [System.Runtime.InteropServices.DllImport("user32.dll")]
        private static extern bool SetForegroundWindow(IntPtr hWnd);
        private const int HOTKEY_ID_F1 = 1001;
        private const int WM_HOTKEY = 0x0312;
        private const uint VK_F1 = 0x70;
        private string _cheatFile;

        public LauncherForm()
        {
            _rootDir = AppDomain.CurrentDomain.BaseDirectory.TrimEnd('\\', '/');
            _settingsPath = Path.Combine(_rootDir, "launcher_settings.json");
            LoadManifest();
            _gameDir = Path.Combine(_rootDir, string.IsNullOrEmpty(_manifest.gameDir) ? "game" : _manifest.gameDir);
            _vt = LTheme.BuildTheme(_manifest.title, _manifest.serial);
            _accentA = _vt.AccentA; _accentB = _vt.AccentB; _initials = _vt.Initials;
            LoadSettings();
            LoadAssets();
            LoadCheats();
            BuildUi();
            SwitchTab("main");
            RefreshDiscStatus();
        }

        private void LoadManifest()
        {
            string mp = Path.Combine(_rootDir, "game.json");
            if (File.Exists(mp)) { try { _manifest = _json.Deserialize<GameManifest>(File.ReadAllText(mp, Encoding.UTF8)); } catch { } }
            if (_manifest == null)
                _manifest = new GameManifest { title = "PS3 Native Game", serial = "BLUS00000", runner = @"bin\ps3run.exe", gameDir = "game", memcardDir = "saves", defaultScale = 2, defaultFilter = "Sharp", defaultBackend = "D3D12 (Windows)", defaultController = "DualShock 3", biosMode = "LV2 HLE (ps3recomp)" };
        }

        private void LoadSettings()
        {
            if (File.Exists(_settingsPath)) { try { _settings = _json.Deserialize<UserSettings>(File.ReadAllText(_settingsPath, Encoding.UTF8)); } catch { } }
            if (_settings == null)
                _settings = new UserSettings
                {
                    discPath = _manifest.defaultDisc ?? "",
                    widescreen = _manifest.defaultWidescreen,
                    fullscreen = _manifest.defaultFullscreen,
                    scale = _manifest.defaultScale > 0 ? _manifest.defaultScale : 2,
                    pgxp = _manifest.defaultPgxp,
                    fastCd = _manifest.defaultFastCd,
                    audioEnabled = true,
                    filter = string.IsNullOrEmpty(_manifest.defaultFilter) ? "Sharp" : _manifest.defaultFilter,
                    backend = string.IsNullOrEmpty(_manifest.defaultBackend) ? "D3D12 (Windows)" : _manifest.defaultBackend,
                    controller = string.IsNullOrEmpty(_manifest.defaultController) ? "DualShock 3" : _manifest.defaultController,
                    biosMode = "LV2 HLE (ps3recomp)",
                    fpsMode = "Uncapped (High FPS)",
                    language = "id"
                };
        }

        private void SaveSettings()
        {
            try
            {
                _settings.discPath = _discBox.Text.Trim();
                _settings.scale = _scaleBox.SelectedIndex + 1;
                _settings.backend = _gpuBox.SelectedText;
                _settings.filter = _sharpBox.SelectedText;
                _settings.biosMode = _biosBox.SelectedText;
                _settings.controller = _ctrlBox.SelectedText;
                _settings.fpsMode = _fpsBox.SelectedText;
                _settings.widescreen = _chkWide.Checked;
                _settings.fullscreen = _chkFull.Checked;
                _settings.pgxp = _chkPgxp.Checked;
                _settings.fastCd = _chkFastCd.Checked;
                _settings.audioEnabled = _chkAudio.Checked;
                File.WriteAllText(_settingsPath, _json.Serialize(_settings), new UTF8Encoding(false));
            }
            catch { }
        }

        private void LoadAssets()
        {
            string bp = Path.Combine(_gameDir, "banner.jpg");
            if (!File.Exists(bp)) bp = Path.Combine(_gameDir, "banner.png");
            if (File.Exists(bp)) { try { using (var fs = new FileStream(bp, FileMode.Open, FileAccess.Read, FileShare.ReadWrite)) using (var t = Image.FromStream(fs)) _banner = new Bitmap(t); } catch { } }
            string lp = Path.Combine(_gameDir, "creator_logo.png");
            if (!File.Exists(lp)) lp = Path.Combine(_rootDir, "creator_logo.png");
            if (File.Exists(lp)) { try { using (var fs = new FileStream(lp, FileMode.Open, FileAccess.Read, FileShare.ReadWrite)) using (var t = Image.FromStream(fs)) _logo = new Bitmap(t); } catch { } }
            string ipPng = Path.Combine(_gameDir, "icon.png");
            string ip = Path.Combine(_gameDir, "icon.ico");
            if (File.Exists(ipPng)) { try { using (var fs = new FileStream(ipPng, FileMode.Open, FileAccess.Read, FileShare.ReadWrite)) using (var t = Image.FromStream(fs)) _iconImg = new Bitmap(t); } catch { } }
            if (File.Exists(ip)) { try { Icon = new Icon(ip); if (_iconImg == null) _iconImg = Icon.ToBitmap(); } catch { } }
        }

        private void LoadCheats()
        {
            _cheatSections.Clear();
            _cheatCodes.Clear();
            _cheatFile = Path.Combine(_gameDir, "cheats.cht");
            if (!File.Exists(_cheatFile)) _cheatFile = Path.Combine(_gameDir, "cheats.pnach");
            if (!File.Exists(_cheatFile)) return;
            string current = null;
            foreach (var raw in File.ReadAllLines(_cheatFile, Encoding.UTF8))
            {
                string line = raw.Trim();
                if (line.Length == 0 || line.StartsWith("#") || line.StartsWith(";")) continue;
                if (line.StartsWith("[") && line.EndsWith("]") && line.Length > 2)
                {
                    current = line.Substring(1, line.Length - 2).Trim();
                    if (!_cheatCodes.ContainsKey(current))
                    {
                        _cheatSections.Add(current);
                        _cheatCodes[current] = new List<Tuple<uint, uint, uint>>();
                    }
                    continue;
                }
                if (current == null) continue;
                var parts = Regex.Split(line, @"\s+");
                if (parts.Length >= 2 && parts[0].Length == 8 && parts[1].Length >= 4)
                {
                    uint code, val;
                    if (uint.TryParse(parts[0], System.Globalization.NumberStyles.HexNumber, null, out code) &&
                        uint.TryParse(parts[1].Substring(0, 4), System.Globalization.NumberStyles.HexNumber, null, out val))
                    {
                        uint type = code >> 24;
                        uint addr = 0x80000000u | (code & 0x00FFFFFFu);
                        if (type == 0x80 || type == 0x30 || type == 0xD0 || type == 0xE0)
                            _cheatCodes[current].Add(Tuple.Create(type, addr, val & 0xFFFFu));
                    }
                }
            }
        }

        private void UpdateCheatTabText()
        {
            if (_tabCheat == null) return;
            int total = _cheatSections.Count;
            int on = (_cheatList != null) ? _cheatList.CheckedItems.Count : 0;
            _tabCheat.Text = string.Format("Cheat ({0}/{1})", on, total);
            _tabCheat.Invalidate();
        }

        private void BuildUi()
        {
            Text = _manifest.title + " - Launcher " + AppVersion;
            KeyPreview = true;
            Size = new Size(866, 760);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = LTheme.Bg;
            ForeColor = LTheme.Text;
            Font = new Font("Segoe UI", 9.0f);
            DoubleBuffered = true;

            // Hero header matching PS2 Native Launcher
            var hero = new Panel { Location = new Point(0, 0), Size = new Size(ClientSize.Width, 162) };
            hero.Paint += (s, e) =>
            {
                var g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
                if (_banner != null) g.DrawImage(_banner, hero.ClientRectangle);
                else
                {
                    using (var lg = new LinearGradientBrush(hero.ClientRectangle,
                        Color.FromArgb(255, _accentA.R / 2, _accentA.G / 2, _accentA.B / 2), LTheme.Bg, 25f))
                        g.FillRectangle(lg, hero.ClientRectangle);
                    using (var gp = new GraphicsPath())
                    {
                        gp.AddEllipse(hero.Width - 360, -80, 420, 300);
                        using (var pgb = new PathGradientBrush(gp))
                        {
                            pgb.CenterColor = Color.FromArgb(90, _accentB);
                            pgb.SurroundColors = new Color[] { Color.Transparent };
                            g.FillPath(pgb, gp);
                        }
                    }
                }
                using (var fade = new LinearGradientBrush(new Rectangle(0, 0, hero.Width, hero.Height),
                    Color.FromArgb(70, 11, 15, 26), Color.FromArgb(245, 11, 15, 26), 90f))
                    g.FillRectangle(fade, hero.ClientRectangle);

                // Game icon frame
                var iRect = new RectangleF(24, 18, 68, 68);
                using (var ip = LTheme.RoundRect(iRect, 14f))
                using (var ibg = new LinearGradientBrush(iRect, _accentA, _accentB, 45f))
                using (var ipen = new Pen(LTheme.Gold, 1.8f))
                {
                    if (_iconImg != null) { g.SetClip(ip); g.DrawImage(_iconImg, iRect); g.ResetClip(); }
                    else
                    {
                        g.FillPath(ibg, ip);
                        using (var fi = new Font("Segoe UI", _initials.Length > 2 ? 15f : 19f, FontStyle.Bold))
                        using (var bi = new SolidBrush(Color.White))
                        using (var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                            g.DrawString(_initials, fi, bi, iRect, sf);
                    }
                    g.DrawPath(ipen, ip);
                }

                // Title & serial pill (uses per-game font family!)
                using (var ft = new Font(_vt.TitleFont, 19f, FontStyle.Bold))
                using (var bt = new SolidBrush(Color.White))
                using (var sf = new StringFormat { Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap })
                    g.DrawString(_manifest.title, ft, bt, new RectangleF(108, 17, 520, 36), sf);

                var sPill = new RectangleF(108, 58, 96, 22);
                using (var sp = LTheme.Pill(sPill))
                using (var sbr = new LinearGradientBrush(sPill, _accentA, _accentB, 0f))
                    g.FillPath(sbr, sp);
                using (var fs = new Font("Segoe UI", 8.0f, FontStyle.Bold))
                using (var bs = new SolidBrush(Color.White))
                using (var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                    g.DrawString(_manifest.serial ?? "PS3", fs, bs, sPill, sf);

                using (var fm = new Font("Segoe UI", 9.0f))
                using (var bm = new SolidBrush(Color.FromArgb(220, 232, 246)))
                    g.DrawString("Port PC PS3 Native  \u00B7  LV2 HLE (ps3recomp)  \u00B7  Gunakan disc sendiri", fm, bm, 214, 60);

                // Creator pill badge top-right
                var cPill = new RectangleF(hero.Width - 208, 18, 184, 48);
                using (var cp = LTheme.Pill(cPill))
                using (var cbr = new SolidBrush(Color.FromArgb(190, 12, 16, 28)))
                using (var cpen = new Pen(LTheme.Gold, 1.3f))
                {
                    g.FillPath(cbr, cp);
                    g.DrawPath(cpen, cp);
                }
                if (_logo != null) g.DrawImage(_logo, hero.Width - 200, 24, 36, 36);
                using (var fc1 = new Font("Segoe UI", 9.0f, FontStyle.Bold))
                using (var bc1 = new SolidBrush(Color.White))
                    g.DrawString("Ricky_Dzm", fc1, bc1, hero.Width - 156, 24);
                using (var fc2 = new Font("Segoe UI", 7.0f, FontStyle.Bold))
                using (var bc2 = new SolidBrush(LTheme.Gold))
                    g.DrawString("THE CHILL BUILDER", fc2, bc2, hero.Width - 156, 42);

                // BHS badge
                var bhs = new RectangleF(hero.Width - 296, 56, 78, 24);
                using (var bp = LTheme.Pill(bhs))
                using (var bbr = new SolidBrush(Color.FromArgb(180, 14, 18, 30)))
                using (var bpen = new Pen(LTheme.Gold, 1.1f))
                {
                    g.FillPath(bbr, bp);
                    g.DrawPath(bpen, bp);
                }
                using (var fb = new Font("Segoe UI", 7.8f, FontStyle.Bold))
                using (var bb = new SolidBrush(LTheme.Gold))
                using (var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                    g.DrawString("BHS: ID", fb, bb, bhs, sf);
            };
            Controls.Add(hero);

            // Nav tabs & device status cards inside bottom of hero (shape follows game genre!)
            _tabMain = new LPillBtn { Text = "Main & Grafis", Location = new Point(24, 108), Size = new Size(126, 36), IsPill = _vt.IsPill, Radius = _vt.BtnRadius };
            _tabMain.Click += (s, e) => SwitchTab("main");
            _tabCtrl = new LPillBtn { Text = "Kontrol", Location = new Point(158, 108), Size = new Size(98, 36), IsPill = _vt.IsPill, Radius = _vt.BtnRadius };
            _tabCtrl.Click += (s, e) => SwitchTab("ctrl");
            _tabCheat = new LPillBtn { Text = "Cheat (0/" + _cheatSections.Count + ")", Location = new Point(264, 108), Size = new Size(122, 36), IsPill = _vt.IsPill, Radius = _vt.BtnRadius };
            _tabCheat.Click += (s, e) => SwitchTab("cheat");
            hero.Controls.AddRange(new Control[] { _tabMain, _tabCtrl, _tabCheat });

            var devKbd = new DeviceCard("kbd", "Keyboard", "Siap", true) { Location = new Point(hero.Width - 438, 102) };
            var devMouse = new DeviceCard("mouse", "Mouse", "Siap", true) { Location = new Point(hero.Width - 298, 102) };
            var devPad = new DeviceCard("pad", "Stick / Pad", "Auto Detect", false) { Location = new Point(hero.Width - 158, 102) };
            hero.Controls.AddRange(new Control[] { devKbd, devMouse, devPad });

            // Pages
            _pageMain = new Panel { Location = new Point(0, 170), Size = new Size(ClientSize.Width, 456), BackColor = LTheme.Bg };
            _pageCtrl = new Panel { Location = new Point(0, 170), Size = new Size(ClientSize.Width, 456), BackColor = LTheme.Bg, Visible = false };
            _pageCheat = new Panel { Location = new Point(0, 170), Size = new Size(ClientSize.Width, 456), BackColor = LTheme.Bg, Visible = false };
            Controls.AddRange(new Control[] { _pageMain, _pageCtrl, _pageCheat });

            BuildMainPage();
            BuildCtrlPage();
            BuildCheatPage();

            // Footer matching PS2 Native Launcher
            var footer = new Panel { Dock = DockStyle.Bottom, Height = 86, BackColor = Color.FromArgb(14, 19, 32) };
            footer.Paint += (s, e) =>
            {
                using (var pen = new Pen(LTheme.Border, 1f))
                    e.Graphics.DrawLine(pen, 0, 0, footer.Width, 0);
            };
            Controls.Add(footer);

            footer.Controls.Add(new Label
            {
                Text = "Di game:  F1 Menu cepat  |  F5 Simpan cepat  |  F8 Muat cepat  |  F11 Layar penuh  |  Tab Turbo",
                ForeColor = LTheme.Muted,
                Font = new Font("Segoe UI", 8.2f),
                AutoSize = true,
                Location = new Point(24, 10)
            });
            footer.Controls.Add(new Label
            {
                Text = "Port by Ricky_Dzm  \u00B7  " + AppVersion,
                ForeColor = LTheme.Gold,
                Font = new Font("Segoe UI", 8.4f, FontStyle.Bold),
                AutoSize = true,
                Location = new Point(ClientSize.Width - 180, 10)
            });

            var btnSave = MakeFooterBtn("Folder Save", 24, 108);
            btnSave.Click += (s, e) => { string d = Path.Combine(_rootDir, "saves"); Directory.CreateDirectory(d); try { Process.Start("explorer.exe", d); } catch { } };
            var btnState = MakeFooterBtn("Save State", 140, 104);
            btnState.Click += (s, e) => { string d = Path.Combine(_rootDir, "saves"); Directory.CreateDirectory(d); try { Process.Start("explorer.exe", d); } catch { } };
            var btnGame = MakeFooterBtn("Folder Game", 252, 108);
            btnGame.Click += (s, e) => { try { Process.Start("explorer.exe", _rootDir); } catch { } };
            footer.Controls.AddRange(new Control[] { btnSave, btnState, btnGame });

            footer.Controls.Add(new Label { Text = "Siap", ForeColor = LTheme.Muted, AutoSize = true, Location = new Point(376, 46) });

            var btnPlay = new LPillBtn
            {
                Text = "MAIN GAME",
                Font = new Font(_vt.TitleFont, 11.5f, FontStyle.Bold),
                ForeColor = Color.White,
                FillA = _accentA,
                FillB = _accentB,
                ShowBorder = false,
                IsPill = _vt.IsPill,
                Radius = _vt.BtnRadius,
                Size = new Size(216, 44),
                Location = new Point(ClientSize.Width - 240, 32)
            };
            btnPlay.Click += (s, e) => LaunchRunner();
            footer.Controls.Add(btnPlay);
        }

        private LPillBtn MakeFooterBtn(string text, int x, int w)
        {
            return new LPillBtn
            {
                Text = text,
                Location = new Point(x, 36),
                Size = new Size(w, 36),
                FillA = Color.FromArgb(24, 31, 48),
                FillB = Color.FromArgb(24, 31, 48),
                BorderColor = LTheme.Border,
                IsPill = false,
                Radius = 9f,
                Font = new Font("Segoe UI", 8.6f, FontStyle.Bold)
            };
        }

        private Panel MakeCard(Control parent, string heading, int y, int h)
        {
            var p = new Panel { Location = new Point(24, y), Size = new Size(ClientSize.Width - 48, h), BackColor = Color.Transparent };
            p.Paint += (s, e) =>
            {
                var g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
                using (var path = LTheme.RoundRect(new RectangleF(0.5f, 0.5f, p.Width - 2f, p.Height - 2f), 12f))
                using (var br = new SolidBrush(LTheme.Card))
                using (var pen = new Pen(LTheme.Border, 1f))
                {
                    g.FillPath(br, path);
                    g.DrawPath(pen, path);
                }
                using (var f = new Font("Segoe UI", 9.6f, FontStyle.Bold))
                using (var br = new SolidBrush(LTheme.Gold))
                    g.DrawString(heading, f, br, 18, 12);
            };
            parent.Controls.Add(p);
            return p;
        }

        private void BuildMainPage()
        {
            // Card 1: Disc File
            var c1 = MakeCard(_pageMain, "File / Folder Game PS3 (PS3_GAME / EBOOT.elf / .iso)", 4, 96);
            _discBox = new TextBox
            {
                Text = _settings.discPath ?? "",
                Location = new Point(18, 38),
                Width = c1.Width - 150,
                BackColor = LTheme.Input,
                ForeColor = LTheme.Text,
                BorderStyle = BorderStyle.FixedSingle,
                Font = new Font("Segoe UI", 9.2f)
            };
            _discBox.TextChanged += (s, e) => RefreshDiscStatus();
            c1.Controls.Add(_discBox);

            var btnBrowse = new LPillBtn
            {
                Text = "Pilih Disc...",
                Location = new Point(c1.Width - 122, 36),
                Size = new Size(104, 28),
                FillA = LTheme.Input,
                FillB = LTheme.Input,
                BorderColor = LTheme.BorderLight
            };
            btnBrowse.Click += (s, e) =>
            {
                using (var ofd = new OpenFileDialog { Filter = "PS3 Game (EBOOT.elf;*.iso;PARAM.SFO)|EBOOT.elf;*.iso;PARAM.SFO;*.elf;*.pkg|All (*.*)|*.*" })
                    if (ofd.ShowDialog(this) == DialogResult.OK) _discBox.Text = ofd.FileName;
            };
            c1.Controls.Add(btnBrowse);

            _discStatusLbl = new Label { Location = new Point(18, 68), AutoSize = true, Font = new Font("Segoe UI", 8.6f, FontStyle.Bold), ForeColor = LTheme.Ok };
            c1.Controls.Add(_discStatusLbl);

            // Card 2: Graphics
            var c2 = MakeCard(_pageMain, "Tampilan & Kualitas Grafis", 112, 198);
            AddRowDrop(c2, "Perender GPU:", 18, 42, out _gpuBox, new[] { "D3D12 (Windows)", "Vulkan" }, _settings.backend);
            AddRowDrop(c2, "Resolusi Internal:", 412, 42, out _scaleBox, new[] { "1x (720p Native)", "2x (1440p HD)", "3x (2160p 4K)", "4x (Ultra)" }, Math.Max(0, Math.Min(3, _settings.scale - 1)));
            AddRowDrop(c2, "Ketajaman 2D / UI:", 18, 82, out _sharpBox, new[] { "Sharp (Default)", "Smooth (Linear)", "CAS Sharpen" }, _settings.filter);
            AddRowDrop(c2, "BIOS Backend:", 412, 82, out _biosBox, new[] { "LV2 HLE (ps3recomp)" }, "LV2 HLE (ps3recomp)");
            AddRowDrop(c2, "Kontroler:", 18, 122, out _ctrlBox, new[] { "DualShock 3", "XInput", "Keyboard + Mouse" }, _settings.controller);

            _chkWide = AddChk(c2, "Layar Lebar (16:9)", 412, 125, _settings.widescreen, 155);
            _chkFull = AddChk(c2, "Layar Penuh (F11)", 580, 125, _settings.fullscreen, 165);
            _chkPgxp = AddChk(c2, "SPU Job Interp", 18, 160, _settings.pgxp, 168);
            _chkFastCd = AddChk(c2, "Log Diagnostik", 210, 160, _settings.fastCd, 155);
            _chkAudio = AddChk(c2, "Audio Aktif", 412, 160, _settings.audioEnabled, 130);

            // Card 3: Performance & Presets
            var c3 = MakeCard(_pageMain, "Performa, FPS & Preset Cepat", 322, 126);
            c3.Controls.Add(new Label { Text = "Mode Boot:", ForeColor = LTheme.Muted, AutoSize = true, Location = new Point(18, 44) });
            c3.Controls.Add(new Label { Text = "Native x64 + HLE (ps3recomp)", ForeColor = LTheme.Text, AutoSize = true, Location = new Point(140, 44), Font = new Font("Segoe UI", 9f, FontStyle.Bold) });
            AddRowDrop(c3, "Batas FPS:", 412, 38, out _fpsBox, new[] { "Uncapped (High FPS)", "144 FPS", "120 FPS", "60 FPS" }, _settings.fpsMode);

            c3.Controls.Add(new Label { Text = "Preset:", ForeColor = LTheme.Muted, AutoSize = true, Location = new Point(18, 86) });
            AddPresetBtn(c3, "Fast 1x", 76, 80, () => { _scaleBox.SelectedIndex = 0; _fpsBox.SelectedIndex = 3; });
            AddPresetBtn(c3, "Balanced 2x", 164, 98, () => { _scaleBox.SelectedIndex = 1; _fpsBox.SelectedIndex = 2; });
            AddPresetBtn(c3, "HD 3x", 270, 74, () => { _scaleBox.SelectedIndex = 2; _fpsBox.SelectedIndex = 1; });
            AddPresetBtn(c3, "4K 4x", 352, 74, () => { _scaleBox.SelectedIndex = 3; _fpsBox.SelectedIndex = 0; });
            AddPresetBtn(c3, "High FPS", 434, 98, () => { _fpsBox.SelectedIndex = 0; _chkPgxp.Checked = true; });
            var btnReset = new LPillBtn { Text = "Reset Grafis", Location = new Point(c3.Width - 132, 80), Size = new Size(112, 28), FillA = LTheme.Input, FillB = LTheme.Input, BorderColor = LTheme.BorderLight };
            btnReset.Click += (s, e) => { _gpuBox.SelectedIndex = 0; _scaleBox.SelectedIndex = 1; _sharpBox.SelectedIndex = 0; _fpsBox.SelectedIndex = 0; _chkWide.Checked = false; _chkFull.Checked = false; _chkPgxp.Checked = true; _chkFastCd.Checked = false; _chkAudio.Checked = true; };
            c3.Controls.Add(btnReset);
        }

        private void AddPresetBtn(Control parent, string text, int x, int w, Action onClick)
        {
            var b = new LPillBtn { Text = text, Location = new Point(x, 80), Size = new Size(w, 28), FillA = LTheme.Input, FillB = LTheme.Input, BorderColor = LTheme.BorderLight, IsPill = _vt.IsPill, Radius = Math.Min(_vt.BtnRadius, 6f), Font = new Font("Segoe UI", 8.2f, FontStyle.Bold) };
            b.Click += (s, e) => onClick();
            parent.Controls.Add(b);
        }

        private void AddRowDrop(Control parent, string label, int x, int y, out LDropdown dd, string[] items, int idx)
        {
            parent.Controls.Add(new Label { Text = label, ForeColor = LTheme.Muted, AutoSize = true, Location = new Point(x, y + 6) });
            dd = new LDropdown { Location = new Point(x + 148, y), Size = new Size(216, 30), AccentColor = _accentA };
            dd.Items.AddRange(items);
            dd.SelectedIndex = Math.Max(0, Math.Min(items.Length - 1, idx));
            parent.Controls.Add(dd);
        }

        private void AddRowDrop(Control parent, string label, int x, int y, out LDropdown dd, string[] items, string needle)
        {
            AddRowDrop(parent, label, x, y, out dd, items, 0);
            dd.SelectByContains(needle ?? "");
        }

        private LCheck AddChk(Control parent, string text, int x, int y, bool val, int w)
        {
            var c = new LCheck { Text = text, Checked = val, AccentColor = _accentA, Location = new Point(x, y), Size = new Size(w, 24) };
            parent.Controls.Add(c);
            return c;
        }

        private string GetBinDir()
        {
            string rp = Path.Combine(_rootDir, string.IsNullOrEmpty(_manifest.runner) ? @"bin\ps3run.exe" : _manifest.runner);
            return Path.GetDirectoryName(rp) ?? _rootDir;
        }

        private void ApplyWasdPreset()
        {
            _binds["up"] = "W, Up"; _binds["down"] = "S, Down"; _binds["left"] = "A, Left"; _binds["right"] = "D, Right";
            _binds["ls_up"] = "W, Up"; _binds["ls_down"] = "S, Down"; _binds["ls_left"] = "A, Left"; _binds["ls_right"] = "D, Right";
            _binds["cross"] = "K"; _binds["circle"] = "L"; _binds["square"] = "J"; _binds["triangle"] = "I";
            _binds["l1"] = "Q"; _binds["l2"] = "1"; _binds["r1"] = "E"; _binds["r2"] = "3";
            _binds["l3"] = "T"; _binds["r3"] = "Y";
            _binds["start"] = "Return"; _binds["select"] = "Right Shift";
            _binds["rs_up"] = "None"; _binds["rs_down"] = "None"; _binds["rs_left"] = "None"; _binds["rs_right"] = "None";
        }

        private void ApplyArrowPreset()
        {
            _binds["up"] = "Up"; _binds["down"] = "Down"; _binds["left"] = "Left"; _binds["right"] = "Right";
            _binds["ls_up"] = "Up"; _binds["ls_down"] = "Down"; _binds["ls_left"] = "Left"; _binds["ls_right"] = "Right";
            _binds["cross"] = "X"; _binds["circle"] = "S"; _binds["square"] = "Z"; _binds["triangle"] = "A";
            _binds["l1"] = "Q"; _binds["l2"] = "E"; _binds["r1"] = "W"; _binds["r2"] = "R";
            _binds["l3"] = "T"; _binds["r3"] = "Y";
            _binds["start"] = "Return"; _binds["select"] = "Right Shift";
            _binds["rs_up"] = "None"; _binds["rs_down"] = "None"; _binds["rs_left"] = "None"; _binds["rs_right"] = "None";
        }

        private void LoadKeybindsIni()
        {
            ApplyWasdPreset();
            string path = Path.Combine(GetBinDir(), "keybinds.ini");
            if (!File.Exists(path)) return;
            try
            {
                bool inP1 = false;
                foreach (var raw in File.ReadAllLines(path, Encoding.UTF8))
                {
                    string line = raw.Trim();
                    if (line.Length == 0 || line.StartsWith("#") || line.StartsWith(";")) continue;
                    if (line.StartsWith("[") && line.EndsWith("]"))
                    {
                        inP1 = string.Equals(line.Substring(1, line.Length - 2).Trim(), "player1", StringComparison.OrdinalIgnoreCase);
                        continue;
                    }
                    if (!inP1) continue;
                    int eq = line.IndexOf('=');
                    if (eq <= 0) continue;
                    string k = line.Substring(0, eq).Trim().ToLowerInvariant();
                    string v = line.Substring(eq + 1).Trim();
                    if (_binds.ContainsKey(k) && v.Length > 0) _binds[k] = v;
                }
            }
            catch { }
        }

        private void SaveKeybindsIni()
        {
            try
            {
                string binDir = GetBinDir();
                if (!Directory.Exists(binDir)) return;
                string path = Path.Combine(binDir, "keybinds.ini");
                string[] keys = {
                    "up","down","left","right","cross","circle","square","triangle",
                    "l1","r1","l2","r2","l3","r3","start","select",
                    "ls_up","ls_down","ls_left","ls_right","rs_up","rs_down","rs_left","rs_right"
                };
                var sb = new StringBuilder();
                sb.AppendLine("# PS3Recomp Keyboard Keybinds (configured by PS3 Native Launcher)");
                sb.AppendLine("[player1]");
                foreach (var k in keys)
                {
                    string v;
                    if (!_binds.TryGetValue(k, out v) || string.IsNullOrEmpty(v)) v = "None";
                    sb.AppendLine(k.PadRight(9) + " = " + v);
                }
                sb.AppendLine();
                File.WriteAllText(path, sb.ToString(), new UTF8Encoding(false));
            }
            catch { }
        }

        private static string KeysToSdlName(Keys k)
        {
            Keys baseKey = k & Keys.KeyCode;
            if (baseKey >= Keys.A && baseKey <= Keys.Z) return baseKey.ToString();
            if (baseKey >= Keys.D0 && baseKey <= Keys.D9) return ((char)('0' + (baseKey - Keys.D0))).ToString();
            if (baseKey >= Keys.F1 && baseKey <= Keys.F12) return baseKey.ToString();
            switch (baseKey)
            {
                case Keys.Up: return "Up";
                case Keys.Down: return "Down";
                case Keys.Left: return "Left";
                case Keys.Right: return "Right";
                case Keys.Return: return "Return";
                case Keys.Space: return "Space";
                case Keys.Tab: return "Tab";
                case Keys.Back: return "Backspace";
                case Keys.RShiftKey: case Keys.ShiftKey: return "Right Shift";
                case Keys.LShiftKey: return "Left Shift";
                case Keys.LControlKey: case Keys.ControlKey: return "Left Ctrl";
                case Keys.RControlKey: return "Right Ctrl";
                case Keys.LMenu: case Keys.Menu: return "Left Alt";
                case Keys.RMenu: return "Right Alt";
                case Keys.Oemcomma: return ",";
                case Keys.OemPeriod: return ".";
                case Keys.OemMinus: return "-";
                case Keys.Oemplus: return "=";
                case Keys.OemPipe: return "Backslash";
                default: return baseKey.ToString();
            }
        }

        private static string FormatKeyDisplay(string val)
        {
            if (string.IsNullOrEmpty(val)) return "None";
            string p = val.Split(',')[0].Trim();
            if (p.Equals("Return", StringComparison.OrdinalIgnoreCase)) return "Enter";
            if (p.Equals("Right Shift", StringComparison.OrdinalIgnoreCase)) return "RShift";
            if (p.Equals("Left Shift", StringComparison.OrdinalIgnoreCase)) return "LShift";
            if (p.Equals("Right Ctrl", StringComparison.OrdinalIgnoreCase)) return "RCtrl";
            if (p.Equals("Left Ctrl", StringComparison.OrdinalIgnoreCase)) return "LCtrl";
            if (p.Equals("Backspace", StringComparison.OrdinalIgnoreCase)) return "Bksp";
            return p;
        }

        private void RefreshBindButtons()
        {
            foreach (var kv in _bindButtons)
            {
                bool active = string.Equals(_capturingBind, kv.Key, StringComparison.OrdinalIgnoreCase);
                kv.Value.Text = active ? "Tekan..." : FormatKeyDisplay(_binds.ContainsKey(kv.Key) ? _binds[kv.Key] : "None");
                kv.Value.FillA = active ? _accentA : LTheme.Input;
                kv.Value.FillB = active ? _accentB : LTheme.Input;
                kv.Value.ForeColor = active ? Color.FromArgb(14, 14, 18) : LTheme.Text;
                kv.Value.BorderColor = active ? _accentA : LTheme.Border;
                kv.Value.Invalidate();
            }
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (_capturingBind != null)
            {
                Keys baseKey = keyData & Keys.KeyCode;
                if (baseKey == Keys.Escape)
                {
                    _capturingBind = null;
                    RefreshBindButtons();
                    return true;
                }
                string sdl = KeysToSdlName(keyData);
                string key = _capturingBind;
                _binds[key] = sdl;
                if (key == "up") _binds["ls_up"] = sdl;
                else if (key == "down") _binds["ls_down"] = sdl;
                else if (key == "left") _binds["ls_left"] = sdl;
                else if (key == "right") _binds["ls_right"] = sdl;
                _capturingBind = null;
                SaveKeybindsIni();
                RefreshBindButtons();
                return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        private void BuildCtrlPage()
        {
            LoadKeybindsIni();
            var c = MakeCard(_pageCtrl, "Pemetaan Kontrol PS3  (Klik tombol untuk ubah)", 4, 304);

            var btnWasd = new LPillBtn
            {
                Text = "Preset: WASD",
                Font = new Font("Segoe UI", 8.0f, FontStyle.Bold),
                FillA = _accentA, FillB = _accentB,
                ForeColor = Color.FromArgb(18, 14, 10),
                ShowBorder = false, IsPill = true,
                Size = new Size(102, 24), Location = new Point(576, 10)
            };
            btnWasd.Click += (s, e) => { _capturingBind = null; ApplyWasdPreset(); SaveKeybindsIni(); RefreshBindButtons(); };
            c.Controls.Add(btnWasd);

            var btnArrow = new LPillBtn
            {
                Text = "Preset: Panah",
                Font = new Font("Segoe UI", 8.0f, FontStyle.Bold),
                FillA = LTheme.Input, FillB = LTheme.Input,
                ForeColor = LTheme.Text, BorderColor = LTheme.Border,
                IsPill = true,
                Size = new Size(102, 24), Location = new Point(686, 10)
            };
            btnArrow.Click += (s, e) => { _capturingBind = null; ApplyArrowPreset(); SaveKeybindsIni(); RefreshBindButtons(); };
            c.Controls.Add(btnArrow);

            string[,] col1 = {
                { "up", "D-Pad Atas" },
                { "down", "D-Pad Bawah" },
                { "left", "D-Pad Kiri" },
                { "right", "D-Pad Kanan" },
                { "cross", "Cross (\u00D7)" },
                { "circle", "Circle (\u25CB)" },
                { "square", "Square (\u25A1)" },
                { "triangle", "Triangle (\u25B3)" }
            };
            string[,] col2 = {
                { "l1", "L1" },
                { "l2", "L2" },
                { "r1", "R1" },
                { "r2", "R2" },
                { "start", "Start" },
                { "select", "Select" },
                { "l3", "L3 (Analog)" },
                { "r3", "R3 (Analog)" }
            };

            _bindButtons.Clear();
            AddBindColumn(c, col1, 304, 44);
            AddBindColumn(c, col2, 554, 44);
            RefreshBindButtons();

            c.Paint += (s, e) =>
            {
                var g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

                // Left visual DualShock silhouette card
                var padBox = new RectangleF(18, 42, 266, 240);
                using (var pp = LTheme.RoundRect(padBox, 12f))
                using (var pbg = new SolidBrush(Color.FromArgb(200, 12, 16, 28)))
                using (var ppen = new Pen(LTheme.Border, 1f))
                {
                    g.FillPath(pbg, pp);
                    g.DrawPath(ppen, pp);
                }

                // Stylized DualShock controller centered inside padBox
                float cx = padBox.X + padBox.Width / 2f;
                float cy = padBox.Y + 118f;
                // Shoulder bars L1, L2, R1, R2 (separated cleanly!)
                using (var sbr1 = new SolidBrush(Color.FromArgb(46, 58, 86)))
                using (var sbr2 = new SolidBrush(Color.FromArgb(34, 44, 66)))
                {
                    g.FillPath(sbr2, LTheme.RoundRect(new RectangleF(cx - 88, cy - 62, 46, 9), 4f));
                    g.FillPath(sbr1, LTheme.RoundRect(new RectangleF(cx - 88, cy - 50, 46, 10), 4f));
                    g.FillPath(sbr2, LTheme.RoundRect(new RectangleF(cx + 42, cy - 62, 46, 9), 4f));
                    g.FillPath(sbr1, LTheme.RoundRect(new RectangleF(cx + 42, cy - 50, 46, 10), 4f));
                }
                using (var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                using (var fSm = new Font("Segoe UI", 6.6f, FontStyle.Bold))
                using (var bSm = new SolidBrush(LTheme.Muted))
                {
                    g.DrawString("L2", fSm, bSm, new RectangleF(cx - 88, cy - 77, 46, 13), sf);
                    g.DrawString("L1", fSm, _accentA != Color.Empty ? new SolidBrush(_accentA) : bSm, new RectangleF(cx - 110, cy - 52, 20, 13), sf);
                    g.DrawString("R2", fSm, bSm, new RectangleF(cx + 42, cy - 77, 46, 13), sf);
                    g.DrawString("R1", fSm, _accentB != Color.Empty ? new SolidBrush(_accentB) : bSm, new RectangleF(cx + 90, cy - 52, 20, 13), sf);
                }
                // Controller grips + body
                using (var bodyBr = new LinearGradientBrush(new RectangleF(cx - 102, cy - 42, 204, 108),
                    Color.FromArgb(44, 54, 78), Color.FromArgb(24, 30, 46), 90f))
                using (var bodyPen = new Pen(_accentA, 1.4f))
                {
                    g.FillEllipse(bodyBr, cx - 100, cy - 26, 66, 98);
                    g.FillEllipse(bodyBr, cx + 34, cy - 26, 66, 98);
                    g.FillPath(bodyBr, LTheme.RoundRect(new RectangleF(cx - 92, cy - 42, 184, 78), 30f));
                    g.DrawPath(bodyPen, LTheme.RoundRect(new RectangleF(cx - 92, cy - 42, 184, 78), 30f));
                }
                // D-Pad cross
                using (var dbr = new SolidBrush(Color.FromArgb(18, 22, 34)))
                {
                    g.FillPath(dbr, LTheme.RoundRect(new RectangleF(cx - 72, cy - 12, 40, 14), 3f));
                    g.FillPath(dbr, LTheme.RoundRect(new RectangleF(cx - 59, cy - 25, 14, 40), 3f));
                }
                // Start / Select pills
                using (var pbr = new SolidBrush(Color.FromArgb(80, 96, 128)))
                {
                    g.FillPath(pbr, LTheme.Pill(new RectangleF(cx - 18, cy - 6, 14, 6)));
                    g.FillPath(pbr, LTheme.Pill(new RectangleF(cx + 4, cy - 6, 14, 6)));
                }
                // Twin analog sticks
                using (var sBg = new SolidBrush(Color.FromArgb(16, 20, 30)))
                using (var sRing = new Pen(Color.FromArgb(90, 110, 146), 1.4f))
                {
                    g.FillEllipse(sBg, cx - 36, cy + 12, 26, 26); g.DrawEllipse(sRing, cx - 36, cy + 12, 26, 26);
                    g.FillEllipse(sBg, cx + 10, cy + 12, 26, 26); g.DrawEllipse(sRing, cx + 10, cy + 12, 26, 26);
                }
                // PlayStation colored face buttons
                DrawFaceBtn(g, cx + 52, cy - 22, "\u25B3", Color.FromArgb(52, 211, 153)); // Triangle green
                DrawFaceBtn(g, cx + 70, cy - 5, "\u25CB", Color.FromArgb(248, 113, 113));  // Circle red
                DrawFaceBtn(g, cx + 52, cy + 12, "\u00D7", Color.FromArgb(96, 165, 250));  // Cross blue
                DrawFaceBtn(g, cx + 34, cy - 5, "\u25A1", Color.FromArgb(244, 114, 182));  // Square pink

                using (var sf = new StringFormat { Alignment = StringAlignment.Center })
                using (var fCap = new Font("Segoe UI", 8.0f, FontStyle.Bold))
                using (var bCap = new SolidBrush(LTheme.Muted))
                    g.DrawString("Klik tombol kanan untuk ubah  \u00B7  Esc batal", fCap, bCap, new RectangleF(padBox.X + 4, padBox.Bottom - 26, padBox.Width - 8, 20), sf);

                DrawBindRowFrames(g, col1, 304, 44);
                DrawBindRowFrames(g, col2, 554, 44);
            };

            // Bottom card: In-game hotkeys & gamepad status
            var c2 = MakeCard(_pageCtrl, "Tombol Cepat Dalam Game & Status Kontroler", 322, 126);
            c2.Paint += (s, e) =>
            {
                var g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
                string[][] hotkeys = {
                    new[] { "F1", "Menu Cepat" },
                    new[] { "F5", "Simpan Cepat" },
                    new[] { "F8", "Muat Cepat" },
                    new[] { "F11", "Layar Penuh" }
                };
                float hx = 18;
                foreach (var hk in hotkeys)
                {
                    var chip = new RectangleF(hx, 44, 186, 36);
                    using (var cp = LTheme.RoundRect(chip, 8f))
                    using (var cbg = new SolidBrush(LTheme.Input))
                    using (var cpen = new Pen(LTheme.Border, 1f))
                    {
                        g.FillPath(cbg, cp);
                        g.DrawPath(cpen, cp);
                    }
                    DrawKeycap(g, hk[0], hx + 8, 50, 44, _accentA);
                    using (var fl = new Font("Segoe UI", 8.6f, FontStyle.Bold))
                    using (var bl = new SolidBrush(LTheme.Text))
                        g.DrawString(hk[1], fl, bl, hx + 60, 54);
                    hx += 196;
                }
                using (var dot = new SolidBrush(LTheme.Ok))
                    g.FillEllipse(dot, 20, 96, 8, 8);
                using (var fn = new Font("Segoe UI", 8.6f))
                using (var bn = new SolidBrush(LTheme.Muted))
                    g.DrawString("Gamepad USB / Xbox / DualShock otomatis terdeteksi di dalam game — tidak perlu setting manual.", fn, bn, 34, 92);
            };
        }

        private void DrawFaceBtn(Graphics g, float x, float y, string sym, Color col)
        {
            var r = new RectangleF(x - 9, y - 9, 18, 18);
            using (var bg = new SolidBrush(Color.FromArgb(16, 20, 30)))
            using (var pen = new Pen(col, 1.3f))
            {
                g.FillEllipse(bg, r);
                g.DrawEllipse(pen, r);
            }
            using (var f = new Font("Segoe UI", 7.8f, FontStyle.Bold))
            using (var br = new SolidBrush(col))
            using (var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                g.DrawString(sym, f, br, r, sf);
        }

        private void DrawKeyRows(Graphics g, float x, float y0, string[][] rows, Color accent)
        {
            float y = y0;
            foreach (var row in rows)
            {
                var r = new RectangleF(x, y, 238, 36);
                using (var rp = LTheme.RoundRect(r, 8f))
                using (var rbg = new SolidBrush(Color.FromArgb(200, 14, 19, 32)))
                using (var rpen = new Pen(Color.FromArgb(60, accent), 1f))
                {
                    g.FillPath(rbg, rp);
                    g.DrawPath(rpen, rp);
                }
                using (var fl = new Font("Segoe UI", 8.5f, FontStyle.Bold))
                using (var bl = new SolidBrush(LTheme.Text))
                    g.DrawString(row[0], fl, bl, x + 12, y + 10);

                if (!string.IsNullOrEmpty(row[2]))
                {
                    DrawKeycap(g, row[1], x + 126, y + 6, 50, accent);
                    DrawKeycap(g, row[2], x + 181, y + 6, 48, accent);
                }
                else
                {
                    DrawKeycap(g, row[1], x + 164, y + 6, 62, accent);
                }
                y += 42;
            }
        }

        private void DrawKeycap(Graphics g, string text, float x, float y, float w, Color accent)
        {
            var r = new RectangleF(x, y, w, 24);
            var shadow = new RectangleF(x, y + 2, w, 24);
            using (var sp = LTheme.RoundRect(shadow, 5f))
            using (var sb = new SolidBrush(Color.FromArgb(8, 11, 18)))
                g.FillPath(sb, sp);
            using (var kp = LTheme.RoundRect(r, 5f))
            using (var kb = new SolidBrush(Color.FromArgb(30, 39, 62)))
            using (var kpen = new Pen(Color.FromArgb(140, accent), 1f))
            {
                g.FillPath(kb, kp);
                g.DrawPath(kpen, kp);
            }
            using (var f = new Font("Segoe UI", 7.8f, FontStyle.Bold))
            using (var br = new SolidBrush(Color.White))
            using (var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                g.DrawString(text, f, br, r, sf);
        }

        private void BuildCheatPage()
        {
            var c = MakeCard(_pageCheat, "Daftar Cheat GameShark / Action Replay (.cht)", 4, 360);
            var btnAll = new LPillBtn
            {
                Text = "Pilih Semua",
                Font = new Font("Segoe UI", 7.8f, FontStyle.Bold),
                FillA = _accentA, FillB = _accentB,
                ForeColor = Color.FromArgb(18, 14, 10),
                ShowBorder = false, IsPill = true,
                Size = new Size(92, 24), Location = new Point(588, 10)
            };
            btnAll.Click += (s, e) => { for (int i = 0; i < _cheatList.Items.Count; i++) _cheatList.SetItemChecked(i, true); UpdateCheatTabText(); };
            c.Controls.Add(btnAll);

            var btnNone = new LPillBtn
            {
                Text = "Hapus Semua",
                Font = new Font("Segoe UI", 7.8f, FontStyle.Bold),
                FillA = LTheme.Input, FillB = LTheme.Input,
                ForeColor = LTheme.Text, BorderColor = LTheme.Border,
                IsPill = true,
                Size = new Size(96, 24), Location = new Point(688, 10)
            };
            btnNone.Click += (s, e) => { for (int i = 0; i < _cheatList.Items.Count; i++) _cheatList.SetItemChecked(i, false); UpdateCheatTabText(); };
            c.Controls.Add(btnNone);

            _cheatList = new CheckedListBox { Location = new Point(18, 44), Size = new Size(c.Width - 36, 294), BackColor = LTheme.Input, ForeColor = LTheme.Text, BorderStyle = BorderStyle.None, CheckOnClick = true, Font = new Font("Segoe UI", 9.6f) };
            foreach (var sec in _cheatSections) _cheatList.Items.Add(sec, false);
            _cheatList.ItemCheck += (s, e) => { BeginInvoke((Action)UpdateCheatTabText); };
            c.Controls.Add(_cheatList);
            if (_cheatSections.Count == 0)
            {
                c.Controls.Add(new Label
                {
                    Text = "Belum ada cheat untuk game ini.\nTambahkan file game\\cheats.cht dengan format [Nama Cheat].",
                    ForeColor = LTheme.Muted,
                    AutoSize = true,
                    Location = new Point(24, 150)
                });
            }
            UpdateCheatTabText();
        }

        private void SwitchTab(string key)
        {
            _pageMain.Visible = key == "main";
            _pageCtrl.Visible = key == "ctrl";
            _pageCheat.Visible = key == "cheat";
            foreach (var pair in new[] { Tuple.Create(_tabMain, "main"), Tuple.Create(_tabCtrl, "ctrl"), Tuple.Create(_tabCheat, "cheat") })
            {
                bool active = pair.Item2 == key;
                pair.Item1.FillA = active ? _accentA : Color.FromArgb(20, 26, 42);
                pair.Item1.FillB = active ? _accentB : Color.FromArgb(20, 26, 42);
                pair.Item1.ShowBorder = !active;
                pair.Item1.Invalidate();
            }
        }

        private void RefreshDiscStatus()
        {
            string p = _discBox.Text.Trim();
            if (string.IsNullOrEmpty(p) || !File.Exists(p))
            {
                _discStatusLbl.Text = "Pilih file/folder game PS3 (PS3_GAME / EBOOT.elf / .iso)";
                _discStatusLbl.ForeColor = LTheme.Warn;
                return;
            }
            string fn = Path.GetFileName(p);
            if (p.EndsWith(".elf", StringComparison.OrdinalIgnoreCase))
            {
                _discStatusLbl.Text = "Game siap: " + fn + " (EBOOT.elf native \u2713)";
                _discStatusLbl.ForeColor = LTheme.Ok;
                return;
            }
            string det = Ps3DiscInspector.TryReadSerial(p);
            if (!string.IsNullOrEmpty(det))
            {
                _discStatusLbl.Text = "Disc siap: " + fn + " (" + det + " \u2713)";
                _discStatusLbl.ForeColor = LTheme.Ok;
            }
            else
            {
                _discStatusLbl.Text = "Disc siap: " + fn;
                _discStatusLbl.ForeColor = LTheme.Ok;
            }
        }

        private void EnsureKeyMapIni(string binDir)
        {
            if (string.IsNullOrEmpty(binDir) || !Directory.Exists(binDir)) return;
            string cfgPath = Path.Combine(binDir, "config.ini");
            if (File.Exists(cfgPath)) return;
            try
            {
                File.WriteAllText(cfgPath,
                    "[KeyMap]\r\n" +
                    "OpenLauncher=F1, Ctrl+L, F10\r\n" +
                    "QuickSave=F5\r\n" +
                    "QuickLoad=F8, Shift+F5\r\n" +
                    "Fullscreen=F11, Alt+Return, Ctrl+F\r\n" +
                    "Turbo=Tab\r\n" +
                    "Rewind=None\r\n",
                    new UTF8Encoding(false));
            }
            catch { }
        }

        private void AddBindColumn(Panel parent, string[,] rows, int x, int y0)
        {
            for (int i = 0; i < rows.GetLength(0); i++)
            {
                string key = rows[i, 0];
                int y = y0 + i * 30;
                var btn = new LPillBtn
                {
                    Text = "...",
                    Font = new Font("Segoe UI", 8.0f, FontStyle.Bold),
                    FillA = LTheme.Input,
                    FillB = LTheme.Input,
                    BorderColor = LTheme.Border,
                    ForeColor = LTheme.Text,
                    IsPill = false,
                    Radius = 6f,
                    Size = new Size(92, 22),
                    Location = new Point(x + 134, y + 2)
                };
                string bindKey = key;
                btn.Click += (s, e) =>
                {
                    _capturingBind = (_capturingBind == bindKey) ? null : bindKey;
                    RefreshBindButtons();
                    Focus();
                };
                parent.Controls.Add(btn);
                _bindButtons[key] = btn;
            }
        }

        private void DrawBindRowFrames(Graphics g, string[,] rows, int x, int y0)
        {
            using (var fLbl = new Font("Segoe UI", 8.4f, FontStyle.Bold))
            using (var bLbl = new SolidBrush(LTheme.Text))
            {
                for (int i = 0; i < rows.GetLength(0); i++)
                {
                    int y = y0 + i * 30;
                    var r = new RectangleF(x, y, 234, 26);
                    using (var rp = LTheme.RoundRect(r, 7f))
                    using (var bg = new SolidBrush(Color.FromArgb(14, 18, 30)))
                    using (var pen = new Pen(LTheme.Border, 1f))
                    {
                        g.FillPath(bg, rp);
                        g.DrawPath(pen, rp);
                    }
                    g.DrawString(rows[i, 1], fLbl, bLbl, x + 10, y + 5);
                }
            }
        }

        private void EnsureKeybindsIni()
        {
            string path = Path.Combine(GetBinDir(), "keybinds.ini");
            if (!File.Exists(path)) SaveKeybindsIni();
        }

        private string ResolveEbootElf()
        {
            string d = _settings.discPath;
            if (string.IsNullOrEmpty(d)) d = _manifest.defaultDisc;
            if (string.IsNullOrEmpty(d)) return "";
            if (File.Exists(d) && d.EndsWith(".elf", StringComparison.OrdinalIgnoreCase)) return d;
            if (Directory.Exists(d))
            {
                string[] cands = {
                    Path.Combine(d, "USRDIR", "EBOOT.elf"),
                    Path.Combine(d, "PS3_GAME", "USRDIR", "EBOOT.elf"),
                    Path.Combine(d, "EBOOT.elf")
                };
                foreach (var c in cands) if (File.Exists(c)) return c;
            }
            return "";
        }

        private void LaunchRunner()
        {
            SaveSettings();
            string rp = Path.Combine(_rootDir, string.IsNullOrEmpty(_manifest.runner) ? @"bin\ps3run.exe" : _manifest.runner);
            if (!File.Exists(rp))
            {
                MessageBox.Show(this, "Executable tidak ditemukan:\n" + rp, "Launcher", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            string elf = ResolveEbootElf();
            if (string.IsNullOrEmpty(elf) || !File.Exists(elf))
            {
                MessageBox.Show(this, "EBOOT.elf tidak ditemukan di path game:\n" + (_settings.discPath ?? _manifest.defaultDisc), "Launcher", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            string savesDir = Path.Combine(_rootDir, string.IsNullOrEmpty(_manifest.memcardDir) ? "saves" : _manifest.memcardDir);
            Directory.CreateDirectory(savesDir);

            try
            {
                var psi = new ProcessStartInfo(rp, "\"" + elf + "\"")
                {
                    WorkingDirectory = Path.GetDirectoryName(rp) ?? _rootDir,
                    UseShellExecute = false
                };
                if (!string.IsNullOrEmpty(_manifest.title))
                    psi.EnvironmentVariables["PS3_TITLE"] = _manifest.title;
                string targetFps = "0";
                string fpsTxt = _fpsBox != null ? (_fpsBox.SelectedText ?? "") : "";
                if (fpsTxt.StartsWith("144")) targetFps = "144";
                else if (fpsTxt.StartsWith("120")) targetFps = "120";
                else if (fpsTxt.StartsWith("60")) targetFps = "60";
                psi.EnvironmentVariables["PS3_TARGET_FPS"] = targetFps;
                psi.EnvironmentVariables["SPU_JOB_INTERP"] = (_chkPgxp == null || _chkPgxp.Checked) ? "1" : "0";
                if (_chkFastCd != null && _chkFastCd.Checked)
                {
                    psi.EnvironmentVariables["GCM_DRAINDBG"] = "1";
                    psi.EnvironmentVariables["FLIP_DBG"] = "1";
                }
                _gameProc = Process.Start(psi);
            }
            catch (Exception ex) { MessageBox.Show(this, ex.Message, "Launch Error", MessageBoxButtons.OK, MessageBoxIcon.Error); }
        }

        private List<Tuple<uint, uint, uint>> GetCheckedCheatCodes()
        {
            var list = new List<Tuple<uint, uint, uint>>();
            if (_cheatList == null) return list;
            foreach (var item in _cheatList.CheckedItems)
            {
                string key = item.ToString();
                List<Tuple<uint, uint, uint>> codes;
                if (_cheatCodes.TryGetValue(key, out codes))
                    list.AddRange(codes);
            }
            return list;
        }

        private static string SendDebugCmd(string json)
        {
            try
            {
                using (var client = new System.Net.Sockets.TcpClient())
                {
                    client.NoDelay = true;
                    client.SendTimeout = 200;
                    client.ReceiveTimeout = 200;
                    var ar = client.BeginConnect("127.0.0.1", CheatDebugPort, null, null);
                    if (!ar.AsyncWaitHandle.WaitOne(120)) return null;
                    client.EndConnect(ar);
                    var stream = client.GetStream();
                    byte[] qb = Encoding.ASCII.GetBytes(json + "\n");
                    stream.Write(qb, 0, qb.Length);
                    byte[] buf = new byte[512];
                    int n = stream.Read(buf, 0, buf.Length);
                    return n > 0 ? Encoding.ASCII.GetString(buf, 0, n) : null;
                }
            }
            catch { return null; }
        }

        private static bool CheckRamEqual(uint addr, uint expect, bool is16)
        {
            string resp = SendDebugCmd(string.Format("{{\"id\":1,\"cmd\":\"read_ram\",\"addr\":\"0x{0:X8}\",\"len\":{1}}}", addr, is16 ? 2 : 1));
            if (string.IsNullOrEmpty(resp)) return false;
            var m = Regex.Match(resp, "\"hex\"\\s*:\\s*\"([0-9a-fA-F]+)\"");
            if (!m.Success) return false;
            string hx = m.Groups[1].Value;
            if (is16 && hx.Length >= 4)
            {
                uint lo = Convert.ToUInt32(hx.Substring(0, 2), 16);
                uint hi = Convert.ToUInt32(hx.Substring(2, 2), 16);
                return (lo | (hi << 8)) == (expect & 0xFFFFu);
            }
            if (!is16 && hx.Length >= 2)
                return Convert.ToUInt32(hx.Substring(0, 2), 16) == (expect & 0xFFu);
            return false;
        }

        private static void WriteRamByte(uint addr, uint val)
        {
            SendDebugCmd(string.Format("{{\"id\":1,\"cmd\":\"write_ram\",\"addr\":\"0x{0:X8}\",\"val\":\"0x{1:X2}\"}}", addr, val & 0xFFu));
        }

        private void StartCheatLoop()
        {
            StopCheatLoop();
            _cheatRunning = true;
            _cheatThread = new System.Threading.Thread(() =>
            {
                while (_cheatRunning)
                {
                    if (_gameProc == null || _gameProc.HasExited) { _cheatRunning = false; break; }
                    List<Tuple<uint, uint, uint>> codes = null;
                    try
                    {
                        if (!IsDisposed && IsHandleCreated)
                            Invoke((Action)(() => { codes = GetCheckedCheatCodes(); }));
                    }
                    catch { break; }

                    if (codes != null && codes.Count > 0)
                    {
                        bool skipNext = false;
                        for (int i = 0; i < codes.Count && _cheatRunning; i++)
                        {
                            var c = codes[i];
                            uint type = c.Item1;
                            if (skipNext) { skipNext = false; continue; }
                            if (type == 0xD0 || type == 0xE0)
                            {
                                if (!CheckRamEqual(c.Item2, c.Item3, type == 0xD0))
                                    skipNext = true;
                            }
                            else if (type == 0x80)
                            {
                                WriteRamByte(c.Item2, c.Item3 & 0xFFu);
                                WriteRamByte(c.Item2 + 1, (c.Item3 >> 8) & 0xFFu);
                            }
                            else if (type == 0x30)
                            {
                                WriteRamByte(c.Item2, c.Item3 & 0xFFu);
                            }
                        }
                    }
                    System.Threading.Thread.Sleep(120);
                }
            }) { IsBackground = true };
            _cheatThread.Start();
        }

        private void StopCheatLoop()
        {
            _cheatRunning = false;
            _cheatThread = null;
        }

        private void StartF1Watcher(string savesDir)
        {
            StopF1Watcher();
            _hotkeyTimer = new Timer { Interval = 250 };
            _hotkeyTimer.Tick += (s, e) =>
            {
                if (_gameProc == null || _gameProc.HasExited)
                {
                    if (_quickMenu != null && !_quickMenu.IsDisposed) { _quickMenu.Close(); _quickMenu = null; }
                    StopF1Watcher();
                    return;
                }
                IntPtr gameHwnd = _gameProc.MainWindowHandle;
                IntPtr fg = GetForegroundWindow();
                bool isGameFg = (gameHwnd != IntPtr.Zero && fg == gameHwnd) ||
                                (_quickMenu != null && !_quickMenu.IsDisposed && fg == _quickMenu.Handle);
                if (isGameFg && !_f1Registered)
                {
                    _f1Registered = RegisterHotKey(Handle, HOTKEY_ID_F1, 0, VK_F1);
                }
                else if (!isGameFg && _f1Registered)
                {
                    UnregisterHotKey(Handle, HOTKEY_ID_F1);
                    _f1Registered = false;
                }
            };
            _hotkeyTimer.Tag = savesDir;
            _hotkeyTimer.Start();
        }

        private void StopF1Watcher()
        {
            if (_hotkeyTimer != null) { _hotkeyTimer.Stop(); _hotkeyTimer.Dispose(); _hotkeyTimer = null; }
            if (_f1Registered) { try { UnregisterHotKey(Handle, HOTKEY_ID_F1); } catch { } _f1Registered = false; }
        }

        private void SendKeyToGame(string sendKey)
        {
            if (_quickMenu != null && !_quickMenu.IsDisposed) { _quickMenu.Close(); _quickMenu = null; }
            if (_gameProc == null || _gameProc.HasExited) return;
            IntPtr h = _gameProc.MainWindowHandle;
            if (h != IntPtr.Zero) SetForegroundWindow(h);
            var t = new Timer { Interval = 80 };
            t.Tick += (s, e) =>
            {
                t.Stop();
                t.Dispose();
                try { SendKeys.SendWait(sendKey); } catch { }
            };
            t.Start();
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == WM_HOTKEY && m.WParam.ToInt32() == HOTKEY_ID_F1)
            {
                if (_quickMenu != null && !_quickMenu.IsDisposed)
                {
                    _quickMenu.Close();
                    _quickMenu = null;
                    if (_gameProc != null && !_gameProc.HasExited && _gameProc.MainWindowHandle != IntPtr.Zero)
                        SetForegroundWindow(_gameProc.MainWindowHandle);
                }
                else
                {
                    string savesDir = (_hotkeyTimer != null && _hotkeyTimer.Tag is string)
                        ? (string)_hotkeyTimer.Tag : Path.Combine(_rootDir, "saves");
                    int activeCount = (_cheatList != null) ? _cheatList.CheckedItems.Count : 0;
                    _quickMenu = new QuickMenuForm(_manifest.title, _accentA, _accentB,
                        string.Format("Cheat  ({0}/{1})", activeCount, _cheatSections.Count),
                        () => SendKeyToGame(""),
                        () => SendKeyToGame("{F5}"),
                        () => SendKeyToGame("{F8}"),
                        () => SendKeyToGame("{F11}"),
                        () => OpenQuickCheatMenu(),
                        () => { try { Process.Start("explorer.exe", savesDir); } catch { } },
                        () => { if (_quickMenu != null && !_quickMenu.IsDisposed) _quickMenu.Close(); WindowState = FormWindowState.Normal; Activate(); },
                        () => { if (_quickMenu != null && !_quickMenu.IsDisposed) _quickMenu.Close(); try { if (_gameProc != null && !_gameProc.HasExited) _gameProc.CloseMainWindow(); } catch { } });
                    _quickMenu.Show();
                    _quickMenu.Activate();
                }
                return;
            }
            base.WndProc(ref m);
        }

        private void OpenQuickCheatMenu()
        {
            if (_quickMenu != null && !_quickMenu.IsDisposed) { _quickMenu.Close(); _quickMenu = null; }
            var dlg = new QuickCheatForm(_manifest.title, _accentA, _accentB, _cheatSections, _cheatList, () =>
            {
                UpdateCheatTabText();
            }, () =>
            {
                if (_gameProc != null && !_gameProc.HasExited && _gameProc.MainWindowHandle != IntPtr.Zero)
                    SetForegroundWindow(_gameProc.MainWindowHandle);
            });
            dlg.Show();
            dlg.Activate();
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            StopCheatLoop();
            StopF1Watcher();
            if (_quickMenu != null && !_quickMenu.IsDisposed) _quickMenu.Close();
            base.OnFormClosing(e);
        }
    }

    internal sealed class QuickMenuForm : Form
    {
        private readonly Color _accentA, _accentB;

        public QuickMenuForm(string title, Color a, Color b, string cheatLabel,
            Action onResume, Action onSave, Action onLoad, Action onFull, Action onCheat,
            Action onSaves, Action onLauncher, Action onQuit)
        {
            _accentA = a; _accentB = b;
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterScreen;
            TopMost = true;
            ShowInTaskbar = false;
            Size = new Size(340, 440);
            BackColor = Color.FromArgb(14, 18, 30);
            DoubleBuffered = true;
            KeyPreview = true;
            KeyDown += (s, e) => { if (e.KeyCode == Keys.Escape || e.KeyCode == Keys.F1) { Close(); if (onResume != null) onResume(); } };

            Controls.Add(new Label
            {
                Text = "MENU CEPAT  \u00B7  F1",
                Font = new Font("Segoe UI", 8.2f, FontStyle.Bold),
                ForeColor = a,
                AutoSize = false,
                TextAlign = ContentAlignment.MiddleCenter,
                Location = new Point(16, 16),
                Size = new Size(308, 18)
            });
            Controls.Add(new Label
            {
                Text = string.IsNullOrEmpty(title) ? "PS3 Native Game" : title,
                Font = new Font("Segoe UI", 11.2f, FontStyle.Bold),
                ForeColor = Color.White,
                AutoSize = false,
                TextAlign = ContentAlignment.MiddleCenter,
                Location = new Point(16, 36),
                Size = new Size(308, 24)
            });

            string[] labels = {
                "Lanjutkan Game",
                "Simpan Cepat  (F5)",
                "Muat Cepat  (F8)",
                "Layar Penuh  (F11)",
                cheatLabel,
                "Buka Folder Saves",
                "Buka Launcher",
                "Keluar Game"
            };
            Action[] actions = { onResume, onSave, onLoad, onFull, onCheat, onSaves, onLauncher, onQuit };
            for (int i = 0; i < labels.Length; i++)
            {
                bool primary = (i == 0);
                bool danger = (i == labels.Length - 1);
                var btn = new LPillBtn
                {
                    Text = labels[i],
                    Font = new Font("Segoe UI", 9.4f, FontStyle.Bold),
                    FillA = primary ? a : (danger ? Color.FromArgb(140, 32, 42) : Color.FromArgb(26, 34, 54)),
                    FillB = primary ? b : (danger ? Color.FromArgb(110, 22, 32) : Color.FromArgb(26, 34, 54)),
                    BorderColor = primary ? a : (danger ? Color.FromArgb(180, 56, 68) : Color.FromArgb(52, 66, 98)),
                    ForeColor = primary ? Color.FromArgb(16, 14, 10) : Color.White,
                    ShowBorder = !primary,
                    IsPill = false,
                    Radius = 9f,
                    Size = new Size(292, 38),
                    Location = new Point(24, 72 + i * 44)
                };
                Action act = actions[i];
                btn.Click += (s, e) => { if (act != null) act(); };
                Controls.Add(btn);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using (var pen = new Pen(_accentA, 2f))
                e.Graphics.DrawRectangle(pen, 1, 1, Width - 3, Height - 3);
        }
    }

    internal sealed class CheatToggleList : Control
    {
        private readonly List<string> _items;
        private readonly bool[] _states;
        private readonly Color _accentA, _accentB;
        private readonly Action<int, bool> _onToggle;
        private int _hoverIdx = -1;
        private int _scrollY;
        private const int RowH = 42;
        private const int RowGap = 6;

        public CheatToggleList(List<string> items, bool[] states, Color a, Color b, Action<int, bool> onToggle)
        {
            _items = items;
            _states = states;
            _accentA = a;
            _accentB = b;
            _onToggle = onToggle;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.Opaque, true);
            BackColor = Color.FromArgb(14, 18, 30);
            Cursor = Cursors.Hand;
        }

        public void SetAll(bool on)
        {
            for (int i = 0; i < _states.Length; i++)
            {
                if (_states[i] != on)
                {
                    _states[i] = on;
                    if (_onToggle != null) _onToggle(i, on);
                }
            }
            Invalidate();
        }

        private int MaxScroll
        {
            get
            {
                int totalH = _items.Count * (RowH + RowGap) - RowGap;
                return Math.Max(0, totalH - Height);
            }
        }

        private int HitIndex(Point pt)
        {
            int y = pt.Y + _scrollY;
            int idx = y / (RowH + RowGap);
            if (idx < 0 || idx >= _items.Count) return -1;
            int ry = y - idx * (RowH + RowGap);
            return (ry <= RowH) ? idx : -1;
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            int ms = MaxScroll;
            if (ms <= 0) return;
            _scrollY = Math.Max(0, Math.Min(ms, _scrollY - (e.Delta > 0 ? 48 : -48)));
            Invalidate();
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            int idx = HitIndex(e.Location);
            if (idx != _hoverIdx) { _hoverIdx = idx; Invalidate(); }
            base.OnMouseMove(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            if (_hoverIdx != -1) { _hoverIdx = -1; Invalidate(); }
            base.OnMouseLeave(e);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            int idx = HitIndex(e.Location);
            if (idx >= 0)
            {
                _states[idx] = !_states[idx];
                if (_onToggle != null) _onToggle(idx, _states[idx]);
                Invalidate();
            }
            base.OnMouseDown(e);
        }

        protected override void OnPaintBackground(PaintEventArgs e) { }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(BackColor);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

            int rowW = Width - (MaxScroll > 0 ? 10 : 2);
            using (var fName = new Font("Segoe UI", 9.3f, FontStyle.Bold))
            using (var sfLeft = new StringFormat { Alignment = StringAlignment.Near, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap })
            {
                for (int i = 0; i < _items.Count; i++)
                {
                    int y = i * (RowH + RowGap) - _scrollY;
                    if (y + RowH < 0 || y > Height) continue;

                    bool on = _states[i];
                    bool hover = (i == _hoverIdx);
                    var r = new RectangleF(1f, y + 0.5f, rowW - 2f, RowH - 2f);
                    Color bgCol = on ? Color.FromArgb(24, 34, 56) : (hover ? Color.FromArgb(24, 31, 48) : Color.FromArgb(19, 25, 40));
                    Color bdCol = on ? _accentA : (hover ? Color.FromArgb(68, 86, 124) : Color.FromArgb(34, 44, 68));

                    using (var rp = LTheme.RoundRect(r, 9f))
                    using (var bg = new SolidBrush(bgCol))
                    using (var pen = new Pen(bdCol, on ? 1.3f : 1f))
                    {
                        g.FillPath(bg, rp);
                        g.DrawPath(pen, rp);
                    }

                    using (var tb = new SolidBrush(on ? Color.White : Color.FromArgb(196, 206, 224)))
                        g.DrawString(_items[i], fName, tb, new RectangleF(14, y, rowW - 76, RowH), sfLeft);

                    // Sleek pill toggle switch
                    var swRect = new RectangleF(rowW - 56, y + (RowH - 22) / 2f, 42, 22);
                    using (var sp = LTheme.Pill(swRect))
                    {
                        if (on)
                            using (var lg = new LinearGradientBrush(swRect, _accentA, _accentB, 0f))
                                g.FillPath(lg, sp);
                        else
                            using (var offBr = new SolidBrush(Color.FromArgb(40, 50, 74)))
                                g.FillPath(offBr, sp);
                    }
                    float knobX = on ? (swRect.Right - 19f) : (swRect.X + 3f);
                    using (var kb = new SolidBrush(Color.White))
                        g.FillEllipse(kb, knobX, swRect.Y + 3f, 16f, 16f);
                }
            }

            int ms = MaxScroll;
            if (ms > 0)
            {
                float ratio = (float)Height / (Height + ms);
                float thumbH = Math.Max(28f, Height * ratio);
                float thumbY = ((float)_scrollY / ms) * (Height - thumbH);
                using (var sbBr = new SolidBrush(Color.FromArgb(90, 120, 140, 180)))
                using (var tp = LTheme.Pill(new RectangleF(Width - 6, thumbY, 4, thumbH)))
                    g.FillPath(sbBr, tp);
            }
        }
    }

    internal sealed class QuickCheatForm : Form
    {
        private readonly Color _accentA;
        private readonly Label _subLbl;
        private readonly CheatToggleList _toggleList;

        public QuickCheatForm(string title, Color a, Color b, List<string> sections, CheckedListBox syncList, Action onChanged, Action onCloseToGame)
        {
            _accentA = a;
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterScreen;
            TopMost = true;
            ShowInTaskbar = false;
            Size = new Size(404, 466);
            BackColor = Color.FromArgb(14, 18, 30);
            DoubleBuffered = true;
            KeyPreview = true;
            KeyDown += (s, e) => { if (e.KeyCode == Keys.Escape || e.KeyCode == Keys.F1) { Close(); if (onCloseToGame != null) onCloseToGame(); } };

            Controls.Add(new Label
            {
                Text = "CHEAT MANAGER  \u00B7  " + (string.IsNullOrEmpty(title) ? "PS3 Native" : title.ToUpperInvariant()),
                Font = new Font("Segoe UI", 8.2f, FontStyle.Bold),
                ForeColor = a,
                AutoSize = false,
                TextAlign = ContentAlignment.MiddleCenter,
                Location = new Point(16, 16),
                Size = new Size(372, 18)
            });

            bool[] initStates = new bool[sections.Count];
            int onCount = 0;
            for (int i = 0; i < sections.Count; i++)
            {
                initStates[i] = (syncList != null && i < syncList.Items.Count) && syncList.GetItemChecked(i);
                if (initStates[i]) onCount++;
            }

            _subLbl = new Label
            {
                Text = string.Format("{0} dari {1} cheat aktif  \u00B7  Scroll / klik untuk toggle", onCount, sections.Count),
                Font = new Font("Segoe UI", 8.4f),
                ForeColor = LTheme.Muted,
                AutoSize = false,
                TextAlign = ContentAlignment.MiddleCenter,
                Location = new Point(16, 36),
                Size = new Size(372, 18)
            };
            Controls.Add(_subLbl);

            _toggleList = new CheatToggleList(sections, initStates, a, b, (idx, val) =>
            {
                if (syncList != null && idx >= 0 && idx < syncList.Items.Count)
                    syncList.SetItemChecked(idx, val);
                int nowOn = 0;
                foreach (bool st in initStates) if (st) nowOn++;
                _subLbl.Text = string.Format("{0} dari {1} cheat aktif  \u00B7  Scroll / klik untuk toggle", nowOn, sections.Count);
                if (onChanged != null) BeginInvoke(onChanged);
            })
            {
                Location = new Point(22, 66),
                Size = new Size(360, 332)
            };
            Controls.Add(_toggleList);

            var btnAll = new LPillBtn
            {
                Text = "Semua ON",
                Font = new Font("Segoe UI", 8.6f, FontStyle.Bold),
                FillA = Color.FromArgb(24, 32, 52), FillB = Color.FromArgb(24, 32, 52),
                BorderColor = Color.FromArgb(52, 68, 100), ForeColor = Color.White,
                IsPill = false, Radius = 9f,
                Size = new Size(112, 36), Location = new Point(22, 412)
            };
            btnAll.Click += (s, e) => _toggleList.SetAll(true);
            Controls.Add(btnAll);

            var btnNone = new LPillBtn
            {
                Text = "Semua OFF",
                Font = new Font("Segoe UI", 8.6f, FontStyle.Bold),
                FillA = Color.FromArgb(24, 32, 52), FillB = Color.FromArgb(24, 32, 52),
                BorderColor = Color.FromArgb(52, 68, 100), ForeColor = Color.White,
                IsPill = false, Radius = 9f,
                Size = new Size(112, 36), Location = new Point(146, 412)
            };
            btnNone.Click += (s, e) => _toggleList.SetAll(false);
            Controls.Add(btnNone);

            var btnBack = new LPillBtn
            {
                Text = "Lanjutkan",
                Font = new Font("Segoe UI", 8.8f, FontStyle.Bold),
                FillA = a, FillB = b, ForeColor = Color.FromArgb(14, 14, 18),
                ShowBorder = false, IsPill = false, Radius = 9f,
                Size = new Size(112, 36), Location = new Point(270, 412)
            };
            btnBack.Click += (s, e) => { Close(); if (onCloseToGame != null) onCloseToGame(); };
            Controls.Add(btnBack);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using (var pen = new Pen(_accentA, 2f))
                e.Graphics.DrawRectangle(pen, 1, 1, Width - 3, Height - 3);
        }
    }

    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new LauncherForm());
        }
    }
}
