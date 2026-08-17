using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;

namespace Jitaku.Rules.Core
{
    public readonly struct D20Roll
    {
        public D20Roll(RollMode mode, int first, int? second)
        {
            Mode = mode;
            First = first;
            Second = second;
        }

        public RollMode Mode { get; }
        public int First { get; }
        public int? Second { get; }

        public int Natural
        {
            get
            {
                if (!Second.HasValue)
                {
                    return First;
                }

                return Mode == RollMode.Advantage
                    ? Math.Max(First, Second.Value)
                    : Math.Min(First, Second.Value);
            }
        }

        public bool IsNatural20 => Natural == 20;
        public bool IsNatural1 => Natural == 1;

        public string Describe()
        {
            if (!Second.HasValue)
            {
                return $"d20({First})";
            }

            var tag = Mode == RollMode.Advantage ? "adv" : "dis";
            return $"d20 {tag}({First},{Second.Value})\u2192{Natural}";
        }

        public override string ToString() => Describe();
    }

    public static class Dice
    {
        public const int D20Sides = 20;

        public static int Roll(IRandomSource rng, int sides)
        {
            if (rng == null) throw new ArgumentNullException(nameof(rng));
            if (sides < 1) throw new ArgumentOutOfRangeException(nameof(sides), sides, "Dice need at least one side.");
            return rng.Next(1, sides + 1);
        }

        public static int RollSum(IRandomSource rng, int count, int sides)
        {
            var total = 0;
            for (var i = 0; i < count; i++)
            {
                total += Roll(rng, sides);
            }

            return total;
        }

        public static D20Roll RollD20(IRandomSource rng, RollMode mode = RollMode.Normal)
        {
            var first = Roll(rng, D20Sides);
            if (mode == RollMode.Normal)
            {
                return new D20Roll(mode, first, null);
            }

            var second = Roll(rng, D20Sides);
            return new D20Roll(mode, first, second);
        }
    }

    /// <summary>
    /// A parsed dice expression such as "2d6+3", "1d8", or "4" (flat value).
    /// Kept as data so damage can be doubled on a critical hit by rolling the
    /// dice component twice while adding the flat modifier only once.
    /// </summary>
    public sealed class DiceExpression
    {
        private static readonly Regex Pattern = new Regex(
            @"^\s*(?<terms>[+-]?\s*(\d+d\d+|\d+)(\s*[+-]\s*(\d+d\d+|\d+))*)\s*$",
            RegexOptions.Compiled | RegexOptions.IgnoreCase);

        private static readonly Regex TermPattern = new Regex(
            @"(?<sign>[+-])?\s*(?:(?<count>\d+)d(?<sides>\d+)|(?<flat>\d+))",
            RegexOptions.Compiled | RegexOptions.IgnoreCase);

        private readonly List<DicePart> _diceParts;

        private DiceExpression(string source, List<DicePart> diceParts, int flatModifier)
        {
            Source = source;
            _diceParts = diceParts;
            FlatModifier = flatModifier;
        }

        public string Source { get; }
        public int FlatModifier { get; }
        public IReadOnlyList<DicePart> DiceParts => _diceParts;

        public static DiceExpression Parse(string expression)
        {
            if (string.IsNullOrWhiteSpace(expression))
            {
                throw new FormatException("Dice expression is empty.");
            }

            if (!Pattern.IsMatch(expression))
            {
                throw new FormatException($"'{expression}' is not a valid dice expression (expected e.g. '2d6+3').");
            }

            var diceParts = new List<DicePart>();
            var flat = 0;

            foreach (Match term in TermPattern.Matches(expression))
            {
                if (!term.Success || term.Length == 0)
                {
                    continue;
                }

                var sign = term.Groups["sign"].Value == "-" ? -1 : 1;

                if (term.Groups["flat"].Success)
                {
                    flat += sign * int.Parse(term.Groups["flat"].Value, CultureInfo.InvariantCulture);
                    continue;
                }

                var count = int.Parse(term.Groups["count"].Value, CultureInfo.InvariantCulture);
                var sides = int.Parse(term.Groups["sides"].Value, CultureInfo.InvariantCulture);
                diceParts.Add(new DicePart(count, sides, sign));
            }

            return new DiceExpression(expression.Trim(), diceParts, flat);
        }

        public static bool TryParse(string expression, out DiceExpression result)
        {
            try
            {
                result = Parse(expression);
                return true;
            }
            catch (FormatException)
            {
                result = null;
                return false;
            }
        }

        public int Roll(IRandomSource rng, bool doubleDice = false)
        {
            var iterations = doubleDice ? 2 : 1;
            var total = FlatModifier;

            foreach (var part in _diceParts)
            {
                for (var i = 0; i < iterations; i++)
                {
                    total += part.Sign * Dice.RollSum(rng, part.Count, part.Sides);
                }
            }

            return Math.Max(0, total);
        }

        public int Average(bool doubleDice = false)
        {
            var iterations = doubleDice ? 2 : 1;
            var total = (double)FlatModifier;

            foreach (var part in _diceParts)
            {
                total += iterations * part.Sign * part.Count * (part.Sides + 1) / 2.0;
            }

            return (int)Math.Max(0, Math.Floor(total));
        }

        public override string ToString() => Source;

        public readonly struct DicePart
        {
            public DicePart(int count, int sides, int sign)
            {
                Count = count;
                Sides = sides;
                Sign = sign;
            }

            public int Count { get; }
            public int Sides { get; }
            public int Sign { get; }

            public override string ToString() => $"{(Sign < 0 ? "-" : string.Empty)}{Count}d{Sides}";
        }
    }
}
