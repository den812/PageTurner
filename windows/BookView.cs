// The open book, the same as src/it/pageturner/BookView.java: two flat pages side by side for reading, or a book on a table with a fold, whose page is turned by its corner. Copyright (c) 2026 Denis Miroshnikov, MIT License
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace PageTurner
{
    class BookView : FrameworkElement
    {
        public const int Auto = 0, One = 1, Two = 2, Fold = 3, Read = 4;
        public event Action Turned = delegate { }, Middle = delegate { }, Moved = delegate { };

        Pages pages; Paper paper = new Paper(1); int view = Auto, at, asked; bool apart = true, slip;
        double spine, top, cw, ch, gap, dot = 1; bool twice; Rect left, right;      // the place of the book; dot: one dot of the screen
        // the page that is being turned lies between spread "turn" and turn + 1; its corner is at px, py
        int turn = -1, lasts; double px, py, cy, fromX, fromY, toX, lift; bool finger, onward, running; readonly Stopwatch clock = new Stopwatch();
        double zoom = 1, panX, panY, downX, downY, lastX, lastY, gain, pace; bool down, moved, fromRight; int lastTime;

        public BookView() { Focusable = true; FocusVisualStyle = null; ClipToBounds = true; RenderOptions.SetBitmapScalingMode(this, BitmapScalingMode.Linear); SizeChanged += (s, e) => { if (pages != null) Show(pages, e.PreviousSize.Width == 0 ? asked : Page); }; }

        // ---- which pages lie open
        public void Show(Pages p, int page) { pages = p; turn = -1; zoom = 1; panX = panY = 0; asked = page; Place(); at = Math.Max(0, Math.Min(Spreads - 1, SpreadOf(page))); Ask(); InvalidateVisual(); }
        public void Shut() { pages = null; turn = -1; InvalidateVisual(); }
        public int Mode { get { return view != Auto ? view : ActualWidth > ActualHeight ? Read : One; } }
        /// <summary>The pages slide away instead of turning.</summary>
        bool Slips { get { return slip && Mode == Read; } }
        public bool Slip { get { return slip; } set { slip = value; Again(pages == null ? 0 : Page); } }
        /// <summary>Two different pages lie open.</summary>
        public bool Pairs { get { int k = Mode; return k == Two || k == Read; } }
        int Spreads { get { int n = pages.Count; return !Pairs ? n : apart ? n / 2 + 1 : (n + 1) / 2; } }
        int SpreadOf(int page) { return !Pairs ? page : apart ? (page + 1) / 2 : page / 2; }
        /// <summary>The pages of a spread, -1: there is none. In the folded view both halves are the same page.</summary>
        int LeftOf(int s) { int i = !Pairs ? s : apart ? 2 * s - 1 : 2 * s; return s >= 0 && i >= 0 && i < pages.Count && Mode != One ? i : -1; }
        int RightOf(int s) { int i = !Pairs ? s : apart ? 2 * s : 2 * s + 1; return s >= 0 && i >= 0 && i < pages.Count ? i : -1; }
        public int Page { get { int l = LeftOf(at); return l >= 0 ? l : Math.Max(0, RightOf(at)); } }
        public string Where { get { int l = LeftOf(at), r = RightOf(at); return (l >= 0 && r >= 0 && l != r ? (l + 1) + "–" + (r + 1) : "" + (Page + 1)) + " / " + pages.Count; } }
        public int View { get { return view; } set { int p = pages == null ? 0 : Page; view = value; Again(p); } }
        public bool Apart { get { return apart; } set { int p = pages == null ? 0 : Page; apart = value; Again(p); } }
        public int PaperKind { get { return paper.Kind; } set { paper = new Paper(value); Ask(); InvalidateVisual(); } }
        public double Zoom { get { return zoom; } }
        public bool Turning { get { return turn >= 0; } }
        public void GoTo(int page) { turn = -1; at = Math.Max(0, Math.Min(Spreads - 1, SpreadOf(page))); Ask(); InvalidateVisual(); }
        void Again(int page) { if (pages != null) Show(pages, page); }

        double Snap(double v) { return Math.Round(v / dot) * dot; }
        void Place()
        {
            double w = ActualWidth, h = ActualHeight; if (pages == null || w < 1 || h < 1) return; dot = 1 / VisualTreeHelper.GetDpi(this).PixelsPerDip; int k = Mode; twice = k != One; double s = pages.Shape[pages.Count > 1 ? 1 : 0]; if (k == Fold) s /= 2;
            bool flat = k == Read; gap = Slips ? Snap(Math.Max(4, w * .008)) : 0; double room = flat ? w * .994 - gap : w * .965, tall = h * (flat ? .99 : .955);
            ch = Math.Min(tall, room / (twice ? 2 * s : s)); cw = Snap(ch * s); ch = Snap(ch); top = Snap((h - ch) / 2); spine = Snap(twice ? w / 2 : (w - cw) / 2); double half = Snap(gap / 2); left = new Rect(spine - half - cw, top, cw, ch); right = new Rect(spine + half, top, cw, ch); table = null;
        }

        void Ask()
        {
            if (pages == null || cw == 0) return; asked = Page; double big = zoom > 1.3 ? Math.Min(2.2, zoom) : 1; int[] order = big > 1 ? new[] { RightOf(at), LeftOf(at) } : new[] { RightOf(at), LeftOf(at), LeftOf(at + 1), RightOf(at + 1), LeftOf(at - 1), RightOf(at - 1), LeftOf(at + 2), RightOf(at + 2) };
            pages.Want(order, Math.Min(3600, (int)Math.Round(cw / dot * (Mode == Fold ? 2 : 1) * big)), (int)Math.Round(ch / dot * big), paper, Mode != Read); Moved();
        }
        /// <summary>A page is drawn; comes from another thread.</summary>
        public void Ready() { Dispatcher.BeginInvoke(new Action(InvalidateVisual)); }

        // ---- turning
        /// <summary>One page on or back, from a key or a click at the edge.</summary>
        public void Step(int by)
        {
            if (pages == null || cw == 0) return; bool quick = Turning; if (quick) Settle(); int s = by > 0 ? at : at - 1; if (s < 0 || s + 1 >= Spreads) { InvalidateVisual(); return; }
            if (zoom > 1) ZoomTo(1, 0, 0); turn = s; cy = top + ch; finger = false; Run(by > 0 ? spine + cw - 1 : spine - cw, cy, by > 0, Slips ? (quick ? 160 : 300) : quick ? 330 : 780); Turned();
        }
        void Run(double x, double y, bool on, int ms)
        {
            px = fromX = x; py = fromY = y; onward = on; toX = on ? spine - cw : spine + cw; double way = Math.Abs(toX - fromX) / (2 * cw); lift = way * ch * .16 * (cy > top + ch / 2 ? -1 : 1); lasts = Math.Max(160, (int)(ms * Math.Sqrt(way))); clock.Restart(); finger = false;
            if (!running) { running = true; CompositionTarget.Rendering += Tick; }
        }
        void Settle() { if (turn < 0) return; at = onward ? turn + 1 : turn; turn = -1; Ask(); }
        void Tick(object sender, EventArgs e)
        {
            if (turn < 0 || finger) { running = false; CompositionTarget.Rendering -= Tick; return; }
            double t = Math.Min(1, clock.Elapsed.TotalMilliseconds / lasts), k = t < .5 ? 2 * t * t : 1 - 2 * (1 - t) * (1 - t); px = fromX + (toX - fromX) * k; py = fromY + (cy - fromY) * k + Math.Sin(Math.PI * k) * lift; if (t >= 1) Settle(); InvalidateVisual();
        }
        /// <summary>Paper does not stretch: the corner stays within reach of both ends of the fold in the middle.</summary>
        void Hold() { for (int i = 0; i < 3; i++) { double oy = cy > top + ch / 2 ? top : top + ch; Near(spine, cy, cw); Near(spine, oy, Math.Sqrt(cw * cw + ch * ch)); } }
        void Near(double x, double y, double r) { double dx = px - x, dy = py - y, d = Math.Sqrt(dx * dx + dy * dy); if (d > r) { px = x + dx / d * r; py = y + dy / d * r; } }

        // ---- drawing
        static readonly Dictionary<uint, Brush> plain = new Dictionary<uint, Brush>(); Brush table;
        static Color Of(uint c) { return Color.FromArgb((byte)(c >> 24), (byte)(c >> 16), (byte)(c >> 8), (byte)c); }
        static Brush Ink(uint c) { Brush b; if (!plain.TryGetValue(c, out b)) { b = new SolidColorBrush(Of(c)); b.Freeze(); plain[c] = b; } return b; }
        static Brush Fade(double x0, double y0, double x1, double y1, params object[] stops)
        {
            var g = new GradientStopCollection(); for (int i = 0; i < stops.Length; i += 2) g.Add(new GradientStop(Of((uint)stops[i]), (double)stops[i + 1])); var b = new LinearGradientBrush(g) { MappingMode = BrushMappingMode.Absolute, StartPoint = new Point(x0, y0), EndPoint = new Point(x1, y1) }; b.Freeze(); return b;
        }

        protected override void OnRender(DrawingContext g)
        {
            double w = ActualWidth, h = ActualHeight; bool read = Mode == Read, dark = paper.Kind == 3;
            if (read) g.DrawRectangle(Ink(dark ? 0xFF0B0A09 : 0xFF23201D), null, new Rect(0, 0, w, h));
            else
            {
                if (table == null) { double r = Math.Max(w, h) * .75; table = new RadialGradientBrush(Of(dark ? 0xFF2B2420 : 0xFF6B4F38), Of(dark ? 0xFF0C0A09 : 0xFF2A1C13)) { MappingMode = BrushMappingMode.Absolute, Center = new Point(w / 2, h * .45), GradientOrigin = new Point(w / 2, h * .45), RadiusX = r, RadiusY = r }; table.Freeze(); }
                g.DrawRectangle(table, null, new Rect(0, 0, w, h));
            }
            if (pages == null || cw == 0) return; g.PushTransform(new MatrixTransform(zoom, 0, 0, zoom, panX, panY)); if (Slips) Flat(g); else Book(g); g.Pop();
        }
        void Book(DrawingContext g)
        {
            double slide = Slide(at); if (turn >= 0) slide = Slide(turn) + (Slide(turn + 1) - Slide(turn)) * Done; g.PushTransform(new TranslateTransform(slide, 0));
            int s = turn >= 0 ? turn : at, l = LeftOf(s), r = RightOf(turn >= 0 ? s + 1 : s); if (Mode != Read) Under(g, s, l, r); if (l >= 0) Side(g, l, left, true); if (r >= 0) Side(g, r, right, false); if (turn >= 0) Flap(g, s); g.Pop();
        }
        double Done { get { return Math.Max(0, Math.Min(1, (spine + cw - px) / (2 * cw))); } }
        /// <summary>A closed book lies in the middle of the table.</summary>
        double Slide(int s) { double d = Snap((cw + gap) / 2); return !twice ? 0 : LeftOf(s) < 0 ? -d : RightOf(s) < 0 ? d : 0; }

        // for reading: whole pages next to each other, no fold, no shadow; when they slide, the next two push the old ones away
        void Flat(DrawingContext g) { if (turn < 0) { Pair(g, at, 0); return; } double w = ActualWidth, d = Done; Pair(g, turn, -w * d); Pair(g, turn + 1, w * (1 - d)); }
        void Pair(DrawingContext g, int s, double dx) { g.PushTransform(new TranslateTransform(dx + Slide(s), 0)); int l = LeftOf(s), r = RightOf(s); if (l >= 0) Sheet(g, l, left); if (r >= 0) Sheet(g, r, right); g.Pop(); }
        void Sheet(DrawingContext g, int page, Rect r) { BitmapSource p = pages.Get(page); if (p == null) g.DrawRectangle(paper.Plain, null, r); else g.DrawImage(p, Fit(p.PixelWidth, p.PixelHeight, r, .5)); }

        /// <summary>The shadow on the table and the edges of the pages below.</summary>
        void Under(DrawingContext g, int s, int l, int r)
        {
            bool hasL = l >= 0, hasR = r >= 0 || turn >= 0; double x0 = hasL ? left.Left : spine, x1 = hasR ? right.Right : spine, u = ActualHeight / 400; for (int i = 6; i > 0; i--) { double d = i * 2.2 * u; g.DrawRoundedRectangle(Ink(0x14000000), null, new Rect(new Point(x0 - d, top - d * .4), new Point(x1 + d, top + ch + d * 1.3)), d, d); }
            int n = Spreads; double most = Math.Min(6, 1.2 + n / 14.0) * u, before = most * s / Math.Max(1.0, n - 1), after = most - before; if (!twice) { before = 0; after = most * (n - 1 - s) / Math.Max(1.0, n - 1); } if (hasL) Edges(g, left.Left, -before, u); if (hasR) Edges(g, right.Right, after, u);
        }
        void Edges(DrawingContext g, double x, double w, double u)
        {
            bool dark = paper.Kind == 3; for (int i = (int)(Math.Abs(w) / (u * .55)); i > 0; i--) { double d = Math.Sign(w) * i * u * .55; g.DrawRectangle(Ink(i % 2 == 0 ? (dark ? 0xFF5E564A : 0xFFD9CDB6) : dark ? 0xFF7C7263 : 0xFFF3EBDB), null, new Rect(new Point(x, top + i * u * .28), new Point(x + d, top + ch - i * u * .10))); }
        }
        void Side(DrawingContext g, int page, Rect r, bool isLeft)
        {
            double x = isLeft ? r.Right : r.Left; if (Mode == Read) { Sheet(g, page, r); double t = Math.Max(dot, ActualWidth / 1400); g.DrawRectangle(Ink(0x50201810), null, new Rect(x - (isLeft ? t : 0), r.Top, t, r.Height)); return; }      // only a thin line says where one page ends
            g.DrawRectangle(paper.Fibres, null, r); BitmapSource p = pages.Get(page);
            if (p != null) { if (Mode == Fold) { Rect half = Fit(p.PixelWidth / 2, p.PixelHeight, r, isLeft ? 1 : 0); g.PushClip(new RectangleGeometry(half)); g.DrawImage(p, new Rect(isLeft ? half.X : half.X - half.Width, half.Y, half.Width * 2, half.Height)); g.Pop(); } else g.DrawImage(p, Fit(p.PixelWidth, p.PixelHeight, r, .5)); }
            double w = r.Width * (twice ? .07 : .035), d = isLeft ? -w : w; g.DrawRectangle(Fade(x, 0, x + d, 0, twice ? 0x482A1808u : 0x302A1808u, 0.0, 0x162A1808u, .3, 0x002A1808u, 1.0), null, new Rect(new Point(x, r.Top), new Point(x + d, r.Bottom)));
        }
        Rect Fit(double pw, double ph, Rect r, double side) { double s = pw / ph, h = Math.Min(r.Height, r.Width / s), w = h * s; return Math.Abs(w - r.Width) < 2 * dot && Math.Abs(h - r.Height) < 2 * dot ? r : new Rect(r.X + (r.Width - w) * side, r.Y + (r.Height - h) / 2, w, h); }

        /// <summary>The part of the right page on one side of the line through (mx, my); keep = 1: the side the normal looks to.</summary>
        List<Point> Cut(double mx, double my, double nx, double ny, double keep)
        {
            Point[] q = { right.TopLeft, right.TopRight, right.BottomRight, right.BottomLeft }; var o = new List<Point>(); for (int i = 0; i < 4; i++) { Point a = q[i], b = q[(i + 1) % 4]; double da = ((a.X - mx) * nx + (a.Y - my) * ny) * keep, db = ((b.X - mx) * nx + (b.Y - my) * ny) * keep; if (da >= 0) o.Add(a); if (da > 0 && db < 0 || da < 0 && db > 0) { double t = da / (da - db); o.Add(a + (b - a) * t); } } return o;
        }
        static Geometry Shape(List<Point> p) { var s = new StreamGeometry(); using (StreamGeometryContext c = s.Open()) { c.BeginFigure(p[0], true, true); c.PolyLineTo(p.GetRange(1, p.Count - 1), true, true); } s.Freeze(); return s; }

        void Flap(DrawingContext g, int s)
        {
            Hold(); int front = RightOf(s), back = LeftOf(s + 1); double cx = spine + cw, dx = cx - px, dy = cy - py, d = Math.Sqrt(dx * dx + dy * dy); if (d < 1.5) { if (front >= 0) Side(g, front, right, false); return; }
            double nx = dx / d, ny = dy / d, mx = (px + cx) / 2, my = (py + cy) / 2, u = ActualHeight / 400; List<Point> lies = Cut(mx, my, nx, ny, -1), up = Cut(mx, my, nx, ny, 1);
            if (up.Count >= 3) { double q = Math.Min(cw * .22, d * .45) + 2 * u; g.DrawGeometry(Fade(mx, my, mx + nx * q, my + ny * q, 0x82100800u, 0.0, 0x30100800u, .4, 0x00100800u, 1.0), null, Shape(up)); }
            if (lies.Count >= 3 && front >= 0) { g.PushClip(Shape(lies)); Side(g, front, right, false); g.Pop(); } if (up.Count < 3) return;
            double k = 2 * (mx * nx + my * ny); var m = new Matrix(1 - 2 * nx * nx, -2 * nx * ny, -2 * nx * ny, 1 - 2 * ny * ny, k * nx, k * ny); Geometry c = Shape(up.ConvertAll(q => m.Transform(q)));
            g.PushClip(new RectangleGeometry(new Rect(new Point(twice ? left.Left : -ActualWidth, twice ? -ActualHeight : top - ch), new Point(right.Right, top + ch * 2)))); for (int i = 5; i > 0; i--) g.DrawGeometry(null, new Pen(Ink(0x12000000), i * 3.2 * u) { LineJoin = PenLineJoin.Round }, c); g.Pop();
            g.PushClip(c); if (twice)
            {
                g.PushTransform(new MatrixTransform(new Matrix(-1, 0, 0, 1, 2 * spine, 0) * m)); if (back >= 0) Side(g, back, left, true); else g.DrawRectangle(paper.Fibres, null, left); g.Pop();
            }
            else      // the other side of a single page: one can see a little through it
            {
                g.PushTransform(new MatrixTransform(m)); g.DrawRectangle(paper.Fibres, null, right); BitmapSource p = front < 0 ? null : pages.Get(front); if (p != null) { g.PushOpacity(.1); g.DrawImage(p, Fit(p.PixelWidth, p.PixelHeight, right, .5)); g.Pop(); } g.Pop();
            }
            double w = Math.Min(d / 2, cw * .34) + u; g.DrawGeometry(Fade(mx, my, mx - nx * w, my - ny * w, 0x66201000u, 0.0, 0x0A201000u, .16, 0x38FFFFFFu, .34, 0x00FFFFFFu, .62, 0x1C201000u, 1.0), null, c); g.Pop();
        }

        // ---- the mouse, or a finger that Windows takes for one
        protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
        {
            Focus(); if (pages == null || cw == 0) return; Point p = e.GetPosition(this); downX = lastX = p.X; downY = lastY = p.Y; pace = 0; lastTime = e.Timestamp; down = true; moved = false; if (turn >= 0 && !finger) { Settle(); InvalidateVisual(); } CaptureMouse(); e.Handled = true;
        }
        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (!down || pages == null) return; Point p = e.GetPosition(this); double x = p.X, y = p.Y; int dt = e.Timestamp - lastTime; if (dt > 0) { pace = pace * .5 + (x - lastX) / dt * 500; lastTime = e.Timestamp; }
            if (!moved && Math.Abs(x - downX) + Math.Abs(y - downY) > 8) { moved = true; if (zoom <= 1.02 && Math.Abs(x - downX) > Math.Abs(y - downY) * .8) Grab(x < downX); }
            if (finger) { Drag(x, y); InvalidateVisual(); } else if (moved && zoom > 1.02) { panX += x - lastX; panY += y - lastY; Bound(); InvalidateVisual(); } lastX = x; lastY = y;
        }
        protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
        {
            if (!down) return; down = false; ReleaseMouseCapture(); if (pages == null) return; double x = e.GetPosition(this).X, w = ActualWidth; if (finger) Leave(e.Timestamp - lastTime < 90 ? pace : 0); else if (!moved) { if (zoom > 1.02 || x > w * .33 && x < w * .67) Middle(); else Step(x > w / 2 ? 1 : -1); }
        }
        protected override void OnLostMouseCapture(MouseEventArgs e) { if (down) { down = false; if (finger) Leave(0); } }
        void Leave(double v)
        {
            bool on = Math.Abs(v) > ActualWidth * .35 ? v < 0 : Slips ? (fromRight ? spine + cw - px > cw * .4 : px - spine + cw < cw * .4) : px < spine; Run(px, py, on, Slips ? 320 : 620); if (on == fromRight) Turned();
        }
        void Grab(bool on)
        {
            int s = on ? at : at - 1; if (s < 0 || s + 1 >= Spreads) return; turn = s; fromRight = on; cy = downY < top + ch * .38 ? top : top + ch; finger = true; double room = on ? downX - (spine - cw) : spine + cw - downX; gain = Slips ? 2 * cw / ActualWidth : Math.Max(1, Math.Min(4, 2 * cw / Math.Max(cw * .5, room)));
        }
        void Drag(double x, double y) { px = Math.Max(spine - cw, Math.Min(spine + cw - 1, (fromRight ? spine + cw : spine - cw) + (x - downX) * gain)); py = cy + (y - downY) * .7; py = cy > top + ch / 2 ? Math.Min(py, cy) : Math.Max(py, cy); }
        /// <summary>The wheel turns pages, moves a big page, and changes its size together with Ctrl.</summary>
        protected override void OnMouseWheel(MouseWheelEventArgs e)
        {
            if (pages == null || finger) return; e.Handled = true; Point p = e.GetPosition(this); if ((Keyboard.Modifiers & ModifierKeys.Control) != 0) ZoomTo(zoom * Math.Pow(1.0015, e.Delta), p.X, p.Y); else if (zoom > 1.02) { panY += e.Delta * .6; Bound(); InvalidateVisual(); } else { wheel += e.Delta; if (Math.Abs(wheel) >= 120) { Step(wheel < 0 ? 1 : -1); wheel = 0; } }
        }
        int wheel;

        public void ZoomTo(double z, double fx, double fy) { double k = Math.Max(1, Math.Min(4, z)), r = k / zoom; panX = fx - (fx - panX) * r; panY = fy - (fy - panY) * r; zoom = k; Bound(); if (zoom <= 1.01) { zoom = 1; panX = panY = 0; } Ask(); InvalidateVisual(); }
        public void Move(double dx, double dy) { panX += dx * ActualWidth * .2; panY += dy * ActualHeight * .2; Bound(); InvalidateVisual(); }
        void Bound() { panX = Math.Max(ActualWidth * (1 - zoom), Math.Min(0, panX)); panY = Math.Max(ActualHeight * (1 - zoom), Math.Min(0, panY)); }
    }
}
