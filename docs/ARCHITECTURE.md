# Cozy Game – Architecture

Unity 6.6 (6000.6.10f1) · URP · Input System · built-in NavMesh (runtime bake) · (Phase 5) Netcode for GameObjects + Unity Multiplayer Services.

## Scene flow

```
Bootstrap ──► CharacterCreator (first launch only) ──► Lobby ◄──────────────┐
                                                          │ TV pick          │ results screen
                                                          ├──► Kart ─────────┤
                                                          └──► NinjaSamurai ─┘
```

- **Services are created in code** before the first scene loads (`GameBootstrapper`). Press Play in any scene and it works.
- **Scenes are built in code at runtime.** Each scene file contains one entry object:
  `CharacterCreatorScreen`, `LobbyDirector`, `RaceManager` or `NinjaSamuraiMatch`. It builds the camera, lighting, level, NavMesh and UI in `Awake`.
  That keeps scene files tiny and merge-friendly. When real art arrives, swap the builders (`LobbyRoom`, `KartTrack`, `Dojo`) for prefabs and keep their public positions.
- Every scene owns its camera. The loading screen covers the cut, so the 2.5D-to-3D camera switch needs no special code.
- Cross-scene data travels as a typed **payload** on `SceneLoader`: `MatchRequest` goes from the lobby TV to a game, `MatchResult` comes back from the results screen.

## Folder structure

```
Assets/_Project/
  Resources/Data/   ScriptableObject data loaded by name (LobbyConfig, FriendRoster, CharacterOptions, Kart/*, NinjaSamurai/*)
  Resources/Materials/  CozyOpaque / CozyGlass / CozyEmissive (shared, tinted per renderer)
  Data/             referenced SO assets: Friends/, Items/, Skills/
  Scenes/           Bootstrap, CharacterCreator, Lobby, Kart, NinjaSamurai
  Scripts/
    Core/           CozyGame.Core        services, scenes, save, profile, input, UiKit, WorldUI, MaterialKit, CozyLook, RuntimeNavMesh, match payloads, debug
    Characters/     CozyGame.Characters  CharacterOptions, CharacterVisual, CharacterAnimator, CharacterMotor, AgentSteering, Creator/
    Lobby/          CozyGame.Lobby       room builder, spots, occupants, NPC brain, player controller, dialogue, UI
    MiniGames/Common/       CozyGame.MiniGames    match setup, results screen, pause menu, banner
    MiniGames/Kart/         CozyGame.Kart         track, kart physics, AI, items, pickups, race manager
    MiniGames/NinjaSamurai/ CozyGame.NinjaSamurai skills, loadouts, fighter, bots, dojo, crown/cage, match
    Editor/         CozyGame.Editor      ProjectSetup (menu), SmokeTest (batch)
```

Dependencies only point downward: `Kart / NinjaSamurai → MiniGames → Characters → Core`, `Lobby → Characters → Core`. Mini-games never reference the lobby.
**Rule:** every ScriptableObject class lives in a file with the same name, otherwise Unity can't load its assets.

## Shared building blocks

| Piece | What it does |
|---|---|
| `GameInput` | All input actions defined in code (keyboard/mouse + gamepad). `GameplayBlockers` mutes gameplay while menus are open or you're typing. |
| `CharacterVisual` | Builds a cel-shaded chibi anime character (~2.4 heads tall) from layered sprites painted by `CharacterArt`: round face with big glossy eyes, messy layered hair (or an animal-ear onesie hood), layered outfits (jacket over hoodie, cargo pants, sneakers...), thigh + shin legs and one-piece arms. Appearance is **string ids** + colors. Exposes bones (Body, Head, Arms, Legs, Shins, Feet, HandR). `CharacterAnimator` animates it procedurally (bouncy walk with knee fold, sit, sleep, gestures) with clamped angles. |
| `CharacterAnimator` | Procedural animation: walk cycle, idle, poses (Sit, Sleep, Drink, Drive, Carry, Down...) and one-shot gestures. |
| `CharacterMotor` + `AgentSteering` | The motor moves a CharacterController. Anything that drives a character (player, NPC brain, bot, later the network) just sets `DesiredMove`. AgentSteering plans paths with a NavMeshAgent that doesn't move anything itself. |
| `RuntimeNavMesh` | Bakes the NavMesh from colliders at scene start. |
| `UiKit`, `WorldUI`, `Toasts` | uGUI from code: windows, buttons, name tags, speech bubbles, toasts. |
| `MaterialKit`, `CozyLook` | Primitive builders with tinted shared materials; one call for scene mood (sun, ambient, fog, bloom, grading, vignette). |
| `DataLoader` | `Resources.Load` with an in-code default, so the game runs even before the setup tool has created the assets. |

## 2D lofi rendering

- `Painter` (Core) is a small software canvas that draws anti-aliased shapes with distance functions; `SpriteKit` caches the results as Sprites (UI shapes, white ink-outlined body parts that get tinted per character, 28 icons).
- `CharacterVisual` builds a paper-cutout rig of SpriteRenderers under a `SortingGroup`. `PaperBillboard` keeps it facing the camera (yaw only), mirrors it to the walking direction, and reports Front/Side/Back. The back view hides the face and shows hair. `CharacterAnimator` animates in the sprite plane.
- Lobby camera: orthographic, tilted 22°, `TransparencySortMode.CustomAxis (0,0,1)`, so sprites sort by depth. Order bands: outside world (-420..-300) < floor/rug (-250..-230) < back wall (-100, with window and door holes) < wall decor (-99..-92) < furniture and characters (0, sorted by Z). People on the porch use -200, so they only show through the doorway.
- `WindowWeather` lives behind the wall: sky, clouds, skyline, trees and porch, plus rain/snow particles, drops on the glass and snow piles. It tints the room through `CozyLookHandle.SetTint`.
- UI: `UiKit` (rounded sliced panels with drop shadows, hover/press animation, pop-in windows, pills, key caps, bars, cards), `CharacterPortrait` (round avatars), `WorldUI` (name-tag pills, speech bubbles with tails, floating icons).

## Lobby: the drawing room as a social sim

- **RoomOccupant**: anyone in the room. Handles sitting down at and leaving `ActivitySpot`s, speech bubbles and the name tag.
- **ActivitySpot**: sofa seats ×3, a Nap spot spanning two seats, armchair, coffee machine, window, TV cushions ×2. Each has a pose, seat height, stay duration, the needs it restores, and a reservation.
- **NpcFriendBrain**: utility AI over Energy / Fun / Coffee / Social. States: Arriving (through the door) → Deciding → Walking → Using → … → Leaving (out the door). Friends chat with whoever is nearby, react to emotes, and give up their spot when asked (`RequestYield`).
- **PlayerLobbyController**: movement, E to interact, emotes, and drowsiness (the auto-nap on the sofa clears the seats first).
- **LobbyDirector**: builds everything, spawns friends, handles arrivals and departures, launches matches, and snapshots who is over into the `LobbyState` service so they're still there after a game. Some of them head home after playing.
- **LobbyCat** (Toast): a small state machine (wander, nap, sill, eat, groom, follow) using the same motor and steering as people.
- **Swap points**: `IDialogueService` (scripted now, LLM later via your own backend proxy) and `IInviteService` (offline now, Relay in Phase 5).

## Mini-games

- **Kart**: `KartTrack` (a closed Catmull-Rom loop sampled about every 2 m, so progress = number of samples passed), `KartController` (arcade Rigidbody locked to the ground plane), `KartAI` (look-ahead steering, item use, unsticking), `RaceManager` (grid, countdown, laps, positions, rubber-banding, results). Items are `KartItem` ScriptableObjects (Turbo, Shell).
- **Ninja vs Samurai**: `TeamLoadout` + 4 `SkillDefinition` ScriptableObjects per team; `Fighter` (HP, cooldowns, block/stun/charge/buffs); `FighterBot` (ninjas crack the cage, smoke it when guards come, steal the crown, run for a gate; samurai guard, chase, return the crown); `NinjaSamuraiMatch` (teams of 3, 150 s timer, crown rules, results).

## Testing

`SmokeTest.Run` (batch mode) runs the full setup, enters Play, and `SmokeRunner` plays the whole loop on autopilot with time sped up. It fails on any error, or if either results screen is never reached. Tuning passes used its logs: dojo events and the results lines are printed.

## Networking plan (Phase 5)

- Host-authoritative rules (crown, hits, laps, NPC brains); owner-authoritative movement for responsive feel.
- Replicate per occupant: appearance ids, spot id, pose, presence. Mini-game rules already sit in one manager object, which the host would run.
- Requires linking the project to Unity Cloud (Project Settings → Services) and adding `com.unity.netcode.gameobjects` + `com.unity.services.multiplayer`.
