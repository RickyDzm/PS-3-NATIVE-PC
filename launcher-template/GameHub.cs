using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Forms;

namespace Ps3NativeHub
{
    internal sealed class HubGameManifest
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

    internal sealed class GamePlayStat
    {
        public bool favorite { get; set; }
        public long playSeconds { get; set; }
        public string lastPlayedUtc { get; set; }
    }

    internal sealed class HubUserState
    {
        public string language { get; set; }
        public string sortBy { get; set; }
        public string lastDiscDir { get; set; }
        public Dictionary<string, GamePlayStat> stats { get; set; }
    }

    internal sealed class CatalogGame
    {
        public string Slug;
        public string FolderName;
        public string Title;
        public string Serial;
        public Color AccentA;
        public Color AccentB;
        public string Initials;
        public bool HasDisc;
        public int CheatCount;
        public int StateCount;

        public CatalogGame(string slug, string folderName, string title, string serial, Color a, Color b, string initials)
        {
            Slug = slug;
            FolderName = folderName;
            Title = title;
            Serial = serial;
            AccentA = a;
            AccentB = b;
            Initials = initials;
        }
    }

    internal static class Ps3Theme
    {
        public static readonly Color Bg = Color.FromArgb(11, 15, 26);
        public static readonly Color Header = Color.FromArgb(16, 21, 36);
        public static readonly Color Card = Color.FromArgb(20, 26, 42);
        public static readonly Color CardHover = Color.FromArgb(26, 34, 54);
        public static readonly Color Surface = Color.FromArgb(15, 20, 34);
        public static readonly Color Border = Color.FromArgb(39, 49, 74);
        public static readonly Color BorderHover = Color.FromArgb(84, 114, 170);
        public static readonly Color Text = Color.FromArgb(240, 244, 250);
        public static readonly Color Muted = Color.FromArgb(148, 160, 184);
        public static readonly Color Gold = Color.FromArgb(245, 196, 81);
        public static readonly Color Ok = Color.FromArgb(62, 224, 146);
        public static readonly Color ScanA = Color.FromArgb(16, 124, 178);
        public static readonly Color ScanB = Color.FromArgb(36, 172, 216);
        public static readonly Color TabA = Color.FromArgb(245, 124, 24);
        public static readonly Color TabB = Color.FromArgb(248, 176, 48);

        public static GraphicsPath Pill(RectangleF r)
        {
            return RoundRect(r, Math.Min(r.Width, r.Height) / 2f);
        }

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

        public static GraphicsPath RoundTop(RectangleF r, float radius)
        {
            var p = new GraphicsPath();
            float d = radius * 2f;
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddLine(r.Right, r.Bottom, r.X, r.Bottom);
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
            a = Color.FromArgb(56, 152, 255); b = Color.FromArgb(245, 196, 81);
            initials = title.Length >= 2 ? title.Substring(0, 2).ToUpperInvariant() : "PS";
        }
    }

    internal sealed class PillButton : Control
    {
        public Color FillA = Ps3Theme.Card;
        public Color FillB = Ps3Theme.Card;
        public Color BorderColor = Ps3Theme.Border;
        public bool ShowBorder = true;
        public bool IsPill = true;
        public float Radius = 9f;
        private bool _hover, _down;

        public PillButton()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw | ControlStyles.UserPaint | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            ForeColor = Ps3Theme.Text;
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
            Color cA = _down ? ControlPaint.Dark(FillA, 0.1f) : (_hover ? ControlPaint.Light(FillA, 0.14f) : FillA);
            Color cB = _down ? ControlPaint.Dark(FillB, 0.1f) : (_hover ? ControlPaint.Light(FillB, 0.14f) : FillB);
            using (var path = IsPill ? Ps3Theme.Pill(r) : Ps3Theme.RoundRect(r, Radius))
            using (var lg = new LinearGradientBrush(r, cA, cB, 0f))
            {
                g.FillPath(lg, path);
                if (ShowBorder)
                    using (var pen = new Pen(_hover ? Ps3Theme.BorderHover : BorderColor, 1f))
                        g.DrawPath(pen, path);
            }
            using (var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            using (var tb = new SolidBrush(ForeColor))
                g.DrawString(Text, Font, tb, r, sf);
        }
    }

    internal sealed class HubCardItem : IDisposable
    {
        public const int CardW = 342;
        public const int CardH = 266;

        public CatalogGame Game;
        public string FolderPath;
        public GamePlayStat Stat;
        public Bitmap CachedBase;
        public Rectangle Bounds;
        public Rectangle FavRect;
        public Rectangle PlayRect;
        public Rectangle GearRect;
        public Rectangle FolderRect;
        public Action<CatalogGame> OnPlay;
        public Action<CatalogGame> OnOpenLauncher;
        public Action<CatalogGame> OnOpenFolder;
        public Action<CatalogGame> OnToggleFav;

        private readonly string _appVer;

        public HubCardItem(CatalogGame g, string folderPath, GamePlayStat stat, string appVer)
        {
            Game = g;
            FolderPath = folderPath;
            Stat = stat ?? new GamePlayStat();
            _appVer = appVer;
            BuildBaseBitmap();
        }

        private Bitmap LoadScaledImage(string path, int w, int h)
        {
            try
            {
                using (var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                using (var src = Image.FromStream(fs))
                {
                    var dst = new Bitmap(w, h);
                    using (var g = Graphics.FromImage(dst))
                    {
                        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                        g.SmoothingMode = SmoothingMode.AntiAlias;
                        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                        g.DrawImage(src, 0, 0, w, h);
                    }
                    return dst;
                }
            }
            catch { return null; }
        }

        private void BuildBaseBitmap()
        {
            var bmp = new Bitmap(CardW, CardH);
            using (var g = Graphics.FromImage(bmp))
            {
                g.Clear(Ps3Theme.Bg);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

                var rect = new RectangleF(0.5f, 0.5f, CardW - 2f, CardH - 2f);
                using (var path = Ps3Theme.RoundRect(rect, 14f))
                using (var bg = new SolidBrush(Ps3Theme.Card))
                    g.FillPath(bg, path);

                // Banner header (pre-scaled once, zero per-frame resize!)
                Bitmap banner = null;
                string bp = Path.Combine(FolderPath, "game", "banner.jpg");
                if (!File.Exists(bp)) bp = Path.Combine(FolderPath, "game", "banner.png");
                if (File.Exists(bp)) banner = LoadScaledImage(bp, CardW - 2, 134);

                var bRect = new RectangleF(1, 1, CardW - 3, 134);
                using (var clip = Ps3Theme.RoundTop(bRect, 14f))
                {
                    g.SetClip(clip);
                    if (banner != null)
                    {
                        g.DrawImageUnscaled(banner, 1, 1);
                        banner.Dispose();
                    }
                    else
                    {
                        using (var lg = new LinearGradientBrush(bRect,
                            Color.FromArgb(220, Game.AccentA.R / 2, Game.AccentA.G / 2, Game.AccentA.B / 2),
                            Color.FromArgb(240, 14, 18, 30), 22f))
                            g.FillRectangle(lg, bRect);
                        using (var gp = new GraphicsPath())
                        {
                            gp.AddEllipse(CardW - 180, -30, 220, 180);
                            using (var pgb = new PathGradientBrush(gp))
                            {
                                pgb.CenterColor = Color.FromArgb(95, Game.AccentB);
                                pgb.SurroundColors = new Color[] { Color.Transparent };
                                g.FillPath(pgb, gp);
                            }
                        }
                        using (var pen = new Pen(Color.FromArgb(30, 255, 255, 255), 1.6f))
                        {
                            int x0 = CardW - 160, y0 = 56;
                            g.DrawPolygon(pen, new PointF[] { new PointF(x0 + 14, y0), new PointF(x0 + 28, y0 + 24), new PointF(x0, y0 + 24) });
                            g.DrawEllipse(pen, x0 + 40, y0 + 1, 22, 22);
                            g.DrawLine(pen, x0 + 78, y0 + 2, x0 + 98, y0 + 22);
                            g.DrawLine(pen, x0 + 98, y0 + 2, x0 + 78, y0 + 22);
                            g.DrawRectangle(pen, x0 + 112, y0 + 1, 22, 22);
                        }
                    }
                    using (var fade = new LinearGradientBrush(new Rectangle(0, 62, CardW, 74),
                        Color.FromArgb(0, 20, 26, 42), Color.FromArgb(250, 20, 26, 42), 90f))
                        g.FillRectangle(fade, 0, 62, CardW, 74);
                    g.ResetClip();
                }

                // Status pill top-right
                string badge = _appVer + (Game.HasDisc ? " \u00B7 DISC \u2713" : " \u00B7 NO DISC");
                Color badgeCol = Game.HasDisc ? Ps3Theme.Ok : Ps3Theme.Gold;
                var bPill = new RectangleF(CardW - 118, 10, 106, 24);
                using (var bpPath = Ps3Theme.Pill(bPill))
                using (var br = new SolidBrush(Color.FromArgb(200, 11, 15, 26)))
                using (var pen = new Pen(Color.FromArgb(90, badgeCol), 1f))
                {
                    g.FillPath(br, bpPath);
                    g.DrawPath(pen, bpPath);
                }
                using (var f = new Font("Segoe UI", 7.4f, FontStyle.Bold))
                using (var tb = new SolidBrush(badgeCol))
                using (var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                    g.DrawString(badge, f, tb, bPill, sf);

                // Overlapping distinct game icon bottom-left of banner
                Bitmap iconBmp = null;
                string ipPng = Path.Combine(FolderPath, "game", "icon.png");
                string ipIco = Path.Combine(FolderPath, "game", "icon.ico");
                if (File.Exists(ipPng)) iconBmp = LoadScaledImage(ipPng, 56, 56);
                else if (File.Exists(ipIco))
                {
                    try { using (var ico = new Icon(ipIco, 64, 64)) using (var t = ico.ToBitmap()) iconBmp = new Bitmap(t, 56, 56); } catch { }
                }

                var iRect = new RectangleF(14, 86, 56, 56);
                using (var ip = Ps3Theme.RoundRect(iRect, 12f))
                using (var ibg = new LinearGradientBrush(iRect, Game.AccentA, Game.AccentB, 45f))
                using (var ipen = new Pen(Color.FromArgb(200, 255, 255, 255), 1.6f))
                {
                    if (iconBmp != null)
                    {
                        g.SetClip(ip);
                        g.DrawImageUnscaled(iconBmp, 14, 86);
                        g.ResetClip();
                        iconBmp.Dispose();
                    }
                    else
                    {
                        g.FillPath(ibg, ip);
                        using (var fInit = new Font("Segoe UI", Game.Initials.Length > 2 ? 12.5f : 15f, FontStyle.Bold))
                        using (var bInit = new SolidBrush(Color.White))
                        using (var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                            g.DrawString(Game.Initials, fInit, bInit, iRect, sf);
                    }
                    g.DrawPath(ipen, ip);
                }

                // Title & meta
                using (var fTitle = new Font("Segoe UI", 11.2f, FontStyle.Bold))
                using (var bTitle = new SolidBrush(Ps3Theme.Text))
                using (var sf = new StringFormat { Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap })
                    g.DrawString(Game.Title, fTitle, bTitle, new RectangleF(14, 152, CardW - 28, 24), sf);

                string meta = Game.Serial + "  \u00B7  " + Game.CheatCount + " cheat  \u00B7  " + Game.StateCount + " state";
                using (var fMeta = new Font("Segoe UI", 8.2f))
                using (var bMeta = new SolidBrush(Ps3Theme.Muted))
                    g.DrawString(meta, fMeta, bMeta, 14, 180);
            }
            CachedBase = bmp;
        }

        public void Dispose()
        {
            if (CachedBase != null)
            {
                CachedBase.Dispose();
                CachedBase = null;
            }
        }
    }

    internal sealed class SmoothCardGrid : Control
    {
        private const int BtnNone = 0;
        private const int BtnFav = 1;
        private const int BtnPlay = 2;
        private const int BtnGear = 3;
        private const int BtnFolder = 4;

        private readonly List<HubCardItem> _cards = new List<HubCardItem>();
        private readonly VScrollBar _vbar;
        private int _scrollY;
        private int _contentHeight;
        private int _cols = 1;
        private int _hoverIdx = -1;
        private int _hoverBtn = BtnNone;
        private int _downIdx = -1;
        private int _downBtn = BtnNone;
        private bool _inLayout;

        private readonly Font _fontFav = new Font("Segoe UI", 10.5f, FontStyle.Bold);
        private readonly Font _fontPlay = new Font("Segoe UI", 9.6f, FontStyle.Bold);
        private readonly Font _fontGear = new Font("Segoe UI", 11.5f);
        private readonly Font _fontFolder = new Font("Segoe UI", 8.6f, FontStyle.Bold);
        private readonly StringFormat _sfCenter = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };

        public SmoothCardGrid()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.Opaque, true);
            UpdateStyles();
            BackColor = Ps3Theme.Bg;

            _vbar = new VScrollBar
            {
                Dock = DockStyle.Right,
                Width = 16,
                Visible = false,
                SmallChange = 48,
                LargeChange = 260
            };
            _vbar.Scroll += (s, e) =>
            {
                if (e.NewValue != _scrollY)
                {
                    _scrollY = e.NewValue;
                    UpdateCardBounds();
                    Invalidate();
                }
            };
            Controls.Add(_vbar);
        }

        public void SetCards(List<HubCardItem> cards)
        {
            foreach (var old in _cards) old.Dispose();
            _cards.Clear();
            _cards.AddRange(cards);
            _scrollY = 0;
            _hoverIdx = -1;
            _hoverBtn = BtnNone;
            _downIdx = -1;
            _downBtn = BtnNone;
            LayoutGrid();
            Invalidate();
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            // No-op: OnPaint paints the entire surface atomically into the back buffer.
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            LayoutGrid();
            Invalidate();
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            if (!_vbar.Visible) return;
            int max = Math.Max(0, _vbar.Maximum - _vbar.LargeChange + 1);
            int next = _scrollY - (e.Delta > 0 ? 112 : -112);
            if (next < 0) next = 0;
            if (next > max) next = max;
            if (next != _scrollY)
            {
                _scrollY = next;
                _vbar.Value = next;
                UpdateCardBounds();
                Invalidate();
            }
        }

        private void LayoutGrid()
        {
            if (_inLayout) return;
            _inLayout = true;
            try
            {
                if (_cards.Count == 0)
                {
                    _vbar.Visible = false;
                    _scrollY = 0;
                    _cols = 1;
                    return;
                }
                int cw = HubCardItem.CardW, ch = HubCardItem.CardH, gap = 14, padX = 22, padY = 12;
                int availW = Math.Max(cw, ClientSize.Width - _vbar.Width - padX * 2);
                _cols = Math.Max(1, (availW + gap) / (cw + gap));
                int rows = (_cards.Count + _cols - 1) / _cols;
                _contentHeight = padY * 2 + rows * ch + Math.Max(0, rows - 1) * gap;
                int maxScroll = Math.Max(0, _contentHeight - ClientSize.Height);
                bool needBar = maxScroll > 0;
                if (_vbar.Visible != needBar) _vbar.Visible = needBar;
                if (needBar)
                {
                    int large = Math.Max(1, ClientSize.Height);
                    _vbar.Minimum = 0;
                    _vbar.Maximum = Math.Max(large, _contentHeight - 1);
                    _vbar.LargeChange = large;
                    if (_scrollY > maxScroll) _scrollY = maxScroll;
                    if (_scrollY < 0) _scrollY = 0;
                    int valMax = Math.Max(0, _vbar.Maximum - _vbar.LargeChange + 1);
                    _vbar.Value = Math.Min(valMax, _scrollY);
                }
                else
                {
                    _scrollY = 0;
                }
                UpdateCardBounds();
            }
            finally
            {
                _inLayout = false;
            }
        }

        private void UpdateCardBounds()
        {
            int cw = HubCardItem.CardW, ch = HubCardItem.CardH, gap = 14, padX = 22, padY = 12;
            int totalGridW = _cols * cw + (_cols - 1) * gap;
            int viewW = ClientSize.Width - (_vbar.Visible ? _vbar.Width : 0);
            int startX = Math.Max(padX, (viewW - totalGridW) / 2);

            for (int i = 0; i < _cards.Count; i++)
            {
                int r = i / _cols;
                int col = i % _cols;
                int x = startX + col * (cw + gap);
                int y = padY + r * (ch + gap) - _scrollY;
                var c = _cards[i];
                c.Bounds = new Rectangle(x, y, cw, ch);
                c.FavRect = new Rectangle(x + 12, y + 10, 32, 26);
                c.PlayRect = new Rectangle(x + 14, y + ch - 52, 200, 38);
                c.GearRect = new Rectangle(x + 222, y + ch - 52, 38, 38);
                c.FolderRect = new Rectangle(x + 268, y + ch - 52, 62, 38);
            }
        }

        private void HitTest(Point pt, out int idx, out int btn)
        {
            idx = -1;
            btn = BtnNone;
            for (int i = 0; i < _cards.Count; i++)
            {
                var c = _cards[i];
                if (c.Bounds.Bottom < 0 || c.Bounds.Top > ClientSize.Height) continue;
                if (!c.Bounds.Contains(pt)) continue;
                idx = i;
                if (c.FavRect.Contains(pt)) btn = BtnFav;
                else if (c.PlayRect.Contains(pt)) btn = BtnPlay;
                else if (c.GearRect.Contains(pt)) btn = BtnGear;
                else if (c.FolderRect.Contains(pt)) btn = BtnFolder;
                return;
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            int idx, btn;
            HitTest(e.Location, out idx, out btn);
            if (idx != _hoverIdx || btn != _hoverBtn)
            {
                _hoverIdx = idx;
                _hoverBtn = btn;
                Cursor = btn != BtnNone ? Cursors.Hand : Cursors.Default;
                Invalidate();
            }
            base.OnMouseMove(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            if (_hoverIdx != -1 || _hoverBtn != BtnNone)
            {
                _hoverIdx = -1;
                _hoverBtn = BtnNone;
                _downIdx = -1;
                _downBtn = BtnNone;
                Cursor = Cursors.Default;
                Invalidate();
            }
            base.OnMouseLeave(e);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            Focus();
            int idx, btn;
            HitTest(e.Location, out idx, out btn);
            _downIdx = idx;
            _downBtn = btn;
            if (btn != BtnNone) Invalidate();
            base.OnMouseDown(e);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            int idx, btn;
            HitTest(e.Location, out idx, out btn);
            int dIdx = _downIdx, dBtn = _downBtn;
            _downIdx = -1;
            _downBtn = BtnNone;
            if (dBtn != BtnNone) Invalidate();

            if (idx >= 0 && idx == dIdx && btn == dBtn && btn != BtnNone)
            {
                var c = _cards[idx];
                if (btn == BtnFav && c.OnToggleFav != null) c.OnToggleFav(c.Game);
                else if (btn == BtnPlay && c.OnPlay != null) c.OnPlay(c.Game);
                else if (btn == BtnGear && c.OnOpenLauncher != null) c.OnOpenLauncher(c.Game);
                else if (btn == BtnFolder && c.OnOpenFolder != null) c.OnOpenFolder(c.Game);
            }
            base.OnMouseUp(e);
        }

        private void DrawCardButton(Graphics g, Rectangle rect, string text, Font font, Color fg, Color fillA, Color fillB,
            bool showBorder, Color borderCol, bool isPill, float radius, bool hover, bool down)
        {
            var r = new RectangleF(rect.X + 0.5f, rect.Y + 0.5f, rect.Width - 1f, rect.Height - 1f);
            Color cA = down ? ControlPaint.Dark(fillA, 0.12f) : (hover ? ControlPaint.Light(fillA, 0.16f) : fillA);
            Color cB = down ? ControlPaint.Dark(fillB, 0.12f) : (hover ? ControlPaint.Light(fillB, 0.16f) : fillB);
            using (var path = isPill ? Ps3Theme.Pill(r) : Ps3Theme.RoundRect(r, radius))
            using (var lg = new LinearGradientBrush(r, cA, cB, 0f))
            {
                g.FillPath(lg, path);
                if (showBorder)
                    using (var pen = new Pen(hover ? Ps3Theme.BorderHover : borderCol, 1f))
                        g.DrawPath(pen, path);
            }
            using (var tb = new SolidBrush(fg))
                g.DrawString(text, font, tb, r, _sfCenter);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(Ps3Theme.Bg);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

            int viewH = ClientSize.Height;
            for (int i = 0; i < _cards.Count; i++)
            {
                var c = _cards[i];
                if (c.Bounds.Bottom < 0 || c.Bounds.Top > viewH) continue;

                if (c.CachedBase != null)
                    g.DrawImageUnscaled(c.CachedBase, c.Bounds.X, c.Bounds.Y);

                bool isCardHover = (i == _hoverIdx);
                var borderRect = new RectangleF(c.Bounds.X + 0.5f, c.Bounds.Y + 0.5f, c.Bounds.Width - 2f, c.Bounds.Height - 2f);
                using (var path = Ps3Theme.RoundRect(borderRect, 14f))
                using (var pen = new Pen(isCardHover ? c.Game.AccentA : Ps3Theme.Border, isCardHover ? 1.5f : 1f))
                    g.DrawPath(pen, path);

                // Buttons
                DrawCardButton(g, c.FavRect, c.Stat.favorite ? "\u2605" : "\u2606", _fontFav,
                    c.Stat.favorite ? Ps3Theme.Gold : Color.White,
                    Color.FromArgb(185, 11, 15, 26), Color.FromArgb(185, 11, 15, 26),
                    true, Color.FromArgb(80, 255, 255, 255), true, 12f,
                    isCardHover && _hoverBtn == BtnFav, i == _downIdx && _downBtn == BtnFav);

                DrawCardButton(g, c.PlayRect, "MAIN", _fontPlay, Color.White,
                    c.Game.AccentA, c.Game.AccentB,
                    false, Color.Empty, false, 9f,
                    isCardHover && _hoverBtn == BtnPlay, i == _downIdx && _downBtn == BtnPlay);

                Color darkBtn = Color.FromArgb(26, 33, 52);
                DrawCardButton(g, c.GearRect, "\u2699", _fontGear, Ps3Theme.Text,
                    darkBtn, darkBtn, true, Ps3Theme.Border, false, 9f,
                    isCardHover && _hoverBtn == BtnGear, i == _downIdx && _downBtn == BtnGear);

                DrawCardButton(g, c.FolderRect, "Folder", _fontFolder, Ps3Theme.Text,
                    darkBtn, darkBtn, true, Ps3Theme.Border, false, 9f,
                    isCardHover && _hoverBtn == BtnFolder, i == _downIdx && _downBtn == BtnFolder);
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                foreach (var c in _cards) c.Dispose();
                _cards.Clear();
                _fontFav.Dispose();
                _fontPlay.Dispose();
                _fontGear.Dispose();
                _fontFolder.Dispose();
                _sfCenter.Dispose();
            }
            base.Dispose(disposing);
        }
    }

    internal sealed class HubForm : Form
    {
        private const string AppVersion = "v1.0.0";
        private const string GhRepo = "RickyDzm/PS-3-NATIVE-PC";

        private readonly string _rootDir;
        private readonly string _gamesDir;
        private readonly string _statePath;
        private readonly JavaScriptSerializer _json = new JavaScriptSerializer();
        private HubUserState _state;

        private SmoothCardGrid _grid;
        private TextBox _searchInput;
        private PillButton _btnAll, _btnFav, _btnInst, _btnUpd, _btnSort, _btnLang;
        private Label _subLbl;
        private string _filter = "all";
        private Image _logo;
        private readonly HashSet<string> _updateSlugs = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private string _latestHubTag;
        private string _latestHubUrl;

        public HubForm()
        {
            _rootDir = AppDomain.CurrentDomain.BaseDirectory.TrimEnd('\\', '/');
            _gamesDir = Path.Combine(_rootDir, "Games");
            _statePath = Path.Combine(_rootDir, ".hub_user_state.json");
            Directory.CreateDirectory(_gamesDir);
            ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072 | SecurityProtocolType.Tls;

            LoadState();
            LoadLogo();
            BuildUi();
            RenderGames();
            Shown += (s, e) => { ActiveControl = _btnAll; CheckUpdatesAsync(); };
        }

        private string Lang { get { return string.IsNullOrEmpty(_state.language) ? "id" : _state.language; } }
        private string T(string id, string en) { return Lang == "en" ? en : id; }

        private void LoadState()
        {
            try
            {
                if (File.Exists(_statePath))
                    _state = _json.Deserialize<HubUserState>(File.ReadAllText(_statePath, Encoding.UTF8));
            }
            catch { }
            if (_state == null) _state = new HubUserState();
            if (_state.stats == null) _state.stats = new Dictionary<string, GamePlayStat>(StringComparer.OrdinalIgnoreCase);
            if (string.IsNullOrEmpty(_state.language)) _state.language = "id";
            if (string.IsNullOrEmpty(_state.sortBy)) _state.sortBy = "fav_az";
        }

        private void SaveState()
        {
            try { File.WriteAllText(_statePath, _json.Serialize(_state), new UTF8Encoding(false)); } catch { }
        }

        private void LoadLogo()
        {
            string p = Path.Combine(_rootDir, "creator_logo.png");
            if (File.Exists(p))
            {
                try { using (var fs = new FileStream(p, FileMode.Open, FileAccess.Read, FileShare.ReadWrite)) using (var t = Image.FromStream(fs)) _logo = new Bitmap(t); } catch { }
            }
        }

        private void BuildUi()
        {
            Text = "PS3 Native PC Hub " + AppVersion + " - Ricky_Dzm";
            Size = new Size(1136, 759);
            MinimumSize = new Size(880, 600);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Ps3Theme.Bg;
            ForeColor = Ps3Theme.Text;
            Font = new Font("Segoe UI", 9.2f);
            DoubleBuffered = true;
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }

            // Header
            var header = new Panel { Dock = DockStyle.Top, Height = 82, BackColor = Ps3Theme.Header };
            header.Paint += (s, e) =>
            {
                using (var pen = new Pen(Ps3Theme.Border, 1f))
                    e.Graphics.DrawLine(pen, 0, header.Height - 1, header.Width, header.Height - 1);
            };
            Controls.Add(header);

            if (_logo != null)
            {
                header.Controls.Add(new PictureBox
                {
                    Image = _logo,
                    SizeMode = PictureBoxSizeMode.Zoom,
                    Size = new Size(52, 52),
                    Location = new Point(22, 15),
                    BackColor = Color.Transparent
                });
            }

            int tx = _logo != null ? 86 : 24;
            header.Controls.Add(new Label
            {
                Text = "PS3 Native PC Hub",
                Font = new Font("Segoe UI", 18.5f, FontStyle.Bold),
                ForeColor = Color.White,
                AutoSize = true,
                Location = new Point(tx, 13),
                BackColor = Color.Transparent
            });
            _subLbl = new Label
            {
                Text = "Ricky_Dzm  \u00B7  " + AppVersion,
                Font = new Font("Segoe UI", 8.8f),
                ForeColor = Ps3Theme.Gold,
                AutoSize = true,
                Location = new Point(tx + 2, 48),
                BackColor = Color.Transparent
            };
            header.Controls.Add(_subLbl);

            // Search pill
            var searchWrap = new Panel
            {
                Size = new Size(204, 34),
                Location = new Point(Width - 638, 24),
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                BackColor = Color.Transparent
            };
            searchWrap.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (var p = Ps3Theme.Pill(new RectangleF(0.5f, 0.5f, searchWrap.Width - 2f, searchWrap.Height - 2f)))
                using (var br = new SolidBrush(Ps3Theme.Surface))
                using (var pen = new Pen(Ps3Theme.Border, 1f))
                {
                    e.Graphics.FillPath(br, p);
                    e.Graphics.DrawPath(pen, p);
                }
            };
            _searchInput = new TextBox
            {
                BorderStyle = BorderStyle.None,
                BackColor = Ps3Theme.Surface,
                ForeColor = Ps3Theme.Text,
                Font = new Font("Segoe UI", 9.2f),
                Location = new Point(14, 9),
                Width = 176
            };
            _searchInput.TextChanged += (s, e) => RenderGames();
            searchWrap.Controls.Add(_searchInput);
            header.Controls.Add(searchWrap);

            var btnScan = new PillButton
            {
                Text = "Scan Disc",
                FillA = Ps3Theme.ScanA,
                FillB = Ps3Theme.ScanB,
                ShowBorder = false,
                Size = new Size(92, 34),
                Location = new Point(Width - 424, 24),
                Anchor = AnchorStyles.Top | AnchorStyles.Right
            };
            btnScan.Click += (s, e) => ScanDiscFolder();
            header.Controls.Add(btnScan);

            var btnSaves = MakeHeaderPill("Saves", Width - 324, 68);
            btnSaves.Click += (s, e) => { try { Process.Start("explorer.exe", _gamesDir); } catch { } };
            header.Controls.Add(btnSaves);

            var btnRef = MakeHeaderPill("Refresh", Width - 248, 74);
            btnRef.Click += (s, e) => { RenderGames(); CheckUpdatesAsync(); };
            header.Controls.Add(btnRef);

            var btnDir = MakeHeaderPill("Folder", Width - 166, 68);
            btnDir.Click += (s, e) => { try { Process.Start("explorer.exe", _rootDir); } catch { } };
            header.Controls.Add(btnDir);

            _btnLang = MakeHeaderPill(Lang == "en" ? "BHS: EN" : "BHS: ID", Width - 90, 72);
            _btnLang.Click += (s, e) =>
            {
                _state.language = Lang == "en" ? "id" : "en";
                SaveState();
                _btnLang.Text = Lang == "en" ? "BHS: EN" : "BHS: ID";
                RenderGames();
            };
            header.Controls.Add(_btnLang);

            // Filter bar
            var bar = new Panel { Dock = DockStyle.Top, Height = 52, BackColor = Ps3Theme.Bg };
            Controls.Add(bar);

            _btnAll = MakeTab("Semua (0)", 22, 114, "all");
            _btnFav = MakeTab("\u2605 Favorit (0)", 144, 118, "fav");
            _btnInst = MakeTab("Terpasang (0)", 270, 122, "installed");
            _btnUpd = MakeTab("Update (0)", 400, 102, "update");
            bar.Controls.AddRange(new Control[] { _btnAll, _btnFav, _btnInst, _btnUpd });

            _btnSort = new PillButton
            {
                Text = T("Urut: \u2605 & A\u2013Z", "Sort: \u2605 & A\u2013Z"),
                FillA = Ps3Theme.Card,
                FillB = Ps3Theme.Card,
                BorderColor = Ps3Theme.Border,
                Size = new Size(156, 30),
                Location = new Point(Width - 184, 12),
                Anchor = AnchorStyles.Top | AnchorStyles.Right
            };
            _btnSort.Click += (s, e) =>
            {
                _state.sortBy = _state.sortBy == "fav_az" ? "az" : "fav_az";
                SaveState();
                _btnSort.Text = _state.sortBy == "fav_az" ? T("Urut: \u2605 & A\u2013Z", "Sort: \u2605 & A\u2013Z") : T("Urut: A\u2013Z", "Sort: A\u2013Z");
                RenderGames();
            };
            bar.Controls.Add(_btnSort);

            // Grid (custom manual-scroll grid with WM_SETREDRAW + RedrawWindow — zero tearing!)
            _grid = new SmoothCardGrid
            {
                Dock = DockStyle.Fill,
                BackColor = Ps3Theme.Bg
            };
            Controls.Add(_grid);

            // Footer matching PS2 Native Hub
            var footer = new Panel { Dock = DockStyle.Bottom, Height = 34, BackColor = Ps3Theme.Header };
            footer.Paint += (s, e) =>
            {
                using (var pen = new Pen(Ps3Theme.Border, 1f))
                    e.Graphics.DrawLine(pen, 0, 0, footer.Width, 0);
            };
            Controls.Add(footer);
            footer.Controls.Add(new Label
            {
                Text = "Built by Ricky_Dzm  \u00B7  " + AppVersion + "  \u00B7  The Chill Builder  \u00B7  Ngulik \u00B7 Build \u00B7 Repeat",
                ForeColor = Ps3Theme.Gold,
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleCenter
            });

            header.BringToFront();
            bar.BringToFront();
            footer.BringToFront();
            _grid.BringToFront();
        }

        private PillButton MakeHeaderPill(string text, int x, int w)
        {
            return new PillButton
            {
                Text = text,
                FillA = Color.FromArgb(24, 31, 48),
                FillB = Color.FromArgb(24, 31, 48),
                BorderColor = Ps3Theme.Border,
                Size = new Size(w, 34),
                Location = new Point(x, 24),
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                Font = new Font("Segoe UI", 8.4f, FontStyle.Bold)
            };
        }

        private PillButton MakeTab(string text, int x, int w, string tag)
        {
            var b = new PillButton
            {
                Text = text,
                Tag = tag,
                Location = new Point(x, 12),
                Size = new Size(w, 30),
                Font = new Font("Segoe UI", 8.4f, FontStyle.Bold)
            };
            b.Click += (s, e) => { _filter = tag; RenderGames(); };
            return b;
        }

        private List<CatalogGame> ScanGames()
        {
            var list = new List<CatalogGame>();
            if (!Directory.Exists(_gamesDir)) return list;
            foreach (var dir in Directory.GetDirectories(_gamesDir))
            {
                string gp = Path.Combine(dir, "game.json");
                if (!File.Exists(gp)) continue;
                try
                {
                    var m = _json.Deserialize<HubGameManifest>(File.ReadAllText(gp, Encoding.UTF8));
                    if (m == null) continue;
                    string name = Path.GetFileName(dir);
                    string title = string.IsNullOrEmpty(m.title) ? name : m.title;
                    string serial = string.IsNullOrEmpty(m.serial) ? "PSX" : m.serial;
                    Color a, b; string init;
                    Ps3Theme.LookupColors(title, serial, out a, out b, out init);
                    var cg = new CatalogGame(
                        Regex.Replace(name.ToLowerInvariant(), "[^a-z0-9]+", "-").Trim('-'),
                        name, title, serial, a, b, init);
                    cg.HasDisc = !string.IsNullOrEmpty(m.defaultDisc) && File.Exists(m.defaultDisc);
                    string cht = Path.Combine(dir, "game", "cheats.cht");
                    if (File.Exists(cht))
                    {
                        int cc = 0;
                        foreach (var l in File.ReadAllLines(cht)) if (l.Trim().StartsWith("[")) cc++;
                        cg.CheatCount = cc;
                    }
                    string sv = Path.Combine(dir, "saves");
                    if (Directory.Exists(sv)) cg.StateCount = Directory.GetFiles(sv, "*.state").Length;
                    list.Add(cg);
                }
                catch { }
            }
            return list;
        }

        private void RenderGames()
        {
            var all = ScanGames();
            int favCount = 0, discCount = 0;
            foreach (var g in all)
            {
                if (g.HasDisc) discCount++;
                if (_state.stats.ContainsKey(g.Slug) && _state.stats[g.Slug].favorite) favCount++;
            }

            _subLbl.Text = string.Format("Ricky_Dzm  \u00B7  {0}  \u00B7  {1} game ({2} Disc \u2713)", AppVersion, all.Count, discCount);
            _btnAll.Text = string.Format(T("Semua ({0})", "All ({0})"), all.Count);
            _btnFav.Text = string.Format(T("\u2605 Favorit ({0})", "\u2605 Favorites ({0})"), favCount);
            _btnInst.Text = string.Format(T("Terpasang ({0})", "Installed ({0})"), all.Count);
            _btnUpd.Text = string.Format("Update ({0})", _updateSlugs.Count);

            foreach (var b in new[] { _btnAll, _btnFav, _btnInst, _btnUpd })
            {
                bool active = (string)b.Tag == _filter;
                b.FillA = active ? Ps3Theme.TabA : Ps3Theme.Card;
                b.FillB = active ? Ps3Theme.TabB : Ps3Theme.Card;
                b.ForeColor = active ? Color.FromArgb(20, 14, 6) : Ps3Theme.Text;
                b.ShowBorder = !active;
                b.Invalidate();
            }

            string q = (_searchInput.Text ?? "").Trim().ToLowerInvariant();
            var filtered = new List<CatalogGame>();
            foreach (var g in all)
            {
                bool isFav = _state.stats.ContainsKey(g.Slug) && _state.stats[g.Slug].favorite;
                if (_filter == "fav" && !isFav) continue;
                if (_filter == "update" && !_updateSlugs.Contains(g.Slug)) continue;
                if (!string.IsNullOrEmpty(q) && !g.Title.ToLowerInvariant().Contains(q) && !g.Serial.ToLowerInvariant().Contains(q)) continue;
                filtered.Add(g);
            }

            filtered.Sort((x, y) =>
            {
                if (_state.sortBy == "fav_az")
                {
                    bool fx = _state.stats.ContainsKey(x.Slug) && _state.stats[x.Slug].favorite;
                    bool fy = _state.stats.ContainsKey(y.Slug) && _state.stats[y.Slug].favorite;
                    if (fx != fy) return fy.CompareTo(fx);
                }
                return string.Compare(x.Title, y.Title, StringComparison.OrdinalIgnoreCase);
            });

            var cards = new List<HubCardItem>();
            foreach (var g in filtered)
            {
                string folder = Path.Combine(_gamesDir, g.FolderName);
                GamePlayStat st;
                _state.stats.TryGetValue(g.Slug, out st);
                var card = new HubCardItem(g, folder, st, AppVersion);
                card.OnPlay = x => LaunchGame(x, false);
                card.OnOpenLauncher = x => LaunchGame(x, true);
                card.OnOpenFolder = x => { try { Process.Start("explorer.exe", Path.Combine(_gamesDir, x.FolderName)); } catch { } };
                card.OnToggleFav = x =>
                {
                    if (!_state.stats.ContainsKey(x.Slug)) _state.stats[x.Slug] = new GamePlayStat();
                    _state.stats[x.Slug].favorite = !_state.stats[x.Slug].favorite;
                    SaveState();
                    RenderGames();
                };
                cards.Add(card);
            }
            _grid.SetCards(cards);
        }

        private static string NormalizeKey(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            s = Regex.Replace(s, @"\([^)]*\)", " ");
            return Regex.Replace(s.ToLowerInvariant(), @"[^a-z0-9]+", " ").Trim();
        }

        private void ScanDiscFolder()
        {
            using (var dlg = new FolderBrowserDialog())
            {
                dlg.Description = T("Pilih folder berisi file disc PS3 (.iso / .cue / .chd):", "Select folder containing PS3 disc files (.iso / .cue / .chd):");
                if (!string.IsNullOrEmpty(_state.lastDiscDir) && Directory.Exists(_state.lastDiscDir))
                    dlg.SelectedPath = _state.lastDiscDir;
                else if (Directory.Exists(@"D:\5. GAME Bahasa Indonesia\PS 1"))
                    dlg.SelectedPath = @"D:\5. GAME Bahasa Indonesia\PS 1";
                if (dlg.ShowDialog(this) != DialogResult.OK) return;

                _state.lastDiscDir = dlg.SelectedPath;
                SaveState();

                var discs = new List<string>();
                try
                {
                    foreach (var ext in new[] { "*.cue", "*.iso", "*.chd" })
                        discs.AddRange(Directory.GetFiles(dlg.SelectedPath, ext, SearchOption.AllDirectories));
                }
                catch { }

                int matched = 0, total = 0;
                foreach (var dir in Directory.GetDirectories(_gamesDir))
                {
                    string gp = Path.Combine(dir, "game.json");
                    if (!File.Exists(gp)) continue;
                    total++;
                    try
                    {
                        var m = _json.Deserialize<HubGameManifest>(File.ReadAllText(gp, Encoding.UTF8));
                        if (m == null) continue;
                        string nameKey = NormalizeKey(Path.GetFileName(dir));
                        string titleKey = NormalizeKey(m.title);
                        string best = null;
                        foreach (var fp in discs)
                        {
                            string fnKey = NormalizeKey(Path.GetFileNameWithoutExtension(fp));
                            if (fnKey == nameKey || fnKey == titleKey ||
                                (nameKey.Length >= 5 && fnKey.Contains(nameKey)) ||
                                (titleKey.Length >= 5 && fnKey.Contains(titleKey)))
                            {
                                best = fp;
                                if (fp.EndsWith(".cue", StringComparison.OrdinalIgnoreCase)) break;
                            }
                        }
                        if (best != null)
                        {
                            m.defaultDisc = best;
                            File.WriteAllText(gp, _json.Serialize(m), new UTF8Encoding(false));
                            matched++;
                        }
                    }
                    catch { }
                }
                RenderGames();
                MessageBox.Show(this,
                    string.Format(T("Scan selesai!\nDitemukan {0} file disc.\nTerhubung ke {1} dari {2} game.",
                                    "Scan complete!\nFound {0} disc files.\nLinked {1} of {2} games."), discs.Count, matched, total),
                    "Scan Disc", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        private void CheckUpdatesAsync()
        {
            Task.Factory.StartNew(() =>
            {
                try
                {
                    using (var wc = new WebClient())
                    {
                        wc.Headers.Add("User-Agent", "PS3-Native-PC-Hub/" + AppVersion);
                        wc.Encoding = Encoding.UTF8;
                        string json = wc.DownloadString("https://api.github.com/repos/" + GhRepo + "/releases?per_page=30");
                        var releases = _json.Deserialize<List<Dictionary<string, object>>>(json);
                        if (releases == null) return;

                        var foundSlugs = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                        string hubTag = null, hubUrl = null;
                        foreach (var rel in releases)
                        {
                            string tag = rel.ContainsKey("tag_name") && rel["tag_name"] != null ? rel["tag_name"].ToString() : "";
                            string url = rel.ContainsKey("html_url") && rel["html_url"] != null ? rel["html_url"].ToString() : "";
                            if (tag.StartsWith("ps3-native-hub-", StringComparison.OrdinalIgnoreCase))
                            {
                                string ver = tag.Substring("ps3-native-hub-".Length);
                                if (hubTag == null && !string.Equals(ver, AppVersion, StringComparison.OrdinalIgnoreCase))
                                {
                                    hubTag = ver;
                                    hubUrl = url;
                                }
                            }
                        }

                        if (!IsDisposed && IsHandleCreated)
                        {
                            BeginInvoke((Action)(() =>
                            {
                                _updateSlugs.Clear();
                                foreach (var s in foundSlugs) _updateSlugs.Add(s);
                                _latestHubTag = hubTag;
                                _latestHubUrl = hubUrl;
                                if (_btnUpd != null)
                                    _btnUpd.Text = string.Format("Update ({0})", _updateSlugs.Count + (hubTag != null ? 1 : 0));
                                if (hubTag != null && _subLbl != null)
                                    _subLbl.Text = _subLbl.Text + "  \u00B7  Update: " + hubTag;
                            }));
                        }
                    }
                }
                catch { }
            });
        }

        private void LaunchGame(CatalogGame g, bool forceLauncher)
        {
            string folder = Path.Combine(_gamesDir, g.FolderName);
            string exe = null;
            string gp = Path.Combine(folder, "game.json");
            if (File.Exists(gp))
            {
                try
                {
                    var m = _json.Deserialize<HubGameManifest>(File.ReadAllText(gp, Encoding.UTF8));
                    if (m != null)
                    {
                        string cand = Path.Combine(folder, forceLauncher ? (m.launcher ?? "") : (m.launcher ?? m.runner ?? ""));
                        if (File.Exists(cand)) exe = cand;
                    }
                }
                catch { }
            }
            if (exe == null)
            {
                var exes = Directory.GetFiles(folder, "*Launcher*.exe");
                if (exes.Length > 0) exe = exes[0];
            }
            if (exe == null) return;
            try { Process.Start(new ProcessStartInfo(exe) { WorkingDirectory = folder, UseShellExecute = true }); } catch { }
        }
    }

    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new HubForm());
        }
    }
}
