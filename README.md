# Easy Ladders

A UBOAT (2026.1) mod that makes ladders in first person easy to use.

- **Look at a ladder and press X.** In first person, look at the ladder you want and press X, from up to
  1.5 m away. Look up or straight ahead to take a ladder going up; look down into the hatch to take a ladder
  going down. Where two ladders meet, such as in the conning tower between the control room and the bridge,
  your view decides which one you take.
- **W climbs up and S climbs down, wherever you look.** Looking around no longer slows or reverses the climb.
  With no key held, you stop where you are.
- **Reverse at any point.** Change key partway and you reverse at once, not at the next rung. Go back past
  the point where you got on and you are standing there again. Reach the other end and you get off as usual.
- **Walking into a ladder (optional).** Set `AutoClimb: true` to also start a climb by walking into a ladder
  you are looking at, holding W.

Everything else about ladders is unchanged. A closed tower hatch still has to be opened first, crewmen on the
ladder still go first, and third-person orders are untouched. Only the character you play in first person is
affected. The crew never is.

## Install

- **Steam Workshop:** [subscribe](https://steamcommunity.com/sharedfiles/filedetails/?id=3847634384), then enable "Easy Ladders" in the launcher's Mods tab. The game asks you to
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
default, and values out of range are clamped. Keys ignore case, `_` and `-`, so `classic_keys` works too.

| Key | Default | Meaning |
|---|---|---|
| `Enabled` | `true` | Master switch. |
| `InteractKeyEnabled` | `true` | Look at a ladder and press the interact key to climb it. |
| `InteractKey` | `X` | Any Unity KeyCode name, such as `X`, `T`, `Mouse3` or `None`. |
| `InteractDistance` | `1.5` | Metres from you to the ladder's foot or top within which the key works (0.5 to 3). |
| `MaxGazeAngle` | `45` | Degrees your view may point away from the ladder and still pick it (10 to 90). |
| `DownGazePitch` | `30` | Look at least this many degrees down to pick a ladder going down. Anything higher picks a ladder going up (10 to 80). |
| `InputDrivenClimbing` | `true` | W and S drive the climb, whatever the camera does. `false` restores the game's camera-relative climbing. |
| `ClassicKeys` | `true` | `true`: W is up and S is down, on every ladder. `false`: W keeps going the way you got on, and S goes back. See "Key modes". |
| `AutoClimb` | `false` | Also start a climb by walking (W) into a ladder you look at. |
| `AutoClimbDistance` | `0.6` | Metres from the ladder's foot or top at which walking into it starts the climb (0.2 to 1.5). |
| `RetriggerDelay` | `0.5` | Seconds after getting off a ladder before walking into a ladder starts another climb (0 to 5). |
| `DebugLog` | `false` | Extra `[Easy Ladders] [debug]` lines in `output_log.txt`: what you looked at and why a ladder did or did not start. |

**Updating from 0.1.0.** 0.1.0 wrote every setting at its old default, so `AutoClimb: true` and
`ClassicKeys: false` there were not choices. On the first start of 0.2.0 the file is updated:
- `AutoClimb` becomes `false` and `ClassicKeys` becomes `true`;
- `AutoClimbAngle` is removed, because it is replaced by `MaxGazeAngle`;
- the new keys are added, with `SettingsVersion: 2`;
- every other value you set is kept.

The old file is kept as `EasyLadders.cfg.v1.bak`, and the log lists what changed. This happens once. Change the
two settings back afterwards if you want them.

## Key modes

| | Classic (`ClassicKeys: true`, default) | Traversal (`ClassicKeys: false`) |
|---|---|---|
| W on a ladder | Up | Keep going the way you got on: up from the foot, down from the top |
| S on a ladder | Down | Back toward where you got on |
| No key | Stop | Stop |
| Getting off where you got on | S at the foot of a climb up, W at the top of a climb down | S |
| Walk-into (`AutoClimb: true`) | Only ladders going up. To go down, look down and press X. | Both directions. Walking forward into the top of a ladder starts the descent, and holding W keeps descending. |

In both modes the camera does not matter on a ladder, and a change of key reverses at once.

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

**Looking around before you press X.** The game keeps your view pitch when you get off a ladder. It does not
snap your head back level, so what you see is what the mod uses.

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
- Highlight the ladder X would take, before you press it.

## Licence

MIT. Copyright (c) 2026 Tony Kay. See [LICENSE](LICENSE).
