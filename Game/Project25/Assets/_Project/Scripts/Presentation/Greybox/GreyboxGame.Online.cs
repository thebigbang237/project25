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
        // The automated online test in the editor uses the same public server.
        private const string DefaultServer = "wss://play.swiftconverts.com/ws";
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
        private Text _onlineTitle, _onlineStatus, _onlineNameLabel, _onlineServerLabel, _onlineCreateLabel, _onlineJoinLabel, _onlineStartLabel, _onlineBackLabel, _onlineMenuLabel, _onlineJoinHeader, _onlineCreateHeader, _namePlaceholder, _codePlaceholder;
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

            _onlineNameLabel = _ui.Label("Name Label", g, GreyboxUi.Middle, new Vector2(0f, 686f), new Vector2(700f, 36f), 26, TextAnchor.MiddleLeft, faint);
            _nameInput = MakeInput(g, new Vector2(0f, 620f), size, PlayerPrefs.GetString("online.name", ""), 16, out _namePlaceholder);

            // Two cards: joining a friend's room comes first, because most players arrive with a code.
            var card = new Color(1f, 1f, 1f, 0.07f);
            var accent = new Color(0.12f, 0.42f, 0.62f);
            _ui.Panel("Join Card", g, GreyboxUi.Middle, new Vector2(0f, 440f), new Vector2(780f, 236f), card).raycastTarget = false;
            _onlineJoinHeader = _ui.Label("Join Header", g, GreyboxUi.Middle, new Vector2(0f, 522f), new Vector2(700f, 40f), 28, TextAnchor.MiddleLeft, Theme.Rim, true);
            _codeInput = MakeInput(g, new Vector2(-190f, 420f), new Vector2(320f, 104f), "", 5, out _codePlaceholder);
            _codeInput.textComponent.alignment = TextAnchor.MiddleCenter;
            _codeInput.textComponent.font = _ui.BoldFont;
            _codeInput.textComponent.fontSize = 44;
            _codePlaceholder.alignment = TextAnchor.MiddleCenter;
            _codeInput.onValueChanged.AddListener(v => { string u = v.ToUpperInvariant(); if (u != v) _codeInput.text = u; });
            _ui.MakeButton("Join", g, GreyboxUi.Middle, new Vector2(175f, 420f), new Vector2(350f, 104f), "", 38, accent, OnlineJoin, out _onlineJoinLabel);

            // The host sets up the game here: the same choices as the start screen.
            _ui.Panel("Create Card", g, GreyboxUi.Middle, new Vector2(0f, 22f), new Vector2(780f, 560f), card).raycastTarget = false;
            _onlineCreateHeader = _ui.Label("Create Header", g, GreyboxUi.Middle, new Vector2(0f, 264f), new Vector2(700f, 40f), 28, TextAnchor.MiddleLeft, Theme.Rim, true);
            _ui.MakeButton("Players", g, GreyboxUi.Middle, new Vector2(-179f, 176f), half, "", 30, ButtonColor, CyclePlayers, out _onPlayersLabel);
            _ui.MakeButton("Pawns", g, GreyboxUi.Middle, new Vector2(179f, 176f), half, "", 30, ButtonColor, TogglePawns, out _onPawnsLabel);
            _ui.MakeButton("Mode", g, GreyboxUi.Middle, new Vector2(0f, 74f), size, "", 30, ButtonColor, CycleMode, out _onModeLabel);
            _ui.MakeButton("Bots", g, GreyboxUi.Middle, new Vector2(-179f, -28f), half, "", 30, ButtonColor, CycleBots, out _onBotsLabel);
            _ui.MakeButton("Tiles", g, GreyboxUi.Middle, new Vector2(179f, -28f), half, "", 30, ButtonColor, ToggleTiles, out _onTilesLabel);
            _ui.MakeButton("Create", g, GreyboxUi.Middle, new Vector2(0f, -160f), new Vector2(700f, 116f), "", 42, GoColor, OnlineCreate, out _onlineCreateLabel);

            // Only for tests against a PC: hidden unless the small "..." button is pressed.
            _onlineServerLabel = _ui.Label("Server Label", g, GreyboxUi.Middle, new Vector2(0f, -520f), new Vector2(700f, 36f), 24, TextAnchor.MiddleLeft, faint);
            Text unusedPlaceholder;
            _serverInput = MakeInput(g, new Vector2(0f, -586f), new Vector2(700f, 84f), StartingServer(), 120, out unusedPlaceholder);
            _serverInput.textComponent.fontSize = 28;

            _onlineStatus = _ui.Label("Status", t, GreyboxUi.Middle, new Vector2(0f, -390f), new Vector2(980f, 170f), 32, TextAnchor.UpperCenter, Color.white);
            _onlineStartButton = _ui.MakeButton("Start", t, GreyboxUi.Middle, new Vector2(0f, -560f), new Vector2(700f, 130f), "", 52, GoColor, OnlineStart, out _onlineStartLabel);
            _ui.MakeButton("Back", t, GreyboxUi.Middle, new Vector2(0f, -710f), new Vector2(700f, 100f), "", 36, ButtonColor, CloseOnline, out _onlineBackLabel);
            BuildLobby(t);
            Text dots;
            _advancedButton = _ui.CircleButton("Advanced", t, GreyboxUi.BottomRight, new Vector2(-24f, 24f), 84f, "...", 30, new Color(1f, 1f, 1f, 0.12f), ToggleServerField, out dots);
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

            // A low sheet just above the bottom buttons, so the board stays visible while choosing a phrase.
            var panel = _ui.Panel("Chat Panel", hud, GreyboxUi.Bottom, new Vector2(0f, 284f), new Vector2(1048f, 212f), new Color(0.03f, 0.04f, 0.08f, 0.94f));
            _chatPanel = panel.gameObject;
            var phrases = Group("Phrases", panel.transform);
            var emoji = Group("Emoji", panel.transform);
            _chatPhraseGroup = phrases.gameObject;
            _chatEmojiGroup = emoji.gameObject;
            for (int i = 0; i < ChatPhrases; i++)
            {
                int phrase = i;
                var at = new Vector2((i % 4 - 1.5f) * 256f, i < 4 ? 48f : -48f);
                Text label;
                _ui.MakeButton("Phrase " + i, phrases, GreyboxUi.Middle, at, new Vector2(246f, 84f), "", 24, ButtonColor, () => SendChat(phrase), out label);
                label.resizeTextForBestFit = true;
                label.resizeTextMinSize = 14;
                label.resizeTextMaxSize = 24;
                _chatPhraseLabels[i] = label;

                Text none;
                var face = _ui.MakeButton("Emoji " + i, emoji, GreyboxUi.Middle, at, new Vector2(246f, 84f), "", 24, ButtonColor, () => SendChat(ChatPhrases + phrase), out none);
                var picture = _ui.Box("Picture", face.transform, GreyboxUi.Middle, Vector2.zero, new Vector2(68f, 68f), Color.white);
                picture.sprite = EmojiSprite(i);
                picture.raycastTarget = false;
            }

            // A tab on top of the sheet switches between ready-made phrases and emoji; the choice is remembered.
            var tab = _ui.MakeButton("Chat Mode", panel.transform, GreyboxUi.Middle, new Vector2(434f, 146f), new Vector2(180f, 72f), "", 30, new Color(0.12f, 0.42f, 0.62f), ToggleChatMode, out _chatModeLabel);
            _chatModePicture = _ui.Box("Picture", tab.transform, GreyboxUi.Middle, Vector2.zero, new Vector2(52f, 52f), Color.white);
            _chatModePicture.sprite = EmojiSprite(0);
            _chatModePicture.raycastTarget = false;
            _chatEmojiMode = PlayerPrefs.GetInt("chat.emoji", 0) == 1;
            ApplyChatMode();

            // Shown when the server has been playing this player's seat after missed turns: one press gives it back.
            _takeBackButton = _ui.MakeButton("Take Back", hud, GreyboxUi.Bottom, new Vector2(0f, 300f), new Vector2(820f, 150f), "", 46, GoColor, TakeBackSeat, out _takeBackLabel).gameObject;
            _takeBackLabel.resizeTextForBestFit = true;
            _takeBackLabel.resizeTextMinSize = 26;
            _takeBackLabel.resizeTextMaxSize = 46;
            _takeBackButton.SetActive(false);

            _chatEmojiShown = _ui.Box("Chat Emoji", hud, GreyboxUi.Top, new Vector2(0f, -400f), new Vector2(110f, 110f), Color.white);
            _chatEmojiShown.raycastTarget = false;
            _chatEmojiShown.gameObject.SetActive(false);
            _chatPanel.SetActive(false);
        }

        private readonly Text[] _chatPhraseLabels = new Text[ChatPhrases];

        private GameObject _chatPhraseGroup, _chatEmojiGroup;
        private Text _chatModeLabel;
        private Image _chatModePicture, _chatEmojiShown;
        private bool _chatEmojiMode;
        private readonly Sprite[] _emojiSprites = new Sprite[ChatPhrases];

        private static Transform Group(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            return go.transform;
        }

        // Emoji pictures are Noto Emoji (Apache 2.0), kept in Resources/Emoji.
        private Sprite EmojiSprite(int index)
        {
            if (_emojiSprites[index] == null)
            {
                var texture = Resources.Load<Texture2D>("Emoji/emoji_" + index);
                if (texture != null) _emojiSprites[index] = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, 0.5f));
            }
            return _emojiSprites[index];
        }

        private void ToggleChatMode()
        {
            _chatEmojiMode = !_chatEmojiMode;
            PlayerPrefs.SetInt("chat.emoji", _chatEmojiMode ? 1 : 0);
            ApplyChatMode();
        }

        // The tab shows what a press switches to: a face while phrases are listed, "Abc" while emoji are.
        private void ApplyChatMode()
        {
            _chatPhraseGroup.SetActive(!_chatEmojiMode);
            _chatEmojiGroup.SetActive(_chatEmojiMode);
            _chatModeLabel.text = _chatEmojiMode ? "Abc" : "";
            _chatModePicture.gameObject.SetActive(!_chatEmojiMode);
        }

        private GameObject _takeBackButton;
        private Text _takeBackLabel;

        private void TakeBackSeat()
        {
            _takeBackButton.SetActive(false);
            if (_net != null) _net.Send("{\"t\":\"back\"}");
        }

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
            if (phrase < 0 || phrase >= ChatPhrases * 2 || seat < 0 || seat > 3) return;
            string who = _onlineSeatNames[seat] ?? PlayerName(seat);
            bool picture = phrase >= ChatPhrases;
            _chatBubble.text = Colored(seat, picture ? who : who + ": " + Loc.T("chat_" + phrase));
            _chatEmojiShown.gameObject.SetActive(picture);
            if (picture) _chatEmojiShown.sprite = EmojiSprite(phrase - ChatPhrases);
            _chatBubbleUntil = Time.unscaledTime + 3.5f;
            _audio.Play(Game.Presentation.Audio.Sfx.Tap);
        }

        // Called every frame of an online match: counts the turn clock down and clears an old chat line.
        private void TickOnlineHud()
        {
            if (_chatBubble.text.Length > 0 && Time.unscaledTime > _chatBubbleUntil)
            {
                _chatBubble.text = "";
                _chatEmojiShown.gameObject.SetActive(false);
            }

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
                _takeBackButton.SetActive(false);
                _timerLabel.text = "";
                _chatBubble.text = "";
                _chatEmojiShown.gameObject.SetActive(false);
                _timerShown = -1;
            }
        }

        // Phones always start on the public server; an address typed for a test lasts until the app closes.
        // Only the editor remembers its address between runs.
        private static string StartingServer()
        {
            return Application.isEditor ? PlayerPrefs.GetString("online.server", DefaultServer) : DefaultServer;
        }

        // The waiting room: a card with the room code in large letters, the game's settings and who has joined.
        private bool _lobbyShot;
        private GameObject _lobby;
        private Text _lobbyCodeCaption, _lobbyCode, _lobbyShare, _lobbySummary, _lobbyWait;
        private readonly GameObject[] _lobbyRows = new GameObject[4];
        private readonly Image[] _lobbyDots = new Image[4];
        private readonly Text[] _lobbyNames = new Text[4];

        private void BuildLobby(Transform parent)
        {
            var card = _ui.Panel("Lobby", parent, GreyboxUi.Middle, new Vector2(0f, 140f), new Vector2(820f, 1060f), new Color(1f, 1f, 1f, 0.07f));
            card.raycastTarget = false;
            _lobby = card.gameObject;
            var c = card.transform;
            var faint = new Color(1f, 1f, 1f, 0.7f);
            _lobbyCodeCaption = _ui.Label("Code Caption", c, GreyboxUi.Middle, new Vector2(0f, 468f), new Vector2(760f, 40f), 30, TextAnchor.MiddleCenter, faint);
            var plate = _ui.Panel("Code Plate", c, GreyboxUi.Middle, new Vector2(0f, 360f), new Vector2(560f, 160f), new Color(0.97f, 0.95f, 0.90f));
            plate.raycastTarget = true;
            var copy = plate.gameObject.AddComponent<Button>();
            copy.targetGraphic = plate;
            copy.onClick.AddListener(CopyRoomCode);
            _lobbyCode = _ui.Label("Code", plate.transform, GreyboxUi.Middle, Vector2.zero, new Vector2(540f, 150f), 112, TextAnchor.MiddleCenter, new Color(0.10f, 0.11f, 0.20f), true);
            _lobbyShare = _ui.Label("Share", c, GreyboxUi.Middle, new Vector2(0f, 248f), new Vector2(760f, 40f), 28, TextAnchor.MiddleCenter, Theme.Rim);
            _lobbyShare.resizeTextForBestFit = true;
            _lobbyShare.resizeTextMinSize = 18;
            _lobbyShare.resizeTextMaxSize = 28;
            _lobbySummary = _ui.Label("Summary", c, GreyboxUi.Middle, new Vector2(0f, 140f), new Vector2(760f, 130f), 28, TextAnchor.MiddleCenter, faint);
            for (int i = 0; i < 4; i++)
            {
                var row = _ui.Panel("Seat " + i, c, GreyboxUi.Middle, new Vector2(0f, 10f - i * 100f), new Vector2(700f, 88f), new Color(1f, 1f, 1f, 0.08f));
                row.raycastTarget = false;
                _lobbyRows[i] = row.gameObject;
                _lobbyDots[i] = _ui.Box("Dot", row.transform, GreyboxUi.Middle, new Vector2(-298f, 0f), new Vector2(50f, 50f), Color.white);
                _lobbyDots[i].sprite = _ui.Circle;
                _lobbyDots[i].raycastTarget = false;
                _lobbyNames[i] = _ui.Label("Name", row.transform, GreyboxUi.Middle, new Vector2(34f, 0f), new Vector2(560f, 70f), 34, TextAnchor.MiddleLeft, Color.white, true);
            }
            _lobbyWait = _ui.Label("Wait", c, GreyboxUi.Middle, new Vector2(0f, -456f), new Vector2(760f, 44f), 30, TextAnchor.MiddleCenter, faint);
            _lobby.SetActive(false);
        }

        // A tap (or a long press) on the code puts it on the phone's clipboard, ready to paste in a message.
        private void CopyRoomCode()
        {
            if (_room == null || string.IsNullOrEmpty(_room.code)) return;
            GUIUtility.systemCopyBuffer = _room.code;
            _audio.Play(Game.Presentation.Audio.Sfx.Tap);
            _lobbyShare.text = Loc.T("lobby_copied");
            _lobbyCopiedUntil = Time.unscaledTime + 2f;
        }

        private float _lobbyCopiedUntil;
        private Button _advancedButton;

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
            if (setup && _lobby != null) _lobby.SetActive(false);
            if (_advancedButton != null) _advancedButton.gameObject.SetActive(setup);
            var rect = (RectTransform)_onlineStatus.transform;
            rect.anchoredPosition = new Vector2(0f, setup ? -390f : -440f);
            rect.sizeDelta = new Vector2(980f, setup ? 170f : 70f);
        }

        private string DescribeGame(int players, int pawns, int mode, bool tiles, int botLevel)
        {
            return Loc.T("players", players) + "  ·  " + Loc.T("pawns_short", pawns) + "\n"
                + Loc.T(mode == 0 ? "mode_classic" : mode == 1 ? "mode_ranked" : "mode_knockout") + "\n"
                + Loc.T(tiles ? "tiles_on" : "tiles_off") + "  ·  "
                + Loc.T("bots_short", Loc.T(botLevel == 0 ? "bots_easy" : botLevel == 2 ? "bots_hard" : "bots_normal"));
        }

        // A light, rounded field with dark text and a faint hint shown while it is empty.
        private InputField MakeInput(Transform parent, Vector2 position, Vector2 size, string initial, int limit, out Text placeholder)
        {
            var box = _ui.Panel("Input", parent, GreyboxUi.Middle, position, size, new Color(0.97f, 0.95f, 0.90f));
            box.raycastTarget = true;
            var ink = new Color(0.10f, 0.11f, 0.20f);
            var inner = size - new Vector2(48f, 12f);
            placeholder = _ui.Label("Placeholder", box.transform, GreyboxUi.Middle, Vector2.zero, inner, 32, TextAnchor.MiddleLeft, new Color(ink.r, ink.g, ink.b, 0.42f));
            var text = _ui.Label("Text", box.transform, GreyboxUi.Middle, Vector2.zero, inner, 36, TextAnchor.MiddleLeft, ink);
            text.supportRichText = false;
            var input = box.gameObject.AddComponent<InputField>();
            input.targetGraphic = box;
            input.textComponent = text;
            input.placeholder = placeholder;
            input.lineType = InputField.LineType.SingleLine;
            input.characterLimit = limit;
            input.selectionColor = new Color(0.95f, 0.70f, 0.20f, 0.45f);
            input.caretColor = ink;
            input.customCaretColor = true;
            input.text = initial;
            return input;
        }

        private void RefreshOnlineTexts()
        {
            if (_onlinePanel == null) return;
            RefreshHome();
            _lobbyCodeCaption.text = Loc.T("lobby_code");
            _lobbyShare.text = Loc.T("lobby_share");
            _onlineTitle.text = Loc.T("online_title");
            _onlineNameLabel.text = Loc.T("online_name");
            _onlineServerLabel.text = Loc.T("online_server");
            _onlineJoinHeader.text = Loc.T("online_join_header");
            _onlineCreateHeader.text = Loc.T("online_create_header");
            _namePlaceholder.text = Loc.T("online_name_hint");
            _codePlaceholder.text = Loc.T("online_code_hint");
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
            _onlineStatus.text = "";
            RefreshOnlineTexts();
            if (PlayerPrefs.GetInt("online.active", 0) == 1 && _net == null)
            {
                // An online game may still be running from before the app was closed: try to get back into it.
                _onlineSetup.SetActive(false);
                StartLobby((null));
            }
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
            PlayerPrefs.SetInt("online.active", 0);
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
            StartLobby((create));
        }

        private void OnlineJoin()
        {
            string code = NetClient.Clean(_codeInput.text).ToUpperInvariant();
            if (code.Length == 0) { _onlineStatus.text = Loc.T("online_need_code"); return; }
            StartLobby(("{\"t\":\"join\",\"code\":\"" + code + "\"}"));
        }

        private void OnlineStart()
        {
            if (_net != null) _net.Send("{\"t\":\"start\"}");
        }

        // Only one lobby conversation runs at a time: a new request replaces the one in progress.
        private Coroutine _lobbyRoutine;

        private void StartLobby(string firstRequest)
        {
            if (_lobbyRoutine != null) StopCoroutine(_lobbyRoutine);
            _lobbyRoutine = StartCoroutine(OnlineLobby(firstRequest));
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
            bool resume = firstRequest == null;
            bool requested = false, welcomed = false;
            float waited = 0f, total = 0f, sinceWelcome = 0f;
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
                        if (resume) requested = true; // keep the seat: the server sends the room and the position next
                        else _net.Send("{\"t\":\"leave\"}");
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
                        if (_onlineAuto && !_lobbyShot) { _lobbyShot = true; bool was = _devShots; _devShots = true; yield return Shot("m4-lobby"); _devShots = was; }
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
                if (resume && welcomed && _room == null)
                {
                    sinceWelcome += Time.unscaledDeltaTime;
                    if (sinceWelcome > 4f)
                    {
                        // The server no longer has that game (it ended, or the server restarted).
                        PlayerPrefs.SetInt("online.active", 0);
                        PlayerPrefs.Save();
                        _net.Close();
                        _net = null;
                        ShowOnlineSetup(true);
                        _onlineStatus.text = Loc.T("online_gone");
                        RefreshHome();
                        yield break;
                    }
                }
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
                    ShowOnlineSetup(true);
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
            ShowOnlineSetup(false);
            _lobby.SetActive(true);
            _lobbyCode.text = m.code;
            _lobbySummary.text = DescribeGame(m.options.players, m.options.pawns, m.options.mode, m.options.tiles, m.options.botLevel);
            for (int i = 0; i < 4; i++)
            {
                bool used = i < m.seats.Length;
                _lobbyRows[i].SetActive(used);
                if (!used) continue;
                var seat = m.seats[i];
                bool person = seat.type == "Human";
                _onlineSeatNames[i] = person ? seat.name : null;
                // Online every phone shows the same colour for the same seat, whatever was chosen for local games.
                _lobbyDots[i].color = Theme.Players[i];
                _lobbyNames[i].text = person ? seat.name + (i == m.you ? "  " + Loc.T("lobby_you") : "") : Loc.T("lobby_open");
                _lobbyNames[i].color = person ? Color.white : new Color(1f, 1f, 1f, 0.45f);
            }
            _lobbyWait.text = m.host != m.you ? Loc.T("online_wait_host") : "";
            bool playedForMe = _onlineMode && m.started && m.you >= 0 && m.you < m.seats.Length && m.seats[m.you].takenOver;
            _takeBackLabel.text = Loc.T("online_take_back");
            if (playedForMe) _takeBackButton.transform.SetAsLastSibling();
            _takeBackButton.SetActive(playedForMe);
            _onlineStatus.text = "";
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
            PlayerPrefs.SetInt("online.active", 1);
            PlayerPrefs.Save();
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
                        PlayerPrefs.SetInt("online.active", 1); // the game may still be running: offer a way back
                        PlayerPrefs.Save();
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
