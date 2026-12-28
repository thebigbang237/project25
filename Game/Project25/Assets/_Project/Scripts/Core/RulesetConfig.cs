namespace Game.Core
{
    /// <summary>What happens when a player rolls the deploy number while an opposing tower holds the entry space.</summary>
    public enum BlockedEntryRule
    {
        /// <summary>Deployment is simply impossible while the entry space is blocked.</summary>
        Blocked = 0,

        /// <summary>
        /// First six: the pawn waits at the gate (nothing moves). A second six in the same turn lets that pawn
        /// leave home and cross the tower in one go. Owner ruling 2026-12-25, landing space pending confirmation.
        /// </summary>
        GateThenJump = 1,
    }

    /// <summary>
    /// Every tunable rule lives here so that modes are configuration, not code.
    /// See Documentation/RULESET_CLASSIC_v1.md for the source of each value.
    /// </summary>
    public sealed class RulesetConfig
    {
        public string Id = "classic";
        public int Version = 1;

        public int BoardLength = 25;
        public int PawnsPerPlayer = 4;
        public int DieSides = 6;

        /// <summary>Roll needed to bring a pawn from home onto the entry space.</summary>
        public int DeployRoll = 6;

        /// <summary>Roll that grants another roll.</summary>
        public int ExtraTurnRoll = 6;

        /// <summary>Roll that allows passing over opposing towers.</summary>
        public int TowerPassRoll = 6;

        /// <summary>0 = unlimited (owner ruling: a six always grants another roll).</summary>
        public int MaxRollsPerTurn = 0;
        /// <summary>
        /// Chance (percent) of rolling the deploy number while the player is stuck, see <see cref="DiceModel"/>.
        /// A plain die gives about 17. 0 switches the help off. 33 was chosen from simulation: in a 4-player
        /// match it cuts wasted rolls from 39% to 26% and halves the longest wait, without moving seat balance.
        /// </summary>
        public int StuckSixChancePercent = 33;

        /// <summary>Number of friendly pawns on one space that makes a tower.</summary>
        public int MinTowerSize = 2;

        /// <summary>ASSUMED: one six may pass several opposing towers.</summary>
        public bool SixPassesMultipleTowers = true;

        public BlockedEntryRule BlockedEntry = BlockedEntryRule.GateThenJump;

        /// <summary>ASSUMED: dice rolled inside the checkpoint duel never grant extra turns.</summary>
        public bool DuelRollsGrantExtraTurn = false;
        /// <summary>
        /// False (Classic): the first player to complete every pawn wins and the match ends.
        /// True: finishers wait while the others play on for second, third... The last player left is the loser.
        /// </summary>
        public bool PlayToLastPlace = false;
        /// <summary>How far a Boost tile carries a pawn, and how far a Trap tile sends it back.</summary>
        public int TileBoostSpaces = 3;
        public int TileTrapSpaces = 3;

        public int EntrySpace { get { return 1; } }
        public int CheckpointSpace { get { return BoardLength; } }

        public static RulesetConfig ClassicV1()
        {
            return new RulesetConfig();
        }
    }
}
