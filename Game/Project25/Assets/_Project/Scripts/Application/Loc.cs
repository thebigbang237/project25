using System.Collections.Generic;

namespace Game.App
{
    /// <summary>
    /// All player-facing text, in English and French. Code refers to keys only, so wording and new
    /// languages never touch game code. Will move to Unity's Localization package when the string
    /// count and the number of languages justify it.
    /// </summary>
    public static class Loc
    {
        public const int English = 0;
        public const int French = 1;

        public static int Language = English;

        public static string LanguageName { get { return Language == French ? "Français" : "English"; } }

        public static void ToggleLanguage()
        {
            Language = Language == English ? French : English;
        }

        public static string T(string key, params object[] args)
        {
            string[] entry;
            if (!Table.TryGetValue(key, out entry)) return "[" + key + "]";
            string text = entry[Language < entry.Length ? Language : 0];
            return args == null || args.Length == 0 ? text : string.Format(text, args);
        }

        private static readonly Dictionary<string, string[]> Table = new Dictionary<string, string[]>
        {
            // Players
            { "player0", new[] { "Red", "Rouge" } },
            { "player1", new[] { "Blue", "Bleu" } },
            { "player2", new[] { "Green", "Vert" } },
            { "player3", new[] { "Purple", "Violet" } },
            { "bot", new[] { "BOT", "ROBOT" } },
            { "status", new[] { "home {0} · out {1} · done {2}", "base {0} · jeu {1} · fini {2}" } },

            // Buttons
            { "roll", new[] { "ROLL", "LANCER" } },
            { "duel_roll", new[] { "DUEL\nROLL", "LANCER\nDUEL" } },
            { "menu", new[] { "Menu", "Menu" } },
            { "start", new[] { "START", "C'EST PARTI" } },
            { "new_game", new[] { "NEW GAME", "NOUVELLE PARTIE" } },

            // Turn flow
            { "starts", new[] { "{0} starts", "{0} commence" } },
            { "tap_roll", new[] { "{0}: tap ROLL", "{0} : touchez LANCER" } },
            { "is_rolling", new[] { "{0} is rolling", "{0} lance le dé" } },
            { "choose", new[] { "{0} rolled {1}: choose a pawn", "{0} a fait {1} : choisissez un pion" } },
            { "no_move", new[] { "{0} has no legal move with {1}", "{0} ne peut pas jouer avec {1}" } },
            { "deploy", new[] { "{0} brings a pawn out", "{0} sort un pion" } },
            { "gate_jump", new[] { "{0} jumps over the tower at the gate", "{0} saute par-dessus la tour à l'entrée" } },
            { "gate_wait", new[] { "Space 1 is blocked by a tower. {0} waits: another 6 jumps over it", "La case 1 est bloquée par une tour. {0} attend : un autre 6 permet de sauter" } },
            { "capture", new[] { "{0} sends {1}'s pawn home", "{0} renvoie un pion de {1} à la maison" } },
            { "tower", new[] { "{0} has a tower of {1} on space {2}", "{0} a une tour de {1} sur la case {2}" } },
            { "six_again", new[] { "Six: {0} rolls again", "Six : {0} relance" } },
            { "wins", new[] { "{0} wins the match", "{0} gagne la partie" } },
            { "rolled", new[] { "{0} rolled {1}", "{0} a fait {1}" } },
            { "rejected", new[] { "Move rejected: {0}", "Coup refusé : {0}" } },

            // Checkpoint duel
            { "reach_cp", new[] { "{0} reaches the checkpoint", "{0} arrive au checkpoint" } },
            { "cp_first", new[] { "The checkpoint rolls first", "Le checkpoint lance en premier" } },
            { "must_beat", new[] { "{0} must roll more than {1}", "{0} doit faire plus que {1}" } },
            { "tie", new[] { "Tie on {0}: {1} rolls again", "Égalité sur {0} : {1} relance" } },
            { "duel_won", new[] { "{0} passes the checkpoint", "{0} passe le checkpoint" } },
            { "duel_lost", new[] { "{0} loses the duel", "{0} perd le duel" } },
            { "back_to", new[] { "{0} goes back to space {1}", "{0} recule à la case {1}" } },
            { "back_home", new[] { "{0} goes back home", "{0} retourne à la maison" } },
            { "duel_title", new[] { "CHECKPOINT", "CHECKPOINT" } },
            { "duel_cp", new[] { "Checkpoint", "Checkpoint" } },
            { "duel_need", new[] { "Roll more than {0}", "Faites plus que {0}" } },
            { "duel_wait", new[] { "The checkpoint is rolling...", "Le checkpoint lance..." } },
            { "duel_tie", new[] { "TIE - roll again", "ÉGALITÉ - relancez" } },
            { "duel_pass", new[] { "PASSED!", "PASSÉ !" } },
            { "duel_fail", new[] { "BACK {0} SPACES", "RECULE DE {0} CASES" } },

            // Why a pawn cannot move
            { "block_deploy", new[] { "That pawn needs a 6 to leave home", "Ce pion a besoin d'un 6 pour sortir" } },
            { "block_entry", new[] { "Space 1 is blocked by a tower", "La case 1 est bloquée par une tour" } },
            { "block_overshoot", new[] { "That pawn needs the exact number to reach 25", "Ce pion doit faire le nombre exact pour atteindre 25" } },
            { "block_cross", new[] { "A tower is in the way: only a 6 can pass it", "Une tour bloque le passage : seul un 6 peut la franchir" } },
            { "block_land", new[] { "You cannot land on a tower", "On ne peut pas s'arrêter sur une tour" } },
            { "block_done", new[] { "That pawn has already finished", "Ce pion est déjà arrivé" } },
            { "block_other", new[] { "That pawn cannot move", "Ce pion ne peut pas bouger" } },

            // Menu
            { "subtitle", new[] { "Race your pawns to 25", "Menez vos pions jusqu'à 25" } },
            { "language", new[] { "Language: {0}", "Langue : {0}" } },
            { "players", new[] { "Players: {0}", "Joueurs : {0}" } },
            { "seat_human", new[] { "{0}: Human", "{0} : Humain" } },
            { "seat_bot", new[] { "{0}: Computer", "{0} : Ordinateur" } },
            { "seat_out", new[] { "{0}: not playing", "{0} : ne joue pas" } },
            { "stats_rolls", new[] { "Rolls: {0}", "Lancers : {0}" } },
            { "set_vibration", new[] { "Vibration: {0}", "Vibrations : {0}" } },
            { "set_theme", new[] { "Board: {0}", "Plateau : {0}" } },
            { "theme_0", new[] { "Classic", "Classique" } },
            { "theme_1", new[] { "Savanna", "Savane" } },
            { "theme_2", new[] { "Night", "Nuit" } },
            { "only_move", new[] { "{0}: only one move possible", "{0} : un seul coup possible" } },
            { "only_swap", new[] { "{0} must swap: only one pawn to swap with", "{0} doit échanger : un seul pion possible" } },
            { "choose_swap", new[] { "{0}: tap the pawn to swap with", "{0} : touchez le pion à échanger" } },
            { "pawns_short", new[] { "Pawns: {0}", "Pions : {0}" } },
            { "turn_timer", new[] { "{0} s", "{0} s" } },
            { "online_reconnecting", new[] { "Connection lost. Reconnecting...", "Connexion perdue. Reconnexion..." } },
            { "chat", new[] { "CHAT", "CHAT" } },
            { "chat_0", new[] { "Good luck!", "Bonne chance !" } },
            { "chat_1", new[] { "Nice move!", "Bien joué !" } },
            { "chat_2", new[] { "Ouch!", "Aïe !" } },
            { "chat_3", new[] { "Hurry up!", "Dépêche-toi !" } },
            { "chat_4", new[] { "Hahaha!", "Hahaha !" } },
            { "chat_5", new[] { "I'm coming for you", "J'arrive pour toi" } },
            { "chat_6", new[] { "Noooo!", "Nooon !" } },
            { "chat_7", new[] { "Good game", "Belle partie" } },
            { "play", new[] { "PLAY", "JOUER" } },
            { "setup_title", new[] { "New game", "Nouvelle partie" } },
            { "online", new[] { "ONLINE", "EN LIGNE" } },
            { "online_title", new[] { "Play online", "Jouer en ligne" } },
            { "online_name", new[] { "Your name", "Votre nom" } },
            { "online_server", new[] { "Server address", "Adresse du serveur" } },
            { "online_join_header", new[] { "Join a friend's game", "Rejoindre la partie d'un ami" } },
            { "online_create_header", new[] { "Or start your own", "Ou lancez la vôtre" } },
            { "online_name_hint", new[] { "How others will see you", "Comment les autres vous verront" } },
            { "online_code_hint", new[] { "CODE", "CODE" } },
            { "continue", new[] { "CONTINUE GAME", "REPRENDRE LA PARTIE" } },
            { "online_return", new[] { "BACK TO ONLINE GAME", "RETOUR À LA PARTIE EN LIGNE" } },
            { "online_gone", new[] { "That game is over.", "Cette partie est terminée." } },
            { "lobby_code", new[] { "Room code", "Code de la salle" } },
            { "lobby_share", new[] { "Tap the code to copy it, then send it to your friends", "Touchez le code pour le copier, puis envoyez-le à vos amis" } },
            { "lobby_copied", new[] { "Code copied", "Code copié" } },
            { "lobby_open", new[] { "Open seat", "Place libre" } },
            { "lobby_you", new[] { "(you)", "(vous)" } },
            { "online_take_back", new[] { "I'M BACK - LET ME PLAY", "JE SUIS LÀ - JE REPRENDS LA MAIN" } },
            { "online_create", new[] { "CREATE A ROOM", "CRÉER UNE SALLE" } },
            { "online_join", new[] { "JOIN", "REJOINDRE" } },
            { "online_back", new[] { "BACK", "RETOUR" } },
            { "online_leave", new[] { "LEAVE THE ROOM", "QUITTER LA SALLE" } },
            { "online_hint", new[] { "Set up your game and create a room,\nor type a friend's room code and join.", "Réglez votre partie et créez une salle,\nou tapez le code d'un ami pour le rejoindre." } },
            { "online_need_code", new[] { "Type the room code first", "Tapez d'abord le code de la salle" } },
            { "online_connecting", new[] { "Connecting...", "Connexion..." } },
            { "online_waking", new[] { "Starting the game server. This can take a minute...", "Démarrage du serveur de jeu. Cela peut prendre une minute..." } },
            { "online_failed", new[] { "Could not reach the server ({0})", "Serveur injoignable ({0})" } },
            { "online_room", new[] { "Room code: <size=64><b>{0}</b></size>", "Code de la salle : <size=64><b>{0}</b></size>" } },
            { "online_wait_host", new[] { "Waiting for the host to start...", "En attente du lancement par l'hôte..." } },
            { "online_lost", new[] { "Connection to the server lost", "Connexion au serveur perdue" } },
            { "tiles_on", new[] { "Tiles: On", "Cases : Oui" } },
            { "tiles_off", new[] { "Tiles: Off", "Cases : Non" } },
            { "bots_short", new[] { "Level: {0}", "Niveau : {0}" } },
            { "tile_1", new[] { "Boost! {0} jumps ahead", "Turbo ! {0} bondit en avant" } },
            { "tile_2", new[] { "Bonus! {0} rolls again", "Bonus ! {0} relance" } },
            { "tile_3", new[] { "{0} picks up a shield", "{0} ramasse un bouclier" } },
            { "tile_4", new[] { "Safe ground: {0} cannot be captured here", "Zone sûre : {0} est intouchable ici" } },
            { "tile_5", new[] { "Trap! {0} slides back", "Piège ! {0} recule" } },
            { "tile_6", new[] { "Swap! {0} must trade places", "Échange ! {0} doit changer de place" } },
            { "tile_reveal", new[] { "A mystery tile turns over...", "Une case mystère se révèle..." } },
            { "shield_break", new[] { "{0}'s shield takes the hit", "Le bouclier de {0} encaisse le coup" } },
            { "block_safe", new[] { "That pawn is on safe ground", "Ce pion est en zone sûre" } },
            { "mode_classic", new[] { "Mode: First home wins", "Mode : le premier gagne" } },
            { "mode_ranked", new[] { "Mode: Play for every place", "Mode : classement complet" } },
            { "mode_knockout", new[] { "Mode: Knockout", "Mode : élimination" } },
            { "chip_out", new[] { "out", "éliminé" } },
            { "chip_place", new[] { "finished: place {0}", "terminé : place {0}" } },
            { "finishes", new[] { "{0} finishes in place {1}", "{0} termine à la place {1}" } },
            { "eliminated", new[] { "{0} is out", "{0} est éliminé" } },
            { "round_next", new[] { "Next: round {0} of {1}", "Suite : manche {0} sur {1}" } },
            { "next_round", new[] { "NEXT ROUND", "MANCHE SUIVANTE" } },
            { "champion", new[] { "{0} is the champion!", "{0} est champion !" } },
            { "bots", new[] { "Bots: {0}", "Robots : {0}" } },
            { "bots_easy", new[] { "Easy", "Facile" } },
            { "bots_normal", new[] { "Normal", "Normal" } },
            { "bots_hard", new[] { "Hard", "Difficile" } },
            { "pawns_classic", new[] { "Pawns each: {0} (Classic)", "Pions par joueur : {0} (Classique)" } },
            { "pawns_quick", new[] { "Pawns each: {0} (quick test)", "Pions par joueur : {0} (test rapide)" } },
            { "help", new[] {
                "Roll a 6 to bring a pawn out. A 6 always rolls again.\nLand on a single opponent to send it home.\nTwo or more of your pawns make a tower: opponents need a 6 to pass it and can never land on it.\nReach 25 exactly, then roll higher than the checkpoint.\nFirst to pass all pawns wins.",
                "Faites 6 pour sortir un pion. Un 6 permet toujours de relancer.\nArrivez sur un pion adverse seul pour le renvoyer à la maison.\nDeux pions ou plus forment une tour : il faut un 6 pour la franchir et on ne peut jamais s'y arrêter.\nAtteignez 25 exactement, puis faites plus que le checkpoint.\nLe premier à faire passer tous ses pions gagne." } },
            // Settings and pause
            { "settings", new[] { "Settings", "Réglages" } },
            { "paused", new[] { "Paused", "Pause" } },
            { "on", new[] { "On", "Activé" } },
            { "off", new[] { "Off", "Désactivé" } },
            { "set_music", new[] { "Music: {0}", "Musique : {0}" } },
            { "set_sound", new[] { "Sounds: {0}", "Sons : {0}" } },
            { "set_motion", new[] { "Reduced motion: {0}", "Animations réduites : {0}" } },
            { "resume", new[] { "RESUME", "REPRENDRE" } },
            { "close", new[] { "CLOSE", "FERMER" } },
            { "quit_match", new[] { "Quit match", "Quitter la partie" } },

            // Tutorial
            { "how_to_play", new[] { "HOW TO PLAY", "COMMENT JOUER" } },
            { "next", new[] { "NEXT", "SUIVANT" } },
            { "finish", new[] { "FINISH", "TERMINER" } },
            { "skip", new[] { "Skip", "Passer" } },
            { "tut_step", new[] { "Lesson {0} of {1}", "Leçon {0} sur {1}" } },
            { "tut_good", new[] { "Well done!", "Bien joué !" } },
            { "tut_retry", new[] { "Not quite. Try again.", "Pas tout à fait. Réessayez." } },
            { "tut_1", new[] { "Tap ROLL. You need a 6 to bring a pawn out, and a 6 always lets you roll again.", "Touchez LANCER. Il faut un 6 pour sortir un pion, et un 6 permet toujours de relancer." } },
            { "tut_2", new[] { "Land exactly on a single opposing pawn to send it back home. Roll and capture Blue.", "Arrivez exactement sur un pion adverse seul pour le renvoyer à la maison. Lancez et capturez Bleu." } },
            { "tut_3", new[] { "Two of your pawns on one space make a tower. Roll, then tap your back pawn to move it onto the other.", "Deux de vos pions sur une case forment une tour. Lancez, puis touchez votre pion arrière pour le poser sur l'autre." } },
            { "tut_4", new[] { "A tower blocks opponents: only a 6 passes over it, and nobody can land on it. Roll and jump over Blue's tower.", "Une tour bloque les adversaires : seul un 6 la franchit, et personne ne peut s'y arrêter. Lancez et sautez la tour de Bleu." } },
            { "tut_5", new[] { "Reach 25 with the exact number. The checkpoint rolls first: roll higher to pass. Lose, and your pawn goes back.", "Atteignez 25 avec le nombre exact. Le checkpoint lance en premier : faites plus pour passer. Sinon, votre pion recule." } },
            { "tut_end", new[] { "That's the game. The first player to pass all four pawns wins.", "Voilà le jeu. Le premier à faire passer ses quatre pions gagne." } },

            { "wins_title", new[] { "{0} wins!", "{0} gagne !" } },
            { "stats", new[] { "Movement rolls: {0}\nDice this match:  {1}", "Lancers : {0}\nDés de la partie :  {1}" } },
        };
    }
}
