using System;
using System.Collections.Generic;

namespace WackyTown.Driving
{
    // The touch controls of index.html and input.js's bindTouch: the two steering pads, the brake and gas pedals, the drift, the horn and the
    // special, placed as style.css places them. The numbers are in CSS pixels, with the origin at the bottom left of the screen, so a touch's
    // position is its distance from the bottom left. A finger that goes down on a control holds it, and it can slide from one steering pad or
    // pedal to another, but not onto the horn or the special. The horn and the special are presses, which count when the finger goes down;
    // the other controls are held while a finger is on them.
    public sealed class TouchPads
    {
        // One control: its name (index.html's data-ctl), and its box. A pad is a circle across its width; a pedal is a rectangle with
        // rounded corners of the given radius.
        public sealed class Control
        {
            public string Name;
            public double X, Y, W, H;   // the box's left edge, bottom edge, width and height
            public bool Circle;
            public double Corner;

            public bool Contains(double px, double py)
            {
                if (Circle)
                {
                    double r = W / 2, dx = px - (X + r), dy = py - (Y + r);
                    return dx * dx + dy * dy <= r * r;
                }
                if (px < X || px > X + W || py < Y || py > Y + H) return false;
                double rc = Math.Min(Corner, Math.Min(W, H) / 2);
                double cx = Math.Max(X + rc, Math.Min(px, X + W - rc));
                double cy = Math.Max(Y + rc, Math.Min(py, Y + H - rc));
                double ex = px - cx, ey = py - cy;
                return ex * ex + ey * ey <= rc * rc;
            }
        }

        // The unit u of style.css's --u for a screen w by h CSS pixels: 1% of the height, or 0.5% of the width, or 7.5 px, whichever is least.
        public static double UnitFor(double w, double h)
        {
            return Math.Min(h / 100, Math.Min(w / 200, 7.5));
        }

        // style.css's placement of the controls, for a screen w by h CSS pixels with the safe-area insets sl (left), sr (right) and
        // sb (bottom). The unit u is 1% of the height, or 0.5% of the width, or 7.5 px, whichever is least (the --u of style.css). The list is
        // in index.html's order, so the later controls are on top where they overlap.
        public static List<Control> Layout(double w, double h, double sl, double sr, double sb)
        {
            double u = UnitFor(w, h);
            return new List<Control>
            {
                Pad("left", 4 * u + sl, 5 * u + sb, 24 * u),
                Pad("right", 31 * u + sl, 5 * u + sb, 24 * u),
                Pedal("brake", w - (27 * u + sr) - 18 * u, 5 * u + sb, 18 * u, 22 * u),
                Pedal("gas", w - (4 * u + sr) - 20 * u, 5 * u + sb, 20 * u, 32 * u),
                Pad("drift", w - (27 * u + sr) - 15 * u, 30 * u + sb, 15 * u),
                Pad("horn", 21 * u + sl, 33 * u + sb, 12 * u),
                Pad("ability", w - (5 * u + sr) - 17 * u, 39 * u + sb, 17 * u),
            };
        }

        static Control Pad(string name, double x, double y, double size)
        {
            return new Control { Name = name, X = x, Y = y, W = size, H = size, Circle = true };
        }

        static Control Pedal(string name, double x, double y, double w, double h)
        {
            return new Control { Name = name, X = x, Y = y, W = w, H = h, Circle = false, Corner = 30 };
        }

        List<Control> controls;
        readonly Dictionary<int, string> ptr = new Dictionary<int, string>();

        public bool Left, Right, Gas, Brake, Drift, Horn, Ability;   // held while a finger is on the control
        public bool HornPressed, AbilityPressed;                     // pressed since BeginFrame: the horn and the special

        public TouchPads(List<Control> layout)
        {
            controls = layout;
        }

        // The places of the controls as the screen is now (a turn of the phone, or a new safe area). A finger that is down stays down, so
        // its control stays held through the new layout.
        public void SetLayout(List<Control> layout)
        {
            controls = layout;
        }

        // The control under a point, or null: the last of the controls that holds the point, as elementFromPoint finds the top one.
        public string Which(double x, double y)
        {
            for (int i = controls.Count - 1; i >= 0; i--)
                if (controls[i].Contains(x, y)) return controls[i].Name;
            return null;
        }

        // The start of a frame: the presses of the last frame are cleared before its touches are read.
        public void BeginFrame()
        {
            HornPressed = false;
            AbilityPressed = false;
        }

        // input.js's pointerdown: a finger that goes down on a control holds it, and the horn and the special count as presses.
        public void Down(int id, double x, double y)
        {
            string c = Which(x, y);
            if (c == null) return;
            ptr[id] = c;
            if (c == "horn") HornPressed = true;
            if (c == "ability") AbilityPressed = true;
            RefreshHeld();
        }

        // input.js's pointermove: a finger on a steering pad or a pedal may slide onto another one. A finger on the horn or the special keeps it,
        // and a finger that is not on a control does nothing.
        public void Move(int id, double x, double y)
        {
            string old;
            if (!ptr.TryGetValue(id, out old)) return;
            if (old == "horn" || old == "ability") return;
            string c = Which(x, y);
            if (c != null && c != old && c != "horn" && c != "ability")
            {
                ptr[id] = c;
                RefreshHeld();
            }
        }

        // input.js's pointerup and pointercancel: the finger lets go of its control.
        public void Up(int id)
        {
            if (ptr.Remove(id)) RefreshHeld();
        }

        void RefreshHeld()
        {
            Left = Right = Gas = Brake = Drift = Horn = Ability = false;
            foreach (string c in ptr.Values)
            {
                switch (c)
                {
                    case "left": Left = true; break;
                    case "right": Right = true; break;
                    case "gas": Gas = true; break;
                    case "brake": Brake = true; break;
                    case "drift": Drift = true; break;
                    case "horn": Horn = true; break;
                    case "ability": Ability = true; break;
                }
            }
        }
    }
}
