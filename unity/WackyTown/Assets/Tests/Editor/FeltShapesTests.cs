using NUnit.Framework;
using WackyTown.Game;

namespace WackyTown.Tests
{
    // The felt menus' shapes (FeltShapes): each is drawn where it should be and nowhere else, and the stitches tile as the sprite expects.
    public sealed class FeltShapesTests
    {
        [Test]
        public void EveryIconIsDrawnAndKeepsAClearMargin()
        {
            const int size = 128;
            foreach (string name in FeltShapes.IconNames)
            {
                byte[] alpha = FeltShapes.Icon(name, size);
                Assert.That(alpha, Is.Not.Null, name);
                Assert.That(alpha.Length, Is.EqualTo(size * size), name);
                int full = 0, edge = 0;
                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        byte a = alpha[y * size + x];
                        if (a > 200) full++;
                        if ((x == 0 || y == 0 || x == size - 1 || y == size - 1) && a > 0) edge++;
                    }
                }
                Assert.That(full, Is.GreaterThan(size * size / 20), name + " should cover a fair part of its square");
                Assert.That(edge, Is.EqualTo(0), name + " should not touch the edge of its square");
            }
            Assert.That(FeltShapes.Icon("no such icon", size), Is.Null);
        }

        [Test]
        public void PlateIsSolidInTheMiddleAndClearInTheCorners()
        {
            const int size = 64;
            byte[] alpha = FeltShapes.Plate(size, 30f);
            Assert.That(alpha[32 * size + 32], Is.EqualTo(255));
            Assert.That(alpha[0], Is.EqualTo(0));
            Assert.That(alpha[size - 1], Is.EqualTo(0));
            Assert.That(alpha[(size - 1) * size], Is.EqualTo(0));
            Assert.That(alpha[32 * size + 0], Is.GreaterThan(100), "the middle of an edge is inside the plate");
        }

        [Test]
        public void StitchesLeaveTheMiddleOpenAndDashTheSides()
        {
            foreach (float radius in new[] { 4f, 13f, 28f })
            {
                int border = FeltShapes.StitchBorder(radius), size = FeltShapes.StitchSize(radius);
                Assert.That(size, Is.EqualTo(2 * border + 16), "one dash and one gap tile between the borders");
                Assert.That(border, Is.GreaterThanOrEqualTo(radius + 4f), "the corners fit in the border");
                byte[] alpha = FeltShapes.Stitch(radius);
                int middle = size / 2;
                Assert.That(alpha[middle * size + middle], Is.EqualTo(0), "the middle is open");
                // along the bottom side, on the thread's line: the first 8 pixels of the tile are a dash, the next 8 a gap
                int line = 2;
                Assert.That(alpha[line * size + border + 3], Is.GreaterThan(100), "a dash at radius " + radius);
                Assert.That(alpha[line * size + border + 11], Is.EqualTo(0), "a gap at radius " + radius);
            }
        }

        [Test]
        public void FadeRunsFromFullToNothing()
        {
            byte[] alpha = FeltShapes.Fade(128);
            Assert.That(alpha[0], Is.EqualTo(255));
            Assert.That(alpha[127], Is.EqualTo(0));
            for (int y = 1; y < alpha.Length; y++) Assert.That(alpha[y], Is.LessThanOrEqualTo(alpha[y - 1]));
        }
    }
}
