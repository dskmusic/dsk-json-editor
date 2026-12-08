using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

namespace DskJson
{
    [ComImport, Guid("8CC497C0-A1DF-11CE-8098-00AA0047BE5D"), InterfaceType(ComInterfaceType.InterfaceIsDual)]
    interface ITextDocument
    {
        string GetName(); object GetSelection(); int GetStoryCount(); object GetStoryRanges(); int GetSaved(); void SetSaved(int v);
        object GetDefaultTabStop(); void SetDefaultTabStop(object v); void New(); void Open(ref object a, int b, int c); void Save(ref object a, int b, int c);
        int Freeze(); int Unfreeze(); void BeginEditCollection(); void EndEditCollection(); int Undo(int n); int Redo(int n);
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct CHARFORMAT2
    {
        public int cbSize; public uint dwMask, dwEffects; public int yHeight, yOffset, crTextColor;
        public byte bCharSet, bPitchAndFamily;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string szFaceName;
        public short wWeight, sSpacing; public int crBackColor, lcid, dwReserved;
        public short sStyle, wKerning; public byte bUnderlineType, bAnimation, bRevAuthor, bUnderlineColor;
    }

    [StructLayout(LayoutKind.Sequential)] struct CHARRANGE { public int min, max; }

    static class Native
    {
        [DllImport("user32.dll")] public static extern int SendMessage(IntPtr h, int m, int w, int l);
        [DllImport("user32.dll")] public static extern int SendMessage(IntPtr h, int m, int w, ref CHARFORMAT2 l);
        [DllImport("user32.dll")] public static extern int SendMessage(IntPtr h, int m, int w, ref CHARRANGE l);
        [DllImport("user32.dll")] public static extern int SendMessage(IntPtr h, int m, int w, out IntPtr l);
        [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)] public static extern int SetWindowTheme(IntPtr h, string a, string b);
        [DllImport("dwmapi.dll")] public static extern int DwmSetWindowAttribute(IntPtr h, int a, ref int v, int sz);
        [DllImport("shell32.dll")] public static extern void SHChangeNotify(int e, int f, IntPtr a, IntPtr b);
        [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);

        public static void DarkTitle(Control c, bool dark)
        {
            int v = dark ? 1 : 0;
            if (DwmSetWindowAttribute(c.Handle, 20, ref v, 4) != 0) DwmSetWindowAttribute(c.Handle, 19, ref v, 4);
        }
        public static void ThemeCtl(Control c, bool dark)
        {
            if (c.IsHandleCreated) SetWindowTheme(c.Handle, dark ? "DarkMode_Explorer" : "Explorer", null);
        }
    }

    class Th
    {
        public bool Dark;
        public Color Bg, Panel, Fg, Dim, Border, Hover, Accent, Gutter, GutterFg, Err, Ok, Key, Str, Num, Lit, Punct, Comment;
        public static Th Light = new Th
        {
            Dark = false, Bg = Color.White, Panel = Color.FromArgb(243, 243, 243), Fg = Color.FromArgb(30, 30, 30), Dim = Color.FromArgb(120, 120, 120),
            Border = Color.FromArgb(214, 214, 214), Hover = Color.FromArgb(215, 228, 242), Accent = Color.FromArgb(0, 120, 215),
            Gutter = Color.FromArgb(248, 248, 248), GutterFg = Color.FromArgb(140, 140, 140), Err = Color.FromArgb(205, 30, 30), Ok = Color.FromArgb(20, 140, 60),
            Key = Color.FromArgb(4, 81, 165), Str = Color.FromArgb(163, 21, 21), Num = Color.FromArgb(9, 134, 88), Lit = Color.FromArgb(160, 0, 200),
            Punct = Color.FromArgb(110, 110, 110), Comment = Color.FromArgb(0, 128, 0)
        };
        public static Th DarkT = new Th
        {
            Dark = true, Bg = Color.FromArgb(30, 30, 30), Panel = Color.FromArgb(37, 37, 38), Fg = Color.FromArgb(212, 212, 212), Dim = Color.FromArgb(150, 150, 150),
            Border = Color.FromArgb(63, 63, 66), Hover = Color.FromArgb(62, 62, 66), Accent = Color.FromArgb(0, 122, 204),
            Gutter = Color.FromArgb(30, 30, 30), GutterFg = Color.FromArgb(110, 110, 110), Err = Color.FromArgb(244, 90, 90), Ok = Color.FromArgb(90, 200, 120),
            Key = Color.FromArgb(156, 220, 254), Str = Color.FromArgb(206, 145, 120), Num = Color.FromArgb(181, 206, 168), Lit = Color.FromArgb(197, 134, 192),
            Punct = Color.FromArgb(150, 150, 150), Comment = Color.FromArgb(106, 153, 85)
        };
        public Color Tok(int t)
        {
            switch (t) { case 0: return Key; case 1: return Str; case 2: return Num; case 3: return Lit; case 4: return Punct; default: return Comment; }
        }
    }

    class Doc
    {
        public string Fp; public Ed Ed; public Encoding Enc = new UTF8Encoding(false); public string Eol = "\r\n";
        public bool Dirty, Loading, TokDirty = true; public int Num;
        public JN Root; public JErr Err; public string Src = "";
        public List<JN> Flat = new List<JN>(); public List<int> Tok = new List<int>();
        public HashSet<string> Exp = new HashSet<string>();
        public string Name { get { return Fp != null ? Path.GetFileName(Fp) : L.T("Sin título") + " " + Num; } }
    }

    class Ed : RichTextBox
    {
        public event EventHandler Scrolled; public event Action<int> ZoomReq;
        int lastFirst = -1; ITextDocument od;

        public Ed()
        {
            DetectUrls = false; AcceptsTab = true; HideSelection = false; BorderStyle = BorderStyle.None; WordWrap = false;
            RichTextShortcutsEnabled = false; AutoWordSelection = false; EnableAutoDragDrop = false; AllowDrop = true;
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            Native.SendMessage(Handle, 0xD3, 1, 8 + 8 * 65536 * 0); // margen izquierdo 8px, separa el cursor del borde del gutter
        }

        public void UndoSuspend(bool s)
        {
            if (od == null && IsHandleCreated)
            {
                IntPtr p; Native.SendMessage(Handle, 0x400 + 60, 0, out p);
                if (p != IntPtr.Zero) od = (ITextDocument)Marshal.GetObjectForIUnknown(p);
            }
            if (od != null) od.Undo(s ? -9999995 : -9999994);
        }

        public void Freeze(bool on) { if (!IsHandleCreated) return; Native.SendMessage(Handle, 0xB, on ? 0 : 1, 0); if (!on) Invalidate(); }

        public void Sel(int s, int e) { var r = new CHARRANGE(); r.min = s; r.max = e; Native.SendMessage(Handle, 0x437, 0, ref r); }

        public void Fmt(int s, int len, Color? fore, Color? back, bool autoBack)
        {
            if (!IsHandleCreated || len <= 0) return;
            var cf = new CHARFORMAT2(); cf.cbSize = Marshal.SizeOf(typeof(CHARFORMAT2));
            if (fore.HasValue) { cf.dwMask |= 0x40000000; cf.crTextColor = ColorTranslator.ToWin32(fore.Value); }
            if (back.HasValue) { cf.dwMask |= 0x04000000; cf.crBackColor = ColorTranslator.ToWin32(back.Value); }
            if (autoBack) { cf.dwMask |= 0x04000000; cf.dwEffects |= 0x04000000; }
            Sel(s, s + len);
            Native.SendMessage(Handle, 0x444, 1, ref cf);
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == 0x302) // WM_PASTE: solo texto plano
            {
                if (Clipboard.ContainsText()) SelectedText = Clipboard.GetText().Replace("\r\n", "\n").Replace("\r", "\n");
                return;
            }
            if (m.Msg == 0x20A && (ModifierKeys & Keys.Control) != 0)
            {
                int d = (short)((long)m.WParam >> 16);
                if (ZoomReq != null) ZoomReq(d);
                return;
            }
            base.WndProc(ref m);
            if (m.Msg == 0x115 || m.Msg == 0x20A || m.Msg == 0xF)
            {
                int f = Native.SendMessage(Handle, 0xCE, 0, 0);
                if (f != lastFirst) { lastFirst = f; if (Scrolled != null) Scrolled(this, EventArgs.Empty); }
            }
        }
    }

    class Gutter : Control
    {
        public Ed E; public Th T = Th.Light; public int ErrPos = -1;
        string cache = ""; List<int> starts = new List<int>(); bool dirty = true; int wantW = 40;
        public Gutter() { SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true); Width = 44; }
        public void Dirty() { dirty = true; Invalidate(); }
        public int LineCount { get { Ensure(); return starts.Count; } }
        void Ensure()
        {
            if (!dirty || E == null) return;
            cache = E.Text; starts.Clear(); starts.Add(0);
            for (int i = 0; i < cache.Length; i++) if (cache[i] == '\n') starts.Add(i + 1);
            dirty = false;
            int dg = Math.Max(3, starts.Count.ToString().Length);
            wantW = TextRenderer.MeasureText(new string('9', dg), Font, new Size(999, 99), TextFormatFlags.NoPadding).Width + 18;
        }
        public void PosToLC(int pos, out int ln, out int col)
        {
            Ensure(); int k = starts.BinarySearch(pos); if (k < 0) k = ~k - 1; if (k < 0) k = 0;
            ln = k + 1; col = pos - starts[k] + 1;
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics; g.Clear(T.Gutter);
            using (var p = new Pen(T.Border)) g.DrawLine(p, Width - 1, 0, Width - 1, Height);
            if (E == null || !E.IsHandleCreated) return;
            Ensure();
            if (wantW != Width) { int w = wantW; BeginInvoke(new Action(delegate { Width = w; })); }
            int errLn = -1;
            if (ErrPos >= 0) { int c; PosToLC(Math.Min(ErrPos, cache.Length), out errLn, out c); errLn--; }
            int first = Native.SendMessage(E.Handle, 0xCE, 0, 0), lc = Native.SendMessage(E.Handle, 0xBA, 0, 0);
            int lh = TextRenderer.MeasureText("9", E.Font, new Size(99, 99), TextFormatFlags.NoPadding).Height;
            for (int vl = first; vl < lc; vl++)
            {
                int idx = Native.SendMessage(E.Handle, 0xBB, vl, 0);
                Point pt = E.GetPositionFromCharIndex(idx);
                if (pt.Y > Height) break;
                int ln = starts.BinarySearch(idx); if (ln < 0) continue;
                bool bad = ln == errLn;
                if (bad) using (var b = new SolidBrush(Color.FromArgb(60, T.Err))) g.FillRectangle(b, 0, pt.Y, Width - 1, lh);
                TextRenderer.DrawText(g, (ln + 1).ToString(), E.Font, new Rectangle(0, pt.Y, Width - 8, lh), bad ? T.Err : T.GutterFg, TextFormatFlags.Right | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
            }
        }
    }

    class TabBar : Control
    {
        public List<Doc> Docs; public int Sel; public Th T = Th.Light; public float Sc = 1f;
        public event Action<int> Pick, Close; public event Action<int, Point> Menu; public event Action NewTab;
        int hot = -1; bool hotX; ToolTip tt = new ToolTip(); List<Rectangle> rc = new List<Rectangle>(); Rectangle plus;
        public TabBar() { SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true); }
        int S(int v) { return (int)(v * Sc); }
        void Lay()
        {
            rc.Clear(); int n = Docs.Count; int pw = S(30);
            int w = n == 0 ? S(120) : Math.Max(S(80), Math.Min(S(210), (Width - pw) / n));
            for (int i = 0; i < n; i++) rc.Add(new Rectangle(i * w, 0, w, Height));
            plus = new Rectangle(n * w, 0, pw, Height);
        }
        Rectangle XRect(Rectangle r) { int s = S(16); return new Rectangle(r.Right - s - S(6), r.Y + (r.Height - s) / 2, s, s); }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics; g.Clear(T.Panel); g.SmoothingMode = SmoothingMode.AntiAlias; Lay();
            for (int i = 0; i < rc.Count; i++)
            {
                var r = rc[i]; bool sel = i == Sel; var d = Docs[i];
                using (var b = new SolidBrush(sel ? T.Bg : (i == hot ? T.Hover : T.Panel))) g.FillRectangle(b, r);
                if (sel) using (var b = new SolidBrush(T.Accent)) g.FillRectangle(b, r.X, r.Y, r.Width, S(2));
                using (var p = new Pen(T.Border)) g.DrawLine(p, r.Right - 1, S(6), r.Right - 1, r.Bottom - S(6));
                var tr = new Rectangle(r.X + S(10), r.Y, r.Width - S(10) - S(26), r.Height);
                if (d.Dirty) { using (var b = new SolidBrush(T.Accent)) g.FillEllipse(b, tr.X, r.Y + r.Height / 2 - S(3), S(7), S(7)); tr.X += S(12); tr.Width -= S(12); }
                TextRenderer.DrawText(g, d.Name, Font, tr, sel ? T.Fg : T.Dim, TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.Left);
                if (sel || i == hot)
                {
                    var x = XRect(r);
                    if (i == hot && hotX) using (var b = new SolidBrush(T.Hover)) g.FillEllipse(b, x);
                    using (var p = new Pen(i == hot && hotX ? T.Fg : T.Dim, 1.4f)) { int m = S(5); g.DrawLine(p, x.X + m, x.Y + m, x.Right - m, x.Bottom - m); g.DrawLine(p, x.Right - m, x.Y + m, x.X + m, x.Bottom - m); }
                }
            }
            TextRenderer.DrawText(g, "+", new Font(Font.FontFamily, Font.Size + 4), plus, T.Dim, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            using (var p = new Pen(T.Border)) g.DrawLine(p, 0, Height - 1, Width, Height - 1);
        }
        int HitTab(Point p) { Lay(); for (int i = 0; i < rc.Count; i++) if (rc[i].Contains(p)) return i; return -1; }
        protected override void OnMouseMove(MouseEventArgs e)
        {
            int h = HitTab(e.Location); bool x = h >= 0 && XRect(rc[h]).Contains(e.Location);
            if (h != hot || x != hotX) { hot = h; hotX = x; Invalidate(); tt.SetToolTip(this, h >= 0 ? (Docs[h].Fp ?? Docs[h].Name) : ""); }
        }
        protected override void OnMouseLeave(EventArgs e) { hot = -1; hotX = false; Invalidate(); }
        protected override void OnMouseDown(MouseEventArgs e)
        {
            int h = HitTab(e.Location);
            if (h < 0) { if (plus.Contains(e.Location) && e.Button == MouseButtons.Left && NewTab != null) NewTab(); return; }
            if (e.Button == MouseButtons.Middle) { if (Close != null) Close(h); }
            else if (e.Button == MouseButtons.Right) { if (Pick != null) Pick(h); if (Menu != null) Menu(h, e.Location); }
            else if (XRect(rc[h]).Contains(e.Location) && (h == Sel || h == hot)) { if (Close != null) Close(h); }
            else if (Pick != null) Pick(h);
        }
    }

    class ThemeColors : ProfessionalColorTable
    {
        Th t; public ThemeColors(Th th) { t = th; UseSystemColors = false; }
        public override Color MenuItemSelected { get { return t.Hover; } }
        public override Color MenuItemSelectedGradientBegin { get { return t.Hover; } }
        public override Color MenuItemSelectedGradientEnd { get { return t.Hover; } }
        public override Color MenuItemBorder { get { return t.Hover; } }
        public override Color MenuBorder { get { return t.Border; } }
        public override Color MenuItemPressedGradientBegin { get { return t.Panel; } }
        public override Color MenuItemPressedGradientMiddle { get { return t.Panel; } }
        public override Color MenuItemPressedGradientEnd { get { return t.Panel; } }
        public override Color ToolStripDropDownBackground { get { return t.Panel; } }
        public override Color ImageMarginGradientBegin { get { return t.Panel; } }
        public override Color ImageMarginGradientMiddle { get { return t.Panel; } }
        public override Color ImageMarginGradientEnd { get { return t.Panel; } }
        public override Color MenuStripGradientBegin { get { return t.Panel; } }
        public override Color MenuStripGradientEnd { get { return t.Panel; } }
        public override Color ToolStripGradientBegin { get { return t.Panel; } }
        public override Color ToolStripGradientMiddle { get { return t.Panel; } }
        public override Color ToolStripGradientEnd { get { return t.Panel; } }
        public override Color ToolStripBorder { get { return t.Border; } }
        public override Color SeparatorDark { get { return t.Border; } }
        public override Color SeparatorLight { get { return t.Panel; } }
        public override Color ButtonSelectedGradientBegin { get { return t.Hover; } }
        public override Color ButtonSelectedGradientMiddle { get { return t.Hover; } }
        public override Color ButtonSelectedGradientEnd { get { return t.Hover; } }
        public override Color ButtonSelectedBorder { get { return t.Border; } }
        public override Color ButtonSelectedHighlight { get { return t.Hover; } }
        public override Color ButtonPressedGradientBegin { get { return t.Border; } }
        public override Color ButtonPressedGradientMiddle { get { return t.Border; } }
        public override Color ButtonPressedGradientEnd { get { return t.Border; } }
        public override Color ButtonPressedBorder { get { return t.Border; } }
        public override Color ButtonCheckedGradientBegin { get { return t.Hover; } }
        public override Color ButtonCheckedGradientMiddle { get { return t.Hover; } }
        public override Color ButtonCheckedGradientEnd { get { return t.Hover; } }
        public override Color CheckBackground { get { return t.Hover; } }
        public override Color CheckSelectedBackground { get { return t.Hover; } }
        public override Color CheckPressedBackground { get { return t.Hover; } }
        public override Color StatusStripGradientBegin { get { return t.Panel; } }
        public override Color StatusStripGradientEnd { get { return t.Panel; } }
        public override Color GripDark { get { return t.Border; } }
        public override Color GripLight { get { return t.Panel; } }
    }

    class ThemeRenderer : ToolStripProfessionalRenderer
    {
        Th t; public ThemeRenderer(Th th) : base(new ThemeColors(th)) { t = th; RoundedEdges = false; }
        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e) { e.TextColor = e.Item.Enabled ? t.Fg : t.Dim; base.OnRenderItemText(e); }
        protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e) { e.ArrowColor = t.Fg; base.OnRenderArrow(e); }
        protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e)
        {
            var r = e.ImageRectangle; var g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var b = new SolidBrush(Color.FromArgb(70, t.Accent))) g.FillRectangle(b, r);
            using (var p = new Pen(t.Accent)) g.DrawRectangle(p, r.X, r.Y, r.Width - 1, r.Height - 1);
            using (var p = new Pen(t.Fg, 1.8f))
                g.DrawLines(p, new[] { new Point(r.X + r.Width / 4, r.Y + r.Height / 2), new Point(r.X + r.Width * 2 / 5, r.Y + r.Height * 2 / 3), new Point(r.X + r.Width * 3 / 4, r.Y + r.Height / 3) });
        }
        protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e) { if (!(e.ToolStrip is ToolStripDropDown)) return; base.OnRenderToolStripBorder(e); }
    }

    class Settings
    {
        Dictionary<string, string> d = new Dictionary<string, string>(); string file;
        public Settings()
        {
            string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "DSKJsonEditor");
            file = Path.Combine(dir, "settings.ini");
            try { foreach (var l in File.ReadAllLines(file, Encoding.UTF8)) { int k = l.IndexOf('='); if (k > 0) d[l.Substring(0, k)] = l.Substring(k + 1); } } catch { }
        }
        public string Get(string k, string def) { string v; return d.TryGetValue(k, out v) ? v : def; }
        public int Int(string k, int def) { int v; return int.TryParse(Get(k, ""), out v) ? v : def; }
        public bool Bool(string k, bool def) { string v = Get(k, ""); return v == "" ? def : v == "1"; }
        public void Set(string k, string v) { d[k] = v; }
        public void Set(string k, bool v) { d[k] = v ? "1" : "0"; }
        public void Set(string k, int v) { d[k] = v.ToString(); }
        public void Save()
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(file)); var sb = new StringBuilder();
                foreach (var kv in d) sb.AppendLine(kv.Key + "=" + kv.Value.Replace("\r", "").Replace("\n", ""));
                File.WriteAllText(file, sb.ToString(), Encoding.UTF8);
            }
            catch { }
        }
    }
}
