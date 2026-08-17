using System.Collections.Generic;
using System.Linq;
using Jitaku.Rules.Combat;
using NUnit.Framework;

namespace Jitaku.Rules.Tests
{
    [TestFixture]
    public class GridPathfinderTests
    {
        [Test]
        public void PathExcludesTheStartAndIncludesTheGoal()
        {
            var map = new RectangularMap(10, 10);

            var path = GridPathfinder.FindPath(new GridPosition(0, 0), new GridPosition(3, 0), map);

            Assert.That(path, Is.Not.Null);
            Assert.That(path.Count, Is.EqualTo(3));
            Assert.That(path.First(), Is.EqualTo(new GridPosition(1, 0)));
            Assert.That(path.Last(), Is.EqualTo(new GridPosition(3, 0)));
        }

        [Test]
        public void DiagonalsAreUsedBecauseTheyCostTheSameAsOrthogonalSteps()
        {
            var map = new RectangularMap(10, 10);

            var path = GridPathfinder.FindPath(new GridPosition(0, 0), new GridPosition(3, 3), map);

            Assert.That(path.Count, Is.EqualTo(3), "a diagonal run should be three steps, not six");
        }

        [Test]
        public void EveryStepIsAdjacentSoMovementCanBeResolvedCellByCell()
        {
            var map = new RectangularMap(12, 12, new[] { new GridPosition(2, 2), new GridPosition(2, 3) });

            var path = GridPathfinder.FindPath(new GridPosition(0, 0), new GridPosition(5, 5), map);
            var previous = new GridPosition(0, 0);

            foreach (var step in path)
            {
                Assert.That(previous.IsAdjacent(step), Is.True, $"{previous} -> {step} is not a single step");
                previous = step;
            }
        }

        [Test]
        public void PathRoutesAroundBlockedCells()
        {
            var wall = new List<GridPosition>();
            for (var y = 0; y < 9; y++)
            {
                wall.Add(new GridPosition(2, y));
            }

            var map = new RectangularMap(10, 10, wall);

            var path = GridPathfinder.FindPath(new GridPosition(0, 0), new GridPosition(4, 0), map);

            Assert.That(path, Is.Not.Null);
            Assert.That(path.Any(cell => wall.Contains(cell)), Is.False);
            Assert.That(path.Last(), Is.EqualTo(new GridPosition(4, 0)));
        }

        [Test]
        public void ReturnsNullWhenTheGoalIsWalledOff()
        {
            var wall = new List<GridPosition>();
            for (var y = 0; y < 10; y++)
            {
                wall.Add(new GridPosition(2, y));
            }

            var map = new RectangularMap(10, 10, wall);

            Assert.That(GridPathfinder.FindPath(new GridPosition(0, 0), new GridPosition(4, 0), map), Is.Null);
        }

        [Test]
        public void ReturnsNullWhenTheGoalItselfIsBlocked()
        {
            var map = new RectangularMap(10, 10, new[] { new GridPosition(4, 4) });

            Assert.That(GridPathfinder.FindPath(new GridPosition(0, 0), new GridPosition(4, 4), map), Is.Null);
        }

        [Test]
        public void OccupiedCellsAreImpassableButTheGoalStillIs()
        {
            var map = new RectangularMap(5, 3);
            var occupied = new HashSet<GridPosition> { new GridPosition(1, 1), new GridPosition(2, 1) };

            var blockedRoute = GridPathfinder.FindPath(new GridPosition(0, 1), new GridPosition(1, 1), map, occupied);
            Assert.That(blockedRoute, Is.Not.Null, "the goal square is allowed even when occupied");

            var around = GridPathfinder.FindPath(new GridPosition(0, 1), new GridPosition(3, 1), map, occupied);
            Assert.That(around.Any(cell => cell == new GridPosition(1, 1)), Is.False);
        }

        [Test]
        public void EmptyPathWhenAlreadyAtTheGoal()
        {
            var map = new RectangularMap(5, 5);

            Assert.That(GridPathfinder.FindPath(new GridPosition(2, 2), new GridPosition(2, 2), map), Is.Empty);
        }

        [Test]
        public void ReachableCellsRespectTheMovementAllowance()
        {
            var map = new RectangularMap(20, 20);

            var reachable = GridPathfinder.ReachableCells(new GridPosition(10, 10), 30, map);

            Assert.That(reachable.ContainsKey(new GridPosition(10, 10)), Is.False, "the starting cell is not a destination");
            Assert.That(reachable[new GridPosition(16, 10)], Is.EqualTo(30), "six cells at 5 ft each");
            Assert.That(reachable.ContainsKey(new GridPosition(17, 10)), Is.False, "seven cells is beyond a 30 ft move");
            Assert.That(reachable.Keys.All(cell => cell.DistanceInCells(new GridPosition(10, 10)) <= 6), Is.True);
        }

        [Test]
        public void ReachableCellsStopAtWalls()
        {
            var wall = new List<GridPosition>();
            for (var y = 0; y < 10; y++)
            {
                wall.Add(new GridPosition(5, y));
            }

            var map = new RectangularMap(10, 10, wall);

            var reachable = GridPathfinder.ReachableCells(new GridPosition(0, 0), 100, map);

            Assert.That(reachable.Keys.Any(cell => cell.X > 5), Is.False);
        }
    }
}
