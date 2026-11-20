# fun-cozy-game
Claude Powered Unity Cozy Game

A cozy 2.5D drawing-room lobby where friends come and go, plus two 3D mini-games launched from the TV:
**Kart Racing** and **Ninja vs Samurai**. Your character carries through everything.
Architecture notes: [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md).

Unity `6000.6.10f1` · URP · Input System.

**Art style:** animated 2D lofi. Characters, the cat and the whole drawing room are paper-cutout sprites with soft ink outlines, a warm muted palette and film grain. They're all *painted in code* (no image files): `Painter` / `SpriteKit` for shapes and icons, `LobbyArt` for the room. Characters stay 2D in the 3D mini-games too, like paper figures in a diorama. The kart track and dojo are still simple 3D.

## Setup (once, and after pulling new code)

1. Open the project in Unity Hub (`C:\GitHub\fun-cozy-game`).
2. Menu **Cozy Game → Setup → Run Full Setup**. It creates the scenes, data assets and materials. It's safe to re-run, and it never overwrites data you've tuned.
3. Open `Assets/_Project/Scenes/Bootstrap` and press **Play**.

## How to play

**Character creator** (first launch, or *Esc → Edit my character* in the lobby): name, body, hair, five color rows. Arrow buttons or A/D turn the preview; Wave / Cheer / Dance try out emotes.

**Lobby: the drawing room**
| Input | Action |
|---|---|
| WASD / left stick | Walk (Shift to run) |
| E | Interact with whatever is nearby: sit, nap, make coffee, look outside, talk to a friend, door, TV |
| 1 / 2 / 3 | Wave / cheer / dance (friends nearby react) |
| Esc | Menu (edit character, quit) |

- Friends arrive through the front door, pick spots (sofa, armchair, TV cushions, window, coffee machine), chat, drink coffee, nap, and head home after a while.
- If someone is in the seat you want, pressing E asks them to scoot over.
- The **Sleepy** meter fills while you're in the lobby (faster when sitting). When it's full you walk to the sofa and nap. Press anything to wake up.
- **TV**: pick Kart or Ninja vs Samurai and toggle which friends play. Empty slots become bots.
- **Front door**: invite code (preview until Phase 5), join with a code, or call an NPC friend over.
- **Window weather** cycles between sunny (sunbeam, birds), rainy (streaks, drops on the glass) and snowy (flakes, snow piling on the sill and porch) every minute or two. Friends comment on it, and the room's light changes with it.
- **Toast the cat** wanders, naps on the rug or in the sunbeam, watches the weather from the windowsill, and eats from its bowl. Press **E** to pet it (hearts!), and it follows you for a bit.

**Kart Racing**: W/S drive, A/D steer, Space uses your item. 3 laps, boost pads, item boxes (Turbo, Shell).

**Ninja vs Samurai**: WASD move, mouse look, LMB / RMB / Q / F skills, Esc menu.
- Ninjas: Strike (cracks the cage), Shuriken, Dash, Smoke Bomb. Break the glass cage, grab the crown, carry it to a green gate.
- Samurai: Slash, Block (stuns whoever hits your guard), Charge, War Cry. Hold out until the 2:30 timer ends.

Debug keys (editor only): G Lobby · H Kart · J Ninja vs Samurai · K Creator · L delete profile.

## Tuning (no code needed)
Everything lives in ScriptableObjects. Select one and edit it in the Inspector:
- `Resources/Data/LobbyConfig`: friend arrival and stay times, max friends, how fast you get sleepy.
- `Resources/Data/FriendRoster` + `Data/Friends/*`: friend looks, personality, favorite spot, their own lines.
- `Resources/Data/CharacterOptions`: body shapes, hairstyles, color palettes.
- `Resources/Data/Kart/RaceConfig`, `ItemSet` + `Data/Items/*`: laps, racers, kart handling, AI, items.
- `Resources/Data/NinjaSamurai/*Loadout` + `Data/Skills/*`: HP, speed, respawn, and each skill's numbers.

## Automated smoke test
Plays the whole loop on autopilot (creator, lobby, a full race, a full dojo round, back to the lobby). It exits with code 0 if there are no errors and both results screens were reached.
Unity must be closed for this project. Run it from the repo folder:
```powershell
& "C:\Program Files\Unity\Hub\Editor\6000.6.10f1\Editor\Unity.exe" -batchmode -projectPath . -executeMethod CozyGame.EditorTools.SmokeTest.Run -cozySmoke -logFile smoke.log
```
Look for `[Smoke] DONE ... PASS` in `smoke.log`. Add `-cozyShots <folder>` to also save screenshots of every screen (including the lobby in all three weathers).

## Status
| Phase | State |
|---|---|
| 0 Foundation | Done |
| 1 Character + creator | Done (procedural placeholder character) |
| 2 Lobby social sim | Done (scripted dialogue; `IDialogueService` is the LLM swap point) |
| 3 Kart | Done (1 track, 2 items, AI with rubber-banding) |
| 4 Ninja vs Samurai | Done (bots, 4 skills per team, cage/crown/escape rules) |
| 5 Networking | **Not started.** Needs you to link the project to Unity Cloud (see below) |
| 6 Polish | 2D lofi art pass, weather, cat, full UI redesign (rounded cards, icons, HUDs, results). No audio yet |

### Phase 5 needs you first
Online play (real friends through the door) uses Netcode for GameObjects + Unity Multiplayer Services (Relay join codes).
Before that work can start, do this in the Unity editor: **Edit → Project Settings → Services**. Sign in, create or link a Unity Cloud project (free tier), and turn on Relay. The code is designed for it: `IInviteService` is the door's swap point.

### Custom art needed
Hand-drawn character part sprites (same bone names as `CharacterVisual`), a painted living-room set (swap `LobbyArt` methods for sprites of the same size), a rounded custom font (`UiKit.Font`), dojo / kart / track art, music and sound effects (lofi beats + rain ambience would fit perfectly).
