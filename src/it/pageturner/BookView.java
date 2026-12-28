// The open book. For reading: two flat pages side by side, no fold and no shadow while they lie still; they turn or slide. As a book: paper on a table, a fold in the middle, a page that is turned by its corner. Copyright (c) 2026 Denis Miroshnikov, MIT License
package it.pageturner;

import android.content.Context;
import android.graphics.Bitmap;
import android.graphics.BitmapShader;
import android.graphics.Canvas;
import android.graphics.Color;
import android.graphics.LinearGradient;
import android.graphics.Matrix;
import android.graphics.Paint;
import android.graphics.Path;
import android.graphics.PorterDuff;
import android.graphics.PorterDuffXfermode;
import android.graphics.RadialGradient;
import android.graphics.Rect;
import android.graphics.RectF;
import android.graphics.Shader;
import android.os.SystemClock;
import android.view.MotionEvent;
import android.view.ScaleGestureDetector;
import android.view.VelocityTracker;
import android.view.View;
import android.view.ViewConfiguration;
import java.util.Random;

class BookView extends View implements Pages.Ready {
    interface Heard { void turned(); void middle(); void moved(); }
    static final int AUTO = 0, ONE = 1, TWO = 2, FOLD = 3, READ = 4; static final int[] TINT = { 0xFFFFFFFF, 0xFFFCF4E2, 0xFFF0DEBA, 0xFF9C8E78 };

    private Pages pages; private int view = AUTO, paper = 1; private boolean apart = true, slip; private int at; Heard heard;
    // the place of the book
    private float spine, top, cw, ch, gap; private boolean twice; private final RectF left = new RectF(), right = new RectF();
    // the page that is being turned lies between spread "turn" and turn + 1; its corner is at px, py
    private int turn = -1; private float px, py, cy; private boolean finger, onward; private long began; private float fromX, fromY, toX, lift; private int lasts;
    private float zoom = 1f, panX, panY; private final ScaleGestureDetector pinch; private VelocityTracker speed; private float downX, downY, lastX, lastY; private boolean moved, pinched; private final int slop;

    private final Paint ink = new Paint(Paint.FILTER_BITMAP_FLAG | Paint.ANTI_ALIAS_FLAG), grain = new Paint(), tint = new Paint(), plain = new Paint(Paint.ANTI_ALIAS_FLAG), shade = new Paint(Paint.ANTI_ALIAS_FLAG), table = new Paint(); private final Path a = new Path(), b = new Path(), c = new Path(); private final Matrix m = new Matrix(), m2 = new Matrix(); private final Rect src = new Rect(); private final RectF dst = new RectF();

    BookView(Context x) {
        super(x); slop = ViewConfiguration.get(x).getScaledTouchSlop(); setFocusable(true); setDefaultFocusHighlightEnabled(false); setPaper(paper);
        pinch = new ScaleGestureDetector(x, new ScaleGestureDetector.SimpleOnScaleGestureListener() { @Override public boolean onScale(ScaleGestureDetector d) { pinched = true; zoomTo(zoom * d.getScaleFactor(), d.getFocusX(), d.getFocusY()); return true; } });
    }

    // ---- which pages lie open
    void show(Pages p, int page) { pages = p; turn = -1; zoom = 1f; panX = panY = 0f; place(); at = Math.max(0, Math.min(spreads() - 1, spreadOf(page))); ask(); invalidate(); }
    int mode() { return view != AUTO ? view : getWidth() > getHeight() ? READ : ONE; }
    /** The pages slide away instead of turning. */
    boolean slips() { return slip && mode() == READ; } boolean slip() { return slip; } void setSlip(boolean v) { slip = v; again(pages == null ? 0 : page()); }
    /** Two different pages lie open. */
    boolean pairs() { int k = mode(); return k == TWO || k == READ; }
    int spreads() { int n = pages.count; return !pairs() ? n : apart ? n / 2 + 1 : (n + 1) / 2; }
    int spreadOf(int page) { return !pairs() ? page : apart ? (page + 1) / 2 : page / 2; }
    /** The pages of a spread, -1: there is none. In the folded view both halves are the same page. */
    int leftOf(int s) { int i = !pairs() ? s : apart ? 2 * s - 1 : 2 * s; return s >= 0 && i >= 0 && i < pages.count && mode() != ONE ? i : -1; }
    int rightOf(int s) { int i = !pairs() ? s : apart ? 2 * s : 2 * s + 1; return s >= 0 && i >= 0 && i < pages.count ? i : -1; }
    int page() { int l = leftOf(at); return l >= 0 ? l : Math.max(0, rightOf(at)); }
    String where() { int l = leftOf(at), r = rightOf(at); return (l >= 0 && r >= 0 && l != r ? (l + 1) + "–" + (r + 1) : "" + (page() + 1)) + " / " + pages.count; }
    int view() { return view; } int paper() { return paper; } boolean apart() { return apart; } float zoom() { return zoom; }
    void setView(int v) { int p = pages == null ? 0 : page(); view = v; again(p); } void setApart(boolean v) { int p = pages == null ? 0 : page(); apart = v; again(p); }
    void goTo(int page) { turn = -1; at = spreadOf(page); ask(); invalidate(); }
    private void again(int page) { if (pages != null) show(pages, page); }
    void setPaper(int p) {
        paper = p; int n = 256; int[] px = new int[n * n]; float[] g = new float[n * n]; Random r = new Random(7); for (int i = 0; i < g.length; i++) g[i] = r.nextFloat() * .35f;
        for (int k = 0; k < 420; k++) { float x = r.nextInt(n), y = r.nextInt(n), w = r.nextFloat() * 6.28f, d = r.nextFloat() < .5f ? .5f : -.4f; for (int i = 0; i < 14; i++) { g[((int) y & 255) * n + ((int) x & 255)] += d * .5f; x += Math.cos(w); y += Math.sin(w); w += (r.nextFloat() - .5f) * .5f; } }      // fibres
        float deep = p == 0 ? .035f : p == 2 ? .10f : .06f; int t = TINT[p]; for (int i = 0; i < px.length; i++) { float v = 1f - deep * Math.max(0f, Math.min(1.4f, .3f + g[i])); px[i] = Color.rgb((int) (Color.red(t) * v), (int) (Color.green(t) * v), (int) (Color.blue(t) * v)); }
        grain.setShader(new BitmapShader(Bitmap.createBitmap(px, n, n, Bitmap.Config.ARGB_8888), Shader.TileMode.REPEAT, Shader.TileMode.REPEAT)); grain.setXfermode(new PorterDuffXfermode(PorterDuff.Mode.MULTIPLY)); tint.setColor(t); tint.setXfermode(new PorterDuffXfermode(PorterDuff.Mode.MULTIPLY)); invalidate();
    }

    private void place() {
        int w = getWidth(), h = getHeight(); if (pages == null || w == 0 || h == 0) return; int k = mode(); twice = k != ONE; float s = pages.shape[pages.count > 1 ? 1 : 0]; if (k == FOLD) s /= 2f; boolean flat = k == READ; gap = slips() ? Math.max(4f, w * .008f) : 0f; float room = flat ? w * .994f - gap : w * .965f, tall = h * (flat ? .99f : .955f); ch = Math.min(tall, room / (twice ? 2f * s : s)); cw = ch * s; top = (h - ch) / 2f; spine = twice ? w / 2f : (w - cw) / 2f; left.set(spine - gap / 2f - cw, top, spine - gap / 2f, top + ch); right.set(spine + gap / 2f, top, spine + gap / 2f + cw, top + ch);
        table.setShader(new RadialGradient(w / 2f, h * .45f, Math.max(w, h) * .75f, paper == 3 ? 0xFF2B2420 : 0xFF6B4F38, paper == 3 ? 0xFF0C0A09 : 0xFF2A1C13, Shader.TileMode.CLAMP));
    }
    @Override protected void onSizeChanged(int w, int h, int ow, int oh) { if (pages != null) { int p = ow == 0 ? asked : page(); show(pages, p); } }
    private int asked; void later(int page) { asked = page; }

    private void ask() {
        if (pages == null || cw == 0) return; asked = page(); int[] order = { rightOf(at), leftOf(at), leftOf(at + 1), rightOf(at + 1), leftOf(at - 1), rightOf(at - 1), leftOf(at + 2), rightOf(at + 2) }; float big = zoom > 1.3f ? Math.min(2.2f, zoom) : 1f; if (big > 1f) order = new int[] { rightOf(at), leftOf(at) }; int w = Math.round(cw * (mode() == FOLD ? 2f : 1f) * big); w = Math.min(w, 3600); pages.want(order, w, Math.round(ch * big)); if (heard != null) heard.moved();
    }
    @Override public void ready() { postInvalidate(); }

    // ---- turning
    boolean turning() { return turn >= 0; }
    /** One page on or back, from a key or a touch at the edge. */
    void step(int by) {
        if (pages == null || cw == 0) return; boolean quick = turning(); if (quick) settle(); int s = by > 0 ? at : at - 1; if (s < 0 || s + 1 >= spreads()) { invalidate(); return; }
        if (zoom > 1f) zoomTo(1f, 0, 0); turn = s; cy = top + ch; finger = false; run(by > 0 ? spine + cw - 1f : spine - cw, cy, by > 0, slips() ? (quick ? 160 : 300) : quick ? 330 : 780); if (heard != null) heard.turned();
    }
    private void run(float x, float y, boolean on, int ms) { px = fromX = x; py = fromY = y; onward = on; toX = on ? spine - cw : spine + cw; lift = Math.abs(toX - fromX) / (2f * cw) * ch * .16f * (cy > top + ch / 2f ? -1f : 1f); lasts = Math.max(160, (int) (ms * Math.sqrt(Math.abs(toX - fromX) / (2f * cw)))); began = SystemClock.uptimeMillis(); finger = false; postInvalidateOnAnimation(); }
    private void settle() { if (turn < 0) return; at = onward ? turn + 1 : turn; turn = -1; ask(); }
    private void tick() {
        if (turn < 0 || finger) return; float t = Math.min(1f, (SystemClock.uptimeMillis() - began) / (float) lasts), e = t < .5f ? 2f * t * t : 1f - 2f * (1f - t) * (1f - t); px = fromX + (toX - fromX) * e; py = fromY + (cy - fromY) * e + (float) Math.sin(Math.PI * e) * lift; if (t >= 1f) settle(); else postInvalidateOnAnimation();
    }
    /** Paper does not stretch: the corner stays within reach of both ends of the fold in the middle. */
    private void hold() {
        for (int i = 0; i < 3; i++) { float oy = cy > top + ch / 2f ? top : top + ch; near(spine, cy, cw); near(spine, oy, (float) Math.hypot(cw, ch)); }
    }
    private void near(float x, float y, float r) { float dx = px - x, dy = py - y, d = (float) Math.hypot(dx, dy); if (d > r) { px = x + dx / d * r; py = y + dy / d * r; } }

    // ---- drawing
    @Override protected void onDraw(Canvas g) {
        if (mode() == READ) { g.drawColor(paper == 3 ? 0xFF0B0A09 : 0xFF23201D); if (pages == null || cw == 0) return; tick(); g.save(); g.translate(panX, panY); g.scale(zoom, zoom); if (slips()) flat(g); else book(g); g.restore(); return; }
        g.drawPaint(table); if (pages == null || cw == 0) return; tick(); g.save(); g.translate(panX, panY); g.scale(zoom, zoom); book(g); g.restore();
    }
    private void book(Canvas g) {
        float slide = slide(at); if (turn >= 0) { float done = Math.max(0f, Math.min(1f, (spine + cw - px) / (2f * cw))); slide = slide(turn) + (slide(turn + 1) - slide(turn)) * done; } g.translate(slide, 0f);
        int s = turn >= 0 ? turn : at, l = leftOf(s), r = rightOf(turn >= 0 ? s + 1 : s); if (mode() != READ) under(g, s, l, r);
        if (l >= 0) side(g, l, left, true); if (r >= 0) side(g, r, right, false); if (turn >= 0) flap(g, s);
    }
    /** A closed book lies in the middle of the table. */
    private float slide(int s) { float d = (cw + gap) / 2f; return !twice ? 0f : leftOf(s) < 0 ? -d : rightOf(s) < 0 ? d : 0f; }

    // ---- for reading: whole pages next to each other, no fold, no shadow; when they slide, the next two push the old ones away
    private void flat(Canvas g) {
        if (turn < 0) { pair(g, at, 0f); return; } float w = getWidth(), done = Math.max(0f, Math.min(1f, (spine + cw - px) / (2f * cw))); pair(g, turn, -w * done); pair(g, turn + 1, w * (1f - done));
    }
    private void pair(Canvas g, int s, float dx) { g.save(); g.translate(dx + slide(s), 0f); int l = leftOf(s), r = rightOf(s); if (l >= 0) sheet(g, l, left); if (r >= 0) sheet(g, r, right); g.restore(); }
    private void sheet(Canvas g, int page, RectF r) {
        plain.setStyle(Paint.Style.FILL); Bitmap p = pages.get(page); if (p == null || p.isRecycled()) { plain.setColor(TINT[paper]); g.drawRect(r, plain); return; } src.set(0, 0, p.getWidth(), p.getHeight()); fit(p.getWidth() / (float) p.getHeight(), r, .5f); g.drawBitmap(p, src, dst, ink); if (paper != 0) g.drawRect(dst, tint);
    }

    /** The shadow on the table and the edges of the pages below. */
    private void under(Canvas g, int s, int l, int r) {
        boolean hasL = l >= 0, hasR = r >= 0 || turn >= 0; float x0 = hasL ? left.left : spine, x1 = hasR ? right.right : spine, u = getHeight() / 400f; plain.setStyle(Paint.Style.FILL); for (int i = 6; i > 0; i--) { plain.setColor(0x14000000); float d = i * 2.2f * u; g.drawRoundRect(x0 - d, top - d * .4f, x1 + d, top + ch + d * 1.3f, d, d, plain); }
        int n = spreads(); float most = Math.min(6f, 1.2f + n / 14f) * u, before = most * s / Math.max(1f, n - 1f), after = most - before; if (!twice) { before = 0f; after = most * (n - 1 - s) / Math.max(1f, n - 1f); }
        if (hasL) edges(g, left.left, -before, u); if (hasR) edges(g, right.right, after, u);
    }
    private void edges(Canvas g, float x, float w, float u) { int n = (int) (Math.abs(w) / (u * .55f)); for (int i = n; i > 0; i--) { float d = Math.signum(w) * i * u * .55f; plain.setColor(i % 2 == 0 ? 0xFFD9CDB6 : 0xFFF3EBDB); if (paper == 3) plain.setColor(i % 2 == 0 ? 0xFF5E564A : 0xFF7C7263); g.drawRect(Math.min(x, x + d), top + i * u * .28f, Math.max(x, x + d), top + ch - i * u * .10f, plain); } }

    private void side(Canvas g, int page, RectF r, boolean isLeft) {
        if (mode() == READ) { sheet(g, page, r); float x = isLeft ? r.right : r.left, t = Math.max(1f, getWidth() / 1400f); plain.setColor(0x50201810); g.drawRect(x - (isLeft ? t : 0f), r.top, x + (isLeft ? 0f : t), r.bottom, plain); return; }      // only a thin line says where one page ends
        plain.setColor(Color.WHITE); g.drawRect(r, plain); Bitmap p = pages.get(page); if (p != null && !p.isRecycled()) {
            if (mode() == FOLD) { int half = p.getWidth() / 2; src.set(isLeft ? 0 : half, 0, isLeft ? half : p.getWidth(), p.getHeight()); fit(p.getWidth() / 2f / p.getHeight(), r, isLeft ? 1f : 0f); } else { src.set(0, 0, p.getWidth(), p.getHeight()); fit(p.getWidth() / (float) p.getHeight(), r, .5f); }
            g.drawBitmap(p, src, dst, ink);
        }
        g.drawRect(r, grain); float w = r.width() * (twice ? .07f : .035f), x = isLeft ? r.right : r.left, d = isLeft ? -w : w; int deep = twice ? 0x482A1808 : 0x302A1808; shade.setShader(new LinearGradient(x, 0, x + d, 0, new int[] { deep, 0x162A1808, 0x00000000 }, new float[] { 0f, .3f, 1f }, Shader.TileMode.CLAMP)); g.drawRect(Math.min(x, x + d), r.top, Math.max(x, x + d), r.bottom, shade);
    }
    private void fit(float s, RectF r, float side) { float h = Math.min(r.height(), r.width() / s), w = h * s, x = r.left + (r.width() - w) * side, y = r.top + (r.height() - h) / 2f; if (Math.abs(w - r.width()) < 2f && Math.abs(h - r.height()) < 2f) dst.set(r); else dst.set(x, y, x + w, y + h); }

    private final float[] poly = new float[16], out = new float[16]; private int corners;
    /** The part of the right page on one side of the line through (mx, my); keep = 1: the side the normal looks to. */
    private int cut(float mx, float my, float nx, float ny, float keep) {
        float[] q = { right.left, right.top, right.right, right.top, right.right, right.bottom, right.left, right.bottom }; int n = 0; for (int i = 0; i < 4; i++) { float ax = q[2 * i], ay = q[2 * i + 1], bx = q[(2 * i + 2) % 8], by = q[(2 * i + 3) % 8], da = ((ax - mx) * nx + (ay - my) * ny) * keep, db = ((bx - mx) * nx + (by - my) * ny) * keep; if (da >= 0) { poly[2 * n] = ax; poly[2 * n + 1] = ay; n++; } if (da > 0 && db < 0 || da < 0 && db > 0) { float t = da / (da - db); poly[2 * n] = ax + (bx - ax) * t; poly[2 * n + 1] = ay + (by - ay) * t; n++; } } return n;
    }
    private static void path(Path p, float[] v, int n) { p.reset(); for (int i = 0; i < n; i++) if (i == 0) p.moveTo(v[0], v[1]); else p.lineTo(v[2 * i], v[2 * i + 1]); if (n > 0) p.close(); }

    private void flap(Canvas g, int s) {
        hold(); int front = rightOf(s), back = leftOf(s + 1); float cx = spine + cw, dx = cx - px, dy = cy - py, d = (float) Math.hypot(dx, dy); if (d < 1.5f) { if (front >= 0) side(g, front, right, false); return; } float nx = dx / d, ny = dy / d, mx = (px + cx) / 2f, my = (py + cy) / 2f, u = getHeight() / 400f;
        int n = cut(mx, my, nx, ny, -1f); path(a, poly, n); n = cut(mx, my, nx, ny, 1f); path(b, poly, n);      // a: what still lies, b: what is lifted
        if (n >= 3) { float w = Math.min(cw * .22f, d * .45f) + 2f * u; shade.setShader(new LinearGradient(mx, my, mx + nx * w, my + ny * w, new int[] { 0x82100800, 0x30100800, 0 }, new float[] { 0f, .4f, 1f }, Shader.TileMode.CLAMP)); g.drawPath(b, shade); }
        if (!a.isEmpty() && front >= 0) { g.save(); g.clipPath(a); side(g, front, right, false); g.restore(); } if (n < 3) return;
        float k = 2f * (mx * nx + my * ny); m.setValues(new float[] { 1 - 2 * nx * nx, -2 * nx * ny, k * nx, -2 * nx * ny, 1 - 2 * ny * ny, k * ny, 0, 0, 1 }); m.mapPoints(out, 0, poly, 0, n); path(c, out, n);
        g.save(); g.clipRect(twice ? left.left : -getWidth(), twice ? -getHeight() : top - ch, right.right, top + ch * 2f); plain.setStyle(Paint.Style.STROKE); plain.setStrokeJoin(Paint.Join.ROUND); for (int i = 5; i > 0; i--) { plain.setColor(0x12000000); plain.setStrokeWidth(i * 3.2f * u); g.drawPath(c, plain); } plain.setStyle(Paint.Style.FILL); g.restore();
        g.save(); g.clipPath(c); g.save(); m2.setValues(new float[] { -1, 0, 2 * spine, 0, 1, 0, 0, 0, 1 }); m2.postConcat(m); 
        if (twice) { g.concat(m2); if (back >= 0) side(g, back, left, true); else { plain.setColor(Color.WHITE); g.drawRect(left, plain); g.drawRect(left, grain); } }
        else { g.concat(m); plain.setColor(Color.WHITE); g.drawRect(right, plain); Bitmap p = front < 0 ? null : pages.get(front); if (p != null) { src.set(0, 0, p.getWidth(), p.getHeight()); fit(p.getWidth() / (float) p.getHeight(), right, .5f); ink.setAlpha(26); g.drawBitmap(p, src, dst, ink); ink.setAlpha(255); } g.drawRect(right, grain); }      // the other side of a single page: one can see a little through it
        g.restore(); float w = Math.min(d / 2f, cw * .34f) + u; shade.setShader(new LinearGradient(mx, my, mx - nx * w, my - ny * w, new int[] { 0x66201000, 0x0A201000, 0x38FFFFFF, 0x00FFFFFF, 0x1C201000 }, new float[] { 0f, .16f, .34f, .62f, 1f }, Shader.TileMode.CLAMP)); g.drawPath(c, shade); g.restore();
    }

    // ---- fingers
    @Override public boolean onTouchEvent(MotionEvent e) {
        if (pages == null || cw == 0) return false; pinch.onTouchEvent(e); if (speed == null) speed = VelocityTracker.obtain(); speed.addMovement(e); float x = e.getX(), y = e.getY();
        switch (e.getActionMasked()) {
            case MotionEvent.ACTION_DOWN: downX = lastX = x; downY = lastY = y; moved = pinched = false; if (turn >= 0 && !finger) settle(); break;
            case MotionEvent.ACTION_POINTER_DOWN: pinched = true; if (finger) { boolean on = !fromRight; run(px, py, on, 300); } break;
            case MotionEvent.ACTION_MOVE:
                if (pinched) { if (e.getPointerCount() == 1) { lastX = x; lastY = y; } break; } if (!moved && Math.hypot(x - downX, y - downY) > slop) { moved = true; if (zoom <= 1.02f && Math.abs(x - downX) > Math.abs(y - downY) * .8f) grab(x < downX); }
                if (finger) { drag(x, y); invalidate(); } else if (moved && zoom > 1.02f) { panX += x - lastX; panY += y - lastY; bound(); invalidate(); } lastX = x; lastY = y; break;
            case MotionEvent.ACTION_UP: case MotionEvent.ACTION_CANCEL:
                if (finger) { speed.computeCurrentVelocity(1000); float v = speed.getXVelocity(); boolean on = Math.abs(v) > getWidth() * .35f ? v < 0 : slips() ? (fromRight ? spine + cw - px > cw * .4f : px - spine + cw < cw * .4f) : px < spine; run(px, py, on, slips() ? 320 : 620); if (heard != null && on == fromRight) heard.turned(); }
                else if (!moved && !pinched && e.getActionMasked() == MotionEvent.ACTION_UP) { performClick(); float w = getWidth(); if (zoom > 1.02f || x > w * .33f && x < w * .67f) { if (heard != null) heard.middle(); } else step(x > w / 2f ? 1 : -1); }
                speed.recycle(); speed = null; if (pinched) ask(); break;
        }
        return true;
    }
    @Override public boolean performClick() { return super.performClick(); }
    private boolean fromRight; private float gain;
    private void grab(boolean on) {
        int s = on ? at : at - 1; if (s < 0 || s + 1 >= spreads()) return; turn = s; fromRight = on; cy = downY < top + ch * .38f ? top : top + ch; finger = true; float room = on ? downX - (spine - cw) : spine + cw - downX; gain = slips() ? 2f * cw / getWidth() : Math.max(1f, Math.min(4f, 2f * cw / Math.max(cw * .5f, room)));
    }
    private void drag(float x, float y) { px = Math.max(spine - cw, Math.min(spine + cw - 1f, (fromRight ? spine + cw : spine - cw) + (x - downX) * gain)); py = cy + (y - downY) * .7f; if (cy > top + ch / 2f) py = Math.min(py, cy); else py = Math.max(py, cy); }

    void zoomTo(float z, float fx, float fy) { float k = Math.max(1f, Math.min(4f, z)), r = k / zoom; panX = fx - (fx - panX) * r; panY = fy - (fy - panY) * r; zoom = k; bound(); if (zoom <= 1.01f) { zoom = 1f; panX = panY = 0f; } ask(); invalidate(); }
    void move(float dx, float dy) { panX += dx * getWidth() * .2f; panY += dy * getHeight() * .2f; bound(); invalidate(); }
    private void bound() { panX = Math.max(getWidth() * (1f - zoom), Math.min(0f, panX)); panY = Math.max(getHeight() * (1f - zoom), Math.min(0f, panY)); }
}
