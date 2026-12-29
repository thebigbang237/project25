using System;
using System.Globalization;
using System.Text;

namespace Game.Core
{
    /// <summary>
    /// Compact, stable text form of a <see cref="GameState"/> for save, reconnect, replay and comparison.
    /// Two states are identical exactly when their encodings are identical.
    /// </summary>
    public static class GameStateCodec
    {
        private const string Header = "GS2";

        public static string Encode(GameState s)
        {
            var sb = new StringBuilder(96);
            sb.Append(Header);
            Append(sb, s.PlayerCount);
            Append(sb, s.PawnsPerPlayer);
            Append(sb, s.ActivePlayer);
            Append(sb, (int)s.Phase);
            Append(sb, s.CurrentRoll);
            Append(sb, s.RollsThisTurn);
            Append(sb, s.GatePawn);
            Append(sb, s.DuelPawn);
            Append(sb, s.CheckpointRoll);
            Append(sb, s.Winner);
            Append(sb, s.Sequence);
            for (int i = 0; i < s.Pawns.Length; i++)
            {
                Append(sb, (s.Pawns[i].Shielded ? 1000 : 0) + (int)s.Pawns[i].Status * 100 + s.Pawns[i].Space);
            }
            for (int i = 0; i < s.PlayerCount; i++) Append(sb, s.Places[i]);
            int tileCount = s.Tiles == null ? 0 : s.Tiles.Length;
            Append(sb, tileCount);
            for (int i = 0; i < tileCount; i++) Append(sb, s.Tiles[i]);
            Append(sb, s.SwapPawn);
            return sb.ToString();
        }

        public static GameState Decode(string text)
        {
            if (text == null) throw new ArgumentNullException("text");
            var parts = text.Split(';');
            if (parts.Length < 12 || parts[0] != Header) throw new FormatException("Not a GS2 game state.");

            int i = 1;
            var s = new GameState();
            s.PlayerCount = Read(parts, ref i);
            s.PawnsPerPlayer = Read(parts, ref i);
            s.ActivePlayer = Read(parts, ref i);
            s.Phase = (TurnPhase)Read(parts, ref i);
            s.CurrentRoll = Read(parts, ref i);
            s.RollsThisTurn = Read(parts, ref i);
            s.GatePawn = Read(parts, ref i);
            s.DuelPawn = Read(parts, ref i);
            s.CheckpointRoll = Read(parts, ref i);
            s.Winner = Read(parts, ref i);
            s.Sequence = Read(parts, ref i);

            int pawnCount = s.PlayerCount * s.PawnsPerPlayer;
            if (parts.Length < i + pawnCount + s.PlayerCount + 1) throw new FormatException("Pawn count does not match the header.");
            s.Pawns = new PawnState[pawnCount];
            for (int p = 0; p < pawnCount; p++)
            {
                int packed = Read(parts, ref i);
                s.Pawns[p] = new PawnState((PawnStatus)(packed % 1000 / 100), packed % 100, packed >= 1000);
            }
            s.Places = new int[s.PlayerCount];
            for (int p = 0; p < s.PlayerCount; p++) s.Places[p] = Read(parts, ref i);
            int tileCount = Read(parts, ref i);
            if (parts.Length != i + tileCount + 1) throw new FormatException("Tile count does not match.");
            if (tileCount > 0)
            {
                s.Tiles = new int[tileCount];
                for (int t = 0; t < tileCount; t++) s.Tiles[t] = Read(parts, ref i);
            }
            s.SwapPawn = Read(parts, ref i);
            return s;
        }

        private static void Append(StringBuilder sb, int value)
        {
            sb.Append(';').Append(value.ToString(CultureInfo.InvariantCulture));
        }

        private static int Read(string[] parts, ref int index)
        {
            return int.Parse(parts[index++], NumberStyles.Integer, CultureInfo.InvariantCulture);
        }
    }
}
