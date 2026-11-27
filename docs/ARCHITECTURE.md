# Cozy Central – Architecture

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
| `PeopleArt` | Characters come from painted sprite sheets (`Resources/Art/People`): a male adventurer (zip hoodie, tee, jeans, messenger bag) and a female adventurer (grey hoodie, joggers, slippers), each with idle and walk frames (three-quarter and back views), waving, cheering, laughing, talking and blinking frames, sitting, sipping coffee, napping and knocked-out frames (plus a cross-legged floor sit). Both characters are in the same anime style; the male's walk toward the camera is eight frames taken from a short video, and his standing pose faces the camera. The female uses the anime-style set (walk, walking away, gestures, cross-legged sit, holding and sipping a mug, two nap poses (on her back or curled up), a knocked-out frame and a walk toward the camera; frames drawn facing left are mirrored, and lying frames are straightened and laid flat), the male's nap is straightened the same way, and each sheet sets its own height (standing: female 2.0 m, male 2.1 m; sitting at 85% of standing (97% for the male, whose seated drawings are slimmer); napping is drawn at the standing scale (about 0.2 m shorter for the female), lying flat along the sofa on the torso line, with a pillow under the head while someone naps), read from the idle frame. `Male.png` / `Female.png` are the packed frames, `*Mask.png` marks hair (red), skin (green) and eyes (blue, where 129–255 is the pixel's height within its eye, so irises shade dark under the lashes to a clear, bright color below) — partial red / green values are the outlines and creases next to them, tinted part of the way but kept as dark as drawn — and `*.txt` lists each frame's rect, pivot, pixels per meter and head / hand points. Each look recolors hair, skin and eyes (and, when chosen, the hoodie and pants, from `*ClothesMask.png`: red = top, green = bottom) from the player's choices (keeping the painted shading; deeper skin tones get warm shadows and lifted highlights, dark hair a cool sheen) into its own texture, cached per look. Everyone sits cross-legged on the floor pillows. |
| `CharacterVisual` | Shows the current frame as a camera-facing sprite with its overlays (blink, talking mouth, team gear from `Gear`, anything held in `HandR`) and a contact shadow. |
| `CharacterAnimator` | Picks the animation and frame for the pose (kart drivers always show their back, unflipped, cut at the waist so they sit in the seat; with a gentle breathing motion while standing, sitting or napping, and a small rise and fall with each step while walking; frames facing the camera — `front_idle`, `front_step1`, `front_step2` — are used when walking toward it, where a sheet has them): walking is counted in steps (0.55 m each), so the feet keep pace with the ground (three-quarter view: stride, settle, passing; walking away: alternate feet), sipping holds the mug and lifts it now and then, blinks, flaps the mouth while talking, and rests seated / napping frames on the seat height. |
| `CharacterMotor` + `AgentSteering` | The motor moves a CharacterController. Anything that drives a character (player, NPC brain, bot, later the network) just sets `DesiredMove`. AgentSteering plans paths with a NavMeshAgent that doesn't move anything itself. |
| `RuntimeNavMesh` | Bakes the NavMesh from colliders at scene start. |
| `UiKit`, `WorldUI`, `Toasts` | uGUI from code: windows, buttons, name tags, speech bubbles, toasts. |
| `MaterialKit`, `CozyLook` | Primitive builders with tinted shared materials; one call for scene mood (sun, ambient, fog, bloom, grading, vignette). |
| `DataLoader` | `Resources.Load` with an in-code default, so the game runs even before the setup tool has created the assets. |

## Illustrated rendering

- `ToonCanvas` (Core) paints illustrated sprites in code. Shapes are signed distance functions (`Sd`: circles, ellipses, rounded boxes, tapered capsules, curves, polygons; union, smooth blend, cut, clip, grow, wavy edges). `Paint` draws a part with a colored outline, its base color, a crisp cel shadow on the side away from the light and a warm rim on the lit side (a `Tone` holds the hue-shifted shadow / light / line colors); `Over` adds folds, prints and highlights on what's already painted; `Soft` makes glows, blush and contact shadows; `Mottle` adds painterly brush texture. Everything is anti-aliased and mipmapped. `ToonKit` has the shared plants (leaves, monstera, pothos vines, pots).
- The lobby camera is a plain orthographic camera (size 2.7) at full resolution; room sprites are painted at 160 px per meter and characters at 170 (380 in the creator).
- `PaperBillboard` keeps characters facing the camera (fully in the orthographic lobby, upright in the 3D games), mirrors them to the walking direction, and reports Front/Side/Back.
- The lobby room is a painted picture (`Resources/Art/Lobby`): `LobbyRoom.png` faces the camera as the backdrop (the room, extended on the right with the complete front door, with the window glass cut out; the camera pans along it), `LobbyWindowView.png` is the view behind the glass (tinted by `WindowWeather` for the time of day and weather; rain and snow fall between it and the room) and `LobbyTable.png` is the coffee table as its own layer, depth-sorted so people can walk behind it. `LobbyRoom` maps picture pixels to the world (0.0043 m per pixel; row 700 is where the back wall meets the floor) and places colliders, seats and spots on the furniture in the picture. `ArtImporter` keeps the pictures at their exact pixel size. `CoffeeSideboard.png` (a walnut sideboard with an espresso machine: the coffee spot) and `FloorPillowOrange/Green.png` (where friends sit cross-legged to watch TV) are painted props standing in the room. `LobbyArt` draws the remaining pieces in code: the TV picture, steam, the sunbeam and everything outside the window (sky layers, clouds, skyline, tree canopies, rain, snow, birds, leaves, frost, glass reflections). `RoomLighting` adds the time-of-day darkness with lamp pools.
- Lobby camera: orthographic, tilted 22°, `TransparencySortMode.CustomAxis (0,0,1)`, so sprites sort by depth. Order bands: outside world (-420..-300) < floor/rug (-250..-230) < back wall (-100, with window and door holes) < wall decor (-99..-92) < furniture and characters (0, sorted by Z). People on the porch use -200, so they only show through the doorway.
- `WindowWeather` lives behind the wall: sky, clouds, skyline, trees and porch, plus rain/snow particles, drops on the glass and snow piles. It tints the room through `CozyLookHandle.SetTint`.
- UI: `UiKit` (soft rounded 9-sliced panels in deep teal with drop shadows, a clean rounded system font with Unity's built-in font as fallback, hover/press animation, pop-in windows, pills, key caps, bars, cards, anti-aliased icons), `CharacterPortrait` (round avatars from the character's own head and shoulders), `WorldUI` (name-tag pills, speech bubbles, floating icons).

## Lobby: the drawing room as a social sim

- **RoomOccupant**: anyone in the room. Handles sitting down at and leaving `ActivitySpot`s, speech bubbles and the name tag.
- **ActivitySpot**: sofa seats ×3, a Nap spot spanning two seats, armchair, coffee machine, window, TV cushions ×2. Each has a pose, seat height, stay duration, the needs it restores, and a reservation.
- **NpcFriendBrain**: utility AI over Energy / Fun / Coffee / Social. States: Arriving (through the door) → Deciding → Walking → Using → … → Leaving (out the door). Friends chat with whoever is nearby, react to emotes, and give up their spot when asked (`RequestYield`).
- **PlayerLobbyController**: movement, E to interact, emotes, and drowsiness (the auto-nap on the sofa clears the seats first).
- **LobbyDirector**: builds everything, spawns friends, handles arrivals and departures, launches matches, and snapshots who is over into the `LobbyState` service so they're still there after a game. Some of them head home after playing.
- **LobbyCat** (Toast): a small state machine (wander, nap, sill, eat, groom, follow) using the same motor and steering as people. Drawn from the orange tabby sprite sheet by `CatArt` (`Resources/Art/Cat`: a five-frame walk, climbing up and down the wall to the window sill, sit, stretch, groom and trot).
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

- Lobby movement: `AgentSteering` keeps characters a little apart (they bend around someone ahead) and side-steps when blocked before giving up; a friend whose walk to a spot is blocked gives the spot up and picks another (no popping into seats from across the room). `LobbyDiagnostics` (dev builds, `-cozySoak <seconds>`) runs the lobby fast with the player on autopilot and logs `[Soak]` lines for stuck, out-of-room, overlapping and blocked characters, then a totals report.
