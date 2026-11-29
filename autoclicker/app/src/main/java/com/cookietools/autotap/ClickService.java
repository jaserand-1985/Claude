package com.cookietools.autotap;

import android.accessibilityservice.AccessibilityService;
import android.accessibilityservice.GestureDescription;
import android.content.Context;
import android.content.SharedPreferences;
import android.graphics.Canvas;
import android.graphics.Color;
import android.graphics.Paint;
import android.graphics.Path;
import android.graphics.PixelFormat;
import android.graphics.drawable.GradientDrawable;
import android.os.Handler;
import android.os.Looper;
import android.util.DisplayMetrics;
import android.view.Gravity;
import android.view.MotionEvent;
import android.view.View;
import android.view.WindowManager;
import android.view.accessibility.AccessibilityEvent;
import android.widget.Button;
import android.widget.LinearLayout;
import android.widget.TextView;

/**
 * Accessibility service that shows a draggable crosshair and a small control
 * panel on top of every app, and taps the crosshair's spot on a timer.
 * Taps are sent with dispatchGesture, so apps see them as real finger taps.
 */
public class ClickService extends AccessibilityService {

    static final String PREFS = "autotap";
    static final String KEY_INTERVAL = "interval_ms";
    static final int DEFAULT_INTERVAL = 100;

    /** The running service, or null when it is turned off in Accessibility settings. */
    static ClickService instance;

    private WindowManager wm;
    private final Handler handler = new Handler(Looper.getMainLooper());

    private TargetView target;
    private WindowManager.LayoutParams targetParams;
    private LinearLayout panel;
    private WindowManager.LayoutParams panelParams;
    private Button playButton;
    private TextView countText;

    private boolean overlayShown;
    private boolean running;
    private long taps;

    private final Runnable tapLoop = new Runnable() {
        @Override public void run() { tapOnce(); }
    };

    @Override
    protected void onServiceConnected() {
        instance = this;
        wm = (WindowManager) getSystemService(Context.WINDOW_SERVICE);
        showOverlay();
    }

    @Override
    public void onAccessibilityEvent(AccessibilityEvent event) { }

    @Override
    public void onInterrupt() { stop(); }

    @Override
    public void onDestroy() {
        stop();
        hideOverlay();
        instance = null;
        super.onDestroy();
    }

    @Override
    public boolean onUnbind(android.content.Intent intent) {
        stop();
        hideOverlay();
        instance = null;
        return super.onUnbind(intent);
    }

    // ---------------------------------------------------------------- overlay

    boolean isOverlayShown() { return overlayShown; }

    void toggleOverlay() {
        if (overlayShown) hideOverlay(); else showOverlay();
    }

    private int dp(float v) {
        return Math.round(v * getResources().getDisplayMetrics().density);
    }

    private WindowManager.LayoutParams overlayParams() {
        WindowManager.LayoutParams p = new WindowManager.LayoutParams(
                WindowManager.LayoutParams.WRAP_CONTENT,
                WindowManager.LayoutParams.WRAP_CONTENT,
                WindowManager.LayoutParams.TYPE_ACCESSIBILITY_OVERLAY,
                WindowManager.LayoutParams.FLAG_NOT_FOCUSABLE
                        | WindowManager.LayoutParams.FLAG_LAYOUT_IN_SCREEN
                        | WindowManager.LayoutParams.FLAG_LAYOUT_NO_LIMITS,
                PixelFormat.TRANSLUCENT);
        p.gravity = Gravity.TOP | Gravity.START;
        return p;
    }

    void showOverlay() {
        if (overlayShown || wm == null) return;
        DisplayMetrics dm = getResources().getDisplayMetrics();

        // crosshair, starting in the middle of the screen
        target = new TargetView(this);
        int size = dp(64);
        targetParams = overlayParams();
        targetParams.width = size;
        targetParams.height = size;
        targetParams.x = dm.widthPixels / 2 - size / 2;
        targetParams.y = dm.heightPixels / 2 - size / 2;
        target.setOnTouchListener(new Dragger(targetParams));
        wm.addView(target, targetParams);

        // control panel on the left edge
        panel = new LinearLayout(this);
        panel.setOrientation(LinearLayout.VERTICAL);
        panel.setGravity(Gravity.CENTER_HORIZONTAL);
        int pad = dp(6);
        panel.setPadding(pad, pad, pad, pad);
        GradientDrawable bg = new GradientDrawable();
        bg.setColor(0xDD222222);
        bg.setCornerRadius(dp(14));
        panel.setBackground(bg);

        TextView handle = new TextView(this);
        handle.setText("✥ drag");
        handle.setTextColor(Color.LTGRAY);
        handle.setTextSize(11);
        handle.setGravity(Gravity.CENTER);
        handle.setPadding(0, 0, 0, dp(4));
        panel.addView(handle);

        playButton = new Button(this);
        playButton.setText("▶");
        playButton.setTextSize(22);
        playButton.setOnClickListener(v -> { if (running) stop(); else start(); });
        panel.addView(playButton, new LinearLayout.LayoutParams(dp(64), dp(56)));

        countText = new TextView(this);
        countText.setTextColor(Color.WHITE);
        countText.setTextSize(11);
        countText.setGravity(Gravity.CENTER);
        countText.setText("0 taps");
        panel.addView(countText);

        Button close = new Button(this);
        close.setText("✕");
        close.setTextSize(14);
        close.setOnClickListener(v -> hideOverlay());
        panel.addView(close, new LinearLayout.LayoutParams(dp(64), dp(44)));

        panelParams = overlayParams();
        panelParams.x = dp(8);
        panelParams.y = dm.heightPixels / 3;
        Dragger panelDrag = new Dragger(panelParams);
        handle.setOnTouchListener(panelDrag);
        panel.setOnTouchListener(panelDrag);
        wm.addView(panel, panelParams);

        overlayShown = true;
    }

    void hideOverlay() {
        stop();
        if (!overlayShown) return;
        try { wm.removeView(target); } catch (Exception ignored) { }
        try { wm.removeView(panel); } catch (Exception ignored) { }
        target = null;
        panel = null;
        overlayShown = false;
    }

    /** Lets the user drag an overlay window around with a finger. */
    private class Dragger implements View.OnTouchListener {
        private final WindowManager.LayoutParams params;
        private int startX, startY;
        private float downX, downY;

        Dragger(WindowManager.LayoutParams params) { this.params = params; }

        @Override
        public boolean onTouch(View v, MotionEvent e) {
            View window = (params == targetParams) ? target : panel;
            switch (e.getActionMasked()) {
                case MotionEvent.ACTION_DOWN:
                    startX = params.x;
                    startY = params.y;
                    downX = e.getRawX();
                    downY = e.getRawY();
                    return true;
                case MotionEvent.ACTION_MOVE:
                    params.x = startX + Math.round(e.getRawX() - downX);
                    params.y = startY + Math.round(e.getRawY() - downY);
                    try { wm.updateViewLayout(window, params); } catch (Exception ignored) { }
                    return true;
                default:
                    return true;
            }
        }
    }

    // ---------------------------------------------------------------- tapping

    private int interval() {
        SharedPreferences prefs = getSharedPreferences(PREFS, MODE_PRIVATE);
        return Math.max(10, prefs.getInt(KEY_INTERVAL, DEFAULT_INTERVAL));
    }

    private void start() {
        if (running || target == null) return;
        running = true;
        taps = 0;
        playButton.setText("■");
        // let taps pass straight through the crosshair to the game underneath
        targetParams.flags |= WindowManager.LayoutParams.FLAG_NOT_TOUCHABLE;
        wm.updateViewLayout(target, targetParams);
        target.setActive(true);
        handler.postDelayed(tapLoop, 150);
    }

    void stop() {
        handler.removeCallbacks(tapLoop);
        if (!running) return;
        running = false;
        if (playButton != null) playButton.setText("▶");
        if (target != null) {
            targetParams.flags &= ~WindowManager.LayoutParams.FLAG_NOT_TOUCHABLE;
            try { wm.updateViewLayout(target, targetParams); } catch (Exception ignored) { }
            target.setActive(false);
        }
    }

    private void tapOnce() {
        if (!running || target == null) return;
        int[] loc = new int[2];
        target.getLocationOnScreen(loc);
        float x = loc[0] + target.getWidth() / 2f;
        float y = loc[1] + target.getHeight() / 2f;

        // Each gesture carries a batch of separate taps spaced `period` ms apart,
        // so fast speeds (up to 100 a second) don't wait on a callback per tap.
        final int period = interval();
        final int press = Math.max(1, Math.min(10, period / 2));
        int batch = Math.max(1, Math.min(GestureDescription.getMaxStrokeCount(), 200 / period));

        Path path = new Path();
        path.moveTo(x, y);
        GestureDescription.Builder builder = new GestureDescription.Builder();
        for (int i = 0; i < batch; i++) {
            builder.addStroke(new GestureDescription.StrokeDescription(path, (long) i * period, press));
        }
        final int count = batch;

        GestureResultCallback next = new GestureResultCallback() {
            @Override public void onCompleted(GestureDescription g) {
                taps += count;
                if (countText != null) countText.setText(taps + " taps");
                scheduleNext(period - press);
            }
            @Override public void onCancelled(GestureDescription g) { scheduleNext(period - press); }
        };
        if (!dispatchGesture(builder.build(), next, null)) {
            scheduleNext(period);
        }
    }

    private void scheduleNext(int delay) {
        if (running) handler.postDelayed(tapLoop, Math.max(0, delay));
    }

    // ---------------------------------------------------------------- crosshair

    private static class TargetView extends View {
        private final Paint ring = new Paint(Paint.ANTI_ALIAS_FLAG);
        private final Paint fill = new Paint(Paint.ANTI_ALIAS_FLAG);
        private boolean active;

        TargetView(Context c) {
            super(c);
            ring.setStyle(Paint.Style.STROKE);
            fill.setStyle(Paint.Style.FILL);
            setActive(false);
        }

        void setActive(boolean on) {
            active = on;
            ring.setColor(on ? 0xFF34C759 : 0xFFFF3B30);
            fill.setColor(on ? 0x3334C759 : 0x55FF3B30);
            invalidate();
        }

        @Override
        protected void onDraw(Canvas canvas) {
            float w = getWidth(), h = getHeight();
            float cx = w / 2f, cy = h / 2f;
            float r = Math.min(w, h) / 2f - 4;
            ring.setStrokeWidth(Math.max(3, w / 20f));
            canvas.drawCircle(cx, cy, r, fill);
            canvas.drawCircle(cx, cy, r, ring);
            canvas.drawLine(cx, 4, cx, h - 4, ring);
            canvas.drawLine(4, cy, w - 4, cy, ring);
            canvas.drawCircle(cx, cy, active ? 6 : 4, ring);
        }
    }
}
