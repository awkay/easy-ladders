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
| `FppLadderDetectPatch` | `FPPCameraController.DetectOffMeshLinks` | postfix | Walk-into and the interact key, once per first-person frame, on every deck. Starts climbs through `ClimbStarter`. |
| `LadderRungDirectionPatch` | `LadderUseActionFPP.UpdateAction` | postfix | For the local player only, `OffMeshLinkTraverseDirection` = 1 while W or S is held and 0 with no key. The climb carries on through rungs or parks at the next one, and never switches to the reverse animation. It replaces the game's own value, which maps W/S to world up/down and would fight a W-held descent. |
| `LadderReverseAnimationPatch` | `NavMeshLadder.TraverseUpdate` | postfix | Read-only. It notes whether the local climber is in the ladder's reverse animation, so the input sign can be flipped if something else put them there. |

Every patch body is wrapped. If one throws, it is logged once and stays vanilla for the session. Each class's
`Cleanup` keeps one unresolvable target from stopping the others from being applied.

### Key mapping (`Core/Climb/ClimbInput`)

`DesiredProgress(axis, leadsUp, classicKeys)` is the single mapping. It returns +1 to go on toward the link's
end, -1 to go back toward its start, and 0 to hold. The direction the player entered is the link's own
direction: each ladder has one link (and one activator) per direction, and a climb always starts at a link's
start. So `leadsUp` doubles as the entered direction.
- **Default:** W = +1 and S = -1 on every ladder.
- **`ClassicKeys`:** the game's world mapping. On a ladder that leads down, W = -1 and S = +1.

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

### Walk-into decision (pure, `Core/Climb/StartRules`)

Each ladder activator, one per direction, gives one candidate. The candidate is measured from the link's start
transform, converted into the character's virtual scene, and expressed in the character's own frame: horizontal
distance, height difference and facing angle. A climb starts when all of these hold:
- forward input is at least 0.5;
- input is free: the cursor is hidden, no UI is shown, there is no input blockade or focused text field, and time
  is not compressed;
- the player is idle: no action, not on a link, no animation-driven movement, not interacting;
- `RetriggerDelay` has passed since the player was last on any link;
- the start point is within 1.2 m in height;
- it is within `AutoClimbDistance` horizontally;
- it is within `AutoClimbAngle` of straight ahead, unless the player is within 0.15 m of it;
- the ladder is armed;
- nobody is on the ladder.

Getting off a ladder disarms that link and its reverse. The player is then standing on a start point. The
ladder re-arms when the player moves more than `AutoClimbDistance + 0.35 m` away or onto another deck. The
interact key skips facing, input, arming, cooldown and occupancy, so it can queue behind a crewman as a click
does.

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
  mouse yaw is clamped to ±40° around the head. So the view turns with the body to whatever way the animation
  origin faces. Whether that faces the ladder when going down depends on per-ladder scene data that the
  decompile does not contain. TESTING row 17e records it.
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
- **Start point:** whether the link start transform is the right point to measure from on every ladder. The
  `[debug]` line reports how far it is from the link object.
- **Behaviour in the game:** Harmony applying the transpiler at run time, and `[Inject]` fields being filled
  after the scene loads.
