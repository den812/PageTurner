// Draws pages of a PDF into pictures on a thread of its own, with the PDF renderer that is part of Windows. The paper is worked into the picture here. Copyright (c) 2026 Denis Miroshnikov, MIT License
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Windows.Data.Pdf;
using Windows.Foundation;
using Windows.Storage;
using Windows.Storage.Streams;
using Rect = System.Windows.Rect;

namespace PageTurner
{
    /// <summary>White, cream, old or evening paper: a colour and a tile of fibres that is multiplied with the page.</summary>
    class Paper
    {
        const int Side = 256;
        static readonly uint[] Tint = { 0xFFFFFF, 0xFCF4E2, 0xF0DEBA, 0x9C8E78 };
        readonly byte[] grain = new byte[Side * Side * 3], flat = new byte[3];
        public readonly int Kind; public readonly Brush Plain, Fibres;

        public Paper(int kind)
        {
            Kind = kind; uint t = Tint[kind]; flat[0] = (byte)t; flat[1] = (byte)(t >> 8); flat[2] = (byte)(t >> 16);
            var g = new float[Side * Side]; var r = new Random(7);
            for (int i = 0; i < g.Length; i++) g[i] = (float)r.NextDouble() * .35f;
            for (int k = 0; k < 420; k++)      // fibres
            {
                double x = r.Next(Side), y = r.Next(Side), w = r.NextDouble() * 6.28; float d = r.NextDouble() < .5 ? .5f : -.4f;
                for (int i = 0; i < 14; i++) { g[((int)y & 255) * Side + ((int)x & 255)] += d * .5f; x += Math.Cos(w); y += Math.Sin(w); w += (r.NextDouble() - .5) * .5; }
            }
            float deep = kind == 0 ? .035f : kind == 2 ? .10f : .06f;
            for (int i = 0; i < g.Length; i++) { float v = 1f - deep * Math.Max(0f, Math.Min(1.4f, .3f + g[i])); for (int c = 0; c < 3; c++) grain[i * 3 + c] = (byte)(flat[c] * v); }
            var tile = BitmapSource.Create(Side, Side, 96, 96, PixelFormats.Bgr24, null, grain, Side * 3); tile.Freeze();
            Fibres = new ImageBrush(tile) { TileMode = TileMode.Tile, ViewportUnits = BrushMappingMode.Absolute, Viewport = new Rect(0, 0, Side, Side) }; Fibres.Freeze();
            Plain = new SolidColorBrush(Color.FromRgb(flat[2], flat[1], flat[0])); Plain.Freeze();
        }

        /// <summary>Multiplies the picture (four bytes a pixel) with the paper.</summary>
        public void Under(byte[] px, int wide, int high, bool fibres)
        {
            if (Kind == 0 && !fibres) return;
            for (int y = 0, i = 0; y < high; y++)
            {
                int row = (y & 255) * Side;
                for (int x = 0; x < wide; x++, i += 4)
                {
                    if (fibres) { int q = (row + (x & 255)) * 3; px[i] = (byte)(px[i] * grain[q] / 255); px[i + 1] = (byte)(px[i + 1] * grain[q + 1] / 255); px[i + 2] = (byte)(px[i + 2] * grain[q + 2] / 255); }
                    else { px[i] = (byte)(px[i] * flat[0] / 255); px[i + 1] = (byte)(px[i + 1] * flat[1] / 255); px[i + 2] = (byte)(px[i + 2] * flat[2] / 255); }
                }
            }
        }
    }

    class Pages
    {
        class Sheet { public BitmapSource Picture; public string Made; }

        public readonly int Count; public readonly double[] Shape;      // width : height of every page, 0 as long as it is not known
        readonly PdfDocument pdf; readonly Action ready; readonly Dictionary<int, Sheet> have = new Dictionary<int, Sheet>(); readonly object door = new object();
        int[] wanted = new int[0]; int wide = 1, high = 1; Paper paper; bool fibres, closed; string made = "";

        public Pages(string path, Action ready)
        {
            this.ready = ready; pdf = Load(path); Count = (int)pdf.PageCount; if (Count == 0) throw new InvalidDataException("no pages");
            Shape = new double[Count]; for (int i = 0; i < Math.Min(2, Count); i++) using (PdfPage p = pdf.GetPage((uint)i)) Shape[i] = p.Size.Width / p.Size.Height;
            new Thread(Work) { IsBackground = true, Name = "pages", Priority = ThreadPriority.BelowNormal }.Start();
        }

        // Windows answers later; here one waits for it. (The ready-made AsTask would need the Windows SDK for building.)
        static T Wait<T>(IAsyncOperation<T> o) { using (var e = new ManualResetEvent(false)) { o.Completed = (a, s) => e.Set(); e.WaitOne(); return o.GetResults(); } }
        static void Wait(IAsyncAction o) { using (var e = new ManualResetEvent(false)) { o.Completed = (a, s) => e.Set(); e.WaitOne(); o.GetResults(); } }
        static PdfDocument Load(string path) { return Wait(PdfDocument.LoadFromFileAsync(Wait(StorageFile.GetFileFromPathAsync(path)))); }

        /// <summary>The first ones are the most urgent; whatever is not among them is forgotten. The size, in dots, is that of the place for one page.</summary>
        public void Want(int[] pages, int w, int h, Paper on, bool withFibres)
        {
            lock (door) { wide = Math.Max(1, w); high = Math.Max(1, h); paper = on; fibres = withFibres; made = wide + "x" + high + "/" + on.Kind + (withFibres ? "f" : ""); wanted = pages; Monitor.PulseAll(door); }
        }
        public BitmapSource Get(int page) { lock (door) { Sheet s; return have.TryGetValue(page, out s) ? s.Picture : null; } }
        public void Close() { lock (door) { closed = true; Monitor.PulseAll(door); } }

        void Work()
        {
            while (true)
            {
                int page = -1, w, h; Paper on; bool f; string how;
                lock (door)
                {
                    while (!closed && page < 0) { foreach (int p in wanted) { Sheet s; if (p >= 0 && p < Count && (!have.TryGetValue(p, out s) || s.Made != made)) { page = p; break; } } if (page < 0) Monitor.Wait(door); }
                    if (closed) { have.Clear(); break; }
                    w = wide; h = high; on = paper; f = fibres; how = made;
                }
                BitmapSource b = null; double shape = 1;
                try { using (PdfPage p = pdf.GetPage((uint)page)) { shape = p.Size.Width / p.Size.Height; int x = Math.Max(1, (int)Math.Round(Math.Min(w, h * shape))); b = Draw(p, x, Math.Max(1, (int)Math.Round(x / shape)), on, f); } }
                catch (Exception e) { System.Diagnostics.Trace.WriteLine("page " + page + ": " + e.Message); }
                lock (door) { Shape[page] = shape; have[page] = new Sheet { Picture = b, Made = how }; foreach (int k in have.Keys.Where(q => Array.IndexOf(wanted, q) < 0).ToList()) have.Remove(k); }
                ready();
            }
        }

        static BitmapSource Draw(PdfPage p, int wide, int high, Paper on, bool fibres)
        {
            using (var s = new InMemoryRandomAccessStream())
            {
                var how = new PdfPageRenderOptions { DestinationWidth = (uint)wide, DestinationHeight = (uint)high, IsIgnoringHighContrast = true, BackgroundColor = Windows.UI.Color.FromArgb(255, 255, 255, 255), BitmapEncoderId = Windows.Graphics.Imaging.BitmapEncoder.BmpEncoderId };
                Wait(p.RenderToStreamAsync(s, how)); var bytes = new byte[s.Size]; using (var d = new DataReader(s.GetInputStreamAt(0))) { Wait(d.LoadAsync((uint)bytes.Length)); d.ReadBytes(bytes); }
                BitmapSource b = BitmapDecoder.Create(new MemoryStream(bytes), BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad).Frames[0]; if (b.Format != PixelFormats.Bgr32) b = new FormatConvertedBitmap(b, PixelFormats.Bgr32, null, 0);
                int w = b.PixelWidth, h = b.PixelHeight; var px = new byte[w * h * 4]; b.CopyPixels(px, w * 4, 0); if (on != null) on.Under(px, w, h, fibres);
                b = BitmapSource.Create(w, h, 96, 96, PixelFormats.Bgr32, null, px, w * 4); b.Freeze(); return b;
            }
        }

        /// <summary>The first page as a small picture for the shelf; it is drawn once and kept.</summary>
        public static BitmapSource Face(string path, int high, string keep)
        {
            if (File.Exists(keep)) { var k = new BitmapImage(); k.BeginInit(); k.CacheOption = BitmapCacheOption.OnLoad; k.UriSource = new Uri(keep); k.EndInit(); k.Freeze(); return k; }
            using (PdfPage p = Load(path).GetPage(0))
            {
                BitmapSource b = Draw(p, Math.Max(1, (int)(high * p.Size.Width / p.Size.Height)), high, null, false); var e = new JpegBitmapEncoder { QualityLevel = 88 }; e.Frames.Add(BitmapFrame.Create(b));
                Directory.CreateDirectory(Path.GetDirectoryName(keep)); using (var o = File.Create(keep)) e.Save(o); return b;
            }
        }
    }
}
