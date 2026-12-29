using System.Collections.Generic;

namespace Game.Core
{
    /// <summary>Special spaces. They act only on a pawn that arrives by a dice move, and never chain.</summary>
    public enum TileType
    {
        None = 0,
        /// <summary>Jump forward <see cref="RulesetConfig.TileBoostSpaces"/> spaces.</summary>
        Boost = 1,
        /// <summary>Roll again after this move.</summary>
        RollAgain = 2,
        /// <summary>The pawn picks up a shield that absorbs one capture.</summary>
        Shield = 3,
        /// <summary>A lone pawn standing here cannot be landed on.</summary>
        Safe = 4,
        /// <summary>Slide back <see cref="RulesetConfig.TileTrapSpaces"/> spaces.</summary>
        Trap = 5,
        /// <summary>Trade places with the nearest lone opposing pawn ahead.</summary>
        Swap = 6,
        /// <summary>Shown instead of the real type until a pawn lands on a hidden tile.</summary>
        Mystery = 7,
    }

    /// <summary>Chooses where the special tiles go for one match. Same random source, same board.</summary>
    public static class TileLayout
    {
        internal const int HiddenFlag = 10;

        private static readonly TileType[] Kinds =
        {
            TileType.Boost, TileType.RollAgain, TileType.Shield, TileType.Safe, TileType.Trap, TileType.Swap,
        };

        /// <summary>
        /// Returns one entry per space (index = space number). Tiles keep clear of the entry space, of the last
        /// stretch before the checkpoint, and of each other. Roughly a quarter are face-down "mystery" tiles.
        /// </summary>
        public static int[] Generate(RulesetConfig config, IRandomSource random, int count)
        {
            var tiles = new int[config.BoardLength + 1];
            int first = config.EntrySpace + 2;
            int last = config.CheckpointSpace - 1 - config.TileBoostSpaces; // a boost from here still stops short of the checkpoint

            var free = new List<int>();
            int gateLanding = config.EntrySpace + config.DeployRoll; // where a pawn jumping a tower on space 1 comes down
            for (int s = first; s <= last; s++) if (s != gateLanding) free.Add(s);

            // A shuffled bag of kinds, refilled when empty, so a board never gets six traps.
            var bag = new List<TileType>();
            for (int placed = 0; placed < count && free.Count > 0; placed++)
            {
                int pick = random.RollDie(free.Count) - 1;
                int space = free[pick];
                free.RemoveAll(s => s >= space - 1 && s <= space + 1);

                if (bag.Count == 0) bag.AddRange(Kinds);
                int k = random.RollDie(bag.Count) - 1;
                var kind = bag[k];
                bag.RemoveAt(k);

                bool hidden = kind != TileType.Safe && random.RollDie(4) == 1;
                tiles[space] = (int)kind + (hidden ? HiddenFlag : 0);
            }

            // A trap exactly one boost-length after a boost would only bounce the pawn straight back.
            for (int s = first; s + config.TileBoostSpaces < tiles.Length; s++)
            {
                int ahead = s + config.TileBoostSpaces;
                if (tiles[s] % HiddenFlag == (int)TileType.Boost && tiles[ahead] % HiddenFlag == (int)TileType.Trap)
                {
                    tiles[ahead] = tiles[ahead] - (int)TileType.Trap + (int)TileType.Shield;
                }
            }
            return tiles;
        }
    }
}
