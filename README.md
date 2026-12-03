# Cozy Central
A Claude-powered cozy game made in Unity.

A cozy 2.5D drawing-room lobby where friends come and go, plus two 3D mini-games launched from the TV:
**Alpine Racing** (karts) and **Covet the Crown** (ninjas vs samurai). Your character carries through everything.
Architecture notes: [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md).

Unity `6000.6.10f1` · URP · Input System.

**Art style:** illustrated lofi anime. The lobby is a painted living room picture (`Resources/Art/Lobby/LobbyRoom.png`) with the window glass cut out so the weather and time of day show through, and the coffee table as its own layer so people can walk behind it. Characters are painted sprite sheets (male and female adventurers; walk, sit, sip coffee, nap), recolored per player for skin, hair and eye color; the cat is an orange tabby sprite sheet. The character creator backdrop and the gear are illustrated in code. Apart from the lobby picture, everything is *drawn in code*: `ToonCanvas` (signed-distance shapes painted with outline, cel shadow and rim light, anti-aliased), `LobbyArt` for the TV picture, steam and everything outside the window, `ToonKit` for plants. Characters stay 2D in the 3D mini-games too, like paper figures in a diorama. The kart track and dojo are still simple 3D. The logos (`Resources/Art/Logos`: Cozy Central, Alpine Racing, Covet the Crown) are painted art shown on the TV cards, each game's own menu, the character creator and the loading screen (each game loads with its own logo).

## Setup (once, and after pulling new code)

1. Open the project in Unity Hub (`C:\GitHub\fun-cozy-game`).
2. Menu **Cozy Central → Setup → Run Full Setup**. It creates the scenes, data assets and materials. It's safe to re-run, and it never overwrites data you've tuned.
3. Open `Assets/_Project/Scenes/Bootstrap` and press **Play**.

## How to play

**Character creator** (first launch, or *Esc → Edit my character* in the lobby): name, body, hair, five color rows. Arrow buttons or A/D turn the preview; Wave / Cheer / Dance try out emotes.

**Lobby: the drawing room**
| Input | Action |
|---|---|
| WASD / left stick | Walk (Shift to run) |
| E | Interact with whatever is nearby: sit, nap, make coffee, look outside, talk to a friend, door, TV. A little dark bubble over the thing you're next to says what E does |
| 1 / 2 / 3 | Wave / cheer / dance (friends nearby react) |
| Esc | Menu drawer (friends, settings, exit) |

Every key can be changed in **Settings > Controls**: double-click a key, press the new one, then **Save** (leaving without saving puts the old keys back).

- **Your profile**: click your card in the top-left. Pencil buttons change the banner and your picture (upload a photo from your computer, then drag / zoom / turn it to fit the circle, or keep your character's head); **About me**: press Write (or Edit) to change your description; Enter or Save keeps it, Esc or Cancel puts the old one back. **Customize** under it: costume (Default clothes or the ninja gi) and, for the Default clothes, hoodie and pants colors.
- **The bar at the top** shows the weather and time of day, and who's over: click the friends part for a list of who's in the room and what they're doing.
- **Menu** (the button in the top-right, or Esc): slides in Friends, Settings and Exit. **Friends** lists your friends (who's here, invite the others over) and your friend link / code to share. **Settings**: Account (name, the character creator), Controls, Room (pick the weather and the time of day, or leave them automatic; the lamp) and General (fullscreen, v-sync, frame limit, camera shake, hit pause, control hints, mouse speed). **Exit** asks first.

- Friends arrive through the front door, pick spots (sofa, armchair, TV cushions, window, coffee machine), chat, drink coffee, nap, and head home after a while.
- If someone is in the seat you want, pressing E asks them to scoot over.
- The **Sleepy** meter fills while you're in the lobby (faster when sitting). When it's full you walk to the sofa and nap. Press anything to wake up.
- **TV** (Game night): pick Alpine Racing or Covet the Crown and press Play (click friends first to invite or skip them; empty slots become bots). The game loads and opens on its own menu: **Start game**, **Customize kart** (Alpine Racing: paint, trim and number, with a turning 3D preview), **Settings & audio** (volume sliders and game feel), **Back to lobby** and **Exit game**, with who's playing. In Covet the Crown, Start game asks you to **choose a side** (Ninja or Samurai, with each team's skills).
- **Front door**: invite code (preview until Phase 5), join with a code, or call an NPC friend over.
- **Window weather** cycles between sunny (sunbeam, birds), rainy (streaks, drops on the glass) and snowy (flakes, snow piling on the sill and porch) every minute or two. Friends comment on it, and the room's light changes with it.
- **Toast the cat** wanders, naps on the rug or in the sunbeam, watches the weather from the windowsill, and eats from its bowl. Press **E** to pet it (hearts!), and it follows you for a bit.
- **The floor lamp** switches itself on at dusk and off at sunrise. Stand by it and press **E** to turn it on or off yourself (it goes back to automatic at the next sunrise or sunset).

**Alpine Racing**: W/S drive, A/D steer, Shift drift, Space uses your item. 3 laps, boost pads, item boxes.
- **Drift**: hold Shift while steering at speed. The kart hops and slides; sparks turn blue, orange, then purple as a mini-turbo charges. Let go to fire it.
- **Rocket start**: hit the throttle as the last start light comes on for a launch boost (holding it from the first light stalls you).
- **Items** (a roulette spins in your item slot first; the further back you are, the better your odds): Turbo, Shell (bounces off walls), Banana (dropped behind, spins out whoever hits it), Bubble (pops instead of your next spin-out).
- The HUD shows the start lights, your place (with a +1 / -1 when it changes), last and best lap, and WRONG WAY if you turn around. Speed lines stream past while boosting.
- The map on the left shows the track and every racer as a dot with their place (crown on the leader, yours ringed in orange).
- Karts bang into each other: both get shoved and slide; ram someone hard from behind or the side and they spin out and bounce (a "takedown"). Sliding along a wall barely slows you; hitting one hard throws sparks, costs a little speed and turns you back to the road; the grass slows you down.
- Tuck in close behind another kart on a straight to build a **slipstream** for a little extra speed.
- The other drivers race you: they pull out to overtake, sit in your slipstream, the aggressive ones block and lean on you, and now and then someone runs wide.

**Covet the Crown** (ninjas vs samurai): WASD move, 1 / 2 / 3 / 4 skills, Space dodge (a quick hop, untouchable for a moment), R ultimate, mouse to look (optional: the camera follows you when you walk), Esc menu.
- Sword swings chain into a three-hit combo: a cut, a back-cut, then a wide finisher that hits harder, staggers and knocks back (with a brief hit-stop).
- **Ultimate** (R): the meter fills as you deal (and take) damage. Ninjas: **Shadow Flurry** (blink behind up to three nearby enemies and cut each). Samurai: **Iaijutsu** (a heartbeat in stance, then a great circular cut that stuns).
- Markers on screen point to the crown (or its carrier, or the nearest gate when you carry it), with the distance; the cage shows its health.
- Onigiri around the dojo heal 35 when you walk over them (they come back after a while). Bushes hide you from enemies unless they get close.
- Knocked out: the screen greys and counts down until you're back.
- Swings lock on to the enemy in front (a red ring on the floor marks it) and step in to reach. A hit you land shows sparks, a number, an X at the crosshair and a hit count; enemies have health bars.
- Some skills hold charges (gold pips under the icon) and refill only from hits you land with your other moves.
- Ninjas: Strike (cracks the cage), Shuriken (3 stars; 2 hits earn one back), Dash (a long burst, untouchable; 1 charge, 3 hits earn it back), Smoke Bomb. Break the glass cage, grab the crown, carry it to a green gate.
- Samurai: Slash, Block (a guard in front: stops hits, bounces stars, stuns whoever strikes it), Charge (1 charge, 3 hits earn it back), War Cry. Hold out until the 2:30 timer ends.
- After a match: **Play again** (same players and teams, straight into the match) or **Menu** (back to the game's own menu, where Back to lobby is). Past the finish line every kart brakes to a stop a short way on and stays parked (only a kart running into it moves it). In a match, Esc > **Quit to menu** goes back to the game's menu too.

Debug keys (editor only, hold Ctrl + Shift): G Lobby · H Kart · J Ninja vs Samurai · K Creator · L delete profile.

## Tuning (no code needed)
Everything lives in ScriptableObjects. Select one and edit it in the Inspector:
- `Resources/Data/LobbyConfig`: friend arrival and stay times, max friends, how fast you get sleepy.
- `Resources/Data/FriendRoster` + `Data/Friends/*`: friend looks, personality, favorite spot, their own lines.
- `Resources/Data/CharacterOptions`: skin, hair, eye and clothing color palettes.
- `Resources/Data/Kart/RaceConfig`, `ItemSet` + `Data/Items/*`: laps, racers, kart handling, AI, items.
- `Resources/Data/NinjaSamurai/*Loadout` + `Data/Skills/*`: HP, speed, respawn, and each skill's numbers.

## Automated smoke test
Plays the whole loop on autopilot (creator, lobby, a full race, a full dojo round, back to the lobby). It exits with code 0 if there are no errors and both results screens were reached.
Unity must be closed for this project. Run it from the repo folder:
```powershell
& "C:\Program Files\Unity\Hub\Editor\6000.6.10f1\Editor\Unity.exe" -batchmode -projectPath . -executeMethod CozyGame.EditorTools.SmokeTest.Run -cozySmoke -logFile smoke.log
```
Look for `[Smoke] DONE ... PASS` in `smoke.log`. Add `-cozyShots <folder>` to also save screenshots of every screen (including the lobby in every weather). The lobby's time of day follows your clock (warm afternoon, golden dusk, blue night); add `-cozyEvening 0..1` to pin it (0.3 afternoon, 0.6 dusk, 1 night).

## Status
| Phase | State |
|---|---|
| 0 Foundation | Done |
| 1 Character + creator | Done (procedural placeholder character) |
| 2 Lobby social sim | Done (scripted dialogue; `IDialogueService` is the LLM swap point) |
| 3 Kart | Done (1 track, 2 items, AI with rubber-banding) |
| 4 Ninja vs Samurai | Done (bots, 4 skills per team, cage/crown/escape rules) |
| 5 Networking | **Not started.** Needs you to link the project to Unity Cloud (see below) |
| 6 Polish | Illustrated lofi redesign (characters with male / female looks, cat, room, weather, creator, UI). Music and sound effects (synthesized in code) |

### Phase 5 needs you first
Online play (real friends through the door) uses Netcode for GameObjects + Unity Multiplayer Services (Relay join codes).
Before that work can start, do this in the Unity editor: **Edit → Project Settings → Services**. Sign in, create or link a Unity Cloud project (free tier), and turn on Relay. The code is designed for it: `IInviteService` is the door's swap point.

### Custom art needed
Optional: hand-painted sprites can replace any generated piece at the same world size and pivot: a `LobbyArt` member (1/40 m drawing units), `PeopleArt` frames (centimeter units, feet at the origin), `CatArt` frames. Also dojo / kart / track art. Music and sound effects are synthesized in code (`Core/Audio`); recorded tracks or samples could replace them later, where `Audio` builds its clips.
