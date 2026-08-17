using System;
using System.Collections.Generic;

namespace Jitaku.Rules.Combat
{
    public interface IWalkabilityMap
    {
        bool IsWalkable(GridPosition cell);
    }

    /// <summary>
    /// A* over the arena grid. Lives in the rules assembly rather than the Unity layer
    /// because movement cost is a rules concern - 5 feet per cell including diagonals -
    /// and because it is far easier to test here.
    /// </summary>
    public static class GridPathfinder
    {
        private static readonly GridPosition[] Offsets =
        {
            new GridPosition(1, 0),
            new GridPosition(-1, 0),
            new GridPosition(0, 1),
            new GridPosition(0, -1),
            new GridPosition(1, 1),
            new GridPosition(1, -1),
            new GridPosition(-1, 1),
            new GridPosition(-1, -1)
        };

        /// <summary>
        /// Shortest path from start to goal, excluding start and including goal.
        /// Returns null when the goal is unreachable. Occupied cells are impassable,
        /// except the goal itself so an attacker can path up to a target's square.
        /// </summary>
        public static List<GridPosition> FindPath(
            GridPosition start,
            GridPosition goal,
            IWalkabilityMap map,
            ISet<GridPosition> occupied = null,
            int nodeLimit = 4096)
        {
            if (map == null) throw new ArgumentNullException(nameof(map));

            if (start == goal)
            {
                return new List<GridPosition>();
            }

            if (!map.IsWalkable(goal))
            {
                return null;
            }

            var open = new List<GridPosition> { start };
            var cameFrom = new Dictionary<GridPosition, GridPosition>();
            var costSoFar = new Dictionary<GridPosition, int> { { start, 0 } };
            var estimated = new Dictionary<GridPosition, int> { { start, start.DistanceInCells(goal) } };
            var visited = 0;

            while (open.Count > 0 && visited++ < nodeLimit)
            {
                var current = Cheapest(open, estimated);

                if (current == goal)
                {
                    return Reconstruct(cameFrom, current);
                }

                open.Remove(current);

                foreach (var offset in Offsets)
                {
                    var neighbour = new GridPosition(current.X + offset.X, current.Y + offset.Y);

                    if (!map.IsWalkable(neighbour))
                    {
                        continue;
                    }

                    if (occupied != null && occupied.Contains(neighbour) && neighbour != goal)
                    {
                        continue;
                    }

                    var tentative = costSoFar[current] + 1;

                    if (costSoFar.TryGetValue(neighbour, out var existing) && tentative >= existing)
                    {
                        continue;
                    }

                    cameFrom[neighbour] = current;
                    costSoFar[neighbour] = tentative;
                    estimated[neighbour] = tentative + neighbour.DistanceInCells(goal);

                    if (!open.Contains(neighbour))
                    {
                        open.Add(neighbour);
                    }
                }
            }

            return null;
        }

        /// <summary>
        /// Every cell reachable with the given movement allowance, mapped to its cost in
        /// feet. Drives move-range highlighting in the combat UI.
        /// </summary>
        public static Dictionary<GridPosition, int> ReachableCells(
            GridPosition start,
            int movementFeet,
            IWalkabilityMap map,
            ISet<GridPosition> occupied = null)
        {
            if (map == null) throw new ArgumentNullException(nameof(map));

            var maxCells = Math.Max(0, movementFeet / GridPosition.FeetPerCell);
            var reachable = new Dictionary<GridPosition, int> { { start, 0 } };
            var frontier = new Queue<GridPosition>();
            frontier.Enqueue(start);

            while (frontier.Count > 0)
            {
                var current = frontier.Dequeue();
                var stepsTaken = reachable[current] / GridPosition.FeetPerCell;

                if (stepsTaken >= maxCells)
                {
                    continue;
                }

                foreach (var offset in Offsets)
                {
                    var neighbour = new GridPosition(current.X + offset.X, current.Y + offset.Y);

                    if (reachable.ContainsKey(neighbour) || !map.IsWalkable(neighbour))
                    {
                        continue;
                    }

                    if (occupied != null && occupied.Contains(neighbour))
                    {
                        continue;
                    }

                    reachable[neighbour] = (stepsTaken + 1) * GridPosition.FeetPerCell;
                    frontier.Enqueue(neighbour);
                }
            }

            reachable.Remove(start);
            return reachable;
        }

        private static GridPosition Cheapest(List<GridPosition> open, Dictionary<GridPosition, int> estimated)
        {
            var best = open[0];
            var bestScore = estimated[best];

            for (var i = 1; i < open.Count; i++)
            {
                var score = estimated[open[i]];
                if (score < bestScore)
                {
                    best = open[i];
                    bestScore = score;
                }
            }

            return best;
        }

        private static List<GridPosition> Reconstruct(Dictionary<GridPosition, GridPosition> cameFrom, GridPosition goal)
        {
            var path = new List<GridPosition> { goal };
            var current = goal;

            while (cameFrom.TryGetValue(current, out var previous))
            {
                current = previous;
                path.Add(current);
            }

            path.Reverse();
            path.RemoveAt(0);
            return path;
        }
    }

    /// <summary>A rectangle with optional holes. Used by tests and by simple debug arenas.</summary>
    public sealed class RectangularMap : IWalkabilityMap
    {
        private readonly HashSet<GridPosition> _blocked;

        public RectangularMap(int width, int height, IEnumerable<GridPosition> blocked = null)
        {
            Width = width;
            Height = height;
            _blocked = blocked == null ? new HashSet<GridPosition>() : new HashSet<GridPosition>(blocked);
        }

        public int Width { get; }
        public int Height { get; }

        public bool IsWalkable(GridPosition cell) =>
            cell.X >= 0 && cell.X < Width && cell.Y >= 0 && cell.Y < Height && !_blocked.Contains(cell);
    }
}
