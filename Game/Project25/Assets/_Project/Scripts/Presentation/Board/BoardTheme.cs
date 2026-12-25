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
    }
}
