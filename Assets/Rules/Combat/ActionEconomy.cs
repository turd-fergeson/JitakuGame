using System;

namespace Jitaku.Rules.Combat
{
    /// <summary>
    /// One creature's resources for a single round: one action, one bonus action,
    /// one reaction, and a movement allowance in feet. This is the piece that no
    /// off-the-shelf tactics kit models correctly, because kits assume action points.
    /// </summary>
    public sealed class ActionEconomy
    {
        private readonly int _baseSpeedFeet;

        public ActionEconomy(int speedFeet)
        {
            _baseSpeedFeet = Math.Max(0, speedFeet);

            // Everyone has their reaction available from the start of combat, before
            // their first turn comes round, so opportunity attacks work in round one.
            ReactionAvailable = true;
            BeginRound();
        }

        public bool ActionAvailable { get; private set; }
        public bool BonusActionAvailable { get; private set; }
        public bool ReactionAvailable { get; private set; }
        public int MovementRemainingFeet { get; private set; }
        public int MovementAllowanceFeet { get; private set; }

        public void BeginRound()
        {
            ActionAvailable = true;
            BonusActionAvailable = true;
            MovementAllowanceFeet = _baseSpeedFeet;
            MovementRemainingFeet = _baseSpeedFeet;
        }

        /// <summary>
        /// Reactions refresh at the start of your turn, so a creature that reacted
        /// during someone else's turn stays spent until its own turn comes round.
        /// </summary>
        public void RefreshReaction() => ReactionAvailable = true;

        public bool TrySpendAction()
        {
            if (!ActionAvailable) return false;
            ActionAvailable = false;
            return true;
        }

        public bool TrySpendBonusAction()
        {
            if (!BonusActionAvailable) return false;
            BonusActionAvailable = false;
            return true;
        }

        public bool TrySpendReaction()
        {
            if (!ReactionAvailable) return false;
            ReactionAvailable = false;
            return true;
        }

        public bool CanMove(int feet) => feet >= 0 && feet <= MovementRemainingFeet;

        public bool TrySpendMovement(int feet)
        {
            if (!CanMove(feet)) return false;
            MovementRemainingFeet -= feet;
            return true;
        }

        /// <summary>Dash: spend the action to gain movement equal to your speed again.</summary>
        public bool TryDash()
        {
            if (!TrySpendAction()) return false;
            MovementAllowanceFeet += _baseSpeedFeet;
            MovementRemainingFeet += _baseSpeedFeet;
            return true;
        }

        public void ForfeitMovement() => MovementRemainingFeet = 0;

        public void ForfeitAllActions()
        {
            ActionAvailable = false;
            BonusActionAvailable = false;
            MovementRemainingFeet = 0;
        }

        public override string ToString() =>
            $"action:{(ActionAvailable ? "y" : "n")} bonus:{(BonusActionAvailable ? "y" : "n")} " +
            $"reaction:{(ReactionAvailable ? "y" : "n")} move:{MovementRemainingFeet}ft";
    }
}
