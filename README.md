# Easy Ladders

A UBOAT (2026.1) mod that makes ladders in first person work like a normal first-person game.

- **Walk into a ladder to climb it.** In first person, hold forward (W) while facing a ladder and standing at
  its foot or its top: the climb starts by itself. This works on every deck, including the bridge at the top
  of the conning tower.
- **Interact key fallback: X.** Press X to climb the nearest usable ladder within 1.5 m, whichever way
  you are looking.
- **W and S climb, wherever you look.** On a ladder, W keeps going the way you got on (up if you started at
  the bottom, down if you started at the top) and S takes you back toward where you got on. Looking around no
  longer slows or reverses the climb. With no key held, you stop where you are. Prefer W = up, S = down? See
  "Key modes".
- **Back off at any point.** Press S partway up or down and you reverse at once, not at the next rung. Back
  all the way off and you are standing where you started. Reach the other end and you get off as usual.

Everything else about ladders is unchanged: a closed tower hatch still has to be opened first, crewmen on the
ladder still go first, and third-person orders are untouched. Only the character you are playing in first
person is affected. The crew never is.

## Install

- **Steam Workshop:** subscribe, then enable "Easy Ladders" in the launcher's Mods tab. The game asks you to
  allow the Reflection permission, which Harmony needs, and IO, which the settings file needs.
- **Local copy:** copy the `mod/` folder to
  `%USERPROFILE%\AppData\LocalLow\Deep Water Studio\UBOAT\Mods\easy-ladders\` and enable it in the launcher.
  On macOS with CrossOver, `./deploy` does this for you (see Build).

The mod does nothing until you are in first person. To switch it off, untick it in the launcher, or set
`Enabled: false` in the settings file.

## Settings

The first time the game runs with the mod, it writes `EasyLadders.cfg` next to `modlist.txt`:

```
%USERPROFILE%\AppData\LocalLow\Deep Water Studio\UBOAT\EasyLadders.cfg
```

It is a plain text file with one `Key: value` per line. You can edit it while the game runs. Changes take effect
within a few seconds. Delete the file to get the defaults back. Bad values are logged and replaced by the
default, and values out of range are clamped.

| Key | Default | Meaning |
|---|---|---|
| `Enabled` | `true` | Master switch. |
| `AutoClimb` | `true` | Walk into a ladder to climb it. |
| `AutoClimbDistance` | `0.6` | Metres from the ladder's start point (foot or top) at which walking into it starts the climb (0.2 to 1.5). |
| `AutoClimbAngle` | `35` | Degrees: how directly you must face the ladder (5 to 90). |
| `InteractKeyEnabled` | `true` | The interact key climbs the nearest ladder. |
| `InteractKey` | `X` | Any Unity KeyCode name, such as `X`, `T`, `Mouse3` or `None`. |
| `InteractDistance` | `1.5` | Metres the interact key reaches (0.5 to 3). |
| `InputDrivenClimbing` | `true` | W and S drive the climb, whatever the camera does. `false` restores the game's camera-relative climbing. |
| `ClassicKeys` | `false` | `true` restores the game's mapping: W is always up and S always down. See "Key modes". `classic_keys` is accepted too. |
| `RetriggerDelay` | `0.5` | Seconds after getting off a ladder before walking into a ladder starts another climb (0 to 5). |
| `DebugLog` | `false` | Extra `[Easy Ladders] [debug]` lines in `output_log.txt` for tuning distances. |

**Why X and not E.** In the game's default bindings E is "Select", the first-person use key, and it also
nudges the stadimeter at the periscope. Pressing E at a ladder already uses it the vanilla way, so binding E as
well would start the climb twice, or climb a ladder when you meant to use something next to it. Other nearby
keys are taken too:

| Key | Game input |
|---|---|
| F | Flashlight |
| R | Reload |
| Q | Next/previous action |
| G | Compass |
| C, V | Periscope reset |
| B | Binoculars |
| H | Hydrophone check |

X is free in the game's defaults and in the Coop Multiplayer mod. It also sits in the same place on QWERTY,
QWERTZ and AZERTY keyboards. If you have rebound X to something, the mod says so once in `output_log.txt`.

## Key modes

| | Default (`ClassicKeys: false`) | Classic (`ClassicKeys: true`) |
|---|---|---|
| W on a ladder | Keep going the way you got on: up from the bottom, down from the top | Up |
| S on a ladder | Back toward where you got on | Down |
| No key | Stop | Stop |
| Walk into the foot of a ladder (W) | Climbs up | Climbs up |
| Walk into the top of a ladder (W) | Climbs down, and holding W keeps descending | Nothing. Press X to climb down, then use S |
| Interact key (X) | Either direction | Either direction |

In both modes the camera no longer matters, S reverses at once, and backing past the point where you got on
puts you back there.

The default exists because of a quirk in the game's own mapping. W means world-up even on a ladder you
entered at the top, so walking forward into a hatch would start a descent that W then reverses. Classic mode
keeps the game's meaning of the keys. Because walking forward into the top of a ladder would contradict "S goes
down", classic mode only lets you walk into the foot of a ladder.

**Holding forward while climbing.** When you reach the top of a ladder you stand on the start of the way back
down. That ladder will not start again, however long you hold W, until you have stepped away from it. Other
ladders nearby still work, so in the conning tower you can walk straight onto the next ladder up.

## Compatibility

**Uboats: Coop Multiplayer** (Workshop 3815285055, version 1.3.0 checked). It works alongside that mod, and
neither mod needs to change. Only the players who want Easy Ladders need to install it:

- Climbs start through the game's own ladder action: the same `ActionQueue.PreStartAction`,
  `ResetAndAddPreStarted` path as clicking the ladder. On a joiner, the co-op mod's `PreStartAction` hook sees
  an ordinary click. It reports `LadderUseActionFPP` to the host, and the host ignores ladder intents by design,
  because the host's copy of a joiner follows the joiner's position.
- The co-op mod's stuck-character watchdog only frees a character on a ladder link when no
  `LadderUseActionFPP` is running, or when the character is walked for 12 s without moving. Easy Ladders never
  puts a character on a link without that action. It does not set links or move characters itself.
- The co-op mod hooks `NavMeshLadder.TraverseUpdate` and `TraverseFinish` to sync the tower hatch. Easy Ladders
  only reads in `TraverseUpdate`, and the game still does the opening, closing and hatch logic.
- Everything Easy Ladders changes is local input handling for the character the first-person camera drives on
  that machine. The co-op mod syncs players by position and pose, so the others see the result of a climb
  however it was started. A mixed session works: one player with the mod, the others without.
- The co-op mod compares mod lists when someone joins. By default a difference is only reported. A host who has
  turned on the co-op mod's strict mod-list setting will refuse joiners whose mod list differs, so in that case
  everyone needs the same list.

**Other mods.** Easy Ladders patches four game methods: `FPPCameraController.ParseInputsFPPMode` and
`DetectOffMeshLinks`, `LadderUseActionFPP.UpdateAction`, and `NavMeshLadder.TraverseUpdate`. Another mod that
replaces the first-person ladder climb may conflict. If a patch cannot be applied, that part of the mod stays
vanilla, and the log says which part.

## Build and verify

The repo needs the .NET 11 SDK and a UBOAT install. The game's `Managed` folder defaults to the Steam library
path in `Directory.Build.props`. Override it with `UBOAT_MANAGED=/path/to/UBOAT_Data/Managed`.

```
./verify            # build + offline checks + unit tests; prints VERIFY: PASS or FAIL
./deploy            # ./verify, then copy mod/ into the CrossOver bottle's Mods/easy-ladders (macOS)
```

`./verify` compiles `mod/Source` the way the game does: Roslyn 2.10, C# 7.0, the loader's references. It runs
the game's own code-security check. It checks every Harmony patch target and injected field against the game
assemblies, and checks the transpiler's anchor call in the game's IL. It also runs the unit tests for the pure
logic in `mod/Source/Core`. See [docs/DEVELOPMENT.md](docs/DEVELOPMENT.md) for the details and
[docs/TESTING.md](docs/TESTING.md) for the in-game checklist.

## Possible future work

- Widen the walk-through windows of the bulkhead hatches, which `PlayerShip.DetectOffMeshLinksFPP` hard-codes
  per boat type.
- Walk into a closed door or hatch to open it.
- An option to lock out the third-person views for a first-person-only playthrough.
- A small in-game settings panel.

## Licence

MIT. Copyright (c) 2026 Tony Kay. See [LICENSE](LICENSE).
