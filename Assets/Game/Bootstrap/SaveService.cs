using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Jitaku.Rules.Saves;
using UnityEngine;

namespace Jitaku.Game.Bootstrap
{
    /// <summary>
    /// Reads and writes save files. All game state is plain data in the rules assembly,
    /// so this layer only has to handle files and JSON.
    /// </summary>
    public static class SaveService
    {
        private const string Extension = ".json";

        public static string SaveDirectory => Path.Combine(Application.persistentDataPath, "saves");

        public static string PathForSlot(string slot) =>
            Path.Combine(SaveDirectory, SanitizeSlot(slot) + Extension);

        public static IReadOnlyList<string> ListSlots()
        {
            if (!Directory.Exists(SaveDirectory))
            {
                return Array.Empty<string>();
            }

            return Directory.GetFiles(SaveDirectory, "*" + Extension)
                .Select(Path.GetFileNameWithoutExtension)
                .OrderBy(name => name)
                .ToList();
        }

        public static bool Save(SaveGame save, string slot)
        {
            if (save == null)
            {
                throw new ArgumentNullException(nameof(save));
            }

            try
            {
                Directory.CreateDirectory(SaveDirectory);
                save.SavedAtUtc = DateTime.UtcNow.ToString("O");
                File.WriteAllText(PathForSlot(slot), Serialize(save));
                return true;
            }
            catch (Exception exception)
            {
                Debug.LogError($"[Jitaku] Save to slot '{slot}' failed: {exception.Message}");
                return false;
            }
        }

        public static SaveGame Load(string slot)
        {
            var path = PathForSlot(slot);
            if (!File.Exists(path))
            {
                return null;
            }

            try
            {
                var save = Deserialize(File.ReadAllText(path));
                return save == null ? null : SaveMigrations.Migrate(save);
            }
            catch (Exception exception)
            {
                Debug.LogError($"[Jitaku] Load of slot '{slot}' failed: {exception.Message}");
                return null;
            }
        }

        public static bool Delete(string slot)
        {
            var path = PathForSlot(slot);
            if (!File.Exists(path))
            {
                return false;
            }

            File.Delete(path);
            return true;
        }

        private static string Serialize(SaveGame save)
        {
#if NEWTONSOFT_JSON
            return Newtonsoft.Json.JsonConvert.SerializeObject(save, Newtonsoft.Json.Formatting.Indented);
#else
            throw new NotSupportedException(
                "Saving needs the Newtonsoft Json package. Install com.unity.nuget.newtonsoft-json " +
                "(Package Manager -> Install package by name). Unity's built-in JsonUtility cannot " +
                "serialize the dictionaries and properties the save types use.");
#endif
        }

        private static SaveGame Deserialize(string json)
        {
#if NEWTONSOFT_JSON
            return Newtonsoft.Json.JsonConvert.DeserializeObject<SaveGame>(json);
#else
            throw new NotSupportedException(
                "Loading needs the Newtonsoft Json package. Install com.unity.nuget.newtonsoft-json.");
#endif
        }

        private static string SanitizeSlot(string slot)
        {
            if (string.IsNullOrWhiteSpace(slot))
            {
                return "autosave";
            }

            var invalid = Path.GetInvalidFileNameChars();
            return new string(slot.Where(c => !invalid.Contains(c)).ToArray());
        }
    }
}
