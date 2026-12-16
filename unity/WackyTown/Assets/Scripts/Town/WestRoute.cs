using System;

namespace WackyTown.Town
{
    // u increases westward in metres. Game coordinates are (-u,y,z).
    // This profile is shared by the road, physics scene, HUD map and capture tour.
    public static class WestRoute
    {
        public const int FirstStreet=1056, LastStreet=1248, Block=64, SideStreet=60;
        public const int HighSpan=644, LowSpan=952;
        public static bool Protected(double x) =>
            Tunnel(x) || Math.Abs(x-HighSpan)<50 || Math.Abs(x-LowSpan)<48 || Math.Abs(x-480)<42 || Math.Abs(x-815)<41;
        public const double Width=14, Rail=8.2;
        public static double Ease(double a,double b,double x)
        {
            double t=Math.Min(1,Math.Max(0,(x-a)/(b-a)));
            return t*t*(3-2*t);
        }

        public static double Center(double u) =>
            24*Ease(352,450,u)-40*Ease(510,612,u)+46*Ease(676,786,u)-30*Ease(844,922,u);
        public static double Grade(double u) =>
            38*Ease(354,606,u)-31*Ease(682,916,u)-3*Ease(984,1054,u);
        public static double Heading(double u) =>
            Math.Atan2(-2,Center(u+1)-Center(u-1));
        public static bool Tunnel(double u) => (u>=450 && u<=510) || (u>=786 && u<=844);
        public static bool Bridge(double u) => Math.Abs(u-HighSpan)<=32 || Math.Abs(u-LowSpan)<=30;
        public static bool Street(double u,double z)
        {
            if(u<=LastStreet+7 && Math.Abs(z-Center(u))<=7) return true;
            if(u<FirstStreet-7 || u>LastStreet+7 || Math.Abs(z)>SideStreet+7) return false;
            return Math.Abs(Math.Abs(z)-SideStreet)<=7 || Math.Abs(Math.IEEERemainder(u-FirstStreet,Block))<=7;
        }
    }
}
