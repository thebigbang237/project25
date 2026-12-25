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
        /// How many tries a player with no pawn on the route gets to roll the deploy number in one turn.
        /// 1 = the confirmed Classic rule. 3 = the common "three tries to get out" house rule. OPTION UNDER REVIEW.
        /// </summary>
        public int EntryAttempts = 1;

        /// <summary>Number of friendly pawns on one space that makes a tower.</summary>
        public int MinTowerSize = 2;

        /// <summary>ASSUMED: one six may pass several opposing towers.</summary>
        public bool SixPassesMultipleTowers = true;

        public BlockedEntryRule BlockedEntry = BlockedEntryRule.GateThenJump;

        /// <summary>ASSUMED: dice rolled inside the checkpoint duel never grant extra turns.</summary>
        public bool DuelRollsGrantExtraTurn = false;

        public int EntrySpace { get { return 1; } }
        public int CheckpointSpace { get { return BoardLength; } }

        public static RulesetConfig ClassicV1()
        {
            return new RulesetConfig();
        }
    }
}
