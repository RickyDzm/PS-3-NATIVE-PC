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
        public string savesDir { get; set; }
        public string defaultDisc { get; set; }
        public string defaultBackend { get; set; }
        public string appVersion { get; set; }
    }

    internal sealed class HubVersionInfo
    {
        public string tag { get; set; }
        public string name { get; set; }
        public long size { get; set; }
        public string updatedAt { get; set; }
    }

    internal sealed class WhatsNewRecord
    {
        public string title { get; set; }
        public string version { get; set; }
        public string notes { get; set; }
    }

    internal sealed class UpdateItem
    {
        public string Kind;       // "hub" or "game"
        public string Slug;
        public string FolderName;
        public string Title;
        public string CurrentTag;
        public string LatestTag;
        public string ReleaseUrl;
        public string AssetUrl;
        public string AssetName;
        public long AssetSize;
        public string UpdatedAt;
        public string Notes;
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
        public string viewMode { get; set; }
        public string accentTheme { get; set; }
        public string lastDiscDir { get; set; }
        public string defaultBackend { get; set; }
        public bool? autoCheckUpdates { get; set; }
        public Dictionary<string, GamePlayStat> stats { get; set; }
    }

    internal sealed class SfoInfo
    {
        public string TitleId { get; set; }
        public string Title { get; set; }
        public string AppVer { get; set; }
    }

    internal sealed class CatalogGame
    {
        public string Slug;
        public string FolderName;
        public string Title;
        public string Serial;
        public string Version;
        public Color AccentA;
        public Color AccentB;
        public string Initials;
        public bool HasDisc;
        public bool IsInstalled;
        public bool IsRemote;
        public string RemoteTag;
        public string AssetUrl;
        public string AssetName;
        public long AssetSize;
        public string ReleaseUrl;
        public string Notes;
        public int CheatCount;
        public int StateCount;
        public long PlaySeconds;
        public DateTime LastPlayedUtc;

        public CatalogGame(string slug, string folderName, string title, string serial, Color a, Color b, string initials)
        {
            Slug = slug;
            FolderName = folderName;
            Title = title;
            Serial = serial;
            AccentA = a;
            AccentB = b;
            Initials = initials;
            LastPlayedUtc = DateTime.MinValue;
        }
    }

    internal static class ParamSfoReader
    {
        public static SfoInfo TryRead(string path)
        {
            try
            {
                if (!File.Exists(path)) return null;
                byte[] data = File.ReadAllBytes(path);
                if (data.Length < 20) return null;
                // Magic: 0x00 'P' 'S' 'F'
                if (data[0] != 0x00 || data[1] != 0x50 || data[2] != 0x53 || data[3] != 0x46) return null;
                uint keyTableStart = BitConverter.ToUInt32(data, 8);
                uint dataTableStart = BitConverter.ToUInt32(data, 12);
                uint entryCount = BitConverter.ToUInt32(data, 16);
                if (entryCount > 512) return null;

                var info = new SfoInfo();
                for (uint i = 0; i < entryCount; i++)
                {
                    int off = 20 + (int)(i * 16);
                    if (off + 16 > data.Length) break;
                    ushort keyOff = BitConverter.ToUInt16(data, off);
                    ushort fmt = BitConverter.ToUInt16(data, off + 2);
                    uint len = BitConverter.ToUInt32(data, off + 4);
                    uint valOff = BitConverter.ToUInt32(data, off + 12);

                    int ks = (int)keyTableStart + keyOff;
                    if (ks < 0 || ks >= data.Length) continue;
                    int ke = ks;
                    while (ke < data.Length && data[ke] != 0) ke++;
                    string key = Encoding.UTF8.GetString(data, ks, ke - ks);

                    if (fmt == 0x0204 || fmt == 0x0004)
                    {
                        int vs = (int)dataTableStart + (int)valOff;
                        if (vs < 0 || vs >= data.Length) continue;
                        int vl = (int)Math.Min(len, (uint)(data.Length - vs));
                        string val = Encoding.UTF8.GetString(data, vs, vl).TrimEnd('\0').Replace("\r", " ").Replace("\n", " ").Trim();
                        if (key == "TITLE_ID") info.TitleId = val;
                        else if (key == "TITLE") info.Title = val;
                        else if (key == "APP_VER") info.AppVer = val;
                    }
                }
                if (string.IsNullOrEmpty(info.TitleId) && string.IsNullOrEmpty(info.Title)) return null;
                return info;
            }
            catch { return null; }
        }

        public static string CheckEbootState(string ebootPath)
        {
            try
            {
                if (!File.Exists(ebootPath)) return "missing";
                byte[] hdr = new byte[4];
                using (var fs = new FileStream(ebootPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                {
                    if (fs.Read(hdr, 0, 4) < 4) return "unknown";
                }
                if (hdr[0] == 0x7F && hdr[1] == (byte)'E' && hdr[2] == (byte)'L' && hdr[3] == (byte)'F') return "ELF";
                if (hdr[0] == (byte)'S' && hdr[1] == (byte)'C' && hdr[2] == (byte)'E' && hdr[3] == 0x00) return "SELF";
                return "other";
            }
            catch { return "unknown"; }
        }
    }

    internal static class Ps3Theme
    {
        // PS3 XMB Obsidian + Electric PlayStation Blue palette
        public static readonly Color Bg = Color.FromArgb(9, 12, 20);
        public static readonly Color Header = Color.FromArgb(13, 18, 30);
        public static readonly Color Strip = Color.FromArgb(11, 16, 28);
        public static readonly Color Card = Color.FromArgb(17, 23, 38);
        public static readonly Color CardHover = Color.FromArgb(22, 31, 52);
        public static readonly Color Surface = Color.FromArgb(14, 20, 34);
        public static readonly Color Border = Color.FromArgb(35, 46, 70);
        public static Color BorderHover = Color.FromArgb(0, 162, 255);
        public static readonly Color Text = Color.FromArgb(238, 244, 252);
        public static readonly Color Muted = Color.FromArgb(142, 158, 186);
        public static Color Accent = Color.FromArgb(0, 156, 255);
        public static Color AccentBright = Color.FromArgb(56, 204, 255);
        public static Color AccentDeep = Color.FromArgb(0, 92, 208);

        public static void ApplyAccentTheme(string theme)
        {
            switch ((theme ?? "blue").ToLowerInvariant())
            {
                case "graphite":
                    AccentDeep = Color.FromArgb(62, 74, 96);
                    Accent = Color.FromArgb(108, 126, 156);
                    AccentBright = Color.FromArgb(178, 198, 228);
                    BorderHover = AccentBright;
                    break;
                case "purple":
                    AccentDeep = Color.FromArgb(92, 52, 192);
                    Accent = Color.FromArgb(142, 88, 248);
                    AccentBright = Color.FromArgb(196, 148, 255);
                    BorderHover = AccentBright;
                    break;
                default:
                    AccentDeep = Color.FromArgb(0, 92, 208);
                    Accent = Color.FromArgb(0, 156, 255);
                    AccentBright = Color.FromArgb(56, 204, 255);
                    BorderHover = AccentBright;
                    break;
            }
        }
        public static readonly Color Gold = Color.FromArgb(244, 198, 92);
        public static readonly Color Ok = Color.FromArgb(52, 224, 152);
        public static readonly Color Warn = Color.FromArgb(248, 178, 56);

        private static readonly Color[][] PalettePool = new[]
        {
            new[] { Color.FromArgb(0, 132, 255), Color.FromArgb(56, 212, 255) },
            new[] { Color.FromArgb(72, 118, 255), Color.FromArgb(164, 92, 255) },
            new[] { Color.FromArgb(0, 178, 214), Color.FromArgb(52, 224, 156) },
            new[] { Color.FromArgb(238, 86, 74), Color.FromArgb(250, 166, 62) },
            new[] { Color.FromArgb(46, 156, 255), Color.FromArgb(244, 198, 92) },
            new[] { Color.FromArgb(212, 72, 136), Color.FromArgb(78, 164, 255) },
        };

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
            string key = ((title ?? "") + "|" + (serial ?? "")).ToUpperInvariant();
            int h = 0;
            for (int i = 0; i < key.Length; i++) h = (h * 31 + key[i]) & 0x7FFFFFFF;
            var pair = PalettePool[h % PalettePool.Length];
            a = pair[0];
            b = pair[1];

            var clean = Regex.Replace(title ?? "PS3", @"[^A-Za-z0-9 ]", "").Trim();
            var parts = clean.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length >= 2)
                initials = (parts[0].Substring(0, 1) + parts[1].Substring(0, 1)).ToUpperInvariant();
            else if (clean.Length >= 2)
                initials = clean.Substring(0, 2).ToUpperInvariant();
            else
                initials = "P3";
        }

        public static string FormatPlaytime(long seconds)
        {
            if (seconds < 60) return seconds > 0 ? seconds + "d" : "0m";
            long mins = seconds / 60;
            if (mins < 60) return mins + "m";
            long hrs = mins / 60;
            mins %= 60;
            return mins > 0 ? string.Format("{0}j {1}m", hrs, mins) : hrs + "j";
        }
    }

    internal sealed class PillButton : Control
    {
        public Color FillA = Ps3Theme.Card;
        public Color FillB = Ps3Theme.Card;
        public Color BorderColor = Ps3Theme.Border;
        public Color HoverBorderColor = Ps3Theme.Accent;
        public bool ShowBorder = true;
        public float CornerRadius = -1f;
        private bool _hover, _down;

        public PillButton()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                     ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            ForeColor = Ps3Theme.Text;
            Font = new Font("Segoe UI", 8.6f, FontStyle.Bold);
            Cursor = Cursors.Hand;
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; _down = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { if (e.Button == MouseButtons.Left) { _down = true; Invalidate(); } base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { _down = false; Invalidate(); base.OnMouseUp(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            var rect = new RectangleF(0.5f, 0.5f, Width - 2f, Height - 2f);
            if (rect.Width < 2 || rect.Height < 2) return;
            using (var path = CornerRadius > 0 ? Ps3Theme.RoundRect(rect, CornerRadius) : Ps3Theme.Pill(rect))
            using (var br = new LinearGradientBrush(rect, FillA, FillB, 0f))
            {
                g.FillPath(br, path);
                if (_hover || _down)
                {
                    using (var ov = new SolidBrush(Color.FromArgb(_down ? 44 : 26, 255, 255, 255)))
                        g.FillPath(ov, path);
                }
                if (ShowBorder)
                {
                    using (var pen = new Pen(_hover ? HoverBorderColor : BorderColor, _hover ? 1.2f : 1f))
                        g.DrawPath(pen, path);
                }
            }
            TextRenderer.DrawText(g, Text, Font, ClientRectangle, ForeColor,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }
    }

    internal sealed class HubCardItem : IDisposable
    {
        public const int CardW = 322;
        public const int CardH = 266;
        public const int ImgH = 152;

        public CatalogGame Game;
        public string FolderPath;
        public bool IsFav;
        public bool HasUpdate;
        public string AppVersion;
        public string StatusBadge;
        public string PlaytimeLabel;
        public Bitmap BaseBmp;
        public Rectangle Bounds;
        public Rectangle FavRect;
        public Rectangle PlayRect;
        public Rectangle MenuRect;
        public Rectangle DirRect;

        public Action<CatalogGame> OnPlay;
        public Action<CatalogGame> OnOpenLauncher;
        public Action<CatalogGame> OnOpenFolder;
        public Action<CatalogGame> OnToggleFav;
        public Action<CatalogGame, Point> OnContextMenu;

        private Image _banner;
        private Image _icon;

        public HubCardItem(CatalogGame g, string folderPath, GamePlayStat stat, string appVer, bool hasUpdate)
        {
            Game = g;
            FolderPath = folderPath;
            AppVersion = appVer;
            IsFav = stat != null && stat.favorite;
            HasUpdate = hasUpdate;
            PlaytimeLabel = (stat != null && stat.playSeconds > 0) ? Ps3Theme.FormatPlaytime(stat.playSeconds) : "";
            StatusBadge = g.IsRemote ? "KATALOG" : (g.HasDisc ? "DISC \u2713" : (g.IsInstalled ? "SIAP" : "BELUM"));

            string bp = Path.Combine(folderPath, "game", "banner.jpg");
            if (!File.Exists(bp)) bp = Path.Combine(folderPath, "game", "banner.png");
            if (File.Exists(bp))
            {
                try { using (var fs = new FileStream(bp, FileMode.Open, FileAccess.Read, FileShare.ReadWrite)) using (var t = Image.FromStream(fs)) _banner = new Bitmap(t); } catch { }
            }
            string ip = Path.Combine(folderPath, "game", "icon.ico");
            if (File.Exists(ip))
            {
                try { using (var ico = new Icon(ip, 64, 64)) _icon = ico.ToBitmap(); } catch { }
            }

            FavRect = new Rectangle(CardW - 38, 10, 28, 28);
            PlayRect = new Rectangle(12, CardH - 42, 198, 30);
            MenuRect = new Rectangle(216, CardH - 42, 54, 30);
            DirRect = new Rectangle(276, CardH - 42, 34, 30);

            BuildBaseBitmap();
        }

        private void BuildBaseBitmap()
        {
            BaseBmp = new Bitmap(CardW, CardH);
            using (var g = Graphics.FromImage(BaseBmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
                g.Clear(Ps3Theme.Bg);

                var cardRect = new RectangleF(0.5f, 0.5f, CardW - 1f, CardH - 1f);
                using (var cpath = Ps3Theme.RoundRect(cardRect, 14f))
                using (var cbr = new SolidBrush(Ps3Theme.Card))
                    g.FillPath(cbr, cpath);

                var imgRect = new RectangleF(1, 1, CardW - 2, ImgH);
                using (var topPath = Ps3Theme.RoundTop(imgRect, 13f))
                {
                    g.SetClip(topPath);
                    if (_banner != null)
                    {
                        float s = Math.Max(imgRect.Width / _banner.Width, imgRect.Height / _banner.Height);
                        float dw = _banner.Width * s, dh = _banner.Height * s;
                        g.DrawImage(_banner, imgRect.X + (imgRect.Width - dw) / 2f, imgRect.Y + (imgRect.Height - dh) / 2f, dw, dh);
                    }
                    else
                    {
                        using (var lbr = new LinearGradientBrush(imgRect,
                            Color.FromArgb(225, Game.AccentA.R / 2, Game.AccentA.G / 2, Game.AccentA.B / 2),
                            Color.FromArgb(245, 10, 14, 24), 24f))
                            g.FillRectangle(lbr, imgRect);
                        using (var gp = new GraphicsPath())
                        {
                            gp.AddEllipse(imgRect.Width * 0.42f, -35f, 230f, 230f);
                            using (var pgb = new PathGradientBrush(gp))
                            {
                                pgb.CenterColor = Color.FromArgb(105, Game.AccentB);
                                pgb.SurroundColors = new[] { Color.Transparent };
                                g.FillPath(pgb, gp);
                            }
                        }
                        using (var pen = new Pen(Color.FromArgb(30, 255, 255, 255), 1.6f))
                        {
                            g.DrawBezier(pen, -20, 118, 80, 72, 220, 142, 340, 86);
                            g.DrawBezier(pen, -20, 134, 95, 96, 210, 154, 340, 102);
                        }
                    }

                    using (var shade = new LinearGradientBrush(new RectangleF(0, ImgH - 72, CardW, 74),
                        Color.FromArgb(0, 17, 23, 38), Color.FromArgb(250, 17, 23, 38), 90f))
                        g.FillRectangle(shade, 0, ImgH - 72, CardW, 74);
                    g.ResetClip();
                }

                // Top-left status badge
                Color badgeCol = Game.IsRemote ? Ps3Theme.AccentBright : (Game.HasDisc ? Ps3Theme.Ok : (Game.IsInstalled ? Ps3Theme.AccentBright : Ps3Theme.Warn));
                var badgeRect = new RectangleF(10, 10, 72, 21);
                using (var bp = Ps3Theme.Pill(badgeRect))
                using (var br = new SolidBrush(Color.FromArgb(210, 9, 12, 20)))
                using (var pen = new Pen(Color.FromArgb(110, badgeCol), 1f))
                {
                    g.FillPath(br, bp);
                    g.DrawPath(pen, bp);
                }
                using (var fB = new Font("Segoe UI", 6.8f, FontStyle.Bold))
                    TextRenderer.DrawText(g, StatusBadge, fB, Rectangle.Round(badgeRect), badgeCol,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);

                if (HasUpdate)
                {
                    var updRect = new RectangleF(88, 10, 62, 21);
                    using (var up = Ps3Theme.Pill(updRect))
                    using (var ub = new SolidBrush(Color.FromArgb(230, 0, 116, 228)))
                        g.FillPath(ub, up);
                    using (var fU = new Font("Segoe UI", 6.6f, FontStyle.Bold))
                        TextRenderer.DrawText(g, "UPDATE", fU, Rectangle.Round(updRect), Color.White,
                            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                }

                // Icon / Emblem
                var iRect = new RectangleF(14, 100, 44, 44);
                if (_icon != null)
                {
                    using (var ip = Ps3Theme.RoundRect(iRect, 9f))
                    {
                        g.SetClip(ip);
                        g.DrawImage(_icon, iRect);
                        g.ResetClip();
                        using (var pen = new Pen(Color.FromArgb(140, 255, 255, 255), 1.2f))
                            g.DrawPath(pen, ip);
                    }
                }
                else
                {
                    using (var ip = Ps3Theme.RoundRect(iRect, 11f))
                    using (var ibg = new LinearGradientBrush(iRect, Game.AccentA, Game.AccentB, 45f))
                    using (var ipen = new Pen(Color.FromArgb(200, 255, 255, 255), 1.5f))
                    {
                        g.FillPath(ibg, ip);
                        g.DrawPath(ipen, ip);
                    }
                    using (var fI = new Font("Segoe UI", 12.5f, FontStyle.Bold))
                        TextRenderer.DrawText(g, Game.Initials, fI, Rectangle.Round(iRect), Color.White,
                            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                }

                // Title & meta
                using (var fTitle = new Font("Segoe UI", 11f, FontStyle.Bold))
                    TextRenderer.DrawText(g, Game.Title, fTitle, new Rectangle(14, 158, CardW - 28, 24), Ps3Theme.Text,
                        TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

                string meta = string.Format("{0}  \u00B7  {1}", Game.Serial, string.IsNullOrEmpty(Game.Version) ? AppVersion : Game.Version);
                if (!string.IsNullOrEmpty(PlaytimeLabel)) meta += "  \u00B7  " + PlaytimeLabel;
                using (var fMeta = new Font("Segoe UI", 8.1f))
                    TextRenderer.DrawText(g, meta, fMeta, new Rectangle(14, 182, CardW - 28, 18), Ps3Theme.Muted,
                        TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);

                // Feature chips
                var chips = new List<string>();
                if (Game.IsRemote && Game.AssetSize > 0)
                    chips.Add(string.Format("{0:0.0} MB", Game.AssetSize / (1024.0 * 1024.0)));
                else
                {
                    if (Game.CheatCount > 0) chips.Add(Game.CheatCount + " Patch");
                    if (Game.StateCount > 0) chips.Add(Game.StateCount + " Save");
                }
                chips.Add("Native x64");
                float cx = 14f;
                using (var fChip = new Font("Segoe UI", 7.1f, FontStyle.Bold))
                {
                    foreach (var ch in chips)
                    {
                        int cw = TextRenderer.MeasureText(ch, fChip).Width + 12;
                        var cr = new RectangleF(cx, 202, cw, 19);
                        using (var cp = Ps3Theme.Pill(cr))
                        using (var cbg = new SolidBrush(Color.FromArgb(24, 34, 56)))
                        using (var cpen = new Pen(Color.FromArgb(52, 74, 110), 1f))
                        {
                            g.FillPath(cbg, cp);
                            g.DrawPath(cpen, cp);
                        }
                        TextRenderer.DrawText(g, ch, fChip, Rectangle.Round(cr), Color.FromArgb(174, 206, 246),
                            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                        cx += cw + 6f;
                    }
                }
            }
        }

        public void Dispose()
        {
            if (BaseBmp != null) { BaseBmp.Dispose(); BaseBmp = null; }
            if (_banner != null) { _banner.Dispose(); _banner = null; }
            if (_icon != null) { _icon.Dispose(); _icon = null; }
        }
    }

    internal sealed class SmoothCardGrid : Control
    {
        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);
        private const int WM_SETREDRAW = 0x000B;

        public Action OnEmptyScan;
        public Action OnEmptyOpenGames;
        public Action OnEmptyOpenReleases;
        public Action OnEmptyResetFilter;
        public string EmptyTitle = "";
        public string EmptySubtitle = "";
        public bool IsFilteredEmpty;
        public Func<string, string, string> Translate = (id, en) => id;

        private readonly List<HubCardItem> _cards = new List<HubCardItem>();
        private int _scrollY;
        private int _maxScroll;
        private int _hoverIdx = -1;
        private int _hoverBtn = -1;
        private int _hoverEmptyBtn = -1;
        private int _selectedIdx = -1;
        private int _cols = 1;
        public bool ListMode;
        private const int ListRowH = 62;
        private const int ListGap = 8;

        public void MoveSelection(Keys key)
        {
            if (_cards.Count == 0) return;
            if (_selectedIdx < 0) _selectedIdx = 0;
            else if (key == Keys.Right) _selectedIdx = Math.Min(_cards.Count - 1, _selectedIdx + 1);
            else if (key == Keys.Left) _selectedIdx = Math.Max(0, _selectedIdx - 1);
            else if (key == Keys.Down) _selectedIdx = Math.Min(_cards.Count - 1, _selectedIdx + _cols);
            else if (key == Keys.Up) _selectedIdx = Math.Max(0, _selectedIdx - _cols);
            var cb = _cards[_selectedIdx].Bounds;
            if (cb.Top < _scrollY) _scrollY = Math.Max(0, cb.Top - 16);
            else if (cb.Bottom > _scrollY + Height) _scrollY = Math.Min(_maxScroll, cb.Bottom - Height + 16);
            Invalidate();
        }

        public bool ActivateSelection()
        {
            if (_selectedIdx < 0 || _selectedIdx >= _cards.Count) return false;
            var c = _cards[_selectedIdx];
            if (c.OnPlay != null) c.OnPlay(c.Game);
            return true;
        }

        public void ClearSelection()
        {
            if (_selectedIdx != -1) { _selectedIdx = -1; Invalidate(); }
        }

        private Rectangle _emptyBtnPrimary;
        private Rectangle _emptyBtnSec1;
        private Rectangle _emptyBtnSec2;

        private readonly Font _fontPlay = new Font("Segoe UI", 8.6f, FontStyle.Bold);
        private readonly Font _fontBtn = new Font("Segoe UI", 8.2f, FontStyle.Bold);
        private readonly Font _fontFav = new Font("Segoe UI Symbol", 11.5f);
        private readonly Font _fontEmptyTitle = new Font("Segoe UI", 16f, FontStyle.Bold);
        private readonly Font _fontEmptySub = new Font("Segoe UI", 9.6f);

        public SmoothCardGrid()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Ps3Theme.Bg;
        }

        public void SetCards(List<HubCardItem> cards)
        {
            if (IsHandleCreated) SendMessage(Handle, WM_SETREDRAW, IntPtr.Zero, IntPtr.Zero);
            foreach (var c in _cards) c.Dispose();
            _cards.Clear();
            _cards.AddRange(cards);
            _scrollY = 0;
            _hoverIdx = -1;
            _hoverBtn = -1;
            _selectedIdx = -1;
            LayoutGrid();
            if (IsHandleCreated)
            {
                SendMessage(Handle, WM_SETREDRAW, new IntPtr(1), IntPtr.Zero);
                Invalidate();
            }
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            LayoutGrid();
            Invalidate();
        }

        private void LayoutGrid()
        {
            if (ListMode)
            {
                int padX = 24, padY = 14;
                int rw = Math.Max(420, Width - padX * 2);
                _cols = 1;
                for (int i = 0; i < _cards.Count; i++)
                {
                    _cards[i].Bounds = new Rectangle(padX, padY + i * (ListRowH + ListGap), rw, ListRowH);
                    _cards[i].FavRect = new Rectangle(rw - 296, 17, 28, 28);
                    _cards[i].PlayRect = new Rectangle(rw - 258, 16, 134, 30);
                    _cards[i].MenuRect = new Rectangle(rw - 116, 16, 62, 30);
                    _cards[i].DirRect = new Rectangle(rw - 46, 16, 34, 30);
                }
                int ch = padY * 2 + _cards.Count * ListRowH + Math.Max(0, _cards.Count - 1) * ListGap;
                _maxScroll = Math.Max(0, ch - Height);
                if (_scrollY > _maxScroll) _scrollY = _maxScroll;
                return;
            }
            int gpadX = 24, gpadY = 16, gap = 18;
            int availW = Math.Max(HubCardItem.CardW, Width - gpadX * 2);
            int cols = Math.Max(1, (availW + gap) / (HubCardItem.CardW + gap));
            _cols = cols;
            int totalW = cols * HubCardItem.CardW + (cols - 1) * gap;
            int startX = Math.Max(gpadX, (Width - totalW) / 2);

            for (int i = 0; i < _cards.Count; i++)
            {
                int row = i / cols;
                int col = i % cols;
                _cards[i].Bounds = new Rectangle(
                    startX + col * (HubCardItem.CardW + gap),
                    gpadY + row * (HubCardItem.CardH + gap),
                    HubCardItem.CardW, HubCardItem.CardH);
                _cards[i].FavRect = new Rectangle(HubCardItem.CardW - 38, 10, 28, 28);
                _cards[i].PlayRect = new Rectangle(12, HubCardItem.CardH - 42, 198, 30);
                _cards[i].MenuRect = new Rectangle(216, HubCardItem.CardH - 42, 54, 30);
                _cards[i].DirRect = new Rectangle(276, HubCardItem.CardH - 42, 34, 30);
            }
            int rows = (_cards.Count + cols - 1) / cols;
            int contentH = gpadY * 2 + rows * HubCardItem.CardH + Math.Max(0, rows - 1) * gap;
            _maxScroll = Math.Max(0, contentH - Height);
            if (_scrollY > _maxScroll) _scrollY = _maxScroll;
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            if (_cards.Count == 0) return;
            _scrollY -= Math.Sign(e.Delta) * 72;
            if (_scrollY < 0) _scrollY = 0;
            if (_scrollY > _maxScroll) _scrollY = _maxScroll;
            Invalidate();
            base.OnMouseWheel(e);
        }

        private void HitTest(Point pt, out int idx, out int btn)
        {
            idx = -1; btn = -1;
            int y = pt.Y + _scrollY;
            for (int i = 0; i < _cards.Count; i++)
            {
                var c = _cards[i];
                if (!c.Bounds.Contains(pt.X, y)) continue;
                idx = i;
                int lx = pt.X - c.Bounds.X, ly = y - c.Bounds.Y;
                if (c.FavRect.Contains(lx, ly)) btn = 0;
                else if (c.PlayRect.Contains(lx, ly)) btn = 1;
                else if (c.MenuRect.Contains(lx, ly)) btn = 2;
                else if (c.DirRect.Contains(lx, ly)) btn = 3;
                return;
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (_cards.Count == 0)
            {
                int eb = -1;
                if (_emptyBtnPrimary.Contains(e.Location)) eb = 0;
                else if (_emptyBtnSec1.Contains(e.Location)) eb = 1;
                else if (_emptyBtnSec2.Contains(e.Location)) eb = 2;
                if (eb != _hoverEmptyBtn)
                {
                    _hoverEmptyBtn = eb;
                    Cursor = eb >= 0 ? Cursors.Hand : Cursors.Default;
                    Invalidate();
                }
                return;
            }
            int idx, btn;
            HitTest(e.Location, out idx, out btn);
            if (idx != _hoverIdx || btn != _hoverBtn)
            {
                _hoverIdx = idx; _hoverBtn = btn;
                Cursor = idx >= 0 ? Cursors.Hand : Cursors.Default;
                Invalidate();
            }
            base.OnMouseMove(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            _hoverIdx = -1; _hoverBtn = -1; _hoverEmptyBtn = -1;
            Cursor = Cursors.Default;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Right && _cards.Count > 0)
            {
                int rIdx, rBtn;
                HitTest(e.Location, out rIdx, out rBtn);
                if (rIdx >= 0 && _cards[rIdx].OnContextMenu != null)
                {
                    _selectedIdx = rIdx;
                    Invalidate();
                    _cards[rIdx].OnContextMenu(_cards[rIdx].Game, PointToScreen(e.Location));
                }
                return;
            }
            if (e.Button != MouseButtons.Left) return;
            if (_cards.Count == 0)
            {
                if (_emptyBtnPrimary.Contains(e.Location))
                {
                    if (IsFilteredEmpty && OnEmptyResetFilter != null) OnEmptyResetFilter();
                    else if (OnEmptyScan != null) OnEmptyScan();
                }
                else if (_emptyBtnSec1.Contains(e.Location) && OnEmptyOpenGames != null) OnEmptyOpenGames();
                else if (_emptyBtnSec2.Contains(e.Location) && OnEmptyOpenReleases != null) OnEmptyOpenReleases();
                return;
            }
            int idx, btn;
            HitTest(e.Location, out idx, out btn);
            if (idx < 0) return;
            var g = _cards[idx].Game;
            if (btn == 0 && _cards[idx].OnToggleFav != null) _cards[idx].OnToggleFav(g);
            else if (btn == 2 && _cards[idx].OnOpenLauncher != null) _cards[idx].OnOpenLauncher(g);
            else if (btn == 3 && _cards[idx].OnOpenFolder != null) _cards[idx].OnOpenFolder(g);
            else if (_cards[idx].OnPlay != null) _cards[idx].OnPlay(g);
        }

        private void DrawCardButton(Graphics g, Rectangle rect, string text, Font font, Color fg, Color fillA, Color fillB,
            bool border, Color borderCol, bool hover, float rad)
        {
            var rf = new RectangleF(rect.X, rect.Y, rect.Width, rect.Height);
            using (var path = Ps3Theme.RoundRect(rf, rad))
            using (var br = new LinearGradientBrush(rf, fillA, fillB, 0f))
            {
                g.FillPath(br, path);
                if (hover)
                    using (var ov = new SolidBrush(Color.FromArgb(34, 255, 255, 255)))
                        g.FillPath(ov, path);
                if (border)
                    using (var pen = new Pen(borderCol, 1f))
                        g.DrawPath(pen, path);
            }
            TextRenderer.DrawText(g, text, font, rect, fg,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
        }

        private void PaintEmptyState(Graphics g)
        {
            // Ambient XMB wave background
            using (var gp = new GraphicsPath())
            {
                gp.AddEllipse(Width / 2f - 280, Height / 2f - 210, 560, 420);
                using (var pgb = new PathGradientBrush(gp))
                {
                    pgb.CenterColor = Color.FromArgb(46, 0, 148, 255);
                    pgb.SurroundColors = new[] { Color.Transparent };
                    g.FillPath(pgb, gp);
                }
            }
            using (var wavePen1 = new Pen(Color.FromArgb(24, 56, 198, 255), 1.8f))
            using (var wavePen2 = new Pen(Color.FromArgb(14, 160, 210, 255), 1.2f))
            {
                int my = Height / 2 + 120;
                g.DrawBezier(wavePen1, -40, my + 20, Width * 0.28f, my - 90, Width * 0.68f, my + 90, Width + 40, my - 30);
                g.DrawBezier(wavePen2, -40, my + 50, Width * 0.35f, my - 50, Width * 0.72f, my + 110, Width + 40, my);
            }

            int cw = Math.Min(640, Width - 64);
            int ch = 264;
            int cx = (Width - cw) / 2;
            int cy = Math.Max(28, (Height - ch) / 2 - 14);
            var cardRect = new RectangleF(cx, cy, cw, ch);

            using (var cp = Ps3Theme.RoundRect(cardRect, 18f))
            using (var bg = new LinearGradientBrush(cardRect, Color.FromArgb(232, 16, 22, 36), Color.FromArgb(238, 12, 16, 28), 90f))
            using (var pen = new Pen(Color.FromArgb(64, 56, 168, 255), 1.2f))
            {
                g.FillPath(bg, cp);
                g.DrawPath(pen, cp);
            }

            // Emblem badge
            var em = new RectangleF(Width / 2f - 30, cy + 28, 60, 60);
            using (var ep = Ps3Theme.RoundRect(em, 16f))
            using (var ebg = new LinearGradientBrush(em, Ps3Theme.AccentDeep, Ps3Theme.AccentBright, 45f))
            using (var epen = new Pen(Color.FromArgb(140, 255, 255, 255), 1.2f))
            {
                g.FillPath(ebg, ep);
                g.DrawPath(epen, ep);
            }
            using (var fEm = new Font("Segoe UI", 17f, FontStyle.Bold))
                TextRenderer.DrawText(g, "PS3", fEm, Rectangle.Round(em), Color.White,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);

            TextRenderer.DrawText(g, EmptyTitle, _fontEmptyTitle, new Rectangle(cx + 28, cy + 102, cw - 56, 32), Ps3Theme.Text,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);

            TextRenderer.DrawText(g, EmptySubtitle, _fontEmptySub, new Rectangle(cx + 44, cy + 138, cw - 88, 46), Ps3Theme.Muted,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.Top | TextFormatFlags.WordBreak);

            int by = cy + 198;
            int bw1 = 178, bw2 = 160, bw3 = 148, gap = 12;
            int total = bw1 + bw2 + bw3 + gap * 2;
            int bx = (Width - total) / 2;

            _emptyBtnPrimary = new Rectangle(bx, by, bw1, 36);
            _emptyBtnSec1 = new Rectangle(bx + bw1 + gap, by, bw2, 36);
            _emptyBtnSec2 = new Rectangle(bx + bw1 + gap + bw2 + gap, by, bw3, 36);

            string pText = IsFilteredEmpty ? Translate("Reset Filter", "Reset Filter") : Translate("Scan Folder PS3", "Scan PS3 Folder");
            DrawCardButton(g, _emptyBtnPrimary, pText, _fontPlay, Color.White,
                Ps3Theme.AccentDeep, Ps3Theme.Accent, false, Color.Empty, _hoverEmptyBtn == 0, 18f);

            DrawCardButton(g, _emptyBtnSec1, Translate("Buka Folder Games", "Open Games Folder"), _fontBtn, Ps3Theme.Text,
                Color.FromArgb(24, 34, 54), Color.FromArgb(24, 34, 54), true, Ps3Theme.Border, _hoverEmptyBtn == 1, 18f);

            DrawCardButton(g, _emptyBtnSec2, "GitHub Releases", _fontBtn, Ps3Theme.Text,
                Color.FromArgb(24, 34, 54), Color.FromArgb(24, 34, 54), true, Ps3Theme.Border, _hoverEmptyBtn == 2, 18f);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            g.Clear(Ps3Theme.Bg);

            if (_cards.Count == 0)
            {
                PaintEmptyState(g);
                return;
            }

            for (int i = 0; i < _cards.Count; i++)
            {
                var c = _cards[i];
                int dy = c.Bounds.Y - _scrollY;
                if (dy + c.Bounds.Height < 0 || dy > Height) continue;

                bool isCardHover = (i == _hoverIdx) || (i == _selectedIdx);
                if (ListMode)
                {
                    var rf = new RectangleF(c.Bounds.X + 0.5f, dy + 0.5f, c.Bounds.Width - 1f, c.Bounds.Height - 1f);
                    using (var rp = Ps3Theme.RoundRect(rf, 12f))
                    using (var bg = new SolidBrush(isCardHover ? Ps3Theme.CardHover : Ps3Theme.Card))
                    using (var pen = new Pen(isCardHover ? c.Game.AccentB : Ps3Theme.Border, i == _selectedIdx ? 2f : (isCardHover ? 1.4f : 1f)))
                    {
                        g.FillPath(bg, rp);
                        g.DrawPath(pen, rp);
                    }
                    // Accent bar
                    using (var ab = new SolidBrush(c.Game.AccentA))
                        g.FillRectangle(ab, c.Bounds.X + 1, dy + 12, 4, c.Bounds.Height - 24);
                    // Initials badge
                    var ir = new RectangleF(c.Bounds.X + 16, dy + 12, 38, 38);
                    using (var ip = Ps3Theme.RoundRect(ir, 9f))
                    using (var ibg = new LinearGradientBrush(ir, c.Game.AccentA, c.Game.AccentB, 45f))
                        g.FillPath(ibg, ip);
                    TextRenderer.DrawText(g, c.Game.Initials, _fontPlay, Rectangle.Round(ir), Color.White,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);

                    int tx = c.Bounds.X + 66;
                    int tw = Math.Max(120, c.Bounds.Width - 380);
                    TextRenderer.DrawText(g, c.Game.Title, _fontPlay, new Rectangle(tx, dy + 11, tw, 22), Ps3Theme.Text,
                        TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                    string lm = string.Format("{0}  \u00B7  {1}", c.Game.Serial, c.StatusBadge);
                    if (!string.IsNullOrEmpty(c.PlaytimeLabel)) lm += "  \u00B7  " + c.PlaytimeLabel;
                    TextRenderer.DrawText(g, lm, _fontBtn, new Rectangle(tx, dy + 33, tw, 18), Ps3Theme.Muted,
                        TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                }
                else
                {
                    g.DrawImageUnscaled(c.BaseBmp, c.Bounds.X, dy);
                    var borderRect = new RectangleF(c.Bounds.X + 0.5f, dy + 0.5f, c.Bounds.Width - 1f, c.Bounds.Height - 1f);
                    using (var bp = Ps3Theme.RoundRect(borderRect, 14f))
                    using (var pen = new Pen(isCardHover ? c.Game.AccentB : Ps3Theme.Border, i == _selectedIdx ? 2f : (isCardHover ? 1.5f : 1f)))
                        g.DrawPath(pen, bp);
                }

                var fr = new Rectangle(c.Bounds.X + c.FavRect.X, dy + c.FavRect.Y, c.FavRect.Width, c.FavRect.Height);
                DrawCardButton(g, fr, c.IsFav ? "\u2605" : "\u2606", _fontFav,
                    c.IsFav ? Ps3Theme.Gold : Color.FromArgb(215, 226, 244),
                    Color.FromArgb(190, 9, 12, 20), Color.FromArgb(190, 9, 12, 20),
                    true, Color.FromArgb(80, 255, 255, 255), isCardHover && _hoverBtn == 0, 14f);

                var pr = new Rectangle(c.Bounds.X + c.PlayRect.X, dy + c.PlayRect.Y, c.PlayRect.Width, c.PlayRect.Height);
                string pLabel = c.Game.IsRemote ? ("\u2B07  " + Translate("Pasang", "Install")) : ("\u25B6  " + Translate("Mainkan", "Play"));
                DrawCardButton(g, pr, pLabel, _fontPlay, Color.White,
                    c.Game.AccentA, c.Game.AccentB,
                    false, Color.Empty, isCardHover && _hoverBtn == 1, 15f);

                Color darkBtn = Color.FromArgb(24, 34, 54);
                var mr = new Rectangle(c.Bounds.X + c.MenuRect.X, dy + c.MenuRect.Y, c.MenuRect.Width, c.MenuRect.Height);
                DrawCardButton(g, mr, "Menu", _fontBtn, Ps3Theme.Text, darkBtn, darkBtn,
                    true, Ps3Theme.Border, isCardHover && _hoverBtn == 2, 15f);

                var dr = new Rectangle(c.Bounds.X + c.DirRect.X, dy + c.DirRect.Y, c.DirRect.Width, c.DirRect.Height);
                DrawCardButton(g, dr, "\u2302", _fontBtn, Ps3Theme.Text, darkBtn, darkBtn,
                    true, Ps3Theme.Border, isCardHover && _hoverBtn == 3, 15f);
            }

            if (_maxScroll > 0)
            {
                int trackH = Height - 16;
                int thumbH = Math.Max(38, (int)((double)Height / (_maxScroll + Height) * trackH));
                int thumbY = 8 + (int)((double)_scrollY / _maxScroll * (trackH - thumbH));
                using (var tp = Ps3Theme.Pill(new RectangleF(Width - 10, thumbY, 5, thumbH)))
                using (var tb = new SolidBrush(Color.FromArgb(110, 56, 168, 255)))
                    g.FillPath(tb, tp);
            }
        }
    }

    internal sealed class DarkChangelogPanel : Control
    {
        private readonly List<string> _lines = new List<string>();
        private int _scrollY;
        private int _maxScroll;
        public Color BulletColor = Ps3Theme.AccentBright;
        public Color HeaderColor = Ps3Theme.AccentBright;

        private readonly Font _fHeader = new Font("Segoe UI", 9.6f, FontStyle.Bold);
        private readonly Font _fBody = new Font("Segoe UI", 9.0f);

        public DarkChangelogPanel()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Ps3Theme.Surface;
        }

        public void SetText(string raw)
        {
            _lines.Clear();
            _scrollY = 0;
            if (!string.IsNullOrEmpty(raw))
            {
                foreach (var l in raw.Replace("\r\n", "\n").Split('\n'))
                    _lines.Add(l.TrimEnd());
            }
            Invalidate();
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            if (_maxScroll <= 0) return;
            _scrollY -= Math.Sign(e.Delta) * 44;
            if (_scrollY < 0) _scrollY = 0;
            if (_scrollY > _maxScroll) _scrollY = _maxScroll;
            Invalidate();
            base.OnMouseWheel(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            g.Clear(Ps3Theme.Header);

            var boxRect = new RectangleF(0.5f, 0.5f, Width - 2f, Height - 2f);
            using (var bp = Ps3Theme.RoundRect(boxRect, 12f))
            using (var bg = new SolidBrush(Ps3Theme.Surface))
            using (var pen = new Pen(Color.FromArgb(44, 62, 92), 1f))
            {
                g.FillPath(bg, bp);
                g.SetClip(bp);

                int padX = 16;
                int availW = Width - padX * 2 - 12;
                int y = 14 - _scrollY;
                int totalH = 14;

                foreach (var raw in _lines)
                {
                    string t = raw.Trim();
                    if (t.Length == 0)
                    {
                        y += 8;
                        totalH += 8;
                        continue;
                    }
                    if (t.StartsWith("───"))
                    {
                        using (var hp = new Pen(Color.FromArgb(42, 60, 88), 1f))
                            g.DrawLine(hp, padX, y + 6, Width - padX - 10, y + 6);
                        y += 14;
                        totalH += 14;
                        continue;
                    }
                    if (t.StartsWith("[HUB]", StringComparison.OrdinalIgnoreCase) || t.StartsWith("[GAME]", StringComparison.OrdinalIgnoreCase))
                    {
                        bool isHub = t.StartsWith("[HUB]", StringComparison.OrdinalIgnoreCase);
                        string badge = isHub ? "HUB" : "GAME";
                        string rest = t.Substring(isHub ? 5 : 6).Trim();
                        var br = new RectangleF(padX, y + 1, isHub ? 40 : 48, 20);
                        using (var bpath = Ps3Theme.Pill(br))
                        using (var bbg = new SolidBrush(isHub ? Color.FromArgb(0, 108, 224) : Color.FromArgb(32, 168, 118)))
                            g.FillPath(bbg, bpath);
                        using (var fb = new Font("Segoe UI", 6.8f, FontStyle.Bold))
                            TextRenderer.DrawText(g, badge, fb, Rectangle.Round(br), Color.White,
                                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
                        TextRenderer.DrawText(g, rest, _fHeader, new Rectangle(padX + (int)br.Width + 8, y, availW - (int)br.Width - 8, 22),
                            Ps3Theme.Text, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
                        y += 30;
                        totalH += 30;
                        continue;
                    }

                    bool isBullet = t.StartsWith("- ") || t.StartsWith("* ") || t.StartsWith("• ");
                    string body = isBullet ? t.Substring(2).Trim() : t;
                    int tx = isBullet ? padX + 16 : padX;
                    int tw = Math.Max(60, availW - (isBullet ? 16 : 0));
                    var sz = TextRenderer.MeasureText(g, body, _fBody, new Size(tw, 9999), TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
                    int rh = Math.Max(20, sz.Height + 2);

                    if (isBullet)
                    {
                        using (var db = new SolidBrush(BulletColor))
                            g.FillEllipse(db, padX + 2, y + 7, 6, 6);
                    }
                    TextRenderer.DrawText(g, body, _fBody, new Rectangle(tx, y, tw, rh),
                        Color.FromArgb(222, 232, 246),
                        TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
                    y += rh + 5;
                    totalH += rh + 5;
                }

                totalH += 10;
                _maxScroll = Math.Max(0, totalH - Height);
                if (_scrollY > _maxScroll) _scrollY = _maxScroll;

                if (_maxScroll > 0)
                {
                    int trackH = Height - 16;
                    int thumbH = Math.Max(30, (int)((double)Height / totalH * trackH));
                    int thumbY = 8 + (int)((double)_scrollY / _maxScroll * (trackH - thumbH));
                    using (var tp = Ps3Theme.Pill(new RectangleF(Width - 9, thumbY, 4, thumbH)))
                    using (var tb = new SolidBrush(Color.FromArgb(130, 56, 178, 255)))
                        g.FillPath(tb, tp);
                }

                g.ResetClip();
                g.DrawPath(pen, bp);
            }
        }
    }

    internal sealed class DarkUpdateListPanel : Control
    {
        public readonly List<UpdateItem> Items = new List<UpdateItem>();
        public readonly List<bool> Checked = new List<bool>();
        public int SelectedIndex;
        public Action<int> OnSelectionChanged;
        private int _hoverIdx = -1;
        private readonly Font _fTitle = new Font("Segoe UI", 9.4f, FontStyle.Bold);
        private readonly Font _fBadge = new Font("Segoe UI", 6.8f, FontStyle.Bold);
        private readonly Font _fMeta = new Font("Segoe UI", 8.2f);
        private const int RowH = 56;
        private const int Gap = 8;

        public DarkUpdateListPanel(List<UpdateItem> items)
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Ps3Theme.Header;
            Items.AddRange(items);
            for (int i = 0; i < items.Count; i++) Checked.Add(true);
            Cursor = Cursors.Hand;
        }

        private int HitRow(int py)
        {
            for (int i = 0; i < Items.Count; i++)
            {
                int y = i * (RowH + Gap);
                if (py >= y && py <= y + RowH) return i;
            }
            return -1;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            int idx = HitRow(e.Y);
            if (idx != _hoverIdx) { _hoverIdx = idx; Invalidate(); }
            base.OnMouseMove(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            _hoverIdx = -1;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            int idx = HitRow(e.Y);
            if (idx < 0) return;
            SelectedIndex = idx;
            Checked[idx] = !Checked[idx];
            if (OnSelectionChanged != null) OnSelectionChanged(idx);
            Invalidate();
            base.OnMouseClick(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            g.Clear(Ps3Theme.Header);

            for (int i = 0; i < Items.Count; i++)
            {
                var u = Items[i];
                int y = i * (RowH + Gap);
                var rf = new RectangleF(0.5f, y + 0.5f, Width - 2f, RowH - 1f);
                bool sel = i == SelectedIndex;
                bool hov = i == _hoverIdx;
                bool chk = Checked[i];

                using (var path = Ps3Theme.RoundRect(rf, 12f))
                using (var bg = new SolidBrush(sel ? Color.FromArgb(22, 34, 58) : (hov ? Color.FromArgb(19, 28, 46) : Ps3Theme.Surface)))
                using (var pen = new Pen(sel ? Ps3Theme.AccentBright : (hov ? Color.FromArgb(72, 118, 178) : Color.FromArgb(42, 58, 86)), sel ? 1.3f : 1f))
                {
                    g.FillPath(bg, path);
                    g.DrawPath(pen, path);
                }

                // Custom rounded checkbox
                var cbr = new RectangleF(14, y + 19, 18, 18);
                using (var cp = Ps3Theme.RoundRect(cbr, 5f))
                using (var cbg = new SolidBrush(chk ? Ps3Theme.Accent : Color.FromArgb(26, 36, 56)))
                using (var cpen = new Pen(chk ? Ps3Theme.AccentBright : Color.FromArgb(80, 102, 138), 1f))
                {
                    g.FillPath(cbg, cp);
                    g.DrawPath(cpen, cp);
                }
                if (chk)
                {
                    using (var ckPen = new Pen(Color.White, 2f))
                    {
                        g.DrawLine(ckPen, cbr.X + 4, cbr.Y + 9, cbr.X + 7.5f, cbr.Y + 12.5f);
                        g.DrawLine(ckPen, cbr.X + 7.5f, cbr.Y + 12.5f, cbr.X + 14, cbr.Y + 5.5f);
                    }
                }

                // Badge
                bool isHub = u.Kind == "hub";
                var br = new RectangleF(42, y + 18, isHub ? 42 : 48, 20);
                using (var bp = Ps3Theme.Pill(br))
                using (var bb = new SolidBrush(isHub ? Color.FromArgb(0, 108, 224) : Color.FromArgb(32, 168, 118)))
                    g.FillPath(bb, bp);
                TextRenderer.DrawText(g, isHub ? "HUB" : "GAME", _fBadge, Rectangle.Round(br), Color.White,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);

                // Title
                int tx = (int)br.Right + 10;
                TextRenderer.DrawText(g, u.Title, _fTitle, new Rectangle(tx, y + 9, Width - tx - 104, 20),
                    Ps3Theme.Text, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);

                // Version diff
                string diff = string.Format("{0}  \u2192  {1}", u.CurrentTag, u.LatestTag);
                TextRenderer.DrawText(g, diff, _fMeta, new Rectangle(tx, y + 29, Width - tx - 104, 18),
                    Ps3Theme.AccentBright, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);

                // Size pill on right
                if (u.AssetSize > 0)
                {
                    string sz = string.Format("{0:0.0} MB", u.AssetSize / (1024.0 * 1024.0));
                    var sr = new RectangleF(Width - 88, y + 17, 72, 22);
                    using (var sp = Ps3Theme.Pill(sr))
                    using (var sb = new SolidBrush(Color.FromArgb(24, 34, 54)))
                        g.FillPath(sb, sp);
                    TextRenderer.DrawText(g, sz, _fBadge, Rectangle.Round(sr), Ps3Theme.Muted,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
                }
            }
        }
    }

    internal sealed class DarkProgressBar : Control
    {
        public int Value;
        public DarkProgressBar()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Ps3Theme.Header;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Ps3Theme.Header);
            var tr = new RectangleF(0, 0, Width - 1, Height - 1);
            using (var tp = Ps3Theme.Pill(tr))
            using (var tb = new SolidBrush(Color.FromArgb(24, 34, 56)))
                g.FillPath(tb, tp);
            int pct = Math.Max(0, Math.Min(100, Value));
            if (pct > 0)
            {
                float fw = Math.Max(Height, (Width - 1) * (pct / 100f));
                var fr = new RectangleF(0, 0, fw, Height - 1);
                using (var fp = Ps3Theme.Pill(fr))
                using (var fb = new LinearGradientBrush(fr, Ps3Theme.AccentDeep, Ps3Theme.AccentBright, 0f))
                    g.FillPath(fb, fp);
            }
        }
    }

    internal sealed class HubForm : Form
    {
        private const string AppVersion = "v1.3.5";
        private const string GhRepo = "RickyDzm/PS-3-NATIVE-PC";

        private readonly string _rootDir;
        private readonly string _gamesDir;
        private readonly string _releasesDir;
        private readonly string _statePath;
        private readonly JavaScriptSerializer _json = new JavaScriptSerializer();
        private HubUserState _state;

        private SmoothCardGrid _grid;
        private TextBox _searchInput;
        private Label _searchPlaceholder;
        private Label _searchClear;
        private Panel _searchWrap;
        private bool _searchFocused;
        [DllImport("xinput1_4.dll", EntryPoint = "XInputGetState")]
        private static extern uint XInputGetState14(uint dwUserIndex, IntPtr pState);
        [DllImport("xinput9_1_0.dll", EntryPoint = "XInputGetState")]
        private static extern uint XInputGetState91(uint dwUserIndex, IntPtr pState);

        private static bool IsGamepadConnected()
        {
            IntPtr buf = Marshal.AllocHGlobal(32);
            try
            {
                try { return XInputGetState14(0, buf) == 0; }
                catch { return XInputGetState91(0, buf) == 0; }
            }
            catch { return false; }
            finally { Marshal.FreeHGlobal(buf); }
        }

        private PillButton _btnAll, _btnFav, _btnInst, _btnCat, _btnUpd, _btnSort, _btnView, _btnLang, _btnHubUpdate, _btnChangelog;
        private Label _subLbl, _statGames, _statDiscs, _statTime, _statSaves, _statBackend, _statGamepad;
        private Panel _heroPanel;
        private Label _heroTitle, _heroMeta;
        private PillButton _heroPlayBtn;
        private CatalogGame _heroGame;
        private Timer _gamepadTimer;
        private string _filter = "all";
        private Image _logo;
        private readonly HashSet<string> _updateSlugs = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, string> _updateUrls = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        private readonly List<UpdateItem> _pendingUpdates = new List<UpdateItem>();
        private readonly List<CatalogGame> _remoteCatalog = new List<CatalogGame>();
        private string _latestHubTag;
        private string _latestHubUrl;
        private bool _updatePopupShown;

        public HubForm()
        {
            _rootDir = AppDomain.CurrentDomain.BaseDirectory.TrimEnd('\\', '/');
            _gamesDir = Path.Combine(_rootDir, "Games");
            _releasesDir = Path.Combine(_rootDir, "Releases");
            _statePath = Path.Combine(_rootDir, ".hub_user_state.json");
            Directory.CreateDirectory(_gamesDir);
            ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072 | SecurityProtocolType.Tls;

            LoadState();
            Ps3Theme.ApplyAccentTheme(_state.accentTheme);
            LoadLogo();
            BuildUi();
            RenderGames();
            KeyPreview = true;
            AllowDrop = true;
            DragEnter += (s, e) => { if (e.Data.GetDataPresent(DataFormats.FileDrop)) e.Effect = DragDropEffects.Copy; };
            DragDrop += OnHubDragDrop;
            Shown += (s, e) =>
            {
                CleanupOldExecutable();
                ActiveControl = _btnAll;
                UpdateGamepadStatus();
                _gamepadTimer = new Timer { Interval = 4000 };
                _gamepadTimer.Tick += (ts, te) => UpdateGamepadStatus();
                _gamepadTimer.Start();
                CheckAndShowWhatsNew();
                if (_state.autoCheckUpdates != false) CheckUpdatesAsync(false);
            };
        }

        private void UpdateGamepadStatus()
        {
            if (_statGamepad == null || IsDisposed) return;
            bool on = IsGamepadConnected();
            _statGamepad.Text = on ? "Gamepad: OK" : "Gamepad: -";
            _statGamepad.ForeColor = on ? Ps3Theme.Ok : Ps3Theme.Muted;
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (!_searchFocused)
            {
                if (e.KeyCode == Keys.Left || e.KeyCode == Keys.Right || e.KeyCode == Keys.Up || e.KeyCode == Keys.Down)
                {
                    _grid.MoveSelection(e.KeyCode);
                    e.Handled = true;
                    return;
                }
                if (e.KeyCode == Keys.Enter && _grid.ActivateSelection())
                {
                    e.Handled = true;
                    return;
                }
            }
            if (e.KeyCode == Keys.Escape)
            {
                if (!string.IsNullOrEmpty(_searchInput.Text)) _searchInput.Text = "";
                _grid.ClearSelection();
                e.Handled = true;
                return;
            }
            base.OnKeyDown(e);
        }

        private void CleanupOldExecutable()
        {
            string oldExe = Application.ExecutablePath + ".old";
            if (!File.Exists(oldExe)) return;
            Task.Factory.StartNew(() =>
            {
                for (int i = 0; i < 6; i++)
                {
                    try { File.Delete(oldExe); return; }
                    catch { System.Threading.Thread.Sleep(500); }
                }
            });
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
            if (string.IsNullOrEmpty(_state.viewMode)) _state.viewMode = "grid";
            if (string.IsNullOrEmpty(_state.accentTheme)) _state.accentTheme = "blue";
            if (string.IsNullOrEmpty(_state.defaultBackend)) _state.defaultBackend = "D3D12";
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

        private void UpdateSearchUi()
        {
            bool hasText = !string.IsNullOrEmpty(_searchInput.Text);
            _searchPlaceholder.Visible = !hasText && !_searchFocused;
            _searchClear.Visible = hasText;
            _searchWrap.Invalidate();
        }

        private string SortButtonLabel()
        {
            switch (_state.sortBy)
            {
                case "az": return T("Urut: A\u2013Z", "Sort: A\u2013Z");
                case "recent": return T("Urut: Terakhir Main", "Sort: Recent");
                case "playtime": return T("Urut: Playtime", "Sort: Playtime");
                default: return T("Urut: \u2605 & A\u2013Z", "Sort: \u2605 & A\u2013Z");
            }
        }

        private void BuildUi()
        {
            Text = "PS3 Native PC Hub " + AppVersion + " - Ricky_Dzm";
            Size = new Size(1160, 768);
            MinimumSize = new Size(920, 620);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Ps3Theme.Bg;
            ForeColor = Ps3Theme.Text;
            Font = new Font("Segoe UI", 9.2f);
            DoubleBuffered = true;
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }

            // Header with subtle PS3 electric blue ambient gradient
            var header = new Panel { Dock = DockStyle.Top, Height = 82, BackColor = Ps3Theme.Header };
            header.Paint += (s, e) =>
            {
                var g = e.Graphics;
                using (var bg = new LinearGradientBrush(header.ClientRectangle,
                    Color.FromArgb(20, 34, 62), Ps3Theme.Header, 0f))
                    g.FillRectangle(bg, header.ClientRectangle);
                using (var accentLine = new LinearGradientBrush(new Rectangle(0, header.Height - 2, header.Width, 2),
                    Ps3Theme.AccentBright, Color.FromArgb(0, 0, 156, 255), 0f))
                    g.FillRectangle(accentLine, 0, header.Height - 2, header.Width, 2);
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
                Location = new Point(tx, 12),
                BackColor = Color.Transparent
            });
            _subLbl = new Label
            {
                Text = "Ricky_Dzm  \u00B7  " + AppVersion + "  \u00B7  ps3recomp",
                Font = new Font("Segoe UI", 8.6f),
                ForeColor = Ps3Theme.AccentBright,
                AutoSize = true,
                Location = new Point(tx + 2, 48),
                BackColor = Color.Transparent
            };
            header.Controls.Add(_subLbl);

            // Search pill with icon, placeholder, and clear button
            _searchWrap = new Panel
            {
                Size = new Size(228, 34),
                Location = new Point(ClientSize.Width - 676, 24),
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                BackColor = Color.Transparent
            };
            _searchWrap.Paint += (s, e) =>
            {
                var g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                using (var p = Ps3Theme.Pill(new RectangleF(0.5f, 0.5f, _searchWrap.Width - 2f, _searchWrap.Height - 2f)))
                using (var br = new SolidBrush(Ps3Theme.Surface))
                using (var pen = new Pen(_searchFocused ? Ps3Theme.AccentBright : Ps3Theme.Border, _searchFocused ? 1.3f : 1f))
                {
                    g.FillPath(br, p);
                    g.DrawPath(pen, p);
                }
                // Magnifying glass icon
                using (var ip = new Pen(Ps3Theme.Muted, 1.4f))
                {
                    g.DrawEllipse(ip, 12, 10, 10, 10);
                    g.DrawLine(ip, 20, 18, 24, 22);
                }
            };
            _searchInput = new TextBox
            {
                BorderStyle = BorderStyle.None,
                BackColor = Ps3Theme.Surface,
                ForeColor = Ps3Theme.Text,
                Font = new Font("Segoe UI", 9.0f),
                Location = new Point(32, 9),
                Width = 166
            };
            _searchPlaceholder = new Label
            {
                Text = T("Cari judul / Title ID...", "Search title / Title ID..."),
                ForeColor = Color.FromArgb(106, 122, 150),
                BackColor = Ps3Theme.Surface,
                Font = new Font("Segoe UI", 8.8f),
                Location = new Point(32, 9),
                AutoSize = true,
                Cursor = Cursors.IBeam
            };
            _searchPlaceholder.Click += (s, e) => _searchInput.Focus();
            _searchClear = new Label
            {
                Text = "\u00D7",
                ForeColor = Ps3Theme.Muted,
                BackColor = Ps3Theme.Surface,
                Font = new Font("Segoe UI", 11f, FontStyle.Bold),
                Location = new Point(202, 5),
                Size = new Size(18, 22),
                TextAlign = ContentAlignment.MiddleCenter,
                Cursor = Cursors.Hand,
                Visible = false
            };
            _searchClear.Click += (s, e) => { _searchInput.Text = ""; _searchInput.Focus(); };
            _searchInput.GotFocus += (s, e) => { _searchFocused = true; UpdateSearchUi(); };
            _searchInput.LostFocus += (s, e) => { _searchFocused = false; UpdateSearchUi(); };
            _searchInput.TextChanged += (s, e) => { UpdateSearchUi(); RenderGames(); };
            _searchWrap.Controls.Add(_searchInput);
            _searchWrap.Controls.Add(_searchPlaceholder);
            _searchWrap.Controls.Add(_searchClear);
            _searchPlaceholder.BringToFront();
            _searchClear.BringToFront();
            header.Controls.Add(_searchWrap);

            var btnScan = new PillButton
            {
                Text = "Scan PS3",
                FillA = Ps3Theme.AccentDeep,
                FillB = Ps3Theme.Accent,
                ShowBorder = false,
                Size = new Size(94, 34),
                Location = new Point(ClientSize.Width - 438, 24),
                Anchor = AnchorStyles.Top | AnchorStyles.Right
            };
            btnScan.Click += (s, e) => ScanDiscFolder();
            header.Controls.Add(btnScan);

            var btnSaves = MakeHeaderPill("Saves", ClientSize.Width - 336, 68);
            btnSaves.Click += (s, e) => OpenSavesDialog();
            header.Controls.Add(btnSaves);

            var btnRef = MakeHeaderPill("Refresh", ClientSize.Width - 260, 72);
            btnRef.Click += (s, e) => { RenderGames(); ShowToast(T("Daftar game diperbarui", "Game library refreshed")); };
            header.Controls.Add(btnRef);

            var btnSet = MakeHeaderPill("Settings", ClientSize.Width - 180, 78);
            btnSet.Click += (s, e) => OpenSettingsDialog();
            header.Controls.Add(btnSet);

            _btnLang = MakeHeaderPill(Lang == "en" ? "BHS: EN" : "BHS: ID", ClientSize.Width - 94, 72);
            _btnLang.Click += (s, e) =>
            {
                _state.language = Lang == "en" ? "id" : "en";
                SaveState();
                _btnLang.Text = Lang == "en" ? "BHS: EN" : "BHS: ID";
                _searchPlaceholder.Text = T("Cari judul / Title ID...", "Search title / Title ID...");
                _btnSort.Text = SortButtonLabel();
                if (_pendingUpdates.Count == 0) _btnHubUpdate.Text = T("Cek Update", "Check Update");
                if (_btnChangelog != null) _btnChangelog.Text = T("Riwayat", "Changelog");
                RenderGames();
            };
            header.Controls.Add(_btnLang);

            // Compact stats strip
            var strip = new Panel { Dock = DockStyle.Top, Height = 34, BackColor = Ps3Theme.Strip };
            strip.Paint += (s, e) =>
            {
                using (var pen = new Pen(Color.FromArgb(24, 34, 52), 1f))
                    e.Graphics.DrawLine(pen, 0, strip.Height - 1, strip.Width, strip.Height - 1);
            };
            Controls.Add(strip);

            _statGames = MakeStatLabel(24, Ps3Theme.Text);
            _statDiscs = MakeStatLabel(138, Ps3Theme.Ok);
            _statTime = MakeStatLabel(268, Ps3Theme.Gold);
            _statSaves = MakeStatLabel(406, Ps3Theme.AccentBright);
            _statBackend = MakeStatLabel(506, Ps3Theme.Muted);
            _statGamepad = MakeStatLabel(640, Ps3Theme.Muted);
            strip.Controls.AddRange(new Control[] { _statGames, _statDiscs, _statTime, _statSaves, _statBackend, _statGamepad });

            _btnChangelog = new PillButton
            {
                Text = T("Riwayat", "Changelog"),
                FillA = Color.FromArgb(20, 29, 48),
                FillB = Color.FromArgb(20, 29, 48),
                BorderColor = Color.FromArgb(44, 62, 92),
                ShowBorder = true,
                Size = new Size(92, 22),
                Location = new Point(ClientSize.Width - 280, 6),
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                Font = new Font("Segoe UI", 7.6f, FontStyle.Bold),
                ForeColor = Ps3Theme.Muted
            };
            _btnChangelog.Click += (s, e) => ShowChangelogPopup();
            strip.Controls.Add(_btnChangelog);

            _btnHubUpdate = new PillButton
            {
                Text = T("Cek Update", "Check Update"),
                FillA = Color.FromArgb(22, 34, 56),
                FillB = Color.FromArgb(22, 34, 56),
                BorderColor = Color.FromArgb(48, 68, 102),
                ShowBorder = true,
                Size = new Size(156, 22),
                Location = new Point(ClientSize.Width - 180, 6),
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                Font = new Font("Segoe UI", 7.6f, FontStyle.Bold),
                ForeColor = Ps3Theme.AccentBright,
                Visible = true
            };
            _btnHubUpdate.Click += (s, e) =>
            {
                if (_pendingUpdates.Count > 0) ShowUpdatePopup();
                else
                {
                    _btnHubUpdate.Text = T("Mengecek...", "Checking...");
                    _updatePopupShown = false;
                    CheckUpdatesAsync(true);
                }
            };
            strip.Controls.Add(_btnHubUpdate);

            // Filter bar
            var bar = new Panel { Dock = DockStyle.Top, Height = 52, BackColor = Ps3Theme.Bg };
            Controls.Add(bar);

            _btnAll = MakeTab("Semua (0)", 22, 108, "all");
            _btnFav = MakeTab("\u2605 Favorit (0)", 138, 114, "fav");
            _btnInst = MakeTab("Terpasang (0)", 260, 118, "installed");
            _btnCat = MakeTab("Katalog (0)", 386, 106, "catalog");
            _btnUpd = MakeTab("Update (0)", 500, 100, "update");
            bar.Controls.AddRange(new Control[] { _btnAll, _btnFav, _btnInst, _btnCat, _btnUpd });

            _btnView = new PillButton
            {
                Text = _state.viewMode == "list" ? "List" : "Grid",
                FillA = Ps3Theme.Card,
                FillB = Ps3Theme.Card,
                BorderColor = Ps3Theme.Border,
                Size = new Size(64, 30),
                Location = new Point(ClientSize.Width - 262, 12),
                Anchor = AnchorStyles.Top | AnchorStyles.Right
            };
            _btnView.Click += (s, e) =>
            {
                _state.viewMode = _state.viewMode == "list" ? "grid" : "list";
                SaveState();
                _btnView.Text = _state.viewMode == "list" ? "List" : "Grid";
                _grid.ListMode = _state.viewMode == "list";
                RenderGames();
                ShowToast(_grid.ListMode ? T("Mode List aktif", "List view active") : T("Mode Grid aktif", "Grid view active"));
            };
            bar.Controls.Add(_btnView);

            _btnSort = new PillButton
            {
                Text = SortButtonLabel(),
                FillA = Ps3Theme.Card,
                FillB = Ps3Theme.Card,
                BorderColor = Ps3Theme.Border,
                Size = new Size(168, 30),
                Location = new Point(ClientSize.Width - 190, 12),
                Anchor = AnchorStyles.Top | AnchorStyles.Right
            };
            _btnSort.Click += (s, e) =>
            {
                switch (_state.sortBy)
                {
                    case "fav_az": _state.sortBy = "az"; break;
                    case "az": _state.sortBy = "recent"; break;
                    case "recent": _state.sortBy = "playtime"; break;
                    default: _state.sortBy = "fav_az"; break;
                }
                SaveState();
                _btnSort.Text = SortButtonLabel();
                if (_pendingUpdates.Count == 0) _btnHubUpdate.Text = T("Cek Update", "Check Update");
                if (_btnChangelog != null) _btnChangelog.Text = T("Riwayat", "Changelog");
                RenderGames();
            };
            bar.Controls.Add(_btnSort);

            // Hero spotlight strip (shown automatically when a game has been played)
            _heroPanel = new Panel { Dock = DockStyle.Top, Height = 64, BackColor = Ps3Theme.Bg, Visible = false };
            _heroPanel.Paint += (s, e) =>
            {
                var g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                var rf = new RectangleF(22, 6, _heroPanel.Width - 44, 52);
                using (var p = Ps3Theme.RoundRect(rf, 14f))
                using (var bg = new LinearGradientBrush(rf, Color.FromArgb(18, 34, 62), Color.FromArgb(14, 22, 40), 0f))
                using (var pen = new Pen(Color.FromArgb(72, 56, 178, 255), 1.1f))
                {
                    g.FillPath(bg, p);
                    g.DrawPath(pen, p);
                }
            };
            _heroTitle = new Label
            {
                AutoSize = true,
                Location = new Point(40, 13),
                Font = new Font("Segoe UI", 10.6f, FontStyle.Bold),
                ForeColor = Ps3Theme.Text,
                BackColor = Color.Transparent,
                UseMnemonic = false
            };
            _heroMeta = new Label
            {
                AutoSize = true,
                Location = new Point(41, 35),
                Font = new Font("Segoe UI", 8.1f),
                ForeColor = Ps3Theme.AccentBright,
                BackColor = Color.Transparent,
                UseMnemonic = false
            };
            _heroPlayBtn = new PillButton
            {
                Text = "\u25B6  " + T("Lanjutkan Bermain", "Continue Playing"),
                FillA = Ps3Theme.AccentDeep,
                FillB = Ps3Theme.Accent,
                ShowBorder = false,
                Size = new Size(168, 32),
                Location = new Point(ClientSize.Width - 208, 16),
                Anchor = AnchorStyles.Top | AnchorStyles.Right
            };
            _heroPlayBtn.Click += (s, e) => { if (_heroGame != null) LaunchGame(_heroGame, false); };
            _heroPanel.Controls.AddRange(new Control[] { _heroTitle, _heroMeta, _heroPlayBtn });
            Controls.Add(_heroPanel);

            // Card Grid
            _grid = new SmoothCardGrid
            {
                Dock = DockStyle.Fill,
                BackColor = Ps3Theme.Bg,
                ListMode = _state.viewMode == "list",
                Translate = T,
                OnEmptyScan = () => ScanDiscFolder(),
                OnEmptyOpenGames = () => { try { Process.Start("explorer.exe", _gamesDir); } catch { } },
                OnEmptyOpenReleases = () => { try { Process.Start("https://github.com/" + GhRepo + "/releases"); } catch { } },
                OnEmptyResetFilter = () => { _filter = "all"; _searchInput.Text = ""; RenderGames(); }
            };
            Controls.Add(_grid);

            // Footer
            var footer = new Panel { Dock = DockStyle.Bottom, Height = 34, BackColor = Ps3Theme.Header };
            footer.Paint += (s, e) =>
            {
                using (var pen = new Pen(Ps3Theme.Border, 1f))
                    e.Graphics.DrawLine(pen, 0, 0, footer.Width, 0);
            };
            Controls.Add(footer);
            footer.Controls.Add(new Label
            {
                Text = "Built by Ricky_Dzm  \u00B7  " + AppVersion + "  \u00B7  Powered by sp00nznet/ps3recomp  \u00B7  Ngulik \u00B7 Build \u00B7 Repeat",
                ForeColor = Ps3Theme.Gold,
                Font = new Font("Segoe UI", 8.3f, FontStyle.Bold),
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleCenter
            });

            header.BringToFront();
            strip.BringToFront();
            bar.BringToFront();
            _heroPanel.BringToFront();
            footer.BringToFront();
            _grid.BringToFront();
        }

        private Label MakeStatLabel(int x, Color fg)
        {
            return new Label
            {
                AutoSize = true,
                Location = new Point(x, 9),
                ForeColor = fg,
                Font = new Font("Segoe UI", 8.0f, FontStyle.Bold),
                BackColor = Color.Transparent
            };
        }

        private PillButton MakeHeaderPill(string text, int x, int w)
        {
            return new PillButton
            {
                Text = text,
                FillA = Color.FromArgb(20, 29, 48),
                FillB = Color.FromArgb(20, 29, 48),
                BorderColor = Ps3Theme.Border,
                Size = new Size(w, 34),
                Location = new Point(x, 24),
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                Font = new Font("Segoe UI", 8.3f, FontStyle.Bold)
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
                Font = new Font("Segoe UI", 8.3f, FontStyle.Bold)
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
                    string serial = string.IsNullOrEmpty(m.serial) ? "PS3" : m.serial;
                    Color a, b; string init;
                    Ps3Theme.LookupColors(title, serial, out a, out b, out init);
                    var cg = new CatalogGame(
                        Regex.Replace(name.ToLowerInvariant(), "[^a-z0-9]+", "-").Trim('-'),
                        name, title, serial, a, b, init);
                    cg.Version = m.appVersion;
                    cg.HasDisc = !string.IsNullOrEmpty(m.defaultDisc) && (File.Exists(m.defaultDisc) || Directory.Exists(m.defaultDisc));
                    string runnerPath = string.IsNullOrEmpty(m.runner) ? "" : Path.Combine(dir, m.runner);
                    string launcherPath = string.IsNullOrEmpty(m.launcher) ? "" : Path.Combine(dir, m.launcher);
                    cg.IsInstalled = (!string.IsNullOrEmpty(runnerPath) && File.Exists(runnerPath)) ||
                                     (!string.IsNullOrEmpty(launcherPath) && File.Exists(launcherPath)) ||
                                     Directory.GetFiles(dir, "*Launcher*.exe").Length > 0;

                    string cht = Path.Combine(dir, "game", "cheats.cht");
                    if (File.Exists(cht))
                    {
                        int cc = 0;
                        foreach (var l in File.ReadAllLines(cht)) if (l.Trim().StartsWith("[")) cc++;
                        cg.CheatCount = cc;
                    }
                    string sv = Path.Combine(dir, "saves");
                    if (Directory.Exists(sv)) cg.StateCount = Directory.GetFiles(sv, "*", SearchOption.AllDirectories).Length;

                    GamePlayStat st;
                    if (_state.stats.TryGetValue(cg.Slug, out st) && st != null)
                    {
                        cg.PlaySeconds = st.playSeconds;
                        DateTime dt;
                        if (!string.IsNullOrEmpty(st.lastPlayedUtc) && DateTime.TryParse(st.lastPlayedUtc, out dt))
                            cg.LastPlayedUtc = dt;
                    }
                    list.Add(cg);
                }
                catch { }
            }
            return list;
        }

        private void RenderGames()
        {
            var all = ScanGames();
            int favCount = 0, discCount = 0, instCount = 0, totalSaves = 0;
            long totalPlaySec = 0;
            foreach (var g in all)
            {
                if (g.HasDisc) discCount++;
                if (g.IsInstalled) instCount++;
                totalSaves += g.StateCount;
                totalPlaySec += g.PlaySeconds;
                if (_state.stats.ContainsKey(g.Slug) && _state.stats[g.Slug].favorite) favCount++;
            }

            _subLbl.Text = string.Format("Ricky_Dzm  \u00B7  {0}  \u00B7  ps3recomp  \u00B7  {1} game", AppVersion, all.Count);
            _statGames.Text = string.Format(T("Game: {0}", "Games: {0}"), all.Count);
            _statDiscs.Text = string.Format(T("Disc Siap: {0}", "Disc Ready: {0}"), discCount);
            _statTime.Text = string.Format("Playtime: {0}", Ps3Theme.FormatPlaytime(totalPlaySec));
            _statSaves.Text = string.Format("Saves: {0}", totalSaves);
            _statBackend.Text = string.Format("Backend: {0}", _state.defaultBackend);

            _btnAll.Text = string.Format(T("Semua ({0})", "All ({0})"), all.Count);
            _btnFav.Text = string.Format(T("\u2605 Favorit ({0})", "\u2605 Favorites ({0})"), favCount);
            _btnInst.Text = string.Format(T("Terpasang ({0})", "Installed ({0})"), instCount);
            _btnCat.Text = string.Format(T("Katalog ({0})", "Catalog ({0})"), _remoteCatalog.Count);
            _btnUpd.Text = string.Format("Update ({0})", _updateSlugs.Count + (_latestHubTag != null ? 1 : 0));

            foreach (var b in new[] { _btnAll, _btnFav, _btnInst, _btnCat, _btnUpd })
            {
                bool active = (string)b.Tag == _filter;
                b.FillA = active ? Ps3Theme.AccentDeep : Ps3Theme.Card;
                b.FillB = active ? Ps3Theme.Accent : Ps3Theme.Card;
                b.ForeColor = active ? Color.White : Ps3Theme.Text;
                b.ShowBorder = !active;
                b.Invalidate();
            }

            // Hero Spotlight (most recently played game)
            CatalogGame recent = null;
            foreach (var g in all)
            {
                if (g.LastPlayedUtc > DateTime.MinValue && (recent == null || g.LastPlayedUtc > recent.LastPlayedUtc))
                    recent = g;
            }
            _heroGame = recent;
            if (recent != null && _filter != "catalog")
            {
                _heroTitle.Text = recent.Title;
                _heroMeta.Text = string.Format(T("Terakhir dimainkan  \u00B7  {0}  \u00B7  Playtime: {1}",
                                                 "Last played  \u00B7  {0}  \u00B7  Playtime: {1}"),
                    recent.Serial, Ps3Theme.FormatPlaytime(recent.PlaySeconds));
                _heroPlayBtn.Text = "\u25B6  " + T("Lanjutkan Bermain", "Continue Playing");
                _heroPanel.Visible = true;
            }
            else
            {
                _heroPanel.Visible = false;
            }

            string q = (_searchInput.Text ?? "").Trim().ToLowerInvariant();
            var filtered = new List<CatalogGame>();
            if (_filter == "catalog")
            {
                foreach (var g in _remoteCatalog)
                {
                    if (!string.IsNullOrEmpty(q) && !g.Title.ToLowerInvariant().Contains(q) && !g.Serial.ToLowerInvariant().Contains(q)) continue;
                    filtered.Add(g);
                }
            }
            else
            {
                foreach (var g in all)
                {
                    bool isFav = _state.stats.ContainsKey(g.Slug) && _state.stats[g.Slug].favorite;
                    if (_filter == "fav" && !isFav) continue;
                    if (_filter == "installed" && !g.IsInstalled) continue;
                    if (_filter == "update" && !_updateSlugs.Contains(g.Slug)) continue;
                    if (!string.IsNullOrEmpty(q) && !g.Title.ToLowerInvariant().Contains(q) && !g.Serial.ToLowerInvariant().Contains(q)) continue;
                    filtered.Add(g);
                }
            }

            filtered.Sort((x, y) =>
            {
                if (_state.sortBy == "recent")
                {
                    int cmp = y.LastPlayedUtc.CompareTo(x.LastPlayedUtc);
                    if (cmp != 0) return cmp;
                }
                else if (_state.sortBy == "playtime")
                {
                    int cmp = y.PlaySeconds.CompareTo(x.PlaySeconds);
                    if (cmp != 0) return cmp;
                }
                else if (_state.sortBy == "fav_az")
                {
                    bool fx = _state.stats.ContainsKey(x.Slug) && _state.stats[x.Slug].favorite;
                    bool fy = _state.stats.ContainsKey(y.Slug) && _state.stats[y.Slug].favorite;
                    if (fx != fy) return fy.CompareTo(fx);
                }
                return string.Compare(x.Title, y.Title, StringComparison.OrdinalIgnoreCase);
            });

            if (filtered.Count == 0)
            {
                bool isFiltered = all.Count > 0 || !string.IsNullOrEmpty(q) || _filter != "all";
                _grid.IsFilteredEmpty = isFiltered;
                if (isFiltered)
                {
                    _grid.EmptyTitle = T("Tidak ada game yang cocok", "No matching games");
                    _grid.EmptySubtitle = T("Coba ubah kata kunci pencarian atau reset filter tab untuk melihat seluruh koleksi PS3 Anda.",
                                            "Try another search keyword or reset the active filter to view your PS3 library.");
                }
                else
                {
                    _grid.EmptyTitle = T("Koleksi PS3 Native Masih Kosong", "Your PS3 Native Library Is Empty");
                    _grid.EmptySubtitle = T("Scan folder game PS3 (PS3_GAME / PARAM.SFO / EBOOT.BIN / .iso / .pkg) atau taruh hasil port native ke folder Games\\ untuk mulai bermain tanpa emulator.",
                                            "Scan a PS3 game folder (PS3_GAME / PARAM.SFO / EBOOT.BIN / .iso / .pkg) or place native ports inside Games\\ to play without an emulator.");
                }
            }

            var cards = new List<HubCardItem>();
            foreach (var g in filtered)
            {
                string folder = Path.Combine(_gamesDir, g.FolderName);
                GamePlayStat st;
                _state.stats.TryGetValue(g.Slug, out st);
                var card = new HubCardItem(g, folder, st, AppVersion, _updateSlugs.Contains(g.Slug));
                card.OnPlay = x => { if (x.IsRemote) InstallRemoteGame(x); else LaunchGame(x, false); };
                card.OnOpenLauncher = x => { if (x.IsRemote) { if (!string.IsNullOrEmpty(x.ReleaseUrl)) try { Process.Start(x.ReleaseUrl); } catch { } } else LaunchGame(x, true); };
                card.OnOpenFolder = x => { if (x.IsRemote) { if (!string.IsNullOrEmpty(x.ReleaseUrl)) try { Process.Start(x.ReleaseUrl); } catch { } } else try { Process.Start("explorer.exe", Path.Combine(_gamesDir, x.FolderName)); } catch { } };
                card.OnContextMenu = (x, pt) => ShowCardContextMenu(x, pt);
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
                dlg.Description = T("Pilih folder berisi game PS3 (PS3_GAME / PARAM.SFO / EBOOT.BIN / .iso / .pkg):",
                                    "Select folder containing PS3 games (PS3_GAME / PARAM.SFO / EBOOT.BIN / .iso / .pkg):");
                if (!string.IsNullOrEmpty(_state.lastDiscDir) && Directory.Exists(_state.lastDiscDir))
                    dlg.SelectedPath = _state.lastDiscDir;
                if (dlg.ShowDialog(this) != DialogResult.OK) return;

                _state.lastDiscDir = dlg.SelectedPath;
                SaveState();

                var foundSfo = new List<string>();
                var foundArchives = new List<string>();
                int elfCount = 0, selfCount = 0;
                try
                {
                    foundSfo.AddRange(Directory.GetFiles(dlg.SelectedPath, "PARAM.SFO", SearchOption.AllDirectories));
                    foreach (var ext in new[] { "*.iso", "*.pkg" })
                        foundArchives.AddRange(Directory.GetFiles(dlg.SelectedPath, ext, SearchOption.AllDirectories));
                }
                catch { }

                var sfoMap = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                var sfoInfoList = new List<string>();
                foreach (var sfo in foundSfo)
                {
                    var info = ParamSfoReader.TryRead(sfo);
                    if (info == null) continue;
                    string gameRoot = Path.GetDirectoryName(sfo);
                    string eboot = Path.Combine(gameRoot, "USRDIR", "EBOOT.BIN");
                    string est = ParamSfoReader.CheckEbootState(eboot);
                    if (est == "ELF") elfCount++;
                    else if (est == "SELF") selfCount++;

                    if (!string.IsNullOrEmpty(info.TitleId)) sfoMap[info.TitleId] = gameRoot;
                    if (sfoInfoList.Count < 6)
                        sfoInfoList.Add(string.Format("• {0} [{1}] ({2})", info.Title ?? "?", info.TitleId ?? "?", est));
                }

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
                        string best = null;
                        if (!string.IsNullOrEmpty(m.serial) && sfoMap.ContainsKey(m.serial))
                            best = sfoMap[m.serial];
                        if (best == null)
                        {
                            string nameKey = NormalizeKey(Path.GetFileName(dir));
                            string titleKey = NormalizeKey(m.title);
                            foreach (var fp in foundArchives)
                            {
                                string fnKey = NormalizeKey(Path.GetFileNameWithoutExtension(fp));
                                if (fnKey == nameKey || fnKey == titleKey ||
                                    (nameKey.Length >= 5 && fnKey.Contains(nameKey)) ||
                                    (titleKey.Length >= 5 && fnKey.Contains(titleKey)))
                                {
                                    best = fp;
                                    break;
                                }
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
                string details = sfoInfoList.Count > 0 ? "\n\n" + string.Join("\n", sfoInfoList) : "";
                MessageBox.Show(this,
                    string.Format(T("Scan PS3 selesai!\n• PARAM.SFO ditemukan: {0} (ELF: {1}, SELF: {2})\n• ISO/PKG ditemukan: {3}\n• Terhubung ke game: {4}/{5}{6}",
                                    "PS3 scan complete!\n• PARAM.SFO found: {0} (ELF: {1}, SELF: {2})\n• ISO/PKG found: {3}\n• Linked to games: {4}/{5}{6}"),
                        foundSfo.Count, elfCount, selfCount, foundArchives.Count, matched, total, details),
                    "Scan PS3", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        private void ShowToast(string message)
        {
            var toast = new Form
            {
                FormBorderStyle = FormBorderStyle.None,
                ShowInTaskbar = false,
                TopMost = true,
                StartPosition = FormStartPosition.Manual,
                BackColor = Color.FromArgb(18, 28, 48),
                Size = new Size(Math.Min(420, Math.Max(220, TextRenderer.MeasureText(message, new Font("Segoe UI", 8.8f, FontStyle.Bold)).Width + 46)), 38),
                Opacity = 0.96
            };
            using (var rp = Ps3Theme.RoundRect(new RectangleF(0, 0, toast.Width, toast.Height), 12f))
                toast.Region = new Region(rp);
            toast.Location = new Point(Left + Width - toast.Width - 28, Top + Height - toast.Height - 52);
            toast.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (var p = Ps3Theme.RoundRect(new RectangleF(0.5f, 0.5f, toast.Width - 2f, toast.Height - 2f), 12f))
                using (var pen = new Pen(Ps3Theme.AccentBright, 1.2f))
                    e.Graphics.DrawPath(pen, p);
                using (var d = new SolidBrush(Ps3Theme.Ok))
                    e.Graphics.FillEllipse(d, 14, 15, 8, 8);
                using (var f = new Font("Segoe UI", 8.8f, FontStyle.Bold))
                    TextRenderer.DrawText(e.Graphics, message, f, new Rectangle(30, 0, toast.Width - 40, toast.Height), Ps3Theme.Text,
                        TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
            };
            var timer = new Timer { Interval = 2400 };
            timer.Tick += (s, e) => { timer.Stop(); timer.Dispose(); try { toast.Close(); toast.Dispose(); } catch { } };
            toast.Show(this);
            timer.Start();
        }

        private void CreateDesktopShortcut(CatalogGame g)
        {
            string folder = Path.Combine(_gamesDir, g.FolderName);
            string target = "";
            string gp = Path.Combine(folder, "game.json");
            if (File.Exists(gp))
            {
                try
                {
                    var m = _json.Deserialize<HubGameManifest>(File.ReadAllText(gp, Encoding.UTF8));
                    if (m != null)
                    {
                        string cand = Path.Combine(folder, m.launcher ?? m.runner ?? "");
                        if (File.Exists(cand)) target = cand;
                    }
                }
                catch { }
            }
            if (string.IsNullOrEmpty(target))
            {
                var exes = Directory.GetFiles(folder, "*Launcher*.exe");
                if (exes.Length > 0) target = exes[0];
            }
            if (string.IsNullOrEmpty(target)) { ShowInfoPopup("Shortcut", T("Executable launcher tidak ditemukan.", "Launcher executable not found.")); return; }
            try
            {
                string desk = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
                string lnk = Path.Combine(desk, Regex.Replace(g.Title, @"[\\/:*?""<>|]", "") + ".lnk");
                Type shellType = Type.GetTypeFromProgID("WScript.Shell");
                dynamic shell = Activator.CreateInstance(shellType);
                dynamic sc = shell.CreateShortcut(lnk);
                sc.TargetPath = target;
                sc.WorkingDirectory = folder;
                string ico = Path.Combine(folder, "game", "icon.ico");
                if (File.Exists(ico)) sc.IconLocation = ico;
                sc.Save();
                ShowToast(T("Shortcut dibuat di Desktop!", "Desktop shortcut created!"));
            }
            catch (Exception ex) { ShowInfoPopup("Error", ex.Message); }
        }

        private static string FormatSize(long bytes)
        {
            if (bytes >= 1073741824L) return string.Format("{0:0.00} GB", bytes / 1073741824.0);
            if (bytes >= 1048576L) return string.Format("{0:0.0} MB", bytes / 1048576.0);
            if (bytes >= 1024L) return string.Format("{0:0.0} KB", bytes / 1024.0);
            return bytes + " B";
        }

        private static long GetFolderSize(string dir)
        {
            long sum = 0;
            try
            {
                if (!Directory.Exists(dir)) return 0;
                foreach (var fp in Directory.GetFiles(dir, "*", SearchOption.AllDirectories))
                    try { sum += new FileInfo(fp).Length; } catch { }
            }
            catch { }
            return sum;
        }

        private void OnHubDragDrop(object sender, DragEventArgs e)
        {
            try
            {
                var paths = e.Data.GetData(DataFormats.FileDrop) as string[];
                if (paths == null || paths.Length == 0) return;
                int linked = 0;
                foreach (var p in paths)
                {
                    SfoInfo info = null;
                    string targetPath = p;
                    if (Directory.Exists(p))
                    {
                        string s1 = Path.Combine(p, "PARAM.SFO");
                        string s2 = Path.Combine(p, "PS3_GAME", "PARAM.SFO");
                        if (File.Exists(s1)) info = ParamSfoReader.TryRead(s1);
                        else if (File.Exists(s2)) { info = ParamSfoReader.TryRead(s2); targetPath = Path.Combine(p, "PS3_GAME"); }
                    }
                    else if (File.Exists(p) && Path.GetFileName(p).Equals("PARAM.SFO", StringComparison.OrdinalIgnoreCase))
                    {
                        info = ParamSfoReader.TryRead(p);
                        targetPath = Path.GetDirectoryName(p);
                    }
                    if (info != null && !string.IsNullOrEmpty(info.TitleId))
                    {
                        foreach (var dir in Directory.GetDirectories(_gamesDir))
                        {
                            string gp = Path.Combine(dir, "game.json");
                            if (!File.Exists(gp)) continue;
                            var m = _json.Deserialize<HubGameManifest>(File.ReadAllText(gp, Encoding.UTF8));
                            if (m != null && string.Equals(m.serial, info.TitleId, StringComparison.OrdinalIgnoreCase))
                            {
                                m.defaultDisc = targetPath;
                                File.WriteAllText(gp, _json.Serialize(m), new UTF8Encoding(false));
                                linked++;
                            }
                        }
                        if (linked == 0) ShowInfoPopup("Drag & Drop", string.Format("Terdeteksi: {0} [{1}]\nBelum ada port game cocok di Games\\.", info.Title ?? "?", info.TitleId));
                    }
                    else
                    {
                        string fnKey = NormalizeKey(Path.GetFileNameWithoutExtension(p));
                        foreach (var dir in Directory.GetDirectories(_gamesDir))
                        {
                            string gp = Path.Combine(dir, "game.json");
                            if (!File.Exists(gp)) continue;
                            var m = _json.Deserialize<HubGameManifest>(File.ReadAllText(gp, Encoding.UTF8));
                            string nameKey = NormalizeKey(Path.GetFileName(dir));
                            if (m != null && fnKey.Length >= 4 && (fnKey == nameKey || fnKey.Contains(nameKey)))
                            {
                                m.defaultDisc = targetPath;
                                File.WriteAllText(gp, _json.Serialize(m), new UTF8Encoding(false));
                                linked++;
                            }
                        }
                    }
                }
                if (linked > 0) { RenderGames(); ShowToast(string.Format(T("{0} game berhasil dihubungkan!", "{0} game(s) linked!"), linked)); }
            }
            catch (Exception ex) { ShowInfoPopup("Drag & Drop", ex.Message); }
        }

        private void ShowScreenshotGallery(CatalogGame g)
        {
            string shotDir = Path.Combine(_gamesDir, g.FolderName, "shots");
            var imgs = new List<string>();
            if (Directory.Exists(shotDir))
            {
                foreach (var ext in new[] { "*.png", "*.jpg", "*.jpeg", "*.bmp" })
                    imgs.AddRange(Directory.GetFiles(shotDir, ext));
            }
            if (imgs.Count == 0)
            {
                ShowInfoPopup(T("Galeri Screenshot", "Screenshot Gallery"),
                    T("Belum ada screenshot di folder:\n", "No screenshots found yet in:\n") + shotDir);
                return;
            }
            int idx = 0;
            var dlg = CreateDarkModal(760, 520, Ps3Theme.AccentBright);
            var titleLbl = new Label
            {
                Location = new Point(24, 18), Size = new Size(650, 24),
                Font = new Font("Segoe UI", 11.5f, FontStyle.Bold), ForeColor = Ps3Theme.Text, UseMnemonic = false
            };
            var pic = new PictureBox
            {
                Location = new Point(24, 52), Size = new Size(712, 400),
                SizeMode = PictureBoxSizeMode.Zoom, BackColor = Ps3Theme.Bg
            };
            Action loadCur = () =>
            {
                if (pic.Image != null) { pic.Image.Dispose(); pic.Image = null; }
                try { using (var fs = new FileStream(imgs[idx], FileMode.Open, FileAccess.Read, FileShare.ReadWrite)) using (var t = Image.FromStream(fs)) pic.Image = new Bitmap(t); } catch { }
                titleLbl.Text = string.Format("{0}  ({1}/{2})  -  {3}", g.Title, idx + 1, imgs.Count, Path.GetFileName(imgs[idx]));
            };
            loadCur();
            var btnPrev = new PillButton { Text = "\u25C0  Prev", Location = new Point(24, 466), Size = new Size(104, 34) };
            var btnNext = new PillButton { Text = "Next  \u25B6", Location = new Point(136, 466), Size = new Size(104, 34) };
            var btnOpen = new PillButton { Text = T("Buka Folder", "Open Folder"), Location = new Point(606, 466), Size = new Size(130, 34) };
            btnPrev.Click += (s, e) => { idx = (idx - 1 + imgs.Count) % imgs.Count; loadCur(); };
            btnNext.Click += (s, e) => { idx = (idx + 1) % imgs.Count; loadCur(); };
            btnOpen.Click += (s, e) => { try { Process.Start("explorer.exe", shotDir); } catch { } };
            dlg.FormClosed += (s, e) => { if (pic.Image != null) pic.Image.Dispose(); };
            dlg.Controls.AddRange(new Control[] { titleLbl, pic, btnPrev, btnNext, btnOpen });
            dlg.ShowDialog(this);
        }

        private void ShowCardContextMenu(CatalogGame g, Point screenPt)
        {
            var menu = new ContextMenuStrip
            {
                BackColor = Ps3Theme.Header,
                ForeColor = Ps3Theme.Text,
                ShowImageMargin = false
            };
            if (g.IsRemote)
            {
                menu.Items.Add(T("Pasang Game", "Install Game"), null, (s, e) => InstallRemoteGame(g));
                menu.Items.Add(T("Buka di GitHub", "Open on GitHub"), null, (s, e) => { if (!string.IsNullOrEmpty(g.ReleaseUrl)) try { Process.Start(g.ReleaseUrl); } catch { } });
                menu.Show(screenPt);
                return;
            }
            menu.Items.Add(T("Mainkan", "Play"), null, (s, e) => LaunchGame(g, false));
            menu.Items.Add(T("Buka Launcher", "Open Launcher"), null, (s, e) => LaunchGame(g, true));
            menu.Items.Add(T("Buat Shortcut Desktop", "Create Desktop Shortcut"), null, (s, e) => CreateDesktopShortcut(g));
            menu.Items.Add(T("Buka Folder Save", "Open Save Folder"), null, (s, e) =>
            {
                string sv = Path.Combine(_gamesDir, g.FolderName, "saves");
                Directory.CreateDirectory(sv);
                try { Process.Start("explorer.exe", sv); } catch { }
            });
            menu.Items.Add(T("Galeri Screenshot", "Screenshot Gallery"), null, (s, e) => ShowScreenshotGallery(g));
            menu.Items.Add(T("Verifikasi File", "Verify Files"), null, (s, e) =>
            {
                string dir = Path.Combine(_gamesDir, g.FolderName);
                bool hasJson = File.Exists(Path.Combine(dir, "game.json"));
                bool hasBanner = File.Exists(Path.Combine(dir, "game", "banner.jpg")) || File.Exists(Path.Combine(dir, "game", "banner.png"));
                bool hasIco = File.Exists(Path.Combine(dir, "game", "icon.ico"));
                long sz = GetFolderSize(dir);
                ShowInfoPopup(T("Verifikasi File", "File Verification"),
                    string.Format("{0}\nUkuran Folder: {1}\ngame.json: {2}  |  Runner: {3}  |  Disc: {4}\nBanner: {5}  |  Icon: {6}",
                        g.Title, FormatSize(sz), hasJson ? "OK" : "-", g.IsInstalled ? "OK" : "-", g.HasDisc ? "OK" : "-", hasBanner ? "OK" : "-", hasIco ? "OK" : "-"));
            });
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(T("Hapus Game (Simpan Save)", "Uninstall (Keep Saves)"), null, (s, e) =>
            {
                string dir = Path.Combine(_gamesDir, g.FolderName);
                try
                {
                    foreach (var fp in Directory.GetFiles(dir, "*", SearchOption.AllDirectories))
                    {
                        string rel = fp.Substring(dir.Length).TrimStart('\\', '/');
                        if (rel.StartsWith("saves\\", StringComparison.OrdinalIgnoreCase) || rel.StartsWith("saves/", StringComparison.OrdinalIgnoreCase)) continue;
                        File.Delete(fp);
                    }
                    RenderGames();
                    ShowToast(T("Game dihapus (save tetap aman)", "Game removed (saves kept)"));
                }
                catch (Exception ex) { ShowInfoPopup("Error", ex.Message); }
            });
            menu.Show(screenPt);
        }

        private void InstallRemoteGame(CatalogGame g)
        {
            if (string.IsNullOrEmpty(g.AssetUrl))
            {
                if (!string.IsNullOrEmpty(g.ReleaseUrl)) try { Process.Start(g.ReleaseUrl); } catch { }
                return;
            }
            var dlg = CreateDarkModal(440, 170, Ps3Theme.AccentBright);
            dlg.Controls.Add(new Label
            {
                Text = T("Memasang ", "Installing ") + g.Title,
                Location = new Point(24, 22),
                Size = new Size(370, 26),
                Font = new Font("Segoe UI", 12f, FontStyle.Bold),
                ForeColor = Ps3Theme.Text,
                UseMnemonic = false
            });
            var statusLbl = new Label
            {
                Text = T("Mengunduh paket dari GitHub Releases...", "Downloading package from GitHub Releases..."),
                Location = new Point(24, 54),
                Size = new Size(392, 20),
                Font = new Font("Segoe UI", 8.6f),
                ForeColor = Ps3Theme.Muted,
                UseMnemonic = false
            };
            var bar = new DarkProgressBar { Location = new Point(24, 88), Size = new Size(392, 10), Value = 18 };
            dlg.Controls.AddRange(new Control[] { statusLbl, bar });
            Task.Factory.StartNew(() =>
            {
                string err = null;
                string tmp = Path.Combine(Path.GetTempPath(), "ps3-install-" + Guid.NewGuid().ToString("N") + ".zip");
                try
                {
                    using (var wc = new WebClient())
                    {
                        wc.Headers.Add("User-Agent", "PS3-Native-PC-Hub/" + AppVersion);
                        wc.DownloadFile(g.AssetUrl, tmp);
                    }
                    string dst = Path.Combine(_gamesDir, g.FolderName);
                    Directory.CreateDirectory(dst);
                    ZipFile.ExtractToDirectory(tmp, dst);
                    var hv = new HubVersionInfo { tag = g.RemoteTag, name = g.AssetName, size = g.AssetSize, updatedAt = DateTime.UtcNow.ToString("o") };
                    File.WriteAllText(Path.Combine(dst, ".hub_version.json"), _json.Serialize(hv), new UTF8Encoding(false));
                }
                catch (Exception ex) { err = ex.Message; }
                finally { try { if (File.Exists(tmp)) File.Delete(tmp); } catch { } }
                dlg.BeginInvoke((Action)(() =>
                {
                    dlg.Close();
                    if (err != null) ShowInfoPopup("Error", err);
                    else { _filter = "all"; _remoteCatalog.Remove(g); RenderGames(); ShowToast(g.Title + T(" terpasang!", " installed!")); }
                }));
            });
            dlg.ShowDialog(this);
        }

        private void OpenSavesDialog()
        {
            int totalFiles = 0;
            var dirs = Directory.Exists(_gamesDir) ? Directory.GetDirectories(_gamesDir) : new string[0];
            foreach (var d in dirs)
            {
                string sv = Path.Combine(d, "saves");
                if (Directory.Exists(sv)) totalFiles += Directory.GetFiles(sv, "*", SearchOption.AllDirectories).Length;
            }

            var dlg = CreateDarkModal(468, 224, Ps3Theme.AccentBright);

            var badge = new Label { Location = new Point(24, 22), Size = new Size(40, 40), BackColor = Color.Transparent };
            badge.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (var p = Ps3Theme.RoundRect(new RectangleF(0, 0, 39, 39), 11f))
                using (var b = new LinearGradientBrush(new RectangleF(0, 0, 40, 40), Ps3Theme.AccentDeep, Ps3Theme.AccentBright, 45f))
                    e.Graphics.FillPath(b, p);
                using (var f = new Font("Segoe UI", 13f, FontStyle.Bold))
                    TextRenderer.DrawText(e.Graphics, "\u25A3", f, badge.ClientRectangle, Color.White,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            };
            dlg.Controls.Add(badge);

            dlg.Controls.Add(new Label
            {
                Text = T("Manajer Save PS3", "PS3 Save Manager"),
                Location = new Point(76, 20),
                Size = new Size(330, 26),
                Font = new Font("Segoe UI", 13f, FontStyle.Bold),
                ForeColor = Ps3Theme.Text,
                UseMnemonic = false
            });
            dlg.Controls.Add(new Label
            {
                Text = T("Kelola & cadangkan seluruh save game Anda.", "Manage & back up all your game save files."),
                Location = new Point(77, 46),
                Size = new Size(350, 20),
                Font = new Font("Segoe UI", 8.6f),
                ForeColor = Ps3Theme.Muted,
                UseMnemonic = false
            });

            var infoCard = new Panel { Location = new Point(24, 80), Size = new Size(420, 52), BackColor = Color.Transparent };
            infoCard.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (var p = Ps3Theme.RoundRect(new RectangleF(0.5f, 0.5f, infoCard.Width - 2f, infoCard.Height - 2f), 12f))
                using (var bg = new SolidBrush(Ps3Theme.Surface))
                using (var pen = new Pen(Color.FromArgb(44, 62, 92), 1f))
                {
                    e.Graphics.FillPath(bg, p);
                    e.Graphics.DrawPath(pen, p);
                }
            };
            infoCard.Controls.Add(new Label
            {
                Text = string.Format(T("Total file save terdeteksi: {0} file di {1} game",
                                       "Total save files detected: {0} file(s) across {1} game(s)"), totalFiles, dirs.Length),
                Location = new Point(16, 16),
                Size = new Size(388, 22),
                Font = new Font("Segoe UI", 9.0f, FontStyle.Bold),
                ForeColor = totalFiles > 0 ? Ps3Theme.Ok : Ps3Theme.Muted,
                BackColor = Ps3Theme.Surface,
                UseMnemonic = false
            });
            dlg.Controls.Add(infoCard);

            var btnOpen = new PillButton { Text = T("Buka Folder Games", "Open Games Folder"), Location = new Point(24, 158), Size = new Size(192, 36) };
            btnOpen.Click += (s, e) => { try { Process.Start("explorer.exe", _gamesDir); } catch { } };
            var btnBackup = new PillButton
            {
                Text = T("Backup Saves (ZIP)", "Backup Saves (ZIP)"),
                FillA = Ps3Theme.AccentDeep,
                FillB = Ps3Theme.Accent,
                ShowBorder = false,
                Location = new Point(236, 158),
                Size = new Size(208, 36)
            };
            btnBackup.Click += (s, e) =>
            {
                try
                {
                    if (totalFiles == 0)
                    {
                        ShowInfoPopup(T("Belum Ada Save", "No Saves Yet"), T("Belum ada file save untuk dibackup saat ini.", "There are no save files to back up yet."));
                        return;
                    }
                    string bDir = Path.Combine(_rootDir, "Backups");
                    Directory.CreateDirectory(bDir);
                    string zipPath = Path.Combine(bDir, "ps3-saves-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".zip");
                    using (var zf = ZipFile.Open(zipPath, ZipArchiveMode.Create))
                    {
                        foreach (var d in dirs)
                        {
                            string sv = Path.Combine(d, "saves");
                            if (!Directory.Exists(sv)) continue;
                            string gn = Path.GetFileName(d);
                            foreach (var fp in Directory.GetFiles(sv, "*", SearchOption.AllDirectories))
                            {
                                string rel = fp.Substring(sv.Length).TrimStart('\\', '/');
                                zf.CreateEntryFromFile(fp, gn + "/" + rel.Replace('\\', '/'), CompressionLevel.Optimal);
                            }
                        }
                    }
                    ShowInfoPopup(T("Backup Berhasil!", "Backup Complete!"), T("Backup tersimpan di:\n", "Backup saved to:\n") + zipPath);
                    Process.Start("explorer.exe", bDir);
                }
                catch (Exception ex) { ShowInfoPopup("Error", ex.Message); }
            };
            dlg.Controls.Add(btnOpen);
            dlg.Controls.Add(btnBackup);
            dlg.ShowDialog(this);
        }

        private void OpenSettingsDialog()
        {
            string rtLib = Path.Combine(_rootDir, "ps3recomp", "build", "ps3recomp_runtime.lib");
            string sys32 = Environment.GetFolderPath(Environment.SpecialFolder.System);
            bool hasD3d12 = File.Exists(Path.Combine(sys32, "d3d12.dll"));
            bool hasVulkan = File.Exists(Path.Combine(sys32, "vulkan-1.dll"));
            bool hasVcRt = File.Exists(Path.Combine(sys32, "vcruntime140_1.dll")) || File.Exists(Path.Combine(sys32, "vcruntime140.dll"));

            string selectedBackend = _state.defaultBackend == "Vulkan" ? "Vulkan" : "D3D12";
            string selectedTheme = string.IsNullOrEmpty(_state.accentTheme) ? "blue" : _state.accentTheme;
            bool autoCheck = _state.autoCheckUpdates != false;
            string freeDisk = "-";
            try
            {
                var di = new DriveInfo(Path.GetPathRoot(_rootDir));
                freeDisk = FormatSize(di.AvailableFreeSpace) + " / " + FormatSize(di.TotalSize);
            }
            catch { }

            var dlg = CreateDarkModal(480, 488, Ps3Theme.AccentBright);

            var badge = new Label { Location = new Point(24, 22), Size = new Size(40, 40), BackColor = Color.Transparent };
            badge.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (var p = Ps3Theme.RoundRect(new RectangleF(0, 0, 39, 39), 11f))
                using (var b = new LinearGradientBrush(new RectangleF(0, 0, 40, 40), Ps3Theme.AccentDeep, Ps3Theme.AccentBright, 45f))
                    e.Graphics.FillPath(b, p);
                using (var f = new Font("Segoe UI", 14f, FontStyle.Bold))
                    TextRenderer.DrawText(e.Graphics, "\u2699", f, badge.ClientRectangle, Color.White,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            };
            dlg.Controls.Add(badge);

            dlg.Controls.Add(new Label
            {
                Text = T("Pengaturan Global", "Global Settings"),
                Location = new Point(76, 20),
                Size = new Size(340, 26),
                Font = new Font("Segoe UI", 13f, FontStyle.Bold),
                ForeColor = Ps3Theme.Text,
                UseMnemonic = false
            });
            dlg.Controls.Add(new Label
            {
                Text = T("Konfigurasi default & status prasyarat PC.", "Default configuration & PC prerequisite status."),
                Location = new Point(77, 46),
                Size = new Size(360, 20),
                Font = new Font("Segoe UI", 8.6f),
                ForeColor = Ps3Theme.Muted,
                UseMnemonic = false
            });

            dlg.Controls.Add(new Label
            {
                Text = T("BACKEND GRAFIS DEFAULT", "DEFAULT GRAPHICS BACKEND"),
                Location = new Point(26, 82),
                AutoSize = true,
                Font = new Font("Segoe UI", 7.4f, FontStyle.Bold),
                ForeColor = Ps3Theme.Muted,
                UseMnemonic = false
            });

            var btnD3d = new PillButton { Text = "D3D12 (Windows)", Location = new Point(24, 102), Size = new Size(210, 36) };
            var btnVk = new PillButton { Text = "Vulkan", Location = new Point(246, 102), Size = new Size(210, 36) };
            Action syncBackendUi = () =>
            {
                bool d3d = selectedBackend == "D3D12";
                btnD3d.FillA = d3d ? Ps3Theme.AccentDeep : Ps3Theme.Surface;
                btnD3d.FillB = d3d ? Ps3Theme.Accent : Ps3Theme.Surface;
                btnD3d.ForeColor = d3d ? Color.White : Ps3Theme.Muted;
                btnD3d.ShowBorder = !d3d;
                btnVk.FillA = !d3d ? Ps3Theme.AccentDeep : Ps3Theme.Surface;
                btnVk.FillB = !d3d ? Ps3Theme.Accent : Ps3Theme.Surface;
                btnVk.ForeColor = !d3d ? Color.White : Ps3Theme.Muted;
                btnVk.ShowBorder = d3d;
                btnD3d.Invalidate();
                btnVk.Invalidate();
            };
            btnD3d.Click += (s, e) => { selectedBackend = "D3D12"; syncBackendUi(); };
            btnVk.Click += (s, e) => { selectedBackend = "Vulkan"; syncBackendUi(); };
            syncBackendUi();
            dlg.Controls.Add(btnD3d);
            dlg.Controls.Add(btnVk);

            // Auto-Check Update toggle
            dlg.Controls.Add(new Label
            {
                Text = T("CEK UPDATE OTOMATIS SAAT STARTUP", "AUTO-CHECK UPDATES ON STARTUP"),
                Location = new Point(26, 154),
                AutoSize = true,
                Font = new Font("Segoe UI", 7.4f, FontStyle.Bold),
                ForeColor = Ps3Theme.Muted,
                UseMnemonic = false
            });
            var btnAutoOn = new PillButton { Text = T("Aktif", "On"), Location = new Point(24, 174), Size = new Size(104, 30) };
            var btnAutoOff = new PillButton { Text = T("Mati", "Off"), Location = new Point(136, 174), Size = new Size(104, 30) };
            Action syncAutoUi = () =>
            {
                btnAutoOn.FillA = autoCheck ? Color.FromArgb(18, 138, 98) : Ps3Theme.Surface;
                btnAutoOn.FillB = autoCheck ? Ps3Theme.Ok : Ps3Theme.Surface;
                btnAutoOn.ForeColor = autoCheck ? Color.FromArgb(6, 22, 16) : Ps3Theme.Muted;
                btnAutoOn.ShowBorder = !autoCheck;
                btnAutoOff.FillA = !autoCheck ? Color.FromArgb(90, 48, 56) : Ps3Theme.Surface;
                btnAutoOff.FillB = !autoCheck ? Color.FromArgb(156, 62, 74) : Ps3Theme.Surface;
                btnAutoOff.ForeColor = !autoCheck ? Color.White : Ps3Theme.Muted;
                btnAutoOff.ShowBorder = autoCheck;
                btnAutoOn.Invalidate();
                btnAutoOff.Invalidate();
            };
            btnAutoOn.Click += (s, e) => { autoCheck = true; syncAutoUi(); };
            btnAutoOff.Click += (s, e) => { autoCheck = false; syncAutoUi(); };
            syncAutoUi();
            dlg.Controls.Add(btnAutoOn);
            dlg.Controls.Add(btnAutoOff);

            // PC Prerequisites status card
            // Accent Theme selector
            dlg.Controls.Add(new Label
            {
                Text = T("TEMA AKSEN HUB", "HUB ACCENT THEME"),
                Location = new Point(26, 214),
                AutoSize = true,
                Font = new Font("Segoe UI", 7.4f, FontStyle.Bold),
                ForeColor = Ps3Theme.Muted,
                UseMnemonic = false
            });
            var btnThBlue = new PillButton { Text = "Obsidian Blue", Location = new Point(24, 234), Size = new Size(138, 30) };
            var btnThGraph = new PillButton { Text = "Graphite", Location = new Point(170, 234), Size = new Size(138, 30) };
            var btnThPurp = new PillButton { Text = "Midnight Purple", Location = new Point(316, 234), Size = new Size(140, 30) };
            Action syncThemeUi = () =>
            {
                bool b = selectedTheme == "blue", gr = selectedTheme == "graphite", pu = selectedTheme == "purple";
                btnThBlue.FillA = b ? Color.FromArgb(0, 92, 208) : Ps3Theme.Surface;
                btnThBlue.FillB = b ? Color.FromArgb(0, 156, 255) : Ps3Theme.Surface;
                btnThBlue.ForeColor = b ? Color.White : Ps3Theme.Muted;
                btnThBlue.ShowBorder = !b;
                btnThGraph.FillA = gr ? Color.FromArgb(62, 74, 96) : Ps3Theme.Surface;
                btnThGraph.FillB = gr ? Color.FromArgb(108, 126, 156) : Ps3Theme.Surface;
                btnThGraph.ForeColor = gr ? Color.White : Ps3Theme.Muted;
                btnThGraph.ShowBorder = !gr;
                btnThPurp.FillA = pu ? Color.FromArgb(92, 52, 192) : Ps3Theme.Surface;
                btnThPurp.FillB = pu ? Color.FromArgb(142, 88, 248) : Ps3Theme.Surface;
                btnThPurp.ForeColor = pu ? Color.White : Ps3Theme.Muted;
                btnThPurp.ShowBorder = !pu;
                btnThBlue.Invalidate(); btnThGraph.Invalidate(); btnThPurp.Invalidate();
            };
            btnThBlue.Click += (s, e) => { selectedTheme = "blue"; syncThemeUi(); };
            btnThGraph.Click += (s, e) => { selectedTheme = "graphite"; syncThemeUi(); };
            btnThPurp.Click += (s, e) => { selectedTheme = "purple"; syncThemeUi(); };
            syncThemeUi();
            dlg.Controls.AddRange(new Control[] { btnThBlue, btnThGraph, btnThPurp });

            var statusCard = new Panel { Location = new Point(24, 276), Size = new Size(432, 96), BackColor = Color.Transparent };
            statusCard.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (var p = Ps3Theme.RoundRect(new RectangleF(0.5f, 0.5f, statusCard.Width - 2f, statusCard.Height - 2f), 12f))
                using (var bg = new SolidBrush(Ps3Theme.Surface))
                using (var pen = new Pen(Color.FromArgb(44, 62, 92), 1f))
                {
                    e.Graphics.FillPath(bg, p);
                    e.Graphics.DrawPath(pen, p);
                }
            };
            bool rtOk = File.Exists(rtLib);
            statusCard.Controls.Add(new Label
            {
                Text = string.Format("Engine ps3recomp_runtime.lib:  {0}", rtOk ? "OK \u2713" : T("Belum ditemukan", "Not found")),
                Location = new Point(16, 10),
                Size = new Size(400, 18),
                ForeColor = rtOk ? Ps3Theme.Ok : Ps3Theme.Warn,
                BackColor = Ps3Theme.Surface,
                Font = new Font("Segoe UI", 8.6f, FontStyle.Bold),
                UseMnemonic = false
            });
            statusCard.Controls.Add(new Label
            {
                Text = string.Format("D3D12: {0}    Vulkan: {1}    VC++ x64: {2}",
                    hasD3d12 ? "OK \u2713" : "-",
                    hasVulkan ? "OK \u2713" : "-",
                    hasVcRt ? "OK \u2713" : "-"),
                Location = new Point(16, 32),
                Size = new Size(400, 18),
                ForeColor = (hasD3d12 && hasVcRt) ? Ps3Theme.AccentBright : Ps3Theme.Warn,
                BackColor = Ps3Theme.Surface,
                Font = new Font("Segoe UI", 8.2f, FontStyle.Bold),
                UseMnemonic = false
            });
            statusCard.Controls.Add(new Label
            {
                Text = string.Format(T("Sisa Disk: {0}", "Free Disk: {0}"), freeDisk),
                Location = new Point(16, 52),
                Size = new Size(400, 18),
                ForeColor = Ps3Theme.Gold,
                BackColor = Ps3Theme.Surface,
                Font = new Font("Segoe UI", 8.1f, FontStyle.Bold),
                UseMnemonic = false
            });
            statusCard.Controls.Add(new Label
            {
                Text = string.Format(T("Folder PS3 terakhir: {0}", "Last PS3 folder: {0}"),
                    string.IsNullOrEmpty(_state.lastDiscDir) ? "-" : _state.lastDiscDir),
                Location = new Point(16, 72),
                Size = new Size(400, 18),
                ForeColor = Ps3Theme.Muted,
                BackColor = Ps3Theme.Surface,
                Font = new Font("Segoe UI", 8.0f),
                UseMnemonic = false
            });
            dlg.Controls.Add(statusCard);

            var btnExport = new PillButton { Text = T("Export Profil", "Export Profile"), Location = new Point(24, 386), Size = new Size(210, 32) };
            var btnImport = new PillButton { Text = T("Import Profil", "Import Profile"), Location = new Point(246, 386), Size = new Size(210, 32) };
            btnExport.Click += (s, e) =>
            {
                using (var sfd = new SaveFileDialog { Filter = "JSON (*.json)|*.json", FileName = "ps3-hub-profile.json" })
                {
                    if (sfd.ShowDialog(dlg) != DialogResult.OK) return;
                    try { File.WriteAllText(sfd.FileName, _json.Serialize(_state), new UTF8Encoding(false)); ShowToast(T("Profil diexport!", "Profile exported!")); }
                    catch (Exception ex) { ShowInfoPopup("Error", ex.Message); }
                }
            };
            btnImport.Click += (s, e) =>
            {
                using (var ofd = new OpenFileDialog { Filter = "JSON (*.json)|*.json" })
                {
                    if (ofd.ShowDialog(dlg) != DialogResult.OK) return;
                    try
                    {
                        var st = _json.Deserialize<HubUserState>(File.ReadAllText(ofd.FileName, Encoding.UTF8));
                        if (st != null)
                        {
                            _state = st;
                            if (_state.stats == null) _state.stats = new Dictionary<string, GamePlayStat>(StringComparer.OrdinalIgnoreCase);
                            SaveState();
                            Ps3Theme.ApplyAccentTheme(_state.accentTheme);
                            RenderGames();
                            dlg.Close();
                            ShowToast(T("Profil diimport!", "Profile imported!"));
                        }
                    }
                    catch (Exception ex) { ShowInfoPopup("Error", ex.Message); }
                }
            };
            dlg.Controls.AddRange(new Control[] { btnExport, btnImport });

            var btnCancel = new PillButton
            {
                Text = T("Batal", "Cancel"),
                Location = new Point(24, 434),
                Size = new Size(124, 36)
            };
            btnCancel.Click += (s, e) => dlg.Close();
            var btnSave = new PillButton
            {
                Text = T("Simpan", "Save"),
                FillA = Ps3Theme.AccentDeep,
                FillB = Ps3Theme.Accent,
                ShowBorder = false,
                Location = new Point(316, 434),
                Size = new Size(140, 36)
            };
            btnSave.Click += (s, e) =>
            {
                _state.defaultBackend = selectedBackend;
                _state.autoCheckUpdates = autoCheck;
                _state.accentTheme = selectedTheme;
                Ps3Theme.ApplyAccentTheme(_state.accentTheme);
                SaveState();
                Invalidate(true);
                RenderGames();
                dlg.Close();
                ShowToast(T("Pengaturan disimpan!", "Settings saved!"));
            };

            dlg.Controls.AddRange(new Control[] { btnCancel, btnSave });
            dlg.ShowDialog(this);
        }

        private static bool IsNewerVersion(string candidate, string current)
        {
            if (string.IsNullOrEmpty(candidate)) return false;
            if (string.IsNullOrEmpty(current)) return true;
            var mc = Regex.Match(candidate, @"(\d+)\.(\d+)(?:\.(\d+))?");
            var ml = Regex.Match(current, @"(\d+)\.(\d+)(?:\.(\d+))?");
            if (!mc.Success || !ml.Success)
                return !string.Equals(candidate, current, StringComparison.OrdinalIgnoreCase);
            Version vc = new Version(
                int.Parse(mc.Groups[1].Value),
                int.Parse(mc.Groups[2].Value),
                mc.Groups[3].Success ? int.Parse(mc.Groups[3].Value) : 0);
            Version vl = new Version(
                int.Parse(ml.Groups[1].Value),
                int.Parse(ml.Groups[2].Value),
                ml.Groups[3].Success ? int.Parse(ml.Groups[3].Value) : 0);
            return vc > vl;
        }

        private void CheckUpdatesAsync() { CheckUpdatesAsync(false); }

        private void CheckUpdatesAsync(bool manualCheck)
        {
            Task.Factory.StartNew(() =>
            {
                try
                {
                    using (var wc = new WebClient())
                    {
                        wc.Headers.Add("User-Agent", "PS3-Native-PC-Hub/" + AppVersion);
                        wc.Encoding = Encoding.UTF8;
                        string json = wc.DownloadString("https://api.github.com/repos/" + GhRepo + "/releases?per_page=50");
                        var releases = _json.Deserialize<List<Dictionary<string, object>>>(json);
                        if (releases == null) return;

                        var localTags = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                        var localFolders = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                        var localTitles = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                        if (Directory.Exists(_gamesDir))
                        {
                            foreach (var dir in Directory.GetDirectories(_gamesDir))
                            {
                                string hv = Path.Combine(dir, ".hub_version.json");
                                if (!File.Exists(hv)) continue;
                                try
                                {
                                    var vi = _json.Deserialize<HubVersionInfo>(File.ReadAllText(hv, Encoding.UTF8));
                                    string fname = Path.GetFileName(dir);
                                    string slug = Regex.Replace(fname.ToLowerInvariant(), "[^a-z0-9]+", "-").Trim('-');
                                    if (vi != null && !string.IsNullOrEmpty(vi.tag))
                                    {
                                        localTags[slug] = vi.tag;
                                        localFolders[slug] = fname;
                                        localTitles[slug] = fname;
                                    }
                                    string gp = Path.Combine(dir, "game.json");
                                    if (File.Exists(gp))
                                    {
                                        var gm = _json.Deserialize<HubGameManifest>(File.ReadAllText(gp, Encoding.UTF8));
                                        if (gm != null && !string.IsNullOrEmpty(gm.title)) localTitles[slug] = gm.title;
                                    }
                                }
                                catch { }
                            }
                        }

                        var foundSlugs = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                        var foundUrls = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                        var updates = new List<UpdateItem>();
                        var remoteGames = new List<CatalogGame>();
                        var seenRemote = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                        string hubTag = null, hubUrl = null;
                        foreach (var rel in releases)
                        {
                            string tag = rel.ContainsKey("tag_name") && rel["tag_name"] != null ? rel["tag_name"].ToString() : "";
                            string url = rel.ContainsKey("html_url") && rel["html_url"] != null ? rel["html_url"].ToString() : "";
                            string body = rel.ContainsKey("body") && rel["body"] != null ? rel["body"].ToString() : "";
                            string assetUrl = "", assetName = "", assetUpdated = "";
                            long assetSize = 0;
                            if (rel.ContainsKey("assets") && rel["assets"] is System.Collections.ArrayList)
                            {
                                var arr = (System.Collections.ArrayList)rel["assets"];
                                if (arr.Count > 0 && arr[0] is Dictionary<string, object>)
                                {
                                    var a0 = (Dictionary<string, object>)arr[0];
                                    if (a0.ContainsKey("browser_download_url") && a0["browser_download_url"] != null) assetUrl = a0["browser_download_url"].ToString();
                                    if (a0.ContainsKey("name") && a0["name"] != null) assetName = a0["name"].ToString();
                                    if (a0.ContainsKey("updated_at") && a0["updated_at"] != null) assetUpdated = a0["updated_at"].ToString();
                                    if (a0.ContainsKey("size") && a0["size"] != null) long.TryParse(a0["size"].ToString(), out assetSize);
                                }
                            }

                            if (tag.StartsWith("ps3-native-hub-", StringComparison.OrdinalIgnoreCase))
                            {
                                string ver = tag.Substring("ps3-native-hub-".Length);
                                if (IsNewerVersion(ver, AppVersion) && (hubTag == null || IsNewerVersion(ver, hubTag)))
                                {
                                    hubTag = ver;
                                    hubUrl = url;
                                    updates.RemoveAll(x => x.Kind == "hub");
                                    updates.Add(new UpdateItem
                                    {
                                        Kind = "hub",
                                        Slug = "ps3-native-hub",
                                        Title = "PS3 Native PC Hub",
                                        CurrentTag = AppVersion,
                                        LatestTag = ver,
                                        ReleaseUrl = url,
                                        AssetUrl = assetUrl,
                                        AssetName = assetName,
                                        AssetSize = assetSize,
                                        UpdatedAt = assetUpdated,
                                        Notes = body
                                    });
                                }
                            }
                            else
                            {
                                bool matchedLocal = false;
                                foreach (var kv in localTags)
                                {
                                    if (tag.StartsWith(kv.Key + "-v", StringComparison.OrdinalIgnoreCase))
                                    {
                                        matchedLocal = true;
                                        if (IsNewerVersion(tag, kv.Value) && !foundSlugs.Contains(kv.Key))
                                        {
                                            foundSlugs.Add(kv.Key);
                                            foundUrls[kv.Key] = url;
                                            updates.Add(new UpdateItem
                                            {
                                                Kind = "game",
                                                Slug = kv.Key,
                                                FolderName = localFolders[kv.Key],
                                                Title = localTitles[kv.Key],
                                                CurrentTag = kv.Value,
                                                LatestTag = tag,
                                                ReleaseUrl = url,
                                                AssetUrl = assetUrl,
                                                AssetName = assetName,
                                                AssetSize = assetSize,
                                                UpdatedAt = assetUpdated,
                                                Notes = body
                                            });
                                        }
                                    }
                                }
                                // Remote catalog item (not installed locally yet)
                                var rm = Regex.Match(tag, @"^(.+)-v(\d+\.\d+.*)$", RegexOptions.IgnoreCase);
                                if (!matchedLocal && rm.Success && !seenRemote.Contains(rm.Groups[1].Value))
                                {
                                    string rSlug = rm.Groups[1].Value;
                                    string rVer = "v" + rm.Groups[2].Value;
                                    seenRemote.Add(rSlug);
                                    string rTitle = rel.ContainsKey("name") && rel["name"] != null ? rel["name"].ToString() : rSlug;
                                    rTitle = Regex.Replace(rTitle, @"\s*-\s*Native PC Port.*$", "", RegexOptions.IgnoreCase).Trim();
                                    Color ca, cb; string cInit;
                                    Ps3Theme.LookupColors(rTitle, "PS3", out ca, out cb, out cInit);
                                    remoteGames.Add(new CatalogGame(rSlug, rTitle, rTitle, "PS3", ca, cb, cInit)
                                    {
                                        IsRemote = true,
                                        RemoteTag = tag,
                                        Version = rVer,
                                        AssetUrl = assetUrl,
                                        AssetName = assetName,
                                        AssetSize = assetSize,
                                        ReleaseUrl = url,
                                        Notes = body
                                    });
                                }
                            }
                        }

                        if (!IsDisposed && IsHandleCreated)
                        {
                            BeginInvoke((Action)(() =>
                            {
                                _updateSlugs.Clear();
                                _updateUrls.Clear();
                                _pendingUpdates.Clear();
                                _remoteCatalog.Clear();
                                foreach (var s in foundSlugs) _updateSlugs.Add(s);
                                foreach (var kv in foundUrls) _updateUrls[kv.Key] = kv.Value;
                                _pendingUpdates.AddRange(updates);
                                _remoteCatalog.AddRange(remoteGames);
                                _latestHubTag = hubTag;
                                _latestHubUrl = hubUrl;
                                _btnHubUpdate.Visible = true;
                                if (updates.Count > 0)
                                {
                                    _btnHubUpdate.FillA = Color.FromArgb(0, 112, 224);
                                    _btnHubUpdate.FillB = Color.FromArgb(0, 174, 240);
                                    _btnHubUpdate.ShowBorder = false;
                                    _btnHubUpdate.ForeColor = Color.White;
                                    _btnHubUpdate.Text = hubTag != null
                                        ? "\u2B07 Update Hub: " + hubTag
                                        : string.Format("\u2B07 {0} Update Tersedia", updates.Count);
                                }
                                else
                                {
                                    _btnHubUpdate.FillA = Color.FromArgb(22, 34, 56);
                                    _btnHubUpdate.FillB = Color.FromArgb(22, 34, 56);
                                    _btnHubUpdate.ShowBorder = true;
                                    _btnHubUpdate.ForeColor = Ps3Theme.AccentBright;
                                    _btnHubUpdate.Text = T("Cek Update", "Check Update");
                                }
                                _btnHubUpdate.Invalidate();
                                RenderGames();

                                if (updates.Count > 0 && (!_updatePopupShown || manualCheck))
                                {
                                    _updatePopupShown = true;
                                    ShowUpdatePopup();
                                }
                                else if (manualCheck && updates.Count == 0)
                                {
                                    ShowInfoPopup(
                                        T("Sudah Versi Terbaru!", "You're Up to Date!"),
                                        string.Format(T("PS3 Native PC Hub ({0}) dan seluruh game Anda sudah berada di versi terbaru.",
                                                        "PS3 Native PC Hub ({0}) and all your games are on the latest version."), AppVersion));
                                }
                            }));
                        }
                    }
                }
                catch { }
            });
        }

        [DllImport("user32.dll")]
        private static extern bool ReleaseCapture();
        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

        private Form CreateDarkModal(int w, int h, Color accentBorder)
        {
            var dlg = new Form
            {
                Size = new Size(w, h),
                StartPosition = FormStartPosition.CenterParent,
                FormBorderStyle = FormBorderStyle.None,
                BackColor = Ps3Theme.Header,
                ForeColor = Ps3Theme.Text,
                ShowInTaskbar = false
            };
            using (var rp = Ps3Theme.RoundRect(new RectangleF(0, 0, w, h), 16f))
                dlg.Region = new Region(rp);
            dlg.Paint += (s, e) =>
            {
                var g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                using (var bp = Ps3Theme.RoundRect(new RectangleF(0.5f, 0.5f, w - 2f, h - 2f), 16f))
                using (var pen = new Pen(Color.FromArgb(110, accentBorder), 1.4f))
                    g.DrawPath(pen, bp);
                using (var topGrad = new LinearGradientBrush(new Rectangle(0, 0, w, 4), accentBorder, Color.FromArgb(0, accentBorder), 0f))
                    g.FillRectangle(topGrad, 16, 1, w - 32, 3);
            };
            dlg.MouseDown += (s, e) =>
            {
                if (e.Button == MouseButtons.Left && e.Y < 64)
                {
                    ReleaseCapture();
                    SendMessage(dlg.Handle, 0x00A1, new IntPtr(2), IntPtr.Zero);
                }
            };
            var btnX = new PillButton
            {
                Text = "\u00D7",
                FillA = Color.FromArgb(24, 34, 54),
                FillB = Color.FromArgb(24, 34, 54),
                BorderColor = Color.FromArgb(48, 66, 98),
                HoverBorderColor = Color.FromArgb(255, 96, 112),
                Size = new Size(28, 28),
                Location = new Point(w - 42, 14),
                Font = new Font("Segoe UI", 11f, FontStyle.Bold),
                ForeColor = Ps3Theme.Muted
            };
            btnX.Click += (s, e) => dlg.Close();
            dlg.Controls.Add(btnX);
            return dlg;
        }

        private void ShowUpdatePopup()
        {
            if (_pendingUpdates.Count == 0) return;

            int listH = Math.Min(184, Math.Max(60, _pendingUpdates.Count * 64 - 8));
            int dlgH = 264 + listH + 108;
            var dlg = CreateDarkModal(568, dlgH, Ps3Theme.AccentBright);

            var badge = new Label
            {
                Text = "\u2B07",
                Location = new Point(24, 22),
                Size = new Size(40, 40),
                TextAlign = ContentAlignment.MiddleCenter,
                Font = new Font("Segoe UI", 15f, FontStyle.Bold),
                ForeColor = Color.White,
                BackColor = Color.Transparent
            };
            badge.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (var p = Ps3Theme.RoundRect(new RectangleF(0, 0, 39, 39), 11f))
                using (var b = new LinearGradientBrush(new RectangleF(0, 0, 40, 40), Ps3Theme.AccentDeep, Ps3Theme.AccentBright, 45f))
                    e.Graphics.FillPath(b, p);
                TextRenderer.DrawText(e.Graphics, "\u2B07", badge.Font, badge.ClientRectangle, Color.White,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            };
            dlg.Controls.Add(badge);

            dlg.Controls.Add(new Label
            {
                Text = string.Format(T("{0} Update Baru Tersedia!", "{0} New Update(s) Available!"), _pendingUpdates.Count),
                Location = new Point(76, 20),
                Size = new Size(420, 26),
                Font = new Font("Segoe UI", 13.5f, FontStyle.Bold),
                ForeColor = Ps3Theme.Text,
                UseMnemonic = false
            });
            dlg.Controls.Add(new Label
            {
                Text = T("Pilih komponen untuk diperbarui. Save & pengaturan tetap aman.",
                         "Select items to update. Save files & settings are preserved."),
                Location = new Point(77, 46),
                Size = new Size(440, 20),
                Font = new Font("Segoe UI", 8.8f),
                ForeColor = Ps3Theme.Muted,
                UseMnemonic = false
            });

            var list = new DarkUpdateListPanel(_pendingUpdates)
            {
                Location = new Point(24, 80),
                Size = new Size(520, listH)
            };
            dlg.Controls.Add(list);

            int notesLblY = 80 + listH + 14;
            dlg.Controls.Add(new Label
            {
                Text = T("CATATAN PEMBARUAN", "RELEASE NOTES"),
                Location = new Point(26, notesLblY),
                AutoSize = true,
                Font = new Font("Segoe UI", 7.4f, FontStyle.Bold),
                ForeColor = Ps3Theme.Muted,
                UseMnemonic = false
            });

            var notesPanel = new DarkChangelogPanel
            {
                Location = new Point(24, notesLblY + 18),
                Size = new Size(520, 148),
                BulletColor = Ps3Theme.AccentBright
            };
            notesPanel.SetText(string.IsNullOrWhiteSpace(_pendingUpdates[0].Notes)
                ? T("Tidak ada catatan rilis.", "No release notes.")
                : _pendingUpdates[0].Notes);
            list.OnSelectionChanged = i =>
            {
                if (i >= 0 && i < _pendingUpdates.Count)
                    notesPanel.SetText(string.IsNullOrWhiteSpace(_pendingUpdates[i].Notes)
                        ? T("Tidak ada catatan rilis.", "No release notes.")
                        : _pendingUpdates[i].Notes);
            };
            dlg.Controls.Add(notesPanel);

            int barY = notesLblY + 148 + 26;
            var bar = new DarkProgressBar
            {
                Location = new Point(24, barY),
                Size = new Size(520, 8),
                Visible = false
            };
            dlg.Controls.Add(bar);

            var statusLbl = new Label
            {
                Location = new Point(24, barY + 12),
                Size = new Size(520, 18),
                ForeColor = Ps3Theme.AccentBright,
                Font = new Font("Segoe UI", 8.0f),
                UseMnemonic = false,
                Text = ""
            };
            dlg.Controls.Add(statusLbl);

            int btnY = dlgH - 52;
            var btnLater = new PillButton
            {
                Text = T("Nanti Saja", "Later"),
                Location = new Point(24, btnY),
                Size = new Size(116, 36)
            };
            btnLater.Click += (s, e) => dlg.Close();

            var btnOpenGh = new PillButton
            {
                Text = "GitHub",
                Location = new Point(148, btnY),
                Size = new Size(96, 36)
            };
            btnOpenGh.Click += (s, e) =>
            {
                string u = _pendingUpdates[0].ReleaseUrl;
                if (!string.IsNullOrEmpty(u)) try { Process.Start(u); } catch { }
            };

            var btnUpdate = new PillButton
            {
                Text = T("Update Sekarang", "Update Now"),
                FillA = Ps3Theme.AccentDeep,
                FillB = Ps3Theme.Accent,
                ShowBorder = false,
                Location = new Point(368, btnY),
                Size = new Size(176, 36)
            };
            btnUpdate.Click += (s, e) =>
            {
                var selected = new List<UpdateItem>();
                for (int i = 0; i < list.Items.Count; i++)
                    if (list.Checked[i]) selected.Add(list.Items[i]);
                if (selected.Count == 0)
                {
                    MessageBox.Show(dlg, T("Pilih minimal 1 item update.", "Select at least 1 update item."), "Update", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                btnUpdate.Enabled = false;
                btnLater.Enabled = false;
                bar.Visible = true;
                bar.Value = 12;
                bar.Invalidate();
                statusLbl.Text = T("Mengunduh paket update...", "Downloading update package...");

                Task.Factory.StartNew(() =>
                {
                    bool restartHub = false;
                    string lastErr = null;
                    string tmpRoot = Path.Combine(Path.GetTempPath(), "ps3-native-update-" + Guid.NewGuid().ToString("N"));
                    Directory.CreateDirectory(tmpRoot);
                    try
                    {
                        for (int i = 0; i < selected.Count; i++)
                        {
                            var item = selected[i];
                            if (string.IsNullOrEmpty(item.AssetUrl))
                            {
                                Process.Start(item.ReleaseUrl);
                                continue;
                            }
                            string zipPath = Path.Combine(tmpRoot, (string.IsNullOrEmpty(item.AssetName) ? item.Slug + ".zip" : item.AssetName));
                            string exDir = Path.Combine(tmpRoot, "ex-" + i);
                            using (var wc = new WebClient())
                            {
                                wc.Headers.Add("User-Agent", "PS3-Native-PC-Hub/" + AppVersion);
                                wc.DownloadFile(item.AssetUrl, zipPath);
                            }
                            ZipFile.ExtractToDirectory(zipPath, exDir);

                            if (item.Kind == "hub")
                            {
                                string newExe = Path.Combine(exDir, "PS3 Native Hub.exe");
                                if (File.Exists(newExe))
                                {
                                    string curExe = Application.ExecutablePath;
                                    string oldExe = curExe + ".old";
                                    if (File.Exists(oldExe)) try { File.Delete(oldExe); } catch { }
                                    File.Move(curExe, oldExe);
                                    File.Copy(newExe, curExe, true);
                                    string newLogo = Path.Combine(exDir, "creator_logo.png");
                                    if (File.Exists(newLogo)) File.Copy(newLogo, Path.Combine(_rootDir, "creator_logo.png"), true);
                                    restartHub = true;
                                }
                            }
                            else
                            {
                                string dstDir = Path.Combine(_gamesDir, item.FolderName);
                                Directory.CreateDirectory(dstDir);
                                // Auto-backup saves before applying game update
                                string svDir = Path.Combine(dstDir, "saves");
                                if (Directory.Exists(svDir))
                                {
                                    var svFiles = Directory.GetFiles(svDir, "*", SearchOption.AllDirectories);
                                    if (svFiles.Length > 0)
                                    {
                                        try
                                        {
                                            string bDir = Path.Combine(_rootDir, "Backups");
                                            Directory.CreateDirectory(bDir);
                                            string bz = Path.Combine(bDir, item.Slug + "-preupdate-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".zip");
                                            using (var zf = ZipFile.Open(bz, ZipArchiveMode.Create))
                                            {
                                                foreach (var sf in svFiles)
                                                    zf.CreateEntryFromFile(sf, sf.Substring(svDir.Length).TrimStart('\\', '/').Replace('\\', '/'), CompressionLevel.Optimal);
                                            }
                                        }
                                        catch { }
                                    }
                                }
                                foreach (var fp in Directory.GetFiles(exDir, "*", SearchOption.AllDirectories))
                                {
                                    string rel = fp.Substring(exDir.Length).TrimStart('\\', '/');
                                    if (rel.StartsWith("saves\\", StringComparison.OrdinalIgnoreCase) || rel.StartsWith("saves/", StringComparison.OrdinalIgnoreCase)) continue;
                                    string fn = Path.GetFileName(fp).ToLowerInvariant();
                                    if (fn == ".hub_user_state.json" || fn == "launcher_settings.json") continue;
                                    string dst = Path.Combine(dstDir, rel);
                                    Directory.CreateDirectory(Path.GetDirectoryName(dst));
                                    File.Copy(fp, dst, true);
                                }
                                var hv = new HubVersionInfo { tag = item.LatestTag, name = item.AssetName, size = item.AssetSize, updatedAt = item.UpdatedAt };
                                File.WriteAllText(Path.Combine(dstDir, ".hub_version.json"), _json.Serialize(hv), new UTF8Encoding(false));
                            }

                            int pct = (int)((i + 1) * 100.0 / selected.Count);
                            dlg.BeginInvoke((Action)(() =>
                            {
                                bar.Value = Math.Min(100, pct);
                                bar.Invalidate();
                                statusLbl.Text = string.Format(T("Selesai: {0}", "Done: {0}"), item.Title);
                            }));
                        }
                    }
                    catch (Exception ex) { lastErr = ex.Message; }
                    finally { try { Directory.Delete(tmpRoot, true); } catch { } }

                    dlg.BeginInvoke((Action)(() =>
                    {
                        if (lastErr != null)
                        {
                            MessageBox.Show(dlg, T("Gagal update: ", "Update failed: ") + lastErr, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                            btnUpdate.Enabled = true;
                            btnLater.Enabled = true;
                            return;
                        }
                        if (restartHub)
                        {
                            var wnList = new List<string>();
                            foreach (var it in selected)
                            {
                                string body = string.IsNullOrWhiteSpace(it.Notes) ? T("Perbaikan stabilitas dan peningkatan performa.", "Stability fixes and performance improvements.") : it.Notes.Trim();
                                wnList.Add(string.Format("[{0}] {1} ({2})\n{3}", it.Kind == "hub" ? "HUB" : "GAME", it.Title, it.LatestTag, body));
                            }
                            try
                            {
                                var wn = new WhatsNewRecord
                                {
                                    title = T("Fitur Pembaruan Terbaru", "What's New in This Update"),
                                    version = _latestHubTag ?? AppVersion,
                                    notes = string.Join("\n\n────────────────────\n\n", wnList)
                                };
                                File.WriteAllText(Path.Combine(_rootDir, ".hub_whats_new.json"), _json.Serialize(wn), new UTF8Encoding(false));
                            }
                            catch { }
                            try { Process.Start(Application.ExecutablePath); } catch { }
                            Application.Exit();
                        }
                        else
                        {
                            var wnList = new List<string>();
                            foreach (var it in selected)
                            {
                                string body = string.IsNullOrWhiteSpace(it.Notes) ? T("Perbaikan stabilitas dan peningkatan performa.", "Stability fixes and performance improvements.") : it.Notes.Trim();
                                wnList.Add(string.Format("[GAME] {0} ({1})\n{2}", it.Title, it.LatestTag, body));
                            }
                            dlg.Close();
                            ShowWhatsNewPopup(
                                T("Fitur Pembaruan Terbaru", "What's New in This Update"),
                                selected.Count == 1 ? selected[0].LatestTag : selected.Count + " game",
                                string.Join("\n\n────────────────────\n\n", wnList));
                            _updatePopupShown = false;
                            CheckUpdatesAsync(false);
                        }
                    }));
                });
            };

            dlg.Controls.AddRange(new Control[] { btnLater, btnOpenGh, btnUpdate });
            dlg.ShowDialog(this);
        }

        private void CheckAndShowWhatsNew()
        {
            string wnPath = Path.Combine(_rootDir, ".hub_whats_new.json");
            if (!File.Exists(wnPath)) return;
            try
            {
                var wn = _json.Deserialize<WhatsNewRecord>(File.ReadAllText(wnPath, Encoding.UTF8));
                File.Delete(wnPath);
                if (wn != null && !string.IsNullOrWhiteSpace(wn.notes))
                    ShowWhatsNewPopup(wn.title ?? T("Fitur Pembaruan Terbaru", "What's New"), wn.version ?? AppVersion, wn.notes);
            }
            catch { try { File.Delete(wnPath); } catch { } }
        }

        private void ShowWhatsNewPopup(string title, string version, string notes)
        {
            var dlg = CreateDarkModal(560, 420, Ps3Theme.Ok);

            var badge = new Label
            {
                Location = new Point(24, 22),
                Size = new Size(40, 40),
                BackColor = Color.Transparent
            };
            badge.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (var p = Ps3Theme.RoundRect(new RectangleF(0, 0, 39, 39), 11f))
                using (var b = new LinearGradientBrush(new RectangleF(0, 0, 40, 40), Color.FromArgb(20, 152, 108), Ps3Theme.Ok, 45f))
                    e.Graphics.FillPath(b, p);
                using (var f = new Font("Segoe UI", 14f, FontStyle.Bold))
                    TextRenderer.DrawText(e.Graphics, "\u2713", f, badge.ClientRectangle, Color.White,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            };
            dlg.Controls.Add(badge);

            dlg.Controls.Add(new Label
            {
                Text = title + "  (" + version + ")",
                Location = new Point(76, 20),
                Size = new Size(424, 26),
                Font = new Font("Segoe UI", 13.0f, FontStyle.Bold),
                ForeColor = Ps3Theme.Text,
                UseMnemonic = false
            });
            dlg.Controls.Add(new Label
            {
                Text = T("Update berhasil dipasang! Berikut fitur & perubahan terbaru:",
                         "Update installed successfully! Here is what changed:"),
                Location = new Point(77, 46),
                Size = new Size(440, 20),
                Font = new Font("Segoe UI", 8.8f),
                ForeColor = Ps3Theme.Muted,
                UseMnemonic = false
            });

            var panel = new DarkChangelogPanel
            {
                Location = new Point(24, 80),
                Size = new Size(512, 268),
                BulletColor = Ps3Theme.Ok
            };
            panel.SetText(notes ?? "");
            dlg.Controls.Add(panel);

            var btnOk = new PillButton
            {
                Text = T("Oke, Mengerti", "Got It"),
                FillA = Color.FromArgb(18, 138, 98),
                FillB = Ps3Theme.Ok,
                ForeColor = Color.FromArgb(6, 22, 16),
                ShowBorder = false,
                Location = new Point(372, 366),
                Size = new Size(164, 36)
            };
            btnOk.Click += (s, e) => dlg.Close();
            dlg.Controls.Add(btnOk);
            dlg.ShowDialog(this);
        }

        private void ShowChangelogPopup()
        {
            string history = string.Join("\n", new[]
            {
                "[HUB] v1.3.5 (Terbaru)",
                "- Perbaiki ResolveEbootElf() agar otomatis fallback ke defaultDisc (EBOOT.elf) saat path masih berupa .iso",
                "",
                "────────────────────",
                "[HUB] v1.3.4",
                "- Perbaiki UI/UX Launcher: tombol BHS: ID / LANG: EN kini aktif & tidak menimpa teks hero",
                "- Ratakan grid 2 kolom grafis/FPS simetris & perbaiki deteksi hijau folder PS3_GAME",
                "",
                "────────────────────",
                "[HUB] v1.3.3",
                "- Hapus seluruh sisa kode, tema, parser ISO9660/CUE/SYSTEM.CNF, & nama properti warisan PS1/PS2 dari Launcher, Hub, dan script publish",
                "- Jadikan Launcher & Hub 100% khusus PS3 Native PC (PARAM.SFO, BLUS/BLES/BLJM/BCUS/NPUB, DualShock 3, savesDir, spuInterp, diagLog)",
                "",
                "────────────────────",
                "[HUB] v1.3.2",
                "- Bersihkan teks warisan PS1 di Launcher (SCPH1001.BIN -> LV2 HLE ps3recomp, OpenGL -> D3D12/Vulkan, PGXP -> SPU Job Interp)",
                "- Hubungkan dropdown Batas FPS (Uncapped / 144 / 120 / 60 FPS) & Log Diagnostik langsung ke ps3run.exe",
                "",
                "────────────────────",
                "[HUB] v1.3.1",
                "- Perbaiki GameLauncher.cs agar meluncurkan native PS3 (ps3run.exe \"<EBOOT.elf>\") tanpa argumen warisan PS1",
                "- Otomatis teruskan PS3_TARGET_FPS=0 (uncapped) & SPU_JOB_INTERP=1 untuk SPURS raw job",
                "",
                "────────────────────",
                "[HUB] v1.3.0",
                "- Toggle tampilan Grid / List di samping tombol Urut",
                "- Drag & Drop folder PS3_GAME, PARAM.SFO, .iso atau .pkg langsung ke jendela Hub",
                "- Auto-backup folder saves ke Backups\\ otomatis sebelum update game",
                "- Info ukuran folder game di Verifikasi File & sisa ruang disk di Settings",
                "- Export & Import profil Hub (.json) di modal Settings",
                "- Galeri Screenshot per game (folder shots\\) dari menu klik kanan",
                "- Pilihan Tema Aksen Hub (Obsidian Blue, Graphite, Midnight Purple) di Settings",
                "",
                "────────────────────",
                "[HUB] v1.2.0",
                "- Tab Katalog + tombol Install game langsung dari GitHub Releases",
                "- Hero Spotlight 'Lanjutkan Bermain' di atas daftar game",
                "- Menu klik kanan kartu game (Mainkan, Launcher, Shortcut Desktop, Save Folder, Verifikasi File, Uninstall simpan save)",
                "- Indikator Gamepad / XInput live di stats strip",
                "- Navigasi keyboard Big Picture (Panah, Enter, Esc)",
                "- Notifikasi Toast dark-glass ringkas di pojok kanan bawah",
                "- Toggle Auto-Check Update & cek prasyarat PC (D3D12, Vulkan, VC++ x64) di Settings",
                "- Sinkronisasi PARAM.SFO & deteksi EBOOT.BIN (ELF/SELF) di GameLauncher.cs",
                "",
                "────────────────────",
                "[HUB] v1.1.7",
                "- Tambah tombol Riwayat / Changelog untuk melihat seluruh daftar pembaruan dari semua versi",
                "- Tambah file dokumentasi CHANGELOG.md di repository GitHub",
                "",
                "────────────────────",
                "[HUB] v1.1.6",
                "- Pembersihan otomatis file PS3 Native Hub.exe.old setelah self-update berhasil",
                "- Rilis versi lama di GitHub Releases kini selalu dibersihkan otomatis sehingga hanya versi terbaru yang tampil",
                "",
                "────────────────────",
                "[HUB] v1.1.5",
                "- Redesign total modal Settings (borderless dark-glass PS3 XMB, tanpa title bar putih Windows)",
                "- Ganti dropdown ComboBox putih dengan 2 tombol pill modern: D3D12 (Windows) / Vulkan",
                "- Hapus tombol WORKFLOW.md dan Releases\\ dari Settings",
                "- Redesign total modal Saves agar seragam dark-glass PS3 XMB",
                "",
                "────────────────────",
                "[HUB] v1.1.4",
                "- Pisahkan fungsi tombol: Refresh hanya memuat ulang daftar game lokal (tanpa pop-up update)",
                "- Tambah tombol khusus Cek Update / Check Update di kanan stats strip",
                "",
                "────────────────────",
                "[HUB] v1.1.3",
                "- Ganti MessageBox putih bawaan Windows saat klik Cek Update dengan modal dark-glass custom",
                "- Dukungan Bahasa Indonesia & Inggris mengikuti toggle BHS: ID / EN",
                "",
                "────────────────────",
                "[HUB] v1.1.2",
                "- Perbaiki perbandingan versi di CheckUpdatesAsync dengan SemVer numerik (IsNewerVersion) agar tidak menawarkan downgrade",
                "",
                "────────────────────",
                "[HUB] v1.1.1",
                "- Redesign total pop-up Notifikasi Update & Fitur Pembaruan Terbaru (borderless dark-glass, sudut membulat, bisa di-drag)",
                "- Hapus scrollbar putih & kursor berkedip, diganti scrollbar tipis biru gelap custom",
                "- Daftar update berupa kartu modern dengan checkbox rounded, badge HUB/GAME, diff versi & pill ukuran MB",
                "- Perbaiki bug simbol '&' yang hilang di subtitle (UseMnemonic = false)",
                "",
                "────────────────────",
                "[HUB] v1.1.0",
                "- Tema baru PS3 XMB (obsidian + electric PlayStation blue)",
                "- Empty state kartu sambutan dengan 3 tombol aksi cepat",
                "- Search pill dengan ikon kaca pembesar, placeholder & tombol hapus",
                "- Stats strip (Game, Disc Siap, Playtime, Saves, Backend D3D12/Vulkan)",
                "- Parser PARAM.SFO & deteksi EBOOT.BIN (ELF vs SELF)",
                "- Manajer Saves (+ Backup Saves ZIP) & modal Settings global",
                "- Pelacakan Playtime & Terakhir Main + 4 mode sortir",
                "- Notifikasi & pop-up auto-updater + pop-up What's New otomatis setelah update",
                "",
                "────────────────────",
                "[HUB] v1.0.0",
                "- Rilis awal PS3 Native PC Hub & struktur proyek ps3-native-recomp",
                "- Integrasi engine sp00nznet/ps3recomp (clang-cl 23.1.7 + MSVC + CMake + Ninja)"
            });

            var dlg = CreateDarkModal(600, 500, Ps3Theme.AccentBright);

            var badge = new Label { Location = new Point(24, 22), Size = new Size(40, 40), BackColor = Color.Transparent };
            badge.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (var p = Ps3Theme.RoundRect(new RectangleF(0, 0, 39, 39), 11f))
                using (var b = new LinearGradientBrush(new RectangleF(0, 0, 40, 40), Ps3Theme.AccentDeep, Ps3Theme.AccentBright, 45f))
                    e.Graphics.FillPath(b, p);
                using (var f = new Font("Segoe UI", 13f, FontStyle.Bold))
                    TextRenderer.DrawText(e.Graphics, "\u2630", f, badge.ClientRectangle, Color.White,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            };
            dlg.Controls.Add(badge);

            dlg.Controls.Add(new Label
            {
                Text = T("Riwayat Pembaruan (Changelog)", "Update History (Changelog)"),
                Location = new Point(76, 20),
                Size = new Size(460, 26),
                Font = new Font("Segoe UI", 13.2f, FontStyle.Bold),
                ForeColor = Ps3Theme.Text,
                UseMnemonic = false
            });
            dlg.Controls.Add(new Label
            {
                Text = T("Daftar lengkap fitur & perbaikan dari semua versi PS3 Native PC Hub.",
                         "Complete list of features & fixes across all PS3 Native PC Hub versions."),
                Location = new Point(77, 46),
                Size = new Size(460, 20),
                Font = new Font("Segoe UI", 8.6f),
                ForeColor = Ps3Theme.Muted,
                UseMnemonic = false
            });

            var panel = new DarkChangelogPanel
            {
                Location = new Point(24, 80),
                Size = new Size(552, 348),
                BulletColor = Ps3Theme.AccentBright
            };
            panel.SetText(history);
            dlg.Controls.Add(panel);

            var btnClose = new PillButton
            {
                Text = T("Tutup", "Close"),
                FillA = Ps3Theme.AccentDeep,
                FillB = Ps3Theme.Accent,
                ShowBorder = false,
                Location = new Point(428, 444),
                Size = new Size(148, 36)
            };
            btnClose.Click += (s, e) => dlg.Close();
            dlg.Controls.Add(btnClose);
            dlg.ShowDialog(this);
        }

        private void ShowInfoPopup(string title, string message)
        {
            var dlg = CreateDarkModal(440, 198, Ps3Theme.Ok);

            var badge = new Label
            {
                Location = new Point(24, 24),
                Size = new Size(40, 40),
                BackColor = Color.Transparent
            };
            badge.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (var p = Ps3Theme.RoundRect(new RectangleF(0, 0, 39, 39), 11f))
                using (var b = new LinearGradientBrush(new RectangleF(0, 0, 40, 40), Color.FromArgb(20, 152, 108), Ps3Theme.Ok, 45f))
                    e.Graphics.FillPath(b, p);
                using (var f = new Font("Segoe UI", 14f, FontStyle.Bold))
                    TextRenderer.DrawText(e.Graphics, "\u2713", f, badge.ClientRectangle, Color.White,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            };
            dlg.Controls.Add(badge);

            dlg.Controls.Add(new Label
            {
                Text = title,
                Location = new Point(76, 22),
                Size = new Size(310, 26),
                Font = new Font("Segoe UI", 12.6f, FontStyle.Bold),
                ForeColor = Ps3Theme.Text,
                UseMnemonic = false
            });
            dlg.Controls.Add(new Label
            {
                Text = message,
                Location = new Point(77, 50),
                Size = new Size(338, 48),
                Font = new Font("Segoe UI", 9.0f),
                ForeColor = Ps3Theme.Muted,
                UseMnemonic = false
            });

            var btnOk = new PillButton
            {
                Text = T("Oke", "OK"),
                FillA = Ps3Theme.AccentDeep,
                FillB = Ps3Theme.Accent,
                ShowBorder = false,
                Location = new Point(292, 140),
                Size = new Size(124, 34)
            };
            btnOk.Click += (s, e) => dlg.Close();
            dlg.Controls.Add(btnOk);
            dlg.ShowDialog(this);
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

            try
            {
                if (!_state.stats.ContainsKey(g.Slug)) _state.stats[g.Slug] = new GamePlayStat();
                _state.stats[g.Slug].lastPlayedUtc = DateTime.UtcNow.ToString("o");
                SaveState();

                DateTime started = DateTime.UtcNow;
                var proc = Process.Start(new ProcessStartInfo(exe) { WorkingDirectory = folder, UseShellExecute = true });
                if (proc != null)
                {
                    Task.Factory.StartNew(() =>
                    {
                        try
                        {
                            proc.WaitForExit();
                            long secs = (long)(DateTime.UtcNow - started).TotalSeconds;
                            if (secs > 0 && !IsDisposed && IsHandleCreated)
                            {
                                BeginInvoke((Action)(() =>
                                {
                                    if (!_state.stats.ContainsKey(g.Slug)) _state.stats[g.Slug] = new GamePlayStat();
                                    _state.stats[g.Slug].playSeconds += secs;
                                    SaveState();
                                    RenderGames();
                                }));
                            }
                        }
                        catch { }
                    });
                }
            }
            catch { }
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
