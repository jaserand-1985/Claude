using System;
using static WackyTown.Town.WestRoute;

namespace WackyTown.Town
{
    // Game coordinates. The last mill spline knot is flat at y=4.8 and z=-9.
    public static class CanyonRoute
    {
        public const int Start=612, Seam=856, Sky=964, Arch=1372;
        public const int First=1584, Last=1776, BlockSize=64;
        public static bool Protected(double x) =>
            Bore(x) || Math.Abs(x-Sky)<74 || Math.Abs(x-Arch)<66 || Math.Abs(x-785)<43 || Math.Abs(x-1195)<41;
        public const double Rail=8.25;
        public static double Z(double x) =>
            -9 + 31*Ease(620,744,x) - 32*Ease(826,906,x)
            + 53*Ease(1024,1160,x) - 49*Ease(1226,1320,x)
            - 26*Ease(1422,1490,x) + 32*Ease(1490,1578,x);
        public static double Y(double x) =>
            4.8+46.2*Ease(620,904,x)-17*Ease(1024,1180,x)
            +5*Ease(1190,1260,x)-5*Ease(1260,1320,x)-31*Ease(1422,1580,x);
        public static bool Span(double x) => Math.Abs(x-Sky)<=56 || Math.Abs(x-Arch)<=48;
        public static bool Bore(double x) => x>=754 && x<=816 || x>=1166 && x<=1224;
        public static bool Road(double x,double z)
        {
            if(x<First-7) return Math.Abs(z-Z(x))<=7;
            return x<=Last+7 && Math.Abs(z)<=71 &&
                (Math.Abs(Math.IEEERemainder(x-First,64))<=7 || Math.Abs(Math.IEEERemainder(z,64))<=7);
        }
    }
}
