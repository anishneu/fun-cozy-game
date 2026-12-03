# Cozy Central: A Cozy Lobby with Racing & Dojo Mini-Games

> **Status:** Single-player, playable from start to finish (character creator → lobby → both mini-games → back). Online play (Phase 5) is not started yet.

Cozy Central is a cozy 2.5D game made in Unity. You hang out in a painted living room while friends come and go. They chat, drink coffee, nap on the sofa, comment on the weather and pet the cat. When it's game night, you pick a game on the TV and play one of two 3D mini-games: **Alpine Racing** (kart racing) or **Covet the Crown** (ninjas vs samurai). Your character is the same everywhere.

**Stack:** Unity 6 (`6000.6.10f1`) · URP 17 · C# · Input System · uGUI (all UI built in code) · ScriptableObjects for tuning · procedural art and synthesized audio

**Author:** Anish Kuila

**Live demo:** none yet. Open the project in Unity and press Play (see [Quickstart](#quickstart)).

> 📖 **Deep dive:** [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md) explains how the systems fit together: scene flow, services, the lobby sim, the room labels, and both mini-games.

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

**Alpine Racing** is a 3-lap kart race against AI drivers. It has drifting with mini-turbos, a rocket start, boost pads, slipstreams, item boxes and kart-to-kart takedowns. The HUD has the standings down the left, a rectangular track map in the bottom-right, a round power-up button under the timer (it pops away when you use it) and the speedometer at the bottom center. Past the finish line, every kart brakes to a stop a short way on and stays parked.

**Covet the Crown** has its own look (crimson on charcoal grey, corner-cut plates) and is a team round of ninjas vs samurai in a dojo. Ninjas break a glass cage, grab the crown and carry it to a green gate. Samurai hold out until the 2:30 timer ends. Each side has four skills, a three-hit sword combo, a dodge and an ultimate.

**Your profile** has a banner, a picture (a photo you upload, or your character's head), an About me, and a costume. **Settings** has five tabs (Account, Controls, Room, Audio, General). Every key can be rebound there.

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
| Networking | Netcode for GameObjects + Relay join codes behind `IInviteService` | ⏳ Phase 5, not started |

The code is split into seven assemblies: `Core` (services, scenes, UI kits, audio, save), `Characters`, `Lobby`, `MiniGames` (shared match code), `Kart`, `NinjaSamurai` and `Editor`. The mini-games depend on `Core` and `Characters`, never on `Lobby`. Matches are started with a `MatchRequest` and hand a `MatchResult` back.

---

## Scale

Counted from the code, not estimated:

| Metric | Count |
|---|---|
| C# scripts | 116 |
| Lines of C# | ~21,400 |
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
| Smoke test screenshots | 32 |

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
- The **front door** has your invite code (a preview until Phase 5), joining with a code, and calling an NPC friend over.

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
| Ninjas | Strike (cracks the cage), Shuriken (3 stars; 2 hits earn one back), Dash (untouchable burst), Smoke Bomb | **Shadow Flurry:** blink behind up to three enemies and cut each | Break the cage, grab the crown, carry it to a green gate |
| Samurai | Slash, Block (stops hits, bounces stars, stuns attackers), Charge, War Cry | **Iaijutsu:** a moment in stance, then a great circular cut that stuns | Hold out until the 2:30 timer ends |

Onigiri around the dojo heal 35. Bushes hide you unless an enemy gets close. Swings lock on to the enemy in front (a red ring marks it).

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
| `-cozyEvening 0..1` | Pin the lobby's time of day (0.3 afternoon, 0.6 dusk, 1 night); otherwise it follows your clock |

---

## Project structure

```
fun-cozy-game/
├── Assets/_Project/
│   ├── Scenes/            Bootstrap, CharacterCreator, Lobby, Kart, NinjaSamurai
│   ├── Data/              Friends, Items, Skills (ScriptableObject assets)
│   ├── Resources/
│   │   ├── Art/           Lobby, People, Cat, Logos (painted art)
│   │   └── Data/          LobbyConfig, FriendRoster, CharacterOptions, Kart/, NinjaSamurai/
│   └── Scripts/
│       ├── Core/          Audio, Bootstrap, Data, Debug (smoke runner), Input, Nav, Net,
│       │                  Profile, Rendering, Save, Scenes, Services, Session, Settings, UI
│       ├── Characters/    Character look, animator, creator
│       ├── Lobby/         Data, Dialogue, Occupants (friends, player, cat), Room, UI
│       ├── MiniGames/     Common (match flow, menus, results), Kart, NinjaSamurai
│       └── Editor/        Setup menu, smoke test entry point
├── docs/ARCHITECTURE.md
├── LICENSE
└── README.md
```

---

## Status

| Phase | State |
|---|---|
| 0 Foundation | ✅ Done |
| 1 Character + creator | ✅ Done (male and female looks, recolored per player) |
| 2 Lobby social sim | ✅ Done (scripted dialogue; `IDialogueService` is the LLM swap point) |
| 3 Kart | ✅ Done (1 track, 4 items, AI with rubber-banding) |
| 4 Ninja vs Samurai | ✅ Done (bots, 4 skills per team, cage / crown / gate rules) |
| 5 Networking | ⏳ **Not started.** Needs the project linked to Unity Cloud (see below) |
| 6 Polish | 🔄 Illustrated lofi look (characters, cat, room, weather, creator, UI); music and sound effects synthesized in code |

### Phase 5 needs you first

Online play (real friends through the door) will use Netcode for GameObjects + Unity Multiplayer Services (Relay join codes). Before that work can start, in the Unity editor go to **Edit → Project Settings → Services**, sign in, create or link a Unity Cloud project (free tier), and turn on Relay. The code is ready for it: `IInviteService` is the door's swap point.

---

## Limitations

- **Single-player only.** Friends in the lobby are NPCs, and other racers and fighters are bots. Invite codes are a preview until Phase 5.
- **Scripted dialogue.** Friends' lines come from their roster assets; an LLM can be plugged in behind `IDialogueService` later.
- **One kart track and one dojo.** Both are still simple 3D; only the characters and the lobby use painted art.
- **Placeholder audio.** Music and sound effects are synthesized; recorded tracks or samples could replace them where `Audio` builds its clips.
- **Custom art is optional.** Hand-painted sprites can replace any generated piece at the same world size and pivot: a `LobbyArt` member (1/40 m drawing units), `PeopleArt` frames (centimeters, feet at the origin) or `CatArt` frames.
- **Tested on Windows** in the editor and through the batch-mode smoke test.

---

## License

[MIT](LICENSE) © 2026 Anish Kuila
