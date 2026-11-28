# In-game test checklist (0.2.0)

`./verify` proves the mod compiles in the game, passes the loader's security check, and patches methods that
exist. Behaviour can only be checked in the game.

## Setup

1. Run `./deploy`, enable "Easy Ladders" in the launcher, and allow Reflection and IO.
2. Set `DebugLog: true` in `EasyLadders.cfg` for the first session. Then each press of X logs:
   - your gaze pitch;
   - the ladder your view was closest to, how far off it was in degrees, and how far away it was;
   - why it did or did not start, for example `LookDown`, `NotLookedAt`, `TooFar` or `WrongLevel`.
3. Watch the log:

   ```
   grep -n "Easy Ladders\|Exception" output_log.txt
   ```

**On load, expect:**
- `Easy Ladders 0.2.0 loaded.`
- a `settings:` line with `ClassicKeys=True` and `AutoClimb=False`
- `Harmony patches applied.`
- on the first first-person frame, `interact key X is not bound to any game input.`

**These lines must never appear:**
- `(not applied)`
- `threw and falls back to vanilla`
- `bootstrap step ... failed`
- `starting a ladder climb failed`
- `expected exactly one Vector3.Dot`
- any exception whose stack mentions `EasyLadders`

## Settings migration (once, on the first 0.2.0 start)

| # | Setup | Expect |
|---|---|---|
| M1 | The 0.1.0 `EasyLadders.cfg` (all 0.1.0 defaults) is in place | Log shows `settings: AutoClimb true -> false ...`, `ClassicKeys false -> true ...`, `AutoClimbAngle is no longer used and was removed`, and `updated ... to version 2 (old file kept as ...EasyLadders.cfg.v1.bak)`. The file now starts with `SettingsVersion: 2`. It has `MaxGazeAngle` and `DownGazePitch`, and no `AutoClimbAngle`. |
| M2 | Relaunch | No migration lines. The settings line is unchanged. |
| M3 | Set `AutoClimb: true`, save, wait 3 s | `settings changed:` with `AutoClimb=True`. A relaunch keeps it. |

## Per boat (Type VIIC first, then VIIB, VIIC/41, Type IX, Type II)

The conning-tower stack is control room → conning tower (ladder 1) → bridge (ladder 2). The junction is the
conning-tower floor, where the top of ladder 1 meets the foot of ladder 2.

| # | Where | Do | Expect |
|---|---|---|---|
| 1 | Control room, 1 m from the ladder | Look at the ladder (level or up), press X | Climb up starts |
| 2 | Same, standing right against the rungs | Look at the ladder, press X | Climb up starts. In 0.1.0 walk-into never fired here. |
| 3 | Same | Look at the floor (more than 30° down), press X | Nothing. Debug: `LookUpOrAhead` |
| 4 | Same | Look away from the ladder (sideways), press X | Nothing. Debug: `NotLookedAt` |
| 5 | On ladder 1 | Look around, up, down, sideways, behind, while holding W | Steady climb up, no slowdown |
| 6 | On ladder 1 | Release W | Stops at once |
| 7 | Halfway up | Hold S | Reverses at once, climbs down |
| 8 | Halfway up | Hold S to the bottom | Off the ladder, standing in the control room. Walking works at once. |
| 9 | **Junction** (just arrived from ladder 1) | Look up at ladder 2, press X | Climb to the bridge. Not back down ladder 1. |
| 10 | **Junction** | Look straight ahead at ladder 2, press X | Climb to the bridge |
| 11 | **Junction** | Look down into the hatch (more than 30° down), press X | Climb down ladder 1 |
| 12 | **Junction** | Note whether your view pitch is the same right after getting off ladder 1 as during the climb's last moment | Expected: no snap to level (the game keeps it) |
| 13 | **Junction**, tower hatch closed (locked) | Look up at ladder 2, press X | Nothing, the same as clicking. Open the hatch first. |
| 14 | On ladder 1 going down (from the junction) | W | Climbs back up. At the top you get off at the junction. |
| 15 | On ladder 1 going down | S, then release | Descends, then stops |
| 16 | Bridge (exterior), at the tower hatch | Look down into the hatch, press X | Climb down ladder 2 starts |
| 17 | Bridge, at the tower hatch | Look level, press X | Nothing. Debug: `LookDown` |
| 18 | Bridge, between the tower hatch and the outside ladder to the deck | Look down at each in turn, press X | The one you look at |
| 19 | Main deck, foot of the outside ladder | Look at it, press X | Climb to the bridge |
| 20 | Every other ladder on the boat | Rows 1, 7 and 8 | As above |

## Key modes and walk-into

| # | Setup | Do | Expect |
|---|---|---|---|
| 21 | `ClassicKeys: false` | Climb down from the junction (X looking down), hold W | Keeps descending. S climbs back out to the junction. |
| 22 | `ClassicKeys: false` | Climb up from the control room, hold S halfway | Back down to the control room |
| 23 | `AutoClimb: true` (ClassicKeys default) | Walk into the control-room ladder holding W, looking at it | Climb up starts within about 0.6 m, also when you are already right against it |
| 24 | `AutoClimb: true` | Walk into the tower hatch on the bridge looking down | Nothing (`ClassicKeysDownLadder`). X still works. |
| 25 | `AutoClimb: true`, `ClassicKeys: false` | Walk into the tower hatch looking down, keep W | Descends, and keeps descending while W is held |
| 26 | `AutoClimb: true` | Arrive at the junction holding W, looking up at ladder 2 | After `RetriggerDelay` (0.5 s), climbs on up. It never goes back down ladder 1 (disarmed until you step away). |
| 27 | `InputDrivenClimbing: false` | Climb | Vanilla camera-relative climbing comes back |

## Queue and crew

| # | Do | Expect |
|---|---|---|
| 28 | Order a crewman up a ladder, then press X at it | You queue at the start point, as when clicking. You climb when he is clear. |
| 29 | `AutoClimb: true`, walk into a ladder a crewman is on | No climb (`Occupied`). Walk-into never queues. |
| 30 | While queued, hold S | Unverified: you either leave the queue or stay queued until he is clear. Record which. |
| 31 | Watch crewmen use ladders with the mod on | Unchanged: normal speed, no stops at rungs |
| 32 | Interface shown (FPP Show UI held), press X at a ladder | Nothing starts |

## Multiplayer (Uboats: Coop Multiplayer)

| # | Who | Do | Expect |
|---|---|---|---|
| 33 | Host with Easy Ladders | Rows 1, 9, 11 and 16 | As single player. The joiners see the host climb normally. |
| 34 | Joiner with Easy Ladders, host without | Rows 1, 9, 11 and 16 on the shared boat | As single player. The joiner's `multiplayer.log` shows `You started LadderUseActionFPP ... (click)`. The host sees the joiner's officer climb. |
| 35 | Joiner | Climb to the bridge through the tower hatch, then back down | The hatch state matches on the host and the other joiners |
| 36 | Joiner | Stand on a ladder with no key held for 20 s | No `kugler: ... cannot walk` unstick in `multiplayer.log` |
| 37 | Joiner | Type an X in the co-op chat or journal | No climb starts |

## Tuning

- **Too strict:** if X misses a ladder you are plainly looking at, raise `MaxGazeAngle`.
- **Wrong ladder at a junction:** if it picks the ladder down when you meant up, raise `DownGazePitch`. If you
  have to look too steeply to go down, lower it.
- **What the log shows:** the `[debug] interact key: ...` line gives the measured pitch and angle. The
  `[debug] ladder ...` lines give each ladder's start and end, for reports.
