using System;

namespace WackyTown.Plush
{
    // plushchunks.js DualBuilder: sews every town shape twice, the full chunk (Lod0) and its far-detail copy (Lod1). A shape
    // smaller than Small metres is left out of Lod1. Both builders live in one mesh per chunk (see the town's chunk build).
    public sealed class DualBuilder
    {
        public const double Small = 0.6;   // SMALL in plushchunks.js

        public readonly PlushBuilder Lod0 = new PlushBuilder();
        public readonly PlushBuilder Lod1 = new PlushBuilder();

        public DualBuilder(double? groundY = null)
        {
            Lod0.Lean = true;
            Lod1.Lean = true;
            Lod1.Far = true;
            Lod0.GroundY = groundY;
            Lod1.GroundY = groundY;
        }

        public int VCount { get { return Lod0.VCount; } }

        public DualBuilder Box(BoxOpts o)
        {
            Lod0.Box(o);
            if (Math.Max(o.W, Math.Max(o.H, o.D)) >= Small) Lod1.Box(o);
            return this;
        }

        public DualBuilder Cyl(CylOpts o)
        {
            Lod0.Cyl(o);
            if (Math.Max(2 * o.R, o.H) >= Small) Lod1.Cyl(o);
            return this;
        }

        public DualBuilder Sphere(SphereOpts o)
        {
            Lod0.Sphere(o);
            if (2 * o.R * Math.Max(o.Sx, Math.Max(o.Sy, o.Sz)) >= Small) Lod1.Sphere(o);
            return this;
        }

        public DualBuilder Quad(QuadOpts o)
        {
            Lod0.Quad(o);
            Lod1.Quad(o);
            return this;
        }

        public DualBuilder Flat(FlatOpts o)
        {
            Lod0.Flat(o);
            Lod1.Flat(o);
            return this;
        }

        public DualBuilder Roof(RoofOpts o)
        {
            Lod0.Roof(o);
            Lod1.Roof(o);
            return this;
        }
    }
}
