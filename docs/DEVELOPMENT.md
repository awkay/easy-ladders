# Development

The game runs under CrossOver, so nothing here launches it. `./verify` catches everything that can be checked
offline: anything that would stop the mod compiling, passing the loader's security check, or patching.
Behaviour is checked in the game, with [TESTING.md](TESTING.md).

## Layout

| Path | What |
|---|---|
| `mod/` | The shippable mod folder: `Manifest.json`, `Preview.png`, `Source/`. `./deploy` copies exactly this. |
| `mod/Source/Core/` | Pure logic: settings file, start rules, arming, climb input. No UnityEngine, game or Harmony types; enforced. C# 7.0. |
| `mod/Source/Game/` | Adapters: bootstrap, settings IO, ladder registry, the climb starter, and four Harmony patch classes (one target each). |
| `tests/EasyLadders.Tests/` | xUnit tests over `mod/Source/Core` (linked source, current .NET). |
| `tools/PatchVerifier/` | Offline compiler and verifier (.NET 11 console app), taken from the author's Damage Control mod. |
| `tools/preview/make_preview.py` | Draws `mod/Preview.png`. |
| `build/ModCompile.csproj` | MSBuild compile of `mod/Source` with the loader's references, for IDEs and fast feedback. |
| `verify`, `deploy` | Entry-point scripts. Output is plain text with no colors. |

## `./verify`

1. **Build the verifier.**
2. **Generate props.** `PatchVerifier refs` writes `build/generated/GameCompile.props`. It mirrors the loader's
   references, language version (C# 7.0), defines, warning level and unsafe setting.
3. **MSBuild compile.**
4. **Game-exact compile and verify.** `PatchVerifier all`:
   - compiles with Roslyn 2.10, the game's own version, with the loader's options;
   - compiles `Source/Core` alone against the base class library (Core purity);
   - checks the manifest and the mod folder layout;
   - runs the game's `Trivial.CodeSecurity` check with the loader's restriction set for the manifest's
     permissions;
   - resolves every `[HarmonyPatch]` target exactly as Harmony 2.2.2 does. It checks the patch method shapes and
     the `__instance` and `___field` injections and their types. It flags Burst and inlining risks. It requires a
     `Cleanup` fail-safe on every patch class.
   - **transpiler anchors:** every transpiler class declares
     `[ExpectedCall("UnityEngine.Vector3", "Dot", 1)]`. The verifier decodes the target method's IL from the
     game DLL and requires exactly that many calls. A game update that changes the climb code fails here, not
     in the game.
5. **Unit tests.**

Game path: `UBOAT_MANAGED=/path/to/UBOAT_Data/Managed`, or `-p:UboatManaged=...` for `dotnet build`.

## How it works

### Patches

| Patch class | Target | Kind | Purpose |
|---|---|---|---|
| `FppClimbInputPatch` | `FPPCameraController.ParseInputsFPPMode` | prefix, transpiler, postfix | The transpiler swaps the one `Vector3.Dot(link.forward, camera-relative input)` for `TravelDot`. When the local player is climbing with `LadderUseActionFPP`, `TravelDot` returns the mod's value from W/S (+1 on, -1 back, 0 hold). Otherwise it returns the original dot product. The game's own smoothing, backwards playback and "back past the start = abort" logic are untouched. The prefix also marks "first-person input parsed this frame". |
| `FppLadderDetectPatch` | `FPPCameraController.DetectOffMeshLinks` | postfix | The interact key (look and press) and the opt-in walk-into, once per first-person frame, on every deck. Reads `___mainCamera` for the gaze. Starts climbs through `ClimbStarter`. |
| `LadderRungDirectionPatch` | `LadderUseActionFPP.UpdateAction` | postfix | For the local player only, `OffMeshLinkTraverseDirection` = 1 while W or S is held and 0 with no key. The climb carries on through rungs or parks at the next one, and never switches to the reverse animation. It replaces the game's own value, which maps W/S to world up/down and would fight a W-held descent. |
| `LadderReverseAnimationPatch` | `NavMeshLadder.TraverseUpdate` | postfix | Read-only. It notes whether the local climber is in the ladder's reverse animation, so the input sign can be flipped if something else put them there. |

Every patch body is wrapped. If one throws, it is logged once and stays vanilla for the session. Each class's
`Cleanup` keeps one unresolvable target from stopping the others from being applied.

### Key mapping (`Core/Climb/ClimbInput`)

`DesiredProgress(axis, leadsUp, classicKeys)` is the single mapping. It returns +1 to go on toward the link's
end, -1 to go back toward its start, and 0 to hold. The direction the player entered is the link's own
direction: each ladder has one link (and one activator) per direction, and a climb always starts at a link's
start. So `leadsUp` doubles as the entered direction.
- **`ClassicKeys: true` (default since 0.2.0):** the game's world mapping. W = up and S = down, so on a ladder
  that leads down W = -1 and S = +1.
- **`ClassicKeys: false`:** W = +1 and S = -1 on every ladder.

Both systems that steer the climb are fed from this one value:
- the per-frame playback value, through the transpiled dot product. A negative value scrubs the climb backwards.
- the rung-stop direction: 1 when the value is non-zero, 0 when it is zero.

Going back is done by scrubbing backwards, never by the ladder's reverse animation, so the two cannot ask for
different animations. Scrubbing back past normalized time 0 triggers the game's own `CloseOffMeshLink(abort:
true)` → `NavMeshLadder.TraverseAbort`, which warps the climber to the link's animation origin and parents them
to the start side. With `ClassicKeys`, walk-into skips ladders that lead down (verdict `ClassicKeysDownLadder`).
Only the interact key starts those.

### Starting a climb

`ClimbStarter` takes the `LadderUseActionFPP` template from the ladder activator's own action list
(`Activator.GetActionInfos`). It requires the same checks a click passes: action state at least `Utility`,
`CanStartNormalActions`, and nothing already pre-starting. It then runs the click sequence: `Duplicate`,
`IsDirectPlayerOrder = true`, `ActionQueue.PreStartAction`, `AddCharacter`, `ResetAndAddPreStarted`.
The mod never calls `SetOffMeshLink` and never warps the character. The game's action decides everything else:
hatch lock, conning-tower variant, height check, and the queue behind crewmen.

### Picking the ladder (pure, `Core/Climb/StartRules`)

Each ladder activator, one per direction, gives one candidate: the link's start and end and the link's forward
vector. They come from the link transforms, in the interior-camera space. The eye position and the gaze are the
interior camera's position and forward. The game itself steers ladder climbs with that camera against
`CurrentLink.transform.forward`, so links and camera share a space. A candidate is chosen in four steps.

1. **Level.** The link start must be within 1.2 m of the feet, taken as eye height minus 1.6 m.
2. **Reach.** The link start must be within `InteractDistance` (X) or `AutoClimbDistance` (walk-into) of the
   eye, horizontally.
3. **Direction gate.** A gaze pitch at or below -`DownGazePitch` (default 30°) selects only ladders that lead
   down. Anything higher, level or up, selects only ladders that lead up.
4. **Aim.** The aim angle must be at most `MaxGazeAngle` (default 45°). The aim angle is the smallest angle
   between the gaze and the ladder's aim segment, sampled at 25 points. The aim segment is the link moved
   0.35 m along the link forward (toward the rungs), with the part next to its start left out:
   - for a ladder going up, the bottom 1.0 m, because the foot of a ladder up is where a ladder down begins;
   - for a ladder going down, the top 0.3 m, so the segment starts just inside the hatch.

The candidates that pass are tried in order of aim angle, then reach. The game's own `GetState` can still
refuse one: a locked hatch, a different conning-tower variant, or a height difference of 1.75 m or more.

**Walk-into** (`AutoClimb`, off by default) uses the same four steps with `AutoClimbDistance`. It also needs:
- W held;
- `RetriggerDelay` passed since the player was last on a link;
- the ladder armed and nobody on it;
- with `ClassicKeys`, a ladder that leads up (verdict `ClassicKeysDownLadder` otherwise).

Getting off a ladder disarms that link and its reverse until the player moves more than
`AutoClimbDistance + 0.35 m` away or onto another deck. The interact key ignores arming, cooldown and occupancy,
so it queues behind a crewman as a click does.

**Ladder geometry.** Type VIIC, read from `uboat.interiors.type-viic`. VIIB and VIIC/41 are identical.

| Link | Start | End | Forward |
|---|---|---|---|
| Control Room → Conning Tower (up) | (-0.37, 100.03, 3.36) | (-0.18, 102.69, 3.36) | +x |
| Conning Tower → Control Room (down) | (-0.18, 102.69, 3.36) | (-0.37, 100.03, 3.36) | +x |
| Conning Tower → Observation (up) | (-0.62, 102.51, 3.34) | (0.29, 105.07, 3.09) | +x |
| Observation → Conning Tower (down) | (0.29, 105.07, 3.09) | (-0.62, 102.51, 3.34) | +x |
| Observation → Deck (down) | (0.28, 105.06, 1.62) | (1.34, 103.15, 1.28) | -x |
| Deck → Observation (up) | (1.34, 103.15, 1.28) | (0.28, 105.06, 1.62) | -x |

Facts that follow from this geometry:
- `animationOrigin` equals the link transform on every one of these ladders.
- Both directions of a ladder have the same forward, pointing at the rungs.
- `TraverseFinish` puts the player on the start of the reverse link (its `animationOrigin`).
- At the junction the top of ladder 1 and the foot of ladder 2 are 0.44 m apart horizontally.

Type IIA has the same layout, rotated. One of its links has an `animationOrigin` 0.65 m away from the link
transform. That is why the mod measures from the link start and end, not from `animationOrigin`. The unit tests
use this geometry, and extracting it again needs UnityPy, which is not part of the repo.

**Gaze sweep at the junction, facing the ladders (+x).**
- **Up:** from -25° to +75° pitch, the ladder up is picked with a 13–34° aim angle.
- **Down:** from -35° to -85°, the ladder down is picked with a 45–0° aim angle.
- **Why the direction gate exists:** without it, the lower part of the ladder up would beat the hatch at -45°
  to -75°.

### Why 0.1.0 failed in the game

- **"Walk-into never fires once you are standing at the ladder."** 0.1.0 required the link start to be within
  35° of straight ahead, except within 0.15 m. The link start lies about 0.35 m out from the rungs: it is where
  the climber's body stands, and the rungs are 0.35 m further along the link forward. A player standing between
  the start and the rungs, or arriving from the side, has the start beside or behind them. So the facing check
  failed on every frame.

  Only a straight approach from in front passed through the 35° cone before reaching the start. That explains
  "too close". "Too quickly" is not fully explained. The likely cause is the same geometry when you arrive at
  an angle.

  0.2.0 does not use the direction to the start point at all.
- **"At the junction it always went back down ladder 1."** Both 0.1.0 paths ranked candidates by distance to
  the start point. After ladder 1, `TraverseFinish` puts you exactly on the start of ladder 1's way down (0 m),
  and the foot of ladder 2 is 0.44 m away, so the interact key always chose the way down.

  Walk-into disarmed ladder 1 until you stepped 0.95 m away. Coming back, the nearer start again belonged to
  ladder 1, or ladder 2's start was beside or behind you (the facing problem above).

  0.2.0 ranks by what you look at, and gates up and down by gaze pitch. The unit tests use the junction geometry.

## Game facts relied on (UBOAT 2026.1 decompile)

- `FPPCameraController.Update`, every frame in first person, in this order: `TraverseUpdate` when on a link,
  `ParseInputsFPPMode` (only when the cursor is hidden and the character is alive), `DetectOffMeshLinks`.
  `MovementControlledByAnimation` resets `offMeshLinkTravelDirection` to 1 whenever it changes, so a new
  climb never starts with a stale negative direction.
- `ParseInputsFPPMode` on a link: it blends the dot value into `offMeshLinkTravelDirection`, weighted by the
  animator float `Interactivity`. In non-interactive phases (getting on and off) it keeps the current sign.
  A positive value sets `Animator.speed` (only below 1.5: the action starts at speed 2 until the first rung).
  A negative value steps the animator backwards, and `CloseOffMeshLink(abort: true)` runs once the climb
  animation's normalized time drops below 0. `NavMeshLadder.TraverseAbort` then warps the character to the
  link's animation origin.
- `NavMeshLadder.OffMeshLinkStop`, called from animation events at the rungs, reads
  `OffMeshLinkTraverseDirection`: 0 parks the climber (`Ladder Idle`), 1 means the forward animation and -1
  the reverse one. Vanilla `LadderUseActionFPP.UpdateAction` sets it from W/S every frame and negates it on
  ladders that lead down.
- **Orientation at the start of a climb.** `NavMeshLadder.GoThrough` snaps the character's position and rotation
  (navigator transform and agent) to the link's `animationOrigin`, which defaults to the link's own transform. It
  also turns agent rotation off. The first-person camera rides the head, and while movement is animation-driven
  mouse yaw is clamped to ±40° around the head. On the Type VII and IIA ladders the animation origin faces the
  rungs in both directions (the geometry table above), so you climb down facing the ladder.
- **Look pitch survives getting off.** `fppY`, the first-person pitch (−80° up to +65° down), is only changed
  by mouse input and clamping. The `MovementControlledByAnimation` setter resets the agent's yaw when a climb
  ends, not the pitch. The head rotation is rebuilt from `fppX`/`fppY` every LateUpdate, and `fppX` decays
  smoothly into body yaw. So the gaze when X is pressed is where the player is looking.
- The two directions of a ladder share one navigator queue (`secondSide`). `IsOccupied` therefore covers both.
- `LadderUseActionFPP.GetState` hides the action when the ladder's hatch is locked, when the conning-tower
  variant does not match, when the character is not impersonated, or when the height difference to the link
  is 1.75 m or more (0.7 m with `strictCheck`).
- Default bindings, read from the `InputAxis` assets in `resources.assets`: E is bound to `Select` and to
  `Stadimeter - Up`. X is unbound.

## Not verified offline

- **Feel:** start distance, facing, how the controls feel, and the animation looking right after an immediate
  reversal.
- **`Interactivity`:** whether the curve leaves enough of each climb interactive for W/S to act at once. This
  is the game's own weighting.
- **Interior camera in the ladder space:** that `MainCamera.InteriorCamera` is in the same space as the
  links on the exterior bridge too. Vanilla relies on it for the ladder dot product there, but only for
  directions.
- **Constants:** the 1.6 m eye height and the 0.35 m rung offset are estimates from the geometry. Type IX is
  DLC and was not available to extract.
- **Behaviour in the game:** Harmony applying the transpiler at run time, and `[Inject]` fields being filled
  after the scene loads.
