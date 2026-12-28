using UnityEngine;

namespace Game.Presentation.Board
{
    /// <summary>
    /// Every colour the board uses, in one place. A new theme is a new instance of this class;
    /// no view code changes. Will become an authored asset once several themes exist.
    /// </summary>
    public sealed class BoardTheme
    {
        public string Name = "Classic";
        public Color Background = new Color(0.02f, 0.03f, 0.07f);
        public Color Slab = new Color(0.08f, 0.12f, 0.30f);
        public Color Rim = new Color(0.90f, 0.63f, 0.14f);
        public Color Tile = new Color(0.95f, 0.91f, 0.80f);
        public Color CheckpointTile = Color.white;
        public Color TileRing = new Color(0.90f, 0.63f, 0.14f);
        public Color Path = new Color(0.90f, 0.63f, 0.14f);
        public Color Ink = new Color(0.05f, 0.06f, 0.12f);
        public Color Gate = new Color(0.90f, 0.63f, 0.14f);
        public Color DieBody = new Color(0.96f, 0.96f, 0.94f);
        public Color DiePips = new Color(0.05f, 0.06f, 0.12f);
        public Color CheckpointDieBody = new Color(0.10f, 0.11f, 0.16f);
        public Color CheckpointDiePips = new Color(0.95f, 0.70f, 0.20f);
        public Color Highlight = new Color(0.30f, 1.00f, 0.45f);
        public Color Emblem = new Color(1f, 1f, 1f);
        public Color SkyTop = new Color(0.03f, 0.05f, 0.14f);
        public Color SkyBottom = new Color(0.17f, 0.36f, 0.55f);
        public Color IslandTop = new Color(0.17f, 0.44f, 0.38f);
        public Color IslandRock = new Color(0.36f, 0.29f, 0.31f);
        public Color Rock = new Color(0.55f, 0.52f, 0.56f);
        public Color TreeTop = new Color(0.11f, 0.52f, 0.36f);
        public Color TreeTrunk = new Color(0.36f, 0.24f, 0.17f);
        public Color Cloud = new Color(0.86f, 0.91f, 1.00f);
        public Color KeyLight = new Color(1.00f, 0.94f, 0.84f);
        public Color Ambient = new Color(0.42f, 0.48f, 0.62f);

        public Color[] Players =
        {
            new Color(0.86f, 0.16f, 0.14f), new Color(0.12f, 0.42f, 0.92f), new Color(0.13f, 0.68f, 0.32f), new Color(0.62f, 0.30f, 0.86f),
        };

        public string[] PlayerNames = { "Red", "Blue", "Green", "Purple" };

        public static BoardTheme Classic()
        {
            return new BoardTheme();
        }

        /// <summary>Warm earth: terracotta board, ivory spaces, deep green trim, late-afternoon sky.</summary>
        public static BoardTheme Savanna()
        {
            var t = new BoardTheme { Name = "Savanna" };
            t.Background = new Color(0.10f, 0.05f, 0.03f);
            t.Slab = new Color(0.55f, 0.24f, 0.13f);
            t.Rim = new Color(0.10f, 0.30f, 0.20f);
            t.Tile = new Color(0.98f, 0.93f, 0.82f);
            t.TileRing = new Color(0.10f, 0.30f, 0.20f);
            t.Path = new Color(0.96f, 0.80f, 0.45f);
            t.Ink = new Color(0.22f, 0.10f, 0.05f);
            t.Gate = new Color(0.96f, 0.80f, 0.45f);
            t.CheckpointDieBody = new Color(0.16f, 0.09f, 0.05f);
            t.CheckpointDiePips = new Color(0.98f, 0.78f, 0.35f);
            t.SkyTop = new Color(0.20f, 0.22f, 0.45f);
            t.SkyBottom = new Color(0.98f, 0.62f, 0.30f);
            t.IslandTop = new Color(0.72f, 0.60f, 0.28f);
            t.IslandRock = new Color(0.45f, 0.28f, 0.18f);
            t.Rock = new Color(0.62f, 0.50f, 0.40f);
            t.TreeTop = new Color(0.36f, 0.48f, 0.16f);
            t.TreeTrunk = new Color(0.30f, 0.18f, 0.10f);
            t.Cloud = new Color(1.00f, 0.88f, 0.76f);
            t.KeyLight = new Color(1.00f, 0.86f, 0.66f);
            t.Ambient = new Color(0.58f, 0.46f, 0.42f);
            return t;
        }

        /// <summary>Night market: charcoal board, teal trim, pale mint spaces, deep night sky.</summary>
        public static BoardTheme Night()
        {
            var t = new BoardTheme { Name = "Night" };
            t.Background = new Color(0.01f, 0.02f, 0.03f);
            t.Slab = new Color(0.09f, 0.10f, 0.13f);
            t.Rim = new Color(0.10f, 0.78f, 0.72f);
            t.Tile = new Color(0.86f, 0.96f, 0.93f);
            t.TileRing = new Color(0.10f, 0.78f, 0.72f);
            t.Path = new Color(0.98f, 0.36f, 0.55f);
            t.Ink = new Color(0.04f, 0.07f, 0.09f);
            t.Gate = new Color(0.98f, 0.36f, 0.55f);
            t.CheckpointDieBody = new Color(0.05f, 0.06f, 0.08f);
            t.CheckpointDiePips = new Color(0.10f, 0.90f, 0.82f);
            t.SkyTop = new Color(0.01f, 0.01f, 0.05f);
            t.SkyBottom = new Color(0.10f, 0.09f, 0.28f);
            t.IslandTop = new Color(0.10f, 0.20f, 0.24f);
            t.IslandRock = new Color(0.16f, 0.15f, 0.22f);
            t.Rock = new Color(0.30f, 0.32f, 0.42f);
            t.TreeTop = new Color(0.06f, 0.30f, 0.32f);
            t.TreeTrunk = new Color(0.18f, 0.14f, 0.20f);
            t.Cloud = new Color(0.40f, 0.44f, 0.66f);
            t.KeyLight = new Color(0.72f, 0.80f, 1.00f);
            t.Ambient = new Color(0.34f, 0.38f, 0.56f);
            return t;
        }

        public const int Count = 3;

        /// <summary>Themes by number, in the order the settings screen cycles through them.</summary>
        public static BoardTheme ByIndex(int index)
        {
            switch (((index % Count) + Count) % Count)
            {
                case 1: return Savanna();
                case 2: return Night();
                default: return Classic();
            }
        }
    }
}
