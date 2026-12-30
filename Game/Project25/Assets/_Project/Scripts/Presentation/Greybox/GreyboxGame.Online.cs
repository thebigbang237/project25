using System;
using System.Collections;
using System.Collections.Generic;
using Game.App;
using Game.Core;
using Game.Presentation.Online;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Presentation.Greybox
{
    /// <summary>
    /// Online play. The server owns the match: this side only sends what the player wants ("roll", "move this
    /// pawn") and replays the rule events the server sends back through the same animations as a local match.
    /// </summary>
    public sealed partial class GreyboxGame
    {
        // Phones use the public server. The address field is hidden behind a small button for testing
        // against a PC (emulator: ws://10.0.2.2:5000/ws) or a temporary tunnel.
#if !UNITY_EDITOR
        private const string DefaultServer = "wss://play.swiftconverts.com/ws";
#else
        private const string DefaultServer = "ws://localhost:5000/ws";
#endif
        private GameObject _onlineSetup;
        private Text _onPlayersLabel, _onPawnsLabel, _onModeLabel, _onBotsLabel, _onTilesLabel;

        private NetClient _net;
        private bool _onlineMode;
        private int _onlineSeat = -1;
        private ServerMessage _room;
        private readonly string[] _onlineSeatNames = new string[4];
        private bool _onlineSent;
        private bool _onlineAuto; // automated test: this seat plays by itself
        private bool _dropTested;
        private bool _waitInterrupted;
        private int[] _localSeatColors;

        // While the player is deciding, anything new from the server (or a lost connection) ends the wait.
        private bool OnlineInterrupted()
        {
            return _onlineMode && _net != null && (_net.HasPending || _net.Failed);
        }
        private int _onlineStates;
        private float _onlineDeadline;
        private int _timerShown = -1;
        private Text _timerLabel, _chatBubble, _chatButtonLabel;
        private GameObject _chatButton, _chatPanel;
        private float _chatBubbleUntil;
        private const int ChatPhrases = 8;

        private GameObject _onlinePanel;
        private InputField _nameInput, _serverInput, _codeInput;
        private Text _onlineTitle, _onlineStatus, _onlineNameLabel, _onlineServerLabel, _onlineCreateLabel, _onlineJoinLabel, _onlineStartLabel, _onlineBackLabel, _onlineMenuLabel;
        private Button _onlineStartButton;

        private void BuildOnline()
        {
            var panel = _ui.FullScreenPanel("Online Panel", new Color(0.03f, 0.04f, 0.08f, 0.97f));
            _onlinePanel = panel.gameObject;
            var t = panel.transform;
            var size = new Vector2(700f, 92f);
            var half = new Vector2(342f, 92f);
            var faint = new Color(1f, 1f, 1f, 0.7f);

            _onlineTitle = _ui.Label("Title", t, GreyboxUi.Middle, new Vector2(0f, 760f), new Vector2(1000f, 90f), 64, TextAnchor.MiddleCenter, Theme.Rim, true);

            // Everything used before a room exists sits in one group, hidden once the player is in a room.
            var setup = new GameObject("Setup", typeof(RectTransform));
            setup.transform.SetParent(t, false);
            var rect = (RectTransform)setup.transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            _onlineSetup = setup;
            var g = setup.transform;

            _onlineNameLabel = _ui.Label("Name Label", g, GreyboxUi.Middle, new Vector2(0f, 672f), new Vector2(700f, 36f), 26, TextAnchor.MiddleLeft, faint);
            _nameInput = MakeInput(g, new Vector2(0f, 606f), size, PlayerPrefs.GetString("online.name", ""), 16);
            _onlineServerLabel = _ui.Label("Server Label", g, GreyboxUi.Middle, new Vector2(0f, 528f), new Vector2(700f, 36f), 26, TextAnchor.MiddleLeft, faint);
            _serverInput = MakeInput(g, new Vector2(0f, 462f), size, StartingServer(), 120);

            // The host sets up the game here: the same choices as the start screen.
            _ui.MakeButton("Players", g, GreyboxUi.Middle, new Vector2(-179f, 340f), half, "", 30, ButtonColor, CyclePlayers, out _onPlayersLabel);
            _ui.MakeButton("Pawns", g, GreyboxUi.Middle, new Vector2(179f, 340f), half, "", 30, ButtonColor, TogglePawns, out _onPawnsLabel);
            _ui.MakeButton("Mode", g, GreyboxUi.Middle, new Vector2(0f, 238f), size, "", 30, ButtonColor, CycleMode, out _onModeLabel);
            _ui.MakeButton("Bots", g, GreyboxUi.Middle, new Vector2(-179f, 136f), half, "", 30, ButtonColor, CycleBots, out _onBotsLabel);
            _ui.MakeButton("Tiles", g, GreyboxUi.Middle, new Vector2(179f, 136f), half, "", 30, ButtonColor, ToggleTiles, out _onTilesLabel);
            _ui.MakeButton("Create", g, GreyboxUi.Middle, new Vector2(0f, 14f), new Vector2(700f, 110f), "", 42, GoColor, OnlineCreate, out _onlineCreateLabel);

            _codeInput = MakeInput(g, new Vector2(-190f, -130f), new Vector2(320f, 104f), "", 5);
            _ui.MakeButton("Join", g, GreyboxUi.Middle, new Vector2(175f, -130f), new Vector2(350f, 104f), "", 38, ButtonColor, OnlineJoin, out _onlineJoinLabel);

            _onlineStatus = _ui.Label("Status", t, GreyboxUi.Middle, new Vector2(0f, -340f), new Vector2(980f, 280f), 34, TextAnchor.UpperCenter, Color.white);
            _onlineStartButton = _ui.MakeButton("Start", t, GreyboxUi.Middle, new Vector2(0f, -560f), new Vector2(700f, 130f), "", 52, GoColor, OnlineStart, out _onlineStartLabel);
            _ui.MakeButton("Back", t, GreyboxUi.Middle, new Vector2(0f, -710f), new Vector2(700f, 100f), "", 36, ButtonColor, CloseOnline, out _onlineBackLabel);
            Text dots;
            _ui.CircleButton("Advanced", t, GreyboxUi.BottomRight, new Vector2(-24f, 24f), 84f, "...", 30, new Color(1f, 1f, 1f, 0.12f), ToggleServerField, out dots);
            ShowServerField(Application.isEditor);

            _onlineStartButton.gameObject.SetActive(false);
            _onlinePanel.SetActive(false);
            BuildOnlineHud();
            StartCoroutine(FirstLaunchLesson());
        }

        // The very first time the game is opened it goes straight into "How to play". The player can skip it,
        // and it stays available from the start screen.
        private IEnumerator FirstLaunchLesson()
        {
            yield return null;
            yield return null;
            if (PlayerPrefs.GetInt("tutorial.seen", 0) == 1) yield break;
            if (_match != null || _tutorial || !_menuPanel.activeSelf || _onlinePanel.activeSelf || _settingsPanel.activeSelf) yield break;
            PlayerPrefs.SetInt("tutorial.seen", 1);
            PlayerPrefs.Save();
            StartTutorial();
        }

        // Turn timer, chat button, chat bubble and the phrase picker. Only shown during an online match.
        private void BuildOnlineHud()
        {
            var hud = _previous.transform.parent;
            _timerLabel = _ui.Label("Turn Timer", hud, GreyboxUi.Top, new Vector2(0f, -268f), new Vector2(600f, 40f), 30, TextAnchor.MiddleCenter, new Color(1f, 0.85f, 0.4f), true);
            _chatBubble = _ui.Label("Chat Bubble", hud, GreyboxUi.Top, new Vector2(0f, -318f), new Vector2(1000f, 56f), 40, TextAnchor.MiddleCenter, Color.white, true);
            _timerLabel.text = "";
            _chatBubble.text = "";

            // A round button stacked above the pause button, in the same corner and the same size.
            var button = _ui.CircleButton("Chat", hud, GreyboxUi.BottomLeft, new Vector2(24f, 154f), 110f, "", 26, new Color(0.12f, 0.42f, 0.62f), ToggleChatPanel, out _chatButtonLabel);
            _chatButton = button.gameObject;
            _chatButton.SetActive(false);

            var panel = _ui.Panel("Chat Panel", hud, GreyboxUi.Middle, new Vector2(0f, -250f), new Vector2(900f, 470f), new Color(0.03f, 0.04f, 0.08f, 0.96f));
            _chatPanel = panel.gameObject;
            for (int i = 0; i < ChatPhrases; i++)
            {
                int phrase = i;
                Text label;
                _ui.MakeButton("Phrase " + i, panel.transform, GreyboxUi.Middle, new Vector2(i % 2 == 0 ? -218f : 218f, 165f - (i / 2) * 110f), new Vector2(420f, 96f),
                    "", 32, ButtonColor, () => SendChat(phrase), out label);
                _chatPhraseLabels[i] = label;
            }
            _chatPanel.SetActive(false);
        }

        private readonly Text[] _chatPhraseLabels = new Text[ChatPhrases];

        private void ToggleChatPanel()
        {
            _chatPanel.transform.SetAsLastSibling();
            _chatPanel.SetActive(!_chatPanel.activeSelf);
        }

        private void SendChat(int phrase)
        {
            _chatPanel.SetActive(false);
            if (_net != null) _net.Send("{\"t\":\"chat\",\"phrase\":" + phrase + "}");
        }

        private void ShowChat(int seat, int phrase)
        {
            if (phrase < 0 || phrase >= ChatPhrases || seat < 0 || seat > 3) return;
            string who = _onlineSeatNames[seat] ?? PlayerName(seat);
            _chatBubble.text = Colored(seat, who + ": " + Loc.T("chat_" + phrase));
            _chatBubbleUntil = Time.unscaledTime + 3.5f;
            _audio.Play(Game.Presentation.Audio.Sfx.Tap);
        }

        // Called every frame of an online match: counts the turn clock down and clears an old chat line.
        private void TickOnlineHud()
        {
            if (_chatBubble.text.Length > 0 && Time.unscaledTime > _chatBubbleUntil) _chatBubble.text = "";

            var s = _match.State;
            bool humanTurn = s.Phase != TurnPhase.Finished && s.Phase != TurnPhase.AwaitingCheckpointRoll
                && (s.ActivePlayer == _onlineSeat || _onlineSeatNames[s.ActivePlayer] != null);
            int left = humanTurn ? Mathf.Max(0, Mathf.CeilToInt(_onlineDeadline - Time.unscaledTime)) : -1;
            if (left == _timerShown) return;
            _timerShown = left;
            _timerLabel.text = left < 0 ? "" : Loc.T("turn_timer", left);
        }

        private void SetOnlineHud(bool visible)
        {
            if (_chatButton == null) return;
            _chatButton.SetActive(visible);
            if (!visible)
            {
                _chatPanel.SetActive(false);
                _timerLabel.text = "";
                _chatBubble.text = "";
                _timerShown = -1;
            }
        }

        // Phones always start on the public server; an address typed for a test lasts until the app closes.
        // Only the editor remembers its address between runs.
        private static string StartingServer()
        {
            return Application.isEditor ? PlayerPrefs.GetString("online.server", DefaultServer) : DefaultServer;
        }

        private void ToggleServerField()
        {
            ShowServerField(!_serverInput.gameObject.activeSelf);
        }

        private void ShowServerField(bool visible)
        {
            _serverInput.gameObject.SetActive(visible);
            _onlineServerLabel.gameObject.SetActive(visible);
        }

        // In a room the set-up controls disappear and the room details take their place.
        private void ShowOnlineSetup(bool setup)
        {
            if (_onlineSetup == null) return;
            _onlineSetup.SetActive(setup);
            var rect = (RectTransform)_onlineStatus.transform;
            rect.anchoredPosition = new Vector2(0f, setup ? -340f : 150f);
            rect.sizeDelta = new Vector2(980f, setup ? 280f : 900f);
        }

        private string DescribeGame(int players, int pawns, int mode, bool tiles, int botLevel)
        {
            return Loc.T("players", players) + "  ·  " + Loc.T("pawns_short", pawns) + "\n"
                + Loc.T(mode == 0 ? "mode_classic" : mode == 1 ? "mode_ranked" : "mode_knockout") + "\n"
                + Loc.T(tiles ? "tiles_on" : "tiles_off") + "  ·  "
                + Loc.T("bots_short", Loc.T(botLevel == 0 ? "bots_easy" : botLevel == 2 ? "bots_hard" : "bots_normal"));
        }

        private InputField MakeInput(Transform parent, Vector2 position, Vector2 size, string initial, int limit)
        {
            var box = _ui.Box("Input", parent, GreyboxUi.Middle, position, size, new Color(1f, 1f, 1f, 0.14f));
            box.raycastTarget = true;
            var text = _ui.Label("Text", box.transform, GreyboxUi.Middle, Vector2.zero, size - new Vector2(40f, 16f), 36, TextAnchor.MiddleLeft, Color.white);
            text.supportRichText = false;
            var input = box.gameObject.AddComponent<InputField>();
            input.targetGraphic = box;
            input.textComponent = text;
            input.lineType = InputField.LineType.SingleLine;
            input.characterLimit = limit;
            input.text = initial;
            return input;
        }

        private void RefreshOnlineTexts()
        {
            if (_onlinePanel == null) return;
            _onlineMenuLabel.text = Loc.T("online");
            _onlineTitle.text = Loc.T("online_title");
            _onlineNameLabel.text = Loc.T("online_name");
            _onlineServerLabel.text = Loc.T("online_server");
            _onlineCreateLabel.text = Loc.T("online_create");
            _onlineJoinLabel.text = Loc.T("online_join");
            _onlineStartLabel.text = Loc.T("start");
            _onlineBackLabel.text = Loc.T(_room != null ? "online_leave" : "online_back");
            _chatButtonLabel.text = Loc.T("chat");
            for (int i = 0; i < ChatPhrases; i++) _chatPhraseLabels[i].text = Loc.T("chat_" + i);
            _onPlayersLabel.text = Loc.T("players", _menuPlayers);
            _onPawnsLabel.text = Loc.T("pawns_short", _menuPawns);
            _onModeLabel.text = Loc.T(_menuMode == 0 ? "mode_classic" : _menuMode == 1 ? "mode_ranked" : "mode_knockout");
            _onBotsLabel.text = Loc.T("bots_short", Loc.T(_menuBots == BotLevel.Easy ? "bots_easy" : _menuBots == BotLevel.Hard ? "bots_hard" : "bots_normal"));
            _onTilesLabel.text = Loc.T(_menuTiles ? "tiles_on" : "tiles_off");
        }

        private void OpenOnline()
        {
            _menuPanel.SetActive(false);
            _onlinePanel.transform.SetAsLastSibling();
            _onlinePanel.SetActive(true);
            ShowOnlineSetup(true);
            _onlineStatus.text = Loc.T("online_hint");
            RefreshOnlineTexts();
        }

        private void CloseOnline()
        {
            LeaveOnline();
            _onlinePanel.SetActive(false);
            _menuPanel.SetActive(true);
        }

        /// <summary>Leaves the room and drops the connection. Safe to call at any time.</summary>
        private void LeaveOnline()
        {
            if (_net != null)
            {
                _net.Send("{\"t\":\"leave\"}");
                _net.Close();
                _net = null;
            }
            if (_localSeatColors != null)
            {
                var mine = _localSeatColors;
                _localSeatColors = null;
                SetSeatColors(mine, false);
            }
            _room = null;
            _onlineMode = false;
            _onlineSeat = -1;
            SetOnlineHud(false);
            for (int i = 0; i < _onlineSeatNames.Length; i++) _onlineSeatNames[i] = null;
            if (_onlineStartButton != null) _onlineStartButton.gameObject.SetActive(false);
        }

        private void OnlineCreate()
        {
            // The room uses whatever is set on the start screen. Knockout online comes later: it plays as "every place".
            int mode = Mathf.Min(_menuMode, 1);
            string create = "{\"t\":\"create\",\"players\":" + _menuPlayers + ",\"pawns\":" + _menuPawns + ",\"mode\":" + mode
                + ",\"tiles\":" + (_menuTiles ? "true" : "false") + ",\"botLevel\":" + (int)_menuBots + "}";
            StartCoroutine(OnlineLobby(create));
        }

        private void OnlineJoin()
        {
            string code = NetClient.Clean(_codeInput.text).ToUpperInvariant();
            if (code.Length == 0) { _onlineStatus.text = Loc.T("online_need_code"); return; }
            StartCoroutine(OnlineLobby("{\"t\":\"join\",\"code\":\"" + code + "\"}"));
        }

        private void OnlineStart()
        {
            if (_net != null) _net.Send("{\"t\":\"start\"}");
        }

        // Connects if needed, sends the first request, then stays in the lobby until the match starts.
        private IEnumerator OnlineLobby(string firstRequest)
        {
            PlayerPrefs.SetString("online.name", _nameInput.text);
            PlayerPrefs.SetString("online.server", _serverInput.text);
            PlayerPrefs.Save();

            if (_net != null) { _net.Close(); _net = null; }
            _room = null;
            _onlineStatus.text = Loc.T("online_connecting");
            _net = new NetClient();
            _net.Connect(_serverInput.text.Trim(), _nameInput.text, PlayerPrefs.GetString("online.token", ""));

            // A free server sleeps when nobody is playing and takes about a minute to wake, so the first
            // connection keeps trying for a while and says so instead of giving up.
            const float WakeLimit = 100f;
            bool requested = false, welcomed = false;
            float waited = 0f, total = 0f;
            while (_onlinePanel.activeSelf && _net != null)
            {
                ServerMessage m;
                while (_net != null && _net.TryNext(out m))
                {
                    if (m.t == "welcome")
                    {
                        welcomed = true;
                        _onlineStatus.text = Loc.T("online_connecting");
                        PlayerPrefs.SetString("online.token", m.token);
                        PlayerPrefs.Save();
                        // The server may still hold a seat for this account in an older room. Creating or
                        // joining is a fresh start, so that seat is given up first; the request goes out once
                        // the server confirms ("left"), and anything about the old room is ignored until then.
                        _net.Send("{\"t\":\"leave\"}");
                    }
                    else if (m.t == "left" && !requested)
                    {
                        _room = null;
                        _net.Send(firstRequest);
                        requested = true;
                    }
                    else if (!requested) continue;
                    else if (m.t == "room")
                    {
                        ShowRoom(m);
#if UNITY_EDITOR
                        DevLog("ONLINE ROOM " + m.code + " seat " + m.you);
#endif
                    }
                    else if (m.t == "error") _onlineStatus.text = m.message;
                    else if (m.t == "state" && _room != null)
                    {
                        BeginOnlineMatch(m);
                        yield break;
                    }
                }
                if (_net == null) yield break;
                waited += Time.unscaledDeltaTime;
                total += Time.unscaledDeltaTime;
                if (!welcomed && total < WakeLimit && (_net.Failed || waited > 12f))
                {
                    if (total > 6f) _onlineStatus.text = Loc.T("online_waking");
                    _net.Close();
                    float pause = 0f;
                    while (pause < 2f && _onlinePanel.activeSelf) { pause += Time.unscaledDeltaTime; total += Time.unscaledDeltaTime; yield return null; }
                    if (!_onlinePanel.activeSelf) { _net = null; yield break; }
                    _net = new NetClient();
                    _net.Connect(_serverInput.text.Trim(), _nameInput.text, PlayerPrefs.GetString("online.token", ""));
                    waited = 0f;
                    continue;
                }
                if (_net.Failed)
                {
                    ShowOnlineSetup(true);
                    _room = null;
                    _onlineStartButton.gameObject.SetActive(false);
                    _onlineStatus.text = Loc.T("online_failed", _net.Error);
#if UNITY_EDITOR
                    DevLog("ONLINE FAILED " + _net.Error);
#endif
                    _net = null;
                    yield break;
                }
                if (!requested && waited > 12f)
                {
                    _onlineStatus.text = Loc.T("online_failed", "timeout");
                    _net.Close();
                    _net = null;
                    yield break;
                }
                yield return null;
            }
        }

        private void ShowRoom(ServerMessage m)
        {
            _room = m;
            _onlineSeat = m.you;
            var text = new System.Text.StringBuilder();
            ShowOnlineSetup(false);
            text.Append(Loc.T("online_room", m.code)).Append("\n\n");
            text.Append("<size=30>").Append(DescribeGame(m.options.players, m.options.pawns, m.options.mode, m.options.tiles, m.options.botLevel)).Append("</size>\n\n");
            for (int i = 0; i < m.seats.Length; i++)
            {
                var seat = m.seats[i];
                _onlineSeatNames[i] = seat.type == "Human" ? seat.name : null;
                string who = seat.type == "Human" ? seat.name + (i == m.you ? " *" : "") : "...";
                text.Append(Colored(i, PlayerName(i) + ": " + who)).Append("\n");
            }
            if (m.host != m.you) text.Append("\n").Append(Loc.T("online_wait_host"));
            _onlineStatus.text = text.ToString();
            _onlineStartButton.gameObject.SetActive(m.host == m.you && !m.started);
            RefreshOnlineTexts();
            if (_onlineMode) RefreshStatus();
            if (_onlineAuto && m.host == m.you && !m.started) OnlineStart();
        }

        // Editor test: creates a room on the server at the saved address and plays a whole match unattended.
        private void StartOnlineTest()
        {
            _onlineAuto = true;
            _menuPlayers = 3;
            _menuPawns = 2;
            _menuMode = 1;
            _menuTiles = true;
            OpenOnline();
            _nameInput.text = "Tester";
            _serverInput.text = DefaultServer;
            OnlineCreate();
        }

        private void BeginOnlineMatch(ServerMessage first)
        {
            var options = _room.options;
            var seats = new SeatKind[options.players];
            for (int i = 0; i < seats.Length; i++) seats[i] = i == _onlineSeat ? SeatKind.Human : SeatKind.Bot;

            // Online every phone must show the same colour for the same seat, so the personal choice is set
            // aside for the match and put back afterwards.
            if (_localSeatColors == null) _localSeatColors = (int[])SeatColor.Clone();
            SetSeatColors(new[] { 0, 1, 2, 3 }, false);
            _onlineMode = true;
            _onlineSent = false;
            _onlineStates = 0;
            _dropTested = false;
            _onlineDeadline = Time.unscaledTime + first.secondsLeft;
            SetOnlineHud(true);
            _onlineMatchMode = options.mode;
            _series = null;
            _tutorial = false;
            _lessonPanel.SetActive(false);
            _previous.gameObject.SetActive(true);
            _onlinePanel.SetActive(false);
            _scenarioState = GameStateCodec.Decode(first.state);
            BeginMatch(options.pawns, seats); // stops every coroutine and starts RunOnlineMatch
            StartCoroutine(OnlineHudLoop());
        }

        // Runs beside the match so the clock keeps counting while the player is deciding.
        private IEnumerator OnlineHudLoop()
        {
            while (_onlineMode && _match != null)
            {
                TickOnlineHud();
                yield return null;
            }
        }

        private int _onlineMatchMode;

        private IEnumerator RunOnlineMatch()
        {
            Say(Loc.T("starts", PlayerName(_match.State.ActivePlayer)));

            while (_onlineMode && _net != null)
            {
                ServerMessage m;
                if (_net.TryNext(out m))
                {
                    if (m.t == "room") { ShowRoom(m); continue; }
                    if (m.t == "chat") { ShowChat(m.seat, m.phrase); continue; }
                    if (m.t == "error") { Say(m.message); _onlineSent = false; continue; }
                    if (m.t != "state") continue;

                    var state = GameStateCodec.Decode(m.state);
                    var events = new List<GameEvent>();
                    string roller = null;
                    if (m.events != null)
                    {
                        foreach (var e in m.events)
                        {
                            GameEventType type;
                            if (!Enum.TryParse(e.type, out type)) continue;
                            events.Add(new GameEvent(type, e.player, e.pawn, e.from, e.to, e.value));
                            if (roller == null && type == GameEventType.DieRolled) roller = PlayerName(e.player);
                            if (roller == null && type == GameEventType.DuelRolled) roller = PlayerName(e.player);
                            if (roller == null && type == GameEventType.CheckpointRolled) roller = Loc.T("duel_cp");
                        }
                    }

                    _onlineSent = false;
                    ClearHighlights();
                    SetRollButton(false, "roll");
                    _match.Adopt(state);
                    _onlineDeadline = Time.unscaledTime + m.secondsLeft;
                    _onlineStates++;
                    if (events.Count > 0)
                    {
                        yield return ShowStep(StepResult.FromServer(state, events), roller ?? "");
                    }
                    else
                    {
                        // A state with no events is a catch-up after (re)joining: put everything where it now is.
                        yield return SyncPawns(0.3f);
                        RefreshShields();
                        UpdateTileOccupancy();
                        ApplyTileVisuals();
                    }
                    RefreshStatus();
#if UNITY_EDITOR
                    if (_onlineAuto && !_dropTested && _onlineStates == 15)
                    {
                        _dropTested = true;
                        DevLog("ONLINE TEST dropping the connection on purpose");
                        _net.Close();
                    }
#endif

                    if (state.Phase == TurnPhase.Finished)
                    {
                        ShowGameOver();
                        yield break;
                    }
                    continue;
                }

                if (_net.Failed)
                {
                    // The server keeps the seat. Try to get back in before giving up.
                    bool back = false;
                    ClearHighlights();
                    SetRollButton(false, "roll");
                    for (int attempt = 0; attempt < 8 && !back; attempt++)
                    {
                        Say(Loc.T("online_reconnecting"));
                        var fresh = new NetClient();
                        fresh.Connect(PlayerPrefs.GetString("online.server", DefaultServer).Trim(), PlayerPrefs.GetString("online.name", ""), PlayerPrefs.GetString("online.token", ""));
                        float waited = 0f;
                        while (waited < 5f && !fresh.Connected && !fresh.Failed) { waited += Time.unscaledDeltaTime; yield return null; }
                        if (fresh.Connected) { _net = fresh; back = true; }
                        else { fresh.Close(); yield return new WaitForSecondsRealtime(2f); }
                    }
                    if (!back)
                    {
                        Say(Loc.T("online_lost"));
                        yield return new WaitForSecondsRealtime(2.5f);
                        LeaveOnline();
                        ShowMenu();
                        yield break;
                    }
                    _onlineSent = false;
#if UNITY_EDITOR
                    DevLog("ONLINE RECONNECTED");
#endif
                    continue;
                }

                // Nothing waiting from the server: if it is this player's turn, ask them.
                var s = _match.State;
                if (!_onlineSent && s.ActivePlayer == _onlineSeat)
                {
                    string name = PlayerName(_onlineSeat);
                    if (s.Phase == TurnPhase.AwaitingRoll || s.Phase == TurnPhase.AwaitingDuelRoll)
                    {
                        Say(Loc.T("tap_roll", name));
                        yield return WaitForRoll(!_onlineAuto, "roll");
                        if (_waitInterrupted) continue;
                        _net.Send("{\"t\":\"roll\"}");
                        _onlineSent = true;
                    }
                    else if (s.Phase == TurnPhase.AwaitingAction || s.Phase == TurnPhase.AwaitingSwapChoice)
                    {
                        var legal = _match.LegalActions();
                        if (legal.Count > 0)
                        {
                            GameAction chosen;
                            if (_onlineAuto || IsSingleChoice(legal))
                            {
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
                                if (_waitInterrupted) { ClearHighlights(); continue; }
                                chosen = _choice;
                            }
                            ClearHighlights();
                            _net.Send("{\"t\":\"act\",\"pawn\":" + chosen.Pawn + ",\"to\":" + chosen.To + "}");
                            _onlineSent = true;
                        }
                    }
                }
                yield return null;
            }
        }
    }
}
