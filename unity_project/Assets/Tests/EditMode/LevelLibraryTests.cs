using IceCreamWorld.Bridge;
using IceCreamWorld.Gameplay;
using IceCreamWorld.Gameplay.Levels;
using NUnit.Framework;

namespace IceCreamWorld.Tests
{
    public class LevelLibraryTests
    {
        static readonly string[] Modes =
        {
            GameModes.StrawberryLab, GameModes.ConeStudio, GameModes.CupStudio,
            GameModes.SundaeStudio, GameModes.PopsicleFactory, GameModes.GelatoTruck,
        };

        [Test]
        public void EveryLevelHasARecipe()
        {
            foreach (var m in Modes)
                for (int l = 1; l <= 5; l++)
                {
                    var ctx = new LevelContext { Mode = m, Level = l };
                    var steps = LevelLibrary.Build(ctx);
                    Assert.That(steps.Count, Is.GreaterThanOrEqualTo(4), $"{m} {l}");
                    Assert.IsInstanceOf<Step>(steps[0]);
                }
        }

        [Test]
        public void StrawberryLabHasSixteenSteps()
        {
            for (int l = 1; l <= 5; l++)
                Assert.AreEqual(16, LevelLibrary.Build(new LevelContext { Mode = GameModes.StrawberryLab, Level = l }).Count);
        }

        [Test]
        public void TruckLevelsAreOutdoorsFromLevelThree()
        {
            Assert.IsFalse(LevelLibrary.IsOutdoor(GameModes.GelatoTruck, 2));
            Assert.IsTrue(LevelLibrary.IsOutdoor(GameModes.GelatoTruck, 3));
            Assert.IsFalse(LevelLibrary.IsOutdoor(GameModes.ConeStudio, 5));
        }

        [Test]
        public void ModeIdsMatchFlutter()
        {
            CollectionAssert.AreEquivalent(Modes, GameModes.All);
            Assert.IsFalse(GameModes.IsValid("unknown_mode"));
        }

        [Test]
        public void StarsNeverDropBelowOne()
        {
            var s = new StarTracker();
            Assert.AreEqual(3, s.Stars);
            for (int i = 0; i < 10; i++) s.Mistake();
            Assert.AreEqual(1, s.Stars);
        }
    }
}
