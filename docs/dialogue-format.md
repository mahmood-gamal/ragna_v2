# Dialogue scenes

Fire Emblem-style conversations. Talking to an NPC or walking into a story trigger opens a full-screen
`DialogueScene` (CanvasLayer 50) and pauses the world. The scene logic is a core `DialogueRunner`
(no Godot, fully tested) and the scene only presents its events. **A new conversation needs no code**:
add a JSON file and point an NPC or trigger at it.

## Controls

Click or Enter completes the line, then advances. Hold Ctrl to skip (lines fly by, waits shorten; it stops at
choices). L opens the scene's log, and L or Esc closes it. Pick a choice with its number key (1–9, top row or keypad),
the arrow keys plus Enter, or the mouse.

Typewriter speed, skip interval and optional auto-advance are under `dialogue` in
`data/config/game_settings.json`.

## Cast (`data/dialogue/characters.json`)

```json
{ "characters": [ { "id": "elder", "name": "Elder Maren" } ] }
```

## Script (`data/dialogue/{id}.json`)

```jsonc
{ "id": "elder_intro", "commands": [ { "cmd": "say", "speaker": "elder", "text": "Hello." } ] }
```

| Command | Fields | Notes |
|---|---|---|
| `background` | `mode`: `world` \| `image`, `image`: res:// path | `world` = the paused game, blurred and dimmed |
| `enter` | `character`, `slot`: `farLeft` \| `left` \| `right` \| `farRight`, `expression`, `flip`, `transition`: `slide` \| `fade` \| `none` | entering an occupied slot replaces whoever is there; entering again moves the character |
| `exit` | `character`, `transition` (default `fade`) | |
| `expression` | `character`, `expression`: `neutral` \| `happy` \| `angry` \| `sad` \| `surprised` | |
| `say` | `speaker` (optional), `text` | no speaker = narration (no name plate); the speaker is lit, everyone else is dimmed |
| `choice` | `options`: 2–3 × `{ text, goto?, setFlag? }` | |
| `set_flag` | `flag`, `value` (default true) | flags are saved with the game |
| `if_flag` | `flag`, `value` (default true), `goto`, `else`? | jumps when `flag == value` |
| `wait` | `seconds` | |
| `label` / `goto` | `name` / `label` | for branching |
| `end` | | the scene also ends after the last command |
| `shop` | `shop`: id of `data/shops/{id}.json` | ends the scene and opens that shop's Buy/Sell window |

Scripts are checked on load: unknown commands, slots, expressions or characters, missing labels and bad
choice counts all fail with the command's index. `ShippedDialogueTests` also checks every file in
`data/dialogue` and walks each choice branch to its end, so a broken script fails `dotnet test`.

## Hooking scenes up (map JSON)

```jsonc
"npcs": [ { "id": "elder", "name": "Elder Maren", "sprite": "res://data/sprites/elder.json",
            "x": 22, "z": 32, "dialogue": "res://data/dialogue/elder_intro.json", "facingDegrees": 160 } ],
"triggers": [ { "id": "hill_overlook", "x": 30, "z": 8, "radius": 1.6,
                "dialogue": "res://data/dialogue/hill_overlook.json", "flag": "seen_hill_overlook" } ]
```

A trigger with a `flag` plays once: the flag is set when it plays, and the trigger stays quiet after that.
Leave out `flag` to play every time the player enters.

## Portrait art

- Path: `assets/portraits/{character}/{expression}.png`, one file per expression
  (`neutral`, `happy`, `angry`, `sad`, `surprised`). A missing expression falls back to `neutral`.
- Size: **384 × 512**, transparent background, a head-and-shoulders bust.
- **Anchor: bottom center.** The bottom edge sits a little below the top of the text box, so the
  shoulders tuck behind it.
- **Draw characters facing screen-right.** Portraits in the `right` and `farRight` slots are flipped
  automatically to face the center; `flip: true` inverts that for one entrance.
- Nearest filtering, so pixel art stays crisp. Placeholders come from `tools/ArtGen` (96×128 scaled ×4).

## Backgrounds

`image` backgrounds cover the screen (aspect fill, nearest filtering). Any size works;
the placeholder `assets/backgrounds/meadow_vista.png` is 480×270.
