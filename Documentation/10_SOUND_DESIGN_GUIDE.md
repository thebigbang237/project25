# 10 — Sound Design Guide

Every sound in the game is currently a placeholder generated in code. To replace one, put an audio file with the exact name below into:

`Game/Project25/Assets/_Project/Resources/Audio/`

Unity picks it up the next time the editor has focus; no code changes. A sound with no file keeps its generated placeholder, so you can replace them one at a time. Delete the file to go back to the placeholder.

## File format

- **Effects:** WAV, 44.1 kHz, 16-bit, mono. (Stereo works but doubles the size for no benefit on a phone speaker.)
- **Music:** OGG or WAV, 44.1 kHz, stereo.
- No silence at the start of an effect: the sound must begin within the first 5 ms, otherwise it feels late against the animation.
- End every effect with a short fade (10–30 ms) so it does not click.
- Peak level around −3 dB for effects, and keep them consistent with each other. Music is played at about a third of its file volume under the effects, so master it normally.

## The effects

Lengths are what the animations were timed against. Staying within about ±30% keeps everything in sync; the three marked **fixed** should stay close.

| File name | When it plays | Current length | Notes |
|---|---|---|---|
| `Tap` | Any button press | 0.06 s | Very short and soft; it plays constantly. |
| `DiceShake` | While the die tumbles | 0.50 s | **Fixed.** The die lands when this ends. |
| `DiceLand` | The die comes to rest | 0.22 s | The "result" moment. Sharp start. |
| `Step` | Each space a pawn hops | 0.11 s | **Fixed, keep under 0.15 s.** Plays up to 6 times in a row and the game raises its pitch slightly on longer moves, so make it a neutral tick or knock, not a melody. |
| `Deploy` | A pawn leaves home | 0.30 s | |
| `Capture` | A pawn is sent home | 0.50 s | The most satisfying sound in the game; give it weight. |
| `Tower` | Two pawns stack | 0.60 s | |
| `Checkpoint` | A pawn reaches 25 and the duel opens | 1.00 s | Builds tension. |
| `DuelTie` | Duel tied, roll again | 0.50 s | |
| `DuelWin` | Pawn completes | 1.20 s | |
| `DuelLose` | Pawn is pushed back | 1.00 s | |
| `Blocked` | Tapping a pawn that cannot move | 0.28 s | Gentle "no", not an alarm. |
| `SixAgain` | A six grants another roll | 0.35 s | **Fixed.** The next roll can start right after. |
| `Victory` | Match won | 2.60 s | Can be longer (up to about 5 s). |
| `TileBoost` | A pawn lands on a Boost tile | 0.40 s | Rising, energetic. |
| `TileTrap` | A pawn lands on a Trap tile | 0.45 s | Falling. |
| `TileShield` | A pawn picks up a shield | 0.60 s | Bright ring. |
| `TileSwap` | Two pawns trade places | 0.50 s | |
| `TileBonus` | Roll Again tile | 0.35 s | The next roll can start right after. |
| `TileReveal` | A mystery tile turns over | 0.35 s | Plays just before the tile's own sound. |
| `ShieldBreak` | A shield absorbs a capture | 0.40 s | |

Up to six effects can overlap, so avoid long reverb tails on the frequent ones (`Tap`, `Step`, `DiceLand`).

## The music loop

File name: `Music`. It loops forever, so the join must be inaudible:

- Make the length a whole number of bars and export exactly that length — no extra silence at either end.
- Do **not** fade in or out. The last sample must lead naturally into the first.
- Let reverb and delay tails wrap around: render the loop twice in a row and export the *second* pass, so the tail of the end is already mixed into the start.
- Avoid MP3 for the loop. MP3 adds a few milliseconds of silence that makes every loop point click. Use OGG or WAV.
- 30–90 seconds is a good length. The placeholder is 12 seconds, which becomes noticeable quickly.
- Keep it calm and low in the mix: it sits under dice and captures for a whole match, and players can turn it off in Settings.

## Checking your work

Run `Project > Play Tutorial Test` in Unity, then open `Game/Project25/Logs/dev-runtime.txt`. The line `AUDIO from files: ...` lists every sound that was loaded from your files.
