namespace Jitaku.Rules.Core
{
    public enum CheckKind
    {
        AbilityCheck,
        SkillCheck,
        SavingThrow,
        AttackRoll,
        Initiative
    }

    public sealed class CheckOutcome
    {
        public CheckOutcome(
            CheckKind kind,
            string label,
            D20Roll roll,
            ModifierBreakdown modifiers,
            int? difficultyClass,
            bool success)
        {
            Kind = kind;
            Label = label;
            Roll = roll;
            Modifiers = modifiers;
            DifficultyClass = difficultyClass;
            Success = success;
        }

        public CheckKind Kind { get; }
        public string Label { get; }
        public D20Roll Roll { get; }
        public ModifierBreakdown Modifiers { get; }
        public int? DifficultyClass { get; }
        public bool Success { get; }

        public int Total => Roll.Natural + Modifiers.Total;

        public bool IsNatural20 => Roll.IsNatural20;
        public bool IsNatural1 => Roll.IsNatural1;

        /// <summary>
        /// Player-facing arithmetic, e.g.
        /// "Persuasion: d20(14) +2 CHA +2 Proficiency = 18 vs DC 15 - success".
        /// </summary>
        public string Explain()
        {
            var math = $"{Label}: {Roll.Describe()} {Modifiers.Describe()} = {Total}";

            if (!DifficultyClass.HasValue)
            {
                return math;
            }

            var verb = Kind == CheckKind.AttackRoll ? "AC" : "DC";
            var result = Success ? "success" : "failure";

            if (Kind == CheckKind.AttackRoll)
            {
                if (Roll.IsNatural20)
                {
                    result = "critical hit";
                }
                else if (Roll.IsNatural1)
                {
                    result = "critical miss";
                }
                else
                {
                    result = Success ? "hit" : "miss";
                }
            }

            return $"{math} vs {verb} {DifficultyClass.Value} - {result}";
        }

        public override string ToString() => Explain();
    }
}
