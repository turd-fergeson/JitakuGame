using System.Collections;
using System.Collections.Generic;
using System.Linq;

namespace Jitaku.Rules.Core
{
    public enum Condition
    {
        Blinded,
        Charmed,
        Deafened,
        Frightened,
        Grappled,
        Incapacitated,
        Invisible,
        Paralyzed,
        Petrified,
        Poisoned,
        Prone,
        Restrained,
        Stunned,
        Unconscious
    }

    public sealed class ConditionSet : IEnumerable<Condition>
    {
        private readonly HashSet<Condition> _conditions = new HashSet<Condition>();

        public int Count => _conditions.Count;

        public bool Has(Condition condition) => _conditions.Contains(condition);

        public bool HasAny(params Condition[] conditions) => conditions.Any(_conditions.Contains);

        public bool Add(Condition condition) => _conditions.Add(condition);

        public bool Remove(Condition condition) => _conditions.Remove(condition);

        public void Clear() => _conditions.Clear();

        /// <summary>
        /// Conditions that prevent a creature from taking actions or reactions.
        /// Paralyzed, Petrified, Stunned, and Unconscious all include Incapacitated.
        /// </summary>
        public bool IsIncapacitated => HasAny(
            Condition.Incapacitated,
            Condition.Paralyzed,
            Condition.Petrified,
            Condition.Stunned,
            Condition.Unconscious);

        /// <summary>Conditions that reduce speed to 0.</summary>
        public bool CannotMove => IsIncapacitated || HasAny(
            Condition.Grappled,
            Condition.Restrained);

        public IEnumerator<Condition> GetEnumerator() => _conditions.GetEnumerator();

        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

        public override string ToString() => _conditions.Count == 0
            ? "none"
            : string.Join(", ", _conditions.OrderBy(c => c.ToString()));
    }
}
