# In-game test checklist

`./verify` proves the mod compiles in the game, passes the loader's security check, and patches methods that
exist. Behaviour can only be checked in the game.

## Setup

1. Run `./deploy`, enable "Easy Ladders" in the launcher, and allow Reflection and IO.
2. Set `DebugLog: true` in `EasyLadders.cfg` for the first session. The `[debug]` lines give each ladder's
   distance, angle and height as seen from the player, and the reason a walk-into did not start, for example
   `TooFar`, `NotFacing` or `Disarmed`.
3. Watch the log:

   ```
   grep -n "Easy Ladders\|Exception" output_log.txt
   ```

**On load, expect:**
- `Easy Ladders 0.1.0 loaded.`
- a `settings:` line with the defaults
- `Harmony patches applied.`
- on the first first-person frame, `interact key X is not bound to any game input.`

**These lines must never appear:**
- `(not applied)`
- `threw and falls back to vanilla`
- `bootstrap step ... failed`
- `starting a ladder climb failed`
- `expected exactly one Vector3.Dot`
- any exception whose stack mentions `EasyLadders`

Launch the game a second time. That launch loads the cached, security-checked assembly, and the `loaded` line
must appear again.

## Per boat: Type VII and Type IX

Run every row on each boat. In the result column, note anything that feels wrong: start distance, the camera
snapping, stuttering, or getting off at the wrong place.

| # | Where | Do | Expect |
|---|---|---|---|
| 1 | Control room, foot of the conning-tower ladder | Walk at it holding W, facing it | Climb starts by itself at about 0.6 m |
| 2 | Same | Walk past it sideways within 0.6 m | No climb (`NotFacing`) |
| 3 | Same | Approach with W not held, then stand still | No climb. Pressing X starts it. |
| 4 | Same, facing away, 1-1.5 m off | Press X | Climb starts |
| 5 | On the ladder | Look around, up, down, sideways, behind, while holding W | Steady climb, no slowdown or reversal |
| 6 | On the ladder | Release W | Stops at once and stays put |
| 7 | Halfway up | Hold S | Reverses immediately, not at the next rung |
| 8 | Halfway up | Hold S until the bottom | Off the ladder, standing at the start point. Walking works at once. |
| 9 | Halfway up | W again after some S | Climbs on |
| 10 | Top of the climb | Keep holding W | Gets off normally, the way down does not start, and you can walk on |
| 11 | Conning tower, top of the lower ladder | Walk back at it with W | Climb down starts. W goes down, S goes back up. |
| 12 | Conning tower, foot of the upper ladder (tower hatch open) | Walk at it with W | Climbs to the bridge |
| 13 | Same, tower hatch closed (locked) | Walk at it / press X | Nothing, the same as clicking: a locked hatch hides the ladder action. Open the hatch first. |
| 14 | Bridge (exterior deck), at the tower hatch | Walk at the hatch with W | Climb down starts. This is the case vanilla's walk-into never covered. |
| 15 | Bridge | Climb down part way, hold S | Back on the bridge |
| 16 | Every other ladder (Type IX: the second hatch ladders, torpedo loading hatches if climbable) | Rows 1, 7, 8 and 10 | As above |
| 17a | Top of any ladder that leads down (conning tower, bridge hatch) | Walk forward into it holding W, keep W held | The descent starts and continues all the way down; no stall, no reversal |
| 17b | Same, halfway down | Release W | Stops |
| 17c | Same, halfway down | Hold S | Reverses at once and climbs back out; past the start you are standing at the top where you got on |
| 17d | Same, halfway down | S briefly, then W again | Back up a little, then down again |
| 17e | Start of a descent | Note which way the body and camera turn when the climb starts | Record it (facing the ladder, or facing away?). It decides how W-forward feels on the way down. |
| 17f | Set `ClassicKeys: true` (or `classic_keys: true`), save, wait 3 s. Top of a down ladder | Walk into it with W | Nothing starts (`[debug] ... ClassicKeysDownLadder`) |
| 17g | Classic mode, same place | Press X, then hold S | Descent starts on X; S climbs down, W climbs back up, nothing = stop |
| 17h | Classic mode, foot of an up ladder | Walk into it with W, hold W, then S halfway | Climbs up on W; S goes back down to the foot |
| 18 | Any ladder | Set `InputDrivenClimbing: false` | Vanilla camera-relative climbing comes back |
| 19 | Any ladder | Set `AutoClimb: false` | Walking into it does nothing, X still works |

## Queue and crew

| # | Do | Expect |
|---|---|---|
| 20 | Order a crewman up a ladder, then walk into it while he climbs | No climb (`Occupied`): walk-into never queues behind a crewman |
| 21 | Same, press X | You queue at the start point, as when clicking. You climb when he is clear. |
| 22 | While queued, hold S | Unverified: you either leave the queue or stay queued until he is clear. Record which. |
| 23 | Watch crewmen use ladders with the mod on | Unchanged: normal speed, no stops at rungs |
| 24 | Time compression while standing at a ladder holding W | Nothing starts |
| 25 | Interface shown (FPP Show UI held), pointer over a ladder, press X | Nothing starts |

## Multiplayer (Uboats: Coop Multiplayer)

| # | Who | Do | Expect |
|---|---|---|---|
| 26 | Host with Easy Ladders | Rows 1, 5, 7, 8 and 14 | As single player. The joiners see the host climb normally. |
| 27 | Joiner with Easy Ladders, host without | Rows 1, 5, 7, 8 and 14 on the shared boat | As single player. The joiner's `multiplayer.log` shows `You started LadderUseActionFPP ... (click)`. The host sees the joiner's officer climb. |
| 28 | Joiner | Climb to the bridge through the tower hatch, then back down | The hatch state matches on the host and the other joiners |
| 29 | Joiner | Stand on a ladder with no key held for 20 s | No "kugler: ... cannot walk" unstick in `multiplayer.log` |
| 30 | Joiner | Type an X in the co-op chat or journal | No climb starts |
| 31 | Host and joiner, both with the mod | Both climb the same ladder one after the other | Second one queues (X) or is refused by walk-into while occupied |

## Tuning

If walk-into feels late or eager, change `AutoClimbDistance` and `AutoClimbAngle` while playing. The file is
re-read within a few seconds. The `[debug] walk-into: nearest ladder ...` lines show the measured values.
Report any ladder whose `start-to-link` distance in the `[debug] ladder ...` line is more than about 0.3 m. On
such a ladder the start point the mod measures from may not be where the climb animation begins.
