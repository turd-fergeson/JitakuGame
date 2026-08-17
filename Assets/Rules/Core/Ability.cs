namespace Jitaku.Rules.Core
{
    public enum Ability
    {
        Strength,
        Dexterity,
        Constitution,
        Intelligence,
        Wisdom,
        Charisma
    }

    public static class AbilityExtensions
    {
        public static string ShortName(this Ability ability)
        {
            switch (ability)
            {
                case Ability.Strength: return "STR";
                case Ability.Dexterity: return "DEX";
                case Ability.Constitution: return "CON";
                case Ability.Intelligence: return "INT";
                case Ability.Wisdom: return "WIS";
                case Ability.Charisma: return "CHA";
                default: return ability.ToString();
            }
        }
    }
}
