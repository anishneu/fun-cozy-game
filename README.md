# Cozy Central: A Cozy Lobby with Racing & Dojo Mini-Games

[![Checks](https://github.com/anishneu/fun-cozy-game/actions/workflows/checks.yml/badge.svg)](https://github.com/anishneu/fun-cozy-game/actions/workflows/checks.yml)
[![Unity build](https://github.com/anishneu/fun-cozy-game/actions/workflows/unity-build.yml/badge.svg)](https://github.com/anishneu/fun-cozy-game/actions/workflows/unity-build.yml)
![Unity 6000.6.10f1](https://img.shields.io/badge/Unity-6000.6.10f1-black?logo=unity)
[![Powered by Claude](https://img.shields.io/badge/Powered%20by-Claude%20Opus%205.5-D97757?logo=claude&logoColor=white)](https://claude.com/claude-code)
[![License: MIT](https://img.shields.io/badge/License-MIT-green.svg)](LICENSE)

> **Status:** ✅ Complete. A finished single-player game, playable from start to finish: character creator → lobby → both mini-games → back to the lobby.

Cozy Central is a cozy 2.5D game made in Unity. You hang out in a painted living room while friends come and go. They chat, drink coffee, nap on the sofa, comment on the weather and pet the cat. When it's game night, you pick a game on the TV and play one of two 3D mini-games: **Alpine Racing** (kart racing) or **Covet the Crown** (ninjas vs samurai). Your character is the same everywhere.

**Stack:** Unity 6 (`6000.6.10f1`) · URP 17 · C# · Input System · uGUI (all UI built in code) · ScriptableObjects for tuning · procedural art and synthesized audio

**Author:** Anish Kuila

**Powered by Claude:** built with [Claude Code](https://claude.com/claude-code), Anthropic's AI coding assistant (Claude Opus 5.5).

**Play it:** open the project in Unity and press Play (see [Quickstart](#quickstart)).

> 📖 **Deep dive:** [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md) explains how the systems fit together: scene flow, services, the lobby sim, the room labels, and both mini-games.

<p align="center">
  <img src="docs/media/lobby.gif" width="49%" alt="Friends hanging out in the painted lobby" />
  <img src="docs/media/kart.gif" width="49%" alt="An Alpine Racing kart race" />
</p>
<p align="center">
  <img src="docs/media/dojo.gif" width="49%" alt="A ninja crossing the dojo toward the crown's glass cage" />
  <img src="docs/media/ninja_walks.gif" width="49%" alt="The female ninja walking front, three-quarter, side and back" />
</p>
<p align="center"><sub>Captured in-game: the lobby, a race, a dojo round, and the ninja's walks in every direction.</sub></p>

---

## Table of Contents

- [What it does](#what-it-does)
- [Architecture](#architecture)
- [Scale](#scale)
- [Install](#install)
- [Quickstart](#quickstart)
- [Controls reference](#controls-reference)
- [Tuning (no code needed)](#tuning-no-code-needed)
- [Automated smoke test](#automated-smoke-test)
- [Continuous integration](#continuous-integration)
- [Project structure](#project-structure)
- [Status](#status)
- [Limitations](#limitations)
- [License](#license)

---

## What it does

```
Bootstrap ──► Character creator (first launch) ──► Lobby (the drawing room)
                                                     │
                       ┌─────────────────────────────┤ walk to the TV, press E
                       ▼                             │
               Game night: pick a game,              │
               invite friends (empty slots = bots)   │
                       │                             │
                       ▼                             │
               Game's own menu ── Start ──► Match ──► Results
                  ▲     │                             │   │
                  │     └──── Back to lobby ──────────┼───┘ (result handed to the lobby;
                  │                                   │      friends react to wins and losses)
                  └───────────── Menu ◄───────────────┘
                                 Play again ──► straight into a new match
```

**The lobby** is a painted living room picture with the window glass cut out, so the weather and the time of day show through. Friends arrive through the front door and pick spots: the sofa, the armchair, the TV cushions, the window or the coffee machine. They chat in white speech bubbles, drink coffee, nap, react to your emotes and head home after a while. News from the room (who's at the door, the weather turning) slides into a little feed at the bottom-center. A black bubble over whatever is next to you says what **E** does ("Make coffee", "Talk to Kai"). Toast the cat wanders, naps in the sunbeam and follows you after you pet it. The floor lamp turns on at dusk. A Sleepy meter fills while you hang around, and when it's full you nap on the sofa.

| | |
|---|---|
| ![Friends chatting in the lobby](docs/media/lobby.jpg) | ![The lobby on a snowy day](docs/media/lobby_snow.jpg) |
| ![The character creator](docs/media/creator.jpg) | ![Game night: picking a game on the TV](docs/media/game_night.jpg) |

**Alpine Racing** is a 3-lap kart race against AI drivers. It has drifting with mini-turbos, a rocket start, boost pads, slipstreams, item boxes and kart-to-kart takedowns. The HUD has the standings down the left, a rectangular track map in the bottom-right, a round power-up button under the timer (it pops away when you use it) and the speedometer at the bottom center. Past the finish line, every kart brakes to a stop a short way on and stays parked.

| | |
|---|---|
| ![Racing with an item in hand](docs/media/kart_race.jpg) | ![The race results](docs/media/kart_results.jpg) |

**Covet the Crown** has its own look (crimson on charcoal grey, corner-cut plates) and is a team round of ninjas vs samurai in a dojo. Ninjas break a glass cage, grab the crown and carry it to a green gate. Samurai hold out until the 2:30 timer ends. Each side has four skills, a three-hit sword combo, a dodge and an ultimate.

| | | |
|---|---|---|
| ![A ninja facing a samurai near the cage](docs/media/dojo.jpg) | ![Choosing a side](docs/media/crown_sides.jpg) | ![The round's results](docs/media/dojo_results.jpg) |

**Your profile** has a banner, a picture (a photo you upload, or your character's head), an About me, and a costume. **Settings** has five tabs (Account, Controls, Room, Audio, General). Every key can be rebound there.

<p align="center"><img src="docs/media/profile.jpg" width="640" alt="The profile window" /></p>

---

## Architecture

| Layer | Technology | Status |
|---|---|---|
| Engine / rendering | Unity 6, URP 17, 2D sprites in a 3D world (paper figures in a diorama) | ✅ |
| Input | Input System 1.20, rebindable actions saved to the profile | ✅ |
| UI | uGUI built entirely from code (`UiKit`, `HudKit`, `SpriteKit`); `WorldUI` for name tags and speech bubbles | ✅ |
| Art | The user's own painted art (lobby room, characters, cat, logos) + procedural shapes (`ToonCanvas`, `Painter`, `LobbyArt`) | ✅ |
| Audio | Music and sound effects synthesized in code (`Core/Audio`) | ✅ |
| Data / tuning | ScriptableObjects under `Resources/Data` and `Data/*` | ✅ |
| Save | Local profile (character, keys, settings, picture) | ✅ |
| Lobby sim | Friend roster, activity spots, scripted dialogue behind `IDialogueService` | ✅ (LLM swap point ready) |
| Kart | Arcade physics, drifting, items, AI with rubber-banding, standings HUD, minimap | ✅ |
| Ninja vs Samurai | Fighter controllers, skills and loadouts, bots, cage / crown / gate rules | ✅ |
| Players | Single-player: NPC friends in the lobby, AI racers and fighters in the mini-games | ✅ |

The code is split into seven assemblies: `Core` (services, scenes, UI kits, audio, save), `Characters`, `Lobby`, `MiniGames` (shared match code), `Kart`, `NinjaSamurai` and `Editor`. The mini-games depend on `Core` and `Characters`, never on `Lobby`. Matches are started with a `MatchRequest` and hand a `MatchResult` back.

---

## Scale

Counted from the code, not estimated:

| Metric | Count |
|---|---|
| C# scripts | 124 |
| Lines of C# | ~24,800 |
| Assemblies | 7 |
| Scenes | 5 (Bootstrap, CharacterCreator, Lobby, Kart, NinjaSamurai) |
| Mini-games | 2 |
| NPC friends | 6 (Juno, Kai, Mika, Pip, Rosa, Theo); up to 5 over at once |
| Lobby activity spots | 5 kinds (seat, nap, coffee, window, TV cushion) |
| Weather states | 5 (sunny, cloudy, windy, rainy, snowy), plus a time of day that follows your clock |
| Dialogue topics | 16 |
| Kart items | 4 (Turbo, Shell, Banana, Bubble) |
| Racers per race | 6 by default (2–8) |
| Fighter skills | 8 (4 per team) + 2 ultimates |
| Music tracks | 3 (lobby, racing, crown) |
| Sound effects | 54 |
| Settings tabs | 5 |
| Smoke test screenshots | 47 |

---

## Install

**Prerequisites:** Unity Hub with Unity **6000.6.10f1** (Windows; the smoke test command below uses the default Hub path).

```powershell
git clone https://github.com/anishneu/fun-cozy-game.git
```

1. Open the folder in Unity Hub.
2. Menu **Cozy Central → Setup → Run Full Setup**. It creates the scenes, data assets and materials. It's safe to re-run (after pulling new code, too), and it never overwrites data you've tuned.

## Quickstart

1. Open `Assets/_Project/Scenes/Bootstrap`.
2. Press **Play**.
3. Make your character in the creator (name, body, hair, five color rows; Wave / Cheer / Dance try out emotes).
4. In the lobby, walk to the TV and press **E** to start game night.

Debug keys (editor only, hold **Ctrl + Shift**): G Lobby · H Kart · J Ninja vs Samurai · K Creator · L delete profile.

---

## Controls reference

Every key can be changed in **Settings > Controls**: double-click a key, press the new one, then **Save** (leaving without saving puts the old keys back).

### Lobby

| Input | Action |
|---|---|
| WASD / left stick | Walk (Shift to run) |
| E | Use whatever is nearby: sit, nap, make coffee, look outside, talk to a friend, pet the cat, lamp, door, TV |
| 1 / 2 / 3 | Wave / cheer / dance (friends nearby react) |
| Esc | Menu drawer (Friends, Settings, Exit; the X or clicking the room closes it) |

- If someone is in the seat you want, E asks them to scoot over.
- The bar at the top shows the weather and time of day, and who's over (click it for who's in the room and what they're doing).
- Click your card in the top-left for your profile.
- The **front door** calls an NPC friend over.

### Alpine Racing

| Input | Action |
|---|---|
| W / S | Throttle / brake and reverse |
| A / D | Steer |
| Shift | Drift (hold while steering at speed; sparks go blue → orange → purple, let go for a mini-turbo) |
| Space (or click the item) | Use your item |
| Esc | Pause |

- **Rocket start:** hit the throttle as the last start light comes on (holding it from the first light stalls you).
- **Items** spin a roulette first; the further back you are, the better your odds. Turbo; Shell (bounces off walls); Banana (dropped behind you); Bubble (pops instead of your next spin-out).
- **Contact:** karts shove each other. Ram someone hard from behind or the side for a takedown. Sliding along a wall barely slows you, hitting one hard throws sparks and turns you back to the road, and the grass slows you down.
- **Slipstream:** tuck in behind another kart on a straight for a little extra speed.

### Covet the Crown

| Input | Action |
|---|---|
| WASD | Move |
| 1 | Sword: Strike / Slash (chains into a three-hit combo; the finisher staggers and knocks back) |
| 2 / 3 / 4 | The other skills |
| Space | Dodge (a quick hop, untouchable for a moment) |
| R | Ultimate (fills as you deal and take damage) |
| Mouse | Look (optional; the camera follows you when you walk) |
| Esc | Pause (Quit to menu) |

| Team | Skills | Ultimate | Goal |
|---|---|---|---|
| Ninjas | Strike (cracks the cage), Shuriken (3 stars; 2 hits earn one back), Dash (untouchable burst; 3 hits earn it back), Smoke Bomb | **Shadow Flurry:** blink behind up to three enemies and cut each | Break the cage, grab the crown, carry it to a green gate |
| Samurai | Slash (heavy combo; the third cut cleaves all around), Parry (time it to counter: the attacker reels, your next Slash is a riposte, stars fly back), Bull Rush (bowls everyone over and knocks the crown loose), War Cry (heals and toughens allies, slows enemies and pulls them out of smoke and bushes) | **Iaijutsu:** a moment in stance, then a great circular cut that stuns | Hold out until the 2:30 timer ends (if the crown is still in play then, up to 30 s of overtime until it's back on its pedestal) |

Ninjas fight in the painted ninja costume: the walks (the female ninja's are cut from filmed reference strides in all four directions), the three cuts of the combo and the shuriken throw come straight from the sheets. Moves the sheets have no drawing for (the guard, the war cry, being dazed, carrying the crown overhead, the charge and getting knocked down) use bones: the painted idle frame is cut into body, upper arms and forearms, which turn at the shoulders and elbows. Male samurai wear the same painted sheet as a samurai: a red lacquered face mask (menpo) painted over the cloth mask and a red headband, with a katana. Female samurai are rigged: your painted head on a jointed body in samurai armor (hakama, chest plate, shoulder guards) in the team color. Ninjas have 180 HP and samurai 190, so a fight takes a few combos. Onigiri around the dojo heal 60. Bushes hide you unless an enemy gets close. Swings lock on to the enemy in front (a red ring marks it).

After a match: **Play again** (same players and teams, straight into the match) or **Menu** (back to the game's menu, where Back to lobby is).

---

## Tuning (no code needed)

Everything lives in ScriptableObjects. Select one and edit it in the Inspector:

| Asset | What it controls |
|---|---|
| `Resources/Data/LobbyConfig` | Friend arrival and stay times, max friends, how fast you get sleepy |
| `Resources/Data/FriendRoster` + `Data/Friends/*` | Each friend's looks, personality, favorite spot and their own lines |
| `Resources/Data/CharacterOptions` | Skin, hair, eye and clothing color palettes |
| `Resources/Data/Kart/RaceConfig` | Laps, racers, kart handling, AI |
| `Resources/Data/Kart/ItemSet` + `Data/Items/*` | Items and roulette odds |
| `Resources/Data/NinjaSamurai/*Loadout` + `Data/Skills/*` | HP, speed, respawn, and each skill's numbers |

---

## Automated smoke test

Plays the whole loop on autopilot: creator, lobby, a full race, a full dojo round, back to the lobby. It exits with code 0 if there were no errors and both results screens were reached. Close Unity for this project first, then run it from the repo folder:

```powershell
& "C:\Program Files\Unity\Hub\Editor\6000.6.10f1\Editor\Unity.exe" -batchmode -projectPath . -executeMethod CozyGame.EditorTools.SmokeTest.Run -cozySmoke -logFile smoke.log
```

Look for `[Smoke] DONE ... PASS` in `smoke.log`.

| Flag | Effect |
|---|---|
| `-cozyShots <folder>` | Also save a screenshot of every screen (including the lobby in every weather) |
| `-cozyClips <folder>` | Also record short clips (lobby, race, dojo) as numbered frames at 15 fps, played at real speed; the README's GIFs come from these |
| `-cozyEvening 0..1` | Pin the lobby's time of day (0.3 afternoon, 0.6 dusk, 1 night); otherwise it follows your clock |

---

## Continuous integration

Two GitHub Actions workflows live in [`.github/workflows`](.github/workflows):

| Workflow | Runs on | What it does |
|---|---|---|
| [Checks](.github/workflows/checks.yml) | Every push to `main` / `develop` and every pull request | No Unity needed. Every asset and folder under `Assets/` has its `.meta` (and no `.meta` is left without its asset), every build scene exists, links and images in the docs resolve, and no file is near GitHub's size limit. Run it locally with `python .github/scripts/check_project.py`. |
| [Unity build](.github/workflows/unity-build.yml) | Pushes and pull requests to `main`, or by hand | Builds the Windows player with [GameCI](https://game.ci) and uploads it as the `CozyCentral-Windows` artifact. It needs the `UNITY_LICENSE`, `UNITY_EMAIL` and `UNITY_PASSWORD` repository secrets ([how to get them](https://game.ci/docs/github/activation)); without them it's skipped with a notice instead of failing. |

The smoke test above still runs locally: it needs a GPU for its screenshots.

---

## Project structure

```
fun-cozy-game/
├── .github/               CI workflows (checks, Unity build) and the check script
├── Assets/_Project/
│   ├── Scenes/            Bootstrap, CharacterCreator, Lobby, Kart, NinjaSamurai
│   ├── Data/              Friends, Items, Skills (ScriptableObject assets)
│   ├── Resources/
│   │   ├── Art/           Lobby, People, Cat, Logos (painted art)
│   │   └── Data/          LobbyConfig, FriendRoster, CharacterOptions, Kart/, NinjaSamurai/
│   └── Scripts/
│       ├── Core/          Audio, Bootstrap, Data, Debug (smoke runner), Input, Nav,
│       │                  Profile, Rendering, Save, Scenes, Services, Session, Settings, UI
│       ├── Characters/    Character look, animator, creator
│       ├── Lobby/         Data, Dialogue, Occupants (friends, player, cat), Room, UI
│       ├── MiniGames/     Common (match flow, menus, results), Kart, NinjaSamurai
│       └── Editor/        Setup menu, smoke test entry point
├── docs/
│   ├── ARCHITECTURE.md
│   └── media/             Screenshots and GIFs for this README
├── LICENSE
└── README.md
```

---

## Status

**Complete.** Every planned part of the game is done:

| Part | State |
|---|---|
| Foundation (services, scenes, save, input, UI kits) | ✅ Done |
| Character + creator (male and female looks, recolored per player) | ✅ Done |
| Lobby social sim (friends, spots, dialogue, weather, time of day, the cat, the lamp) | ✅ Done |
| Alpine Racing (1 track, 4 items, AI with rubber-banding) | ✅ Done |
| Covet the Crown (bots, 4 skills per team, ultimates, cage / crown / gate rules) | ✅ Done |
| Polish (illustrated lofi look, a theme per mini-game, music and sound effects) | ✅ Done |

Cozy Central is single-player by design: your friends in the room are NPCs, and the other racers and fighters are bots. Online play is not planned.

---

## Limitations

- **Single-player.** Friends in the lobby are NPCs, and the other racers and fighters are bots.
- **Scripted dialogue.** Friends' lines come from their roster assets (`IDialogueService` keeps them in one place).
- **One kart track and one dojo.** Both are simple 3D; the characters and the lobby use painted art.
- **Synthesized audio.** Music and sound effects are made in code, not recorded.
- **Tested on Windows** in the editor and through the batch-mode smoke test.

---

## License

[MIT](LICENSE) © 2026 Anish Kuila
