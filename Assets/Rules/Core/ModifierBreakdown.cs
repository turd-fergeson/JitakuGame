using System.Collections;
using System.Collections.Generic;
using System.Linq;

namespace Jitaku.Rules.Core
{
    public readonly struct ModifierComponent
    {
        public ModifierComponent(string label, int value)
        {
            Label = label;
            Value = value;
        }

        public string Label { get; }
        public int Value { get; }

        public string Signed => Value >= 0 ? $"+{Value}" : Value.ToString();

        public override string ToString() => $"{Label} {Signed}";
    }

    /// <summary>
    /// An itemised list of everything contributing to a roll. This exists so the UI can
    /// show the player the full arithmetic ("1d20 +2 WIS +2 Proficiency vs DC 15"),
    /// which is the core pleasure of a 5e-derived game.
    /// </summary>
    public sealed class ModifierBreakdown : IEnumerable<ModifierComponent>
    {
        private readonly List<ModifierComponent> _components = new List<ModifierComponent>();

        public int Total => _components.Sum(c => c.Value);

        public int Count => _components.Count;

        public ModifierBreakdown Add(string label, int value)
        {
            if (value != 0)
            {
                _components.Add(new ModifierComponent(label, value));
            }

            return this;
        }

        public ModifierBreakdown AddRange(IEnumerable<ModifierComponent> components)
        {
            if (components == null)
            {
                return this;
            }

            foreach (var component in components)
            {
                Add(component.Label, component.Value);
            }

            return this;
        }

        public string Signed => Total >= 0 ? $"+{Total}" : Total.ToString();

        public string Describe() => _components.Count == 0
            ? "no modifiers"
            : string.Join(" ", _components.Select(c => $"{c.Signed} {c.Label}"));

        public IEnumerator<ModifierComponent> GetEnumerator() => _components.GetEnumerator();

        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

        public override string ToString() => Describe();
    }
}
