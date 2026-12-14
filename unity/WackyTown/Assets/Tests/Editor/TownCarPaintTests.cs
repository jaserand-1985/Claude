using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using WackyTown.Driving;
using WackyTown.Game;
using WackyTown.Plush;

namespace WackyTown.Tests
{
    // The colour picked in the garage reaches the whole car in the town, as it does on the track: each of the four player cars
    // is built as the town builds it (TownFrame.ToMesh with the paint), in turquoise and in red. Every panel that takes the
    // paint changes with it, and the panels with a colour of their own (the tyres' rubber, the windows, the trim) stay the same.
    public class TownCarPaintTests
    {
        const string Turquoise = "#3fb8af";
        const string Red = "#e84a5f";

        [Test]
        public void ThePaintReachesEveryTintedPanelOfEachPlayerCar()
        {
            foreach (string car in new[] { "jumper", "zippy", "sundae", "hotdog" })
            {
                Mesh turquoise = Build(car, Turquoise);
                Mesh red = Build(car, Red);
                try
                {
                    Color[] a = turquoise.colors;
                    Color[] b = red.colors;
                    var tints = new List<Vector4>();
                    turquoise.GetUVs(4, tints);
                    Assert.AreEqual(a.Length, b.Length, car + ": the same vertices in both colours");
                    Assert.AreEqual(a.Length, tints.Count, car + ": a tint for every vertex");

                    int painted = 0, changed = 0, kept = 0;
                    for (int v = 0; v < a.Length; v++)
                    {
                        bool same = Mathf.Abs(a[v].r - b[v].r) < 1e-4f && Mathf.Abs(a[v].g - b[v].g) < 1e-4f && Mathf.Abs(a[v].b - b[v].b) < 1e-4f;
                        if (tints[v].x > 0.5f)
                        {
                            painted++;
                            if (!same) changed++;
                        }
                        else
                        {
                            Assert.IsTrue(same, car + ": vertex " + v + " has a colour of its own and keeps it");
                            kept++;
                        }
                    }
                    Assert.Greater(painted, 0, car + ": some panels take the paint");
                    Assert.Greater(kept, 0, car + ": some panels keep their own colour");
                    Assert.AreEqual(painted, changed, car + ": every painted vertex changes with the paint");

                    // The painted body is the paint itself on the white fleece, not left pale.
                    Color expected = Linear(Turquoise);
                    for (int v = 0; v < a.Length; v++)
                    {
                        if (tints[v].x <= 0.5f) continue;
                        Assert.Less(a[v].r, expected.r + 0.02f, car + ": the turquoise body is not paler than the paint");
                        break;
                    }
                }
                finally
                {
                    Object.DestroyImmediate(turquoise);
                    Object.DestroyImmediate(red);
                }
            }
        }

        static Mesh Build(string car, string colour)
        {
            Assert.Contains(colour, Garage.ColourChoices(car), car + " offers " + colour);
            CarModels.Built built = CarModels.Build(car, colour, true, false);
            return TownFrame.ToMesh(built.Body, "Car " + car, PlushMath.LinearFromHex(colour));
        }

        static Color Linear(string hex)
        {
            double[] c = PlushMath.LinearFromHex(hex);
            return new Color((float)c[0], (float)c[1], (float)c[2]);
        }
    }
}
