using System.Collections.Generic;
using System.Linq;
using Jitaku.Rules.Core;

namespace Jitaku.Rules.Combat
{
    public static class Initiative
    {
        /// <summary>
        /// Rolls initiative for every combatant and returns them in turn order.
        /// Surprise is modelled the SRD 5.2 way: a surprised creature rolls its
        /// initiative with disadvantage rather than losing its first turn outright.
        /// </summary>
        public static List<Combatant> RollOrder(
            IEnumerable<Combatant> combatants,
            IRandomSource rng,
            ISet<string> surprisedNames = null)
        {
            var list = combatants.ToList();

            foreach (var combatant in list)
            {
                var surprised = surprisedNames != null && surprisedNames.Contains(combatant.Name);
                var mode = surprised ? RollMode.Disadvantage : RollMode.Normal;

                var roll = Dice.RollD20(rng, mode);
                combatant.Initiative = roll.Natural + combatant.Sheet.InitiativeModifier;
                combatant.InitiativeTiebreak = combatant.Sheet.InitiativeModifier;
            }

            return list
                .OrderByDescending(c => c.Initiative)
                .ThenByDescending(c => c.InitiativeTiebreak)
                .ThenBy(c => c.Name)
                .ToList();
        }
    }
}
