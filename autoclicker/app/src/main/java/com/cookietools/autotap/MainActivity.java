package com.cookietools.autotap;

import android.app.Activity;
import android.content.Intent;
import android.content.SharedPreferences;
import android.graphics.Color;
import android.os.Bundle;
import android.provider.Settings;
import android.view.Gravity;
import android.widget.Button;
import android.widget.LinearLayout;
import android.widget.ScrollView;
import android.widget.SeekBar;
import android.widget.TextView;

/** Setup screen: turn the service on, pick a speed, show or hide the crosshair. */
public class MainActivity extends Activity {

    // slider positions map to these gaps between taps, in milliseconds
    private static final int[] SPEEDS_MS = {1000, 500, 250, 200, 125, 100, 75, 50, 40, 30, 25, 20, 15, 12, 10};

    private TextView status;
    private Button overlayButton;
    private TextView speedLabel;

    @Override
    protected void onCreate(Bundle saved) {
        super.onCreate(saved);
        int pad = dp(20);

        LinearLayout root = new LinearLayout(this);
        root.setOrientation(LinearLayout.VERTICAL);
        root.setPadding(pad, pad, pad, pad);

        TextView title = text("Auto Tapper", 26);
        title.setTextColor(Color.WHITE);
        root.addView(title);

        status = text("", 16);
        status.setPadding(0, dp(8), 0, dp(16));
        root.addView(status);

        Button enable = new Button(this);
        enable.setText("1. Turn on Auto Tapper in Accessibility");
        enable.setOnClickListener(v ->
                startActivity(new Intent(Settings.ACTION_ACCESSIBILITY_SETTINGS)));
        root.addView(enable);

        root.addView(text(
                "In the list, open Auto Tapper (it may be under \"Installed apps\" or "
                + "\"Downloaded apps\") and switch it on.\n\n"
                + "If the switch is greyed out: open Settings → Apps → Auto Tapper, tap ⋮ "
                + "in the top corner, choose \"Allow restricted settings\", then try again.",
                14));

        speedLabel = text("", 16);
        speedLabel.setPadding(0, dp(24), 0, dp(4));
        root.addView(speedLabel);

        SeekBar speed = new SeekBar(this);
        speed.setMax(SPEEDS_MS.length - 1);
        speed.setProgress(indexOf(prefs().getInt(ClickService.KEY_INTERVAL, ClickService.DEFAULT_INTERVAL)));
        speed.setOnSeekBarChangeListener(new SeekBar.OnSeekBarChangeListener() {
            @Override public void onProgressChanged(SeekBar s, int i, boolean fromUser) {
                prefs().edit().putInt(ClickService.KEY_INTERVAL, SPEEDS_MS[i]).apply();
                updateSpeedLabel();
            }
            @Override public void onStartTrackingTouch(SeekBar s) { }
            @Override public void onStopTrackingTouch(SeekBar s) { }
        });
        root.addView(speed);

        overlayButton = new Button(this);
        overlayButton.setOnClickListener(v -> {
            if (ClickService.instance != null) ClickService.instance.toggleOverlay();
            refresh();
        });
        LinearLayout.LayoutParams lp = new LinearLayout.LayoutParams(
                LinearLayout.LayoutParams.MATCH_PARENT, LinearLayout.LayoutParams.WRAP_CONTENT);
        lp.topMargin = dp(24);
        root.addView(overlayButton, lp);

        root.addView(text(
                "\nHow to use:\n"
                + "• Open your game.\n"
                + "• Drag the red crosshair onto the cookie.\n"
                + "• Press ▶ on the floating panel. The crosshair turns green and starts tapping.\n"
                + "• Press ■ to stop. Drag the panel by its \"✥ drag\" bar. ✕ hides everything.\n"
                + "• Come back here to change the speed or show the crosshair again.",
                14));

        ScrollView scroll = new ScrollView(this);
        scroll.addView(root);
        setContentView(scroll);
    }

    @Override
    protected void onResume() {
        super.onResume();
        refresh();
    }

    private void refresh() {
        boolean on = ClickService.instance != null;
        status.setText(on ? "✅ Auto Tapper is on." : "⚠️ Auto Tapper is off. Do step 1 first.");
        status.setTextColor(on ? 0xFF34C759 : 0xFFFF9F0A);
        overlayButton.setEnabled(on);
        overlayButton.setText(on && ClickService.instance.isOverlayShown()
                ? "Hide the crosshair" : "2. Show the crosshair");
        updateSpeedLabel();
    }

    private void updateSpeedLabel() {
        int ms = prefs().getInt(ClickService.KEY_INTERVAL, ClickService.DEFAULT_INTERVAL);
        speedLabel.setText(String.format("Speed: %.0f taps per second", 1000.0 / ms));
    }

    private int indexOf(int ms) {
        for (int i = 0; i < SPEEDS_MS.length; i++) if (SPEEDS_MS[i] == ms) return i;
        return 5;
    }

    private SharedPreferences prefs() {
        return getSharedPreferences(ClickService.PREFS, MODE_PRIVATE);
    }

    private TextView text(String s, int sp) {
        TextView t = new TextView(this);
        t.setText(s);
        t.setTextSize(sp);
        t.setGravity(Gravity.START);
        return t;
    }

    private int dp(float v) {
        return Math.round(v * getResources().getDisplayMetrics().density);
    }
}
