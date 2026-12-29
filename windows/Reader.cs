// Page Turner for Windows: a shelf with the books that were opened, the open book and the settings, the same as in the Android app. Copyright (c) 2026 Denis Miroshnikov, MIT License
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.Versioning;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;
using System.Xml.Linq;

[assembly: AssemblyTitle("Page Turner")]
[assembly: AssemblyProduct("Page Turner")]
[assembly: AssemblyCompany("Denis Miroshnikov")]
[assembly: AssemblyCopyright("© 2026 Denis Miroshnikov. MIT License")]
[assembly: AssemblyVersion("1.3.0.0")]
[assembly: TargetFramework(".NETFramework,Version=v4.8")]

namespace PageTurner
{
    /// <summary>The words of the Android app, from its own files, in Russian, Italian or English; a few more are only for Windows.</summary>
    static class Words
    {
        static readonly Dictionary<string, string> all = new Dictionary<string, string>();
        static readonly Dictionary<string, string[]> own = new Dictionary<string, string[]>      // English, Russian, Italian
        {
            { "none", new[] { "The shelf is empty.\nPress “Open a file…” or drop a PDF into this window: the book then stays on the shelf.", "Полка пока пуста.\nНажмите «Открыть файл…» или перетащите PDF в это окно: книга останется на полке.", "Lo scaffale è vuoto.\nPremi «Apri un file…» oppure trascina un PDF in questa finestra: il libro resterà sullo scaffale." } },
            { "hint", new[] { "Settings: the wheel in the corner or the Enter key", "Настройки: шестерёнка в углу или клавиша Enter", "Impostazioni: l'ingranaggio nell'angolo o il tasto Invio" } },
            { "full", new[] { "Full screen", "Во весь экран", "Schermo intero" } },
            { "away", new[] { "Take off the shelf", "Убрать с полки", "Togli dallo scaffale" } },
            { "gone", new[] { "The file is no longer there.", "Этого файла больше нет на месте.", "Il file non c'è più." } },
        };
        static Words()
        {
            string l = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName; int n = l == "ru" ? 1 : l == "it" ? 2 : 0; using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream(new[] { "en", "ru", "it" }[n])) foreach (XElement e in XDocument.Load(s).Root.Elements("string")) all[(string)e.Attribute("name")] = Regex.Replace(e.Value.Replace("\\n", "\n"), @"\\(.)", "$1").Trim('"');
            foreach (var p in own) all[p.Key] = p.Value[n];
        }
        public static string Of(string name) { return all[name]; }
    }

    /// <summary>What is remembered: settings, books, the page and the view of each. A small text file in the profile of the user.</summary>
    static class Kept
    {
        static readonly string file = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "PageTurner", "kept.txt"); static readonly Dictionary<string, string> all = new Dictionary<string, string>();
        static Kept() { try { foreach (string l in File.ReadAllLines(file)) { int i = l.IndexOf('\t'); if (i > 0) all[l.Substring(0, i)] = l.Substring(i + 1); } } catch (IOException) { /* the first start */ } catch (UnauthorizedAccessException) { } }
        public static string Get(string k, string other) { string v; return all.TryGetValue(k, out v) ? v : other; }
        public static int Get(string k, int other) { int v; return int.TryParse(Get(k, ""), out v) ? v : other; }
        public static void Put(string k, object v) { if (v == null) all.Remove(k); else all[k] = Convert.ToString(v, CultureInfo.InvariantCulture); try { Directory.CreateDirectory(System.IO.Path.GetDirectoryName(file)); File.WriteAllLines(file, all.Select(p => p.Key + "\t" + p.Value)); } catch (IOException) { } catch (UnauthorizedAccessException) { } }
        public static void ForgetViews() { foreach (string k in all.Keys.Where(q => q.StartsWith("view|")).ToList()) all.Remove(k); }
        public static List<string> Books { get { return Get("books", "").Split(new[] { '|' }, StringSplitOptions.RemoveEmptyEntries).ToList(); } set { Put("books", string.Join("|", value)); } }      // no path has this sign
    }

    class Reader : Window
    {
        const string Gear = "F0 M9.89,4.28 L10.34,1.53 L13.66,1.53 L14.11,4.28 L15.96,5.05 L18.23,3.42 L20.58,5.77 L18.95,8.04 L19.72,9.89 L22.47,10.34 L22.47,13.66 L19.72,14.11 L18.95,15.96 L20.58,18.23 L18.23,20.58 L15.96,18.95 L14.11,19.72 L13.66,22.47 L10.34,22.47 L9.89,19.72 L8.04,18.95 L5.77,20.58 L3.42,18.23 L5.05,15.96 L4.28,14.11 L1.53,13.66 L1.53,10.34 L4.28,9.89 L5.05,8.04 L3.42,5.77 L5.77,3.42 L8.04,5.05 Z M12,8.4 A3.6,3.6 0 1 0 12,15.6 A3.6,3.6 0 1 0 12,8.4 Z";
        static readonly int[] views = { BookView.Auto, BookView.Read, BookView.One, BookView.Two, BookView.Fold };
        readonly Grid root = new Grid(); readonly DockPanel shelf = new DockPanel(); readonly WrapPanel grid = new WrapPanel(); readonly TextBlock note = Text("", 18, 0xFFFFF6E6), where = Text("", 17, 0xFFFFF6E6), said = Text("", 16, 0xFFFFF6E6); readonly BookView book = new BookView(); readonly Border veil = new Border { Background = Brushes.Transparent, Visibility = Visibility.Collapsed }, toast; readonly Slider line = new Slider { Minimum = 0, IsMoveToPointEnabled = true, Focusable = true, VerticalAlignment = VerticalAlignment.Center };
        readonly DispatcherTimer quiet = new DispatcherTimer(), rest = new DispatcherTimer { Interval = TimeSpan.FromSeconds(3) }; Style chip; Border menu; Button wheel, bShelf; UIElement rPage, rZoom, rCover, rTurn; ToggleButton[] cView, cTurn, cPaper, cCover, cZoom, cSound, cFull; Pages pages; string open; bool sound, telling, full; System.Media.SoundPlayer rustle;

        [STAThread]
        static void Main(string[] args) { new Application().Run(new Reader(args)); }

        internal Reader(string[] args)
        {
            Title = Words.Of("app"); Background = Brush(0xFF2A1C13); Width = 1200; Height = 760; MinWidth = 420; MinHeight = 340; WindowStartupLocation = WindowStartupLocation.CenterScreen; WindowState = WindowState.Maximized; Content = root; AllowDrop = true; UseLayoutRounding = true; FontFamily = new FontFamily("Segoe UI");
            using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream("icon")) Icon = BitmapFrame.Create(s, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
            chip = (Style)XamlReader.Parse(@"<Style xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='ButtonBase'><Setter Property='Foreground' Value='#FFF6E6'/><Setter Property='FontSize' Value='15'/><Setter Property='Padding' Value='14,7'/><Setter Property='Margin' Value='0,0,7,7'/><Setter Property='FocusVisualStyle' Value='{x:Null}'/><Setter Property='Cursor' Value='Hand'/><Setter Property='Template'><Setter.Value><ControlTemplate TargetType='ButtonBase'><Border x:Name='B' CornerRadius='11' Background='#543A28' BorderBrush='#40FFFFFF' BorderThickness='1' Padding='{TemplateBinding Padding}'><ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center'/></Border><ControlTemplate.Triggers><Trigger Property='IsMouseOver' Value='True'><Setter TargetName='B' Property='Background' Value='#6E4A30'/></Trigger><Trigger Property='ToggleButton.IsChecked' Value='True'><Setter TargetName='B' Property='Background' Value='#8A5526'/><Setter TargetName='B' Property='BorderBrush' Value='#E9B765'/></Trigger><Trigger Property='IsKeyboardFocused' Value='True'><Setter TargetName='B' Property='BorderBrush' Value='#FFD27A'/><Setter TargetName='B' Property='BorderThickness' Value='2'/></Trigger><Trigger Property='IsPressed' Value='True'><Setter TargetName='B' Property='Background' Value='#B5722F'/></Trigger></ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter></Style>");
            sound = Kept.Get("sound", 1) == 1; MakeShelf(); MakeBook(); toast = new Border { Child = said, Background = Brush(0xE62A1C13), BorderBrush = Brush(0x60FFD27A), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(12), Padding = new Thickness(18, 10, 18, 10), Margin = new Thickness(20), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Bottom, Visibility = Visibility.Collapsed, IsHitTestVisible = false }; root.Children.Add(toast);
            quiet.Tick += (s, e) => { quiet.Stop(); toast.Visibility = Visibility.Collapsed; }; rest.Tick += (s, e) => { rest.Stop(); if (pages != null && menu.Visibility != Visibility.Visible) { wheel.Opacity = .3; if (full) Cursor = Cursors.None; } };
            PreviewMouseMove += (s, e) => { wheel.Opacity = .95; Cursor = null; rest.Stop(); rest.Start(); }; Drop += (s, e) => { var f = e.Data.GetData(DataFormats.FileDrop) as string[]; if (f != null && f.Length > 0) Open(f[0]); }; Closing += (s, e) => { Keep(); if (pages != null) pages.Close(); };
            Look(); string first = args.FirstOrDefault(a => !a.StartsWith("--")); Loaded += (s, e) => { if (Kept.Get("full", 0) == 1) Full(true); if (first != null) Open(first); };
        }

        // ---- small parts
        static Brush Brush(uint c) { var b = new SolidColorBrush(Color.FromArgb((byte)(c >> 24), (byte)(c >> 16), (byte)(c >> 8), (byte)c)); b.Freeze(); return b; }
        static TextBlock Text(string s, double size, uint color) { return new TextBlock { Text = s, FontSize = size, Foreground = Brush(color), TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center }; }
        Button Press(object what, Action then) { var b = new Button { Content = what, Style = chip }; b.Click += (s, e) => then(); return b; }
        static UIElement Wheel(double size) { return new System.Windows.Shapes.Path { Data = Geometry.Parse(Gear), Fill = Brush(0xFFFFF6E6), Width = size, Height = size, Stretch = Stretch.Uniform }; }
        void Say(string what) { said.Text = Words.Of(what); toast.Visibility = Visibility.Visible; quiet.Stop(); quiet.Interval = TimeSpan.FromSeconds(4); quiet.Start(); }

        // ---- the shelf
        void MakeShelf()
        {
            var head = new WrapPanel { Margin = new Thickness(24, 16, 24, 8) }; TextBlock t = Text(Words.Of("app"), 26, 0xFFFFE2AE); t.Margin = new Thickness(0, 0, 24, 8); head.Children.Add(t); head.Children.Add(Press(Words.Of("open"), Choose));
            var set = new StackPanel { Orientation = Orientation.Horizontal }; set.Children.Add(Wheel(18)); set.Children.Add(new TextBlock { Text = Words.Of("settings"), Margin = new Thickness(8, 0, 0, 0) }); head.Children.Add(Press(set, () => Ask(true)));
            DockPanel.SetDock(head, Dock.Top); shelf.Children.Add(head); note.Margin = new Thickness(26, 14, 24, 0); note.VerticalAlignment = VerticalAlignment.Top; DockPanel.SetDock(note, Dock.Top); shelf.Children.Add(note); grid.Margin = new Thickness(18, 4, 18, 20); shelf.Children.Add(new ScrollViewer { Content = grid, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Focusable = false }); root.Children.Add(shelf);
        }
        void Look()
        {
            grid.Children.Clear(); List<string> all = Kept.Books; note.Text = Words.Of("none"); note.Visibility = all.Count == 0 ? Visibility.Visible : Visibility.Collapsed; string faces = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "PageTurner", "faces"); var jobs = new List<Action>();
            foreach (string path in all)
            {
                string p = path; var face = new Image { Height = 170, Stretch = Stretch.Uniform }; TextBlock name = Text(System.IO.Path.GetFileNameWithoutExtension(p).Replace('_', ' '), 14, 0xFFFFF6E6); name.TextAlignment = TextAlignment.Center; name.TextTrimming = TextTrimming.CharacterEllipsis; name.Height = 40; name.Margin = new Thickness(0, 8, 0, 0); name.VerticalAlignment = VerticalAlignment.Top;
                var c = new StackPanel { Width = 160 }; c.Children.Add(face); c.Children.Add(name); Button b = Press(c, () => Open(p)); b.Margin = new Thickness(7); b.ToolTip = p; var away = new MenuItem { Header = Words.Of("away") }; away.Click += (s, e) => { List<string> l = Kept.Books; l.Remove(p); Kept.Books = l; Look(); }; b.ContextMenu = new ContextMenu(); b.ContextMenu.Items.Add(away); grid.Children.Add(b);
                jobs.Add(() => { try { var f = new FileInfo(p); if (!f.Exists) return; BitmapSource img = Pages.Face(p, 340, System.IO.Path.Combine(faces, Hash(p + "|" + f.Length + "|" + f.LastWriteTimeUtc.Ticks) + ".jpg")); Dispatcher.BeginInvoke(new Action(() => face.Source = img)); } catch (Exception e) { System.Diagnostics.Trace.WriteLine(e.Message); } });
            }
            ThreadPool.QueueUserWorkItem(s => { foreach (Action j in jobs) j(); });
        }
        static string Hash(string s) { ulong h = 14695981039346656037; foreach (byte b in Encoding.UTF8.GetBytes(s)) h = unchecked((h ^ b) * 1099511628211); return h.ToString("x"); }
        void Choose() { var d = new Microsoft.Win32.OpenFileDialog { Filter = "PDF|*.pdf" }; if (d.ShowDialog(this) == true) Open(d.FileName); }

        // ---- the open book
        void MakeBook()
        {
            book.Visibility = Visibility.Collapsed; book.PaperKind = Math.Max(0, Math.Min(3, Kept.Get("paper", 1))); book.Slip = Kept.Get("slip", 0) == 1; book.Middle += () => Ask(menu.Visibility != Visibility.Visible); book.Turned += Rustle; book.Moved += () => { if (menu.Visibility == Visibility.Visible) Where(); }; root.Children.Add(book);
            wheel = Press(Wheel(22), () => Ask(true)); wheel.Padding = new Thickness(10); wheel.Margin = new Thickness(0, 10, 10, 0); wheel.HorizontalAlignment = HorizontalAlignment.Right; wheel.VerticalAlignment = VerticalAlignment.Top; wheel.Focusable = false; wheel.Visibility = Visibility.Collapsed; wheel.ToolTip = Words.Of("settings"); root.Children.Add(wheel);
            veil.MouseLeftButtonDown += (s, e) => Ask(false); root.Children.Add(veil); MakeSettings();
        }
        void Open(string path)
        {
            if (menu.Visibility == Visibility.Visible) Ask(false); Pages p; try { path = System.IO.Path.GetFullPath(path); if (!File.Exists(path)) { Say("gone"); return; } p = new Pages(path, book.Ready); } catch (Exception e) { System.Diagnostics.Trace.WriteLine(e); Say("bad"); return; }
            Keep(); if (pages != null) pages.Close(); pages = p; open = path; List<string> l = Kept.Books; l.RemoveAll(q => string.Equals(q, path, StringComparison.OrdinalIgnoreCase)); l.Insert(0, path); Kept.Books = l; string how = Kept.Get("view|" + path, Kept.Get("view0", BookView.Auto) + "," + Kept.Get("cover0", 1)); book.View = how[0] - '0'; book.Apart = how.EndsWith("1");
            shelf.Visibility = Visibility.Collapsed; book.Visibility = wheel.Visibility = Visibility.Visible; Title = System.IO.Path.GetFileNameWithoutExtension(path) + " – " + Words.Of("app"); if (Kept.Get("told", 0) < 3) { Kept.Put("told", Kept.Get("told", 0) + 1); Say("hint"); } root.UpdateLayout(); book.Show(p, Math.Min(Kept.Get("page|" + path, 0), p.Count - 1)); book.Focus(); rest.Start();
        }
        void Keep() { if (pages == null) return; Kept.Put("page|" + open, book.Page); Kept.Put("view|" + open, book.View + "," + (book.Apart ? 1 : 0)); }
        void Shut() { Keep(); if (menu.Visibility == Visibility.Visible) Ask(false); book.Shut(); book.Visibility = wheel.Visibility = Visibility.Collapsed; if (pages != null) pages.Close(); pages = null; open = null; Title = Words.Of("app"); shelf.Visibility = Visibility.Visible; Look(); if (grid.Children.Count > 0) grid.Children[0].Focus(); }
        void Full(bool on) { full = on; Kept.Put("full", on ? 1 : 0); Visibility was = Visibility; WindowState = WindowState.Normal; WindowStyle = on ? WindowStyle.None : WindowStyle.SingleBorderWindow; ResizeMode = on ? ResizeMode.NoResize : ResizeMode.CanResize; WindowState = WindowState.Maximized; if (menu.Visibility == Visibility.Visible) Tell(); }

        // ---- the settings: every choice can be seen at once, the taken one is lit
        void MakeSettings()
        {
            var all = new StackPanel { Margin = new Thickness(18, 14, 18, 14) }; var head = new DockPanel(); Button shut = Press(Words.Of("close"), () => Ask(false)); bShelf = Press("◀  " + Words.Of("shelf"), Shut); DockPanel.SetDock(shut, Dock.Right); DockPanel.SetDock(bShelf, Dock.Right); shut.Margin = new Thickness(0); head.Children.Add(shut); head.Children.Add(bShelf); bShelf.Margin = new Thickness(0, 0, 7, 0); head.Children.Add(Text(Words.Of("settings"), 21, 0xFFFFE2AE)); all.Children.Add(head);
            var pg = new DockPanel(); where.MinWidth = 100; DockPanel.SetDock(where, Dock.Left); pg.Children.Add(where); pg.Children.Add(line); line.ValueChanged += (s, e) => { if (!telling && pages != null) { book.GoTo((int)Math.Round(line.Value)); where.Text = book.Where; } }; rPage = Row(all, "page", pg);
            cView = Chips(all, "view", new[] { "v0", "v4", "v1", "v2", "v3" }.Select(Words.Of), i => { if (pages != null) book.View = views[i]; else { Kept.ForgetViews(); Kept.Put("view0", views[i]); } });
            cTurn = Chips(all, "turning", new[] { "t0", "t1" }.Select(Words.Of), i => { book.Slip = i == 1; Kept.Put("slip", i); }); rTurn = Of(cTurn); cPaper = Chips(all, "paper", new[] { "p0", "p1", "p2", "p3" }.Select(Words.Of), i => { book.PaperKind = i; Kept.Put("paper", i); });
            cCover = Chips(all, "cover", new[] { "yes", "no" }.Select(Words.Of), i => { if (pages != null) book.Apart = i == 0; else { Kept.ForgetViews(); Kept.Put("cover0", 1 - i); } }); rCover = Of(cCover); cZoom = Chips(all, "zoom", new[] { "100%", "150%", "200%" }, i => book.ZoomTo(1 + i * .5, book.ActualWidth / 2, book.ActualHeight / 2)); rZoom = Of(cZoom);
            cSound = Chips(all, "sound", new[] { "yes", "no" }.Select(Words.Of), i => { sound = i == 0; Kept.Put("sound", 1 - i); if (sound) Rustle(); }); cFull = Chips(all, "full", new[] { "yes", "no" }.Select(Words.Of), i => Full(i == 0));
            Version v = Assembly.GetExecutingAssembly().GetName().Version; TextBlock by = Text(Words.Of("app") + " " + v.Major + "." + v.Minor + "\n" + Words.Of("by"), 13, 0xFFCDB996); by.Margin = new Thickness(0, 14, 0, 0); all.Children.Add(by);
            menu = new Border { Background = Brush(0xF22A1C13), BorderBrush = Brush(0x60FFD27A), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(14), Margin = new Thickness(10), Width = 440, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center, Visibility = Visibility.Collapsed, Child = new ScrollViewer { Content = all, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Focusable = false } }; KeyboardNavigation.SetDirectionalNavigation(menu, KeyboardNavigationMode.Contained); KeyboardNavigation.SetTabNavigation(menu, KeyboardNavigationMode.Cycle); root.Children.Add(menu);
        }
        static UIElement Of(ToggleButton[] b) { return (UIElement)((FrameworkElement)b[0].Parent).Parent; }
        static UIElement Row(Panel into, string name, UIElement what) { var r = new StackPanel(); TextBlock t = Text(Words.Of(name), 14, 0xFFE9B765); t.Margin = new Thickness(0, 10, 0, 5); r.Children.Add(t); r.Children.Add(what); into.Children.Add(r); return r; }
        ToggleButton[] Chips(Panel into, string name, IEnumerable<string> texts, Action<int> what)
        {
            var w = new WrapPanel(); ToggleButton[] all = texts.Select((s, i) => { var b = new ToggleButton { Content = s, Style = chip, MinWidth = 56 }; b.Click += (o, e) => { what(i); Keep(); Tell(); }; w.Children.Add(b); return b; }).ToArray(); Row(into, name, w); return all;
        }
        static void Light(ToggleButton[] b, int on) { for (int i = 0; i < b.Length; i++) b[i].IsChecked = i == on; }
        void Where() { telling = true; where.Text = book.Where; line.Maximum = pages.Count - 1; line.SmallChange = 1; line.LargeChange = Math.Max(1, pages.Count / 20); line.Value = book.Page; telling = false; }
        void Tell()
        {
            bool on = pages != null; int v = on ? book.View : Kept.Get("view0", BookView.Auto); Light(cView, Math.Max(0, Array.IndexOf(views, v))); Light(cPaper, book.PaperKind); Light(cTurn, book.Slip ? 1 : 0); Light(cSound, sound ? 0 : 1); Light(cFull, full ? 0 : 1); Light(cCover, (on ? book.Apart : Kept.Get("cover0", 1) == 1) ? 0 : 1); double z = book.Zoom; Light(cZoom, z < 1.25 ? 0 : z < 1.75 ? 1 : 2);
            Func<bool, Visibility> f = q => q ? Visibility.Visible : Visibility.Collapsed; rTurn.Visibility = f(on ? book.Mode == BookView.Read : v == BookView.Auto || v == BookView.Read); rPage.Visibility = rZoom.Visibility = bShelf.Visibility = f(on); rCover.Visibility = f(!on || book.Pairs); if (on) Where();
        }
        /// <summary>The settings come and go; meanwhile the keys cannot wander off to what lies behind.</summary>
        void Ask(bool on)
        {
            if (on) Tell(); menu.Visibility = veil.Visibility = on ? Visibility.Visible : Visibility.Collapsed; if (pages != null) wheel.Visibility = on ? Visibility.Collapsed : Visibility.Visible; shelf.IsEnabled = !on; if (on) { root.UpdateLayout(); cView.First(b => b.IsChecked == true).Focus(); } else if (pages != null) { book.Focus(); Keep(); } else if (grid.Children.Count > 0) grid.Children[0].Focus();
        }

        // ---- keys
        protected override void OnPreviewKeyDown(KeyEventArgs e)
        {
            Key k = e.Key == Key.System ? e.SystemKey : e.Key; bool ctrl = (Keyboard.Modifiers & ModifierKeys.Control) != 0, asks = menu.Visibility == Visibility.Visible; e.Handled = true; if (k == Key.F11) { if (!e.IsRepeat) Full(!full); return; } if (ctrl && k == Key.O) { Choose(); return; }
            if (k == Key.Escape) { if (asks) Ask(false); else if (pages != null && book.Zoom > 1) book.ZoomTo(1, 0, 0); else if (pages != null) Shut(); else if (full) Full(false); return; } if (asks || pages == null) { e.Handled = false; return; }
            bool near = book.Zoom > 1; if (e.IsRepeat && !near && !book.Turning) { /* a held key turns on, page after page */ } else if (e.IsRepeat && !near) return;
            switch (k)
            {
                case Key.Right: if (near) book.Move(-1, 0); else book.Step(1); break; case Key.Left: if (near) book.Move(1, 0); else book.Step(-1); break; case Key.Down: if (near) book.Move(0, -1); else book.Step(1); break; case Key.Up: if (near) book.Move(0, 1); else book.Step(-1); break;
                case Key.PageDown: case Key.Space: case Key.MediaNextTrack: book.Step(1); break; case Key.PageUp: case Key.MediaPreviousTrack: book.Step(-1); break; case Key.Home: book.GoTo(0); break; case Key.End: book.GoTo(pages.Count - 1); break;
                case Key.Enter: case Key.Apps: Ask(true); break; case Key.Back: Shut(); break; case Key.OemPlus: case Key.Add: book.ZoomTo(book.Zoom + .25, book.ActualWidth / 2, book.ActualHeight / 2); break; case Key.OemMinus: case Key.Subtract: book.ZoomTo(book.Zoom - .25, book.ActualWidth / 2, book.ActualHeight / 2); break; case Key.D0: case Key.NumPad0: book.ZoomTo(1, 0, 0); break;
                default: e.Handled = false; break;
            }
        }

        /// <summary>Paper: noise that swells, gets brighter and falls. Made here, so there is nothing to download.</summary>
        void Rustle()
        {
            if (!sound) return; try
            {
                if (rustle == null)
                {
                    const int rate = 22050; int n = rate * 55 / 100; var o = new MemoryStream(); var w = new BinaryWriter(o); w.Write(Encoding.ASCII.GetBytes("RIFF")); w.Write(36 + n * 2); w.Write(Encoding.ASCII.GetBytes("WAVEfmt ")); w.Write(16); w.Write((short)1); w.Write((short)1); w.Write(rate); w.Write(rate * 2); w.Write((short)2); w.Write((short)16); w.Write(Encoding.ASCII.GetBytes("data")); w.Write(n * 2); var r = new Random(3); double lo = 0, hi = 0, crack = 0;
                    for (int i = 0; i < n; i++) { double t = i / (double)n, v = r.NextDouble() * 2 - 1, wide = .10 + .5 * Math.Sin(Math.PI * t); lo += (v - lo) * wide; hi += (lo - hi) * .06; if (r.Next(900) == 0) crack = 1; crack *= .97; double loud = Math.Pow(Math.Sin(Math.PI * Math.Pow(t, .7)), 2) * (.75 + .25 * Math.Sin(t * 40)); w.Write((short)(Math.Max(-1, Math.Min(1, (lo - hi) * loud * (.34 + crack * .5))) * 15000)); }
                    o.Position = 0; rustle = new System.Media.SoundPlayer(o); rustle.Load();
                }
                rustle.Play();
            }
            catch (Exception) { sound = false; }
        }
    }
}
