// 231 문장 즐겨찾기 — 자주 쓰는 문장을 눌러서 복사하고 바로 닫히는 작은 프로그램
// 제작자: Lee Sang Il
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text;
using System.Windows.Forms;

[assembly: AssemblyTitle("231 문장 즐겨찾기")]
[assembly: AssemblyProduct("231 문장 즐겨찾기")]
[assembly: AssemblyDescription("자주 쓰는 문장을 눌러서 복사하는 프로그램")]
[assembly: AssemblyCompany("Lee Sang Il")]
[assembly: AssemblyCopyright("Copyright (c) 2026 Lee Sang Il")]
[assembly: AssemblyVersion("1.0.1.0")]
[assembly: AssemblyFileVersion("1.0.1.0")]

namespace Phrase231
{
    // ---------------- 데이터 ----------------
    [DataContract]
    public class Phrase
    {
        [DataMember(Name = "label")] public string Label = "";
        [DataMember(Name = "text")] public string Text = "";
        public Phrase() { }
        public Phrase(string l, string t) { Label = l; Text = t; }
    }

    public static class Store
    {
        public const int Max = 30;
        public static readonly string Dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "231 문장 즐겨찾기");
        public static readonly string FilePath = Path.Combine(Dir, "phrases.json");

        public static List<Phrase> Load()
        {
            try
            {
                if (File.Exists(FilePath))
                {
                    using (var fs = File.OpenRead(FilePath))
                    {
                        var ser = new DataContractJsonSerializer(typeof(List<Phrase>));
                        var list = (List<Phrase>)ser.ReadObject(fs);
                        if (list != null) return list.Take(Max).ToList();
                    }
                }
            }
            catch { }
            return new List<Phrase> {
                new Phrase("번역", "전체 슬라이드 영어로 번역해줘. 양식 및 포멧 유지해줘. PPT 만들 때 표는 단일 표 객체로, 도형 안의 글씨는 분리하지 말고 도형 내부 텍스트로 만들어줘.  문맥에 따라 번역이 제대로 되었는지 한번 더 검증해줘. 번역 후 슬라이드별 화면에 글자 넘어가지 않도록 내용 글자 크기 등 조절해줘. 제목 부분은 가능한 건들지 말아줘.")
            };
        }

        public static void Save(List<Phrase> list)
        {
            Directory.CreateDirectory(Dir);
            var tmp = FilePath + ".tmp";
            using (var fs = File.Create(tmp))
            {
                var ser = new DataContractJsonSerializer(typeof(List<Phrase>));
                ser.WriteObject(fs, list.Take(Max).ToList());
            }
            if (File.Exists(FilePath)) File.Delete(FilePath);
            File.Move(tmp, FilePath);
        }
    }

    // ---------------- 모양 ----------------
    public static class UI
    {
        public static float Scale = 1f;
        public static int P(double v) { return (int)Math.Round(v * Scale); }

        public static readonly Color Navy = C("#1B2232"), Navy2 = C("#252E41"), NavyLine = C("#343E54");
        public static readonly Color Canvas = C("#EDF0F4"), Surface = Color.White, Line = C("#DCE1E8"), LineSoft = C("#E9EDF2");
        public static readonly Color Ink = C("#1B2232"), Ink2 = C("#4E5768"), Ink3 = C("#8A93A3");
        public static readonly Color Muted = C("#8F9AB0"), Amber = C("#FFB547"), AmberDeep = C("#F09A1E");
        public static readonly Color Hover = C("#F3F6FA"), Ok = C("#1E9E66"), OkSoft = C("#E6F5EC"), Bad = C("#D64545");

        public static Color C(string hex) { return ColorTranslator.FromHtml(hex); }

        static string family;
        public static string Family
        {
            get
            {
                if (family != null) return family;
                var names = new[] { "Pretendard", "Malgun Gothic", "맑은 고딕", "Noto Sans CJK KR", "Segoe UI" };
                using (var col = new System.Drawing.Text.InstalledFontCollection())
                {
                    var have = new HashSet<string>(col.Families.Select(f => f.Name));
                    family = names.FirstOrDefault(have.Contains) ?? SystemFonts.MessageBoxFont.FontFamily.Name;
                }
                return family;
            }
        }
        public static Font F(float pt, FontStyle st = FontStyle.Regular) { return new Font(Family, pt, st, GraphicsUnit.Point); }

        public static GraphicsPath Round(RectangleF r, float rad)
        {
            var p = new GraphicsPath();
            float d = rad * 2;
            if (d <= 0) { p.AddRectangle(r); return p; }
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        public static void Text(Graphics g, string s, Font f, Color c, Rectangle r, TextFormatFlags extra = 0)
        {
            TextRenderer.DrawText(g, s, f, r, c, TextFormatFlags.NoPrefix | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine | extra);
        }

        public static Icon AppIcon()
        {
            try
            {
                using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("app.ico"))
                    if (s != null) return new Icon(s);
            }
            catch { }
            return null;
        }
    }

    static class Native
    {
        [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
        [DllImport("user32.dll")] public static extern bool ReleaseCapture();
        [DllImport("user32.dll")] public static extern IntPtr SendMessage(IntPtr h, int msg, IntPtr w, IntPtr l);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern IntPtr SendMessage(IntPtr h, int msg, IntPtr w, string l);
        [DllImport("dwmapi.dll")] public static extern int DwmSetWindowAttribute(IntPtr h, int attr, ref int val, int size);

        public static void DragWindow(Form f)
        {
            try { ReleaseCapture(); SendMessage(f.Handle, 0xA1, (IntPtr)2, IntPtr.Zero); } catch { }
        }
        public static void Cue(TextBox t, string text)
        {
            try { SendMessage(t.Handle, 0x1501, (IntPtr)1, text); } catch { }
        }
        public static void RoundCorners(Form f)
        {
            try { int v = 2; DwmSetWindowAttribute(f.Handle, 33, ref v, 4); } catch { }
        }
    }

    // ---------------- 납작한 버튼 ----------------
    public class FlatBtn : Control
    {
        public enum Kind { Ghost, Primary, Dark, Danger, OnNavy }
        public Kind Style = Kind.Ghost;
        bool hover, down;
        public FlatBtn(string text, Kind k)
        {
            Text = text; Style = k; Cursor = Cursors.Hand;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
            Font = UI.F(9.5f, FontStyle.Bold);
            BackColor = Color.Transparent;
        }
        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; down = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { down = true; Invalidate(); base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { down = false; Invalidate(); base.OnMouseUp(e); }
        protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias;
            Color bg = Color.Transparent, fg = UI.Ink2, border = Color.Transparent;
            switch (Style)
            {
                case Kind.Primary: bg = hover ? UI.C("#FFC266") : UI.Amber; fg = UI.Navy; break;
                case Kind.Dark: bg = hover ? UI.C("#2A3348") : UI.Navy; fg = Color.White; break;
                case Kind.Danger: bg = hover ? UI.C("#FDEEEE") : Color.Transparent; fg = UI.Bad; break;
                case Kind.OnNavy: bg = hover ? UI.Navy2 : Color.Transparent; fg = hover ? Color.White : UI.C("#C9D1DE"); break;
                default: bg = hover ? UI.LineSoft : Color.Transparent; fg = hover ? UI.Ink : UI.Ink2; border = UI.Line; break;
            }
            if (!Enabled) { fg = Color.FromArgb(110, fg); if (Style == Kind.Primary) bg = UI.LineSoft; }
            var r = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
            using (var p = UI.Round(r, UI.P(8)))
            {
                if (bg.A > 0) using (var b = new SolidBrush(down ? ControlPaint.Dark(bg, 0.02f) : bg)) g.FillPath(b, p);
                if (border.A > 0) using (var pen = new Pen(border)) g.DrawPath(pen, p);
            }
            TextRenderer.DrawText(g, Text, Font, ClientRectangle, fg, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
        }
    }

    // ---------------- 문장 목록 ----------------
    public class PhraseList : Control
    {
        public List<Phrase> All = new List<Phrase>();
        public List<int> View = new List<int>();   // All의 인덱스
        public int Selected = 0;
        public event Action<int> Picked;
        int hover = -1, scroll = 0, flash = -1;
        bool dragThumb; int dragStartY, dragStartScroll;
        Font fLabel = UI.F(10.5f, FontStyle.Bold), fText = UI.F(9f), fNum = UI.F(8.5f, FontStyle.Bold), fFlash = UI.F(10.5f, FontStyle.Bold);

        int RowH { get { return UI.P(60); } }
        int Gap { get { return UI.P(6); } }
        int Pad { get { return UI.P(12); } }
        int ContentH { get { return View.Count == 0 ? 0 : Pad * 2 + View.Count * RowH + (View.Count - 1) * Gap; } }
        int MaxScroll { get { return Math.Max(0, ContentH - Height); } }

        public PhraseList()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
            BackColor = UI.Canvas;
        }

        public void SetFilter(string q)
        {
            q = (q ?? "").Trim().ToLowerInvariant();
            View = Enumerable.Range(0, All.Count).Where(i => q == "" || All[i].Label.ToLowerInvariant().Contains(q) || All[i].Text.ToLowerInvariant().Contains(q)).ToList();
            Selected = View.Count > 0 ? 0 : -1;
            scroll = 0; hover = -1; Invalidate();
        }

        Rectangle RowRect(int vi) { return new Rectangle(Pad, Pad + vi * (RowH + Gap) - scroll, Width - Pad * 2 - UI.P(6), RowH); }
        int RowAt(Point pt) { for (int i = 0; i < View.Count; i++) if (RowRect(i).Contains(pt)) return i; return -1; }

        public void MoveSel(int d)
        {
            if (View.Count == 0) return;
            Selected = Math.Max(0, Math.Min(View.Count - 1, (Selected < 0 ? 0 : Selected) + d));
            var r = RowRect(Selected);
            if (r.Top < 0) scroll += r.Top - Pad; else if (r.Bottom > Height) scroll += r.Bottom - Height + Pad;
            scroll = Math.Max(0, Math.Min(MaxScroll, scroll));
            Invalidate();
        }
        public void PickSelected() { if (Selected >= 0 && Selected < View.Count) Pick(Selected); }
        public void Pick(int vi) { flash = vi; Invalidate(); Update(); if (Picked != null) Picked(View[vi]); }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (dragThumb)
            {
                int track = Height - UI.P(8); int thumb = Math.Max(UI.P(30), track * Height / Math.Max(1, ContentH));
                int dy = e.Y - dragStartY;
                scroll = Math.Max(0, Math.Min(MaxScroll, dragStartScroll + dy * MaxScroll / Math.Max(1, track - thumb)));
                Invalidate(); return;
            }
            int h = RowAt(e.Location);
            if (h != hover) { hover = h; Cursor = h >= 0 ? Cursors.Hand : Cursors.Default; Invalidate(); }
            base.OnMouseMove(e);
        }
        protected override void OnMouseLeave(EventArgs e) { hover = -1; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (MaxScroll > 0 && e.X > Width - UI.P(12)) { dragThumb = true; dragStartY = e.Y; dragStartScroll = scroll; return; }
            base.OnMouseDown(e);
        }
        protected override void OnMouseUp(MouseEventArgs e)
        {
            if (dragThumb) { dragThumb = false; return; }
            if (e.Button == MouseButtons.Left) { int i = RowAt(e.Location); if (i >= 0) Pick(i); }
            base.OnMouseUp(e);
        }
        protected override void OnMouseWheel(MouseEventArgs e)
        {
            scroll = Math.Max(0, Math.Min(MaxScroll, scroll - e.Delta * RowH / 120));
            Invalidate(); base.OnMouseWheel(e);
        }
        protected override void OnResize(EventArgs e) { scroll = Math.Max(0, Math.Min(MaxScroll, scroll)); base.OnResize(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(BackColor);
            for (int i = 0; i < View.Count; i++)
            {
                var r = RowRect(i);
                if (r.Bottom < 0 || r.Top > Height) continue;
                var p = All[View[i]];
                bool hov = i == hover, sel = i == Selected, fl = i == flash;
                Color bg = fl ? UI.OkSoft : hov ? UI.Hover : UI.Surface;
                Color border = fl ? UI.Ok : sel ? UI.AmberDeep : hov ? UI.C("#C9D3E0") : UI.Line;
                using (var path = UI.Round(new RectangleF(r.X + 0.5f, r.Y + 0.5f, r.Width - 1, r.Height - 1), UI.P(10)))
                {
                    using (var b = new SolidBrush(bg)) g.FillPath(b, path);
                    using (var pen = new Pen(border, sel || fl ? UI.P(1.6) : 1f)) g.DrawPath(pen, path);
                }
                // 번호
                var nr = new Rectangle(r.X + UI.P(12), r.Y + (r.Height - UI.P(26)) / 2, UI.P(26), UI.P(26));
                using (var np = UI.Round(nr, UI.P(7)))
                using (var nb = new SolidBrush(fl ? UI.Ok : sel ? UI.Navy : UI.LineSoft)) g.FillPath(nb, np);
                int num = View[i] + 1;
                TextRenderer.DrawText(g, num.ToString(), fNum, nr, fl || sel ? Color.White : UI.Ink3, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                int tx = nr.Right + UI.P(12), tw = r.Right - tx - UI.P(14);
                g.SetClip(new Rectangle(r.X, r.Y, r.Width - UI.P(10), r.Height));
                if (fl)
                {
                    UI.Text(g, "✓ 복사했어요", fFlash, UI.Ok, new Rectangle(tx, r.Y, tw, r.Height));
                    g.ResetClip();
                    continue;
                }
                UI.Text(g, p.Label, fLabel, UI.Ink, new Rectangle(tx, r.Y + UI.P(9), tw, UI.P(22)));
                string pv = (p.Text ?? "").Replace("\r", " ").Replace("\n", " ");
                UI.Text(g, pv, fText, UI.Ink3, new Rectangle(tx, r.Y + UI.P(31), tw, UI.P(20)));
                g.ResetClip();
            }
            // 얇은 스크롤바
            if (MaxScroll > 0)
            {
                int track = Height - UI.P(8);
                int thumb = Math.Max(UI.P(30), track * Height / ContentH);
                int ty = UI.P(4) + (track - thumb) * scroll / MaxScroll;
                using (var tp = UI.Round(new RectangleF(Width - UI.P(8), ty, UI.P(4), thumb), UI.P(2)))
                using (var tb = new SolidBrush(UI.C("#C5CCD6"))) g.FillPath(tb, tp);
            }
        }
    }

    // ---------------- 메인 창 ----------------
    public class MainForm : Form
    {
        List<Phrase> data;
        PhraseList list = new PhraseList();
        TextBox search = new TextBox();
        Panel searchBox = new Panel();
        FlatBtn btnEdit, btnClose, btnAddEmpty;
        Label empty = new Label();
        Font fTitle = UI.F(12f, FontStyle.Bold), fSub = UI.F(8.5f), fFoot = UI.F(8.5f);
        int HeaderH { get { return UI.P(64); } }
        int FootH { get { return UI.P(34); } }
        bool closing, hasItems;

        public MainForm()
        {
            Text = "231 문장 즐겨찾기";
            Icon = UI.AppIcon();
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            BackColor = UI.Canvas;
            ClientSize = new Size(UI.P(440), UI.P(600));
            MinimumSize = new Size(UI.P(360), UI.P(380));
            KeyPreview = true;
            DoubleBuffered = true;
            ShowInTaskbar = true;

            btnClose = new FlatBtn("✕", FlatBtn.Kind.OnNavy) { Size = new Size(UI.P(34), UI.P(34)), Font = UI.F(11f) };
            btnClose.Click += (s, e) => Close();
            btnEdit = new FlatBtn("편집", FlatBtn.Kind.OnNavy) { Size = new Size(UI.P(56), UI.P(34)) };
            btnEdit.Click += (s, e) => OpenEditor();
            Controls.Add(btnClose); Controls.Add(btnEdit);

            searchBox.BackColor = UI.Surface;
            searchBox.Paint += PaintSearchBox;
            search.BorderStyle = BorderStyle.None;
            search.Font = UI.F(10.5f);
            search.ForeColor = UI.Ink;
            search.BackColor = UI.Surface;
            search.TextChanged += (s, e) => list.SetFilter(search.Text);
            search.Enter += (s, e) => searchBox.Invalidate();
            search.Leave += (s, e) => searchBox.Invalidate();
            searchBox.Controls.Add(search);
            searchBox.Click += (s, e) => search.Focus();
            Controls.Add(searchBox);

            list.Picked += CopyAndExit;
            Controls.Add(list);

            empty.Text = "아직 등록된 문장이 없어요.\n자주 쓰는 문장을 등록해 보세요.";
            empty.TextAlign = ContentAlignment.MiddleCenter;
            empty.Font = UI.F(10f); empty.ForeColor = UI.Ink3; empty.BackColor = UI.Canvas;
            Controls.Add(empty);
            btnAddEmpty = new FlatBtn("+ 문장 등록하기", FlatBtn.Kind.Dark) { Size = new Size(UI.P(150), UI.P(38)) };
            btnAddEmpty.Click += (s, e) => OpenEditor();
            Controls.Add(btnAddEmpty);
            btnAddEmpty.BringToFront();

            Reload();
            PlaceNearCursor();
        }

        protected override CreateParams CreateParams
        {
            get { var cp = base.CreateParams; cp.ClassStyle |= 0x20000; /* 그림자 */ return cp; }
        }
        protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); Native.RoundCorners(this); Native.Cue(search, "검색  ·  번호(1~9)나 Enter로 바로 복사"); }
        protected override void OnShown(EventArgs e) { base.OnShown(e); Activate(); search.Focus(); }

        void PlaceNearCursor()
        {
            var cur = Cursor.Position;
            var wa = Screen.FromPoint(cur).WorkingArea;
            int x = cur.X - Width / 2, y = cur.Y - UI.P(40);
            x = Math.Max(wa.Left + 8, Math.Min(wa.Right - Width - 8, x));
            y = Math.Max(wa.Top + 8, Math.Min(wa.Bottom - Height - 8, y));
            Location = new Point(x, y);
        }

        void Reload()
        {
            data = Store.Load();
            list.All = data;
            list.SetFilter(search.Text);
            bool none = data.Count == 0; hasItems = !none;
            empty.Visible = btnAddEmpty.Visible = none;
            list.Visible = !none;
            searchBox.Visible = !none;
            LayoutAll(); Invalidate();
        }

        protected override void OnResize(EventArgs e) { base.OnResize(e); LayoutAll(); Invalidate(); }

        void LayoutAll()
        {
            if (btnClose == null) return;
            int W = ClientSize.Width, H = ClientSize.Height;
            btnClose.Location = new Point(W - UI.P(12) - btnClose.Width, (HeaderH - btnClose.Height) / 2);
            btnEdit.Location = new Point(btnClose.Left - UI.P(4) - btnEdit.Width, btnClose.Top);
            searchBox.Bounds = new Rectangle(UI.P(12), HeaderH + UI.P(12), W - UI.P(24), UI.P(40));
            int sh = search.PreferredHeight;
            search.Bounds = new Rectangle(UI.P(38), (searchBox.Height - sh) / 2, searchBox.Width - UI.P(50), sh);
            int top = hasItems ? searchBox.Bottom + UI.P(2) : HeaderH;
            list.Bounds = new Rectangle(0, top, W, H - top - FootH);
            empty.Bounds = new Rectangle(0, HeaderH + UI.P(60), W, UI.P(70));
            btnAddEmpty.Location = new Point((W - btnAddEmpty.Width) / 2, empty.Bottom + UI.P(10));
        }

        void PaintSearchBox(object s, PaintEventArgs e)
        {
            var g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(UI.Canvas);
            var r = new RectangleF(0.5f, 0.5f, searchBox.Width - 1, searchBox.Height - 1);
            using (var p = UI.Round(r, UI.P(10)))
            {
                using (var b = new SolidBrush(UI.Surface)) g.FillPath(b, p);
                using (var pen = new Pen(search.Focused ? UI.AmberDeep : UI.Line, search.Focused ? UI.P(1.5) : 1f)) g.DrawPath(pen, p);
            }
            // 돋보기
            float cx = UI.P(19), cy = searchBox.Height / 2f - UI.P(1), rr = UI.P(5.5);
            using (var pen = new Pen(UI.Ink3, UI.P(1.7))) { g.DrawEllipse(pen, cx - rr, cy - rr, rr * 2, rr * 2); g.DrawLine(pen, cx + rr * 0.7f, cy + rr * 0.7f, cx + rr * 1.6f, cy + rr * 1.6f); }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias;
            int W = ClientSize.Width, H = ClientSize.Height;
            using (var b = new SolidBrush(UI.Navy)) g.FillRectangle(b, 0, 0, W, HeaderH);
            // 로고
            var lr = new Rectangle(UI.P(16), (HeaderH - UI.P(34)) / 2, UI.P(34), UI.P(34));
            using (var p = UI.Round(lr, UI.P(9))) using (var bb = new SolidBrush(UI.Amber)) g.FillPath(bb, p);
            DrawStar(g, lr.X + lr.Width / 2f, lr.Y + lr.Height / 2f, UI.P(11), UI.P(4.6f), UI.Navy);
            int tx = lr.Right + UI.P(12);
            UI.Text(g, "231 문장 즐겨찾기", fTitle, Color.White, new Rectangle(tx, UI.P(11), UI.P(220), UI.P(24)));
            UI.Text(g, "누르면 문장이 복사되고 창이 닫혀요", fSub, UI.Muted, new Rectangle(tx, UI.P(34), UI.P(240), UI.P(18)));
            // 아래쪽
            var fr = new Rectangle(0, H - FootH, W, FootH);
            using (var b = new SolidBrush(UI.Canvas)) g.FillRectangle(b, fr);
            using (var pen = new Pen(UI.Line)) g.DrawLine(pen, 0, fr.Top, W, fr.Top);
            UI.Text(g, string.Format("{0} / {1}개", data.Count, Store.Max), fFoot, UI.Ink3, new Rectangle(UI.P(16), fr.Top, UI.P(120), FootH));
            UI.Text(g, "제작자 Lee Sang Il", fFoot, UI.Ink3, new Rectangle(W - UI.P(176), fr.Top, UI.P(160), FootH), TextFormatFlags.Right);
            using (var pen = new Pen(UI.C("#C3CAD5"))) g.DrawRectangle(pen, 0, 0, W - 1, H - 1);
        }

        public static void DrawStar(Graphics g, float cx, float cy, float R, float r, Color c)
        {
            var pts = new PointF[10];
            for (int i = 0; i < 10; i++)
            {
                double a = -Math.PI / 2 + i * Math.PI / 5; float rad = i % 2 == 0 ? R : r;
                pts[i] = new PointF(cx + (float)(rad * Math.Cos(a)), cy + (float)(rad * Math.Sin(a)));
            }
            using (var b = new SolidBrush(c)) g.FillPolygon(b, pts);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left && e.Y < HeaderH) Native.DragWindow(this);
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys key)
        {
            if (key == Keys.Escape) { Close(); return true; }
            if (key == Keys.Down) { list.MoveSel(1); return true; }
            if (key == Keys.Up) { list.MoveSel(-1); return true; }
            if (key == Keys.PageDown) { list.MoveSel(6); return true; }
            if (key == Keys.PageUp) { list.MoveSel(-6); return true; }
            if (key == Keys.Enter) { list.PickSelected(); return true; }
            if (key == (Keys.Control | Keys.E)) { OpenEditor(); return true; }
            if (search.Text.Length == 0 && ((key >= Keys.D1 && key <= Keys.D9) || (key >= Keys.NumPad1 && key <= Keys.NumPad9)))
            {
                int n = key >= Keys.NumPad1 ? key - Keys.NumPad1 : key - Keys.D1;
                if (n < data.Count) { list.Selected = list.View.IndexOf(n); if (list.Selected >= 0) list.Pick(list.Selected); }
                return true;
            }
            return base.ProcessCmdKey(ref msg, key);
        }

        void CopyAndExit(int index)
        {
            if (closing) return;
            var text = data[index].Text ?? "";
            bool ok = false;
            for (int i = 0; i < 6 && !ok; i++)
            {
                try { Clipboard.SetDataObject(text, true, 3, 80); ok = true; }
                catch { System.Threading.Thread.Sleep(80); }
            }
            if (!ok) { MessageBox.Show(this, "클립보드에 복사하지 못했어요. 다시 눌러 주세요.", "231 문장 즐겨찾기", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
            closing = true;
            var t = new Timer { Interval = 380 };
            t.Tick += (s, e) => { t.Stop(); Close(); };
            t.Start();
        }

        void OpenEditor()
        {
            using (var ed = new EditForm(Store.Load()))
            {
                ed.StartPosition = FormStartPosition.Manual;
                var wa = Screen.FromControl(this).WorkingArea;
                ed.Location = new Point(Math.Max(wa.Left, Math.Min(wa.Right - ed.Width, Left + (Width - ed.Width) / 2)), Math.Max(wa.Top, Math.Min(wa.Bottom - ed.Height, Top + UI.P(30))));
                if (ed.ShowDialog(this) == DialogResult.OK) { search.Text = ""; Reload(); }
            }
            search.Focus();
        }
    }

    // ---------------- 편집 창 ----------------
    public class EditForm : Form
    {
        List<Phrase> work;
        ListBox lb = new ListBox();
        TextBox tLabel = new TextBox(), tText = new TextBox();
        Label lLabel = new Label(), lText = new Label(), lCount = new Label(), lHint = new Label();
        FlatBtn bAdd, bDel, bUp, bDown, bSave, bCancel;
        int cur = -1; bool loading;
        Font fItem = UI.F(9.5f, FontStyle.Bold), fNum = UI.F(8f, FontStyle.Bold);

        public EditForm(List<Phrase> source)
        {
            work = source.Select(p => new Phrase(p.Label, p.Text)).ToList();
            Text = "문장 편집 — 231 문장 즐겨찾기";
            Icon = UI.AppIcon();
            FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = false; MinimizeBox = false;
            ShowInTaskbar = false;
            BackColor = UI.Canvas;
            ClientSize = new Size(UI.P(780), UI.P(540));
            Font = UI.F(9.5f);
            KeyPreview = true;

            lb.DrawMode = DrawMode.OwnerDrawFixed; lb.ItemHeight = UI.P(40); lb.BorderStyle = BorderStyle.None;
            lb.BackColor = UI.Surface; lb.IntegralHeight = false;
            lb.DrawItem += DrawItem;
            lb.SelectedIndexChanged += (s, e) => Select(lb.SelectedIndex);
            Controls.Add(lb);

            bAdd = new FlatBtn("+ 추가", FlatBtn.Kind.Dark);
            bDel = new FlatBtn("삭제", FlatBtn.Kind.Danger);
            bUp = new FlatBtn("▲", FlatBtn.Kind.Ghost); bDown = new FlatBtn("▼", FlatBtn.Kind.Ghost);
            bSave = new FlatBtn("저장", FlatBtn.Kind.Primary); bCancel = new FlatBtn("취소", FlatBtn.Kind.Ghost);
            bAdd.Click += (s, e) => Add(); bDel.Click += (s, e) => Del();
            bUp.Click += (s, e) => MoveItem(-1); bDown.Click += (s, e) => MoveItem(1);
            bSave.Click += (s, e) => DoSave(); bCancel.Click += (s, e) => { DialogResult = DialogResult.Cancel; Close(); };
            foreach (var b in new[] { bAdd, bDel, bUp, bDown, bSave, bCancel }) Controls.Add(b);

            lLabel.Text = "목록에 보이는 이름"; lText.Text = "누르면 복사될 문장";
            foreach (var l in new[] { lLabel, lText }) { l.Font = UI.F(9.5f, FontStyle.Bold); l.ForeColor = UI.Ink; l.BackColor = UI.Canvas; Controls.Add(l); }
            lCount.ForeColor = UI.Ink3; lCount.BackColor = UI.Canvas; lCount.TextAlign = ContentAlignment.MiddleLeft; Controls.Add(lCount);
            lHint.Text = "이름은 조금 길게 써도 돼요 (예: 번역 – PPT 전체 영어로)"; lHint.ForeColor = UI.Ink3; lHint.BackColor = UI.Canvas; lHint.Font = UI.F(8.5f); Controls.Add(lHint);

            tLabel.Font = UI.F(10.5f); tLabel.MaxLength = 60;
            tText.Font = UI.F(10f); tText.Multiline = true; tText.ScrollBars = ScrollBars.Vertical; tText.AcceptsReturn = true; tText.WordWrap = true;
            foreach (var t in new[] { tLabel, tText }) { t.BorderStyle = BorderStyle.FixedSingle; t.ForeColor = UI.Ink; Controls.Add(t); }
            tLabel.TextChanged += (s, e) => { if (!loading && cur >= 0) { work[cur].Label = tLabel.Text; lb.Invalidate(); } };
            tText.TextChanged += (s, e) => { if (!loading && cur >= 0) { work[cur].Text = tText.Text; lb.Invalidate(); } };

            LayoutAll();
            Refill(work.Count > 0 ? 0 : -1);
        }

        protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); Native.Cue(tLabel, "예: 번역 – PPT 전체 영어로"); }

        void LayoutAll()
        {
            int W = ClientSize.Width, H = ClientSize.Height, m = UI.P(16);
            int leftW = UI.P(270);
            lb.Bounds = new Rectangle(m, m, leftW, H - m * 2 - UI.P(46));
            int by = lb.Bottom + UI.P(10), bh = UI.P(36);
            bAdd.Bounds = new Rectangle(m, by, UI.P(88), bh);
            bDel.Bounds = new Rectangle(bAdd.Right + UI.P(6), by, UI.P(62), bh);
            bDown.Bounds = new Rectangle(m + leftW - UI.P(38), by, UI.P(38), bh);
            bUp.Bounds = new Rectangle(bDown.Left - UI.P(42), by, UI.P(38), bh);
            int rx = lb.Right + UI.P(20), rw = W - rx - m;
            lLabel.Bounds = new Rectangle(rx, m, rw, UI.P(22));
            tLabel.Bounds = new Rectangle(rx, lLabel.Bottom + UI.P(4), rw, UI.P(30));
            lHint.Bounds = new Rectangle(rx, tLabel.Bottom + UI.P(4), rw, UI.P(18));
            lText.Bounds = new Rectangle(rx, lHint.Bottom + UI.P(12), rw, UI.P(22));
            tText.Bounds = new Rectangle(rx, lText.Bottom + UI.P(4), rw, H - lText.Bottom - UI.P(4) - m - UI.P(56));
            bSave.Bounds = new Rectangle(W - m - UI.P(96), H - m - UI.P(38), UI.P(96), UI.P(38));
            bCancel.Bounds = new Rectangle(bSave.Left - UI.P(8) - UI.P(80), bSave.Top, UI.P(80), UI.P(38));
            lCount.Bounds = new Rectangle(rx, bSave.Top, UI.P(200), UI.P(38));
        }

        void Refill(int select)
        {
            lb.BeginUpdate(); lb.Items.Clear();
            for (int i = 0; i < work.Count; i++) lb.Items.Add(i);
            lb.EndUpdate();
            lCount.Text = string.Format("{0} / {1}개 등록", work.Count, Store.Max);
            bAdd.Enabled = work.Count < Store.Max;
            if (select >= 0 && select < work.Count) lb.SelectedIndex = select; else Select(-1);
        }

        void Select(int i)
        {
            cur = i; loading = true;
            bool on = i >= 0 && i < work.Count;
            tLabel.Enabled = tText.Enabled = bDel.Enabled = on;
            bUp.Enabled = on && i > 0; bDown.Enabled = on && i < work.Count - 1;
            tLabel.Text = on ? work[i].Label : ""; tText.Text = on ? work[i].Text : "";
            loading = false;
        }

        void DrawItem(object s, DrawItemEventArgs e)
        {
            if (e.Index < 0) return;
            var g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias;
            bool sel = (e.State & DrawItemState.Selected) != 0;
            using (var b = new SolidBrush(UI.Surface)) g.FillRectangle(b, e.Bounds);
            var r = new Rectangle(e.Bounds.X + UI.P(4), e.Bounds.Y + UI.P(3), e.Bounds.Width - UI.P(8), e.Bounds.Height - UI.P(6));
            if (sel) using (var p = UI.Round(r, UI.P(8))) using (var b = new SolidBrush(UI.C("#FFF3DC"))) g.FillPath(b, p);
            var nr = new Rectangle(r.X + UI.P(8), r.Y + (r.Height - UI.P(22)) / 2, UI.P(22), UI.P(22));
            using (var p = UI.Round(nr, UI.P(6))) using (var b = new SolidBrush(sel ? UI.Navy : UI.LineSoft)) g.FillPath(b, p);
            TextRenderer.DrawText(g, (e.Index + 1).ToString(), fNum, nr, sel ? Color.White : UI.Ink3, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            var ph = work[e.Index];
            string name = string.IsNullOrWhiteSpace(ph.Label) ? "(이름 없음)" : ph.Label;
            UI.Text(g, name, fItem, string.IsNullOrWhiteSpace(ph.Label) ? UI.Ink3 : UI.Ink, new Rectangle(nr.Right + UI.P(10), r.Y, r.Right - nr.Right - UI.P(14), r.Height));
        }

        void Add()
        {
            if (work.Count >= Store.Max) { MessageBox.Show(this, "문장은 최대 30개까지 등록할 수 있어요.", Text); return; }
            work.Add(new Phrase("", ""));
            Refill(work.Count - 1);
            tLabel.Focus();
        }
        void Del()
        {
            if (cur < 0) return;
            work.RemoveAt(cur);
            Refill(Math.Min(cur, work.Count - 1));
        }
        void MoveItem(int d)
        {
            int j = cur + d; if (cur < 0 || j < 0 || j >= work.Count) return;
            var t = work[cur]; work[cur] = work[j]; work[j] = t;
            Refill(j);
        }
        void DoSave()
        {
            var clean = new List<Phrase>();
            for (int i = 0; i < work.Count; i++)
            {
                var l = (work[i].Label ?? "").Trim(); var t = (work[i].Text ?? "").Trim();
                if (l == "" && t == "") continue;
                if (t == "") { lb.SelectedIndex = i; tText.Focus(); MessageBox.Show(this, "\"" + l + "\"의 복사될 문장을 입력해 주세요.", Text); return; }
                if (l == "") l = t.Length > 24 ? t.Substring(0, 24) + "…" : t;
                clean.Add(new Phrase(l, work[i].Text.TrimEnd(new char[0])));
            }
            try { Store.Save(clean); }
            catch (Exception ex) { MessageBox.Show(this, "저장하지 못했어요: " + ex.Message, Text); return; }
            DialogResult = DialogResult.OK; Close();
        }
        protected override bool ProcessCmdKey(ref Message msg, Keys key)
        {
            if (key == Keys.Escape) { DialogResult = DialogResult.Cancel; Close(); return true; }
            if (key == (Keys.Control | Keys.S)) { DoSave(); return true; }
            return base.ProcessCmdKey(ref msg, key);
        }
    }

    static class Program
    {
        [STAThread]
        static void Main(string[] args)
        {
            try { Native.SetProcessDPIAware(); } catch { }
            try { using (var g = Graphics.FromHwnd(IntPtr.Zero)) UI.Scale = Math.Max(1f, g.DpiX / 96f); } catch { }
            var sc = Environment.GetEnvironmentVariable("PHRASE231_SCALE");
            float fs; if (sc != null && float.TryParse(sc, out fs)) UI.Scale = fs;
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());
        }
    }
}
