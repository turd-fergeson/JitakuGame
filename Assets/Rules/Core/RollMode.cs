namespace Jitaku.Rules.Core
{
    public enum RollMode
    {
        Normal,
        Advantage,
        Disadvantage
    }

    public static class RollModes
    {
        /// <summary>
        /// SRD: if circumstances grant both advantage and disadvantage, you have neither,
        /// regardless of how many sources of each there are.
        /// </summary>
        public static RollMode Combine(bool anyAdvantage, bool anyDisadvantage)
        {
            if (anyAdvantage == anyDisadvantage)
            {
                return RollMode.Normal;
            }

            return anyAdvantage ? RollMode.Advantage : RollMode.Disadvantage;
        }

        public static RollMode Combine(RollMode a, RollMode b)
        {
            var advantage = a == RollMode.Advantage || b == RollMode.Advantage;
            var disadvantage = a == RollMode.Disadvantage || b == RollMode.Disadvantage;
            return Combine(advantage, disadvantage);
        }
    }
}
