using System;
using System.Collections.Generic;
using System.Linq;

namespace Jitaku.Rules.Saves
{
    /// <summary>
    /// A complete save file as plain data. Serialization itself is left to the host:
    /// the Unity layer writes it with Newtonsoft, the test project with System.Text.Json.
    /// Keeping the rules assembly free of a JSON dependency is what lets it stay
    /// engine-agnostic and instantly unit-testable.
    /// </summary>
    public sealed class SaveGame
    {
        /// <summary>Bump when the shape changes, and add a migration in SaveMigrations.</summary>
        public const int CurrentSchemaVersion = 1;

        public int SchemaVersion { get; set; } = CurrentSchemaVersion;
        public string SavedAtUtc { get; set; } = DateTime.UtcNow.ToString("O");
        public string SaveName { get; set; } = "Autosave";
        public string CurrentLocationId { get; set; }
        public List<CharacterSnapshot> Party { get; set; } = new List<CharacterSnapshot>();
        public WorldStateSnapshot World { get; set; } = new WorldStateSnapshot();

        public string ToCanonicalString() => string.Join("||",
            SchemaVersion.ToString(),
            CurrentLocationId ?? string.Empty,
            string.Join("~", (Party ?? new List<CharacterSnapshot>()).Select(p => p.ToCanonicalString())),
            (World ?? new WorldStateSnapshot()).ToCanonicalString());
    }

    public static class SaveMigrations
    {
        /// <summary>
        /// Upgrades an older save to the current schema. Called immediately after
        /// deserialization, before the data reaches gameplay code.
        /// </summary>
        public static SaveGame Migrate(SaveGame save)
        {
            if (save == null) throw new ArgumentNullException(nameof(save));

            if (save.SchemaVersion > SaveGame.CurrentSchemaVersion)
            {
                throw new NotSupportedException(
                    $"Save schema {save.SchemaVersion} is newer than this build supports ({SaveGame.CurrentSchemaVersion}).");
            }

            // No migrations yet. Each future step should be a small, ordered block:
            //   if (save.SchemaVersion < 2) { ...; save.SchemaVersion = 2; }

            save.SchemaVersion = SaveGame.CurrentSchemaVersion;
            return save;
        }
    }
}
