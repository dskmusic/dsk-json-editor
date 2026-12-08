using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.IO.Pipes;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

namespace DskJson
{
    static class Program
    {
        [STAThread]
        static void Main(string[] args)
        {
            bool first;
            var mtx = new Mutex(true, "DSKJsonEditor_Single", out first);
            if (!first)
            {
                try
                {
                    using (var c = new NamedPipeClientStream(".", "DSKJsonEditorPipe", PipeDirection.Out))
                    {
                        c.Connect(1500);
                        using (var w = new StreamWriter(c, new UTF8Encoding(false)))
                            foreach (var a in args) { try { w.WriteLine(Path.GetFullPath(a)); } catch { } }
                    }
                    return;
                }
                catch { }
            }
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm(args));
            GC.KeepAlive(mtx);
        }
    }

    class MainForm : Form
    {
        const string WebUrl = "https://www.dskmusic.com/dsk_dev_redirect.php";   // <- web de DSK
        const string Ver = "1.0";
        const string Filter = "JSON y similares|*.json;*.jsonc;*.geojson;*.json5;*.webmanifest;*.har;*.jsonl|Todos los archivos|*.*";

        Settings cfg = new Settings(); Th th = Th.Light; float sc = 1f; int busy = 0, untitled = 0;
        List<Doc> docs = new List<Doc>(); int cur = -1;
        MenuStrip menu; ToolStrip tools; StatusStrip status; TabBar tabs; SplitContainer split; Panel host, edPanel, findBar, treeTop;
        Gutter gut; TreeView tree; TextBox treeSearch, findBox, replBox; CheckBox cCase, cRegex; Label findInfo; FlowLayoutPanel findFlow;
        ToolStripStatusLabel sMsg, sPath, sPos, sSize, sEnc, sEol;
        System.Windows.Forms.Timer tParse = new System.Windows.Forms.Timer(), tHl = new System.Windows.Forms.Timer(), tCaret = new System.Windows.Forms.Timer();
        ContextMenuStrip ctx, tabCtx, treeCtx; int tabCtxIdx;
        ToolStripMenuItem miWrap, miLines, miTree, miTop, miCompact, miI2, miI4, miIT, miThL, miThD, miThS, miRecent;
        string fontName; float fontSize; int indent; bool compact;
        static readonly Color[] MarkCols = { Color.FromArgb(214, 180, 20), Color.FromArgb(70, 165, 90), Color.FromArgb(205, 80, 80), Color.FromArgb(70, 130, 215), Color.FromArgb(155, 100, 205), Color.FromArgb(225, 130, 40) };
        static readonly string[] MarkNames = { "Amarillo", "Verde", "Rojo", "Azul", "Violeta", "Naranja" };
        List<string> startFiles; int uiSize; bool icons; string iconFont;
        Dictionary<string, Image> icache = new Dictionary<string, Image>();
        Dictionary<Tuple<object, int>, string> orig = new Dictionary<Tuple<object, int>, string>();
        string Or(object o, string cur, int slot) { var k = Tuple.Create(o, slot); string v; if (!orig.TryGetValue(k, out v)) { orig[k] = cur; v = cur; } return v; }
        string Or(ToolStripItem i, string cur) { return Or((object)i, cur, 0); }

        static string KeyStr(Keys k)
        {
            string s = ""; if ((k & Keys.Control) != 0) s += "Ctrl+"; if ((k & Keys.Shift) != 0) s += L.En ? "Shift+" : "Mayús+"; if ((k & Keys.Alt) != 0) s += "Alt+";
            Keys b = k & Keys.KeyCode; string n = b.ToString();
            if (b == Keys.Oemplus) n = "+"; else if (b == Keys.OemMinus) n = "-"; else if (b == Keys.Oemcomma) n = ","; else if (b == Keys.Up) n = "↑"; else if (b == Keys.Down) n = "↓";
            else if (n.Length == 2 && n[0] == 'D' && char.IsDigit(n[1])) n = n.Substring(1);
            return s + n;
        }

        void LangItems(ToolStripItemCollection c)
        {
            foreach (ToolStripItem i in c)
            {
                if (i is ToolStripSeparator) continue;
                if (!(i is ToolStripStatusLabel)) i.Text = L.T(Or(i, i.Text));
                string tip = Or((object)i, i.ToolTipText, 1); if (!string.IsNullOrEmpty(tip)) i.ToolTipText = L.T(tip);
                var m = i as ToolStripMenuItem;
                if (m != null)
                {
                    if (m.ShortcutKeys != Keys.None) m.ShortcutKeyDisplayString = KeyStr(m.ShortcutKeys);
                    else if (!string.IsNullOrEmpty(Or((object)m, m.ShortcutKeyDisplayString, 2))) m.ShortcutKeyDisplayString = L.T(Or((object)m, m.ShortcutKeyDisplayString, 2));
                    LangItems(m.DropDownItems);
                }
            }
        }

        void ApplyLang()
        {
            foreach (var s in new ToolStrip[] { menu, tools, status, ctx, tabCtx, treeCtx }) LangItems(s.Items);
            foreach (Control c in findFlow.Controls) if ((c is Label && c != findInfo) || c is Button) c.Text = L.T(Or((object)c, c.Text, 0));
            findInfo.Text = ""; CountMatches(); UpdateTitle(); tabs.Invalidate();
            if (cur >= 0) { RebuildTree(); UpdateStatus(); }
        }

        int U(int v) { return (int)(v * sc * uiSize / 9f); }
        static readonly Dictionary<string, string> IconMap = new Dictionary<string, string> {
            {"Nuevo","E7C3"},{"Abrir…","E838"},{"Abrir","E838"},{"Archivos recientes","E81C"},{"Guardar","E74E"},{"Guardar como…","E792"},{"Guardar todo","E78C"},
            {"Recargar desde disco","E72C"},{"Cerrar pestaña","E711"},{"Abrir carpeta contenedora","E8B7"},{"Copiar ruta del archivo","E8C8"},
            {"Asociar .json con esta aplicación…","E71B"},{"Quitar asociación y menú contextual","E74D"},{"Salir","E7E8"},
            {"Marcar selección / línea","E790"},{"Marcar","E790"},{"Deshacer","E7A7"},{"Rehacer","E7A6"},{"Cortar","E8C6"},{"Copiar","E8C8"},{"Pegar (texto)","E77F"},{"Pegar","E77F"},
            {"Seleccionar todo","E8B3"},{"Buscar…","E721"},{"Buscar","E721"},{"Reemplazar…","E70F"},{"Buscar siguiente","E72A"},{"Buscar anterior","E72B"},{"Ir a la línea…","E76C"},
            {"Duplicar línea","E8C8"},{"Eliminar línea","E74D"},{"Mover línea arriba","E70E"},{"Mover línea abajo","E70D"},{"Quitar marca de la selección","E894"},{"Quitar marca","E894"},{"Quitar todas las marcas","E74D"},
            {"Formatear (embellecer)","E8E4"},{"Formatear","E8E4"},{"Minificar","E8E2"},{"Ordenar claves A→Z y formatear","E8CB"},{"Ordenar claves","E8CB"},{"Quitar comentarios y comas finales","E90F"},
            {"Tema","E706"},{"Claro/Oscuro","E706"},{"Acercar","E8A3"},{"Alejar","E71F"},{"Tamaño original","E73F"},{"Fuente…","E8D2"},
            {"Expandir todo el árbol","E8FD"},{"Contraer todo el árbol","E70E"},{"Siguiente pestaña","E76C"},{"Pestaña anterior","E76B"},{"Árbol","E8FD"},{"Ajuste","E8EE"},
            {"Validar","E73E"},{"Estadísticas del documento…","E9D9"},{"Escapar selección → cadena JSON","E943"},{"Desescapar selección","E943"},{"Selección → Base64","E943"},
            {"Base64 → texto","E943"},{"Selección → URL-encode / decode","E943"},{"Copiar JSON minificado","E8C8"},{"Copiar ruta JSON del cursor","E8C8"},{"Ajustes…","E713"},{"Ajustes","E713"},
            {"Atajos de teclado","E765"},{"Manual de uso","E897"},{"Sitio web de DSK","E774"},{"Acerca de…","E946"},{"Acerca de","E946"},
            {"Cerrar","E711"},{"Cerrar otras","E711"},{"Cerrar todas","E711"},{"Copiar ruta","E8C8"},{"Abrir carpeta","E8B7"},{"Copiar ruta JSON","E8C8"},
            {"Copiar clave","E8C8"},{"Copiar valor","E8C8"},{"Copiar valor formateado","E8C8"},{"Ir al editor","E76C"},{"Expandir este nodo","E70D"},{"Contraer este nodo","E70E"}};

        Doc Cur { get { return cur >= 0 ? docs[cur] : null; } }
        int S(int v) { return (int)(v * sc); }

        public MainForm(string[] args)
        {
            using (var g = Graphics.FromHwnd(IntPtr.Zero)) sc = g.DpiX / 96f;
            Text = "DSK JSON Editor"; Font = new Font("Segoe UI", 9f); AllowDrop = true; KeyPreview = true;
            try { using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("app.ico")) Icon = new Icon(s, SystemInformation.SmallIconSize); } catch { }
            string pref = FontFamily.Families.Any(f => f.Name == "Cascadia Mono") ? "Cascadia Mono" : "Consolas";
            fontName = cfg.Get("font", pref); fontSize = Math.Max(6, Math.Min(48, cfg.Int("fsize", 11)));
            L.Init(cfg.Int("lang", 0)); indent = cfg.Int("indent", 2); compact = cfg.Bool("compact", false);
            uiSize = Math.Max(8, Math.Min(18, cfg.Int("uisize", 9))); icons = cfg.Bool("icons", true);
            iconFont = FontFamily.Families.Any(f => f.Name == "Segoe Fluent Icons") ? "Segoe Fluent Icons" : "Segoe MDL2 Assets";
            int tm = cfg.Int("theme", 2); th = (tm == 1 || (tm == 2 && SysDark())) ? Th.DarkT : Th.Light;
            startFiles = args.Where(a => File.Exists(a)).ToList();
            BuildUI();
            Size = new Size(S(1150), S(740)); StartPosition = FormStartPosition.CenterScreen;
            int x = cfg.Int("x", int.MinValue), y = cfg.Int("y", int.MinValue), w = cfg.Int("w", 0), h = cfg.Int("h", 0);
            if (w > 200 && h > 200 && Screen.AllScreens.Any(sr => sr.WorkingArea.IntersectsWith(new Rectangle(x, y, w, h))))
            { StartPosition = FormStartPosition.Manual; Bounds = new Rectangle(x, y, w, h); }
            if (cfg.Bool("max", false)) WindowState = FormWindowState.Maximized;
            DragEnter += FileDragEnter; DragDrop += FileDrop;
            tParse.Interval = 350; tParse.Tick += delegate { tParse.Stop(); Reparse(Cur); };
            tHl.Interval = 120; tHl.Tick += delegate { tHl.Stop(); Highlight(Cur); };
            tCaret.Interval = 120; tCaret.Tick += delegate { tCaret.Stop(); UpdateCaret(); };
        }

        static bool SysDark()
        {
            try { return (int)Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "AppsUseLightTheme", 1) == 0; } catch { return false; }
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            ApplyLang();
            ApplyUi();
            ApplyTheme();
            foreach (var f in startFiles) OpenFile(f);
            if (docs.Count == 0) NewDoc();
            StartServer();
        }

        // ---------- UI ----------
        ToolStripMenuItem M(string text, Keys k, EventHandler h)
        {
            var it = new ToolStripMenuItem(text); if (k != Keys.None) it.ShortcutKeys = k; if (h != null) it.Click += h; return it;
        }
        ToolStripMenuItem M(string text, string disp, EventHandler h) { var it = new ToolStripMenuItem(text); it.ShortcutKeyDisplayString = disp; if (h != null) it.Click += h; return it; }
        ToolStripSeparator Sep() { return new ToolStripSeparator(); }
        const Keys C = Keys.Control, Sh = Keys.Shift, A = Keys.Alt;

        void BuildUI()
        {
            menu = new MenuStrip(); tools = new ToolStrip(); status = new StatusStrip(); tabs = new TabBar();
            split = new SplitContainer(); host = new Panel(); edPanel = new Panel(); gut = new Gutter();
            tree = new TreeView(); treeSearch = new TextBox(); treeTop = new Panel(); findBar = new Panel();
            SuspendLayout();

            // Archivo
            var fArch = new ToolStripMenuItem("&Archivo");
            miRecent = new ToolStripMenuItem("Archivos &recientes");
            fArch.DropDownItems.AddRange(new ToolStripItem[] {
                M("&Nuevo", C | Keys.N, delegate { NewDoc(); }), M("&Abrir…", C | Keys.O, delegate { OpenDialog(); }), miRecent, Sep(),
                M("&Guardar", C | Keys.S, delegate { Save(Cur, false); }), M("Guardar &como…", C | Sh | Keys.S, delegate { Save(Cur, true); }),
                M("Guardar &todo", C | A | Keys.S, delegate { foreach (var d in docs.ToList()) if (d.Dirty) Save(d, false); }),
                M("&Recargar desde disco", C | Keys.R, delegate { Reload(); }), Sep(),
                M("Cerrar pestaña", C | Keys.W, delegate { CloseDoc(cur); }),
                M("Abrir carpeta contenedora", (string)null, delegate { if (Cur != null && Cur.Fp != null) Process.Start("explorer.exe", "/select,\"" + Cur.Fp + "\""); }),
                M("Copiar ruta del archivo", (string)null, delegate { if (Cur != null && Cur.Fp != null) Clipboard.SetText(Cur.Fp); }), Sep(),
                M("Asociar .json con esta aplicación…", (string)null, delegate { Associate(true); }),
                M("Quitar asociación y menú contextual", (string)null, delegate { Associate(false); }), Sep(),
                M("Salir", "Alt+F4", delegate { Close(); }) });
            fArch.DropDownOpening += delegate { FillRecent(); };

            // Editar
            var fEd = new ToolStripMenuItem("&Edición");
            var mMark = new ToolStripMenuItem("&Marcar selección / línea");
            for (int i = 0; i < MarkCols.Length; i++)
            {
                int k = i; var it = new ToolStripMenuItem(MarkNames[i]); it.Click += delegate { Mark(MarkCols[k]); };
                it.Image = Swatch(MarkCols[i]); it.Tag = "keep"; mMark.DropDownItems.Add(it);
            }
            mMark.DropDownItems.Add(Sep());
            mMark.DropDownItems.Add(M("Quitar marca de la selección", (string)null, delegate { Mark(null); }));
            mMark.DropDownItems.Add(M("Quitar todas las marcas", (string)null, delegate { ClearMarks(); }));
            fEd.DropDownItems.AddRange(new ToolStripItem[] {
                M("&Deshacer", "Ctrl+Z", delegate { if (Cur != null) Cur.Ed.Undo(); }), M("&Rehacer", "Ctrl+Y", delegate { if (Cur != null) Cur.Ed.Redo(); }), Sep(),
                M("Cor&tar", "Ctrl+X", delegate { if (Cur != null) Cur.Ed.Cut(); }), M("&Copiar", "Ctrl+C", delegate { if (Cur != null) Cur.Ed.Copy(); }),
                M("&Pegar (texto)", "Ctrl+V", delegate { if (Cur != null) Cur.Ed.Paste(); }), M("Seleccionar &todo", "Ctrl+A", delegate { if (Cur != null) Cur.Ed.SelectAll(); }), Sep(),
                M("&Buscar…", C | Keys.F, delegate { ShowFind(); }), M("Reem&plazar…", C | Keys.H, delegate { ShowFind(); if (replBox != null) replBox.Focus(); }),
                M("Buscar siguiente", Keys.F3, delegate { FindNext(true); }), M("Buscar anterior", Sh | Keys.F3, delegate { FindNext(false); }),
                M("Ir a la &línea…", C | Keys.G, delegate { GotoLine(); }), Sep(),
                M("Duplicar línea", C | Keys.D, delegate { LineOp(0); }), M("Eliminar línea", C | Sh | Keys.K, delegate { LineOp(1); }),
                M("Mover línea arriba", A | Keys.Up, delegate { LineOp(2); }), M("Mover línea abajo", A | Keys.Down, delegate { LineOp(3); }), Sep(), mMark });

            // Formato
            miI2 = M("2 espacios", Keys.None, delegate { SetIndent(2); }); miI4 = M("4 espacios", Keys.None, delegate { SetIndent(4); }); miIT = M("Tabulación", Keys.None, delegate { SetIndent(0); });
            miCompact = M("Arrays simples en una línea", Keys.None, delegate { compact = !compact; cfg.Set("compact", compact); miCompact.Checked = compact; });
            miCompact.Checked = compact;
            var mInd = new ToolStripMenuItem("Sangría"); mInd.DropDownItems.AddRange(new ToolStripItem[] { miI2, miI4, miIT });
            var fFmt = new ToolStripMenuItem("For&mato");
            fFmt.DropDownItems.AddRange(new ToolStripItem[] {
                M("&Formatear (embellecer)", C | Sh | Keys.F, delegate { DoFormat(false, false); }), M("&Minificar", C | Sh | Keys.M, delegate { DoFormat(true, false); }),
                M("&Ordenar claves A→Z y formatear", C | Sh | Keys.O, delegate { DoFormat(false, true); }), Sep(), mInd, miCompact, Sep(),
                M("Quitar comentarios y comas finales", (string)null, delegate { Repair(); }) });
            SetIndent(indent);

            // Ver
            miThL = M("Claro", Keys.None, delegate { SetTheme(0); }); miThD = M("Oscuro", Keys.None, delegate { SetTheme(1); }); miThS = M("Igual que Windows", Keys.None, delegate { SetTheme(2); });
            var mTh = new ToolStripMenuItem("&Tema"); mTh.DropDownItems.AddRange(new ToolStripItem[] { miThL, miThD, miThS });
            miWrap = M("Ajuste de línea", Keys.None, delegate { SetWrap(!miWrap.Checked); });
            miLines = M("Números de línea", Keys.None, delegate { miLines.Checked = !miLines.Checked; gut.Visible = miLines.Checked; cfg.Set("lines", miLines.Checked); });
            miTree = M("Panel de árbol", Keys.F4, delegate { SetTree(!miTree.Checked); });
            miTop = M("Siempre visible", Keys.None, delegate { TopMost = miTop.Checked = !miTop.Checked; });
            miLines.Checked = cfg.Bool("lines", true); gut.Visible = miLines.Checked; miTree.Checked = cfg.Bool("tree", true);
            var fView = new ToolStripMenuItem("&Ver");
            fView.DropDownItems.AddRange(new ToolStripItem[] { mTh, Sep(), miWrap, miLines, miTree, miTop, Sep(),
                M("Acercar", C | Keys.Oemplus, delegate { ZoomBy(1); }), M("Alejar", C | Keys.OemMinus, delegate { ZoomBy(-1); }), M("Tamaño original", C | Keys.D0, delegate { fontSize = 11; ApplyFont(); }),
                M("Fuente…", (string)null, delegate { PickFont(); }), Sep(),
                M("Expandir todo el árbol", C | Sh | Keys.E, delegate { ExpandTree(true); }), M("Contraer todo el árbol", C | Sh | Keys.W, delegate { ExpandTree(false); }),
                M("Siguiente pestaña", "Ctrl+Tab", delegate { Cycle(1); }), M("Pestaña anterior", "Ctrl+Mayús+Tab", delegate { Cycle(-1); }) });

            // Herramientas
            var fTools = new ToolStripMenuItem("&Herramientas");
            fTools.DropDownItems.AddRange(new ToolStripItem[] {
                M("&Validar", Keys.F5, delegate { ValidateDoc(); }), M("&Estadísticas del documento…", (string)null, delegate { Stats(); }), Sep(),
                M("&Ajustes…", C | Keys.Oemcomma, delegate { ShowSettings(); }), Sep(),
                M("Escapar selección → cadena JSON", (string)null, delegate { SelOp(0); }), M("Desescapar selección", (string)null, delegate { SelOp(1); }),
                M("Selección → Base64", (string)null, delegate { SelOp(2); }), M("Base64 → texto", (string)null, delegate { SelOp(3); }),
                M("Selección → URL-encode / decode", (string)null, delegate { SelOp(4); }), Sep(),
                M("Copiar JSON minificado", (string)null, delegate { CopyMin(); }), M("Copiar ruta JSON del cursor", (string)null, delegate { if (sPath.Text.Length > 0) Clipboard.SetText(sPath.Text); }) });

            // Ayuda
            var fHelp = new ToolStripMenuItem("A&yuda");
            fHelp.DropDownItems.AddRange(new ToolStripItem[] { M("Atajos de teclado", Keys.F1, delegate { Shortcuts(); }), M("Manual de uso", Sh | Keys.F1, delegate { ShowManual(); }), M("Sitio web de DSK", (string)null, delegate { OpenWeb(); }), Sep(), M("&Acerca de…", (string)null, delegate { About(); }) });
            menu.Items.AddRange(new ToolStripItem[] { fArch, fEd, fFmt, fView, fTools, fHelp });
            menu.Dock = DockStyle.Top; MainMenuStrip = menu;

            // Toolbar
            tools.GripStyle = ToolStripGripStyle.Hidden; tools.Padding = new Padding(4, 2, 4, 2);
            Action<string, string, EventHandler> tb = delegate (string t, string tip, EventHandler h) { var b = new ToolStripButton(t); b.ToolTipText = tip; b.DisplayStyle = ToolStripItemDisplayStyle.Text; b.Click += h; tools.Items.Add(b); };
            tb("Nuevo", "Nuevo (Ctrl+N)", delegate { NewDoc(); }); tb("Abrir", "Abrir (Ctrl+O)", delegate { OpenDialog(); }); tb("Guardar", "Guardar (Ctrl+S)", delegate { Save(Cur, false); });
            tools.Items.Add(new ToolStripSeparator());
            tb("Formatear", "Formatear (Ctrl+Mayús+F)", delegate { DoFormat(false, false); }); tb("Minificar", "Minificar (Ctrl+Mayús+M)", delegate { DoFormat(true, false); });
            tb("Ordenar claves", "Ordenar claves A→Z", delegate { DoFormat(false, true); }); tb("Validar", "Validar (F5)", delegate { ValidateDoc(); });
            tools.Items.Add(new ToolStripSeparator());
            tb("Buscar", "Buscar y reemplazar (Ctrl+F)", delegate { ShowFind(); }); tb("Árbol", "Mostrar/ocultar árbol (F4)", delegate { SetTree(!miTree.Checked); });
            tb("Ajuste", "Ajuste de línea", delegate { SetWrap(!miWrap.Checked); }); tb("Claro/Oscuro", "Alternar tema claro/oscuro", delegate { SetTheme(th.Dark ? 0 : 1); });
            tools.Items.Add(new ToolStripSeparator()); tb("Ajustes", "Ajustes (Ctrl+,)", delegate { ShowSettings(); }); tb("Acerca de", "Acerca de", delegate { About(); });

            // Estado
            status.SizingGrip = true;
            sMsg = new ToolStripStatusLabel(); sMsg.Spring = true; sMsg.TextAlign = ContentAlignment.MiddleLeft; sMsg.IsLink = false;
            sMsg.Click += delegate { var d = Cur; if (d != null && d.Err != null) GotoPos(d.Err.Pos); };
            sPath = new ToolStripStatusLabel(); sPath.ToolTipText = "Ruta JSON del cursor (clic para copiar)"; sPath.Click += delegate { if (sPath.Text.Length > 0) Clipboard.SetText(sPath.Text); };
            sPos = new ToolStripStatusLabel(); sSize = new ToolStripStatusLabel(); sEnc = new ToolStripStatusLabel();
            sEol = new ToolStripStatusLabel(); sEol.ToolTipText = "Clic para alternar CRLF / LF";
            sEol.Click += delegate { var d = Cur; if (d == null) return; d.Eol = d.Eol == "\r\n" ? "\n" : "\r\n"; d.Dirty = true; tabs.Invalidate(); UpdateStatus(); };
            foreach (var l in new[] { sPath, sPos, sSize, sEnc, sEol }) { l.BorderSides = ToolStripStatusLabelBorderSides.Left; l.Padding = new Padding(6, 0, 6, 0); }
            status.Items.AddRange(new ToolStripItem[] { sMsg, sPath, sPos, sSize, sEnc, sEol });

            // Pestañas
            tabs.Docs = docs; tabs.Sc = sc; tabs.Height = S(32); tabs.Dock = DockStyle.Top;
            tabs.Pick += delegate (int i) { Activate(i); }; tabs.Close += delegate (int i) { CloseDoc(i); }; tabs.NewTab += delegate { NewDoc(); };
            tabs.Menu += delegate (int i, Point p) { tabCtxIdx = i; tabCtx.Show(tabs, p); };
            tabs.AllowDrop = true; tabs.DragEnter += FileDragEnter; tabs.DragDrop += FileDrop;

            // Editor
            edPanel.Dock = DockStyle.Fill; gut.Dock = DockStyle.Left; gut.Width = S(46);
            BuildFindBar();
            host.Dock = DockStyle.Fill; host.Controls.Add(edPanel); host.Controls.Add(gut); host.Controls.Add(findBar);

            // Árbol
            tree.Dock = DockStyle.Fill; tree.BorderStyle = BorderStyle.None; tree.HideSelection = false; tree.ShowLines = false; tree.FullRowSelect = true;
            tree.ItemHeight = S(22); tree.Indent = S(16); tree.ShowNodeToolTips = true;
            tree.BeforeExpand += delegate (object s, TreeViewCancelEventArgs e) { if (e.Node.Nodes.Count == 1 && e.Node.Nodes[0].Name == "ph") Populate(e.Node); };
            tree.AfterExpand += delegate (object s, TreeViewEventArgs e) { var j = e.Node.Tag as JN; if (j != null && Cur != null) Cur.Exp.Add(JP.PathOf(j)); };
            tree.AfterCollapse += delegate (object s, TreeViewEventArgs e) { var j = e.Node.Tag as JN; if (j != null && Cur != null) Cur.Exp.Remove(JP.PathOf(j)); };
            tree.AfterSelect += delegate (object s, TreeViewEventArgs e) { TreeJump(e.Node); };
            tree.NodeMouseDoubleClick += delegate { if (Cur != null) Cur.Ed.Focus(); };
            tree.KeyDown += delegate (object s, KeyEventArgs e) { if (e.KeyCode == Keys.Enter && Cur != null) { Cur.Ed.Focus(); e.SuppressKeyPress = true; } };
            treeSearch.Dock = DockStyle.Fill; treeSearch.BorderStyle = BorderStyle.FixedSingle;
            treeSearch.KeyDown += delegate (object s, KeyEventArgs e) { if (e.KeyCode == Keys.Enter) { TreeFind(!e.Shift); e.SuppressKeyPress = true; } };
            var bPlus = new Button(); bPlus.Text = "+"; bPlus.Dock = DockStyle.Right; bPlus.Width = S(26); bPlus.Click += delegate { ExpandTree(true); };
            var bMinus = new Button(); bMinus.Text = "–"; bMinus.Dock = DockStyle.Right; bMinus.Width = S(26); bMinus.Click += delegate { ExpandTree(false); };
            var bNext = new Button(); bNext.Text = "▼"; bNext.Dock = DockStyle.Right; bNext.Width = S(26); bNext.Click += delegate { TreeFind(true); };
            treeTop.Height = S(30); treeTop.Dock = DockStyle.Top; treeTop.Padding = new Padding(4, 3, 4, 3);
            treeTop.Controls.Add(treeSearch); treeTop.Controls.Add(bNext); treeTop.Controls.Add(bMinus); treeTop.Controls.Add(bPlus);
            tree.ContextMenuStrip = treeCtx = BuildTreeMenu();
            var tPanel = new Panel(); tPanel.Dock = DockStyle.Fill; tPanel.Controls.Add(tree); tPanel.Controls.Add(treeTop);

            split.Dock = DockStyle.Fill; split.FixedPanel = FixedPanel.Panel2; split.SplitterWidth = S(4);
            split.Panel1.Controls.Add(host); split.Panel2.Controls.Add(tPanel);
            split.Panel2Collapsed = !miTree.Checked;
            Controls.Add(split); Controls.Add(tabs); Controls.Add(tools); Controls.Add(menu); Controls.Add(status);

            ctx = BuildEditMenu(); tabCtx = BuildTabMenu();
            ResumeLayout();
            split.SplitterDistance = Math.Max(S(200), split.Width - S(340));
            FormClosing += OnClosing;
            Load += delegate { split.SplitterDistance = Math.Max(S(200), split.ClientSize.Width - S(340)); };
        }

        Bitmap Swatch(Color c) { var b = new Bitmap(14, 14); using (var g = Graphics.FromImage(b)) g.Clear(c); return b; }

        ContextMenuStrip BuildEditMenu()
        {
            var m = new ContextMenuStrip();
            var mk = new ToolStripMenuItem("Marcar");
            for (int i = 0; i < MarkCols.Length; i++) { int k = i; var it = new ToolStripMenuItem(MarkNames[i]); it.Image = Swatch(MarkCols[i]); it.Tag = "keep"; it.Click += delegate { Mark(MarkCols[k]); }; mk.DropDownItems.Add(it); }
            mk.DropDownItems.Add(new ToolStripSeparator());
            mk.DropDownItems.Add(M("Quitar marca", (string)null, delegate { Mark(null); }));
            m.Items.AddRange(new ToolStripItem[] {
                M("Deshacer", (string)null, delegate { Cur.Ed.Undo(); }), M("Rehacer", (string)null, delegate { Cur.Ed.Redo(); }), Sep(),
                M("Cortar", (string)null, delegate { Cur.Ed.Cut(); }), M("Copiar", (string)null, delegate { Cur.Ed.Copy(); }), M("Pegar", (string)null, delegate { Cur.Ed.Paste(); }),
                M("Seleccionar todo", (string)null, delegate { Cur.Ed.SelectAll(); }), Sep(), mk, Sep(),
                M("Formatear", (string)null, delegate { DoFormat(false, false); }), M("Minificar", (string)null, delegate { DoFormat(true, false); }),
                M("Copiar ruta JSON", (string)null, delegate { if (sPath.Text.Length > 0) Clipboard.SetText(sPath.Text); }) });
            return m;
        }

        ContextMenuStrip BuildTabMenu()
        {
            var m = new ContextMenuStrip();
            m.Items.AddRange(new ToolStripItem[] {
                M("Cerrar", (string)null, delegate { CloseDoc(tabCtxIdx); }),
                M("Cerrar otras", (string)null, delegate { var keep = docs[tabCtxIdx]; foreach (var d in docs.ToList()) if (d != keep) { int i = docs.IndexOf(d); if (!CloseDoc(i)) break; } }),
                M("Cerrar todas", (string)null, delegate { while (docs.Count > 0 && !(docs.Count == 1 && docs[0].Fp == null && !docs[0].Dirty)) if (!CloseDoc(0)) break; }), Sep(),
                M("Copiar ruta", (string)null, delegate { var d = docs[tabCtxIdx]; if (d.Fp != null) Clipboard.SetText(d.Fp); }),
                M("Abrir carpeta", (string)null, delegate { var d = docs[tabCtxIdx]; if (d.Fp != null) Process.Start("explorer.exe", "/select,\"" + d.Fp + "\""); }) });
            return m;
        }

        ContextMenuStrip BuildTreeMenu()
        {
            var m = new ContextMenuStrip();
            m.Items.AddRange(new ToolStripItem[] {
                M("Copiar ruta JSON", (string)null, delegate { var j = TreeJN(); if (j != null) Clipboard.SetText(JP.PathOf(j)); }),
                M("Copiar clave", (string)null, delegate { var j = TreeJN(); if (j != null && j.Key != null) Clipboard.SetText(j.Key); }),
                M("Copiar valor", (string)null, delegate { var j = TreeJN(); if (j != null) Clipboard.SetText(Cur.Src.Substring(j.S, j.E - j.S)); }),
                M("Copiar valor formateado", (string)null, delegate { var j = TreeJN(); if (j != null) Clipboard.SetText(JP.Emit(j, Cur.Src, IndentStr(), compact, false, false)); }), Sep(),
                M("Ir al editor", (string)null, delegate { if (Cur != null) Cur.Ed.Focus(); }),
                M("Expandir este nodo", (string)null, delegate { if (tree.SelectedNode != null) ExpandLevels(tree.SelectedNode, 4); }),
                M("Contraer este nodo", (string)null, delegate { if (tree.SelectedNode != null) tree.SelectedNode.Collapse(); }) });
            tree.NodeMouseClick += delegate (object s, TreeNodeMouseClickEventArgs e) { if (e.Button == MouseButtons.Right) tree.SelectedNode = e.Node; };
            return m;
        }

        JN TreeJN() { return tree.SelectedNode == null || Cur == null ? null : tree.SelectedNode.Tag as JN; }

        void BuildFindBar()
        {
            findBar.Dock = DockStyle.Bottom; findBar.Height = S(36); findBar.Visible = false;
            findFlow = new FlowLayoutPanel(); findFlow.Dock = DockStyle.Fill; findFlow.WrapContents = false; findFlow.Padding = new Padding(4, 4, 0, 0);
            findBox = new TextBox(); findBox.Width = S(200); replBox = new TextBox(); replBox.Width = S(160);
            cCase = new CheckBox(); cCase.Text = "Aa"; cCase.Appearance = Appearance.Button; cCase.TextAlign = ContentAlignment.MiddleCenter; cCase.Size = new Size(S(30), S(24));
            cRegex = new CheckBox(); cRegex.Text = ".*"; cRegex.Appearance = Appearance.Button; cRegex.TextAlign = ContentAlignment.MiddleCenter; cRegex.Size = new Size(S(30), S(24));
            findInfo = new Label(); findInfo.Width = S(110); findInfo.Height = S(24); findInfo.TextAlign = ContentAlignment.MiddleLeft;
            Func<string, Label> lb = delegate (string t) { var l = new Label(); l.Text = t; l.AutoSize = false; l.Width = TextRenderer.MeasureText(t, Font).Width + S(6); l.Height = S(24); l.TextAlign = ContentAlignment.MiddleLeft; return l; };
            Func<string, int, EventHandler, Button> bt = delegate (string t, int w, EventHandler h) { var b = new Button(); b.Text = t; b.Size = new Size(S(w), S(24)); b.Click += h; return b; };
            findBox.KeyDown += delegate (object s, KeyEventArgs e) { if (e.KeyCode == Keys.Enter) { FindNext(!e.Shift); e.SuppressKeyPress = true; } else if (e.KeyCode == Keys.Escape) HideFind(); };
            replBox.KeyDown += delegate (object s, KeyEventArgs e) { if (e.KeyCode == Keys.Enter) { Replace(false); e.SuppressKeyPress = true; } else if (e.KeyCode == Keys.Escape) HideFind(); };
            findBox.TextChanged += delegate { CountMatches(); };
            cCase.CheckedChanged += delegate { CountMatches(); }; cRegex.CheckedChanged += delegate { CountMatches(); };
            foreach (var c in new Control[] { lb("Buscar:"), findBox, bt("▲", 28, delegate { FindNext(false); }), bt("▼", 28, delegate { FindNext(true); }), cCase, cRegex, findInfo,
                lb("Reemplazar:"), replBox, bt("Reemplazar", 80, delegate { Replace(false); }), bt("Todos", 54, delegate { Replace(true); }), bt("✕", 28, delegate { HideFind(); }) })
                { c.Tag = c.Width; findFlow.Controls.Add(c); }
            findBar.Controls.Add(findFlow);
        }

        // ---------- Tema ----------
        void ThemeRec(Control c)
        {
            if (c is ComboBox || c is NumericUpDown) { c.BackColor = th.Bg; c.ForeColor = th.Fg; var cb = c as ComboBox; if (cb != null) cb.FlatStyle = FlatStyle.Flat; }
            else if (c is TextBox) { c.BackColor = th.Bg; c.ForeColor = th.Fg; ((TextBox)c).BorderStyle = BorderStyle.FixedSingle; }
            else if (c is CheckBox)
            {
                var k = (CheckBox)c; k.FlatStyle = FlatStyle.Flat; k.FlatAppearance.BorderColor = th.Border; k.FlatAppearance.CheckedBackColor = th.Accent;
                k.FlatAppearance.MouseOverBackColor = th.Hover; k.BackColor = th.Panel; k.ForeColor = th.Fg;
            }
            else if (c is Button)
            {
                var b = (Button)c; b.FlatStyle = FlatStyle.Flat; b.FlatAppearance.BorderColor = th.Border; b.FlatAppearance.MouseOverBackColor = th.Hover;
                b.BackColor = th.Panel; b.ForeColor = th.Fg; b.UseVisualStyleBackColor = false;
            }
            else if (c is LinkLabel) { var l = (LinkLabel)c; l.LinkColor = th.Accent; l.ActiveLinkColor = th.Accent; l.VisitedLinkColor = th.Accent; l.BackColor = th.Panel; }
            else { c.BackColor = th.Panel; c.ForeColor = th.Fg; }
            foreach (Control k in c.Controls) ThemeRec(k);
        }

        void ApplyTheme()
        {
            BackColor = th.Panel; ForeColor = th.Fg;
            ToolStripManager.Renderer = new ThemeRenderer(th);
            menu.BackColor = tools.BackColor = status.BackColor = th.Panel;
            foreach (ToolStripItem i in status.Items) i.ForeColor = th.Fg;
            foreach (ToolStripItem i in menu.Items) i.ForeColor = th.Fg;
            foreach (ToolStripItem i in tools.Items) i.ForeColor = th.Fg;
            sPos.BorderStyle = Border3DStyle.Flat;
            tabs.T = th; tabs.Invalidate(); gut.T = th; gut.Font = new Font(fontName, fontSize); gut.Invalidate();
            ThemeRec(findBar); ThemeRec(treeTop); ThemeRec(split.Panel2); tree.BackColor = th.Bg; tree.ForeColor = th.Fg; tree.LineColor = th.Border;
            treeSearch.BackColor = th.Bg; treeSearch.ForeColor = th.Fg;
            split.BackColor = th.Border; split.Panel1.BackColor = th.Bg; edPanel.BackColor = th.Bg;
            miThL.Checked = cfg.Int("theme", 2) == 0; miThD.Checked = cfg.Int("theme", 2) == 1; miThS.Checked = cfg.Int("theme", 2) == 2;
            miWrap.Checked = cfg.Bool("wrap", false);
            Native.DarkTitle(this, th.Dark); Native.ThemeCtl(tree, th.Dark);
            foreach (var d in docs) ThemeEd(d);
            if (cur >= 0) { Highlight(Cur); RebuildTree(); UpdateStatus(); }
            gut.Dirty(); ApplyIcons();
        }

        void ThemeEd(Doc d)
        {
            var ed = d.Ed; busy++; ed.UndoSuspend(true);
            ed.BackColor = th.Bg; ed.ForeColor = th.Fg; Native.ThemeCtl(ed, th.Dark);
            ed.UndoSuspend(false); busy--; d.TokDirty = true;
        }

        void SetTheme(int m)
        {
            cfg.Set("theme", m); th = (m == 1 || (m == 2 && SysDark())) ? Th.DarkT : Th.Light; ApplyTheme();
        }

        // ---------- Documentos ----------
        Doc AddDoc()
        {
            var d = new Doc(); d.Num = ++untitled; var ed = new Ed(); d.Ed = ed;
            ed.Font = new Font(fontName, fontSize); ed.Dock = DockStyle.Fill; ed.WordWrap = cfg.Bool("wrap", false); ed.Visible = false;
            ed.ContextMenuStrip = ctx; ed.BackColor = th.Bg; ed.ForeColor = th.Fg;
            ed.TextChanged += delegate
            {
                if (d.Loading || busy > 0) return;
                d.Dirty = true; d.TokDirty = true; tabs.Invalidate(); gut.Dirty();
                tParse.Stop(); tParse.Start(); tHl.Interval = 120; tHl.Stop(); tHl.Start(); UpdateTitle();
            };
            ed.SelectionChanged += delegate { if (busy > 0) return; tCaret.Stop(); tCaret.Start(); };
            ed.Scrolled += delegate { gut.Invalidate(); tHl.Interval = 40; tHl.Stop(); tHl.Start(); };
            ed.ZoomReq += delegate (int dl) { ZoomBy(dl > 0 ? 1 : -1); };
            ed.KeyDown += EdKey; ed.DragEnter += FileDragEnter; ed.DragDrop += FileDrop;
            edPanel.Controls.Add(ed); docs.Add(d);
            return d;
        }

        void NewDoc() { var d = AddDoc(); Activate(docs.Count - 1); d.Dirty = false; ThemeEd(d); tabs.Invalidate(); }

        void Activate(int i)
        {
            if (i < 0 || i >= docs.Count) return;
            cur = i;
            for (int k = 0; k < docs.Count; k++) docs[k].Ed.Visible = k == i;
            var ed = Cur.Ed; gut.E = ed; gut.Font = ed.Font; gut.ErrPos = Cur.Err != null ? Cur.Err.Pos : -1; gut.Dirty();
            tabs.Sel = i; tabs.Invalidate();
            ed.Focus(); ThemeEd(Cur); RebuildTree(); UpdateStatus(); UpdateTitle(); tHl.Interval = 30; tHl.Stop(); tHl.Start();
            if (Cur.Root == null && Cur.Err == null) Reparse(Cur);
        }

        void Cycle(int dir) { if (docs.Count > 1) Activate((cur + dir + docs.Count) % docs.Count); }

        void UpdateTitle()
        {
            var d = Cur; Text = (d == null ? "" : (d.Dirty ? "● " : "") + d.Name + (d.Fp != null ? "  —  " + Path.GetDirectoryName(d.Fp) : "") + "  —  ") + "DSK JSON Editor";
        }

        static string ReadFile(string p, out Encoding enc, out string eol)
        {
            byte[] b = File.ReadAllBytes(p); string t;
            if (b.Length >= 3 && b[0] == 0xEF && b[1] == 0xBB && b[2] == 0xBF) { enc = new UTF8Encoding(true); t = enc.GetString(b, 3, b.Length - 3); }
            else if (b.Length >= 2 && b[0] == 0xFF && b[1] == 0xFE) { enc = new UnicodeEncoding(false, true); t = enc.GetString(b, 2, b.Length - 2); }
            else if (b.Length >= 2 && b[0] == 0xFE && b[1] == 0xFF) { enc = new UnicodeEncoding(true, true); t = enc.GetString(b, 2, b.Length - 2); }
            else
            {
                try { t = new UTF8Encoding(false, true).GetString(b); enc = new UTF8Encoding(false); }
                catch { enc = Encoding.Default; t = enc.GetString(b); }
            }
            eol = t.Contains("\r\n") ? "\r\n" : (t.Contains("\n") ? "\n" : "\r\n");
            return t.Replace("\r\n", "\n").Replace("\r", "\n");
        }

        void OpenDialog()
        {
            using (var od = new OpenFileDialog()) { od.Filter = L.T(Filter); od.Multiselect = true; if (od.ShowDialog(this) == DialogResult.OK) foreach (var f in od.FileNames) OpenFile(f); }
        }

        void OpenFile(string path)
        {
            try { path = Path.GetFullPath(path); } catch { return; }
            for (int i = 0; i < docs.Count; i++) if (string.Equals(docs[i].Fp, path, StringComparison.OrdinalIgnoreCase)) { Activate(i); return; }
            if (!File.Exists(path)) { MessageBox.Show(this, "No existe el archivo:\n" + path, "Abrir", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
            Encoding enc; string eol, text;
            try { text = ReadFile(path, out enc, out eol); }
            catch (Exception ex) { MessageBox.Show(this, "No se pudo leer el archivo:\n" + ex.Message, "Abrir", MessageBoxButtons.OK, MessageBoxIcon.Error); return; }
            Doc d;
            if (docs.Count == 1 && docs[0].Fp == null && !docs[0].Dirty && docs[0].Ed.TextLength == 0) d = docs[0];
            else { d = AddDoc(); Activate(docs.Count - 1); }
            d.Fp = path; d.Enc = enc; d.Eol = eol;
            SetText(d, text); AddRecent(path); tabs.Invalidate(); UpdateTitle();
            if (text.Length > 100000 && Cur.Root != null && text.Count(c => c == '\n') < 5 &&
                MessageBox.Show(this, "El archivo está en una sola línea (minificado). ¿Formatearlo para editarlo cómodamente?", "Formatear", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
                DoFormat(false, false);
        }

        void SetText(Doc d, string text)
        {
            d.Loading = true; d.Ed.Text = text; d.Ed.ClearUndo(); d.Loading = false; d.Dirty = false; d.TokDirty = true; d.Exp.Clear();
            ThemeEd(d); gut.Dirty(); Reparse(d); Highlight(d); d.Ed.Select(0, 0);
        }

        void Reload()
        {
            var d = Cur; if (d == null || d.Fp == null) return;
            if (d.Dirty && MessageBox.Show(this, "Se perderán los cambios sin guardar. ¿Recargar?", "Recargar", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
            try { Encoding e; string eol; string t = ReadFile(d.Fp, out e, out eol); d.Enc = e; d.Eol = eol; SetText(d, t); UpdateTitle(); tabs.Invalidate(); }
            catch (Exception ex) { MessageBox.Show(this, ex.Message, "Recargar", MessageBoxButtons.OK, MessageBoxIcon.Error); }
        }

        bool Save(Doc d, bool saveAs)
        {
            if (d == null) return false;
            if (d.Fp == null || saveAs)
            {
                using (var sd = new SaveFileDialog())
                {
                    sd.Filter = L.T("JSON|*.json|JSON con comentarios|*.jsonc|Todos los archivos|*.*"); sd.FileName = d.Fp != null ? Path.GetFileName(d.Fp) : "datos.json"; sd.DefaultExt = "json";
                    if (d.Fp != null) sd.InitialDirectory = Path.GetDirectoryName(d.Fp);
                    if (sd.ShowDialog(this) != DialogResult.OK) return false;
                    d.Fp = sd.FileName;
                }
            }
            try { File.WriteAllText(d.Fp, d.Ed.Text.Replace("\n", d.Eol), d.Enc); }
            catch (Exception ex) { MessageBox.Show(this, "No se pudo guardar:\n" + ex.Message, "Guardar", MessageBoxButtons.OK, MessageBoxIcon.Error); return false; }
            d.Dirty = false; AddRecent(d.Fp); tabs.Invalidate(); UpdateTitle(); Msg("Guardado: " + d.Fp, false);
            return true;
        }

        bool CloseDoc(int i)
        {
            if (i < 0 || i >= docs.Count) return false;
            var d = docs[i];
            if (d.Dirty)
            {
                Activate(i);
                var r = MessageBox.Show(this, "¿Guardar los cambios de \"" + d.Name + "\"?", "DSK JSON Editor", MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question);
                if (r == DialogResult.Cancel) return false;
                if (r == DialogResult.Yes && !Save(d, false)) return false;
            }
            docs.RemoveAt(i); edPanel.Controls.Remove(d.Ed); d.Ed.Dispose();
            if (docs.Count == 0) { cur = -1; NewDoc(); }
            else Activate(Math.Min(i, docs.Count - 1));
            return true;
        }

        void OnClosing(object s, FormClosingEventArgs e)
        {
            for (int i = 0; i < docs.Count; i++)
                if (docs[i].Dirty)
                {
                    Activate(i);
                    var r = MessageBox.Show(this, "¿Guardar los cambios de \"" + docs[i].Name + "\"?", "DSK JSON Editor", MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question);
                    if (r == DialogResult.Cancel || (r == DialogResult.Yes && !Save(docs[i], false))) { e.Cancel = true; return; }
                    docs[i].Dirty = false;
                }
            cfg.Set("max", WindowState == FormWindowState.Maximized);
            var b = WindowState == FormWindowState.Normal ? Bounds : RestoreBounds;
            cfg.Set("x", b.X); cfg.Set("y", b.Y); cfg.Set("w", b.Width); cfg.Set("h", b.Height);
            cfg.Set("font", fontName); cfg.Set("fsize", (int)fontSize); cfg.Set("indent", indent); cfg.Set("tree", miTree.Checked); cfg.Set("uisize", uiSize); cfg.Set("icons", icons);
            cfg.Save();
        }

        // Recientes
        List<string> Recent() { return cfg.Get("recent", "").Split(new[] { '|' }, StringSplitOptions.RemoveEmptyEntries).ToList(); }
        void AddRecent(string p) { var r = Recent(); r.RemoveAll(x => string.Equals(x, p, StringComparison.OrdinalIgnoreCase)); r.Insert(0, p); cfg.Set("recent", string.Join("|", r.Take(12).ToArray())); }
        void FillRecent()
        {
            miRecent.DropDownItems.Clear(); var r = Recent(); miRecent.DropDown.Font = Font;
            foreach (var p in r) { string q = p; var it = new ToolStripMenuItem(q); it.Font = Font; it.Click += delegate { OpenFile(q); }; miRecent.DropDownItems.Add(it); }
            if (r.Count == 0) { var it = new ToolStripMenuItem(L.T("(vacío)")); it.Enabled = false; miRecent.DropDownItems.Add(it); }
            else { miRecent.DropDownItems.Add(new ToolStripSeparator()); miRecent.DropDownItems.Add(M(L.T("Borrar lista"), (string)null, delegate { cfg.Set("recent", ""); })); }
        }

        // Arrastrar y soltar / instancia única
        void FileDragEnter(object s, DragEventArgs e) { e.Effect = e.Data.GetDataPresent(DataFormats.FileDrop) ? DragDropEffects.Copy : DragDropEffects.None; }
        void FileDrop(object s, DragEventArgs e)
        {
            var f = e.Data.GetData(DataFormats.FileDrop) as string[]; if (f == null) return;
            foreach (var p in f) if (File.Exists(p)) OpenFile(p);
        }
        public void External(List<string> files)
        {
            foreach (var f in files) if (File.Exists(f)) OpenFile(f);
            if (WindowState == FormWindowState.Minimized) WindowState = FormWindowState.Normal;
            Activate(); Native.SetForegroundWindow(Handle);
        }
        void StartServer()
        {
            var t = new Thread(delegate ()
            {
                while (true)
                {
                    try
                    {
                        using (var s = new NamedPipeServerStream("DSKJsonEditorPipe", PipeDirection.In, 1, PipeTransmissionMode.Byte, PipeOptions.None))
                        {
                            s.WaitForConnection(); var l = new List<string>();
                            using (var r = new StreamReader(s, Encoding.UTF8)) { string line; while ((line = r.ReadLine()) != null) l.Add(line); }
                            BeginInvoke(new Action(delegate { External(l); }));
                        }
                    }
                    catch { Thread.Sleep(300); }
                }
            });
            t.IsBackground = true; t.Start();
        }

        // ---------- Análisis y árbol ----------
        void Msg(string s, bool err) { sMsg.Text = L.T(s); sMsg.ForeColor = err ? th.Err : th.Fg; }

        void Reparse(Doc d)
        {
            if (d == null) return;
            d.Src = d.Ed.Text; d.Flat = new List<JN>(); d.Root = null; d.Err = null;
            try { d.Root = JP.Parse(d.Src, d.Flat); }
            catch (JErr ex) { d.Err = ex; d.Flat.Clear(); }
            catch (Exception ex) { d.Err = new JErr(ex.Message, 0); d.Flat.Clear(); }
            if (d == Cur) { gut.ErrPos = d.Err != null ? d.Err.Pos : -1; gut.Invalidate(); RebuildTree(); UpdateStatus(); }
        }

        string Label(JN j, Doc d)
        {
            string k = j.P == null ? "$" : (j.P.Kind == K.Arr ? "[" + j.Idx + "]" : j.Key);
            if (j.Kind == K.Obj) return k + "   {" + j.C.Count + "}";
            if (j.Kind == K.Arr) return k + "   [" + j.C.Count + "]";
            string v = d.Src.Substring(j.S, Math.Min(j.E - j.S, 140)); if (j.E - j.S > 140) v += "…";
            return k + " : " + v;
        }

        TreeNode MakeNode(JN j, Doc d)
        {
            var n = new TreeNode(Label(j, d)); n.Tag = j;
            switch (j.Kind) { case K.Str: n.ForeColor = th.Str; break; case K.Num: n.ForeColor = th.Num; break; case K.Bool: case K.Null: n.ForeColor = th.Lit; break; default: n.ForeColor = th.Key; break; }
            if (j.C.Count > 0) { var ph = new TreeNode("…"); ph.Name = "ph"; n.Nodes.Add(ph); }
            return n;
        }

        void Populate(TreeNode n)
        {
            var j = (JN)n.Tag; var d = Cur; n.Nodes.Clear(); int max = Math.Min(j.C.Count, 5000);
            for (int i = 0; i < max; i++) n.Nodes.Add(MakeNode(j.C[i], d));
            if (j.C.Count > max) { var t = new TreeNode("… " + (j.C.Count - max) + " más (usa el editor)"); t.ForeColor = th.Dim; n.Nodes.Add(t); }
        }

        void RestoreExp(TreeNode n)
        {
            var j = n.Tag as JN; if (j == null || j.C.Count == 0) return;
            if (!Cur.Exp.Contains(JP.PathOf(j))) return;
            n.Expand(); foreach (TreeNode c in n.Nodes) RestoreExp(c);
        }

        void RebuildTree()
        {
            var d = Cur; tree.BeginUpdate();
            try
            {
                tree.Nodes.Clear(); if (d == null) return;
                if (d.Root == null)
                {
                    if (d.Err != null)
                    {
                        int ln, col; JP.LineCol(d.Src, d.Err.Pos, out ln, out col);
                        var n = new TreeNode("⚠ " + L.T(d.Err.Message) + "  (Ln " + ln + ", Col " + col + ")"); n.ForeColor = th.Err; n.Tag = d.Err; tree.Nodes.Add(n);
                    }
                    return;
                }
                if (d.Exp.Count == 0) d.Exp.Add("$");
                var r = MakeNode(d.Root, d); tree.Nodes.Add(r); RestoreExp(r);
            }
            finally { tree.EndUpdate(); }
        }

        void TreeJump(TreeNode n)
        {
            var d = Cur; if (d == null || n == null) return;
            var er = n.Tag as JErr; if (er != null) { GotoPos(er.Pos); return; }
            var j = n.Tag as JN; if (j == null) return;
            int s = j.Start, len = (j.Kind == K.Obj || j.Kind == K.Arr) ? (j.P != null && j.P.Kind == K.Obj ? j.KE - j.KS : 1) : j.E - s;
            s = Math.Min(s, d.Ed.TextLength); len = Math.Max(0, Math.Min(len, d.Ed.TextLength - s));
            d.Ed.Select(s, len); d.Ed.ScrollToCaret();
        }

        void GotoPos(int pos)
        {
            var d = Cur; if (d == null) return; pos = Math.Max(0, Math.Min(pos, d.Ed.TextLength));
            d.Ed.Focus(); d.Ed.Select(pos, 0); d.Ed.ScrollToCaret();
        }

        void ExpandLevels(TreeNode n, int lv) { if (lv <= 0) return; n.Expand(); foreach (TreeNode c in n.Nodes) ExpandLevels(c, lv - 1); }
        void ExpandTree(bool open)
        {
            if (tree.Nodes.Count == 0 || Cur == null) return;
            tree.BeginUpdate();
            try
            {
                if (open) ExpandLevels(tree.Nodes[0], Cur.Flat.Count > 30000 ? 3 : 40);
                else { Cur.Exp.Clear(); tree.Nodes[0].Collapse(); Cur.Exp.Add("$"); }
            }
            finally { tree.EndUpdate(); }
            if (open && Cur.Flat.Count > 30000) Msg("Documento muy grande: se expandieron 3 niveles.", false);
        }

        void SelectJN(JN j)
        {
            if (tree.Nodes.Count == 0) return;
            var chain = new List<JN>(); for (var x = j; x != null; x = x.P) chain.Insert(0, x);
            TreeNode n = tree.Nodes[0];
            for (int i = 1; i < chain.Count; i++)
            {
                n.Expand(); int ix = chain[i].Idx;
                if (ix >= n.Nodes.Count || n.Nodes[ix].Tag != chain[i]) break;
                n = n.Nodes[ix];
            }
            tree.SelectedNode = n; n.EnsureVisible();
        }

        void TreeFind(bool fwd)
        {
            var d = Cur; string q = treeSearch.Text; if (d == null || d.Root == null || q.Length == 0) return;
            int n = d.Flat.Count, start = 0;
            var sel = TreeJN(); if (sel != null) start = sel.Id;
            for (int k = 1; k <= n; k++)
            {
                var j = d.Flat[((start + (fwd ? k : -k)) % n + n) % n];
                bool hit = (j.Key != null && j.Key.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0) ||
                           ((j.Kind != K.Obj && j.Kind != K.Arr) && d.Src.IndexOf(q, j.S, j.E - j.S, StringComparison.OrdinalIgnoreCase) >= 0);
                if (hit) { SelectJN(j); return; }
            }
            Msg("No se encontró \"" + q + "\" en el árbol", true);
        }

        void SetTree(bool on) { miTree.Checked = on; split.Panel2Collapsed = !on; cfg.Set("tree", on); }

        // ---------- Resaltado ----------
        void Highlight(Doc d)
        {
            if (d == null || !d.Ed.IsHandleCreated || !d.Ed.Visible) return;
            var ed = d.Ed; int len = ed.TextLength; if (len > 8000000) return;
            if (d.TokDirty) { d.Tok = JP.Tokens(ed.Text); d.TokDirty = false; }
            int first = ed.GetCharIndexFromPosition(new Point(0, 0)), last = ed.GetCharIndexFromPosition(new Point(ed.ClientSize.Width - 1, ed.ClientSize.Height - 1));
            first = Math.Max(0, first - 300); last = Math.Min(len, last + 300);
            busy++; ed.Freeze(true); ed.UndoSuspend(true);
            try
            {
                int ss = ed.SelectionStart, sl = ed.SelectionLength;
                ed.Fmt(first, last - first, th.Fg, null, false);
                var tk = d.Tok; int cnt = tk.Count / 3, lo = 0, hi = cnt - 1, f = cnt;
                while (lo <= hi) { int m = (lo + hi) / 2; if (tk[m * 3] + tk[m * 3 + 1] > first) { f = m; hi = m - 1; } else lo = m + 1; }
                for (int k = f; k < cnt; k++)
                {
                    int s = tk[k * 3]; if (s >= last) break;
                    int t = tk[k * 3 + 2]; if (t == 4 && th.Punct == th.Fg) continue;
                    ed.Fmt(s, tk[k * 3 + 1], th.Tok(t), null, false);
                }
                ed.Sel(ss, ss + sl);
            }
            finally { ed.UndoSuspend(false); ed.Freeze(false); busy--; }
        }

        // ---------- Estado ----------
        static string Sz(long n) { return n < 1024 ? n + " B" : n < 1048576 ? (n / 1024.0).ToString("0.0") + " KB" : (n / 1048576.0).ToString("0.00") + " MB"; }

        void UpdateStatus()
        {
            var d = Cur; if (d == null) return;
            if (d.Err != null)
            {
                int ln, col; JP.LineCol(d.Src, d.Err.Pos, out ln, out col);
                Msg("✖ " + d.Err.Message + "  (Ln " + ln + ", Col " + col + ")  — clic para ir", true);
            }
            else if (d.Root != null) { Msg("✔ JSON válido", false); sMsg.ForeColor = th.Ok; }
            sSize.Text = Sz(d.Enc.GetByteCount(d.Src.Length == d.Ed.TextLength ? d.Src : "") + (d.Src.Length == d.Ed.TextLength ? 0 : d.Ed.TextLength));
            sEnc.Text = d.Enc.WebName.ToUpper() + (d.Enc.GetPreamble().Length > 0 ? " BOM" : "");
            sEol.Text = d.Eol == "\r\n" ? "CRLF" : "LF";
            UpdateCaret();
        }

        void UpdateCaret()
        {
            var d = Cur; if (d == null) return;
            int ln, col; gut.PosToLC(d.Ed.SelectionStart, out ln, out col);
            sPos.Text = "Ln " + ln + ", Col " + col + (d.Ed.SelectionLength > 0 ? "  (" + d.Ed.SelectionLength + " sel.)" : "");
            sPath.Text = d.Root != null ? JP.PathOf(JP.Deepest(d.Root, Math.Min(d.Ed.SelectionStart, d.Src.Length))) : "";
        }

        // ---------- Formato ----------
        string IndentStr() { return indent == 0 ? "\t" : new string(' ', indent); }
        void SetIndent(int n) { indent = n; miI2.Checked = n == 2; miI4.Checked = n == 4; miIT.Checked = n == 0; }
        void SetWrap(bool on) { miWrap.Checked = on; cfg.Set("wrap", on); foreach (var d in docs) d.Ed.WordWrap = on; gut.Dirty(); tHl.Interval = 40; tHl.Stop(); tHl.Start(); }

        void ReplaceAll(Doc d, string t)
        {
            var ed = d.Ed; ed.SelectAll(); ed.SelectedText = t; ed.Select(0, 0);
            busy++; ed.UndoSuspend(true); ed.Fmt(0, ed.TextLength, null, null, true); ed.UndoSuspend(false); busy--;
            ed.ScrollToCaret();
        }

        bool TryParse(Doc d, out JN root, out string src)
        {
            src = d.Ed.Text; root = null;
            try { root = JP.Parse(src, new List<JN>()); return true; }
            catch (JErr ex)
            {
                int ln, col; JP.LineCol(src, ex.Pos, out ln, out col);
                MessageBox.Show(this, "JSON no válido: " + ex.Message + "\nLínea " + ln + ", columna " + col + "\n\nSugerencia: Formato → Quitar comentarios y comas finales.", "Error de sintaxis", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                GotoPos(ex.Pos); return false;
            }
        }

        void DoFormat(bool mini, bool sort)
        {
            var d = Cur; if (d == null) return; JN root; string src;
            if (!TryParse(d, out root, out src)) return;
            string res = JP.Emit(root, src, IndentStr(), compact, sort, mini);
            if (res == src) { Msg("Ya estaba así.", false); return; }
            ReplaceAll(d, res); Msg(mini ? "Minificado" : sort ? "Claves ordenadas y formateado" : "Formateado", false);
        }

        void Repair()
        {
            var d = Cur; if (d == null) return; string s = d.Ed.Text, r = JP.Repair(s);
            if (r == s) { Msg("No había comentarios ni comas finales.", false); return; }
            ReplaceAll(d, r); Msg("Comentarios y comas finales eliminados", false);
        }

        void ValidateDoc()
        {
            var d = Cur; if (d == null) return; Reparse(d);
            if (d.Err != null) { GotoPos(d.Err.Pos); Msg(sMsg.Text, true); return; }
            MessageBox.Show(this, "✔ JSON válido\n\n" + StatsText(d), "Validar", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        string StatsText(Doc d)
        {
            int o = 0, a = 0, s = 0, n = 0, b = 0, nu = 0, depth = 0;
            foreach (var j in d.Flat)
            {
                switch (j.Kind) { case K.Obj: o++; break; case K.Arr: a++; break; case K.Str: s++; break; case K.Num: n++; break; case K.Bool: b++; break; default: nu++; break; }
                int dp = 0; for (var x = j; x.P != null; x = x.P) dp++; if (dp > depth) depth = dp;
            }
            return "Objetos: " + o + "\nArrays: " + a + "\nCadenas: " + s + "\nNúmeros: " + n + "\nBooleanos: " + b + "\nNulos: " + nu +
                   "\nNodos totales: " + d.Flat.Count + "\nProfundidad máx.: " + depth + "\nTamaño: " + Sz(d.Enc.GetByteCount(d.Src)) + "  |  Líneas: " + gut.LineCount;
        }

        void Stats()
        {
            var d = Cur; if (d == null) return; Reparse(d);
            if (d.Root == null) { MessageBox.Show(this, "El documento no es JSON válido.", "Estadísticas", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
            MessageBox.Show(this, StatsText(d), "Estadísticas", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        void CopyMin()
        {
            var d = Cur; if (d == null) return; JN r; string s;
            if (TryParse(d, out r, out s)) { Clipboard.SetText(JP.Emit(r, s, "", false, false, true)); Msg("JSON minificado copiado al portapapeles", false); }
        }

        void SelOp(int op)
        {
            var d = Cur; if (d == null) return; var ed = d.Ed; string t = ed.SelectedText;
            if (t.Length == 0) { Msg("Selecciona texto primero.", true); return; }
            try
            {
                switch (op)
                {
                    case 0: t = JP.Esc(t); break;
                    case 1: { string q = t.Trim(); if (!(q.Length >= 2 && q[0] == '"' && q[q.Length - 1] == '"')) q = "\"" + q + "\""; t = JP.Unq(q); } break;
                    case 2: t = Convert.ToBase64String(Encoding.UTF8.GetBytes(t)); break;
                    case 3: t = Encoding.UTF8.GetString(Convert.FromBase64String(t.Trim())); break;
                    case 4: t = Regex.IsMatch(t, "%[0-9A-Fa-f]{2}") ? Uri.UnescapeDataString(t) : Uri.EscapeDataString(t); break;
                }
            }
            catch (Exception ex) { Msg("Operación no válida: " + ex.Message, true); return; }
            ed.SelectedText = t.Replace("\r\n", "\n");
        }

        // ---------- Marcas de color ----------
        void Mark(Color? c)
        {
            var d = Cur; if (d == null) return; var ed = d.Ed; int s = ed.SelectionStart, l = ed.SelectionLength;
            if (l == 0) { string t = ed.Text; int ls, le; LineRange(t, s, s, out ls, out le); s = ls; l = le - ls; }
            if (l <= 0) return;
            ed.Fmt(s, l, null, c, c == null); ed.Select(s + l, 0);
        }

        void ClearMarks() { var d = Cur; if (d == null) return; var ed = d.Ed; int ss = ed.SelectionStart, sl = ed.SelectionLength; ed.Fmt(0, ed.TextLength, null, null, true); ed.Select(ss, sl); }

        // ---------- Líneas ----------
        static void LineRange(string t, int a, int b, out int ls, out int le)
        {
            a = Math.Min(a, t.Length); b = Math.Min(b, t.Length);
            ls = a == 0 ? 0 : t.LastIndexOf('\n', a - 1) + 1;
            if (b > a && t[b - 1] == '\n') b--;
            le = b >= t.Length ? t.Length : t.IndexOf('\n', b);
            if (le < 0) le = t.Length;
        }

        void LineOp(int op)
        {
            var d = Cur; if (d == null) return; var ed = d.Ed; string t = ed.Text; int ls, le; LineRange(t, ed.SelectionStart, ed.SelectionStart + ed.SelectionLength, out ls, out le);
            string blk = t.Substring(ls, le - ls);
            switch (op)
            {
                case 0: ed.Select(le, 0); ed.SelectedText = "\n" + blk; ed.Select(le + 1, blk.Length); break;
                case 1:
                    { int st = ls, en = le < t.Length ? le + 1 : le; if (en == le && ls > 0) st = ls - 1; ed.Select(st, en - st); ed.SelectedText = ""; }
                    break;
                case 2:
                    {
                        if (ls == 0) return; int ps = ls >= 2 ? t.LastIndexOf('\n', ls - 2) + 1 : 0; string prev = t.Substring(ps, ls - 1 - ps);
                        ed.Select(ps, le - ps); ed.SelectedText = blk + "\n" + prev; ed.Select(ps, blk.Length);
                    }
                    break;
                case 3:
                    {
                        if (le >= t.Length) return; int ne = t.IndexOf('\n', le + 1); if (ne < 0) ne = t.Length; string next = t.Substring(le + 1, ne - le - 1);
                        ed.Select(ls, ne - ls); ed.SelectedText = next + "\n" + blk; ed.Select(ls + next.Length + 1, blk.Length);
                    }
                    break;
            }
            ed.ScrollToCaret();
        }

        void GotoLine()
        {
            var d = Cur; if (d == null) return; string s = Dialogs.Ask(this, th, "Ir a la línea", "Número de línea (1 – " + gut.LineCount + "):", "1");
            int n; if (s == null || !int.TryParse(s.Trim(), out n)) return;
            string t = d.Ed.Text; int pos = 0; n = Math.Max(1, n);
            for (int i = 1; i < n; i++) { int k = t.IndexOf('\n', pos); if (k < 0) break; pos = k + 1; }
            GotoPos(pos);
        }

        void EdKey(object sender, KeyEventArgs e)
        {
            var ed = (Ed)sender;
            if (e.KeyCode == Keys.Escape && findBar.Visible) { HideFind(); e.SuppressKeyPress = true; return; }
            if (e.KeyCode == Keys.Enter && !e.Control && !e.Alt && ed.SelectionLength == 0)
            {
                string t = ed.Text; int p = ed.SelectionStart; int ls = p == 0 ? 0 : t.LastIndexOf('\n', p - 1) + 1; int q = ls;
                while (q < p && (t[q] == ' ' || t[q] == '\t')) q++;
                string ws = t.Substring(ls, q - ls); string unit = IndentStr();
                char pc = p > 0 ? t[p - 1] : ' ', nc = p < t.Length ? t[p] : ' ';
                string ins = "\n" + ws; int back = 0;
                if (pc == '{' || pc == '[') { if ((pc == '{' && nc == '}') || (pc == '[' && nc == ']')) { ins = "\n" + ws + unit + "\n" + ws; back = 1 + ws.Length; } else ins += unit; }
                ed.SelectedText = ins; if (back > 0) ed.SelectionStart = ed.SelectionStart - back;
                ed.ScrollToCaret(); e.SuppressKeyPress = true;
            }
            else if (e.KeyCode == Keys.Tab && !e.Control && !e.Alt)
            {
                string unit = IndentStr(); e.SuppressKeyPress = true;
                string t = ed.Text; int a = ed.SelectionStart, b = a + ed.SelectionLength;
                bool multi = ed.SelectionLength > 0 && t.Substring(a, b - a).Contains("\n");
                if (!multi && !e.Shift) { ed.SelectedText = unit; return; }
                int ls, le; LineRange(t, a, b, out ls, out le);
                var lines = t.Substring(ls, le - ls).Split('\n');
                for (int i = 0; i < lines.Length; i++)
                {
                    if (!e.Shift) lines[i] = unit + lines[i];
                    else if (lines[i].StartsWith("\t")) lines[i] = lines[i].Substring(1);
                    else { int k = 0; while (k < unit.Length && k < lines[i].Length && lines[i][k] == ' ') k++; lines[i] = lines[i].Substring(k); }
                }
                string r = string.Join("\n", lines); ed.Select(ls, le - ls); ed.SelectedText = r; ed.Select(ls, r.Length);
            }
        }

        // ---------- Buscar / reemplazar ----------
        void ShowFind()
        {
            findBar.Visible = true; var ed = Cur == null ? null : Cur.Ed;
            if (ed != null && ed.SelectionLength > 0 && ed.SelectionLength < 200 && !ed.SelectedText.Contains("\n")) findBox.Text = ed.SelectedText;
            findBox.Focus(); findBox.SelectAll(); CountMatches();
        }
        void HideFind() { findBar.Visible = false; if (Cur != null) Cur.Ed.Focus(); }

        Regex BuildRe(bool rtl)
        {
            string q = findBox.Text; if (q.Length == 0) return null;
            try { return new Regex(cRegex.Checked ? q : Regex.Escape(q), (cCase.Checked ? RegexOptions.None : RegexOptions.IgnoreCase) | (rtl ? RegexOptions.RightToLeft : RegexOptions.None) | RegexOptions.CultureInvariant); }
            catch { findInfo.Text = "regex inválida"; return null; }
        }

        void CountMatches()
        {
            var re = BuildRe(false); if (re == null) { if (findBox.Text.Length == 0) findInfo.Text = ""; return; }
            if (Cur == null || Cur.Ed.TextLength > 3000000) { findInfo.Text = ""; return; }
            int n = re.Matches(Cur.Ed.Text).Count; findInfo.Text = n + (n == 1 ? " resultado" : " resultados");
        }

        bool FindNext(bool fwd)
        {
            var d = Cur; if (d == null) return false; var ed = d.Ed;
            if (findBox.Text.Length == 0) { ShowFind(); return false; }
            var re = BuildRe(!fwd); if (re == null) return false; string t = ed.Text; Match m;
            if (fwd) { m = re.Match(t, Math.Min(t.Length, ed.SelectionStart + ed.SelectionLength)); if (!m.Success) m = re.Match(t, 0); }
            else { m = re.Match(t, 0, ed.SelectionStart); if (!m.Success) m = re.Match(t); }
            if (!m.Success) { findInfo.Text = "sin resultados"; return false; }
            ed.Select(m.Index, m.Length); ed.ScrollToCaret(); return true;
        }

        void Replace(bool all)
        {
            var d = Cur; if (d == null) return; var ed = d.Ed; var re = BuildRe(false); if (re == null) return;
            string rep = replBox.Text;
            if (all)
            {
                string t = ed.Text; int n = re.Matches(t).Count; if (n == 0) { findInfo.Text = "sin resultados"; return; }
                string r = cRegex.Checked ? re.Replace(t, rep) : re.Replace(t, rep.Replace("$", "$$"));
                ed.SelectAll(); ed.SelectedText = r; ed.Select(0, 0); findInfo.Text = n + " reemplazos"; return;
            }
            var m = re.Match(ed.SelectedText);
            if (ed.SelectionLength > 0 && m.Success && m.Length == ed.SelectionLength)
                ed.SelectedText = cRegex.Checked ? m.Result(rep) : rep;
            FindNext(true);
        }

        // ---------- Varios ----------
        void ZoomBy(int dir) { fontSize = Math.Max(6, Math.Min(48, fontSize + dir)); ApplyFont(); }
        void ApplyFont()
        {
            foreach (var d in docs) { busy++; d.Ed.UndoSuspend(true); d.Ed.Font = new Font(fontName, fontSize); d.Ed.UndoSuspend(false); busy--; d.TokDirty = true; }
            gut.Font = new Font(fontName, fontSize); gut.Dirty(); Highlight(Cur); gut.Invalidate();
            cfg.Set("font", fontName); cfg.Set("fsize", (int)fontSize); cfg.Save();
        }
        void PickFont()
        {
            using (var fd = new FontDialog()) { fd.FixedPitchOnly = true; fd.Font = new Font(fontName, fontSize); fd.ShowEffects = false; if (fd.ShowDialog(this) == DialogResult.OK) { fontName = fd.Font.Name; fontSize = (float)Math.Round(fd.Font.SizeInPoints); ApplyFont(); } }
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys k)
        {
            if (k == (Keys.Control | Keys.Tab)) { Cycle(1); return true; }
            if (k == (Keys.Control | Keys.Shift | Keys.Tab)) { Cycle(-1); return true; }
            return base.ProcessCmdKey(ref msg, k);
        }

        void OpenWeb() { try { Process.Start(WebUrl); } catch { } }

        // ---------- Atajos (tabla con teclas dibujadas) ----------
        void Shortcuts()
        {
            string[][] rows = {
                new[]{"#Archivo"}, new[]{"Nuevo","Ctrl+N"}, new[]{"Abrir","Ctrl+O"}, new[]{"Guardar","Ctrl+S"}, new[]{"Guardar como","Ctrl+Mayús+S"}, new[]{"Guardar todo","Ctrl+Alt+S"},
                new[]{"Recargar desde disco","Ctrl+R"}, new[]{"Cerrar pestaña","Ctrl+W"}, new[]{"Pestaña siguiente / anterior","Ctrl+Tab / Ctrl+Mayús+Tab"},
                new[]{"#Edición"}, new[]{"Deshacer / Rehacer","Ctrl+Z / Ctrl+Y"}, new[]{"Cortar / Copiar / Pegar","Ctrl+X / Ctrl+C / Ctrl+V"}, new[]{"Seleccionar todo","Ctrl+A"},
                new[]{"Buscar","Ctrl+F"}, new[]{"Reemplazar","Ctrl+H"}, new[]{"Siguiente / anterior resultado","F3 / Mayús+F3"}, new[]{"Ir a la línea","Ctrl+G"},
                new[]{"Duplicar línea","Ctrl+D"}, new[]{"Eliminar línea","Ctrl+Mayús+K"}, new[]{"Mover línea arriba / abajo","Alt+↑ / Alt+↓"}, new[]{"Sangrar / quitar sangría","Tab / Mayús+Tab"},
                new[]{"#Formato y herramientas"}, new[]{"Formatear","Ctrl+Mayús+F"}, new[]{"Minificar","Ctrl+Mayús+M"}, new[]{"Ordenar claves","Ctrl+Mayús+O"}, new[]{"Validar","F5"},
                new[]{"#Vista"}, new[]{"Panel de árbol","F4"}, new[]{"Expandir / contraer árbol","Ctrl+Mayús+E / Ctrl+Mayús+W"}, new[]{"Acercar / alejar letra","Ctrl+Más / Ctrl+Menos"},
                new[]{"Zoom con la rueda","Ctrl+Rueda"}, new[]{"Tamaño original","Ctrl+0"},
                new[]{"#Árbol y general"}, new[]{"Ir al editor desde el árbol","Enter"}, new[]{"Siguiente / anterior en el buscador del árbol","Enter / Mayús+Enter"},
                new[]{"Ajustes","Ctrl+,"}, new[]{"Atajos de teclado","F1"}, new[]{"Manual de uso","Mayús+F1"} };
            using (var f = new Form())
            {
                f.Text = L.T("Atajos de teclado"); f.ShowInTaskbar = false; f.StartPosition = FormStartPosition.CenterParent; f.MinimizeBox = false; f.Font = Font;
                f.ClientSize = new Size(U(640), U(560)); f.BackColor = th.Bg; f.KeyPreview = true;
                f.KeyDown += delegate (object s, KeyEventArgs e) { if (e.KeyCode == Keys.Escape) f.Close(); };
                var lv = new ListView(); lv.Dock = DockStyle.Fill; lv.View = View.Details; lv.HeaderStyle = ColumnHeaderStyle.None; lv.OwnerDraw = true; lv.FullRowSelect = true;
                lv.BorderStyle = BorderStyle.None; lv.BackColor = th.Bg; lv.ForeColor = th.Fg; lv.MultiSelect = false; lv.Font = Font;
                lv.Columns.Add("", U(300)); lv.Columns.Add("", U(320));
                var il = new ImageList(); il.ImageSize = new Size(1, U(30)); lv.SmallImageList = il;
                foreach (var r in rows)
                {
                    var it = new ListViewItem(L.T(r[0].TrimStart('#'))); if (r[0][0] == '#') it.Tag = "h"; else it.SubItems.Add(L.T(r[1]));
                    lv.Items.Add(it);
                }
                Action fit = delegate { lv.Columns[0].Width = lv.ClientSize.Width * 45 / 100; lv.Columns[1].Width = lv.ClientSize.Width - lv.Columns[0].Width; };
                lv.Resize += delegate { fit(); }; lv.ItemSelectionChanged += delegate (object s, ListViewItemSelectionChangedEventArgs e) { if (e.IsSelected) e.Item.Selected = false; };
                lv.DrawItem += delegate (object s, DrawListViewItemEventArgs e) { };
                lv.DrawSubItem += delegate (object s, DrawListViewSubItemEventArgs e)
                {
                    var g = e.Graphics; bool head = e.Item.Tag as string == "h"; var b = e.Bounds;
                    if (head)
                    {
                        var full = new Rectangle(0, b.Y, lv.ClientSize.Width, b.Height);
                        using (var br = new SolidBrush(th.Panel)) g.FillRectangle(br, full);
                        using (var fb = new Font(Font, FontStyle.Bold)) TextRenderer.DrawText(g, e.Item.Text, fb, new Rectangle(U(12), b.Y, full.Width, b.Height), th.Accent, TextFormatFlags.VerticalCenter | TextFormatFlags.Left);
                        return;
                    }
                    using (var br = new SolidBrush(th.Bg)) g.FillRectangle(br, b);
                    using (var p = new Pen(th.Border)) g.DrawLine(p, b.X, b.Bottom - 1, b.Right, b.Bottom - 1);
                    if (e.ColumnIndex == 0) { TextRenderer.DrawText(g, e.SubItem.Text, Font, new Rectangle(b.X + U(12), b.Y, b.Width - U(12), b.Height), th.Fg, TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix); return; }
                    g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                    int x = b.X + U(4), h = b.Height - U(10);
                    string[] alts = e.SubItem.Text.Split(new[] { " / " }, StringSplitOptions.None);
                    for (int a = 0; a < alts.Length; a++)
                    {
                        if (a > 0) { TextRenderer.DrawText(g, "/", Font, new Point(x, b.Y + (b.Height - Font.Height) / 2), th.Dim, TextFormatFlags.NoPadding); x += U(14); }
                        foreach (var part in alts[a].Split('+'))
                        {
                            int w = Math.Max(h, TextRenderer.MeasureText(part, Font, new Size(999, 99), TextFormatFlags.NoPadding).Width + U(14)); var rc = new Rectangle(x, b.Y + U(5), w, h);
                            using (var gp = new System.Drawing.Drawing2D.GraphicsPath())
                            {
                                int d = U(8); gp.AddArc(rc.X, rc.Y, d, d, 180, 90); gp.AddArc(rc.Right - d, rc.Y, d, d, 270, 90); gp.AddArc(rc.Right - d, rc.Bottom - d, d, d, 0, 90); gp.AddArc(rc.X, rc.Bottom - d, d, d, 90, 90); gp.CloseFigure();
                                using (var br = new SolidBrush(th.Panel)) g.FillPath(br, gp); using (var p = new Pen(th.Border)) g.DrawPath(p, gp);
                            }
                            TextRenderer.DrawText(g, part, Font, rc, th.Fg, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                            x += w + U(5);
                        }
                    }
                };
                f.Controls.Add(lv);
                f.Shown += delegate { Native.DarkTitle(f, th.Dark); Native.ThemeCtl(lv, th.Dark); fit(); };
                f.ShowDialog(this);
            }
        }

        // ---------- Manual de uso incrustado ----------
        void ShowManual()
        {
            string md = "";
            try { using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream(L.En ? "manual_en.md" : "manual.md")) using (var r = new StreamReader(s, Encoding.UTF8)) md = r.ReadToEnd(); } catch { md = L.T("Manual no disponible."); }
            using (var f = new Form())
            {
                f.Text = L.T("Manual de uso — DSK JSON Editor"); f.ShowInTaskbar = false; f.StartPosition = FormStartPosition.CenterParent; f.Font = Font; f.KeyPreview = true;
                f.ClientSize = new Size(U(760), U(640)); f.BackColor = th.Bg; f.KeyDown += delegate (object s, KeyEventArgs e) { if (e.KeyCode == Keys.Escape) f.Close(); };
                var rt = new RichTextBox(); rt.Dock = DockStyle.Fill; rt.ReadOnly = true; rt.BorderStyle = BorderStyle.None; rt.BackColor = th.Bg; rt.ForeColor = th.Fg; rt.DetectUrls = false;
                rt.Font = new Font("Segoe UI", uiSize + 1); rt.Padding = new Padding(10); rt.WordWrap = true;
                f.Controls.Add(rt);
                f.Shown += delegate
                {
                    Native.DarkTitle(f, th.Dark); Native.ThemeCtl(rt, th.Dark);
                    bool code = false; rt.SuspendLayout();
                    foreach (var raw in md.Replace("\r", "").Split('\n'))
                    {
                        string l = raw; Color c = th.Fg; FontStyle st = FontStyle.Regular; float sz = uiSize + 1; string fam = "Segoe UI";
                        if (l.StartsWith("```")) { code = !code; continue; }
                        if (code) { fam = fontName; c = th.Str; sz = uiSize + 1; }
                        else if (l.StartsWith("# ")) { l = l.Substring(2); sz = uiSize + 9; st = FontStyle.Bold; c = th.Accent; }
                        else if (l.StartsWith("## ")) { l = l.Substring(3); sz = uiSize + 5; st = FontStyle.Bold; c = th.Accent; }
                        else if (l.StartsWith("### ")) { l = l.Substring(4); sz = uiSize + 2; st = FontStyle.Bold; }
                        else if (l.StartsWith("- ") || l.StartsWith("* ")) l = "  •  " + l.Substring(2);
                        l = l.Replace("**", "").Replace("`", "");
                        rt.SelectionStart = rt.TextLength; rt.SelectionColor = c; rt.SelectionFont = new Font(fam, sz, st); rt.AppendText(l + "\n");
                    }
                    rt.ResumeLayout(); rt.Select(0, 0);
                };
                f.ShowDialog(this);
            }
        }

        // ---------- Ajustes ----------
        void ShowSettings()
        {
            using (var f = new Form())
            {
                f.Text = "Ajustes"; f.FormBorderStyle = FormBorderStyle.FixedDialog; f.StartPosition = FormStartPosition.CenterParent; f.MaximizeBox = f.MinimizeBox = false; f.ShowInTaskbar = false;
                f.Font = Font; f.ClientSize = new Size(U(500), U(340)); f.BackColor = th.Panel; f.ForeColor = th.Fg;
                Func<string, int, Label> lab = delegate (string t, int y) { var l = new Label(); l.Text = t; l.Left = U(16); l.Top = y + U(4); l.Width = U(210); l.Height = U(24); return l; };
                var cbF = new ComboBox(); cbF.DropDownStyle = ComboBoxStyle.DropDownList; cbF.Left = U(236); cbF.Top = U(16); cbF.Width = U(246);
                foreach (var fam in FontFamily.Families) cbF.Items.Add(fam.Name);
                cbF.SelectedItem = fontName; if (cbF.SelectedIndex < 0) cbF.SelectedItem = "Consolas";
                var nE = new NumericUpDown(); nE.Minimum = 6; nE.Maximum = 48; nE.Value = (decimal)Math.Max(6, Math.Min(48, fontSize)); nE.Left = U(236); nE.Top = U(56); nE.Width = U(80);
                var nU = new NumericUpDown(); nU.Minimum = 8; nU.Maximum = 18; nU.Value = uiSize; nU.Left = U(236); nU.Top = U(96); nU.Width = U(80);
                var cbT = new ComboBox(); cbT.DropDownStyle = ComboBoxStyle.DropDownList; cbT.Items.AddRange(new object[] { L.T("Claro"), L.T("Oscuro"), L.T("Igual que Windows") }); cbT.SelectedIndex = cfg.Int("theme", 2); cbT.Left = U(236); cbT.Top = U(136); cbT.Width = U(246);
                var cbL = new ComboBox(); cbL.DropDownStyle = ComboBoxStyle.DropDownList; cbL.Items.AddRange(new object[] { L.T("Automático (sistema)"), "Español", "English" }); cbL.SelectedIndex = Math.Max(0, Math.Min(2, cfg.Int("lang", 0))); cbL.Left = U(236); cbL.Top = U(176); cbL.Width = U(246);
                var cI = new CheckBox(); cI.Text = "Mostrar iconos en menús, submenús y barras"; cI.Checked = icons; cI.Left = U(16); cI.Top = U(224); cI.Width = U(466);
                var ok = new Button(); ok.Text = "Aceptar"; ok.DialogResult = DialogResult.OK; ok.Left = U(310); ok.Top = U(290); ok.Width = U(84); ok.Height = U(30);
                var ca = new Button(); ca.Text = "Cancelar"; ca.DialogResult = DialogResult.Cancel; ca.Left = U(400); ca.Top = U(290); ca.Width = U(84); ca.Height = U(30);
                f.Controls.AddRange(new Control[] { lab("Fuente del editor:", U(16)), cbF, lab("Tamaño de letra del editor:", U(56)), nE, lab("Tamaño de menús y barras:", U(96)), nU, lab("Tema:", U(136)), cbT, lab("Idioma:", U(176)), cbL, cI, ok, ca });
                f.AcceptButton = ok; f.CancelButton = ca; ThemeRec(f); L.Form(f);
                f.Shown += delegate { Native.DarkTitle(f, th.Dark); };
                if (f.ShowDialog(this) != DialogResult.OK) return;
                fontName = (string)cbF.SelectedItem; fontSize = (float)nE.Value; uiSize = (int)nU.Value; icons = cI.Checked;
                cfg.Set("uisize", uiSize); cfg.Set("icons", icons); cfg.Set("lang", cbL.SelectedIndex); L.Init(cbL.SelectedIndex);
                ApplyLang(); ApplyFont(); ApplyUi(); SetTheme(cbT.SelectedIndex); cfg.Save();
            }
        }

        // ---------- Tamaño de interfaz e iconos ----------
        void FontItems(ToolStripItemCollection c, Font f)
        {
            foreach (ToolStripItem i in c) { i.Font = f; var m = i as ToolStripMenuItem; if (m != null) FontItems(m.DropDownItems, f); }
        }

        void ApplyUi()
        {
            float f = uiSize / 9f; var fnt = new Font("Segoe UI", uiSize); Font = fnt;
            int isz = (int)(16 * sc * f);
            foreach (var s in new ToolStrip[] { menu, tools, status, ctx, tabCtx, treeCtx })
            { s.Font = fnt; s.ImageScalingSize = new Size(isz, isz); FontItems(s.Items, fnt); }
            tabs.Font = fnt; tabs.Sc = sc * f; tabs.Height = (int)(S(32) * f); tabs.Invalidate();
            tree.Font = fnt; tree.ItemHeight = (int)(S(22) * f); treeTop.Height = (int)(S(30) * f); findBar.Height = (int)(S(36) * f);
            foreach (Control c in findFlow.Controls)
            {
                int bw = c.Tag is int ? (int)c.Tag : c.Width;
                if (c is Label && c != findInfo) c.Width = TextRenderer.MeasureText(c.Text, fnt).Width + S(6); else c.Width = (int)(bw * f);
                c.Height = (int)(S(24) * f);
            }
            ApplyIcons();
        }

        Image Glyph(string code)
        {
            int px = (int)(16 * sc * uiSize / 9f); string key = code + th.Fg.ToArgb() + "_" + px; Image img;
            if (icache.TryGetValue(key, out img)) return img;
            var b = new Bitmap(px, px);
            using (var g = Graphics.FromImage(b))
            using (var fnt = new Font(iconFont, px * 0.75f, FontStyle.Regular, GraphicsUnit.Pixel))
            using (var br = new SolidBrush(th.Fg))
            using (var sf = new StringFormat())
            {
                g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias; sf.Alignment = StringAlignment.Center; sf.LineAlignment = StringAlignment.Center;
                g.DrawString(((char)Convert.ToInt32(code, 16)).ToString(), fnt, br, new RectangleF(0, 0, px, px), sf);
            }
            icache[key] = b; return b;
        }

        void IconsOn(ToolStripItemCollection c, bool bar)
        {
            foreach (ToolStripItem i in c)
            {
                if (i is ToolStripSeparator || i is ToolStripStatusLabel || i.Tag as string == "keep") continue;
                string k = Or(i, i.Text).Replace("&", ""), g;
                if (bar && i is ToolStripButton) i.DisplayStyle = icons ? ToolStripItemDisplayStyle.ImageAndText : ToolStripItemDisplayStyle.Text;
                i.Image = icons && IconMap.TryGetValue(k, out g) ? Glyph(g) : null;
                var m = i as ToolStripMenuItem; if (m != null) IconsOn(m.DropDownItems, false);
            }
        }

        void ApplyIcons()
        {
            if (menu == null || ctx == null) return;
            icache.Clear();
            IconsOn(menu.Items, false); IconsOn(tools.Items, true); IconsOn(ctx.Items, false); IconsOn(tabCtx.Items, false); IconsOn(treeCtx.Items, false);
        }

        void About() { Dialogs.About(this, th, WebUrl, Ver, sc); }

        // ---------- Asociación de archivos ----------
        void Associate(bool on)
        {
            string exe = Application.ExecutablePath; string[] exts = { ".json", ".jsonc", ".geojson" };
            try
            {
                if (on)
                {
                    using (var k = Registry.CurrentUser.CreateSubKey(@"Software\Classes\DSKJsonEditor.json"))
                    {
                        k.SetValue("", "Archivo JSON (DSK JSON Editor)");
                        using (var i = k.CreateSubKey("DefaultIcon")) i.SetValue("", "\"" + exe + "\",0");
                        using (var c = k.CreateSubKey(@"shell\open\command")) c.SetValue("", "\"" + exe + "\" \"%1\"");
                    }
                    foreach (var e in exts)
                    {
                        using (var k = Registry.CurrentUser.CreateSubKey(@"Software\Classes\" + e + @"\OpenWithProgids")) k.SetValue("DSKJsonEditor.json", new byte[0], RegistryValueKind.None);
                        using (var k = Registry.CurrentUser.CreateSubKey(@"Software\Classes\SystemFileAssociations\" + e + @"\shell\DSKJsonEditor"))
                        {
                            k.SetValue("", "Editar con DSK JSON Editor"); k.SetValue("Icon", "\"" + exe + "\",0");
                            using (var c = k.CreateSubKey("command")) c.SetValue("", "\"" + exe + "\" \"%1\"");
                        }
                    }
                    Native.SHChangeNotify(0x08000000, 0, IntPtr.Zero, IntPtr.Zero);
                    if (MessageBox.Show(this, "Hecho: la app aparece ahora en «Abrir con» y en el menú contextual de los .json.\n\nWindows no permite fijar la app predeterminada por programa. ¿Abrir Configuración → Aplicaciones predeterminadas para elegir DSK JSON Editor para .json?",
                        "Asociar .json", MessageBoxButtons.YesNo, MessageBoxIcon.Information) == DialogResult.Yes)
                        try { Process.Start("ms-settings:defaultapps"); } catch { }
                }
                else
                {
                    Registry.CurrentUser.DeleteSubKeyTree(@"Software\Classes\DSKJsonEditor.json", false);
                    foreach (var e in exts)
                    {
                        using (var k = Registry.CurrentUser.OpenSubKey(@"Software\Classes\" + e + @"\OpenWithProgids", true)) if (k != null) k.DeleteValue("DSKJsonEditor.json", false);
                        Registry.CurrentUser.DeleteSubKeyTree(@"Software\Classes\SystemFileAssociations\" + e + @"\shell\DSKJsonEditor", false);
                    }
                    Native.SHChangeNotify(0x08000000, 0, IntPtr.Zero, IntPtr.Zero);
                    MessageBox.Show(this, "Asociación y menú contextual eliminados.", "DSK JSON Editor", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
            catch (Exception ex) { MessageBox.Show(this, ex.Message, "Registro de Windows", MessageBoxButtons.OK, MessageBoxIcon.Error); }
        }
    }

    static class Dialogs
    {
        public static string Ask(Form owner, Th th, string title, string label, string def)
        {
            using (var f = new Form())
            {
                f.Text = title; f.FormBorderStyle = FormBorderStyle.FixedDialog; f.StartPosition = FormStartPosition.CenterParent; f.MaximizeBox = f.MinimizeBox = false; f.ShowInTaskbar = false;
                f.ClientSize = new Size(360, 110); f.BackColor = th.Panel; f.ForeColor = th.Fg; f.Font = owner.Font;
                var l = new Label(); l.Text = label; l.Left = 12; l.Top = 12; l.Width = 336; l.ForeColor = th.Fg;
                var t = new TextBox(); t.Text = def; t.Left = 12; t.Top = 36; t.Width = 336; t.BackColor = th.Bg; t.ForeColor = th.Fg; t.BorderStyle = BorderStyle.FixedSingle;
                var ok = new Button(); ok.Text = "Aceptar"; ok.DialogResult = DialogResult.OK; ok.Left = 192; ok.Top = 70; ok.Width = 74;
                var ca = new Button(); ca.Text = "Cancelar"; ca.DialogResult = DialogResult.Cancel; ca.Left = 274; ca.Top = 70; ca.Width = 74;
                foreach (var b in new[] { ok, ca }) { b.FlatStyle = FlatStyle.Flat; b.FlatAppearance.BorderColor = th.Border; b.BackColor = th.Panel; b.ForeColor = th.Fg; }
                f.Controls.AddRange(new Control[] { l, t, ok, ca }); f.AcceptButton = ok; f.CancelButton = ca;
                L.Form(f); f.Shown += delegate { Native.DarkTitle(f, th.Dark); t.SelectAll(); t.Focus(); };
                return f.ShowDialog(owner) == DialogResult.OK ? t.Text : null;
            }
        }

        static Image BigIcon()
        {
            try
            {
                using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("app.ico"))
                {
                    var br = new BinaryReader(s); br.ReadUInt16(); br.ReadUInt16(); int n = br.ReadUInt16(); int bw = 0, bo = 0, bl = 0;
                    for (int k = 0; k < n; k++)
                    {
                        int w = br.ReadByte(); if (w == 0) w = 256; br.ReadByte(); br.ReadUInt16(); br.ReadUInt16(); br.ReadUInt16(); int len = (int)br.ReadUInt32(); int off = (int)br.ReadUInt32();
                        if (w > bw) { bw = w; bo = off; bl = len; }
                    }
                    s.Position = bo; return Image.FromStream(new MemoryStream(br.ReadBytes(bl)));
                }
            }
            catch { return null; }
        }

        class Canvas : Panel { public Canvas() { DoubleBuffered = true; ResizeRedraw = true; } }

        public static void About(Form owner, Th th, string url, string ver, float sc)
        {
            float k = sc * owner.Font.Size / 9f; Func<int, int> S = delegate (int v) { return (int)(v * k); };
            string[] feats = {
                "Pestañas, arrastrar y soltar (también sobre el icono)", "Resaltado de sintaxis, números de línea, tema claro/oscuro", "Árbol navegable con búsqueda y rutas JSON",
                "Validación con línea y columna del error", "Formatear, minificar, ordenar claves, reparar JSONC", "Buscar/reemplazar con regex y marcas de color",
                "Escapar, Base64, URL y estadísticas", "Fuentes, tamaños e iconos configurables", "Asociación con .json y menú contextual del Explorador" };
            using (var f = new Form())
            using (var img = BigIcon())
            {
                f.Text = L.T("Acerca de DSK JSON Editor"); f.FormBorderStyle = FormBorderStyle.FixedDialog; f.StartPosition = FormStartPosition.CenterParent;
                f.MaximizeBox = f.MinimizeBox = false; f.ShowInTaskbar = false; f.ClientSize = new Size(S(520), S(480)); f.BackColor = th.Panel; f.ForeColor = th.Fg; f.Font = owner.Font;
                var cv = new Canvas(); cv.Dock = DockStyle.Fill; f.Controls.Add(cv);
                var link = Rectangle.Empty; bool hover = false;
                var ok = new Button(); ok.Text = L.T("Cerrar"); ok.DialogResult = DialogResult.OK; ok.Size = new Size(S(96), S(32)); ok.Location = new Point(S(520 - 28 - 96), S(480 - 24 - 32));
                ok.FlatStyle = FlatStyle.Flat; ok.FlatAppearance.BorderColor = th.Border; ok.BackColor = th.Panel; ok.ForeColor = th.Fg; ok.UseVisualStyleBackColor = false;
                cv.Controls.Add(ok); f.AcceptButton = ok; f.CancelButton = ok;
                cv.Paint += delegate (object s, PaintEventArgs e)
                {
                    var g = e.Graphics; g.Clear(th.Panel); g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias; g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                    using (var b = new SolidBrush(th.Bg)) g.FillRectangle(b, 0, 0, cv.Width, S(132));
                    using (var p = new Pen(th.Border)) g.DrawLine(p, 0, S(132), cv.Width, S(132));
                    if (img != null) g.DrawImage(img, new Rectangle(S(28), S(26), S(80), S(80)));
                    var fl = TextRenderFlags();
                    using (var ft = new Font("Segoe UI", 20f * k / sc, FontStyle.Bold)) TextRenderer.DrawText(g, "DSK JSON Editor", ft, new Point(S(126), S(26)), th.Fg, fl);
                    using (var fv = new Font("Segoe UI", 10f * k / sc))
                    {
                        TextRenderer.DrawText(g, L.T("Versión ") + ver, fv, new Point(S(128), S(70)), th.Accent, fl);
                        TextRenderer.DrawText(g, L.T("Editor y visor de archivos JSON para Windows"), fv, new Point(S(128), S(92)), th.Dim, fl);
                    }
                    using (var fx = new Font("Segoe UI", 10f * k / sc))
                    using (var fc = new Font("Segoe UI Symbol", 10f * k / sc, FontStyle.Bold))
                        for (int i = 0; i < feats.Length; i++)
                        {
                            int y = S(150) + i * S(25);
                            TextRenderer.DrawText(g, "✓", fc, new Point(S(30), y), th.Accent, fl);
                            TextRenderer.DrawText(g, L.T(feats[i]), fx, new Point(S(56), y), th.Fg, fl);
                        }
                    int fy = S(480 - 24 - 32) + S(2); int x = S(30); var rowFl = fl | TextFormatFlags.VerticalCenter; int rh = S(28);
                    using (var fm = new Font("Segoe UI", 11f * k / sc))
                    using (var fh = new Font("Segoe UI Symbol", 12f * k / sc))
                    using (var fb = new Font("Segoe UI", 11f * k / sc, FontStyle.Bold | (hover ? FontStyle.Underline : FontStyle.Regular)))
                    {
                        Action<string, Font, Color> put = delegate (string t, Font ff, Color c)
                        {
                            int w = TextRenderer.MeasureText(g, t, ff, new Size(999, 99), TextFormatFlags.NoPadding).Width;
                            TextRenderer.DrawText(g, t, ff, new Rectangle(x, fy, w + 2, rh), c, rowFl); x += w + S(5);
                        };
                        put("Made with", fm, th.Fg); put("♥", fh, Color.FromArgb(228, 52, 80)); put("by", fm, th.Fg);
                        int lw = TextRenderer.MeasureText(g, "DSK", fb, new Size(999, 99), TextFormatFlags.NoPadding).Width; link = new Rectangle(x, fy, lw, rh);
                        put("DSK", fb, th.Accent);
                    }
                };
                cv.MouseMove += delegate (object s, MouseEventArgs e) { bool h = link.Contains(e.Location); if (h != hover) { hover = h; cv.Cursor = h ? Cursors.Hand : Cursors.Default; cv.Invalidate(); } };
                cv.MouseClick += delegate (object s, MouseEventArgs e) { if (link.Contains(e.Location)) try { Process.Start(url); } catch { } };
                f.Shown += delegate { Native.DarkTitle(f, th.Dark); };
                f.ShowDialog(owner);
            }
        }

        static TextFormatFlags TextRenderFlags() { return TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | TextFormatFlags.Left; }
    }
}