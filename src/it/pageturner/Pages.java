// Draws pages of a PDF into pictures on a thread of its own; the renderer of Android may do only one page at a time. Copyright (c) 2026 Denis Miroshnikov, MIT License
package it.pageturner;

import android.graphics.Bitmap;
import android.graphics.Color;
import android.graphics.Matrix;
import android.graphics.pdf.PdfRenderer;
import android.os.ParcelFileDescriptor;
import java.util.HashMap;
import java.util.Iterator;
import java.util.Map;

class Pages {
    interface Ready { void ready(); }

    final int count; final float[] shape;      // width : height of every page, 0 as long as it is not known
    private final PdfRenderer pdf; private final ParcelFileDescriptor file; private final Ready ready; private final Map<Integer, Bitmap> have = new HashMap<>();
    private int[] wanted = new int[0]; private int wide = 1, high = 1; private boolean closed;

    Pages(ParcelFileDescriptor file, Ready ready) throws Exception {
        this.file = file; this.ready = ready; pdf = new PdfRenderer(file); count = pdf.getPageCount(); if (count == 0) throw new Exception("no pages"); shape = new float[count];
        for (int i = 0; i < Math.min(2, count); i++) { PdfRenderer.Page p = pdf.openPage(i); shape[i] = p.getWidth() / (float) p.getHeight(); p.close(); }
        Thread t = new Thread(this::work, "pages"); t.setPriority(Thread.NORM_PRIORITY - 1); t.start();
    }

    /** The first ones are the most urgent; whatever is not among them is forgotten. The size is that of the place for one page. */
    synchronized void want(int[] pages, int w, int h) { if (w != wide || h != high) { wide = Math.max(1, w); high = Math.max(1, h); } wanted = pages; notifyAll(); }
    synchronized Bitmap get(int page) { return have.get(page); }
    synchronized void close() { closed = true; notifyAll(); }

    private void work() {
        while (true) {
            int page = -1, w, h;
            synchronized (this) {
                while (!closed && page < 0) { for (int p : wanted) if (p >= 0 && p < count && !fits(p)) { page = p; break; } if (page < 0) try { wait(); } catch (InterruptedException e) { return; } }
                if (closed) { for (Bitmap b : have.values()) b.recycle(); have.clear(); break; }
                w = wide; h = high;
            }
            Bitmap b = null; float s = 1f;
            try {
                PdfRenderer.Page p = pdf.openPage(page); s = p.getWidth() / (float) p.getHeight(); int x = Math.max(1, Math.round(Math.min(w, h * s))), y = Math.max(1, Math.round(x / s)); b = Bitmap.createBitmap(x, y, Bitmap.Config.ARGB_8888); b.eraseColor(Color.WHITE);
                Matrix m = new Matrix(); m.setScale(x / (float) p.getWidth(), y / (float) p.getHeight()); p.render(b, null, m, PdfRenderer.Page.RENDER_MODE_FOR_DISPLAY); p.close();
            } catch (Throwable e) { android.util.Log.w("PageTurner", "page " + page, e); if (b == null) b = Bitmap.createBitmap(8, 8, Bitmap.Config.ARGB_8888); }
            synchronized (this) {
                b.setDensity(w * 7 + h); shape[page] = s; have.put(page, b);      // the density only remembers for which size it was made
                for (Iterator<Map.Entry<Integer, Bitmap>> i = have.entrySet().iterator(); i.hasNext(); ) { int k = i.next().getKey(); boolean keep = false; for (int q : wanted) keep |= q == k; if (!keep) i.remove(); }      // not recycled by hand: the screen may be drawing it just now
            }
            ready.ready();
        }
        try { pdf.close(); file.close(); } catch (Exception e) { /* it is over anyway */ }
    }
    private boolean fits(int p) { Bitmap b = have.get(p); return b != null && b.getDensity() == wide * 7 + high; }
}
