using System;
using System.Collections.Generic;

namespace Jitaku.Rules.Core
{
    public sealed class AbilityScores
    {
        private readonly Dictionary<Ability, int> _scores;

        public AbilityScores(int strength, int dexterity, int constitution, int intelligence, int wisdom, int charisma)
        {
            _scores = new Dictionary<Ability, int>
            {
                { Ability.Strength, strength },
                { Ability.Dexterity, dexterity },
                { Ability.Constitution, constitution },
                { Ability.Intelligence, intelligence },
                { Ability.Wisdom, wisdom },
                { Ability.Charisma, charisma }
            };
        }

        public int Score(Ability ability) => _scores[ability];

        public void SetScore(Ability ability, int value) => _scores[ability] = value;

        /// <summary>
        /// Ability modifier, floor((score - 10) / 2).
        /// Must floor rather than truncate: C# integer division rounds toward zero,
        /// which would give a score of 7 a modifier of -1 instead of the correct -2.
        /// </summary>
        public int Modifier(Ability ability) => ModifierForScore(_scores[ability]);

        public static int ModifierForScore(int score) => (int)Math.Floor((score - 10) / 2.0);

        public AbilityScores Clone() => new AbilityScores(
            _scores[Ability.Strength],
            _scores[Ability.Dexterity],
            _scores[Ability.Constitution],
            _scores[Ability.Intelligence],
            _scores[Ability.Wisdom],
            _scores[Ability.Charisma]);
    }
}
