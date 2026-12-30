using System;
using System.Collections;
using System.Collections.Generic;
using Game.App;
using Game.Core;
using Game.Presentation.Audio;
using Game.Presentation.Board;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Game.Presentation.Greybox
{
    /// <summary>
    /// The playable Classic match: board, pawns, dice, checkpoint duel and interface, built from code on top
    /// of the Blender kit. It only presents: every outcome comes from Game.Core through
    /// <see cref="LocalMatch"/>, and what is shown is driven by the events each step returns.
    /// </summary>
    public sealed partial class GreyboxGame : MonoBehaviour
    {
        private const string SceneName = "Sandbox_Greybox";

        // Editor play-test switches, set from the "Project" menu.
        public const string AutoBotsPrefKey = "greybox.autobots";
        public const string ScriptedRollsPrefKey = "greybox.script";
        public const string ScenarioPrefKey = "greybox.scenario";
        private const string RuntimeLogPath = "Logs/dev-runtime.txt";

        private const float TileTop = ClassicKit.TileHeight;
        private const float PadTop = ClassicKit.PadHeight;

        private static BoardTheme Theme = BoardTheme.Classic();
        // Which of the theme's four colours each seat plays with. Players pick theirs on the set-up screen;
        // two seats can never hold the same one because choosing a colour swaps it with whoever had it.
        private static readonly int[] SeatColor = { 0, 1, 2, 3 };
        private static Color[] _palette;
        private static Color[] PlayerColors
        {
            get
            {
                if (_palette == null)
                {
                    _palette = new Color[4];
                    for (int i = 0; i < 4; i++) _palette[i] = Theme.Players[SeatColor[i]];
                }
                return _palette;
            }
        }
        private static readonly Color ButtonColor = new Color(0.16f, 0.20f, 0.36f);
        private static readonly Color GoColor = new Color(0.13f, 0.62f, 0.32f);
        private static readonly Color PanelColor = new Color(0.05f, 0.07f, 0.14f, 0.92f);

        private enum TapKind { Pawn, Space, Home }

        private struct TapTarget
        {
            public TapKind Kind;
            public int Player;
            public int Index;
        }

        private Camera _camera;
        private CameraDirector _director;
        private GreyboxUi _ui;
        private ClassicKit _kit;
        private Transform _pawnRoot;
        private TileView[] _tiles;
        private DieView _die;
        private DieView _checkpointDie;
        private Vector3 _dieHome;
        private Transform _ambassador;
        private float _ambassadorKick;

        private readonly Dictionary<Collider, TapTarget> _tapTargets = new Dictionary<Collider, TapTarget>();
        private readonly List<Collider> _pawnColliders = new List<Collider>();
        private readonly List<GameObject> _markers = new List<GameObject>();
        private readonly List<Transform> _pulsing = new List<Transform>();

        private LocalMatch _match;
        private GameObject[,] _pawns;
        private bool _inDuel;

        // HUD
        private readonly Image[] _chipOutline = new Image[4];
        private readonly Image[] _chipBack = new Image[4];
        private readonly Text[] _chipName = new Text[4];
        private readonly Text[] _chipInfo = new Text[4];
        private readonly Image[,] _chipPips = new Image[4, 4];
        private Image _rollRing;
        private Image _toastBack;
        private Text _toast;
        private Text _previous;
        private Text _dieCaption;
        private Button _rollButton;
        private Text _rollLabel;
        private Text _speedLabel;
        private Text _menuButtonLabel;
        private bool _rollTapped;
        private bool _fast;

        // Duel panel
        private GameObject _duelPanel;
        private Image _duelBack;
        private Text _duelTitle;
        private Text _duelCheckpointLabel;
        private Text _duelCheckpointValue;
        private Text _duelPlayerLabel;
        private Text _duelPlayerValue;
        private Text _duelHint;

        // Menu
        private GameObject _menuPanel;
        private Text _subtitle;
        private Text _languageLabel;
        private Text _playersLabel;
        private Text _pawnsLabel;
        private Text _botsLabel;
        private Text _startLabel;
        private Text _help;
        private readonly Text[] _seatLabels = new Text[4];
        private readonly Button[] _seatButtons = new Button[4];
        // Saving an unfinished local game so it can be continued after the app was closed.
        private const string SavedMatchKey = "saved.match";
        private bool _savable, _savableNext, _resuming, _resumedMatch;
        private string _turnSnapshot;
        private Button _continueButton;
        private Text _continueLabel;
        private int _menuPlayers = 4;
        private int _menuPawns = 4;
        private BotLevel _menuBots = BotLevel.Normal;
        private int _menuMode; // 0 first finisher wins, 1 play on for every place, 2 knockout series
        private KnockoutSeries _series;
        private bool _autoSeries;
        private Text _modeLabel;
        private Text _tilesLabel;
        private Text _themeLabel;
        private Text _vibrationLabel;
        private Button _themeButton;
        private Transform[] _tileTops;
        private readonly List<GameObject> _tileIcons = new List<GameObject>();
        private bool _menuTiles = true; // special tiles are part of the standard game; players can switch them off
        private const int TilesPerBoard = 5;
        private Renderer[] _ringRenderers;
        private TextMesh[] _tileLabels;
        private Renderer[,] _emblems;

        private static readonly Color[] TileColors =
        {
            Color.clear,
            new Color(1.00f, 0.62f, 0.10f), // boost: orange
            new Color(1.00f, 0.86f, 0.20f), // roll again: yellow
            new Color(0.25f, 0.80f, 1.00f), // shield: cyan
            new Color(0.35f, 0.85f, 0.45f), // safe: green
            new Color(0.90f, 0.20f, 0.25f), // trap: red
            new Color(0.85f, 0.40f, 0.95f), // swap: magenta
            new Color(0.80f, 0.80f, 0.85f), // mystery: silver
        };
        private static readonly string[] TileCodes = { "", "+3", "x2", "SH", "OK", "-3", "<>", "?" };
        private readonly SeatKind[] _menuSeats = { SeatKind.Human, SeatKind.Bot, SeatKind.Bot, SeatKind.Bot };

        private GameObject _gameOverPanel;
        private Text _gameOverText;
        private Text _newGameLabel;

        // Settings / pause
        private AudioDirector _audio;
        private GameObject _settingsPanel;
        private Text _settingsTitle;
        private Text _musicLabel;
        private Text _soundLabel;
        private Text _motionLabel;
        private Text _settingsLanguageLabel;
        private Text _closeLabel;
        private Text _quitLabel;
        private Button _quitButton;
        private bool _pausedMatch;

        private bool _hasChoice;
        private GameAction _choice;

        // Tutorial
        private sealed class Lesson
        {
            public string TextKey;
            public GameEventType Goal;
            public int[] Rolls;
            public Func<RulesetConfig, GameState> Build;
        }

        // Each lesson is a tiny position with fixed dice, finished when its goal event happens.
        private static readonly Lesson[] Lessons =
        {
            new Lesson { TextKey = "tut_1", Goal = GameEventType.PawnMoved, Rolls = new[] { 6, 3 },
                Build = c => new GameStateBuilder(c, 2).Build() },
            new Lesson { TextKey = "tut_2", Goal = GameEventType.PawnCaptured, Rolls = new[] { 3 },
                Build = c => new GameStateBuilder(c, 2).Place(0, 0, 4).Place(1, 0, 7).Build() },
            new Lesson { TextKey = "tut_3", Goal = GameEventType.TowerFormed, Rolls = new[] { 3 },
                Build = c => new GameStateBuilder(c, 2).Place(0, 0, 5).Place(0, 1, 8).Build() },
            new Lesson { TextKey = "tut_4", Goal = GameEventType.PawnMoved, Rolls = new[] { 6 },
                Build = c => new GameStateBuilder(c, 2).Place(0, 0, 7).Place(1, 0, 9).Place(1, 1, 9).Build() },
            new Lesson { TextKey = "tut_5", Goal = GameEventType.PawnCompleted, Rolls = new[] { 3, 2, 5 },
                Build = c => new GameStateBuilder(c, 2).Place(0, 0, 22).Build() },
        };

        private bool _tutorial;
        private bool _tutorialAuto;
        private int _lessonIndex;
        private bool _lessonDone;
        private bool _nextTapped;
        private ScriptedThenRandomDice _scriptedDice;
        private GameObject _lessonPanel;
        private Text _lessonText;
        private Button _lessonNext;
        private Text _lessonNextLabel;
        private Text _lessonSkipLabel;
        private Text _howToLabel;

        // Play-test state
        private int[] _scriptedRolls;
        private GameState _scenarioState;
        private bool _devShots;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            if (SceneManager.GetActiveScene().name != SceneName) return;
            GameSettings.Load();
            Theme = BoardTheme.ByIndex(GameSettings.Theme);
            LoadSeatColors();
            new GameObject("GreyboxGame").AddComponent<GreyboxGame>();
        }

        // A new theme recolours everything that was built at start-up, so the scene is simply built again.
        private static bool _rebooting;
        private void ApplyTheme(int index)
        {
            GameSettings.Theme = ((index % BoardTheme.Count) + BoardTheme.Count) % BoardTheme.Count;
            GameSettings.Save();
            Time.timeScale = 1f;
            if (!_rebooting)
            {
                _rebooting = true;
                SceneManager.sceneLoaded += (scene, mode) => { if (_rebooting) { _rebooting = false; Boot(); } };
            }
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }

        private static string PlayerName(int player)
        {
            return Loc.T("player" + SeatColor[player]);
        }

        private void Start()
        {
            Application.targetFrameRate = 60;
            _camera = Camera.main;
            if (_camera == null) _camera = new GameObject("Game Camera").AddComponent<Camera>();
            _camera.clearFlags = CameraClearFlags.SolidColor;
            _camera.backgroundColor = Theme.Background;
            _director = _camera.GetComponent<CameraDirector>();
            if (_director == null) _director = _camera.gameObject.AddComponent<CameraDirector>();
            _director.Setup(ClassicBoardLayout.Center, ClassicBoardLayout.Width, ClassicBoardLayout.Depth);

            GameSettings.Load();
            _menuBots = (BotLevel)Mathf.Clamp(GameSettings.BotLevel, 0, 2);
            _director.ReducedMotion = GameSettings.ReducedMotion;
            _audio = gameObject.AddComponent<AudioDirector>();
            _audio.Build();

            SetupLighting();
            _kit = ClassicKit.Load();
            BuildBoard();
            new GameObject("Environment").AddComponent<EnvironmentView>()
                .Build(_kit, Theme, _camera, ClassicBoardLayout.Center, ClassicKit.SlabWidth, ClassicKit.SlabDepth);
            BuildHud();
            BuildDuelPanel();
            BuildMenu();
            BuildGameOver();
            BuildSettings();
            BuildOnline();
            _ui.Clicked = () => _audio.Play(Sfx.Tap);
            RefreshTexts();
            ShowMenu();

#if UNITY_EDITOR
            // Keep play tests running while another window has focus.
            Application.runInBackground = true;
            DevLog("PLAY STARTED " + DateTime.Now.ToString("HH:mm:ss"), true);
            Application.logMessageReceived += OnLogMessage;
            StartEditorPlayTest();
#endif
        }

#if UNITY_EDITOR
        // Editor-only: lets a play session be started in a known situation and checked afterwards.
        private void StartEditorPlayTest()
        {
            bool automated = PlayerPrefs.GetInt(AutoBotsPrefKey, 0) == 1 || PlayerPrefs.GetString(ScenarioPrefKey, "") != "";
            if (automated)
            {
                _audio.Muted = true;
                _audio.ApplySettings();
            }
            DumpAudioStats();
#if UNITY_EDITOR
            DevLog("AUDIO from files: " + (_audio.Replaced.Count == 0 ? "none" : string.Join(", ", _audio.Replaced)));
#endif

            if (PlayerPrefs.GetInt(AutoBotsPrefKey, 0) == 1)
            {
                PlayerPrefs.DeleteKey(AutoBotsPrefKey);
                _menuPlayers = 4;
                _menuPawns = 4;
                for (int i = 0; i < _menuSeats.Length; i++) _menuSeats[i] = SeatKind.Bot;
                _menuBots = BotLevel.Hard; // exercises the newest bot code; not saved
                _menuTiles = true;
                _devShots = true;
                System.IO.Directory.CreateDirectory("Logs/shots");
                StartMatch();
                Time.timeScale = 8f;
            }
            else if (PlayerPrefs.GetString(ScenarioPrefKey, "") == "online")
            {
                PlayerPrefs.DeleteKey(ScenarioPrefKey);
                _audio.Muted = true;
                _audio.ApplySettings();
                StartOnlineTest();
                Time.timeScale = 4f;
            }
            else if (PlayerPrefs.GetString(ScenarioPrefKey, "").StartsWith("theme"))
            {
                // Walks through every theme by rebuilding the scene, with a screenshot of a tiles board in each.
                int step = int.Parse(PlayerPrefs.GetString(ScenarioPrefKey).Substring(5));
                _audio.Muted = true;
                _audio.ApplySettings();
                _devShots = true;
                System.IO.Directory.CreateDirectory("Logs/shots");
                _menuPlayers = 4;
                _menuTiles = true;
                _menuMode = 0;
                for (int i = 0; i < _menuSeats.Length; i++) _menuSeats[i] = SeatKind.Bot;
                StartFromMenu(); // stops every running coroutine, so the tour starts after it
                Time.timeScale = 8f;
                StartCoroutine(ThemeTour(step));
            }
            else if (PlayerPrefs.GetString(ScenarioPrefKey, "") == "knockout")
            {
                // Four bots, two pawns each, play a whole knockout series; rounds advance by themselves.
                PlayerPrefs.DeleteKey(ScenarioPrefKey);
                _menuPlayers = 4;
                _menuPawns = 2;
                _menuMode = 2;
                _menuTiles = true;
                for (int i = 0; i < _menuSeats.Length; i++) _menuSeats[i] = SeatKind.Bot;
                _audio.Muted = true;
                _audio.ApplySettings();
                _devShots = true;
                _autoSeries = true;
                System.IO.Directory.CreateDirectory("Logs/shots");
                StartFromMenu();
                Time.timeScale = 8f;
            }
            else if (PlayerPrefs.GetString(ScenarioPrefKey, "") == "duel")
            {
                // Red is two spaces from a tie-then-win duel, then a losing one. Screenshots are saved to Logs/shots.
                PlayerPrefs.DeleteKey(ScenarioPrefKey);
                _menuPlayers = 2;
                _menuPawns = 4;
                _menuSeats[0] = SeatKind.Bot;
                _menuSeats[1] = SeatKind.Bot;
                var config = RulesetConfig.ClassicV1();
                _scenarioState = new GameStateBuilder(config, 2).Place(0, 0, 22).Place(0, 1, 19).Place(1, 0, 9).Place(1, 1, 9).Build();
                _scriptedRolls = new[] { 3, 4, 4, 6, 1, 6, 5, 2 };
                _devShots = true;
                System.IO.Directory.CreateDirectory("Logs/shots");
                StartMatch();
            }
            else if (PlayerPrefs.GetString(ScenarioPrefKey, "") == "tutorial")
            {
                // Plays every lesson by itself and saves a screenshot of each to Logs/shots.
                PlayerPrefs.DeleteKey(ScenarioPrefKey);
                _devShots = true;
                _tutorialAuto = true;
                System.IO.Directory.CreateDirectory("Logs/shots");
                StartCoroutine(SettingsThenTutorial());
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
        }

        // Opens the pause screen, flips every switch and puts it back, then runs the tutorial.
        private IEnumerator SettingsThenTutorial()
        {
            yield return Shot("m1-menu");
            OpenSetup();
            yield return Shot("m2-setup");
            CloseSetup();
            OpenOnline();
            yield return Shot("m3-online");
            CloseOnline();
            _menuPanel.SetActive(false);
            OpenSettings(true);
            yield return Shot("s1-pause");
            for (int i = 0; i < 4; i++) { ChangeSetting(i); ChangeSetting(i); }
            ToggleLanguage();
            ToggleLanguage();
            CloseSettings();
            DevLog("SETTINGS CHECK timeScale=" + Time.timeScale + " panel=" + _settingsPanel.activeSelf);
            StartTutorial();
        }

        /// <summary>Writes each generated sound's length and level to Logs/dev-audio.txt, and the sounds themselves to Logs/audio once.</summary>
        private void DumpAudioStats()
        {
            try
            {
                var sb = new System.Text.StringBuilder();
                bool writeFiles = !System.IO.Directory.Exists("Logs/audio");
                if (writeFiles) System.IO.Directory.CreateDirectory("Logs/audio");
                var all = new List<AudioClip>(_audio.Clips.Values) { _audio.Ambient };
                foreach (var clip in all)
                {
                    var data = new float[clip.samples];
                    clip.GetData(data, 0);
                    float peak = 0f, sum = 0f, mean = 0f;
                    bool bad = false;
                    for (int i = 0; i < data.Length; i++)
                    {
                        if (float.IsNaN(data[i]) || float.IsInfinity(data[i])) bad = true;
                        peak = Mathf.Max(peak, Mathf.Abs(data[i]));
                        sum += data[i] * data[i];
                        mean += data[i];
                    }
                    sb.AppendLine(clip.name + " seconds=" + clip.length.ToString("0.00") + " peak=" + peak.ToString("0.00")
                        + " rms=" + Mathf.Sqrt(sum / data.Length).ToString("0.000") + " dc=" + (mean / data.Length).ToString("0.0000")
                        + " seam=" + Mathf.Abs(data[0] - data[data.Length - 1]).ToString("0.000") + (bad ? " INVALID" : ""));
                    if (writeFiles) WriteWav("Logs/audio/" + clip.name + ".wav", data, clip.frequency);
                }
                System.IO.File.WriteAllText("Logs/dev-audio.txt", sb.ToString());
            }
            catch (Exception e)
            {
                DevLog("AUDIO DUMP FAILED " + e.Message);
            }
        }

        private static void WriteWav(string path, float[] samples, int rate)
        {
            using (var stream = new System.IO.FileStream(path, System.IO.FileMode.Create))
            using (var writer = new System.IO.BinaryWriter(stream))
            {
                int bytes = samples.Length * 2;
                writer.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));
                writer.Write(36 + bytes);
                writer.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt "));
                writer.Write(16);
                writer.Write((short)1);
                writer.Write((short)1);
                writer.Write(rate);
                writer.Write(rate * 2);
                writer.Write((short)2);
                writer.Write((short)16);
                writer.Write(System.Text.Encoding.ASCII.GetBytes("data"));
                writer.Write(bytes);
                for (int i = 0; i < samples.Length; i++) writer.Write((short)(Mathf.Clamp(samples[i], -1f, 1f) * 32767f));
            }
        }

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

        /// <summary>Saves a screenshot in editor play tests; does nothing otherwise.</summary>
        private IEnumerator Shot(string name)
        {
            if (!_devShots) yield break;
            // Not WaitForEndOfFrame: that never resumes while the editor's Game view is not being drawn.
            yield return null;
            ScreenCapture.CaptureScreenshot("Logs/shots/" + name + ".png");
            yield return new WaitForSecondsRealtime(0.3f);
        }

        private void Update()
        {
            if (_lobbyCopiedUntil > 0f && Time.unscaledTime > _lobbyCopiedUntil)
            {
                _lobbyCopiedUntil = 0f;
                if (_lobbyShare != null) _lobbyShare.text = Loc.T("lobby_share");
            }
            float pulse = 1f + 0.12f * Mathf.Sin(Time.unscaledTime * 8f);
            for (int i = 0; i < _pulsing.Count; i++)
            {
                if (_pulsing[i] != null) _pulsing[i].localScale = Vector3.one * pulse;
            }

            if (_rollButton != null)
            {
                float s = _rollButton.interactable ? 1f + 0.04f * Mathf.Sin(Time.unscaledTime * 6f) : 1f;
                _rollButton.transform.localScale = new Vector3(s, s, 1f);
            }

            if (_ambassador != null)
            {
                // Idle breathing plus a decaying bounce when something happens at the checkpoint.
                _ambassadorKick = Mathf.MoveTowards(_ambassadorKick, 0f, Time.deltaTime * 1.6f);
                float breathe = 1f + 0.03f * Mathf.Sin(Time.time * 2f);
                float bounce = _ambassadorKick * Mathf.Abs(Mathf.Sin(Time.time * 14f));
                _ambassador.localScale = new Vector3(1.9f, 1.9f * breathe, 1.9f);
                _ambassador.localPosition = new Vector3(_ambassador.localPosition.x, bounce * 0.5f, _ambassador.localPosition.z);
            }
        }

        private void OnDestroy()
        {
            Time.timeScale = 1f;
#if UNITY_EDITOR
            Application.logMessageReceived -= OnLogMessage;
#endif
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

            _kit.Spawn(ClassicKit.Slab, root, Theme.Slab, 0.35f).transform.position = new Vector3(centre.x, 0f, centre.z);
            _kit.Spawn(ClassicKit.SlabRim, root, Theme.Rim, 0.6f).transform.position = new Vector3(centre.x, 0f, centre.z);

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
            _ringRenderers = new Renderer[ClassicBoardLayout.SpaceCount + 1];
            _tileLabels = new TextMesh[ClassicBoardLayout.SpaceCount + 1];
            _tileTops = new Transform[ClassicBoardLayout.SpaceCount + 1];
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
                var label = WorldLabel(top, space.ToString(), position + Vector3.up * (TileTop + 0.006f), 0.06f, Theme.Ink);

                var collider = holder.AddComponent<BoxCollider>();
                collider.center = new Vector3(0f, TileTop * 0.5f, 0f);
                collider.size = new Vector3(0.9f, TileTop, 0.9f);
                _tapTargets[collider] = new TapTarget { Kind = TapKind.Space, Index = space };

                var tile = holder.AddComponent<TileView>();
                tile.Setup(space, top, label);
                _tiles[space] = tile;
                _ringRenderers[space] = ring.GetComponentInChildren<Renderer>();
                _tileLabels[space] = label.GetComponent<TextMesh>();
                _tileTops[space] = top;
            }

            for (int player = 0; player < 4; player++)
            {
                var home = _kit.Spawn(ClassicKit.HomePad, root, PlayerColors[player] * 0.6f, 0.3f);
                _homePads[player] = home.GetComponentInChildren<Renderer>();
                home.name = "Home " + (player + 1);
                home.transform.position = ClassicBoardLayout.HomeCenter(player);
                _tapTargets[ClassicKit.AddCollider(home)] = new TapTarget { Kind = TapKind.Home, Player = player };

                var finished = _kit.Spawn(ClassicKit.HomePad, root, PlayerColors[player] * 0.4f, 0.3f);
                _finishPads[player] = finished.GetComponentInChildren<Renderer>();
                finished.name = "Finished " + (player + 1);
                finished.transform.position = ClassicBoardLayout.FinishedSlot(player, 0) + new Vector3(0.22f * u, 0f, -0.22f * u);
            }

            _kit.Spawn(ClassicKit.Gate, root, Theme.Gate, 0.6f).transform.position = ClassicBoardLayout.GatePosition;

            // The Ambassador guards the checkpoint: a larger, dark pawn under the gate.
            var ambassador = _kit.Spawn(ClassicKit.Pawn, root, Theme.CheckpointDieBody, 0.8f);
            ambassador.name = "Ambassador";
            ambassador.transform.position = ClassicBoardLayout.GatePosition;
            var crest = _kit.Spawn(ClassicKit.EmblemPrefix + "1", ambassador.transform, Theme.CheckpointDiePips, 0.7f);
            crest.transform.localPosition = new Vector3(0f, ClassicKit.PawnHeight - 0.004f, 0f);
            crest.transform.localScale = Vector3.one * 1.5f;
            _ambassador = ambassador.transform;

            _dieHome = new Vector3(4.15f * u, ClassicKit.DieSize * 0.5f, 0.05f * u);
            _die = BuildDie(root, "Die", _dieHome, Theme.DieBody, Theme.DiePips);
            _checkpointDie = BuildDie(root, "Checkpoint Die", new Vector3(3.3f * u, ClassicKit.DieSize * 0.5f, 6.4f * u), Theme.CheckpointDieBody, Theme.CheckpointDiePips);
        }

        private DieView BuildDie(Transform parent, string name, Vector3 position, Color body, Color pips)
        {
            var die = new GameObject(name);
            die.transform.SetParent(parent, false);
            die.transform.localPosition = position;
            _kit.Spawn(ClassicKit.DieBody, die.transform, body, 0.75f);
            var pipsObject = _kit.Spawn(ClassicKit.DiePips, die.transform, pips, 0.5f);
            var view = die.AddComponent<DieView>();
            view.Setup(pipsObject.GetComponentInChildren<MeshFilter>());
            view.ShowInstant(6);
            return view;
        }

        private Renderer WorldLabel(Transform parent, string text, Vector3 position, float characterSize, Color color)
        {
            var go = new GameObject("Label " + text);
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            go.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            var mesh = go.AddComponent<TextMesh>();
            var font = Resources.Load<Font>("Fonts/Baloo2-Bold") ?? Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            mesh.font = font;
            mesh.text = text;
            mesh.fontSize = 64;
            mesh.characterSize = characterSize;
            mesh.anchor = TextAnchor.MiddleCenter;
            mesh.alignment = TextAlignment.Center;
            mesh.color = color;
            var renderer = go.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = font.material;
            return renderer;
        }

        // ------------------------------------------------------------------ interface

        private void BuildHud()
        {
            _ui = new GreyboxUi();
            var root = _ui.SafeRoot;

            // Player chips across the top: who is playing, whose turn it is, and how far along they are.
            for (int i = 0; i < 4; i++)
            {
                _chipOutline[i] = _ui.Panel("Chip Outline " + i, root, GreyboxUi.Top, Vector2.zero, new Vector2(258f, 112f), Color.white);
                _chipBack[i] = _ui.Panel("Chip " + i, _chipOutline[i].transform, GreyboxUi.Middle, Vector2.zero, new Vector2(246f, 100f), PlayerColors[i]);
                _chipName[i] = _ui.Label("Name", _chipBack[i].transform, GreyboxUi.Top, new Vector2(0f, -8f), new Vector2(236f, 44f), 32, TextAnchor.MiddleCenter, Color.white, true);
                _chipInfo[i] = _ui.Label("Info", _chipBack[i].transform, GreyboxUi.Bottom, new Vector2(0f, 10f), new Vector2(240f, 34f), 20, TextAnchor.MiddleCenter, new Color(1f, 1f, 1f, 0.9f));
                _chipInfo[i].horizontalOverflow = HorizontalWrapMode.Overflow;
                // One dot per pawn: gold when home, white while on the board, dark while still waiting at base.
                for (int k = 0; k < 4; k++)
                {
                    _chipPips[i, k] = _ui.Box("Pip " + k, _chipBack[i].transform, GreyboxUi.Bottom, new Vector2(0f, 16f), new Vector2(24f, 24f), Color.white);
                    _chipPips[i, k].sprite = _ui.Circle;
                    _chipPips[i, k].raycastTarget = false;
                }
            }

            _toastBack = _ui.Panel("Toast", root, GreyboxUi.Top, new Vector2(0f, -128f), new Vector2(1020f, 96f), PanelColor);
            _toast = _ui.Label("Toast Text", _toastBack.transform, GreyboxUi.Middle, Vector2.zero, new Vector2(980f, 90f), 34, TextAnchor.MiddleCenter, Color.white, true);
            _previous = _ui.Label("Previous", root, GreyboxUi.Top, new Vector2(0f, -230f), new Vector2(1000f, 36f), 24, TextAnchor.MiddleCenter, new Color(1f, 1f, 1f, 0.55f));

            // A white ring lights up around the roll button when it is this player's turn to press it.
            _rollRing = _ui.Box("Roll Ring", root, GreyboxUi.Bottom, new Vector2(0f, 12f), new Vector2(254f, 254f), Color.white);
            _rollRing.sprite = _ui.Circle;
            _rollRing.raycastTarget = false;
            _rollButton = _ui.CircleButton("Roll", root, GreyboxUi.Bottom, new Vector2(0f, 24f), 230f, "", 44, GoColor, () => _rollTapped = true, out _rollLabel);
            _dieCaption = _ui.Label("Die Caption", root, GreyboxUi.Bottom, new Vector2(0f, 262f), new Vector2(700f, 40f), 28, TextAnchor.MiddleCenter, new Color(1f, 1f, 1f, 0.85f));

            // Fast-forward is a testing tool: it only exists inside the Unity editor, never on a phone.
            _ui.CircleButton("Speed", root, GreyboxUi.BottomRight, new Vector2(-24f, 24f), 110f, "x1", 32, ButtonColor, ToggleSpeed, out _speedLabel)
                .gameObject.SetActive(Application.isEditor);
            _ui.CircleButton("Menu", root, GreyboxUi.BottomLeft, new Vector2(24f, 24f), 110f, "II", 32, ButtonColor, () => OpenSettings(true), out _menuButtonLabel);

            // Tutorial instructions sit under the message bar, clear of the board and the duel panel.
            var lesson = _ui.Panel("Lesson", root, GreyboxUi.Top, new Vector2(0f, -232f), new Vector2(1020f, 200f), new Color(0.10f, 0.14f, 0.30f, 0.96f));
            _lessonPanel = lesson.gameObject;
            _lessonText = _ui.Label("Text", lesson.transform, GreyboxUi.Middle, new Vector2(-120f, 0f), new Vector2(740f, 180f), 28, TextAnchor.MiddleLeft, Color.white);
            _lessonNext = _ui.MakeButton("Next", lesson.transform, GreyboxUi.Middle, new Vector2(385f, 34f), new Vector2(210f, 86f), "", 32, GoColor, () => _nextTapped = true, out _lessonNextLabel);
            _ui.MakeButton("Skip", lesson.transform, GreyboxUi.Middle, new Vector2(385f, -56f), new Vector2(210f, 60f), "", 24, ButtonColor, ShowMenu, out _lessonSkipLabel);
            _lessonPanel.SetActive(false);

            SetRollButton(false, "roll");
        }

        private void BuildDuelPanel()
        {
            _duelBack = _ui.Panel("Duel Panel", _ui.SafeRoot, GreyboxUi.Bottom, new Vector2(0f, 320f), new Vector2(900f, 330f), PanelColor);
            _duelPanel = _duelBack.gameObject;
            var t = _duelBack.transform;
            _duelTitle = _ui.Label("Title", t, GreyboxUi.Top, new Vector2(0f, -14f), new Vector2(860f, 50f), 36, TextAnchor.MiddleCenter, Theme.Rim, true);

            var left = _ui.Panel("Checkpoint Side", t, GreyboxUi.Middle, new Vector2(-215f, -5f), new Vector2(360f, 170f), new Color(0.10f, 0.11f, 0.16f));
            _duelCheckpointLabel = _ui.Label("Label", left.transform, GreyboxUi.Top, new Vector2(0f, -8f), new Vector2(340f, 36f), 26, TextAnchor.MiddleCenter, Theme.Rim);
            _duelCheckpointValue = _ui.Label("Value", left.transform, GreyboxUi.Middle, new Vector2(0f, -18f), new Vector2(340f, 110f), 96, TextAnchor.MiddleCenter, Theme.Rim, true);

            var right = _ui.Panel("Player Side", t, GreyboxUi.Middle, new Vector2(215f, -5f), new Vector2(360f, 170f), Color.gray);
            _duelPlayerLabel = _ui.Label("Label", right.transform, GreyboxUi.Top, new Vector2(0f, -8f), new Vector2(340f, 36f), 26, TextAnchor.MiddleCenter, Color.white);
            _duelPlayerValue = _ui.Label("Value", right.transform, GreyboxUi.Middle, new Vector2(0f, -18f), new Vector2(340f, 110f), 96, TextAnchor.MiddleCenter, Color.white, true);

            var versus = _ui.Label("VS", t, GreyboxUi.Middle, new Vector2(0f, -5f), new Vector2(70f, 60f), 34, TextAnchor.MiddleCenter, Color.white, true);
            versus.text = "VS";
            _duelHint = _ui.Label("Hint", t, GreyboxUi.Bottom, new Vector2(0f, 12f), new Vector2(860f, 44f), 30, TextAnchor.MiddleCenter, Color.white, true);
            _duelPanel.SetActive(false);
        }

        private readonly Renderer[] _homePads = new Renderer[4];
        private readonly Renderer[] _finishPads = new Renderer[4];
        private readonly Image[] _seatSwatches = new Image[4];
        private GameObject _setupPanel;
        private Text _playLabel, _setupTitle, _setupBackLabel;

        private static void LoadSeatColors()
        {
            string saved = PlayerPrefs.GetString("seat.colors", "0123");
            bool valid = saved.Length == 4 && saved.Contains("0") && saved.Contains("1") && saved.Contains("2") && saved.Contains("3");
            for (int i = 0; i < 4; i++) SeatColor[i] = valid ? saved[i] - '0' : i;
            _palette = null;
        }

        private void SetSeatColors(int[] colors, bool save)
        {
            for (int i = 0; i < 4; i++) SeatColor[i] = colors[i];
            _palette = null;
            if (save)
            {
                PlayerPrefs.SetString("seat.colors", "" + SeatColor[0] + SeatColor[1] + SeatColor[2] + SeatColor[3]);
                PlayerPrefs.Save();
            }
            for (int i = 0; i < 4; i++)
            {
                if (_homePads[i] != null) _homePads[i].material.color = PlayerColors[i] * 0.6f;
                if (_finishPads[i] != null) _finishPads[i].material.color = PlayerColors[i] * 0.4f;
            }
            RefreshTexts();
        }

        // Next colour for this seat. Whoever had it takes this seat's old colour.
        private void CycleSeatColor(int seat)
        {
            var colors = (int[])SeatColor.Clone();
            int wanted = (colors[seat] + 1) % 4;
            for (int other = 0; other < 4; other++)
            {
                if (colors[other] == wanted) colors[other] = colors[seat];
            }
            colors[seat] = wanted;
            SetSeatColors(colors, true);
        }

        // The start screen is two steps: a short home screen, then one card that sets up a local game.
        private void BuildMenu()
        {
            var panel = _ui.FullScreenPanel("Menu Panel", new Color(0.02f, 0.03f, 0.07f, 0.9f));
            _menuPanel = panel.gameObject;
            var t = panel.transform;
            var wide = new Vector2(720f, 150f);
            var half = new Vector2(352f, 112f);

            var title = _ui.Label("Title", t, GreyboxUi.Middle, new Vector2(0f, 560f), new Vector2(1000f, 140f), 112, TextAnchor.MiddleCenter, Theme.Rim, true);
            title.text = "PROJECT 25";
            _subtitle = _ui.Label("Subtitle", t, GreyboxUi.Middle, new Vector2(0f, 460f), new Vector2(1000f, 50f), 34, TextAnchor.MiddleCenter, new Color(1f, 1f, 1f, 0.75f));

            _continueButton = _ui.MakeButton("Continue", t, GreyboxUi.Middle, new Vector2(0f, 240f), new Vector2(720f, 120f), "", 44, new Color(0.80f, 0.52f, 0.10f), ContinueSaved, out _continueLabel);
            _continueButton.gameObject.SetActive(false);
            _ui.MakeButton("Play", t, GreyboxUi.Middle, new Vector2(0f, 40f), new Vector2(720f, 190f), "", 76, GoColor, OpenSetup, out _playLabel);
            _ui.MakeButton("Online", t, GreyboxUi.Middle, new Vector2(0f, -160f), wide, "", 50, new Color(0.12f, 0.42f, 0.62f), OpenOnline, out _onlineMenuLabel);
            _ui.MakeButton("How To Play", t, GreyboxUi.Middle, new Vector2(-184f, -330f), half, "", 30, ButtonColor, StartTutorial, out _howToLabel);
            _ui.MakeButton("Settings", t, GreyboxUi.Middle, new Vector2(184f, -330f), half, "", 30, ButtonColor, () => OpenSettings(false), out _languageLabel);

            // ---- game set-up
            var setup = _ui.FullScreenPanel("Setup Panel", new Color(0.02f, 0.03f, 0.07f, 0.94f));
            _setupPanel = setup.gameObject;
            var g = setup.transform;
            var row = new Vector2(720f, 100f);
            var halfRow = new Vector2(352f, 100f);

            _setupTitle = _ui.Label("Title", g, GreyboxUi.Middle, new Vector2(0f, 760f), new Vector2(1000f, 90f), 64, TextAnchor.MiddleCenter, Theme.Rim, true);
            _ui.MakeButton("Players", g, GreyboxUi.Middle, new Vector2(0f, 620f), row, "", 38, ButtonColor, CyclePlayers, out _playersLabel);
            for (int i = 0; i < 4; i++)
            {
                int seat = i;
                float y = 500f - i * 112f;
                Text unused;
                var swatch = _ui.CircleButton("Colour " + i, g, GreyboxUi.Middle, new Vector2(-306f, y), 100f, "", 20, PlayerColors[i], () => CycleSeatColor(seat), out unused);
                _seatSwatches[i] = swatch.GetComponent<Image>();
                _seatButtons[i] = _ui.MakeButton("Seat " + i, g, GreyboxUi.Middle, new Vector2(60f, y), new Vector2(600f, 100f), "", 36, PlayerColors[i] * 0.8f, () => ToggleSeat(seat), out _seatLabels[i]);
            }
            _ui.MakeButton("Bots", g, GreyboxUi.Middle, new Vector2(-184f, 40f), halfRow, "", 30, ButtonColor, CycleBots, out _botsLabel);
            _ui.MakeButton("Tiles", g, GreyboxUi.Middle, new Vector2(184f, 40f), halfRow, "", 30, ButtonColor, ToggleTiles, out _tilesLabel);
            _ui.MakeButton("Pawns", g, GreyboxUi.Middle, new Vector2(0f, -72f), row, "", 34, ButtonColor, TogglePawns, out _pawnsLabel);
            _ui.MakeButton("Mode", g, GreyboxUi.Middle, new Vector2(0f, -184f), row, "", 34, ButtonColor, CycleMode, out _modeLabel);
            _ui.MakeButton("Start", g, GreyboxUi.Middle, new Vector2(0f, -350f), new Vector2(720f, 160f), "", 66, GoColor, StartFromMenu, out _startLabel);
            _ui.MakeButton("Back", g, GreyboxUi.Middle, new Vector2(0f, -510f), new Vector2(720f, 96f), "", 34, ButtonColor, CloseSetup, out _setupBackLabel);
            _help = _ui.Label("Help", g, GreyboxUi.Middle, new Vector2(0f, -770f), new Vector2(980f, 330f), 24, TextAnchor.UpperCenter, new Color(1f, 1f, 1f, 0.6f));
            _setupPanel.SetActive(false);
        }

        private void OpenSetup()
        {
            _menuPanel.SetActive(false);
            _setupPanel.transform.SetAsLastSibling();
            _setupPanel.SetActive(true);
            RefreshTexts();
        }

        private void CloseSetup()
        {
            _setupPanel.SetActive(false);
            _menuPanel.SetActive(true);
        }

        private void BuildGameOver()
        {
            var panel = _ui.FullScreenPanel("Game Over Panel", new Color(0.03f, 0.04f, 0.08f, 0.97f));
            _gameOverPanel = panel.gameObject;
            _gameOverText = _ui.Label("Result", panel.transform, GreyboxUi.Middle, new Vector2(0f, 200f), new Vector2(1000f, 500f), 56, TextAnchor.MiddleCenter, Color.white, true);
            _ui.MakeButton("Again", panel.transform, GreyboxUi.Middle, new Vector2(0f, -250f), new Vector2(640f, 140f), "", 52, GoColor, AfterGameOver, out _newGameLabel);
            _gameOverPanel.SetActive(false);
        }

        /// <summary>Re-applies every piece of text that does not change during play. Called when the language changes.</summary>
        private void RefreshTexts()
        {
            _subtitle.text = Loc.T("subtitle");
            _languageLabel.text = Loc.T("settings");
            _settingsLanguageLabel.text = Loc.T("language", Loc.LanguageName);
            _musicLabel.text = Loc.T("set_music", Loc.T(GameSettings.MusicOn ? "on" : "off"));
            _soundLabel.text = Loc.T("set_sound", Loc.T(GameSettings.SoundOn ? "on" : "off"));
            _vibrationLabel.text = Loc.T("set_vibration", Loc.T(GameSettings.Vibration ? "on" : "off"));
            _themeLabel.text = Loc.T("set_theme", Loc.T("theme_" + GameSettings.Theme));
            _motionLabel.text = Loc.T("set_motion", Loc.T(GameSettings.ReducedMotion ? "on" : "off"));
            _settingsTitle.text = Loc.T(_pausedMatch ? "paused" : "settings");
            _closeLabel.text = Loc.T(_pausedMatch ? "resume" : "close");
            _quitLabel.text = Loc.T("quit_match");
            _playersLabel.text = Loc.T("players", _menuPlayers);
            _pawnsLabel.text = Loc.T(_menuPawns == 4 ? "pawns_classic" : "pawns_quick", _menuPawns);
            _modeLabel.text = Loc.T(_menuMode == 0 ? "mode_classic" : _menuMode == 1 ? "mode_ranked" : "mode_knockout");
            _tilesLabel.text = Loc.T(_menuTiles ? "tiles_on" : "tiles_off");
            _botsLabel.text = Loc.T("bots_short", Loc.T(_menuBots == BotLevel.Easy ? "bots_easy" : _menuBots == BotLevel.Hard ? "bots_hard" : "bots_normal"));
            _startLabel.text = Loc.T("start");
            _playLabel.text = Loc.T("play");
            _continueLabel.text = Loc.T("continue");
            RefreshHome();
            _setupTitle.text = Loc.T("setup_title");
            _setupBackLabel.text = Loc.T("online_back");
            RefreshOnlineTexts();
            _howToLabel.text = Loc.T("how_to_play");
            _lessonSkipLabel.text = Loc.T("skip");
            _newGameLabel.text = Loc.T("new_game");
            _help.text = Loc.T("help");
            _duelTitle.text = Loc.T("duel_title");
            _duelCheckpointLabel.text = Loc.T("duel_cp");
            for (int i = 0; i < 4; i++)
            {
                bool inPlay = i < _menuPlayers;
                _seatButtons[i].interactable = inPlay;
                _seatButtons[i].GetComponent<Image>().color = PlayerColors[i] * 0.8f;
                _seatSwatches[i].color = PlayerColors[i];
                _seatSwatches[i].GetComponent<Button>().interactable = inPlay;
                string key = !inPlay ? "seat_out" : (_menuSeats[i] == SeatKind.Human ? "seat_human" : "seat_bot");
                _seatLabels[i].text = Loc.T(key, PlayerName(i));
            }
            if (!_rollButton.interactable) _rollLabel.text = Loc.T("roll");
            RefreshStatus();
        }

        private void ToggleLanguage()
        {
            Loc.ToggleLanguage();
            GameSettings.Save();
            RefreshTexts();
        }

        // ------------------------------------------------------------------ settings and pause

        private void BuildSettings()
        {
            var panel = _ui.FullScreenPanel("Settings Panel", new Color(0.03f, 0.04f, 0.08f, 0.96f));
            _settingsPanel = panel.gameObject;
            var t = panel.transform;
            var size = new Vector2(700f, 104f);

            _settingsTitle = _ui.Label("Title", t, GreyboxUi.Middle, new Vector2(0f, 520f), new Vector2(1000f, 90f), 64, TextAnchor.MiddleCenter, Theme.Rim, true);
            _ui.MakeButton("Music", t, GreyboxUi.Middle, new Vector2(0f, 350f), size, "", 38, ButtonColor, () => ChangeSetting(0), out _musicLabel);
            _ui.MakeButton("Sound", t, GreyboxUi.Middle, new Vector2(0f, 230f), size, "", 38, ButtonColor, () => ChangeSetting(1), out _soundLabel);
            _ui.MakeButton("Motion", t, GreyboxUi.Middle, new Vector2(0f, 110f), size, "", 38, ButtonColor, () => ChangeSetting(2), out _motionLabel);
            _ui.MakeButton("Language", t, GreyboxUi.Middle, new Vector2(0f, -10f), size, "", 38, ButtonColor, ToggleLanguage, out _settingsLanguageLabel);
            _ui.MakeButton("Vibration", t, GreyboxUi.Middle, new Vector2(0f, -130f), size, "", 38, ButtonColor, () => ChangeSetting(3), out _vibrationLabel);
            _themeButton = _ui.MakeButton("Theme", t, GreyboxUi.Middle, new Vector2(0f, -250f), size, "", 38, ButtonColor, () => ApplyTheme(GameSettings.Theme + 1), out _themeLabel);
            _ui.MakeButton("Close", t, GreyboxUi.Middle, new Vector2(0f, -430f), new Vector2(700f, 140f), "", 56, GoColor, CloseSettings, out _closeLabel);
            _quitButton = _ui.MakeButton("Quit", t, GreyboxUi.Middle, new Vector2(0f, -600f), size, "", 34, new Color(0.45f, 0.16f, 0.16f), QuitMatch, out _quitLabel);
            _settingsPanel.SetActive(false);
        }

        /// <summary>Opens settings. During a match this is also the pause screen: time stops until it is closed.</summary>
        private void OpenSettings(bool duringMatch)
        {
            _pausedMatch = duringMatch;
            if (duringMatch) Time.timeScale = 0f;
            _quitButton.gameObject.SetActive(duringMatch);
            _themeButton.gameObject.SetActive(!duringMatch); // changing theme rebuilds the board, so not mid-match
            _settingsPanel.transform.SetAsLastSibling();
            _settingsPanel.SetActive(true);
            RefreshTexts();
        }

        private void CloseSettings()
        {
            _settingsPanel.SetActive(false);
            if (_pausedMatch) Time.timeScale = _fast ? 4f : 1f;
            _pausedMatch = false;
        }

        private void QuitMatch()
        {
            _settingsPanel.SetActive(false);
            _pausedMatch = false;
            LeaveOnline();
            ShowMenu();
        }

        private void ChangeSetting(int which)
        {
            if (which == 0) GameSettings.MusicOn = !GameSettings.MusicOn;
            if (which == 1) GameSettings.SoundOn = !GameSettings.SoundOn;
            if (which == 2) GameSettings.ReducedMotion = !GameSettings.ReducedMotion;
            if (which == 3) GameSettings.Vibration = !GameSettings.Vibration;
            GameSettings.Save();
            _director.ReducedMotion = GameSettings.ReducedMotion;
            _audio.ApplySettings();
            RefreshTexts();
        }

        private void CyclePlayers()
        {
            _menuPlayers = _menuPlayers >= 4 ? 2 : _menuPlayers + 1;
            RefreshTexts();
        }

        private void ToggleSeat(int seat)
        {
            _menuSeats[seat] = _menuSeats[seat] == SeatKind.Human ? SeatKind.Bot : SeatKind.Human;
            RefreshTexts();
        }

        private void ToggleTiles()
        {
            _menuTiles = !_menuTiles;
            RefreshTexts();
        }

        // Colours the ring of every special tile and puts its icon on the space in place of the number.
        private void ApplyTileVisuals()
        {
            foreach (var icon in _tileIcons) if (icon != null) Destroy(icon);
            _tileIcons.Clear();

            var s = _match.State;
            for (int space = 1; space <= ClassicBoardLayout.SpaceCount; space++)
            {
                var type = s.VisibleTileAt(space);
                bool checkpoint = space == ClassicBoardLayout.SpaceCount;
                if (_ringRenderers[space] != null) _ringRenderers[space].material.color = type == TileType.None ? Theme.TileRing : TileColors[(int)type];
                if (_tileLabels[space] == null || checkpoint) continue;

                var mesh = TileIcons.For(type);
                _tileLabels[space].text = type == TileType.None ? space.ToString() : mesh == null ? TileCodes[(int)type] : "";
                if (mesh == null) continue;

                var icon = _kit.SpawnMesh("Tile Icon", mesh, _tileTops[space], Color.Lerp(TileColors[(int)type], Theme.Ink, 0.55f));
                icon.transform.localPosition = new Vector3(0f, TileTop + 0.004f, 0f);
                icon.transform.localScale = Vector3.one * 1.15f;
                _tileIcons.Add(icon);
            }
        }

        private void RefreshShields()
        {
            var s = _match.State;
            var shielded = new Color(0.25f, 0.85f, 1f);
            for (int p = 0; p < s.PlayerCount; p++)
            {
                for (int i = 0; i < s.PawnsPerPlayer; i++)
                {
                    if (_emblems[p, i] != null) _emblems[p, i].material.color = s.GetPawn(p, i).Shielded ? shielded : Theme.Emblem;
                }
            }
        }

        private void CycleMode()
        {
            _menuMode = (_menuMode + 1) % 3;
            RefreshTexts();
        }

        private void CycleBots()
        {
            _menuBots = (BotLevel)(((int)_menuBots + 1) % 3);
            GameSettings.BotLevel = (int)_menuBots;
            GameSettings.Save();
            RefreshTexts();
        }

        private void TogglePawns()
        {
            _menuPawns = _menuPawns == 4 ? 2 : 4;
            RefreshTexts();
        }

        private void ToggleSpeed()
        {
            _fast = !_fast;
            Time.timeScale = _fast ? 4f : 1f;
            _speedLabel.text = _fast ? "x4" : "x1";
        }

        // The home screen offers "Continue" when a local game was left unfinished, and the online button
        // turns into a way back when an online game may still be running.
        private void RefreshHome()
        {
            if (_continueButton != null) _continueButton.gameObject.SetActive(PlayerPrefs.HasKey(SavedMatchKey));
            if (_onlineMenuLabel != null)
            {
                _onlineMenuLabel.resizeTextForBestFit = true;
                _onlineMenuLabel.resizeTextMinSize = 26;
                _onlineMenuLabel.resizeTextMaxSize = 50;
                _onlineMenuLabel.text = Loc.T(PlayerPrefs.GetInt("online.active", 0) == 1 ? "online_return" : "online");
            }
        }

        // Keeps the position as it stood at the start of the current turn. Only ordinary local games are
        // saved: not the lesson, not online games (the server holds those), not a knockout series.
        private void SaveLocal()
        {
            if (!_savable || _match == null || _onlineMode || _tutorial || _turnSnapshot == null) return;
            if (_match.State.Phase == TurnPhase.Finished) return;
            string seats = "";
            for (int i = 0; i < _match.PlayerCount; i++) seats += _match.IsHuman(i) ? "H" : "C";
            PlayerPrefs.SetString(SavedMatchKey, _match.PlayerCount + "|" + _match.Config.PawnsPerPlayer + "|" + (_match.Config.PlayToLastPlace ? 1 : 0)
                + "|" + (int)_match.BotLevel + "|" + seats + "|" + _turnSnapshot);
            PlayerPrefs.Save();
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused) SaveLocal();
        }

        private void OnApplicationQuit()
        {
            SaveLocal();
        }

        private void ContinueSaved()
        {
            GameState state;
            string[] parts = PlayerPrefs.GetString(SavedMatchKey, "").Split(new[] { '|' }, 6);
            try
            {
                int players = int.Parse(parts[0]);
                state = GameStateCodec.Decode(parts[5]);
                if (state == null || state.PlayerCount != players || parts[4].Length != players) throw new FormatException();
                _menuPlayers = players;
                _menuPawns = int.Parse(parts[1]);
                _menuMode = int.Parse(parts[2]) == 0 ? 0 : 1;
                _menuBots = (BotLevel)int.Parse(parts[3]);
                for (int i = 0; i < players; i++) _menuSeats[i] = parts[4][i] == 'H' ? SeatKind.Human : SeatKind.Bot;
            }
            catch (Exception)
            {
                // A save from an older version that can no longer be read: drop it.
                PlayerPrefs.DeleteKey(SavedMatchKey);
                RefreshHome();
                return;
            }
            _tutorial = false;
            _lessonPanel.SetActive(false);
            _previous.gameObject.SetActive(true);
            _series = null;
            _scenarioState = state;
            _resuming = true;
            _savableNext = true;
            StartMatch();
        }

        private void ShowMenu()
        {
            SaveLocal();
            _savable = false;
            RefreshHome();
            StopAllCoroutines();
            ClearHighlights();
            LeaveDuelInstantly();
            SetRollButton(false, "roll");
            _tutorial = false;
            _lessonPanel.SetActive(false);
            _previous.gameObject.SetActive(true);
            Time.timeScale = _fast ? 4f : 1f;
            _gameOverPanel.SetActive(false);
            _setupPanel.SetActive(false);
            _menuPanel.SetActive(true);
        }

        private void SetRollButton(bool enabled, string labelKey)
        {
            _rollButton.interactable = enabled;
            _rollLabel.text = Loc.T(labelKey);
            Color color = GoColor;
            if (enabled && _match != null) color = PlayerColors[_match.State.ActivePlayer];
            _rollButton.targetGraphic.color = enabled ? color : new Color(0.16f, 0.17f, 0.24f, 0.8f);
            _rollLabel.color = enabled ? Color.white : new Color(1f, 1f, 1f, 0.45f);
            if (_rollRing != null) _rollRing.gameObject.SetActive(enabled);
        }

        private void Say(string message)
        {
            if (_toast.text.Length > 0 && _toast.text != message) _previous.text = _toast.text;
            _toast.text = message;
        }

        private void RefreshStatus()
        {
            int players = _match != null ? _match.State.PlayerCount : _menuPlayers;
            float width = 264f;
            for (int p = 0; p < 4; p++)
            {
                bool shown = p < players;
                _chipOutline[p].gameObject.SetActive(shown);
                if (!shown) continue;

                var rect = (RectTransform)_chipOutline[p].transform;
                rect.anchoredPosition = new Vector2((p - (players - 1) * 0.5f) * width, -8f);

                bool active = _match != null && _match.State.Phase != TurnPhase.Finished && _match.State.ActivePlayer == p;
                _chipOutline[p].color = active ? Color.white : new Color(1f, 1f, 1f, 0f);
                _chipBack[p].color = active ? PlayerColors[p] : PlayerColors[p] * 0.55f;
                bool bot = _match != null ? !_match.IsHuman(p) : _menuSeats[p] == SeatKind.Bot;
                // Computer-played seats carry no label (owner decision): only real players show a name.
                string tag = _onlineMode && _onlineSeatNames[p] != null ? _onlineSeatNames[p] : "";
                _chipName[p].text = PlayerName(p) + (tag.Length > 0 ? "  <size=18>" + tag + "</size>" : "");

                int pawns = 0, done = 0, out_ = 0;
                bool racing = _match != null && _match.State.IsPlaying(p);
                if (racing)
                {
                    var st = _match.State;
                    done = st.CountWithStatus(p, PawnStatus.Completed);
                    out_ = st.CountWithStatus(p, PawnStatus.OnRoute) + st.CountWithStatus(p, PawnStatus.AtCheckpoint);
                    pawns = done + out_ + st.CountWithStatus(p, PawnStatus.Home);
                }
                for (int k = 0; k < 4; k++)
                {
                    var pip = _chipPips[p, k];
                    pip.gameObject.SetActive(k < pawns);
                    if (k >= pawns) continue;
                    ((RectTransform)pip.transform).anchoredPosition = new Vector2((k - (pawns - 1) * 0.5f) * 34f, 16f);
                    pip.color = k < done ? new Color(1f, 0.80f, 0.25f) : k < done + out_ ? Color.white : new Color(0f, 0f, 0f, 0.38f);
                }

                if (_match != null && !_match.State.IsPlaying(p))
                {
                    int place = _match.State.PlaceOf(p);
                    _chipInfo[p].text = place == GameState.Absent ? Loc.T("chip_out") : Loc.T("chip_place", place);
                    if (place == GameState.Absent) _chipBack[p].color = PlayerColors[p] * 0.25f;
                }
                else if (_match != null)
                {
                    _chipInfo[p].text = "";
                }
                else
                {
                    _chipInfo[p].text = "";
                }
            }
        }

        // ------------------------------------------------------------------ match flow

        private void StartFromMenu()
        {
            _tutorial = false;
            _lessonPanel.SetActive(false);
            _previous.gameObject.SetActive(true);
            _series = _menuMode == 2 && _menuPlayers > 2 ? new KnockoutSeries(_menuPlayers) : null;
            PlayerPrefs.DeleteKey(SavedMatchKey);
            _resuming = false;
            _savableNext = _series == null;
            StartMatch();
        }

        private void StartMatch()
        {
            var seats = new SeatKind[_menuPlayers];
            Array.Copy(_menuSeats, seats, _menuPlayers);
            BeginMatch(_menuPawns, seats);
        }

        private void BeginMatch(int pawnsEach, SeatKind[] seats)
        {
            StopAllCoroutines();
            ClearHighlights();
            LeaveDuelInstantly();
            _menuPanel.SetActive(false);
            _setupPanel.SetActive(false);
            _gameOverPanel.SetActive(false);
            _toast.text = "";
            _previous.text = "";

            var config = RulesetConfig.ClassicV1();
            config.PawnsPerPlayer = pawnsEach;
            if (_resuming) config.PlayToLastPlace = _menuMode != 0;
            if (!_tutorial && _scenarioState == null)
            {
                config.PlayToLastPlace = _menuMode != 0;
                if (_series != null)
                {
                    _series.Configure(config);
                    _scenarioState = _series.NewRoundState(config);
                }
            }

            IRandomSource dice = new SeededRandom((ulong)DateTime.UtcNow.Ticks);
            _scriptedDice = null;
            if (_scriptedRolls != null)
            {
                _scriptedDice = new ScriptedThenRandomDice(_scriptedRolls, dice);
                dice = _scriptedDice;
                _scriptedRolls = null;
            }
            // Scripted rolls (tutorial, tests) must come out exactly as written.
            if (_scriptedDice != null || _tutorial) config.StuckSixChancePercent = 0;
            // The tutorial is scripted around the Normal bot, so it keeps it whatever the menu says.
            if (_onlineMode) config.PlayToLastPlace = _onlineMatchMode != 0;
            bool tiles = _menuTiles && !_tutorial && _scriptedDice == null && !_onlineMode && !_resuming; // a continued game keeps its own tiles; // online, the server lays the tiles
            if (tiles)
            {
                var layout = TileLayout.Generate(config, new SeededRandom((ulong)DateTime.UtcNow.Ticks ^ 0x7115UL), TilesPerBoard);
                _scenarioState = (_scenarioState ?? GameState.CreateNew(config, seats.Length)).WithTiles(layout);
            }
            _match = new LocalMatch(config, seats, dice, _scenarioState, _tutorial ? BotLevel.Normal : _menuBots);
            _scenarioState = null;
            _savable = _savableNext && !_onlineMode && !_tutorial;
            _savableNext = false;
            _resumedMatch = _resuming;
            _resuming = false;
            _turnSnapshot = null;

            BuildPawns();
            ApplyTileVisuals();
            _dieCaption.text = "";
            UpdateTileOccupancy();
            RefreshStatus();
            StartCoroutine(_onlineMode ? RunOnlineMatch() : RunMatch());
        }

        private void BuildPawns()
        {
            if (_pawnRoot != null) Destroy(_pawnRoot.gameObject);
            foreach (var c in _pawnColliders) _tapTargets.Remove(c);
            _pawnColliders.Clear();

            _pawnRoot = new GameObject("Pawns").transform;
            var s = _match.State;
            _pawns = new GameObject[s.PlayerCount, s.PawnsPerPlayer];
            _emblems = new Renderer[s.PlayerCount, s.PawnsPerPlayer];
            for (int p = 0; p < s.PlayerCount; p++)
            {
                for (int i = 0; i < s.PawnsPerPlayer; i++)
                {
                    var go = _kit.Spawn(ClassicKit.Pawn, _pawnRoot, PlayerColors[p], 0.8f);
                    go.name = "Pawn " + (p + 1) + "-" + (i + 1);
                    // A different emblem per player so identity never depends on colour alone.
                    var emblem = _kit.Spawn(ClassicKit.EmblemPrefix + p, go.transform, Theme.Emblem, 0.5f);
                    emblem.transform.localPosition = new Vector3(0f, ClassicKit.PawnHeight - 0.004f, 0f);
                    _emblems[p, i] = emblem.GetComponentInChildren<Renderer>();

                    go.transform.position = PawnTarget(s, p, i);
                    go.SetActive(!s.IsAbsent(p)); // a seat that sits this round out shows no pawns
                    var collider = ClassicKit.AddCollider(go);
                    _tapTargets[collider] = new TapTarget { Kind = TapKind.Pawn, Player = p, Index = i };
                    _pawnColliders.Add(collider);
                    _pawns[p, i] = go;
                }
            }
        }

        private IEnumerator RunMatch()
        {
            if (!_resumedMatch) Say(Loc.T("starts", PlayerName(_match.State.ActivePlayer)));
            yield return Shot("01-start");

            while (_match.State.Phase != TurnPhase.Finished)
            {
                var s = _match.State;
                int player = s.ActivePlayer;
                bool human = _match.IsHuman(player);
                string name = PlayerName(player);
                RefreshStatus();
                if (_savable && s.Phase == TurnPhase.AwaitingRoll) _turnSnapshot = GameStateCodec.Encode(s);

                switch (s.Phase)
                {
                    case TurnPhase.AwaitingRoll:
                        Say(Loc.T(human ? "tap_roll" : "is_rolling", name));
                        yield return WaitForRoll(human, "roll");
                        yield return DoRoll(name);
                        break;

                    case TurnPhase.AwaitingCheckpointRoll:
                        Say(Loc.T("cp_first"));
                        _duelHint.text = Loc.T("duel_wait");
                        yield return Wait(0.8f);
                        yield return DoRoll(Loc.T("duel_cp"));
                        break;

                    case TurnPhase.AwaitingDuelRoll:
                        Say(Loc.T("must_beat", name, s.CheckpointRoll));
                        _duelHint.text = Loc.T("duel_need", s.CheckpointRoll);
                        _duelPlayerValue.text = "?";
                        yield return WaitForRoll(human, "duel_roll");
                        yield return DoRoll(name);
                        break;

                    case TurnPhase.AwaitingAction:
                    case TurnPhase.AwaitingSwapChoice:
                        var legal = _match.LegalActions();
                        GameAction chosen;
                        if (!human)
                        {
                            yield return Wait(0.35f);
                            chosen = _tutorial ? TutorialAutoChoice(legal) : _match.BotChoice(legal);
                        }
                        else if (IsSingleChoice(legal))
                        {
                            // Never play silently for the player: say that nothing else was possible.
                            Say(Loc.T(s.Phase == TurnPhase.AwaitingSwapChoice ? "only_swap" : "only_move", name));
                            ShowHighlights(legal);
                            yield return Wait(0.9f);
                            chosen = legal[0];
                        }
                        else
                        {
                            Say(s.Phase == TurnPhase.AwaitingSwapChoice ? Loc.T("choose_swap", name) : Loc.T("choose", name, s.CurrentRoll));
                            ShowHighlights(legal);
                            yield return WaitForChoice(legal);
                            chosen = _choice;
#if UNITY_EDITOR
                            DevLog("HUMAN CHOSE " + chosen + " from " + legal.Count + " options");
#endif
                        }
                        ClearHighlights();
                        yield return Play(_match.Act(chosen));
                        if (_tutorial && !_lessonDone && _scriptedDice != null && _scriptedDice.Remaining == 0)
                        {
                            // The lesson's dice are used up and its goal was not reached: wrong choice.
                            yield return LessonRetry();
                        }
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

        private IEnumerator WaitForRoll(bool human, string labelKey)
        {
            if (!human)
            {
                yield return Wait(0.45f);
                yield break;
            }

            _rollTapped = false;
            _waitInterrupted = false;
            SetRollButton(true, labelKey);
            while (!_rollTapped)
            {
                // Online: the server has moved on (for example it played for us when the time ran out).
                if (OnlineInterrupted()) { _waitInterrupted = true; break; }
                yield return null;
            }
            SetRollButton(false, "roll");
        }

        private IEnumerator DoRoll(string who)
        {
            yield return ShowStep(_match.Roll(), who);
        }

        // Shows one step of the match: the die if one was rolled, then everything that followed.
        private IEnumerator ShowStep(StepResult result, string who)
        {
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

#if UNITY_EDITOR
            if (!_onlineMode && _match.TotalMovementRolls % 50 == 0 && !checkpoint)
            {
                DevLog("PROGRESS rolls=" + _match.TotalMovementRolls + " at " + DateTime.Now.ToString("HH:mm:ss") + " timeScale=" + Time.timeScale);
            }
#endif
            // The number is already decided by the match; the die only shows it.
            _dieCaption.text = "";
            if (value > 0)
            {
                _audio.Play(Sfx.DiceShake);
                yield return (checkpoint ? _checkpointDie : _die).Roll(value, GameSettings.ReducedMotion ? 0.25f : 0.65f);
                _audio.Play(Sfx.DiceLand);
            }
            if (value > 0) _dieCaption.text = Loc.T("rolled", who, value);
            yield return Wait(0.25f);
            yield return Play(result);
        }

        private IEnumerator Play(StepResult result)
        {
            if (!result.Ok)
            {
                Say(Loc.T("rejected", result.Error));
                yield return Wait(1f);
                yield break;
            }

            var events = result.Events;
            for (int i = 0; i < events.Count; i++)
            {
                var e = events[i];
                string name = e.Player >= 0 && e.Player < 4 ? PlayerName(e.Player) : "";
                switch (e.Type)
                {
                    case GameEventType.RollForfeited:
                        Say(Loc.T("no_move", name, e.Value));
                        _audio.Play(Sfx.Blocked, 1f, 0.5f);
                        yield return Wait(0.7f);
                        break;
                    case GameEventType.PawnDeployed:
                        Say(Loc.T("deploy", name));
                        _audio.Play(Sfx.Deploy);
                        yield return Hop(e.Player, e.Pawn, 0, e.To);
                        break;
                    case GameEventType.PawnMoved:
                        yield return Hop(e.Player, e.Pawn, e.From, e.To);
                        break;
                    case GameEventType.PawnJumpedGate:
                        Say(Loc.T("gate_jump", name));
                        _audio.Play(Sfx.Deploy);
                        yield return Hop(e.Player, e.Pawn, 0, e.To);
                        break;
                    case GameEventType.PawnWaitingAtGate:
                        Say(Loc.T("gate_wait", name));
                        _audio.Play(Sfx.Blocked);
                        yield return Wait(1.1f);
                        break;
                    case GameEventType.PawnCaptured:
                        Say(Loc.T("capture", PlayerName(e.Value), name));
                        _audio.Play(Sfx.Capture);
                        yield return Wait(0.35f);
                        break;
                    case GameEventType.TowerFormed:
                        Say(Loc.T("tower", name, e.Value, e.From));
                        _audio.Play(Sfx.Tower);
                        yield return Wait(0.3f);
                        break;
                    case GameEventType.CheckpointReached:
                        Say(Loc.T("reach_cp", name));
                        _audio.Play(Sfx.Checkpoint);
                        yield return EnterDuel(e.Player);
                        break;
                    case GameEventType.CheckpointRolled:
                        _duelCheckpointValue.text = e.Value.ToString();
                        _ambassadorKick = 0.5f;
                        yield return Shot("02-checkpoint-rolled");
                        break;
                    case GameEventType.DuelRolled:
                        _duelPlayerValue.text = e.Value.ToString();
                        yield return Wait(0.35f);
                        break;
                    case GameEventType.DuelTied:
                        Say(Loc.T("tie", e.Value, name));
                        _audio.Play(Sfx.DuelTie);
                        yield return FlashDuel(Loc.T("duel_tie"), Theme.Rim);
                        yield return Shot("03-duel-tie");
                        yield return Wait(0.5f);
                        break;
                    case GameEventType.DuelWon:
                        Say(Loc.T("duel_won", name));
                        _audio.Play(Sfx.DuelWin);
                        yield return FlashDuel(Loc.T("duel_pass"), GoColor);
                        yield return Shot("04-duel-won");
                        yield return Wait(0.6f);
                        break;
                    case GameEventType.DuelLost:
                        Say(Loc.T("duel_lost", name));
                        _audio.Play(Sfx.DuelLose);
                        _ambassadorKick = 1f;
                        break;
                    case GameEventType.PawnPenalised:
                        yield return FlashDuel(Loc.T("duel_fail", e.Value), new Color(0.85f, 0.2f, 0.18f));
                        yield return Shot("05-duel-lost");
                        yield return Wait(0.6f);
                        Say(e.To > 0 ? Loc.T("back_to", name, e.To) : Loc.T("back_home", name));
                        break;
                    case GameEventType.TileRevealed:
                        Say(Loc.T("tile_reveal"));
                        _audio.Play(Sfx.TileReveal);
                        yield return Wait(0.5f);
                        ApplyTileVisuals();
                        break;
                    case GameEventType.TileTriggered:
                        Say(Loc.T("tile_" + e.Value, name));
                        _tiles[e.From].Bump(1.6f);
                        _audio.Play(e.Value == 1 ? Sfx.TileBoost : e.Value == 2 ? Sfx.TileBonus : e.Value == 3 ? Sfx.TileShield
                            : e.Value == 5 ? Sfx.TileTrap : e.Value == 6 ? Sfx.TileSwap : Sfx.Tap);
                        yield return Wait(0.6f);
                        break;
                    case GameEventType.PawnShifted:
                    case GameEventType.PawnsSwapped:
                        yield return SyncPawns(0.35f);
                        break;
                    case GameEventType.ShieldBroken:
                        Say(Loc.T("shield_break", name));
                        _audio.Play(Sfx.ShieldBreak);
                        yield return Wait(0.5f);
                        break;
                    case GameEventType.ExtraRollGranted:
                        if (e.Value == 0) break; // a Roll Again tile has already announced itself
                        Say(Loc.T("six_again", name));
                        _audio.Play(Sfx.SixAgain);
                        yield return Wait(0.25f);
                        break;
                    case GameEventType.PlayerFinished:
                        if (_match.State.Phase != TurnPhase.Finished)
                        {
                            Say(Loc.T("finishes", name, e.Value));
                            _audio.Play(Sfx.Victory, 1.15f, 0.8f);
                            yield return Wait(1.2f);
                        }
                        break;
                    case GameEventType.MatchWon:
                        Say(Loc.T("wins", name));
                        _audio.Play(Sfx.Victory);
                        break;
                }
            }

            // A duel is over as soon as the match no longer waits for a duel roll.
            var phase = _match.State.Phase;
            if (_inDuel && phase != TurnPhase.AwaitingCheckpointRoll && phase != TurnPhase.AwaitingDuelRoll)
            {
                yield return LeaveDuel();
            }

            yield return SyncPawns(0.3f);
            RefreshShields();
            UpdateTileOccupancy();
            RefreshStatus();

            if (_tutorial && !_lessonDone)
            {
                var goal = Lessons[_lessonIndex].Goal;
                for (int i = 0; i < events.Count; i++)
                {
                    if (events[i].Type == goal)
                    {
                        _lessonDone = true;
                        yield return LessonComplete();
                        break;
                    }
                }
            }
        }

        // ------------------------------------------------------------------ tutorial

        private void StartTutorial()
        {
            StartLesson(0);
        }

        private void StartLesson(int index)
        {
            _tutorial = true;
            _lessonIndex = index;
            _lessonDone = false;
            var lesson = Lessons[index];

            var config = RulesetConfig.ClassicV1();
            _scenarioState = lesson.Build(config);
            _scriptedRolls = (int[])lesson.Rolls.Clone();
            BeginMatch(config.PawnsPerPlayer, new[] { _tutorialAuto ? SeatKind.Bot : SeatKind.Human, SeatKind.Bot });

            _previous.gameObject.SetActive(false);
            _lessonText.text = "<b><color=#" + ColorUtility.ToHtmlStringRGB(Theme.Rim) + ">" + Loc.T("tut_step", index + 1, Lessons.Length) + "</color></b>\n" + Loc.T(lesson.TextKey);
            _lessonNext.gameObject.SetActive(false);
            _lessonPanel.SetActive(true);
        }

        private IEnumerator LessonComplete()
        {
            SetRollButton(false, "roll");
            bool last = _lessonIndex == Lessons.Length - 1;
            _lessonText.text = "<b><color=#" + ColorUtility.ToHtmlStringRGB(Theme.Highlight) + ">" + Loc.T("tut_good") + "</color></b>" + (last ? "\n" + Loc.T("tut_end") : "");
            _lessonNextLabel.text = Loc.T(last ? "finish" : "next");
            _lessonNext.gameObject.SetActive(true);
            yield return Shot("t" + (_lessonIndex + 1) + "-done");

            _nextTapped = false;
            if (_tutorialAuto) yield return new WaitForSecondsRealtime(1.2f);
            else while (!_nextTapped) yield return null;

            if (last)
            {
#if UNITY_EDITOR
                DevLog("TUTORIAL FINISHED " + DateTime.Now.ToString("HH:mm:ss"));
#endif
                _tutorialAuto = false;
                ShowMenu();
            }
            else
            {
                StartLesson(_lessonIndex + 1);
            }
        }

        private IEnumerator LessonRetry()
        {
            Say(Loc.T("tut_retry"));
            yield return Wait(1.6f);
            StartLesson(_lessonIndex);
        }

        /// <summary>For the automated tutorial run: picks the action that achieves the lesson's goal.</summary>
        private GameAction TutorialAutoChoice(List<GameAction> legal)
        {
            var goal = Lessons[_lessonIndex].Goal;
            for (int i = 0; i < legal.Count; i++)
            {
                var trial = RulesEngine.ApplyAction(_match.State, _match.Config, legal[i]);
                for (int e = 0; trial.Ok && e < trial.Events.Count; e++)
                {
                    if (trial.Events[e].Type == goal) return legal[i];
                }
            }
            return _match.BotChoice(legal);
        }

        private void ShowGameOver()
        {
            if (_savable) PlayerPrefs.DeleteKey(SavedMatchKey);
            _savable = false;
            if (_onlineMode) PlayerPrefs.SetInt("online.active", 0);
            RefreshStatus();
            var s = _match.State;
            var text = new System.Text.StringBuilder();
            int loser = _match.Config.PlayToLastPlace ? s.PlayerInPlace(s.ParticipantCount) : -1;
            int eliminated = _series != null ? _series.Record(s) : -1;

            if (_series != null && _series.IsOver)
            {
                text.Append(Colored(_series.Champion, Loc.T("champion", PlayerName(_series.Champion))));
            }
            else if (_series != null)
            {
                text.Append(Colored(eliminated, Loc.T("eliminated", PlayerName(eliminated))));
                text.Append("\n<size=34>").Append(Loc.T("round_next", _series.Round, _series.TotalRounds)).Append("</size>");
            }
            else
            {
                text.Append(Colored(s.Winner, Loc.T("wins_title", PlayerName(s.Winner))));
            }

            if (_match.Config.PlayToLastPlace && s.ParticipantCount > 2)
            {
                text.Append("\n<size=36>");
                for (int place = 1; place <= s.ParticipantCount; place++)
                {
                    int who = s.PlayerInPlace(place);
                    if (who >= 0) text.Append("\n").Append(Colored(who, place + ". " + PlayerName(who)));
                }
                text.Append("</size>");
            }
            if (!_onlineMode) text.Append("\n\n<size=30>").Append(Loc.T("stats_rolls", _match.TotalMovementRolls)).Append("</size>");
            _gameOverText.text = text.ToString();
            _newGameLabel.text = Loc.T(_series != null && !_series.IsOver ? "next_round" : "new_game");
            _gameOverPanel.SetActive(true);
#if UNITY_EDITOR
            if (_series != null) DevLog("ROUND " + (_series.IsOver ? "FINAL" : (_series.Round - 1).ToString()) + " out=" + eliminated + " loser=" + loser + (_series.IsOver ? " SERIES FINISHED champion=" + _series.Champion : ""));
            if (_autoSeries && _series != null && !_series.IsOver) StartCoroutine(AutoNextRound());
            DevLog("MATCH FINISHED " + DateTime.Now.ToString("HH:mm:ss") + " winner=" + s.Winner + " rolls=" + _match.TotalMovementRolls + " state=" + GameStateCodec.Encode(s));
#endif
        }

        private IEnumerator ThemeTour(int step)
        {
            yield return new WaitForSecondsRealtime(4f);
            Time.timeScale = 1f;
            _devShots = true;
            yield return Shot("theme-" + GameSettings.Theme);
#if UNITY_EDITOR
            DevLog("THEME " + GameSettings.Theme + " " + Theme.Name + " shown, step " + step);
#endif

            if (step + 1 < BoardTheme.Count)
            {
                PlayerPrefs.SetString(ScenarioPrefKey, "theme" + (step + 1));
                ApplyTheme(GameSettings.Theme + 1);
            }
            else
            {
                PlayerPrefs.DeleteKey(ScenarioPrefKey);
                PlayerPrefs.Save();
#if UNITY_EDITOR
                DevLog("THEME TOUR FINISHED");
#endif
                ApplyTheme(0); // leave the saved theme as Classic
            }
        }

        private string Colored(int player, string text)
        {
            return "<color=#" + ColorUtility.ToHtmlStringRGB(PlayerColors[player]) + ">" + text + "</color>";
        }

        // The button on the result screen: the next knockout round, or back to the start screen.
        private void AfterGameOver()
        {
            if (_series != null && !_series.IsOver)
            {
                StartMatch();
                if (_autoSeries) Time.timeScale = 8f;
            }
            else
            {
                _series = null;
                LeaveOnline();
                ShowMenu();
            }
        }

        private IEnumerator AutoNextRound()
        {
            yield return Shot("k-round-" + (_series.Round - 1));
            yield return new WaitForSecondsRealtime(0.5f);
            AfterGameOver();
        }

        // ------------------------------------------------------------------ checkpoint duel

        private IEnumerator EnterDuel(int player)
        {
            _inDuel = true;
            float u = ClassicBoardLayout.Unit;
            _duelPlayerLabel.text = PlayerName(player);
            ((Image)_duelPlayerLabel.transform.parent.GetComponent<Image>()).color = PlayerColors[player] * 0.75f;
            _duelCheckpointValue.text = "?";
            _duelPlayerValue.text = "?";
            _duelHint.text = Loc.T("duel_wait");
            _duelHint.color = Color.white;
            _duelBack.color = PanelColor;
            _duelPanel.SetActive(true);

            // Close in on the gate; the player's die comes up to face the checkpoint's.
            var focus = (ClassicBoardLayout.SpacePosition(ClassicBoardLayout.SpaceCount) + ClassicBoardLayout.GatePosition) * 0.5f + new Vector3(0f, 0f, -0.9f);
            _director.Focus(focus, 3.1f);
            _ambassadorKick = 0.6f;
            yield return _die.MoveRest(new Vector3(0.7f * u, ClassicKit.DieSize * 0.5f, 6.4f * u));
            yield return Wait(0.3f);
        }

        private IEnumerator FlashDuel(string message, Color color)
        {
            _duelHint.text = message;
            _duelHint.color = Color.white;
            _duelBack.color = new Color(color.r * 0.55f, color.g * 0.55f, color.b * 0.55f, 0.95f);
            _ambassadorKick = Mathf.Max(_ambassadorKick, 0.7f);
            yield return Wait(0.35f);
        }

        private IEnumerator LeaveDuel()
        {
            yield return Wait(0.4f);
            _inDuel = false;
            _duelPanel.SetActive(false);
            _director.Release();
            yield return _die.MoveRest(_dieHome);
        }

        private void LeaveDuelInstantly()
        {
            _inDuel = false;
            if (_duelPanel != null) _duelPanel.SetActive(false);
            if (_director != null) _director.Release();
            if (_die != null)
            {
                _die.RestPosition = _dieHome;
                _die.transform.localPosition = _dieHome;
            }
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
            UpdateTileOccupancy();
            for (int space = Mathf.Max(from, 0) + 1; space <= to; space++)
            {
                var target = ClassicBoardLayout.SpacePosition(space) + Vector3.up * (TileTop + OthersOnSpace(s, space, player, pawn) * ClassicKit.PawnHeight);
                yield return MoveTo(t, target, 0.13f, 0.35f);
                // Each step sounds a little higher than the last, so a long move climbs.
                _audio.Play(Sfx.Step, 0.92f + 0.04f * Mathf.Min(8, space - Mathf.Max(from, 0)), 0.9f);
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
                // A pawn in its duel stands on the checkpoint space without being "on the route".
                if (!occupied && space == _tiles.Length - 1 && s.Phase != TurnPhase.Finished)
                {
                    occupied = s.DuelPawn >= 0;
                }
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
                if (_pulsing[i] != null) _pulsing[i].localScale = Vector3.one;
            }
            _pulsing.Clear();
        }

        private IEnumerator WaitForChoice(List<GameAction> legal)
        {
            _hasChoice = false;
            _waitInterrupted = false;
            while (!_hasChoice)
            {
                if (OnlineInterrupted()) { _waitInterrupted = true; yield break; }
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
                    if (!_hasChoice && reason != MoveBlock.None)
                    {
                        Say(Explain(reason));
                        _audio.Play(Sfx.Blocked);
                    }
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
                bool swap = a.Type == ActionType.Swap;
                bool match =
                    (!swap && target.Kind == TapKind.Pawn && target.Player == player && a.Pawn == target.Index) ||
                    // A swap is chosen by tapping the opposing pawn itself, or its space.
                    (swap && target.Kind == TapKind.Pawn && target.Player != player && _match.State.GetPawn(target.Player, target.Index).Status == PawnStatus.OnRoute
                        && _match.State.GetPawn(target.Player, target.Index).Space == a.To) ||
                    (target.Kind == TapKind.Space && a.To == target.Index) ||
                    (target.Kind == TapKind.Home && target.Player == player && a.From == 0);
                if (match)
                {
                    action = a;
                    return true;
                }
            }

            if (target.Kind == TapKind.Pawn && target.Player == player && reason == MoveBlock.None && _match.State.Phase == TurnPhase.AwaitingAction)
            {
                reason = _match.WhyBlocked(target.Index);
            }
            return false;
        }

        private static string Explain(MoveBlock reason)
        {
            switch (reason)
            {
                case MoveBlock.NeedsDeployRoll: return Loc.T("block_deploy");
                case MoveBlock.EntryBlockedByTower: return Loc.T("block_entry");
                case MoveBlock.WouldOvershoot: return Loc.T("block_overshoot");
                case MoveBlock.CrossesOpposingTower: return Loc.T("block_cross");
                case MoveBlock.LandsOnOpposingTower: return Loc.T("block_land");
                case MoveBlock.PawnCompleted: return Loc.T("block_done");
                case MoveBlock.LandsOnSafePawn: return Loc.T("block_safe");
                default: return Loc.T("block_other");
            }
        }
    }
}
