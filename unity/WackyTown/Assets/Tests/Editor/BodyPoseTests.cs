using NUnit.Framework;
using WackyTown.Driving;

namespace WackyTown.Tests
{
    // Checks the body's spring pose (BodyPose) against the numbers vehicles.js sync() uses: the squash narrows, heightens and
    // drops the body, a stretch heightens it and keeps it level, a battered body rattles only past half damage, and the pitch
    // and roll pass the springs through.
    public class BodyPoseTests
    {
        [Test]
        public void TheSquashNarrowsAndDropsTheBody()
        {
            Assert.AreEqual(1.05, BodyPose.ScaleAcross(-0.2), 1e-12, "across when squashed");
            Assert.AreEqual(0.8, BodyPose.ScaleUp(-0.2), 1e-12, "height when squashed");
            Assert.AreEqual(-0.08, BodyPose.Drop(-0.2), 1e-12, "drop when squashed");
        }

        [Test]
        public void TheStretchHeightensAndKeepsTheBodyLevel()
        {
            Assert.AreEqual(1.2, BodyPose.ScaleUp(0.2), 1e-12, "height when stretched");
            Assert.AreEqual(0.0, BodyPose.Drop(0.2), 1e-12, "drop when stretched");
        }

        [Test]
        public void ABatteredBodyRattlesOnlyPastHalfDamage()
        {
            Assert.AreEqual(0.0, BodyPose.Rattle(0.4, 10), 1e-12, "light damage");
            Assert.AreEqual(0.06, BodyPose.Rattle(1.5, 8), 1e-12, "heavy damage at full speed");
            Assert.AreEqual(0.03, BodyPose.Rattle(1.5, 4), 1e-12, "heavy damage at half speed");
        }

        [Test]
        public void TheBodyTakesThePitchAndRollOfTheSprings()
        {
            var car = new Car("jumper", CarSpec.Stock("jumper"), 2.0, () => 0.5);
            car.Pitch = 0.1;
            car.Roll = -0.05;
            car.Dmg = 0;
            car.WobT = 0;
            Assert.AreEqual(0.1, BodyPose.Pitch(car), 1e-12, "pitch");
            Assert.AreEqual(-0.05, BodyPose.Roll(car), 1e-12, "roll");
        }
    }
}
