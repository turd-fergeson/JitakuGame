using System.Collections.Generic;
using Jitaku.Rules.Combat;
using UnityEngine;

namespace Jitaku.Game.Data
{
    /// <summary>
    /// A grid-aligned combat arena. Where overworld locations are unconstrained, arenas
    /// are strict: one cell is 5 feet, and geometry is authored on that grid in-editor
    /// where the discipline is trivial to hold. Tag by biome and reuse across the game -
    /// six to eight dressed arenas can cover everything.
    /// </summary>
    [CreateAssetMenu(menuName = "Jitaku/Combat Arena Definition", fileName = "NewArena")]
    public class CombatArenaDefinition : ScriptableObject, IWalkabilityMap
    {
        [Header("Identity")]
        [SerializeField] private string arenaId = string.Empty;
        [SerializeField] private string displayName = "Unnamed arena";
        [SerializeField] private string sceneName = string.Empty;

        [Tooltip("Matched against a location's biome so the arena reads as where the party was standing.")]
        [SerializeField] private string biomeTag = "generic";

        [Header("Grid")]
        [SerializeField, Min(1)] private int width = 12;
        [SerializeField, Min(1)] private int height = 12;

        [Tooltip("World units per 5 ft cell. Keep ProBuilder grid snapping set to this value.")]
        [SerializeField, Min(0.1f)] private float cellWorldSize = 1f;

        [SerializeField] private Vector3 gridOrigin = Vector3.zero;

        [Header("Cell data")]
        [SerializeField] private List<Vector2Int> blockedCells = new List<Vector2Int>();
        [SerializeField] private List<Vector2Int> halfCoverCells = new List<Vector2Int>();
        [SerializeField] private List<Vector2Int> fullCoverCells = new List<Vector2Int>();

        [Header("Spawn zones")]
        [SerializeField] private List<Vector2Int> partySpawns = new List<Vector2Int>();
        [SerializeField] private List<Vector2Int> enemySpawns = new List<Vector2Int>();

        [Header("Camera framing")]
        [SerializeField] private Vector3 cameraOffset = new Vector3(10f, 12f, -10f);
        [SerializeField] private Vector3 cameraEuler = new Vector3(35f, -45f, 0f);
        [SerializeField] private float orthographicSize = 9f;

        public string ArenaId => string.IsNullOrWhiteSpace(arenaId) ? name : arenaId;
        public string DisplayName => displayName;
        public string SceneName => sceneName;
        public string BiomeTag => biomeTag;
        public int Width => width;
        public int Height => height;
        public float CellWorldSize => cellWorldSize;
        public Vector3 GridOrigin => gridOrigin;
        public Vector3 CameraOffset => cameraOffset;
        public Quaternion CameraRotation => Quaternion.Euler(cameraEuler);
        public float OrthographicSize => orthographicSize;

        public IReadOnlyList<Vector2Int> PartySpawnCells => partySpawns;
        public IReadOnlyList<Vector2Int> EnemySpawnCells => enemySpawns;

        public bool InBounds(GridPosition cell) =>
            cell.X >= 0 && cell.X < width && cell.Y >= 0 && cell.Y < height;

        public bool IsBlocked(GridPosition cell) => blockedCells.Contains(new Vector2Int(cell.X, cell.Y));

        public bool IsWalkable(GridPosition cell) => InBounds(cell) && !IsBlocked(cell);

        /// <summary>Cover grants +2 AC for half cover and +5 for three-quarters cover.</summary>
        public int CoverBonus(GridPosition cell)
        {
            var key = new Vector2Int(cell.X, cell.Y);
            if (fullCoverCells.Contains(key)) return 5;
            if (halfCoverCells.Contains(key)) return 2;
            return 0;
        }

        public Vector3 CellToWorld(GridPosition cell) => gridOrigin + new Vector3(
            (cell.X + 0.5f) * cellWorldSize,
            0f,
            (cell.Y + 0.5f) * cellWorldSize);

        public GridPosition WorldToCell(Vector3 world)
        {
            var local = world - gridOrigin;
            return new GridPosition(
                Mathf.FloorToInt(local.x / cellWorldSize),
                Mathf.FloorToInt(local.z / cellWorldSize));
        }

        public List<GridPosition> PartySpawns() => Convert(partySpawns);

        public List<GridPosition> EnemySpawns() => Convert(enemySpawns);

        private static List<GridPosition> Convert(List<Vector2Int> cells)
        {
            var result = new List<GridPosition>(cells.Count);
            foreach (var cell in cells)
            {
                result.Add(new GridPosition(cell.x, cell.y));
            }

            return result;
        }

        private void OnValidate()
        {
            if (partySpawns.Count == 0)
            {
                for (var x = 0; x < Mathf.Min(4, width); x++)
                {
                    partySpawns.Add(new Vector2Int(x + 1, 1));
                }
            }

            if (enemySpawns.Count == 0)
            {
                for (var x = 0; x < Mathf.Min(4, width); x++)
                {
                    enemySpawns.Add(new Vector2Int(x + 1, height - 2));
                }
            }
        }
    }
}
