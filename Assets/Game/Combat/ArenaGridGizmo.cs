using Jitaku.Game.Data;
using Jitaku.Rules.Combat;
using UnityEngine;

namespace Jitaku.Game.Combat
{
    /// <summary>
    /// Draws the arena's cells, blocked squares, cover, and spawn zones in the scene view.
    /// Grid discipline is only cheap to maintain if you can see the grid while you build,
    /// which is the whole reason arenas are authored in-editor rather than painted.
    /// </summary>
    [ExecuteAlways]
    public class ArenaGridGizmo : MonoBehaviour
    {
        [SerializeField] private CombatArenaDefinition arena;
        [SerializeField] private bool drawWhenUnselected = true;

        private void OnDrawGizmos()
        {
            if (drawWhenUnselected)
            {
                Draw();
            }
        }

        private void OnDrawGizmosSelected()
        {
            if (!drawWhenUnselected)
            {
                Draw();
            }
        }

        private void Draw()
        {
            if (arena == null)
            {
                return;
            }

            var size = arena.CellWorldSize;
            var cellSize = new Vector3(size * 0.96f, 0.02f, size * 0.96f);

            for (var x = 0; x < arena.Width; x++)
            {
                for (var y = 0; y < arena.Height; y++)
                {
                    var cell = new GridPosition(x, y);
                    var centre = arena.CellToWorld(cell);

                    if (arena.IsBlocked(cell))
                    {
                        Gizmos.color = new Color(0.9f, 0.2f, 0.2f, 0.35f);
                        Gizmos.DrawCube(centre, cellSize);
                        continue;
                    }

                    var cover = arena.CoverBonus(cell);
                    if (cover > 0)
                    {
                        Gizmos.color = cover >= 5
                            ? new Color(0.9f, 0.6f, 0.1f, 0.3f)
                            : new Color(0.9f, 0.85f, 0.2f, 0.22f);
                        Gizmos.DrawCube(centre, cellSize);
                    }

                    Gizmos.color = new Color(1f, 1f, 1f, 0.12f);
                    Gizmos.DrawWireCube(centre, cellSize);
                }
            }

            DrawSpawns(arena.PartySpawnCells, new Color(0.3f, 0.8f, 1f, 0.5f), cellSize);
            DrawSpawns(arena.EnemySpawnCells, new Color(1f, 0.4f, 0.4f, 0.5f), cellSize);
        }

        private void DrawSpawns(System.Collections.Generic.IReadOnlyList<Vector2Int> cells, Color colour, Vector3 cellSize)
        {
            Gizmos.color = colour;

            foreach (var cell in cells)
            {
                Gizmos.DrawCube(arena.CellToWorld(new GridPosition(cell.x, cell.y)), cellSize);
            }
        }
    }
}
