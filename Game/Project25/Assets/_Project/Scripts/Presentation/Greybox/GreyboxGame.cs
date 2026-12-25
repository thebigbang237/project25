using System;
using System.Collections;
using System.Collections.Generic;
using Game.App;
using Game.Core;
using Game.Presentation.Board;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Game.Presentation.Greybox
{
    /// <summary>
    /// Milestone 1 greybox: a complete, playable Classic match with primitive visuals, built entirely from code.
    /// It only presents: every outcome comes from Game.Core through <see cref="LocalMatch"/>, and what is shown
    /// is driven by the events each step returns.
    /// </summary>
    public sealed class GreyboxGame : MonoBehaviour
    {
        private const string SceneName = "Sandbox_Greybox";

        /// <summary>Set by the editor menu "Project/Play Bot Match": start an all-bot match immediately, at high speed.</summary>
        public const string AutoBotsPrefKey = "greybox.autobots";

        /// <summary>Set by the editor menu "Project/Play Scripted Test": comma-separated opening rolls, Red human against one bot.</summary>
        public const string ScriptedRollsPrefKey = "greybox.script";
        private int[] _scriptedRolls;
        private const string RuntimeLogPath = "Logs/dev-runtime.txt";
        private const float TileTop = ClassicKit.TileHeight;
        private const float PadTop = ClassicKit.PadHeight;

        private static readonly BoardTheme Theme = BoardTheme.Classic();
        private static readonly Color[] PlayerColors = Theme.Players;
        private static readonly string[] PlayerNames = Theme.PlayerNames;

        private enum TapKind { Pawn, Space, Home }

        private struct TapTarget
        {
            public TapKind Kind;
            public int Player;
            public int Index;
        }

        private Camera _camera;
        private GreyboxUi _ui;
        private Transform _pawnRoot;
        private readonly Dictionary<Collider, TapTarget> _tapTargets = new Dictionary<Collider, TapTarget>();
        private readonly List<Collider> _pawnColliders = new List<Collider>();
        private readonly List<GameObject> _markers = new List<GameObject>();
        private readonly List<Transform> _pulsing = new List<Transform>();
        private readonly Dictionary<Transform, Vector3> _baseScales = new Dictionary<Transform, Vector3>();
        private readonly List<string> _log = new List<string>();

        private LocalMatch _match;
        private GameObject[,] _pawns;

        private ClassicKit _kit;
        private TileView[] _tiles;
        private DieView _die;
        private DieView _checkpointDie;

        // HUD
        private Image _bannerBack;
        private Text _banner;
        private Text _logText;
        private Text _status;
        private Text _dieCaption;
        private Button _rollButton;
        private Text _rollLabel;
        private Text _speedLabel;
        private bool _rollTapped;
        private bool _fast;

        // Menu
        private GameObject _menuPanel;
        private Text _playersLabel;
        private Text _pawnsLabel;
        private readonly Text[] _seatLabels = new Text[4];
        private readonly Button[] _seatButtons = new Button[4];
        private int _menuPlayers = 4;
        private int _menuPawns = 4;
        private readonly SeatKind[] _menuSeats = { SeatKind.Human, SeatKind.Bot, SeatKind.Bot, SeatKind.Bot };

        private GameObject _gameOverPanel;
        private Text _gameOverText;

        private bool _hasChoice;
        private GameAction _choice;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            if (SceneManager.GetActiveScene().name != SceneName) return;
            new GameObject("GreyboxGame").AddComponent<GreyboxGame>();
        }

        private void Start()
        {
            Application.targetFrameRate = 60;
            _camera = Camera.main;
            if (_camera == null)
            {
                _camera = new GameObject("Greybox Camera").AddComponent<Camera>();
            }
            _camera.clearFlags = CameraClearFlags.SolidColor;
            _camera.backgroundColor = Theme.Background;
            FitCamera();
            SetupLighting();
            _kit = ClassicKit.Load();

            BuildBoard();
            BuildHud();
            BuildMenu();
            BuildGameOver();
            ShowMenu();

#if UNITY_EDITOR
            DevLog("PLAY STARTED " + DateTime.Now.ToString("HH:mm:ss"), true);
            Application.logMessageReceived += OnLogMessage;
            if (PlayerPrefs.GetInt(AutoBotsPrefKey, 0) == 1)
            {
                PlayerPrefs.DeleteKey(AutoBotsPrefKey);
                _menuPlayers = 4;
                _menuPawns = 4;
                for (int i = 0; i < _menuSeats.Length; i++) _menuSeats[i] = SeatKind.Bot;
                Time.timeScale = 8f;
                StartMatch();
            }
            else if (PlayerPrefs.HasKey(ScriptedRollsPrefKey))
            {
                var parts = PlayerPrefs.GetString(ScriptedRollsPrefKey).Split(',');
                PlayerPrefs.DeleteKey(ScriptedRollsPrefKey);
                _scriptedRolls = new int[parts.Length];
                for (int i = 0; i < parts.Length; i++) _scriptedRolls[i] = int.Parse(parts[i].Trim());
                _menuPlayers = 2;
                _menuSeats[0] = SeatKind.Human;
                _menuSeats[1] = SeatKind.Bot;
                StartMatch();
            }
#endif
        }

#if UNITY_EDITOR
        // Editor-only: lets a play session be checked afterwards without watching it.
        private static void DevLog(string line, bool reset = false)
        {
            try
            {
                System.IO.Directory.CreateDirectory("Logs");
                if (reset) System.IO.File.WriteAllText(RuntimeLogPath, line + "\n");
                else System.IO.File.AppendAllText(RuntimeLogPath, line + "\n");
            }
            catch (Exception) { }
        }

        private static void OnLogMessage(string condition, string stackTrace, LogType type)
        {
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
            {
                DevLog(type.ToString().ToUpperInvariant() + " " + condition + "\n" + stackTrace);
            }
        }
#endif

        private void Update()
        {
            FitCamera();

            float pulse = 1f + 0.12f * Mathf.Sin(Time.unscaledTime * 8f);
            for (int i = 0; i < _pulsing.Count; i++)
            {
                var t = _pulsing[i];
                if (t != null) t.localScale = _baseScales[t] * pulse;
            }
        }

        private void OnDestroy()
        {
            Time.timeScale = 1f;
#if UNITY_EDITOR
            Application.logMessageReceived -= OnLogMessage;
#endif
        }

        // ------------------------------------------------------------------ camera

        private void FitCamera()
        {
            const float tilt = 62f;
            _camera.orthographic = true;
            _camera.transform.rotation = Quaternion.Euler(tilt, 0f, 0f);
            _camera.transform.position = ClassicBoardLayout.Center - _camera.transform.forward * 30f;
            _camera.nearClipPlane = 0.1f;
            _camera.farClipPlane = 100f;

            float vertical = ClassicBoardLayout.Depth * 0.5f * Mathf.Sin(tilt * Mathf.Deg2Rad) * 1.3f;
            float horizontal = ClassicBoardLayout.Width * 0.5f / Mathf.Max(0.1f, _camera.aspect);
            _camera.orthographicSize = Mathf.Max(vertical, horizontal);
        }

        // ------------------------------------------------------------------ board

        private void SetupLighting()
        {
            // Warm key light with a cool ambient fill, as the visual direction asks.
            var existing = GameObject.Find("Directional Light");
            Light key = existing != null ? existing.GetComponent<Light>() : null;
            if (key == null)
            {
                key = new GameObject("Key Light").AddComponent<Light>();
                key.type = LightType.Directional;
            }
            key.transform.rotation = Quaternion.Euler(52f, -32f, 0f);
            key.color = Theme.KeyLight;
            key.intensity = 1.35f;
            key.shadows = LightShadows.Soft;

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = Theme.Ambient;
        }

        private void BuildBoard()
        {
            var root = new GameObject("Board").transform;
            float u = ClassicBoardLayout.Unit;
            var centre = ClassicBoardLayout.Center;

            Place(_kit.Spawn(ClassicKit.Slab, root, Theme.Slab, 0.35f), new Vector3(centre.x, 0f, centre.z));
            Place(_kit.Spawn(ClassicKit.SlabRim, root, Theme.Rim, 0.6f), new Vector3(centre.x, 0f, centre.z));

            for (int space = 1; space < ClassicBoardLayout.SpaceCount; space++)
            {
                var a = ClassicBoardLayout.SpacePosition(space);
                var b = ClassicBoardLayout.SpacePosition(space + 1);
                var segment = _kit.Spawn(ClassicKit.PathSegment, root, Theme.Path, 0.6f);
                segment.name = "Path " + space;
                segment.transform.position = (a + b) * 0.5f;
                segment.transform.rotation = Quaternion.LookRotation(b - a);
                segment.transform.localScale = new Vector3(1f, 1f, Vector3.Distance(a, b));
            }

            _tiles = new TileView[ClassicBoardLayout.SpaceCount + 1];
            for (int space = 1; space <= ClassicBoardLayout.SpaceCount; space++)
            {
                bool checkpoint = space == ClassicBoardLayout.SpaceCount;
                var position = ClassicBoardLayout.SpacePosition(space);

                var ring = _kit.Spawn(ClassicKit.TileRing, root, Theme.TileRing, 0.6f);
                ring.name = "Ring " + space;
                ring.transform.position = position;
                if (checkpoint) ring.transform.localScale = new Vector3(1.18f, 1f, 1.18f);

                // "Space n" stays put and takes the taps; "Top" is the part that rides the spring.
                var holder = new GameObject("Space " + space);
                holder.transform.SetParent(root, false);
                holder.transform.position = position;
                var top = new GameObject("Top").transform;
                top.SetParent(holder.transform, false);
                _kit.Spawn(ClassicKit.Tile, top, checkpoint ? Theme.CheckpointTile : Theme.Tile, 0.4f);
                WorldLabel(top, space.ToString(), position + Vector3.up * (TileTop + 0.006f), 0.06f, Theme.Ink);

                var collider = holder.AddComponent<BoxCollider>();
                collider.center = new Vector3(0f, TileTop * 0.5f, 0f);
                collider.size = new Vector3(0.9f, TileTop, 0.9f);
                _tapTargets[collider] = new TapTarget { Kind = TapKind.Space, Index = space };

                var tile = holder.AddComponent<TileView>();
                tile.Setup(space, top);
                _tiles[space] = tile;
            }

            for (int player = 0; player < 4; player++)
            {
                var home = _kit.Spawn(ClassicKit.HomePad, root, PlayerColors[player] * 0.6f, 0.3f);
                home.name = "Home " + (player + 1);
                home.transform.position = ClassicBoardLayout.HomeCenter(player);
                _tapTargets[ClassicKit.AddCollider(home)] = new TapTarget { Kind = TapKind.Home, Player = player };
                WorldLabel(root, "P" + (player + 1), ClassicBoardLayout.HomeCenter(player) + new Vector3(0f, 0.01f, -0.8f * u), 0.035f, Color.white);

                var finished = _kit.Spawn(ClassicKit.HomePad, root, PlayerColors[player] * 0.4f, 0.3f);
                finished.name = "Finished " + (player + 1);
                finished.transform.position = ClassicBoardLayout.FinishedSlot(player, 0) + new Vector3(0.22f * u, 0f, -0.22f * u);
            }

            Place(_kit.Spawn(ClassicKit.Gate, root, Theme.Gate, 0.6f), ClassicBoardLayout.GatePosition);

            _die = BuildDie(root, "Die", new Vector3(4.15f * u, 0f, 0.05f * u), Theme.DieBody, Theme.DiePips);
            _checkpointDie = BuildDie(root, "Checkpoint Die", new Vector3(3.45f * u, 0f, 6.4f * u), Theme.CheckpointDieBody, Theme.CheckpointDiePips);
        }

        private static void Place(GameObject part, Vector3 position)
        {
            part.transform.position = position;
        }

        private DieView BuildDie(Transform parent, string name, Vector3 ground, Color body, Color pips)
        {
            var die = new GameObject(name);
            die.transform.SetParent(parent, false);
            die.transform.position = ground + Vector3.up * (ClassicKit.DieSize * 0.5f);
            _kit.Spawn(ClassicKit.DieBody, die.transform, body, 0.75f);
            var pipsObject = _kit.Spawn(ClassicKit.DiePips, die.transform, pips, 0.5f);
            var view = die.AddComponent<DieView>();
            view.Setup(pipsObject.GetComponentInChildren<MeshFilter>());
            view.ShowInstant(6);
            return view;
        }



        private void WorldLabel(Transform parent, string text, Vector3 position, float characterSize, Color color)
        {
            var go = new GameObject("Label " + text);
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            go.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            var mesh = go.AddComponent<TextMesh>();
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            mesh.font = font;
            mesh.text = text;
            mesh.fontSize = 64;
            mesh.characterSize = characterSize;
            mesh.anchor = TextAnchor.MiddleCenter;
            mesh.alignment = TextAlignment.Center;
            mesh.color = color;
            go.GetComponent<MeshRenderer>().sharedMaterial = font.material;
        }

        // ------------------------------------------------------------------ UI

        private void BuildHud()
        {
            _ui = new GreyboxUi();
            var root = _ui.SafeRoot;

            _bannerBack = _ui.Box("Banner", root, GreyboxUi.Top, new Vector2(0f, 0f), new Vector2(1080f, 120f), Color.gray);
            _banner = _ui.Label("Banner Text", _bannerBack.transform, GreyboxUi.Middle, Vector2.zero, new Vector2(1040f, 120f), 42, TextAnchor.MiddleCenter, Color.white);
            _logText = _ui.Label("Log", root, GreyboxUi.Top, new Vector2(0f, -125f), new Vector2(1040f, 110f), 26, TextAnchor.UpperCenter, new Color(1f, 1f, 1f, 0.75f));

            _status = _ui.Label("Status", root, GreyboxUi.BottomLeft, new Vector2(16f, 16f), new Vector2(330f, 200f), 22, TextAnchor.LowerLeft, Color.white);
            _status.horizontalOverflow = HorizontalWrapMode.Overflow;

            _dieCaption = _ui.Label("Die Caption", root, GreyboxUi.Bottom, new Vector2(40f, 130f), new Vector2(400f, 40f), 28, TextAnchor.MiddleCenter, Color.white);
            _rollButton = _ui.MakeButton("Roll", root, GreyboxUi.Bottom, new Vector2(40f, 20f), new Vector2(300f, 100f), "ROLL", 46, new Color(0.15f, 0.6f, 0.3f), () => _rollTapped = true, out _rollLabel);

            _ui.MakeButton("Speed", root, GreyboxUi.BottomRight, new Vector2(-20f, 20f), new Vector2(180f, 80f), "Speed x1", 28, new Color(0.25f, 0.25f, 0.3f), ToggleSpeed, out _speedLabel);
            Text menuLabel;
            _ui.MakeButton("Menu", root, GreyboxUi.BottomRight, new Vector2(-20f, 110f), new Vector2(180f, 80f), "Menu", 28, new Color(0.25f, 0.25f, 0.3f), ShowMenu, out menuLabel);

            SetRollButton(false, "ROLL");
        }

        private void BuildMenu()
        {
            var panel = _ui.FullScreenPanel("Menu Panel", new Color(0.04f, 0.05f, 0.09f, 0.94f));
            _menuPanel = panel.gameObject;
            var t = panel.transform;
            var buttonColor = new Color(0.2f, 0.25f, 0.4f);

            var title = _ui.Label("Title", t, GreyboxUi.Middle, new Vector2(0f, 640f), new Vector2(1000f, 90f), 64, TextAnchor.MiddleCenter, Color.white);
            title.text = "PROJECT 25";
            var sub = _ui.Label("Subtitle", t, GreyboxUi.Middle, new Vector2(0f, 560f), new Vector2(1000f, 50f), 30, TextAnchor.MiddleCenter, new Color(1f, 1f, 1f, 0.7f));
            sub.text = "Classic rules - greybox prototype";

            _ui.MakeButton("Players", t, GreyboxUi.Middle, new Vector2(0f, 420f), new Vector2(620f, 100f), "", 40, buttonColor, CyclePlayers, out _playersLabel);
            for (int i = 0; i < 4; i++)
            {
                int seat = i;
                _seatButtons[i] = _ui.MakeButton("Seat " + i, t, GreyboxUi.Middle, new Vector2(0f, 300f - i * 110f), new Vector2(620f, 100f), "", 38, PlayerColors[i] * 0.7f, () => ToggleSeat(seat), out _seatLabels[i]);
            }
            _ui.MakeButton("Pawns", t, GreyboxUi.Middle, new Vector2(0f, -160f), new Vector2(620f, 100f), "", 38, buttonColor, TogglePawns, out _pawnsLabel);

            Text startLabel;
            _ui.MakeButton("Start", t, GreyboxUi.Middle, new Vector2(0f, -320f), new Vector2(620f, 130f), "START", 56, new Color(0.15f, 0.6f, 0.3f), StartMatch, out startLabel);

            var help = _ui.Label("Help", t, GreyboxUi.Middle, new Vector2(0f, -600f), new Vector2(980f, 360f), 28, TextAnchor.UpperCenter, new Color(1f, 1f, 1f, 0.75f));
            help.text = "Roll a 6 to bring a pawn out. A 6 always rolls again.\n"
                + "Land on a single opponent to send it home. Two or more of your pawns make a tower:\n"
                + "opponents need a 6 to pass it and can never land on it.\n"
                + "Reach 25 exactly, then roll higher than the checkpoint. First to pass all pawns wins.\n"
                + "Tap a highlighted pawn (or its destination) to move.";
            RefreshMenu();
        }

        private void BuildGameOver()
        {
            var panel = _ui.FullScreenPanel("Game Over Panel", new Color(0.04f, 0.05f, 0.09f, 0.9f));
            _gameOverPanel = panel.gameObject;
            _gameOverText = _ui.Label("Result", panel.transform, GreyboxUi.Middle, new Vector2(0f, 200f), new Vector2(1000f, 500f), 48, TextAnchor.MiddleCenter, Color.white);
            Text label;
            _ui.MakeButton("Again", panel.transform, GreyboxUi.Middle, new Vector2(0f, -250f), new Vector2(620f, 130f), "NEW GAME", 52, new Color(0.15f, 0.6f, 0.3f), ShowMenu, out label);
            _gameOverPanel.SetActive(false);
        }

        private void RefreshMenu()
        {
            _playersLabel.text = "Players: " + _menuPlayers;
            _pawnsLabel.text = "Pawns each: " + _menuPawns + (_menuPawns == 4 ? " (Classic)" : " (quick test)");
            for (int i = 0; i < 4; i++)
            {
                bool inPlay = i < _menuPlayers;
                _seatButtons[i].interactable = inPlay;
                _seatLabels[i].text = PlayerNames[i] + ": " + (inPlay ? (_menuSeats[i] == SeatKind.Human ? "Human" : "Bot") : "not playing");
            }
        }

        private void CyclePlayers()
        {
            _menuPlayers = _menuPlayers >= 4 ? 2 : _menuPlayers + 1;
            RefreshMenu();
        }

        private void ToggleSeat(int seat)
        {
            _menuSeats[seat] = _menuSeats[seat] == SeatKind.Human ? SeatKind.Bot : SeatKind.Human;
            RefreshMenu();
        }

        private void TogglePawns()
        {
            _menuPawns = _menuPawns == 4 ? 2 : 4;
            RefreshMenu();
        }

        private void ToggleSpeed()
        {
            _fast = !_fast;
            Time.timeScale = _fast ? 4f : 1f;
            _speedLabel.text = _fast ? "Speed x4" : "Speed x1";
        }

        private void ShowMenu()
        {
            StopAllCoroutines();
            ClearHighlights();
            SetRollButton(false, "ROLL");
            Time.timeScale = _fast ? 4f : 1f;
            _gameOverPanel.SetActive(false);
            _menuPanel.SetActive(true);
        }

        private void SetRollButton(bool enabled, string label)
        {
            _rollButton.interactable = enabled;
            _rollLabel.text = label;
            _rollButton.targetGraphic.color = enabled ? new Color(0.15f, 0.6f, 0.3f) : new Color(0.25f, 0.25f, 0.28f);
        }

        private void Say(string message)
        {
            _banner.text = message;
            _log.Add(message);
            if (_log.Count > 3) _log.RemoveAt(0);
            _logText.text = string.Join("\n", _log);
        }

        private void RefreshStatus()
        {
            if (_match == null) return;
            var s = _match.State;
            var sb = new System.Text.StringBuilder();
            for (int p = 0; p < s.PlayerCount; p++)
            {
                sb.Append("<color=#").Append(ColorUtility.ToHtmlStringRGB(PlayerColors[p])).Append('>');
                sb.Append(p == s.ActivePlayer ? "> " : "  ");
                sb.Append(PlayerNames[p]).Append(_match.IsHuman(p) ? "" : " bot").Append("</color>");
                sb.Append("  ").Append(s.CountWithStatus(p, PawnStatus.Home)).Append(" home");
                sb.Append(" · ").Append(s.CountWithStatus(p, PawnStatus.OnRoute) + s.CountWithStatus(p, PawnStatus.AtCheckpoint)).Append(" out");
                sb.Append(" · ").Append(s.CountWithStatus(p, PawnStatus.Completed)).Append(" done\n");
            }
            _status.text = sb.ToString();
            _bannerBack.color = s.Phase == TurnPhase.Finished ? Color.gray : PlayerColors[s.ActivePlayer] * 0.8f;
        }

        // ------------------------------------------------------------------ match flow

        private void StartMatch()
        {
            StopAllCoroutines();
            ClearHighlights();
            _menuPanel.SetActive(false);
            _gameOverPanel.SetActive(false);
            _log.Clear();

            var config = RulesetConfig.ClassicV1();
            config.PawnsPerPlayer = _menuPawns;
            var seats = new SeatKind[_menuPlayers];
            Array.Copy(_menuSeats, seats, _menuPlayers);
            IRandomSource dice = new SeededRandom((ulong)DateTime.UtcNow.Ticks);
            if (_scriptedRolls != null)
            {
                dice = new ScriptedThenRandomDice(_scriptedRolls, dice);
                _scriptedRolls = null;
            }
            _match = new LocalMatch(config, seats, dice);

            BuildPawns();
            _dieCaption.text = "";
            UpdateTileOccupancy();
            RefreshStatus();
            StartCoroutine(RunMatch());
        }

        private void BuildPawns()
        {
            if (_pawnRoot != null) Destroy(_pawnRoot.gameObject);
            foreach (var c in _pawnColliders) _tapTargets.Remove(c);
            _pawnColliders.Clear();
            _baseScales.Clear();

            _pawnRoot = new GameObject("Pawns").transform;
            var s = _match.State;
            _pawns = new GameObject[s.PlayerCount, s.PawnsPerPlayer];
            for (int p = 0; p < s.PlayerCount; p++)
            {
                for (int i = 0; i < s.PawnsPerPlayer; i++)
                {
                    var go = _kit.Spawn(ClassicKit.Pawn, _pawnRoot, PlayerColors[p], 0.8f);
                    go.name = PlayerNames[p] + " pawn " + (i + 1);
                    // A different emblem per player so identity never depends on colour alone.
                    var emblem = _kit.Spawn(ClassicKit.EmblemPrefix + p, go.transform, Theme.Emblem, 0.5f);
                    emblem.transform.localPosition = new Vector3(0f, ClassicKit.PawnHeight - 0.004f, 0f);

                    go.transform.position = PawnTarget(s, p, i);
                    var collider = ClassicKit.AddCollider(go);
                    _tapTargets[collider] = new TapTarget { Kind = TapKind.Pawn, Player = p, Index = i };
                    _pawnColliders.Add(collider);
                    _baseScales[go.transform] = Vector3.one;
                    _pawns[p, i] = go;
                }
            }
        }

        private IEnumerator RunMatch()
        {
            Say(PlayerNames[0] + " starts");
            while (_match.State.Phase != TurnPhase.Finished)
            {
                var s = _match.State;
                int player = s.ActivePlayer;
                bool human = _match.IsHuman(player);
                string name = PlayerNames[player];
                RefreshStatus();

                switch (s.Phase)
                {
                    case TurnPhase.AwaitingRoll:
                        Say(name + (human ? ": tap ROLL" : " is rolling"));
                        yield return WaitForRoll(human, "ROLL");
                        yield return DoRoll(name + " rolled", PlayerColors[player]);
                        break;

                    case TurnPhase.AwaitingCheckpointRoll:
                        Say("The checkpoint rolls first");
                        yield return Wait(0.7f);
                        yield return DoRoll("Checkpoint rolled", Color.black);
                        break;

                    case TurnPhase.AwaitingDuelRoll:
                        Say(name + " must beat " + s.CheckpointRoll + (human ? ": tap DUEL ROLL" : ""));
                        yield return WaitForRoll(human, "DUEL ROLL");
                        yield return DoRoll(name + " duel roll", PlayerColors[player]);
                        break;

                    case TurnPhase.AwaitingAction:
                        var legal = _match.LegalActions();
                        GameAction chosen;
                        if (!human)
                        {
                            yield return Wait(0.35f);
                            chosen = _match.BotChoice(legal);
                        }
                        else if (IsSingleChoice(legal))
                        {
                            ShowHighlights(legal);
                            yield return Wait(0.35f);
                            chosen = legal[0];
                        }
                        else
                        {
                            Say(name + " rolled " + s.CurrentRoll + ": choose a pawn");
                            ShowHighlights(legal);
                            yield return WaitForChoice(legal);
                            chosen = _choice;
#if UNITY_EDITOR
                            DevLog("HUMAN CHOSE " + chosen + " from " + legal.Count + " options");
#endif
                        }
                        ClearHighlights();
                        yield return Play(_match.Act(chosen));
                        break;
                }
            }

            ShowGameOver();
        }

        private static bool IsSingleChoice(List<GameAction> legal)
        {
            // Home pawns are interchangeable, so several identical "bring out" options count as one.
            for (int i = 1; i < legal.Count; i++)
            {
                if (legal[i].From != 0 || legal[0].From != 0 || legal[i].Type != legal[0].Type || legal[i].To != legal[0].To) return false;
            }
            return true;
        }

        private static WaitForSeconds Wait(float seconds)
        {
            return new WaitForSeconds(seconds);
        }

        private IEnumerator WaitForRoll(bool human, string label)
        {
            if (!human)
            {
                yield return Wait(0.45f);
                yield break;
            }

            _rollTapped = false;
            SetRollButton(true, label);
            while (!_rollTapped) yield return null;
            SetRollButton(false, label);
        }

        private IEnumerator DoRoll(string caption, Color color)
        {
            var result = _match.Roll();
            int value = 0;
            bool checkpoint = false;
            for (int i = 0; i < result.Events.Count; i++)
            {
                var type = result.Events[i].Type;
                if (type == GameEventType.DieRolled || type == GameEventType.CheckpointRolled || type == GameEventType.DuelRolled)
                {
                    value = result.Events[i].Value;
                    checkpoint = type == GameEventType.CheckpointRolled;
                    break;
                }
            }

            // The number is already decided by the match; the die only shows it.
            _dieCaption.color = Color.white;
            _dieCaption.text = caption + "...";
            if (value > 0) yield return (checkpoint ? _checkpointDie : _die).Roll(value);
            _dieCaption.text = caption + " " + value;
            yield return Wait(0.25f);
            yield return Play(result);
        }

        private IEnumerator Play(StepResult result)
        {
            if (!result.Ok)
            {
                Say("Rejected: " + result.Error);
                yield return Wait(1f);
                yield break;
            }

            var events = result.Events;
            for (int i = 0; i < events.Count; i++)
            {
                var e = events[i];
                string name = e.Player >= 0 && e.Player < PlayerNames.Length ? PlayerNames[e.Player] : "";
                switch (e.Type)
                {
                    case GameEventType.RollForfeited:
                        Say(name + " has no legal move with " + e.Value);
                        yield return Wait(0.7f);
                        break;
                    case GameEventType.PawnDeployed:
                        Say(name + " brings a pawn out");
                        yield return Hop(e.Player, e.Pawn, 0, e.To);
                        break;
                    case GameEventType.PawnMoved:
                        yield return Hop(e.Player, e.Pawn, e.From, e.To);
                        break;
                    case GameEventType.PawnJumpedGate:
                        Say(name + " jumps over the tower at the gate");
                        yield return Hop(e.Player, e.Pawn, 0, e.To);
                        break;
                    case GameEventType.PawnWaitingAtGate:
                        Say("Space 1 is blocked by a tower. " + name + " waits: another 6 jumps over it");
                        yield return Wait(1.1f);
                        break;
                    case GameEventType.PawnCaptured:
                        Say(PlayerNames[e.Value] + " sends " + name + "'s pawn home");
                        yield return Wait(0.35f);
                        break;
                    case GameEventType.TowerFormed:
                        Say(name + " has a tower of " + e.Value + " on space " + e.From);
                        yield return Wait(0.3f);
                        break;
                    case GameEventType.CheckpointReached:
                        Say(name + " reaches the checkpoint");
                        yield return Wait(0.4f);
                        break;
                    case GameEventType.DuelTied:
                        Say("Tie on " + e.Value + ": " + name + " rolls again");
                        yield return Wait(0.6f);
                        break;
                    case GameEventType.DuelWon:
                        Say(name + " passes the checkpoint");
                        yield return Wait(0.5f);
                        break;
                    case GameEventType.DuelLost:
                        Say(name + " loses the duel");
                        yield return Wait(0.5f);
                        break;
                    case GameEventType.PawnPenalised:
                        Say(name + " goes back to " + (e.To > 0 ? "space " + e.To : "home"));
                        break;
                    case GameEventType.ExtraRollGranted:
                        Say("Six: " + name + " rolls again");
                        yield return Wait(0.25f);
                        break;
                    case GameEventType.MatchWon:
                        Say(name + " wins the match");
                        break;
                }
            }

            yield return SyncPawns(0.25f);
            UpdateTileOccupancy();
            RefreshStatus();
        }

        private void ShowGameOver()
        {
            RefreshStatus();
            var s = _match.State;
            var sb = new System.Text.StringBuilder();
            sb.Append(PlayerNames[s.Winner]).Append(" wins!\n\n");
            sb.Append("<size=30>Movement rolls: ").Append(_match.TotalMovementRolls).Append("\nDice this match:  ");
            for (int face = 1; face < _match.MovementRollCounts.Length; face++)
            {
                sb.Append(face).Append(": ").Append(_match.MovementRollCounts[face]).Append("   ");
            }
            sb.Append("</size>");
            _gameOverText.text = sb.ToString();
            _gameOverPanel.SetActive(true);
#if UNITY_EDITOR
            DevLog("MATCH FINISHED " + DateTime.Now.ToString("HH:mm:ss") + " winner=" + PlayerNames[s.Winner] + " rolls=" + _match.TotalMovementRolls + " state=" + GameStateCodec.Encode(s));
#endif
        }

        // ------------------------------------------------------------------ pawns

        private Vector3 PawnTarget(GameState s, int player, int pawn)
        {
            var p = s.GetPawn(player, pawn);
            switch (p.Status)
            {
                case PawnStatus.OnRoute:
                    int below = 0;
                    for (int i = 0; i < pawn; i++)
                    {
                        var other = s.GetPawn(player, i);
                        if (other.Status == PawnStatus.OnRoute && other.Space == p.Space) below++;
                    }
                    return ClassicBoardLayout.SpacePosition(p.Space) + Vector3.up * (TileTop + below * ClassicKit.PawnHeight);
                case PawnStatus.AtCheckpoint:
                    return ClassicBoardLayout.SpacePosition(p.Space) + Vector3.up * TileTop;
                case PawnStatus.Completed:
                    return ClassicBoardLayout.FinishedSlot(player, pawn) + Vector3.up * PadTop;
                default:
                    return ClassicBoardLayout.HomeSlot(player, pawn) + Vector3.up * PadTop;
            }
        }

        private int OthersOnSpace(GameState s, int space, int exceptPlayer, int exceptPawn)
        {
            int count = 0;
            for (int p = 0; p < s.PlayerCount; p++)
            {
                for (int i = 0; i < s.PawnsPerPlayer; i++)
                {
                    if (p == exceptPlayer && i == exceptPawn) continue;
                    var pawn = s.GetPawn(p, i);
                    if (pawn.Status == PawnStatus.OnRoute && pawn.Space == space) count++;
                }
            }
            return count;
        }

        private IEnumerator Hop(int player, int pawn, int from, int to)
        {
            var t = _pawns[player, pawn].transform;
            var s = _match.State;
            for (int space = Mathf.Max(from, 0) + 1; space <= to; space++)
            {
                var target = ClassicBoardLayout.SpacePosition(space) + Vector3.up * (TileTop + OthersOnSpace(s, space, player, pawn) * ClassicKit.PawnHeight);
                yield return MoveTo(t, target, 0.13f, 0.35f);
                // Touch-down: the space gives under the pawn, harder where the pawn stops.
                _tiles[space].Bump(space == to ? 1.4f : 0.8f);
            }
        }

        private void UpdateTileOccupancy()
        {
            if (_match == null || _tiles == null) return;
            var s = _match.State;
            for (int space = 1; space < _tiles.Length; space++)
            {
                bool occupied = false;
                for (int p = 0; p < s.PlayerCount && !occupied; p++) occupied = s.CountAt(p, space) > 0;
                _tiles[space].SetOccupied(occupied);
            }
        }

        private static IEnumerator MoveTo(Transform t, Vector3 target, float duration, float arc)
        {
            var start = t.position;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float k = Mathf.Clamp01(elapsed / duration);
                t.position = Vector3.Lerp(start, target, k) + Vector3.up * (Mathf.Sin(k * Mathf.PI) * arc);
                yield return null;
            }
            t.position = target;
        }

        /// <summary>Brings every pawn to where the authoritative state says it is.</summary>
        private IEnumerator SyncPawns(float duration)
        {
            var s = _match.State;
            int players = s.PlayerCount, pawns = s.PawnsPerPlayer;
            var starts = new Vector3[players, pawns];
            var targets = new Vector3[players, pawns];
            bool anyMoved = false;
            for (int p = 0; p < players; p++)
            {
                for (int i = 0; i < pawns; i++)
                {
                    starts[p, i] = _pawns[p, i].transform.position;
                    targets[p, i] = PawnTarget(s, p, i);
                    if ((starts[p, i] - targets[p, i]).sqrMagnitude > 0.0001f) anyMoved = true;
                }
            }
            if (!anyMoved) yield break;

            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float k = Mathf.Clamp01(elapsed / duration);
                for (int p = 0; p < players; p++)
                {
                    for (int i = 0; i < pawns; i++)
                    {
                        float distance = Vector3.Distance(starts[p, i], targets[p, i]);
                        float arc = distance > 1.5f ? 1.2f : 0f;
                        _pawns[p, i].transform.position = Vector3.Lerp(starts[p, i], targets[p, i], k) + Vector3.up * (Mathf.Sin(k * Mathf.PI) * arc);
                    }
                }
                yield return null;
            }
            for (int p = 0; p < players; p++)
            {
                for (int i = 0; i < pawns; i++) _pawns[p, i].transform.position = targets[p, i];
            }
        }

        // ------------------------------------------------------------------ choosing a move

        private void ShowHighlights(List<GameAction> legal)
        {
            ClearHighlights();
            int player = _match.State.ActivePlayer;
            for (int i = 0; i < legal.Count; i++)
            {
                var action = legal[i];
                var pawn = _pawns[player, action.Pawn].transform;
                if (!_pulsing.Contains(pawn)) _pulsing.Add(pawn);

                if (action.To > 0) AddMarker(ClassicBoardLayout.SpacePosition(action.To));
                // Pawns leaving home (or waiting at the gate) also light up their home pad.
                if (action.From == 0) AddMarker(ClassicBoardLayout.HomeCenter(player) + Vector3.up * (PadTop - 0.04f));
            }
        }

        private void AddMarker(Vector3 position)
        {
            var marker = _kit.Spawn(ClassicKit.TileRing, null, Theme.Highlight, 0.2f);
            marker.name = "Destination marker";
            marker.transform.position = position;
            marker.transform.localScale = new Vector3(1.28f, 1.3f, 1.28f);
            _markers.Add(marker);
        }

        private void ClearHighlights()
        {
            for (int i = 0; i < _markers.Count; i++)
            {
                if (_markers[i] != null) Destroy(_markers[i]);
            }
            _markers.Clear();
            for (int i = 0; i < _pulsing.Count; i++)
            {
                if (_pulsing[i] != null) _pulsing[i].localScale = _baseScales[_pulsing[i]];
            }
            _pulsing.Clear();
        }

        private IEnumerator WaitForChoice(List<GameAction> legal)
        {
            _hasChoice = false;
            while (!_hasChoice)
            {
                Vector2 screen;
                if (TryGetTap(out screen))
                {
                    var hits = Physics.RaycastAll(_camera.ScreenPointToRay(screen), 200f);
                    Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
                    MoveBlock reason = MoveBlock.None;
                    for (int i = 0; i < hits.Length && !_hasChoice; i++)
                    {
                        TapTarget target;
                        if (!_tapTargets.TryGetValue(hits[i].collider, out target)) continue;
                        _hasChoice = TryResolve(target, legal, out _choice, ref reason);
                    }
                    if (!_hasChoice && reason != MoveBlock.None) Say(Explain(reason));
                }
                yield return null;
            }
        }

        private static bool TryGetTap(out Vector2 screen)
        {
            screen = default(Vector2);
            var pointer = Pointer.current;
            if (pointer == null || !pointer.press.wasPressedThisFrame) return false;
            screen = pointer.position.ReadValue();
            return EventSystem.current == null || !EventSystem.current.IsPointerOverGameObject();
        }

        private bool TryResolve(TapTarget target, List<GameAction> legal, out GameAction action, ref MoveBlock reason)
        {
            action = default(GameAction);
            int player = _match.State.ActivePlayer;

            for (int i = 0; i < legal.Count; i++)
            {
                var a = legal[i];
                bool match =
                    (target.Kind == TapKind.Pawn && target.Player == player && a.Pawn == target.Index) ||
                    (target.Kind == TapKind.Space && a.To == target.Index) ||
                    (target.Kind == TapKind.Home && target.Player == player && a.From == 0);
                if (match)
                {
                    action = a;
                    return true;
                }
            }

            if (target.Kind == TapKind.Pawn && target.Player == player && reason == MoveBlock.None)
            {
                reason = _match.WhyBlocked(target.Index);
            }
            return false;
        }

        private static string Explain(MoveBlock reason)
        {
            switch (reason)
            {
                case MoveBlock.NeedsDeployRoll: return "That pawn needs a 6 to leave home";
                case MoveBlock.EntryBlockedByTower: return "Space 1 is blocked by a tower";
                case MoveBlock.WouldOvershoot: return "That pawn needs the exact number to reach 25";
                case MoveBlock.CrossesOpposingTower: return "A tower is in the way: only a 6 can pass it";
                case MoveBlock.LandsOnOpposingTower: return "You cannot land on a tower";
                case MoveBlock.PawnCompleted: return "That pawn has already finished";
                default: return "That pawn cannot move";
            }
        }
    }
}
