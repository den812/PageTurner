// A shelf with PDF books and the open book. Works with fingers, a remote control, a gamepad and a keyboard. Copyright (c) 2026 Denis Miroshnikov, MIT License
package it.pageturner;

import android.Manifest;
import android.app.Activity;
import android.content.Intent;
import android.content.SharedPreferences;
import android.content.pm.PackageManager;
import android.content.res.Configuration;
import android.database.Cursor;
import android.graphics.Bitmap;
import android.graphics.BitmapFactory;
import android.graphics.Color;
import android.graphics.drawable.GradientDrawable;
import android.graphics.drawable.StateListDrawable;
import android.graphics.pdf.PdfRenderer;
import android.media.AudioAttributes;
import android.media.AudioFormat;
import android.media.AudioTrack;
import android.net.Uri;
import android.os.Build;
import android.os.Bundle;
import android.os.Environment;
import android.os.ParcelFileDescriptor;
import android.provider.OpenableColumns;
import android.view.Gravity;
import android.view.KeyEvent;
import android.view.View;
import android.view.ViewGroup;
import android.view.WindowManager;
import android.widget.BaseAdapter;
import android.widget.Button;
import android.widget.FrameLayout;
import android.widget.GridView;
import android.widget.ImageView;
import android.widget.LinearLayout;
import android.widget.ScrollView;
import android.widget.SeekBar;
import android.widget.TextView;
import android.widget.Toast;
import java.io.File;
import java.io.FileOutputStream;
import java.io.InputStream;
import java.util.ArrayList;
import java.util.Arrays;
import java.util.HashMap;
import java.util.HashSet;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.Map;
import java.util.Random;
import java.util.Set;
import java.util.concurrent.ExecutorService;
import java.util.concurrent.Executors;

public class Main extends Activity implements BookView.Heard {
    private static class Book { String name; Uri uri; File file; long size; Bitmap face; boolean asked; String key() { return name + "|" + size; } }

    private FrameLayout root; private View shelf; private GridView grid; private TextView note; private final List<Book> books = new ArrayList<>(); private final BaseAdapter shown = new Shown(); private ExecutorService faces = Executors.newSingleThreadExecutor(), seek = Executors.newSingleThreadExecutor();
    private BookView book; private Pages pages; private String key; private ScrollView menu; private View veil, wheel, rPage, rZoom, rCover, rTurn, bShelf; private TextView where; private SeekBar line; private Button[] cView, cTurn, cCover, cPaper, cSound, cZoom; private SharedPreferences kept; private AudioTrack rustle; private boolean sound; private float u;

    @Override protected void onCreate(Bundle b) {
        super.onCreate(b); u = getResources().getDisplayMetrics().density; kept = getSharedPreferences("kept", 0); sound = kept.getBoolean("sound", true); if (kept.getInt("version", 1) < 2) { forgetViews(); kept.edit().putInt("version", 2).apply(); } root = new FrameLayout(this); root.setBackgroundColor(0xFF2A1C13); setContentView(root); root.setSystemUiVisibility(HIDE);
        makeShelf(); makeBook(); if (Build.VERSION.SDK_INT <= 32 && checkSelfPermission(Manifest.permission.READ_EXTERNAL_STORAGE) != PackageManager.PERMISSION_GRANTED) requestPermissions(new String[] { Manifest.permission.READ_EXTERNAL_STORAGE }, 1); look(); if (b == null) from(getIntent());
    }
    private static final int HIDE = View.SYSTEM_UI_FLAG_IMMERSIVE_STICKY | View.SYSTEM_UI_FLAG_FULLSCREEN | View.SYSTEM_UI_FLAG_HIDE_NAVIGATION | View.SYSTEM_UI_FLAG_LAYOUT_STABLE | View.SYSTEM_UI_FLAG_LAYOUT_FULLSCREEN | View.SYSTEM_UI_FLAG_LAYOUT_HIDE_NAVIGATION;
    @Override public void onWindowFocusChanged(boolean on) { super.onWindowFocusChanged(on); if (on) root.setSystemUiVisibility(HIDE); }
    @Override protected void onNewIntent(Intent i) { super.onNewIntent(i); from(i); }
    private void from(Intent i) { if (i != null && Intent.ACTION_VIEW.equals(i.getAction()) && i.getData() != null) { Book q = new Book(); q.uri = i.getData(); describe(q); open(q); } }
    @Override public void onRequestPermissionsResult(int code, String[] what, int[] how) { look(); }
    @Override protected void onStop() { super.onStop(); keep(); }
    @Override protected void onDestroy() { super.onDestroy(); if (pages != null) pages.close(); faces.shutdownNow(); seek.shutdownNow(); if (rustle != null) rustle.release(); }
    @Override public void onConfigurationChanged(Configuration c) { super.onConfigurationChanged(c); columns(); lay(); }

    // ---- the shelf
    private int dp(float v) { return Math.round(v * u); }
    private Button button(String text, View.OnClickListener what) {
        Button q = new Button(this); q.setText(text); q.setAllCaps(false); q.setTextSize(16); q.setTextColor(0xFFFFF6E6); q.setPadding(dp(16), dp(8), dp(16), dp(8)); q.setMinHeight(dp(48)); q.setStateListAnimator(null); StateListDrawable s = new StateListDrawable(); s.addState(new int[] { android.R.attr.state_focused }, box(0xFFB5722F, 0xFFFFD27A, 3)); s.addState(new int[] { android.R.attr.state_pressed }, box(0xFFB5722F, 0xFFFFD27A, 3)); s.addState(new int[] { android.R.attr.state_selected }, box(0xFF8A5526, 0xFFE9B765, 2)); s.addState(new int[0], box(0xFF543A28, 0x40FFFFFF, 1)); q.setBackground(s); q.setOnClickListener(what);
        LinearLayout.LayoutParams p = new LinearLayout.LayoutParams(-2, -2); p.setMargins(dp(5), dp(4), dp(5), dp(4)); q.setLayoutParams(p); return q;
    }
    private GradientDrawable box(int fill, int edge, int wide) { GradientDrawable g = new GradientDrawable(); g.setColor(fill); g.setCornerRadius(dp(12)); g.setStroke(dp(wide), edge); return g; }

    private void makeShelf() {
        LinearLayout all = new LinearLayout(this); all.setOrientation(LinearLayout.VERTICAL); all.setPadding(dp(24), dp(16), dp(24), 0); Flow head = new Flow(this, dp(8)); TextView t = new TextView(this); t.setText(R.string.app); t.setTextSize(26); t.setTextColor(0xFFFFE2AE); t.setPadding(0, dp(6), dp(20), dp(6)); head.addView(t);
        head.addView(button(getString(R.string.again), v -> look())); head.addView(button(getString(R.string.open), v -> choose())); Button q = button(getString(R.string.settings), v -> ask(true)); android.graphics.drawable.Drawable g = getDrawable(R.drawable.gear); g.setBounds(0, 0, dp(22), dp(22)); q.setCompoundDrawables(g, null, null, null); q.setCompoundDrawablePadding(dp(8)); head.addView(q); all.addView(head); note = new TextView(this); note.setTextSize(18); note.setTextColor(0xFFFFF6E6); note.setPadding(0, dp(24), 0, 0); all.addView(note);
        grid = new GridView(this); grid.setAdapter(shown); grid.setVerticalSpacing(dp(14)); grid.setHorizontalSpacing(dp(14)); grid.setPadding(dp(4), dp(12), dp(4), dp(24)); grid.setClipToPadding(false); StateListDrawable s = new StateListDrawable(); s.addState(new int[0], box(0x40FFD27A, 0xFFFFD27A, 3)); grid.setSelector(s); grid.setOnItemClickListener((p, v, i, id) -> open(books.get(i))); all.addView(grid, new LinearLayout.LayoutParams(-1, 0, 1f)); shelf = all; root.addView(all, new FrameLayout.LayoutParams(-1, -1)); columns();
    }
    private void columns() { grid.setNumColumns(Math.max(2, Math.round(getResources().getConfiguration().screenWidthDp / 190f))); }

    private void look() {
        note.setVisibility(View.VISIBLE); note.setText(R.string.looking); seek.execute(() -> {
            Map<String, Book> found = new LinkedHashMap<>(); for (String s : kept.getStringSet("opened", new HashSet<>())) { Book q = new Book(); q.uri = Uri.parse(s); if (describe(q)) found.put(q.key(), q); }
            Set<File> roots = new HashSet<>(); File own = getExternalFilesDir(null); if (own != null) roots.add(own); roots.add(Environment.getExternalStorageDirectory()); File[] sticks = new File("/storage").listFiles(); if (sticks != null) for (File f : sticks) if (!f.getName().equals("self") && !f.getName().equals("emulated")) roots.add(f); for (File f : getExternalFilesDirs(null)) if (f != null) { String p = f.getPath(); int i = p.indexOf("/Android/"); if (i > 0) roots.add(new File(p.substring(0, i))); }
            for (File f : roots) walk(f, 0, found); List<Book> list = new ArrayList<>(found.values()); String last = kept.getString("last", ""); list.sort((a, b) -> a.key().equals(last) != b.key().equals(last) ? (a.key().equals(last) ? -1 : 1) : a.name.compareToIgnoreCase(b.name));
            runOnUiThread(() -> { books.clear(); books.addAll(list); shown.notifyDataSetChanged(); note.setText(R.string.none); note.setVisibility(list.isEmpty() ? View.VISIBLE : View.GONE); if (book.getVisibility() != View.VISIBLE && !list.isEmpty()) grid.requestFocus(); });
        });
    }
    private void walk(File dir, int deep, Map<String, Book> into) {
        File[] all = dir.listFiles(); if (all == null || deep > 7 || into.size() > 500) return; Arrays.sort(all); for (File f : all) { String n = f.getName(); if (n.startsWith(".")) continue; if (f.isDirectory()) { if (!n.equals("Android") || deep > 0) walk(f, deep + 1, into); } else if (n.toLowerCase().endsWith(".pdf")) { Book q = new Book(); q.file = f; q.name = n; q.size = f.length(); if (!into.containsKey(q.key())) into.put(q.key(), q); } }
    }
    private boolean describe(Book q) {
        if ("file".equals(q.uri.getScheme())) { q.file = new File(q.uri.getPath()); q.name = q.file.getName(); q.size = q.file.length(); return q.file.canRead(); }
        try (Cursor c = getContentResolver().query(q.uri, null, null, null, null)) { if (c == null || !c.moveToFirst()) { q.name = "PDF"; return false; } int n = c.getColumnIndex(OpenableColumns.DISPLAY_NAME), s = c.getColumnIndex(OpenableColumns.SIZE); q.name = n < 0 ? "PDF" : c.getString(n); q.size = s < 0 ? 0 : c.getLong(s); return true; } catch (Exception e) { q.name = "PDF"; return false; }
    }
    private void choose() { Intent i = new Intent(Intent.ACTION_OPEN_DOCUMENT); i.addCategory(Intent.CATEGORY_OPENABLE); i.setType("application/pdf"); try { startActivityForResult(i, 2); } catch (Exception e) { say(R.string.nowin); } }
    @Override protected void onActivityResult(int code, int how, Intent i) {
        if (code != 2 || how != RESULT_OK || i == null || i.getData() == null) return; Uri a = i.getData(); try { getContentResolver().takePersistableUriPermission(a, Intent.FLAG_GRANT_READ_URI_PERMISSION); Set<String> s = new HashSet<>(kept.getStringSet("opened", new HashSet<>())); s.add(a.toString()); kept.edit().putStringSet("opened", s).apply(); } catch (Exception e) { /* it opens now, but will not stay on the shelf */ } Book q = new Book(); q.uri = a; describe(q); open(q); look();
    }
    private void say(int what) { Toast.makeText(this, what, Toast.LENGTH_LONG).show(); }

    private class Shown extends BaseAdapter {
        @Override public int getCount() { return books.size(); } @Override public Object getItem(int i) { return books.get(i); } @Override public long getItemId(int i) { return i; }
        @Override public View getView(int i, View v, ViewGroup on) {
            LinearLayout c = (LinearLayout) v; if (c == null) { c = new LinearLayout(Main.this); c.setOrientation(LinearLayout.VERTICAL); c.setPadding(dp(10), dp(10), dp(10), dp(8)); ImageView p = new ImageView(Main.this); p.setScaleType(ImageView.ScaleType.FIT_CENTER); c.addView(p, new LinearLayout.LayoutParams(-1, dp(150))); TextView t = new TextView(Main.this); t.setTextSize(14); t.setTextColor(0xFFFFF6E6); t.setGravity(Gravity.CENTER); t.setMaxLines(2); t.setMinLines(2); t.setPadding(0, dp(6), 0, 0); c.addView(t); }
            Book q = books.get(i); ((ImageView) c.getChildAt(0)).setImageBitmap(q.face); ((TextView) c.getChildAt(1)).setText(q.name.replaceAll("(?i)\\.pdf$", "").replace('_', ' ')); if (q.face == null && !q.asked) { q.asked = true; faces.execute(() -> face(q)); } return c;
        }
    }
    /** The first page as a small picture; it is drawn once and kept. */
    private void face(Book q) {
        File f = new File(getCacheDir(), Integer.toHexString(q.key().hashCode()) + ".jpg"); Bitmap b = f.exists() ? BitmapFactory.decodeFile(f.getPath()) : null;
        if (b == null) try (ParcelFileDescriptor d = reach(q); PdfRenderer r = new PdfRenderer(d); PdfRenderer.Page p = r.openPage(0)) { int h = dp(150), w = Math.max(1, h * p.getWidth() / p.getHeight()); b = Bitmap.createBitmap(w, h, Bitmap.Config.ARGB_8888); b.eraseColor(Color.WHITE); p.render(b, null, null, PdfRenderer.Page.RENDER_MODE_FOR_DISPLAY); try (FileOutputStream o = new FileOutputStream(f)) { b.compress(Bitmap.CompressFormat.JPEG, 88, o); } } catch (Throwable e) { return; }
        Bitmap done = b; runOnUiThread(() -> { q.face = done; shown.notifyDataSetChanged(); });
    }
    /** The renderer jumps to and fro in the file; what comes from a cloud is copied first. */
    private ParcelFileDescriptor reach(Book q) throws Exception {
        if (q.file != null) return ParcelFileDescriptor.open(q.file, ParcelFileDescriptor.MODE_READ_ONLY); ParcelFileDescriptor d = getContentResolver().openFileDescriptor(q.uri, "r"); if (d != null && d.getStatSize() > 0) try { android.system.Os.lseek(d.getFileDescriptor(), 0, android.system.OsConstants.SEEK_SET); return d; } catch (Exception e) { d.close(); }
        File f = File.createTempFile("book", ".pdf", getCacheDir()); try (InputStream i = getContentResolver().openInputStream(q.uri); FileOutputStream o = new FileOutputStream(f)) { byte[] b = new byte[65536]; int n; while ((n = i.read(b)) > 0) o.write(b, 0, n); } ParcelFileDescriptor p = ParcelFileDescriptor.open(f, ParcelFileDescriptor.MODE_READ_ONLY); f.delete(); return p;
    }

    // ---- the open book
    private static final int[] VIEWS = { BookView.AUTO, BookView.READ, BookView.ONE, BookView.TWO, BookView.FOLD }, VIEW = { R.string.v0, R.string.v4, R.string.v1, R.string.v2, R.string.v3 }, PAPER = { R.string.p0, R.string.p1, R.string.p2, R.string.p3 }, YES = { R.string.yes, R.string.no }; private static final float[] SIZES = { 1f, 1.5f, 2f };
    private interface Taken { void take(int i); }

    private void makeBook() {
        book = new BookView(this); book.heard = this; book.setVisibility(View.GONE); book.setPaper(kept.getInt("paper", 1)); book.setSlip(kept.getBoolean("slip", false)); root.addView(book, new FrameLayout.LayoutParams(-1, -1));
        ImageView w = new ImageView(this); w.setImageResource(R.drawable.gear); w.setPadding(dp(11), dp(11), dp(11), dp(11)); w.setBackground(box(0xCC2A1C13, 0x80FFD27A, 1)); w.setContentDescription(getString(R.string.settings)); w.setOnClickListener(v -> ask(true)); w.setFocusable(false); w.setVisibility(View.GONE); FrameLayout.LayoutParams p = new FrameLayout.LayoutParams(dp(46), dp(46), Gravity.TOP | Gravity.RIGHT); p.setMargins(0, dp(10), dp(10), 0); root.addView(w, p); wheel = w;
        veil = new View(this); veil.setOnClickListener(v -> ask(false)); veil.setFocusable(false); veil.setVisibility(View.GONE); root.addView(veil, new FrameLayout.LayoutParams(-1, -1)); makeSettings();
    }

    // ---- the settings: every choice can be seen at once, the taken one is lit
    private void makeSettings() {
        LinearLayout all = new LinearLayout(this); all.setOrientation(LinearLayout.VERTICAL); all.setPadding(dp(16), dp(10), dp(16), dp(14)); LinearLayout head = new LinearLayout(this); head.setGravity(Gravity.CENTER_VERTICAL); TextView t = words(getString(R.string.settings), 21, 0xFFFFE2AE); head.addView(t, new LinearLayout.LayoutParams(0, -2, 1f)); head.addView(bShelf = button("◀  " + getString(R.string.shelf), v -> close())); head.addView(button(getString(R.string.close), v -> ask(false))); all.addView(head);
        LinearLayout pg = new LinearLayout(this); pg.setGravity(Gravity.CENTER_VERTICAL); where = words("", 17, 0xFFFFF6E6); where.setMinWidth(dp(96)); pg.addView(where); line = new SeekBar(this); line.setPadding(dp(16), dp(12), dp(16), dp(12)); pg.addView(line, new LinearLayout.LayoutParams(0, -2, 1f)); line.setOnSeekBarChangeListener(new SeekBar.OnSeekBarChangeListener() { public void onProgressChanged(SeekBar s, int p, boolean me) { if (me) { book.goTo(p); where.setText(book.where()); } } public void onStartTrackingTouch(SeekBar s) { } public void onStopTrackingTouch(SeekBar s) { } }); rPage = row(all, R.string.page, pg);
        cView = chips(all, R.string.view, texts(VIEW), i -> { if (pages != null) book.setView(VIEWS[i]); else { forgetViews(); kept.edit().putInt("view0", VIEWS[i]).apply(); } });
        cTurn = chips(all, R.string.turning, texts(new int[] { R.string.t0, R.string.t1 }), i -> { book.setSlip(i == 1); kept.edit().putBoolean("slip", i == 1).apply(); }); rTurn = (View) cTurn[0].getParent().getParent();
        cPaper = chips(all, R.string.paper, texts(PAPER), i -> { book.setPaper(i); kept.edit().putInt("paper", i).apply(); });
        cCover = chips(all, R.string.cover, texts(YES), i -> { if (pages != null) book.setApart(i == 0); else { forgetViews(); kept.edit().putBoolean("cover0", i == 0).apply(); } }); rCover = (View) cCover[0].getParent().getParent();
        cZoom = chips(all, R.string.zoom, new String[] { "100%", "150%", "200%" }, i -> book.zoomTo(SIZES[i], book.getWidth() / 2f, book.getHeight() / 2f)); rZoom = (View) cZoom[0].getParent().getParent();
        cSound = chips(all, R.string.sound, texts(YES), i -> { sound = i == 0; kept.edit().putBoolean("sound", sound).apply(); if (sound) turned(); });
        String version = ""; try { version = " " + getPackageManager().getPackageInfo(getPackageName(), 0).versionName; } catch (Exception e) { /* then without the number */ } TextView by = words(getString(R.string.app) + version + "\n" + getString(R.string.by), 13, 0xFFCDB996); by.setPadding(0, dp(14), 0, 0); all.addView(by);
        menu = new ScrollView(this); menu.setBackground(box(0xF22A1C13, 0x60FFD27A, 1)); menu.addView(all); menu.setVisibility(View.GONE); menu.setClickable(true); menu.setFocusable(false); root.addView(menu); lay();
    }
    /** At the side of a wide screen, at the bottom of a tall one: the page stays in sight. */
    private void lay() {
        Configuration c = getResources().getConfiguration(); boolean wide = c.screenWidthDp > c.screenHeightDp; FrameLayout.LayoutParams p = new FrameLayout.LayoutParams(wide ? dp(Math.min(430, c.screenWidthDp * .62f)) : -1, -2, wide ? Gravity.RIGHT | Gravity.CENTER_VERTICAL : Gravity.BOTTOM); p.setMargins(dp(10), dp(10), dp(10), dp(10)); menu.setLayoutParams(p);
    }
    private TextView words(String s, int size, int color) { TextView t = new TextView(this); t.setText(s); t.setTextSize(size); t.setTextColor(color); return t; }
    private String[] texts(int[] of) { String[] s = new String[of.length]; for (int i = 0; i < s.length; i++) s[i] = getString(of[i]); return s; }
    private View row(LinearLayout into, int name, View what) { LinearLayout r = new LinearLayout(this); r.setOrientation(LinearLayout.VERTICAL); TextView t = words(getString(name), 14, 0xFFE9B765); t.setPadding(0, dp(10), 0, dp(4)); r.addView(t); r.addView(what, new LinearLayout.LayoutParams(-1, -2)); into.addView(r, new LinearLayout.LayoutParams(-1, -2)); return r; }
    private Button[] chips(LinearLayout into, int name, String[] texts, Taken what) {
        Flow f = new Flow(this, dp(7)); Button[] b = new Button[texts.length]; for (int i = 0; i < b.length; i++) { int k = i; b[i] = button(texts[i], v -> { what.take(k); if (pages != null) keep(); tell(); }); b[i].setTextSize(15); b[i].setMinHeight(dp(42)); b[i].setMinimumHeight(dp(42)); b[i].setMinWidth(dp(56)); b[i].setMinimumWidth(dp(56)); b[i].setPadding(dp(13), dp(5), dp(13), dp(5)); f.addView(b[i]); } row(into, name, f); return b;
    }
    private static void light(Button[] b, int on) { for (int i = 0; i < b.length; i++) b[i].setSelected(i == on); }
    private void forgetViews() { SharedPreferences.Editor e = kept.edit(); for (String k : kept.getAll().keySet()) if (k.startsWith("view|")) e.remove(k); e.apply(); }

    private void tell() {
        boolean on = pages != null; int v = on ? book.view() : kept.getInt("view0", BookView.AUTO), k = 0; for (int i = 0; i < VIEWS.length; i++) if (VIEWS[i] == v) k = i; light(cView, k); light(cPaper, book.paper()); light(cTurn, book.slip() ? 1 : 0); rTurn.setVisibility(on ? book.mode() == BookView.READ ? View.VISIBLE : View.GONE : v == BookView.AUTO || v == BookView.READ ? View.VISIBLE : View.GONE); light(cSound, sound ? 0 : 1); light(cCover, (on ? book.apart() : kept.getBoolean("cover0", true)) ? 0 : 1); float z = book.zoom(); light(cZoom, z < 1.25f ? 0 : z < 1.75f ? 1 : 2);
        rPage.setVisibility(on ? View.VISIBLE : View.GONE); rZoom.setVisibility(on ? View.VISIBLE : View.GONE); bShelf.setVisibility(on ? View.VISIBLE : View.GONE); rCover.setVisibility(!on || book.pairs() ? View.VISIBLE : View.GONE); if (on) { where.setText(book.where()); line.setMax(pages.count - 1); line.setKeyProgressIncrement(Math.max(1, pages.count / 40)); line.setProgress(book.page()); }
    }
    private void open(Book q) {
        if (menu.getVisibility() == View.VISIBLE) ask(false); Pages p; try { p = new Pages(reach(q), book); } catch (Throwable e) { android.util.Log.w("PageTurner", "open", e); say(R.string.bad); return; } keep(); if (pages != null) pages.close(); pages = p; key = q.key(); kept.edit().putString("last", key).apply(); int page = Math.min(kept.getInt("page|" + key, 0), p.count - 1); String how = kept.getString("view|" + key, kept.getInt("view0", BookView.AUTO) + "|" + (kept.getBoolean("cover0", true) ? 1 : 0)); book.setView(Character.digit(how.charAt(0), 10)); book.setApart(how.endsWith("1"));
        shelf.setVisibility(View.GONE); book.setVisibility(View.VISIBLE); wheel.setVisibility(View.VISIBLE); wheel.setAlpha(.95f); wheel.animate().alpha(.35f).setStartDelay(6000).setDuration(1500).start(); int told = kept.getInt("told", 0); if (told < 3) { kept.edit().putInt("told", told + 1).apply(); say(R.string.hint); } book.later(page); book.show(p, page); book.requestFocus(); getWindow().addFlags(WindowManager.LayoutParams.FLAG_KEEP_SCREEN_ON);
    }
    private void keep() { if (pages != null && key != null) kept.edit().putInt("page|" + key, book.page()).putString("view|" + key, book.view() + "|" + (book.apart() ? 1 : 0)).apply(); }
    private void close() { keep(); getWindow().clearFlags(WindowManager.LayoutParams.FLAG_KEEP_SCREEN_ON); if (menu.getVisibility() == View.VISIBLE) ask(false); wheel.animate().cancel(); wheel.setVisibility(View.GONE); book.setVisibility(View.GONE); if (pages != null) pages.close(); pages = null; key = null; shelf.setVisibility(View.VISIBLE); grid.requestFocus(); }
    /** The settings come and go; meanwhile a remote control cannot wander off to what lies behind. */
    private void ask(boolean on) {
        if (on) tell(); menu.setVisibility(on ? View.VISIBLE : View.GONE); veil.setVisibility(on ? View.VISIBLE : View.GONE); boolean open = pages != null; if (open) wheel.setVisibility(on ? View.GONE : View.VISIBLE); ((ViewGroup) shelf).setDescendantFocusability(on ? ViewGroup.FOCUS_BLOCK_DESCENDANTS : ViewGroup.FOCUS_BEFORE_DESCENDANTS); book.setFocusable(!on);
        if (on) { menu.scrollTo(0, 0); for (Button b : cView) if (b.isSelected()) b.requestFocus(); } else if (open) { book.requestFocus(); keep(); } else grid.requestFocus();
    }
    @Override public void middle() { ask(menu.getVisibility() != View.VISIBLE); }
    @Override public void moved() { if (pages != null && menu != null && menu.getVisibility() == View.VISIBLE) where.setText(book.where()); }
    @Override public void onBackPressed() { if (menu.getVisibility() == View.VISIBLE) ask(false); else if (book.getVisibility() != View.VISIBLE) super.onBackPressed(); else if (book.zoom() > 1f) book.zoomTo(1f, 0, 0); else close(); }

    /** While the menu is away the keys belong to the book. */
    @Override public boolean dispatchKeyEvent(KeyEvent e) {
        if (book.getVisibility() != View.VISIBLE || menu.getVisibility() == View.VISIBLE) return super.dispatchKeyEvent(e); int by = 0, x = 0, y = 0; boolean ok = false, near = book.zoom() > 1f;
        switch (e.getKeyCode()) {
            case KeyEvent.KEYCODE_DPAD_RIGHT: if (near) x = -1; else by = 1; break; case KeyEvent.KEYCODE_DPAD_LEFT: if (near) x = 1; else by = -1; break; case KeyEvent.KEYCODE_DPAD_UP: if (near) y = 1; else ok = true; break; case KeyEvent.KEYCODE_DPAD_DOWN: if (near) y = -1; else ok = true; break;
            case KeyEvent.KEYCODE_PAGE_DOWN: case KeyEvent.KEYCODE_BUTTON_R1: case KeyEvent.KEYCODE_BUTTON_R2: case KeyEvent.KEYCODE_SPACE: case KeyEvent.KEYCODE_MEDIA_NEXT: case KeyEvent.KEYCODE_MEDIA_FAST_FORWARD: case KeyEvent.KEYCODE_CHANNEL_UP: by = 1; break;
            case KeyEvent.KEYCODE_PAGE_UP: case KeyEvent.KEYCODE_BUTTON_L1: case KeyEvent.KEYCODE_BUTTON_L2: case KeyEvent.KEYCODE_MEDIA_PREVIOUS: case KeyEvent.KEYCODE_MEDIA_REWIND: case KeyEvent.KEYCODE_CHANNEL_DOWN: by = -1; break;
            case KeyEvent.KEYCODE_DPAD_CENTER: case KeyEvent.KEYCODE_ENTER: case KeyEvent.KEYCODE_MENU: case KeyEvent.KEYCODE_BUTTON_A: case KeyEvent.KEYCODE_BUTTON_START: ok = true; break; case KeyEvent.KEYCODE_BUTTON_B: if (e.getAction() == KeyEvent.ACTION_UP) onBackPressed(); return true;
            default: return super.dispatchKeyEvent(e);
        }
        if (e.getAction() != KeyEvent.ACTION_DOWN) return true; if (x != 0 || y != 0) book.move(x, y); else if (by != 0 && (e.getRepeatCount() == 0 || e.getRepeatCount() % 5 == 0)) book.step(by); else if (ok && e.getRepeatCount() == 0) ask(true); return true;
    }

    /** Paper: noise that swells, gets brighter and falls. Made here, so there is nothing to download. */
    @Override public void turned() {
        if (!sound) return; try {
            if (rustle == null) { int rate = 22050, n = rate * 55 / 100; short[] s = new short[n]; Random r = new Random(3); float lo = 0, hi = 0, crack = 0; for (int i = 0; i < n; i++) { float t = i / (float) n, v = r.nextFloat() * 2 - 1, open = .10f + .5f * (float) Math.sin(Math.PI * t); lo += (v - lo) * open; hi += (lo - hi) * .06f; if (r.nextInt(900) == 0) crack = 1f; crack *= .97f; float loud = (float) Math.pow(Math.sin(Math.PI * Math.pow(t, .7)), 2) * (.75f + .25f * (float) Math.sin(t * 40)); s[i] = (short) (Math.max(-1f, Math.min(1f, (lo - hi) * loud * (.34f + crack * .5f))) * 15000); }
                rustle = new AudioTrack.Builder().setAudioAttributes(new AudioAttributes.Builder().setUsage(AudioAttributes.USAGE_MEDIA).setContentType(AudioAttributes.CONTENT_TYPE_SONIFICATION).build()).setAudioFormat(new AudioFormat.Builder().setEncoding(AudioFormat.ENCODING_PCM_16BIT).setSampleRate(rate).setChannelMask(AudioFormat.CHANNEL_OUT_MONO).build()).setTransferMode(AudioTrack.MODE_STATIC).setBufferSizeInBytes(n * 2).build(); rustle.write(s, 0, n); }
            if (rustle.getPlayState() == AudioTrack.PLAYSTATE_PLAYING) rustle.stop(); rustle.reloadStaticData(); rustle.play();
        } catch (Exception e) { sound = false; }
    }
}
