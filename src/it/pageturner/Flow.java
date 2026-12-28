// Puts its children next to each other and begins a new line when there is no room left. Copyright (c) 2026 Denis Miroshnikov, MIT License
package it.pageturner;

import android.content.Context;
import android.view.View;
import android.view.ViewGroup;

class Flow extends ViewGroup {
    private final int gap; private int wide, high;
    Flow(Context c, int gap) { super(c); this.gap = gap; }
    @Override protected void onMeasure(int w, int h) { int room = MeasureSpec.getMode(w) == MeasureSpec.UNSPECIFIED ? 1 << 20 : MeasureSpec.getSize(w); go(room, false); setMeasuredDimension(resolveSize(wide, w), resolveSize(high, h)); }
    @Override protected void onLayout(boolean changed, int l, int t, int r, int b) { go(r - l, true); }
    private void go(int room, boolean put) {
        int x = 0, y = 0, line = 0; wide = 0; for (int i = 0; i < getChildCount(); i++) {
            View c = getChildAt(i); if (c.getVisibility() == GONE) continue; if (!put) c.measure(MeasureSpec.makeMeasureSpec(room, MeasureSpec.AT_MOST), MeasureSpec.makeMeasureSpec(0, MeasureSpec.UNSPECIFIED)); int w = c.getMeasuredWidth(), h = c.getMeasuredHeight();
            if (x > 0 && x + w > room) { x = 0; y += line + gap; line = 0; } if (put) c.layout(x, y, x + w, y + h); x += w + gap; wide = Math.max(wide, x - gap); line = Math.max(line, h);
        } high = y + line;
    }
}
