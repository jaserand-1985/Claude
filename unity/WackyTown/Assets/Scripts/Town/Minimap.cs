using System;
using System.Collections.Generic;
using System.Globalization;
using WackyTown.Driving;

namespace WackyTown.Town
{
    // A mark on the minimap (minimap.js's marks): where it is in the town, what kind it is, and its colour when it has one of its own
    // (a rival in a race). The kinds drawn are cp and cp2 (the race's checkpoints), rival, cop and button. Another kind is kept, and
    // nothing is drawn for it.
    public struct MinimapMark
    {
        public double X, Z;
        public string Kind;
        public string Colour;   // null for the colour the kind has
    }

    // One shape of the base picture, as minimap.js's drawBase draws it: a solid rectangle (Rect), a solid rectangle with round corners
    // (Round), an outlined rectangle (Outline), or a line from (X, Y) to (X1, Y1) with square ends (Line), dashed when Dash is not 0.
    public enum BaseKind { Rect, Round, Outline, Line }

    public sealed class BaseShape
    {
        public BaseKind Kind;
        public double X, Y, W, H, X1, Y1, Radius, LineWidth, Dash;
        public string Colour;

        // The line for this shape, in the form tools/town/dump_minimap_js.mjs prints for the same canvas call.
        public string Text()
        {
            switch (Kind)
            {
                case BaseKind.Rect:
                    return "fillrect " + MinimapText.Num(X) + " " + MinimapText.Num(Y) + " " + MinimapText.Num(W) + " " +
                           MinimapText.Num(H) + " fill=" + Colour;
                case BaseKind.Round:
                    return "fill " + Colour + " rrect " + MinimapText.Num(X) + " " + MinimapText.Num(Y) + " " + MinimapText.Num(W) + " " +
                           MinimapText.Num(H) + " r=" + MinimapText.Num(Radius);
                case BaseKind.Outline:
                    return "strokerect " + MinimapText.Num(X) + " " + MinimapText.Num(Y) + " " + MinimapText.Num(W) + " " +
                           MinimapText.Num(H) + " lw=" + MinimapText.Num(LineWidth) + " stroke=" + Colour;
                default:
                    return "stroke " + Colour + " lw=" + MinimapText.Num(LineWidth) + " cap=square dash=" + MinimapText.DashText(Dash) +
                           " poly closed=0 " + MinimapText.Num(X) + "," + MinimapText.Num(Y) + " " + MinimapText.Num(X1) + "," + MinimapText.Num(Y1);
            }
        }
    }

    // The forms the canvas lines are written in: numbers with nine decimals, a dash as two lengths, and a list of x,y pairs. The C#
    // check and the JS dump both print them this way, so the two outputs can be compared with diff.
    public static class MinimapText
    {
        public static string Num(double v)
        {
            return (v + 0.0).ToString("F9", CultureInfo.InvariantCulture);
        }

        // a dash of length n with a gap of n, or none for a solid line
        public static string DashText(double n)
        {
            if (n <= 0) return "none";
            string d = ((long)n).ToString(CultureInfo.InvariantCulture);
            return d + "," + d;
        }

        public static string Pts(double[] p)
        {
            var parts = new List<string>();
            for (int i = 0; i + 1 < p.Length; i += 2) parts.Add(Num(p[i]) + "," + Num(p[i + 1]));
            return string.Join(" ", parts);
        }
    }

    // One mark as a frame draws it: a circle, or a star's corners, with its fill colour and the width of its outline.
    public sealed class MinimapDot
    {
        public string Kind;
        public string Fill;
        public double StrokeWidth;
        public double X, Y, Radius;
        public bool Star, Rim;
        public double[] Points;   // a star's ten corners, x0, y0, x1, y1 and so on
    }

    // What one call of draw() paints: the picture's transform and where it sits, the marks, the car's arrow and the rim. The numbers
    // are the canvas's, with the map's centre at (R, R) and the car's point at (R, R + 0.22 R), as minimap.js has them.
    public sealed class MinimapFrame
    {
        public double W, R, ClipR, RimR, Rot, Scale;
        public double A, B, C, D, E, F;      // the transform after translate, rotate and scale
        public double DrawX, DrawY;          // where the base picture is drawn in that transform
        public string Background;
        public double[] You;                 // the arrow's four corners
        public readonly List<MinimapDot> Dots = new List<MinimapDot>();

        // The paints in the order draw() makes them, one line each.
        public List<string> Lines()
        {
            var o = new List<string>();
            o.Add("clearrect " + MinimapText.Num(0) + " " + MinimapText.Num(0) + " " + MinimapText.Num(W) + " " + MinimapText.Num(W));
            o.Add("clip circle " + MinimapText.Num(R) + " " + MinimapText.Num(R) + " " + MinimapText.Num(ClipR));
            o.Add("fillrect " + MinimapText.Num(0) + " " + MinimapText.Num(0) + " " + MinimapText.Num(W) + " " + MinimapText.Num(W) +
                  " fill=" + Background);
            o.Add("transform " + MinimapText.Num(A) + " " + MinimapText.Num(B) + " " + MinimapText.Num(C) + " " + MinimapText.Num(D) +
                  " " + MinimapText.Num(E) + " " + MinimapText.Num(F));
            o.Add("drawimage " + MinimapText.Num(DrawX) + " " + MinimapText.Num(DrawY));
            foreach (MinimapDot d in Dots)
            {
                string shape = d.Star
                    ? "poly closed=1 " + MinimapText.Pts(d.Points)
                    : "circle " + MinimapText.Num(d.X) + " " + MinimapText.Num(d.Y) + " " + MinimapText.Num(d.Radius);
                o.Add("fill " + d.Fill + " " + shape);
                o.Add("stroke #2a2d43 lw=" + MinimapText.Num(d.StrokeWidth) + " cap=butt dash=none " + shape);
            }
            string arrow = "poly closed=1 " + MinimapText.Pts(You);
            o.Add("fill #fff6e0 " + arrow);
            o.Add("stroke #2a2d43 lw=" + MinimapText.Num(2) + " cap=butt dash=none " + arrow);
            o.Add("stroke rgba(255,246,224,0.9) lw=" + MinimapText.Num(2) + " cap=butt dash=4,4 circle " + MinimapText.Num(R) + " " +
                  MinimapText.Num(R) + " " + MinimapText.Num(RimR));
            return o;
        }
    }

    // A base picture to drive over, with the offsets that place the world in it, as minimap.js's canvas and its ox and oz. The town's is one,
    // and a stunt track's (StuntMinimap) is another. Its shapes are drawn in order.
    public sealed class MinimapPicture
    {
        public readonly IList<BaseShape> Shapes;
        public readonly int W, H;   // its size in pixels
        public readonly double Ox, Oz;

        public MinimapPicture(IList<BaseShape> shapes, int w, int h, double ox, double oz)
        {
            Shapes = shapes;
            W = w;
            H = h;
            Ox = ox;
            Oz = oz;
        }
    }

    // minimap.js's Minimap: the town's base picture, made once from the layout, and the frame drawn for each car and its marks. Nothing
    // here touches Unity. The view turns the base into a texture, and places each frame's marks on the screen.
    public sealed class Minimap
    {
        public const double K = 0.55;                    // map pixels per metre in the base picture
        public const double Zoom = 1;                    // minimap.js's zoom, which never changes
        public const double Off = TownLayout.EDGE + 20;  // the picture starts this far before the town's origin, as minimap.js's off

        public readonly int Size;                        // the town's base picture is Size by Size pixels
        public readonly List<BaseShape> Base = new List<BaseShape>();
        public readonly MinimapPicture TownPicture;      // the town's picture, which UseTown puts back
        public MinimapPicture Current { get; private set; } // the picture drawn now: the town's, or a stunt track's (SetBase)

        public Minimap(TownLayout town, IList<TownLandmark> landmarks)
        {
            Size = (int)Math.Ceiling((Off * 2) * K);
            BuildBase(town, landmarks);
            int width = Size;
            if (town.EastRoad != null)
            {
                width = (int)Math.Ceiling(PX(town.EastEnd+255));
                Fill(Size,0,width-Size,Size,"#8cc97a");
                Fill(PX(620),0,width-PX(620),Size,"#c77c52");
                Fill(PX(1520),PX(-104),286*K,194*K,"#ffcf8e");
                Fill(PX(1806),0,width-PX(1806),Size,"#30acb7");
                Fill(PX(1515),PX(90),300*K,Size-PX(90),"#30acb7");
                for (float x=344;x<680;x+=5)
                    Line(PX(x),PX(town.EastRiver(x)),PX(x+5),PX(town.EastRiver(x+5)),26*K,"#4fa6e0",0);
                foreach(int gap in new[]{CanyonRoute.Sky,CanyonRoute.Arch})
                    Line(PX(gap),PX(-242),PX(gap),PX(242),69*K,"#30acb7",0);
                for(int x=300;x<CanyonRoute.First;x+=4)
                    Line(PX(x),PX(town.EastRoad(x)),PX(x+4),PX(town.EastRoad(x+4)),14*K,
                        CanyonRoute.Bore(x+2)?"#3d324d":CanyonRoute.Span(x+2)?"#ed563f":"#5b5e70",0);
                for(int x=CanyonRoute.First;x<=CanyonRoute.Last;x+=64)
                    Line(PX(x),PX(-71),PX(x),PX(71),14*K,"#5b5e70",0);
                for(int z=-64;z<=64;z+=64)
                    Line(PX(1577),PX(z),PX(1783),PX(z),14*K,"#5b5e70",0);
                Round(PX(1794),PX(-6),12*K,12*K,3,"#ed563f");
            }
            double origin=Off;
            if(town.WestGround!=null)
            {
                const int shift=600; // whole pixels so the existing streets stay aligned
                foreach(var shape in Base) { shape.X+=shift; shape.X1+=shift; }
                width+=shift;
                origin+=shift/K;
                double W(double u)=>PX(-u)+shift;
                Fill(0,0,shift,Size,"#54855c");
                Fill(W(1282),PX(-99),254*K,198*K,"#e7c48c");
                foreach(int gorge in new[]{WestRoute.HighSpan,WestRoute.LowSpan})
                    Line(W(gorge),PX(-75),W(gorge),PX(92),39*K,"#4fa6e0",0);
                for(int u=300;u<WestRoute.FirstStreet;u+=4)
                    Line(W(u),PX(WestRoute.Center(u)),W(u+4),PX(WestRoute.Center(u+4)),WestRoute.Width*K,
                        WestRoute.Tunnel(u+2)?"#403854":WestRoute.Bridge(u+2)?"#b77946":"#646472",0);
                for(int u=WestRoute.FirstStreet;u<=WestRoute.LastStreet;u+=WestRoute.Block)
                    Line(W(u),PX(-67),W(u),PX(67),14*K,"#5b5e70",0);
                for(int z=-60;z<=60;z+=60)
                    Line(W(1049),PX(z),W(1255),PX(z),14*K,"#5b5e70",0);
                Round(W(1272),PX(-5),10*K,10*K,1,"#b93636");
            }
            int rise=0;
            if(town.HighGround!=null)
            {
                rise=(int)Math.Ceiling((HighRoute.End-Off)*K);
                foreach(var shape in Base){shape.Y+=rise;shape.Y1+=rise;}
                double X(double x)=>(x+origin)*K;
                double Y(double s)=>PX(-s)+rise;
                Fill(0,0,width,rise,"#527767");
                foreach(int city in HighRoute.Cities)
                {
                    double x=HighRoute.X(city);
                    Fill(X(x-120),Y(city+120),240*K,240*K,"#d6ac78");
                    for(int i=-108;i<=108;i+=54)
                    {
                        Line(X(x+i),Y(city-115),X(x+i),Y(city+115),14*K,"#515165",0);
                        Line(X(x-115),Y(city+i),X(x+115),Y(city+i),14*K,"#515165",0);
                    }
                }
                for(int s=300;s<HighRoute.Finish;s+=4)
                    Line(X(HighRoute.X(s)),Y(s),X(HighRoute.X(s+4)),Y(s+4),14*K,
                        HighRoute.Tunnel(s+2)?"#303348":HighRoute.Bridge(s+2)?"#df5c40":"#646472",0);
                Fill(X(HighRoute.X(HighRoute.Station)-32),Y(HighRoute.Finish),64*K,64*K,"#db9a53");
                var market=MarketRoad.Line;
                for(int i=0;i<market.Length-1;i+=3)
                {
                    var a=market[i]; var b=market[Math.Min(i+3,market.Length-1)];
                    Line(X(a.x),Y(a.s),X(b.x),Y(b.s),2*MarketRoad.HalfWidth*K,"#d79460",0);
                }
                Round(X(82),Y(5167),18*K,18*K,4,"#ed394e");
                Fill(X(-172),Y(3554),54*K,64*K,"#efc35a");
                Fill(X(-172),Y(3534),272*K,20*K,"#efc35a");
            }
            TownPicture = new MinimapPicture(Base, width, Size+rise, origin, Off+rise/K);
            Current = TownPicture;
        }

        // minimap.js's setBase: another picture to drive over, with its own offsets. UseTown puts the town's back, as useTown does.
        public void SetBase(MinimapPicture picture) { Current = picture; }
        public void UseTown() { Current = TownPicture; }

        // minimap.js's px(x): a town coordinate in base picture pixels
        public static double PX(double v)
        {
            return (v + Off) * K;
        }

        // minimap.js's drawBase, shape by shape, in the order it draws them
        void BuildBase(TownLayout town, IList<TownLandmark> landmarks)
        {
            double k = K;
            double S = Size;
            Fill(0, 0, S, S, "#8cc97a");
            for (int bi = 0; bi < TownLayout.N; bi++)
            {
                for (int bj = 0; bj < TownLayout.N; bj++)
                {
                    TownCell cell = town.Cell(bi, bj);
                    if (cell.Type == "river") continue;
                    double x0 = PX(TownLayout.LX(cell.Bi) + TownLayout.HR);
                    double z0 = PX(TownLayout.LX(cell.Bj) + TownLayout.HR);
                    double w = (TownLayout.P - 2 * TownLayout.HR) * k;
                    Round(x0, z0, w, w, 4, CellColour(cell.Type));
                }
            }
            Fill(0, PX(TownLayout.LX(6) + TownLayout.HR + 4), S, (TownLayout.P - 2 * TownLayout.HR - 8) * k, "#4fa6e0");
            foreach (TownSegment s in town.Segments)
            {
                Line(PX(s.A.X), PX(s.A.Z), PX(s.B.X), PX(s.B.Z), 2 * TownLayout.HR * k, "#5b5e70", 0);
            }
            foreach (TownSegment s in town.Segments)
            {
                Line(PX(s.A.X), PX(s.A.Z), PX(s.B.X), PX(s.B.Z), 1, "rgba(255,240,200,0.55)", 3);
            }
            for (int i = 0; i < TownLayout.N; i++)
            {
                if (!TownLayout.IsBridgeColumn(i)) continue;
                Fill(PX(TownLayout.LX(i) - TownLayout.HR - 1), PX(TownLayout.LX(6) + TownLayout.HR + 2), (2 * TownLayout.HR + 2) * k,
                     (TownLayout.P - 2 * TownLayout.HR - 4) * k, "#c98b5e");
            }
            foreach (TownLandmark l in landmarks)
            {
                if (l.Name == "River") continue;
                double x = PX(l.X) - 2.5, z = PX(l.Z) - 2.5;
                Fill(x, z, 5, 5, "#fff6e0");
                Outline(x, z, 5, 5, 1, "rgba(42,45,67,0.6)");
            }
            Outline(PX(-TownLayout.EDGE), PX(-TownLayout.EDGE), 2 * TownLayout.EDGE * k, 2 * TownLayout.EDGE * k, 6 * k, "#3f8a45");
        }

        static string CellColour(string type)
        {
            if (type == "park") return "#74c26a";
            if (type == "plaza") return "#f0e2c8";
            if (type == "down") return "#d9cfe6";
            if (type == "mid") return "#f3dcc7";
            if (type == "sub") return "#e6efd2";
            return "#f6e7b8";
        }

        void Fill(double x, double y, double w, double h, string colour)
        {
            Base.Add(new BaseShape { Kind = BaseKind.Rect, X = x, Y = y, W = w, H = h, Colour = colour });
        }

        void Round(double x, double y, double w, double h, double r, string colour)
        {
            Base.Add(new BaseShape { Kind = BaseKind.Round, X = x, Y = y, W = w, H = h, Radius = r, Colour = colour });
        }

        void Outline(double x, double y, double w, double h, double lw, string colour)
        {
            Base.Add(new BaseShape { Kind = BaseKind.Outline, X = x, Y = y, W = w, H = h, LineWidth = lw, Colour = colour });
        }

        void Line(double x0, double y0, double x1, double y1, double lw, string colour, double dash)
        {
            Base.Add(new BaseShape { Kind = BaseKind.Line, X = x0, Y = y0, X1 = x1, Y1 = y1, LineWidth = lw, Colour = colour, Dash = dash });
        }

        // minimap.js's star(g, x, y, r): the ten corners of a star with outer radius r
        public static double[] StarPoints(double x, double y, double r)
        {
            var p = new double[20];
            for (int i = 0; i < 10; i++)
            {
                double a = -Math.PI / 2 + (i * Math.PI) / 5;
                double rr = i % 2 != 0 ? r * 0.45 : r;
                p[2 * i] = x + JsMath.Cos(a) * rr;
                p[2 * i + 1] = y + JsMath.Sin(a) * rr;
            }
            return p;
        }

        // minimap.js's draw(car, marks, t) for a car at (x, z) with the heading given, on a map w px across. The marks are placed
        // with the car's turn, and a mark further than the rim is put on the rim, where a button or a rival is left out.
        public MinimapFrame Frame(double x, double z, double heading, IList<MinimapMark> marks, double t, double w)
        {
            double R = w / 2;
            double scale = 1.25 * Zoom;
            double rot = heading - Math.PI;
            double cs = JsMath.Cos(rot), sn = JsMath.Sin(rot);
            double sk = scale * K;
            double cx = R, cy = R + R * 0.22;

            var f = new MinimapFrame();
            f.W = w;
            f.R = R;
            f.ClipR = R - 2;
            f.RimR = R - 5;
            f.Rot = rot;
            f.Scale = scale;
            // translate(R, cy), rotate(rot), scale(scale, scale), as a canvas composes them
            f.A = cs * scale;
            f.B = sn * scale;
            f.C = -sn * scale;
            f.D = cs * scale;
            f.E = R;
            f.F = cy;
            f.DrawX = -(x + Current.Ox) * K;
            f.DrawY = -(z + Current.Oz) * K;
            f.Background = "#7cbf6c";

            foreach (MinimapMark m in marks)
            {
                double dx = (m.X - x) * sk, dz = (m.Z - z) * sk;
                double ox = dx * cs - dz * sn, oy = dx * sn + dz * cs;
                double rr = Mathx.Hypot2(ox + cx - R, oy + cy - R), lim = R - 9;
                bool rim = false;
                if (rr > lim)
                {
                    double fk = lim / rr;
                    ox = (ox + cx - R) * fk - (cx - R);
                    oy = (oy + cy - R) * fk - (cy - R);
                    rim = true;
                }
                if (rim && (m.Kind == "button" || m.Kind == "rival")) continue;
                double X = cx + ox, Y = cy + oy;
                switch (m.Kind)
                {
                    case "cp":
                        AddDot(f, m.Kind, "#ffd23f", 2, X, Y, 7, true, rim);
                        break;
                    case "cp2":
                        AddDot(f, m.Kind, "#fff6e0", 2, X, Y, 4.5, true, rim);
                        break;
                    case "rival":
                        AddDot(f, m.Kind, m.Colour ?? "#e84a5f", 2, X, Y, 4.5, false, rim);
                        break;
                    case "cop":
                        AddDot(f, m.Kind, Math.Floor(t * 4) % 2 != 0 ? "#e84a5f" : "#3d7fd9", 2, X, Y, 5, false, rim);
                        break;
                    case "button":
                        AddDot(f, m.Kind, "#ffc928", 1, X, Y, 3.2, false, rim);
                        break;
                }
            }

            f.You = new[] { cx, cy - 8, cx + 6, cy + 6, cx, cy + 3, cx - 6, cy + 6 };
            f.RimR = R - 5;
            return f;
        }

        static void AddDot(MinimapFrame f, string kind, string fill, double lw, double x, double y, double r, bool star, bool rim)
        {
            var d = new MinimapDot { Kind = kind, Fill = fill, StrokeWidth = lw, X = x, Y = y, Radius = r, Star = star, Rim = rim };
            if (star) d.Points = StarPoints(x, y, r);
            f.Dots.Add(d);
        }
    }
}
