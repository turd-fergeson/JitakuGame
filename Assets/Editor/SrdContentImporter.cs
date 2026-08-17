using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Jitaku.Game.Data;
using Jitaku.Rules.Core;
using UnityEditor;
using UnityEngine;

namespace Jitaku.Editor
{
    /// <summary>
    /// Turns the cached Open5e JSON into ScriptableObjects. Content is imported rather than
    /// hand-typed because 319 spells and 322 monsters is a week of transcription errors
    /// waiting to happen.
    ///
    /// Populate the cache first by running the SrdFetch tool (see docs/SETUP.md).
    /// </summary>
    public class SrdContentImporter : EditorWindow
    {
        private const string RawFolder = "Assets/Data/Raw";
        private const string SpellFolder = "Assets/Data/Spells";
        private const string MonsterFolder = "Assets/Data/Monsters";
        private const string ReferenceFolder = "Assets/Data/Reference";

        private bool _importSpells = true;
        private bool _importMonsters = true;
        private bool _importConditions = true;
        private float _maxChallengeRating = 5f;
        private bool _overwriteExisting;
        private Vector2 _scroll;
        private string _status = string.Empty;

        [MenuItem("Jitaku/Import SRD Content", priority = 20)]
        public static void Open() => GetWindow<SrdContentImporter>("SRD Import");

        private void OnGUI()
        {
            EditorGUILayout.LabelField("Import SRD content", EditorStyles.boldLabel);

            EditorGUILayout.HelpBox(
                $"Reads cached JSON from {RawFolder}. Run the SrdFetch tool first:\n" +
                "dotnet run in tools/SrdFetch",
                MessageType.Info);

            _importSpells = EditorGUILayout.Toggle("Spells", _importSpells);
            _importMonsters = EditorGUILayout.Toggle("Monsters", _importMonsters);

            using (new EditorGUI.DisabledScope(!_importMonsters))
            {
                _maxChallengeRating = EditorGUILayout.Slider("Max challenge rating", _maxChallengeRating, 0f, 30f);
            }

            _importConditions = EditorGUILayout.Toggle("Conditions", _importConditions);
            _overwriteExisting = EditorGUILayout.Toggle("Overwrite existing assets", _overwriteExisting);

            EditorGUILayout.Space();

            if (GUILayout.Button("Import", GUILayout.Height(30)))
            {
                Import();
            }

            if (string.IsNullOrEmpty(_status))
            {
                return;
            }

            EditorGUILayout.Space();
            _scroll = EditorGUILayout.BeginScrollView(_scroll);
            EditorGUILayout.TextArea(_status, GUILayout.ExpandHeight(true));
            EditorGUILayout.EndScrollView();
        }

        private void Import()
        {
#if !NEWTONSOFT_JSON
            _status = "The importer needs the Newtonsoft Json package.\n" +
                      "Package Manager -> Install package by name -> com.unity.nuget.newtonsoft-json";
            Debug.LogError("[Jitaku] " + _status);
#else
            var log = new List<string>();

            try
            {
                AssetDatabase.StartAssetEditing();

                if (_importSpells)
                {
                    log.Add(ImportSpells());
                }

                if (_importMonsters)
                {
                    log.Add(ImportMonsters());
                }

                if (_importConditions)
                {
                    log.Add(ImportConditions());
                }
            }
            catch (Exception exception)
            {
                log.Add($"FAILED: {exception.Message}");
                Debug.LogException(exception);
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
            }

            _status = string.Join("\n", log);
            Debug.Log("[Jitaku] SRD import complete.\n" + _status);
#endif
        }

#if NEWTONSOFT_JSON
        private static Newtonsoft.Json.Linq.JArray LoadResults(string fileName)
        {
            var path = Path.Combine(RawFolder, fileName);

            if (!File.Exists(path))
            {
                throw new FileNotFoundException(
                    $"{path} is missing. Run the SrdFetch tool to populate the cache.", path);
            }

            var root = Newtonsoft.Json.Linq.JObject.Parse(File.ReadAllText(path));
            return (Newtonsoft.Json.Linq.JArray)root["results"];
        }

        private string ImportSpells()
        {
            var results = LoadResults("spells.json");
            Directory.CreateDirectory(SpellFolder);

            var created = 0;
            var updated = 0;
            var skipped = 0;

            foreach (var entry in results)
            {
                var slug = entry.Value<string>("slug");
                if (string.IsNullOrWhiteSpace(slug))
                {
                    continue;
                }

                var path = $"{SpellFolder}/{slug}.asset";
                var existing = AssetDatabase.LoadAssetAtPath<SpellAsset>(path);

                if (existing != null && !_overwriteExisting)
                {
                    skipped++;
                    continue;
                }

                var asset = existing ?? CreateInstance<SpellAsset>();

                asset.ApplyImportedReference(
                    slug,
                    entry.Value<string>("name"),
                    entry.Value<int?>("level_int") ?? 0,
                    entry.Value<string>("school"),
                    entry.Value<string>("casting_time"),
                    entry.Value<string>("range"),
                    entry.Value<string>("duration"),
                    entry.Value<string>("components"),
                    entry.Value<bool?>("requires_concentration") ?? false,
                    entry.Value<bool?>("can_be_cast_as_ritual") ?? false,
                    entry.Value<string>("dnd_class"),
                    entry.Value<string>("desc"),
                    entry.Value<string>("higher_level"));

                if (existing == null)
                {
                    AssetDatabase.CreateAsset(asset, path);
                    created++;
                }
                else
                {
                    EditorUtility.SetDirty(asset);
                    updated++;
                }
            }

            return $"Spells: {created} created, {updated} updated, {skipped} left alone. " +
                   "Each one still needs its gameplay mapping before it can be cast.";
        }

        private string ImportMonsters()
        {
            var results = LoadResults("monsters.json");
            Directory.CreateDirectory(MonsterFolder);

            var created = 0;
            var updated = 0;
            var skipped = 0;

            foreach (var entry in results)
            {
                var slug = entry.Value<string>("slug");
                var challengeRating = entry.Value<float?>("cr") ?? 0f;

                if (string.IsNullOrWhiteSpace(slug) || challengeRating > _maxChallengeRating)
                {
                    continue;
                }

                var path = $"{MonsterFolder}/{slug}.asset";
                var existing = AssetDatabase.LoadAssetAtPath<CharacterDefinition>(path);

                if (existing != null && !_overwriteExisting)
                {
                    skipped++;
                    continue;
                }

                var asset = existing ?? CreateInstance<CharacterDefinition>();
                ApplyMonster(asset, entry, challengeRating);

                if (existing == null)
                {
                    AssetDatabase.CreateAsset(asset, path);
                    created++;
                }
                else
                {
                    EditorUtility.SetDirty(asset);
                    updated++;
                }
            }

            return $"Monsters (CR <= {_maxChallengeRating:0.##}): {created} created, {updated} updated, {skipped} left alone.";
        }

        private static void ApplyMonster(CharacterDefinition asset, Newtonsoft.Json.Linq.JToken entry, float challengeRating)
        {
            var serialized = new SerializedObject(asset);

            var name = entry.Value<string>("name") ?? "Unnamed";
            serialized.FindProperty("characterId").stringValue = entry.Value<string>("slug");
            serialized.FindProperty("displayName").stringValue = name;
            serialized.FindProperty("className").stringValue =
                $"{entry.Value<string>("size")} {entry.Value<string>("type")}".Trim();

            // Monsters have no class levels. This maps CR to the level that yields the same
            // proficiency bonus, so attack and save maths comes out right.
            serialized.FindProperty("level").intValue = LevelForProficiencyOfChallengeRating(challengeRating);

            serialized.FindProperty("strength").intValue = entry.Value<int?>("strength") ?? 10;
            serialized.FindProperty("dexterity").intValue = entry.Value<int?>("dexterity") ?? 10;
            serialized.FindProperty("constitution").intValue = entry.Value<int?>("constitution") ?? 10;
            serialized.FindProperty("intelligence").intValue = entry.Value<int?>("intelligence") ?? 10;
            serialized.FindProperty("wisdom").intValue = entry.Value<int?>("wisdom") ?? 10;
            serialized.FindProperty("charisma").intValue = entry.Value<int?>("charisma") ?? 10;

            serialized.FindProperty("maxHitPoints").intValue = Mathf.Max(1, entry.Value<int?>("hit_points") ?? 1);
            serialized.FindProperty("armorClass").intValue = entry.Value<int?>("armor_class") ?? 10;
            serialized.FindProperty("speedFeet").intValue = WalkSpeed(entry);

            ApplySaves(serialized, entry);
            ApplySkills(serialized, entry);
            ApplyWeapon(serialized, entry);

            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static int WalkSpeed(Newtonsoft.Json.Linq.JToken entry)
        {
            var speed = entry["speed"];
            if (speed == null || speed.Type != Newtonsoft.Json.Linq.JTokenType.Object)
            {
                return 30;
            }

            return speed.Value<int?>("walk") ?? 30;
        }

        private static void ApplySaves(SerializedObject serialized, Newtonsoft.Json.Linq.JToken entry)
        {
            var saves = serialized.FindProperty("savingThrows");
            saves.ClearArray();

            var index = 0;
            foreach (var ability in (Ability[])Enum.GetValues(typeof(Ability)))
            {
                var key = ability.ToString().ToLowerInvariant() + "_save";
                if (entry[key] == null || entry[key].Type == Newtonsoft.Json.Linq.JTokenType.Null)
                {
                    continue;
                }

                saves.InsertArrayElementAtIndex(index);
                saves.GetArrayElementAtIndex(index).enumValueIndex = (int)ability;
                index++;
            }
        }

        /// <summary>
        /// Monster stat blocks list flat skill bonuses rather than proficiency, so this infers
        /// the tier by comparing the listed bonus to what proficiency or expertise would give.
        /// An approximation, and close enough for encounter maths.
        /// </summary>
        private static void ApplySkills(SerializedObject serialized, Newtonsoft.Json.Linq.JToken entry)
        {
            var skillsProperty = serialized.FindProperty("skills");
            skillsProperty.ClearArray();

            var skills = entry["skills"];
            if (skills == null || skills.Type != Newtonsoft.Json.Linq.JTokenType.Object)
            {
                return;
            }

            var level = serialized.FindProperty("level").intValue;
            var proficiencyBonus = Proficiency.BonusForLevel(Mathf.Clamp(level, Proficiency.MinLevel, Proficiency.MaxLevel));
            var index = 0;

            foreach (var property in ((Newtonsoft.Json.Linq.JObject)skills).Properties())
            {
                var skillName = property.Name.Replace("_", string.Empty);
                if (!Enum.TryParse(skillName, true, out Skill skill))
                {
                    continue;
                }

                var listedBonus = property.Value.ToObject<int?>() ?? 0;
                var ability = Skills.AbilityFor(skill);
                var abilityScore = serialized.FindProperty(ability.ToString().ToLowerInvariant()).intValue;
                var abilityModifier = AbilityScores.ModifierForScore(abilityScore);

                var tier = listedBonus >= abilityModifier + proficiencyBonus * 2
                    ? ProficiencyTier.Expertise
                    : listedBonus >= abilityModifier + proficiencyBonus
                        ? ProficiencyTier.Proficient
                        : ProficiencyTier.None;

                if (tier == ProficiencyTier.None)
                {
                    continue;
                }

                skillsProperty.InsertArrayElementAtIndex(index);
                var element = skillsProperty.GetArrayElementAtIndex(index);
                element.FindPropertyRelative("skill").enumValueIndex = (int)skill;
                element.FindPropertyRelative("tier").enumValueIndex = (int)tier;
                index++;
            }
        }

        private static readonly Regex ReachPattern = new Regex(@"reach\s+(\d+)\s*ft", RegexOptions.IgnoreCase);

        /// <summary>
        /// Takes the monster's first damaging action as its weapon. Open5e's damage_bonus
        /// already includes the ability modifier, so the profile is flagged not to add it
        /// again - double-counting there would quietly inflate every monster's damage.
        /// </summary>
        private static void ApplyWeapon(SerializedObject serialized, Newtonsoft.Json.Linq.JToken entry)
        {
            var actions = entry["actions"] as Newtonsoft.Json.Linq.JArray;
            var action = actions?.FirstOrDefault(a => !string.IsNullOrWhiteSpace(a.Value<string>("damage_dice")));

            var weapon = serialized.FindProperty("weapon");

            if (action == null)
            {
                weapon.FindPropertyRelative("weaponName").stringValue = "Unarmed";
                weapon.FindPropertyRelative("damageExpression").stringValue = "1d4";
                weapon.FindPropertyRelative("reachFeet").intValue = 5;
                weapon.FindPropertyRelative("isRanged").boolValue = false;
                weapon.FindPropertyRelative("proficient").boolValue = true;
                weapon.FindPropertyRelative("addAbilityModifierToDamage").boolValue = true;
                return;
            }

            var dice = action.Value<string>("damage_dice");
            var bonus = action.Value<int?>("damage_bonus") ?? 0;
            var description = action.Value<string>("desc") ?? string.Empty;

            var expression = bonus > 0
                ? $"{dice}+{bonus.ToString(CultureInfo.InvariantCulture)}"
                : dice;

            var reachMatch = ReachPattern.Match(description);
            var reach = reachMatch.Success ? int.Parse(reachMatch.Groups[1].Value, CultureInfo.InvariantCulture) : 5;
            var isRanged = description.IndexOf("Ranged Weapon Attack", StringComparison.OrdinalIgnoreCase) >= 0
                           || description.IndexOf("Ranged Spell Attack", StringComparison.OrdinalIgnoreCase) >= 0;

            var strength = serialized.FindProperty("strength").intValue;
            var dexterity = serialized.FindProperty("dexterity").intValue;
            var attackAbility = isRanged || dexterity > strength ? Ability.Dexterity : Ability.Strength;

            weapon.FindPropertyRelative("weaponName").stringValue = action.Value<string>("name");
            weapon.FindPropertyRelative("damageExpression").stringValue = expression;
            weapon.FindPropertyRelative("attackAbility").enumValueIndex = (int)attackAbility;
            weapon.FindPropertyRelative("reachFeet").intValue = Mathf.Max(5, reach);
            weapon.FindPropertyRelative("isRanged").boolValue = isRanged;
            weapon.FindPropertyRelative("proficient").boolValue = true;
            weapon.FindPropertyRelative("addAbilityModifierToDamage").boolValue = false;
        }

        private string ImportConditions()
        {
            var results = LoadResults("conditions.json");
            Directory.CreateDirectory(ReferenceFolder);

            var created = 0;
            var updated = 0;

            foreach (var entry in results)
            {
                var slug = entry.Value<string>("slug");
                if (string.IsNullOrWhiteSpace(slug))
                {
                    continue;
                }

                var path = $"{ReferenceFolder}/condition_{slug}.asset";
                var existing = AssetDatabase.LoadAssetAtPath<SrdReferenceEntry>(path);

                if (existing != null && !_overwriteExisting)
                {
                    continue;
                }

                var asset = existing ?? CreateInstance<SrdReferenceEntry>();
                asset.Apply(slug, entry.Value<string>("name"), entry.Value<string>("desc"), "condition");

                if (existing == null)
                {
                    AssetDatabase.CreateAsset(asset, path);
                    created++;
                }
                else
                {
                    EditorUtility.SetDirty(asset);
                    updated++;
                }
            }

            return $"Conditions: {created} created, {updated} updated.";
        }

        /// <summary>
        /// Levels chosen so the proficiency bonus matches the monster's by challenge rating:
        /// +2 up to CR 4, +3 to CR 8, +4 to CR 12, +5 to CR 16, +6 above that.
        /// </summary>
        private static int LevelForProficiencyOfChallengeRating(float challengeRating)
        {
            if (challengeRating <= 4f) return 1;
            if (challengeRating <= 8f) return 5;
            if (challengeRating <= 12f) return 9;
            if (challengeRating <= 16f) return 13;
            return 17;
        }
#endif
    }
}
