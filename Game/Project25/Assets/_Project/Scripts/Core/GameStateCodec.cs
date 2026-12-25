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
        private const string Header = "GS1";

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
                Append(sb, (int)s.Pawns[i].Status * 100 + s.Pawns[i].Space);
            }
            return sb.ToString();
        }

        public static GameState Decode(string text)
        {
            if (text == null) throw new ArgumentNullException("text");
            var parts = text.Split(';');
            if (parts.Length < 12 || parts[0] != Header) throw new FormatException("Not a GS1 game state.");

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
            if (parts.Length != i + pawnCount) throw new FormatException("Pawn count does not match the header.");
            s.Pawns = new PawnState[pawnCount];
            for (int p = 0; p < pawnCount; p++)
            {
                int packed = Read(parts, ref i);
                s.Pawns[p] = new PawnState((PawnStatus)(packed / 100), packed % 100);
            }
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
