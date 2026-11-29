# Rural Rumble Acceptance Tests

Completion criteria for each feature, written from the design documents (GDD, COMBAT_SPEC, CONTROLS, STYLE_GUIDE, ARCHITECTURE, DECISION_LOG). Owned by QA & Testing.

- Tests follow the spec, not the code. When they disagree, the test keeps the spec and QA reports the mismatch.
- Thresholds, speeds and timings are read from `CombatTuning` in tests, never hard-coded. The exceptions are the layout numbers ARCHITECTURE states (arena rects, spawn points, camera sizes).
- Passing tests do not prove the game feels right. Every feature lists the human playtest checks it still needs.

How to run (Editor open, `unity status` = ready):

```
unity command test run --mode editmode --async_tests true --project-path "C:\Users\theke\Rural Rumble"
unity command test run --mode playmode --async_tests true --project-path "C:\Users\theke\Rural Rumble"
unity command test status --project-path "C:\Users\theke\Rural Rumble"
```

Run both suites with `--async_tests true` and poll `test status` until it says "completed" (EditMode first, then PlayMode). A synchronous `--mode PlayMode` call reported 0 tests. A newly written test file may not be imported until the Editor refreshes; if a new test is missing from the count, refresh (`unity command script eval --code "UnityEditor.AssetDatabase.Refresh(); return 1;"`) and run again.

Legend: **Auto** = covered by an automated test. **Human** = needs playtesting. **Gap** = the spec doesn't define it, so the test checks the current behavior and the question goes to the designer.

---

## Movement Slice

Scope: Standing, Walking and Running only (COMBAT_SPEC State Definitions; D-001, D-020), the walkable band and obstacles (ARCHITECTURE 3.1, D-018), the match camera (D-017), and Match.unity assembly (ARCHITECTURE 4.4, D-022).

Test files: `Assets/Tests/EditMode/Movement/*.cs` (helpers in `Assets/Tests/EditMode/Support/`) and `Assets/Tests/PlayMode/*.cs`.

Last run: 2026-10-31 (with the combat-core slice; see that section). Movement tests all pass. Rows were updated for D-027 (narrowed band, blocking, obstacle damage) and D-029 (three walk speeds), and for the CPU brain that replaced the idle stand-in.

### M1. Eight-way walking (D-001, CONTROLS.md)

| # | Criterion | Source | Test(s) | Type |
|---|---|---|---|---|
| M1.1 | The stick maps to exactly 8 directions; each 45° sector snaps to its nearest direction | D-001, CONTROLS | `MoveDirectionTests.Quantize_FullStick_*`, `Quantize_AngledStick_*` | Auto |
| M1.2 | Stick inside the deadzone (`moveDeadzone`, radial) = no direction; the wrestler stays Standing | ARCHITECTURE 4.1, 5 | `MoveDirectionTests.Quantize_InsideDeadzone_*`, `Quantize_JustOutsideDeadzone_*`, `Wrestler_StickInsideDeadzone_StaysStanding` | Auto |
| M1.3 | Horizontal walking moves at `walkSpeedHorizontal`, depth at `walkSpeedDepth` | ARCHITECTURE 5 | `WalkingTests.Walk_Horizontal_*`, `Walk_Depth_*` | Auto |
| M1.4 | Diagonals move at `walkSpeedDiagonal` along the horizontal:vertical speed ratio (three separate walk speeds) | D-029 | `WalkingTests.Walk_Diagonal_UsesDiagonalSpeedAlongAxisRatio`, `Walk_Diagonal_SpeedIsTunable`; defaults in `TuningDefaultsTests` | Auto |
| M1.5 | Releasing the stick returns to Standing and stops movement | COMBAT_SPEC Standing | `WalkingTests.Walk_Release_ReturnsToStandingAndStops` | Auto |
| M1.6 | Keyboard WASD moves the player through `PlayerInputSource` | D-019, ARCHITECTURE 4.1 | `MovementSliceSceneTests.PlayerInput_Keyboard_WalksAndRuns` (test keyboard, CPU silenced) | Auto |
| M1.7 | Gamepad left stick and D-pad move the player | CONTROLS | none | **Human** |
| M1.8 | Walk speeds, depth speed and deadzone feel right | D-005 starting points | none | **Human** |

### M2. Arena bounds and obstacles (ARCHITECTURE 3.1, D-018)

| # | Criterion | Source | Test(s) | Type |
|---|---|---|---|---|
| M2.1 | Feet stay inside the walkable band on all four sides, minus the feet box. The real band is x 1.5–34.5, y −17.3333 to −12.25 (D-048 layout; D-027 inset of the ends kept) | 3.1 rect table, D-027 | Clamping rule: `WalkingTests.Walk_ClampsTo{Left,Right,Front}Edge`, `Walk_ClampsToBackWall`, `Walk_DiagonalIntoCorner_*` (on the movement-slice band fixture `SliceArena`, x 0–26.6667); band numbers: M2.7; corners on the real prefab: M2.13 | Auto |
| M2.2 | Truck footprint blocks walking from its reachable sides (right, front) | 3.1 | `ObstacleTests.Truck_BlocksFromTheRight`, `Truck_BlocksFromTheFront` | Auto |
| M2.3 | Pool footprint blocks walking from its reachable sides (left, front) | 3.1 | `ObstacleTests.Pool_BlocksFromTheLeft`, `Pool_BlocksFromTheFront` | Auto |
| M2.4 | Walking along or diagonally into a face slides without snagging, including at the corners; the feet never enter an obstacle | 3.1 | `ObstacleTests.*Slide*`, `*Diagonal*`, `Truck_DiagonalStraightAtCorner_*` (checked every tick) | Auto |
| M2.5 | Blocking still works with a non-zero feet depth | D-005 tuning | `ObstacleTests.Obstacles_WithFeetDepth_StillBlockAndSlide` | Auto |
| M2.6 | Pushing into a wall keeps the wrestler Walking in place | implementation | `WalkingTests.Walk_PushingIntoWall_StaysWalkingInPlace` | Auto, **Gap** |
| M2.7 | `Arena.prefab` markers produce exactly the 3.1 rects (D-048: one band at x 1.5–34.5, y −17.3333 to −12.25; truck x −2.7667–5.6, y −13.8834 to −12.25; pool x 29.9–39.2333, y −14.7333 to −12.25) | 3.1, D-027, D-047, D-048 | `ArenaPrefabTests.ArenaPrefab_MarkersBuildTheDocumentedRects`; also checked from the live scene in `MovementSliceSceneTests.Match_Builds*` | Auto |
| M2.8 | A huge `dt` is clamped to `maxTickStep`; even a raised clamp cannot tunnel through the truck or pool | D-021 Tick | `TickStepTests.*` | Auto |
| M2.9 | The truck and pool footprint depths match where the art reads as solid (feet don't overlap or float off the sprites); since D-047 a run toward the truck's grille or the pool's wall at about their sprites' height crashes. D-048: both footprints now fill the band from the back wall to the truck's front tire / the pool's base, so there is no lane behind either; the lanes in front (2.9 units at the truck, 2.1 at the pool) feel usable | 3.1 ("playtesting should confirm"), D-047, D-048 | none | **Human** |
| M2.10 | Edge behavior looks right: wrestlers stop at the trailer, front edge and sides without looking cut off or stuck | 3.1 | none | **Human** |
| M2.11 | Depth sorting: a wrestler in front of or behind the truck or pool draws on the correct side of it | 3.1, 4.2 Depth sorting | none | **Human** |
| M2.12 | On the real `Arena.prefab` geometry (D-048 layout, D-047 depth rule), a run into the back or the front strip of the truck or pool footprint crashes (Struck, one `ObstacleHit`, stopped at the face); runs in the lane in front of each pass | D-047, D-048, D-027 | `ArenaPrefabTests.Truck_RunIntoBackOfFootprint_Crashes`, `Truck_RunIntoFrontStrip_Crashes`, `Pool_RunIntoBackOfFootprint_Crashes`, `Pool_RunIntoFrontStrip_Crashes`, `Truck_RunInFrontLane_Passes`, `Pool_RunInFrontLane_Passes` | Auto |
| M2.13 | On the real prefab, walking into each band corner ends at the corner: front-left (2.0, −17.3333) and front-right (34.0, −17.3333) exactly; the back corners lie inside the truck / pool footprints, so the walk stops on the back wall at the obstacle face (6.1 / 29.4, −12.25), without a crash | D-048, D-027 | `ArenaPrefabTests.Band_FrontLeftCorner`, `Band_FrontRightCorner`, `Band_BackLeft_StopsAtTruck`, `Band_BackRight_StopsAtPool` | Auto |

### M3. Press-once running (D-020, COMBAT_SPEC Running, CONTROLS Running)

| # | Criterion | Source | Test(s) | Type |
|---|---|---|---|---|
| M3.1 | One Run press starts a run; it continues with no input held. Direction per D-037 (see F4): the left/right held on the press, else toward the opponent | D-020, D-037 | `RunningTests.Run_OnePressFromStanding_*`, `Run_FromWalkingLeft_HoldingLeft_RunsLeft`, `Run_FromWalkingLeft_Released_RunsTowardOpponent`, PlayMode `PlayerInput_Keyboard_WalksAndRuns` (A + Space tap) | Auto |
| M3.2 | ~~Facing straight up or down, the run goes toward the last left/right facing~~ Superseded by D-037: holding straight up or down (no left/right) runs toward the opponent | D-037 | `RunningTests.Run_HoldingStraightUpOrDown_RunsTowardOpponent` (4 cases; replaces `Run_FacingStraightUpOrDown_UsesLastHorizontalFacing`) | Auto |
| M3.3 | ~~A diagonal facing runs along its horizontal part~~ Superseded by D-037: a diagonal held on the press runs along its left/right part | D-037 | `RunningTests.Run_HoldingDiagonal_RunsAlongHeldHorizontal` (4 cases; replaces `Run_FacingDiagonal_RunsHorizontally`) | Auto |
| M3.4 | A run is left or right only: holding up or down does not steer depth | COMBAT_SPEC Running | `RunningTests.Run_HoldingUpOrDown_DoesNotSteerDepth` | Auto |
| M3.5 | The run ends at the arena ends and the back wall (back to Standing, no damage); a run into the truck or pool is Struck with obstacle collision damage, pushed `crashPushbackDistance` back off the face (D-046, see TH1.4), then Standing (D-027; Knocked Down below 30, D-030, see C9) | D-020, D-027, D-046 | `RunningTests.Run_StopsAt{Right,Left}Edge_*`, `Run_StopsAtTruck_StruckThenStanding`, `Run_StopsAtPool_StruckThenStanding`, `Run_StartedAgainstEdge_*`; `RunRulesTests.RunIntoArenaEndOrBackWall_NoDamageNoEvent` | Auto |
| M3.6 | After a run the wrestler can walk and run again | D-020 | `RunningTests.Run_AfterStopping_CanWalkAndRunAgain` | Auto |
| M3.7 | Run ends on "gets hit" or "performs another action" | D-020, D-029 | Combat-core slice C9.2, C9.3 (`StrikeTests.Strike_LandsOnRunningWrestler`, `RunRulesTests.StrikeWhileRunning_*`) | Auto |
| M3.8 | Recovering: walking slowed, running not allowed | COMBAT_SPEC Recovering | Combat-core slice C7 (`RecoveringTests.Recovering_WalksAtReducedSpeed_*`, `Recovering_CannotRun`) | Auto |
| M3.9 | Run speed feels right; a run stopping dead at the edge or an obstacle reads well | D-005 starting points | none | **Human** |
| M3.10 | ~~Holding a direction and pressing Run on the same frame runs the way the player expects~~ Gap closed by D-037 (the held left/right on the press decides); feel moves to F7.4 | D-037 | see F4 | Auto + **Human** (F7.4) |

### M4. Facing (ARCHITECTURE 4.2, STYLE_GUIDE animations)

| # | Criterion | Source | Test(s) | Type |
|---|---|---|---|---|
| M4.1 | ~~`Facing` is the unit vector of the last 8-way direction~~ Superseded by D-037: movement input never turns a wrestler; Focus sets `Facing` (see F1, F2) | D-037 | `FacingTests.Walk_AnyDirection_DoesNotTurn_KeepsFacingOpponent` (8 directions x both sides; replaces `Walk_SetsFacingToUnitEightWayDirection_*`) | Auto |
| M4.2 | Back-facing is `Facing.y > 0`. ~~Back = walking Up-Left, Up, Up-Right~~ Superseded by D-037: back stance only when the opponent is more than the Focus back-stance height higher (F2) | STYLE_GUIDE, D-037 | `FocusRulesTests.FacingToward_StanceThresholdBoundary`, `FocusTests.OpponentMovesHigher_*`; PlayMode `WrestlerView_BackFacingRule_AllEightDirections` (presentation of `Facing.y > 0`, unchanged) | Auto |
| M4.3 | ~~`HorizontalFacing` follows any left or right component and is kept when facing straight up or down~~ Superseded by D-037: `HorizontalFacing` points at the opponent; kept only when exactly vertically aligned (F1.3) | D-037 | `FacingTests.WalkDiagonally_AwayOrToward_HorizontalFacingStaysOnOpponent`, `VerticallyAligned_KeepsLastHorizontalFacing_WhileWalkingUpOrDown` (replace `Walk_DiagonalSetsHorizontalFacing`, `Walk_StraightUpOrDown_KeepsLastHorizontalFacing`) | Auto |
| M4.4 | ~~Standing keeps the last facing ("stand to match the most recent animation")~~ Superseded by D-037: a Standing wrestler faces the opponent whatever it walked last | D-037 | `FacingTests.Standing_AfterWalkingAnyDirection_FacesOpponent` (8 cases; replaces `Standing_KeepsLastFacing`) | Auto |
| M4.5 | At match start the wrestlers face each other, stance included (Gap closed by D-037) | D-037 | `FacingTests.MatchStart_WrestlersFaceEachOther`, `FocusTests.MatchStart_FacesEachOther_IncludingBackStance`; PlayMode flip check in `Match_Builds*` | Auto |
| M4.6 | `WrestlerView` flips Barry's left-facing art when `HorizontalFacing` = +1, sets Animator `State` = (int)CombatState and `Back` = 0/1, and never moves the root | 4.2 | `PresentationTests.WrestlerView_FlipsForRightFacing_AndSetsAnimatorState` | Auto |
| M4.7 | The sprite and animation are correct in all 8 walk directions and both standing facings (correct clip, correct flip, no flicker when changing direction). Under D-037 the clip/flip follows Focus, not the walk direction: see F7 | STYLE_GUIDE, D-037 | none | **Human** |

### M5. Combat events (ARCHITECTURE 4.2)

| # | Criterion | Source | Test(s) | Type |
|---|---|---|---|---|
| M5.1 | `StateChanged` fires once per real transition, with a correct from/to chain and wrestler id | 4.2 | `CombatEventsTests.StateChanged_*` | Auto |
| M5.2 | `FacingChanged` fires once per real facing change; not for the same direction, not on Standing. Since D-037 stick input never fires it (noise or full swings); real changes are crossing over, the stance threshold, and runs | 4.2, D-037 | `CombatEventsTests.FacingChanged_FiresOncePerRealChange_WithNewFacing`, `FacingChanged_StickNoiseAndSwings_DoNotFire`, `FacingChanged_RunFromBackStance_FiresOnceToHorizontal_ThenOnceWhenRunEnds` (all rewritten for D-037); `FocusTests.CrossingOver_FlipsBoth_OnceEach` | Auto |

### M6. Shared rules, CPU stand-in, tuning (CLAUDE.md, ARCHITECTURE 4.1, D-005)

| # | Criterion | Source | Test(s) | Type |
|---|---|---|---|---|
| M6.1 | The CPU's intents go through the same rules as the player's. Since D-037 facing depends on the opponent's side, so the check is mirrored: mirrored positions and intents give the same states, mirrored facing and x travel, the same depth travel | CLAUDE.md Unity Rules, 4.1, D-037 | `SharedRulesTests.CpuAndPlayer_MirroredIntents_MirroredResults` (replaces `CpuAndPlayer_SameIntents_SameResults`) | Auto |
| M6.2 | ~~The idle stand-in CPU never moves~~ Replaced: Match.unity's CPU is driven by `OpponentBrain` (ARCHITECTURE 4.4). `IdleInput` is still the test harness's silent opponent; it never moves or changes state, and since D-037 its facing follows the player (checked every tick) | 4.4, D-037 | `SharedRulesTests.IdleInput_*`, `IdleCpu_*` (harness); PlayMode `MovementSliceSceneTests.Match_CpuIsDrivenByOpponentBrain_AndApproachesThePlayer` (replaces `Match_CpuStandInStaysIdle`) | Auto |
| M6.3 | Each input is read once per tick | 4.1 | `SharedRulesTests.Inputs_AreReadOncePerTick` | Auto |
| M6.4 | Tuning edits (walk and run speeds, deadzone, feet width, max step) apply on the next tick without rebuilding the match | D-005, ARCHITECTURE 5 | `SharedRulesTests.TuningEdit_*` | Auto |
| M6.5 | Editing `CombatTuning.asset` in the Inspector during Play Mode changes the running game | D-005 | none | **Human** |
| M6.6 | ~~Wrestlers pass through each other~~ Replaced by D-027: wrestlers block each other (see C10) | D-027 | `BlockingTests.*` | Auto |

### M7. Match scene assembly (ARCHITECTURE 4.4)

| # | Criterion | Source | Test(s) | Type |
|---|---|---|---|---|
| M7.1 | Loading `Match.unity` with no GameSession setup builds a match from roster entries 0 and 1 with no console errors | 4.4 | `MovementSliceSceneTests`, `CombatSceneTests` (any logged error fails the test) | Auto |
| M7.2 | The wrestlers spawn at the feet points (13.6667, −15) and (22.3333, −15) (D-048, mid-yard either side of x 18); the roots follow `IWrestlerView.Position` | 4.4 | `Match_BuildsTwoWrestlersAtSpawnPoints_AndBindsViewsAndCamera` (CPU silenced so the brain doesn't walk it off its spawn before the check) | Auto |
| M7.5 | The spawn points are valid on the real arena: inside the band (with the feet box), outside both footprints, apart, centered on the yard | D-048 | `MovementSliceSceneTests.Match_SpawnPoints_AreValidOnTheArena` | Auto |
| M7.3 | Each `WrestlerView` is bound to its own wrestler, and `MatchBootstrap` adds `PlayerInputSource` | 4.4 | same test, plus `PlayerInput_Keyboard_WalksAndRuns` | Auto |
| M7.4 | Player input moves only the player | 4.1 | `PlayerInput_Keyboard_WalksAndRuns` (CPU silenced) | Auto |

"CPU silenced": the test's `MatchSceneLoader` calls the public `CombatMatchRunner.Configure(null, null, null, IdleInput.Instance)` in `SceneManager.sceneLoaded` (after Awake, before Start), so the runner reads `IdleInput` instead of the brain. No production change; `MatchBootstrap` still creates and exposes `CpuBrain`.

### M8. Match camera (D-017 behaviour, D-048 numbers, ARCHITECTURE 3.1)

| # | Criterion | Source | Test(s) | Type |
|---|---|---|---|---|
| M8.1 | Default orthographic size is 4.5 at 16:9 (960×540 native, unchanged by D-048); the maximum is `maxZoomOut` 1.45 × the default (6.525), well short of the whole 2160×1080 arena | D-017, D-048, 3.1 | `PresentationTests.MatchCamera_DefaultSize_ZoomsOutAndBackIn`; also in the live scene | Auto |
| M8.2 | The camera centers on the wrestlers' midpoint; vertically it frames their bodies (feet − 0.6 to feet + 4.6), y −13 at the spawns, and scrolls up/down over the deeper yard keeping heads and feet in view | 3.1, D-048 | `MovementSliceSceneTests.Match_Builds*`, `PresentationTests.MatchCamera_ScrollsVertically_KeepsBodiesInView` | Auto |
| M8.3 | It zooms out as the wrestlers separate (size = (half separation + edgeMargin) / aspect), keeps both on screen, and caps at `maxZoomOut`; past the cap the player (first target) stays on screen | D-017, D-048 | `MatchCamera_DefaultSize_ZoomsOutAndBackIn` | Auto |
| M8.4 | It eases back to exactly the default size when they close in, and the position snaps to 1/60 unit at the default zoom | D-017, 3.1 | same test | Auto |
| M8.5 | The view never shows past the backdrop's edges, at every band corner, at the default zoom and at the max zoom-out, checked every frame while easing | 3.1, D-048 | `PresentationTests.MatchCamera_NeverShowsPastTheBackdrop` | Auto |
| M8.6 | Zoom and follow feel smooth (no jitter, pumping or lag), including the D-048 vertical scrolling; pixels look crisp at the default zoom at 1920×1080; at the 1.45× cap the wrestlers are readable, and losing the CPU off screen when far apart is acceptable | D-017, D-048 | none | **Human** |

### Movement Slice: human playtest checklist

1. Walk all 8 directions with the keyboard (WASD), the left stick and the D-pad. Since D-037 the flip and front/back clip follow the opponent (Focus), not the walk direction: see the Focus checklist (M1.7, M4.7, F7).
2. Speeds: horizontal 3.0, depth 2.0, diagonal 3.6, run 7.0 u/s (D-029). Are these OK? (M1.4, M1.8, M3.9)
3. Deadzone 0.3: does a resting or worn stick drift? Do small pushes register when they should? (M1.8)
4. Truck and pool footprint depths against the art (D-048 layout): walk along each front face and around each corner. Both footprints run from the back wall (row 735) to the truck's front tire (row 833) / the pool's base (row 884), so there is no lane behind either: run at the truck's grille and the pool's wall from several depths. Is the crash area right, does it look right that you can't get behind them, and do the lanes in front (2.9 units at the truck, 2.1 at the pool) feel fair? (M2.9)
5. Edges: trailer back wall, front edge, left and right sides. Does the wrestler stop in a believable place? (M2.10)
6. Depth sorting with the truck and pool (M2.11).
7. Runs: tap B or Space with left, right, up, down and nothing held. Does stopping dead at edges and obstacles feel right? Does the run go the expected way (held left/right, else toward the opponent, D-037)? (M3.9, F7.4)
8. Camera: the CPU now approaches, so run away from it in both directions (or knock it down first), and walk to the back wall and the front edge. Check zoom-out smoothness, the 1.45× cap, vertical scrolling, the zoom-in return, and pixel crispness at the default zoom (M8.6).
9. Edit `CombatTuning.asset` during Play Mode and confirm the change applies at once (M6.5).

---

## Combat-Core Slice

Scope: Striking and the 1-2-3 combo, Struck, Damage, Knocked Down (with mashing and the Stomp), Recovering, Knocked Out and draws, the running and blocking rules from the movement playtest, the CPU brain, presentation of combat events, and Match.unity end to end (COMBAT_SPEC Striking/Combo Rules, Damage, Knocked Down, Tuning Values, CPU AI; D-024 to D-030; ARCHITECTURE 4.1–4.4, 5). Lock-ups, grapples and the Irish Whip are the next slice.

Test files: `Assets/Tests/EditMode/Combat/*.cs` (`StrikeTests`, `KnockdownTests`, `StompAndRecoveringTests` = `StompTests` + `RecoveringTests`, `RunAndBlockingTests` = `RunRulesTests` + `BlockingTests`, QA's `CombatCoverageTests`), `Assets/Tests/EditMode/AI/*.cs` (`OpponentBrainTests`, QA's `OpponentBrainCoverageTests`), `Assets/Tests/PlayMode/CombatPresentationTests.cs`, `Assets/Tests/PlayMode/CombatSceneTests.cs`.

Last run: 2026-10-31. EditMode 233/234 (1 known failure, C1.4). PlayMode 15/15.

### C1. Striking and the combo (COMBAT_SPEC Striking/Combo Rules, CONTROLS X, D-024, D-030)

| # | Criterion | Source | Test(s) | Type |
|---|---|---|---|---|
| C1.1 | One press = Strike 1; it lands when its wind-up ends, deals Strike 1 damage, defender Struck; phases Startup → Active → Recovery → None, total = tuned timing | Spec, D-024 | `StrikeTests.Strike1_LandsWhenWindUpEnds_DamagesAndStruck`, `Strike_PhasesRunStartupActiveRecoveryNone_ThenStanding`, `Strike_TotalLengthMatchesTiming` | Auto |
| C1.2 | Second and third presses inside the combo window give Strike 2 and Strike 3; Strike 3 knocks down; 3+4+6 damage | Spec | `StrikeTests.Combo_ThreePresses_Strike123_KnocksDown`, `Combo_PressAfterStrikeEnds_InsideWindow_ThrowsStrike2` | Auto |
| C1.3 | A press during a strike, inside the window, is buffered and continues the combo when the strike ends | Spec, D-030 | `StrikeTests.Combo_ThreePresses_*`; `ComboTimingTests.BufferedCombo_ThirdPressInsideWindowOfSecondPress_IsStrike3` | Auto |
| C1.4 | The window is measured from the previous strike's **press**, also for a buffered strike: a third press 0.55 s after a buffered second press is outside the 0.5 s window | D-030, CONTROLS | `ComboTimingTests.BufferedCombo_ThirdPressOutsideWindowOfSecondPress_IsNotStrike3` | Auto, **FAILS** (Combat restarts the window when the buffered strike starts, not at its press) |
| C1.5 | A press outside the window restarts at Strike 1; a press during a strike after the window closed does not continue the combo | Spec | `StrikeTests.Combo_PressOutsideWindow_StartsAtStrike1Again`; `ComboTimingTests.PressDuringStrike_AfterWindowClosed_DoesNotContinueCombo` | Auto, **Gap** (whether that late press should queue a Strike 1 is unspecified; today it is dropped) |
| C1.6 | There is no Strike 4: after Strike 3 the next press is Strike 1 | Spec | `ComboTimingTests.AfterStrike3_NextPressInsideWindow_IsStrike1` | Auto |
| C1.7 | Wrestlers can't move while Striking | D-024 | `StrikeTests.Striking_IsRooted` | Auto |
| C1.8 | The attacker may strike from Standing, Walking, Running (ends the run, Strike 1), Striking (combo), Recovering; not while Struck or Knocked Down | Spec allowed-state list, D-029 | `RunRulesTests.StrikeWhileRunning_*`, `ComboTimingTests.StrikeFromRun_InsideComboWindow_IsStrike1`, `RecoveringTests.Recovering_CanStrike_ReturnsToRecovering`, `StrikeAllowedStatesTests.Struck_CannotStrikeOrMove`, `KnockedDown_StrikeIsMashNotAMove_AndCannotMove` | Auto |
| C1.9 | A strike lands on a defender who is Standing, Walking, Running, Striking, Struck, Lock Up or Recovering; on Knocked Down only as a Stomp; never on Locked Up, Grappling, Grappled, Knocked Out | Spec allowed-state list, D-024, D-025 | `StrikeAllowedStatesTests.CanBeStruck_MatchesSpecList` (12 cases), `StrikeTests.Strike_LandsOnRunningWrestler`, `KnockdownTests.KnockedDown_ComboStrikeDoesNotLand_*`, `LockUpTests.Whiff_CanBeStruck`, `LockUp_PressedAsOpponentHitWindowOpens_Whiffs_AndTheStrikeLands` | Auto (Locked Up at the rule level only: nobody can strike a Locked Up wrestler while B has no control and A's Strike is ignored) |
| C1.10 | Reach and depth: hits only in front, within reach + hurt box and the depth tolerance; a strike hits at most once. Since D-037 a free wrestler can't face away, so "only in front" is checked with facing locked by the strike (opponent passes behind during the wind-up) | Combat starting points, D-037 | `StrikeTests.Strike_OpponentBehind_FacingLocked_Whiffs` (replaces `Strike_FacingAway_Whiffs`), `Strike_DepthTolerance`, `Strike1_Reach_*`, `Strike_HitsOnlyOnce` | Auto |

### C2. Strike trades (COMBAT_SPEC Striking, D-030)

| # | Criterion | Source | Test(s) | Type |
|---|---|---|---|---|
| C2.1 | When both strike, the first hit to land wins; the other strike is cancelled (never becomes active) and its thrower enters Struck | Spec | `StrikeTests.BothStrike_EarlierHitWindowWins_OtherCancelled`, `BothStrike_CpuFirst_CpuWins`, `StrikeAllowedStatesTests.FirstStrikeToLand_LoserIsCancelledAndStruck` | Auto |
| C2.2 | Hit windows opening on the same tick: both land | D-030 | `StrikeTests.BothStrike_SameTick_Trade` | Auto |

### C3. Struck (D-024)

| # | Criterion | Source | Test(s) | Type |
|---|---|---|---|---|
| C3.1 | Struck lasts `struckDuration`, then Standing (or Recovering) | D-024 | `StrikeTests.Struck_LastsStruckDuration_ThenStanding` | Auto |
| C3.2 | Each hit restarts Struck; no repeated `StateChanged` | D-024, ARCHITECTURE 4.2 | `StrikeTests.Struck_RestartedByNextComboHit_NoRepeatStateChanged` | Auto |
| C3.3 | A Struck wrestler can't strike or move (other than the D-046 hit pushback, TH1.1; the test turns the pushback off) | Spec (Struck is "Wrestler B only") | `StrikeAllowedStatesTests.Struck_CannotStrikeOrMove` | Auto |

### C4. Damage and knockdowns (COMBAT_SPEC Damage, Knocked Down, D-025, D-029)

| # | Criterion | Source | Test(s) | Type |
|---|---|---|---|---|
| C4.1 | Health starts at max; damage per move comes from tuning; health never goes below 0; `HealthChanged` on damage | Spec | `StrikeTests.Strike1_*`, `KnockdownTests.HealthNeverBelowZero_*`, `TuningEdit_Damage_*` | Auto |
| C4.2 | A strike that leaves health below 30 knocks down; the check is after the damage | Spec, D-029 | `KnockdownTests.Strike_KnockdownCheckIsAfterDamage` (32 → down, 34 → Struck), `RecoveringTests.Recovering_Struck_IsKnockedDown` | Auto |
| C4.3 | Knockdown length is linear in health lost, min at full health to max near 0 | D-025 | `KnockdownTests.KnockdownDuration_LinearInHealthLost`, `KnockdownDuration_Endpoints` | Auto |
| C4.4 | At the end of a knockdown: Standing at 30+ health, Recovering below | Spec | `KnockdownTests.Knockdown_EndsStanding_*`, `Knockdown_EndsRecovering_*` | Auto |
| C4.5 | A downed wrestler can't move (other than the D-041 knockback slide, C4.6) or strike; no invulnerability after getting up | Spec, D-025 | `StrikeAllowedStatesTests.KnockedDown_StrikeIsMashNotAMove_AndCannotMove`, `KnockdownTests.KnockedDown_ComboStrikeDoesNotLand_ButLandsRightAfterGettingUp` | Auto |
| C4.6 | Falling down (D-041): `FallSide` is ±1 away from what hit them for a strike knockdown, an obstacle knockdown, both wrestlers in a run collision, and a knockout from standing (strike, obstacle, run collision); exactly level on x falls opposite `HorizontalFacing`; 0 for a bodyslam knockdown or knockout, a stomp knockout while down, and once the knockdown ends. The knockdown slides `knockdownSlideDistance` (1.0, D-046; D-041 set 0.5) on x that way over `knockdownSlideDuration` (0.45 s, D-046; D-041 set 0.35), linearly, depth unchanged; it stops at an arena end or obstacle (no `ObstacleHit`); knockdown length and damage are unchanged; tuning edits apply to the next knockdown. A knockout from standing (strike, obstacle, run collision) slides the same way after the match is over, clamped at the arena ends; a stomp KO while down does not slide (C8.2) | D-041, D-046 | `KnockdownFallTests.*` (23 cases; `Slide_MovesDistanceAwayOnX_LinearOverDuration_DepthUnchanged` checks the 1.0 / 0.45 defaults) | Auto |
| C4.7 | Get-up phase (D-043): when the knockdown timer runs out the wrestler stays Knocked Down for `getUpTime` (0.25 s), so the whole knockdown is timer + get-up (bodyslam receiver too); `IsGettingUp` / `GetUpTimeRemaining` / `GetUpDuration` report it; no control, mashing does not shorten it, only a Stomp lands (damage only, can knock out), no extra events; then Standing or Recovering by health; `getUpTime` 0 gets up when the timer ends; tuning edits apply to the next get-up | D-043 | `GetUpTests.*` (14) | Auto |

### C5. Mashing (COMBAT_SPEC Knocked Down, Tuning Values, D-025)

| # | Criterion | Source | Test(s) | Type |
|---|---|---|---|---|
| C5.1 | Each Strike or Grapple press removes `mashReductionPerPress` (8%) of the remaining time, compounding; a held button is not a press | Spec | `KnockdownTests.Mash_StrikePress_*`, `Mash_GrapplePress_AlsoCounts`, `Mash_HeldButtonWithoutNewPress_DoesNothing`, `KnockdownMashAndStompTests.Mash_PressesCompoundOnRemainingTime` | Auto |
| C5.2 | Mashing never shortens a knockdown below **Shortest possible knockdown** (0.5 s), which is not Minimum knockdown time (1.0 s) | Spec | `KnockdownTests.Mash_NeverBelowShortestKnockdown`, `KnockdownMashAndStompTests.Mash_FullHealthKnockdown_EndsAtShortestKnockdown_NotMinimumKnockdownTime` | Auto |
| C5.3 | The CPU mashes at `cpuMashRate` through the same rule (one `Pressed` per press); rate 0 = no presses | D-025, ARCHITECTURE 4.1 | `OpponentBrainTests.Mashes_AtMashRate_*`, `MashRateZero_NoPresses` | Auto |

### C6. Stomp (D-025)

| # | Criterion | Source | Test(s) | Type |
|---|---|---|---|---|
| C6.1 | Strike over a Knocked Down opponent is a Stomp: damage only, knockdown timer unchanged, no new knockdown | D-025 | `StompTests.Strike_OverKnockedDownOpponent_IsStomp_DamageOnly_TimerUnchanged` | Auto |
| C6.2 | Out of stomp range it is a normal strike (which can't land on a downed wrestler); a stomp misses if the opponent gets up first | D-025 | `StompTests.Stomp_OutOfRange_IsComboStrikeInstead`, `Stomp_OpponentGetsUpDuringWindUp_Misses` | Auto |
| C6.3 | A stomp can knock out | D-025 | `StompTests.Stomp_CanKnockOut` | Auto |
| C6.4 | Cooldown 1.0 s from the end of a stomp; Strike during it over a downed opponent does nothing; no limit per knockdown | D-025, D-030 | `StompTests.Stomp_Cooldown_StartsWhenStompEnds`, `KnockdownMashAndStompTests.Stomp_NoLimitPerKnockdown` | Auto |

### C7. Recovering (COMBAT_SPEC Recovering, Damage, D-006, D-030)

| # | Criterion | Source | Test(s) | Type |
|---|---|---|---|---|
| C7.1 | Walks at the reduced speed and stays Recovering; can't run | Spec | `RecoveringTests.Recovering_WalksAtReducedSpeed_StaysRecovering`, `Recovering_CannotRun` | Auto |
| C7.2 | Regenerates `recoveryRate` per second only while standing still (no move input, even when blocked) | Spec, D-030 | `RecoveringTests.Recovering_RegeneratesOnlyWhileStandingStill`, `RecoveringStillnessTests.Recovering_PushingIntoOpponent_DoesNotRegenerate` | Auto |
| C7.3 | Regeneration stops at the recovery cap and the wrestler returns to Standing | D-006 | `RecoveringTests.Recovering_ReachesCap_BecomesStanding_StopsRegenerating` | Auto, **Gap** (a cap different from the threshold is undefined; see the QA report) |
| C7.4 | Can strike while Recovering; any hit while Recovering knocks down | Spec | `RecoveringTests.Recovering_CanStrike_*`, `Recovering_Struck_IsKnockedDown` | Auto |

### C8. Knockout, draw and the frozen match (COMBAT_SPEC Damage, ARCHITECTURE 4.2, D-030)

| # | Criterion | Source | Test(s) | Type |
|---|---|---|---|---|
| C8.1 | Health 0 = Knocked Out; `MatchEnded` once with winner, loser and elapsed time; `IsOver` and `Result` set | Spec, 4.2 | `KnockdownTests.KnockoutAtZero_RaisesMatchEndedOnce_AndFreezes`, `Knockout_PlayerLoses_CpuWins`, `SingleKnockout_IsNotDraw` | Auto |
| C8.2 | After the knockout nothing changes: `ElapsedSeconds` stops; states, health, facing and events freeze; the winner's position freezes. Only a Knocked Out wrestler's unfinished D-041 knockback slide still moves it (no events, no `ObstacleHit`); `MatchEnded` stays at one | 4.2, D-041 | `KnockdownTests.KnockoutAtZero_*`, `KnockdownFallTests.KnockoutFromStanding_*`, `KnockoutSlide_StopsAtArenaEnd`, `StompKnockoutWhileDown_FallSideIsZero` | Auto |
| C8.3 | Both at 0 on the same tick = draw (strike trade or run collision); `MatchEnded` once | D-030 | `KnockdownTests.DoubleKnockout_SameTick_IsDraw`, `DoubleKnockout_RunCollision_IsDraw` | Auto |
| C8.4 | ~1.5 s freeze, then the Victory screen (with a draw message for a draw) | D-026, D-030 | none (UI step) | Deferred |

### C9. Running rules (D-027, D-029, D-030)

| # | Criterion | Source | Test(s) | Type |
|---|---|---|---|---|
| C9.1 | Run again cancels your own run on the spot | D-027 | `RunRulesTests.RunAgain_CancelsOwnRun_StopsOnTheSpot` | Auto |
| C9.2 | Strike while running ends the run and throws Strike 1 on the spot (even inside a combo window); Lock Up does nothing | D-029 | `RunRulesTests.StrikeWhileRunning_EndsRun_ThrowsStrike1OnTheSpot`, `LockUpWhileRunning_DoesNothing`, `ComboTimingTests.StrikeFromRun_InsideComboWindow_IsStrike1` | Auto |
| C9.3 | A runner who is hit is Struck and the run does not resume | Spec | `StrikeTests.Strike_LandsOnRunningWrestler` | Auto |
| C9.4 | Truck or pool: `ObstacleHit`, obstacle collision damage, Struck; Knocked Down if below 30 after the damage; Knocked Out at 0. Arena ends and back wall: no damage, no event | D-027, D-030 | `RunRulesTests.RunIntoTruck_*`, `RunIntoPool_*`, `RunIntoArenaEndOrBackWall_NoDamageNoEvent` | Auto |
| C9.5 | Running into the opponent knocks both down (each by their own health), with run-collision damage (default 0, tunable) to both; head-on runs knock each down once | D-029, D-030 | `RunRulesTests.RunIntoOpponent_*`, `BothRunHeadOn_BothKnockedDownOnce` | Auto |
| C9.6 | A runner passes over a downed opponent; walking is still blocked by one; no collision at another depth | D-030 | `RunRulesTests.RunIntoKnockedDownOpponent_PassesOver_NoCollision`, `WalkIntoKnockedDownOpponent_StillBlocked`, `StopOnTopOfDownedOpponent_CanWalkOff`, `RunPastOpponentOnAnotherDepth_NoCollision` (the downed wrestler's own D-041 slide happens before the run; the runner never moves it) | Auto |

### C10. Blocking and walk speeds (D-027, D-029)

| # | Criterion | Source | Test(s) | Type |
|---|---|---|---|---|
| C10.1 | Feet can't overlap; a walk stops at contact with no pushing; feet never overlap in a scramble | D-027 | `BlockingTests.WalkIntoIdleOpponent_*`, `WalkInDepthIntoOpponent_*`, `Scramble_FeetNeverOverlap`, `DifferentDepth_WalkPast` | Auto |
| C10.2 | Resolution doesn't favor either wrestler | ARCHITECTURE 4.2 | `BlockingTests.BothWalkToward_MeetSymmetrically`, `RolesSwapped_SameOutcome` | Auto |
| C10.3 | Three walk speeds: horizontal, vertical, diagonal | D-029 | M1.3, M1.4 | Auto |

### C11. CPU opponent (COMBAT_SPEC CPU AI, ARCHITECTURE 4.1, D-025, D-030)

| # | Criterion | Source | Test(s) | Type |
|---|---|---|---|---|
| C11.1 | The CPU's intents go through the same rules as the player's: a recorded brain replayed through scripted input gives the same match; a combo by the CPU equals the same combo by the player | CLAUDE.md, 4.1 | `OpponentBrainTests.BrainIntents_ReplayedThroughScriptedInput_GiveSameMatch`, `SharedCombatRulesTests.Combo_PlayerOnCpu_EqualsCpuOnPlayer`, `SharedRulesTests.CpuAndPlayer_SameIntents_SameResults` | Auto |
| C11.2 | Approach, Attack (full combo), Stunned, Recover and Knockout states; stomps a downed player at its chance | Spec CPU AI | `OpponentBrainTests.ApproachesAndStrikesPlayer`, `ApproachesFromTheLeftToo_TurnsToFace`, `FullCombo_KnocksPlayerDown`, `StompsDownedPlayer_*`, `NeverStomps_*`, `Knockout_NoInput` | Auto |
| C11.3 | Decisions on an interval, not every frame; same seed = same match | Spec CPU AI | `OpponentBrainTests.ChosenStateChanges_AreSpacedByDecisionInterval`, `SameSeed_SameMatch` | Auto |
| C11.4 | While Recovering: stands still to recover, with a tunable chance (30%) to strike back at a player in range | D-030 | `OpponentBrainTests.Recovering_WithZeroCounterChance_*`, `OpponentBrainCoverageTests.Recovering_CounterChanceCertain_StrikesBackAtPlayerInRange`, `Recovering_CounterChanceZero_DoesNotStrikeBack` | Auto |
| C11.5 | In Match.unity the CPU is driven by the brain, approaches an idle player and lands Strike 1 | 4.4 | `MovementSliceSceneTests.Match_CpuIsDrivenByOpponentBrain_AndApproachesThePlayer`, `CombatSceneTests.CpuBrain_ApproachesIdlePlayer_AndLandsAStrike` | Auto |
| C11.6 | The CPU is a fair, beatable, varied opponent | GDD pillars | none | **Human** |

### C12. Tuning (COMBAT_SPEC Tuning Values, D-005, ARCHITECTURE 5)

| # | Criterion | Source | Test(s) | Type |
|---|---|---|---|---|
| C12.1 | A new `CombatTuning` carries every COMBAT_SPEC default (timing, damage, recovery, knockdown, walk speeds, stomp cooldown, CPU mash rate, D-030 counter chance) | Spec table | `TuningDefaultsTests.NewTuning_HasCombatSpecDefaults` | Auto |
| C12.2 | Values are read at use time, so edits after the match is built apply on the next use: strike timing and damage, Struck duration, combo window, threshold, knockdown times, mash share, recovery rate, obstacle and stomp damage, stomp cooldown | D-005 | `StrikeTests.TuningEdit_StrikeTiming_*`, `KnockdownTests.TuningEdit_Damage_*`, `TuningAtUseTimeTests.*` (8), `KnockdownMashAndStompTests.StompCooldown_TuningEditMidMatch_*`, `SharedRulesTests.TuningEdit_*`; in Play Mode, `CombatPresentationTests.Strike_MoveSpeedFromTable_*` (Startup edit changes the clip speed) | Auto |
| C12.3 | Editing `CombatTuning.asset` in the Inspector during Play Mode changes the running fight | D-005 | none | **Human** |

### C13. Presentation of combat (ARCHITECTURE 4.2, D-023, D-024)

| # | Criterion | Source | Test(s) | Type |
|---|---|---|---|---|
| C13.1 | On `MoveStarted` the strike clip plays from its start at speed = clip contact time (MoveAnimationTable) / tuned Startup, read at that moment; a buffered combo strike (no state change) still restarts its clip; speed returns to 1 after the move | 4.2 Attack timing | `CombatPresentationTests.Strike_MoveSpeedFromTable_AndBufferedComboRestartsTheClip` | Auto |
| C13.2 | Struck restarts its clip on every hit (`HitLanded`): Strike 1 shows the Struck B reaction, a following Strike 2 restarts into Struck C, and a non-combo Struck (truck or pool crash) shows Struck B | D-024, D-042, 4.2 | `CombatPresentationTests.Struck_ClipRestartsOnEveryHit_StruckBOnStrike1ThenStruckC`, `CombatPresentationTests.ObstacleCrashStruck_ShowsStruckB` | Auto |
| C13.3 | Knocked Out while already down (stomp, `FallSide` 0) keeps the sprite, flip, offset and latched fall side it went down with (after the D-047 stomp bounce it is back in the Fall state, no fall replay); Knocked Out from standing plays the whole fall (struck_a → fall2 → fall3 → downed) toward its `FallSide` | D-023, D-041, 4.2 | `CombatPresentationTests.KnockoutWhileDown_HoldsLyingPose`, `KnockoutFromStanding_PlaysTheFall` | Auto |
| C13.4 | A right-facing (flipped) wrestler mirrors the clip's x offset and z rotation; the root never moves | 4.2 | `CombatPresentationTests.FlippedWrestler_MirrorsClipOffsetAndRotation` | Auto |
| C13.5 | The contact frame visibly lands when the hit registers; the Stomp and Struck clips and the placeholder Knocked Down and Recovering clips read correctly | STYLE_GUIDE | none | **Human** |
| C13.6 | Falling Down (D-041), Barry, hit from either side: the Fall state plays struck_a → fall2 → fall3 → downed sprite in that order, landing about 0.35 s in (default holds 100 / 120 / 130 ms); on every frame the head is on the `FallSide` side (fall frames unflipped for +1, flipped for −1; downed sprite mirrored), fall frames have no x offset and the downed sprite is shifted ±`downedMirrorShift`; a run collision ends with both lying as mirror images, feet toward each other | D-041, ARCHITECTURE 6 | `CombatPresentationTests.StrikeKnockdown_HitFromLeft_FallsTowardPlusX`, `StrikeKnockdown_HitFromRight_FallsTowardMinusX`, `RunCollisionKnockdown_ShowsDownedSpriteMirroredInPlace` | Auto |
| C13.7 | A bodyslam knockdown (`FallSide` 0) never enters the Fall state and shows the downed sprite unmirrored, as the slam left it; Peaux plays his own fall (peaux_struck_a, peaux_fall2, peaux_fall3, his downed sprite) with the same head-side and landing rules as Barry | D-041, D-038 | `CombatPresentationTests.BodyslamKnockdown_ShowsNoFall`, `PeauxStrikeKnockdown_PlaysHisFall` | Auto |
| C13.8 | The fall reads as one motion with the 1.0-unit slide over 0.45 s (D-046; the clip lands at 0.35 s, so the last 0.1 s is a skid on the downed sprite) (no pop between struck_a, fall2, fall3 and the downed sprite; the downed body lands where fall3 was heading); timing feels right; near the arena ends / truck / pool the slide stopping does not look odd | D-041 | none (Play Mode capture of a real Strike-3 knockdown from each side checked by the Animation agent, 2026-11-15) | **Human** |
| C13.9 | Struck B on combo hit 1 switches cleanly to Struck C (head turn) on hit 2 for both wrestlers, with no pop in the feet or pivot; Struck B reads well after a truck or pool crash | D-042 | none | **Human: passed** (designer playtest, 2026-11-15) |
| C13.10 | Crouch get-up (D-043), both wrestlers, both fall sides / facings: the crouch shows for the whole get-up, drawn by the combat facing at the root (child offset 0, no slide; same anchor as the stand), then he stands as before, lined up on the front boot; a knockout shows no crouch; a Stomp KO during the get-up returns to the lying pose; does the change from the lying pose to the crouch in place read well? | D-043 | `CombatPresentationTests.GetUp_Barry_HitFromLeft_CrouchAtRootThenStands`, `GetUp_Barry_HitFromRight_*`, `GetUp_Peaux_HitFromLeft_*`, `GetUp_Peaux_HitFromRight_*`, `GetUp_AfterBodyslam_CrouchAtRootThenStands`, `Knockout_ShowsNoCrouch`, `StompKnockoutDuringGetUp_ReturnsToLyingPose` (presentation rules) | Auto + **Human: passed** (designer playtest, 2026-11-15) |
| C13.11 | Stomp bounce (D-047), both wrestlers, both fall sides: a stomp landing on a downed wrestler shows R7 (`<wrestler>_bodyslammed5_7`) for about 150 ms (8–12 frames at 60 fps) with the lying pose's flip and child offset on every frame (no sideways jump), then R6 again in the landed Fall state (no fall replay); a second stomp bounces him again; a KO stomp bounces then stays down (also from the get-up); the get-up starting mid-bounce shows the crouch at once | D-047, D-043, ARCHITECTURE 6 | `CombatPresentationTests.StompBounce_Barry_FellTowardPlusX`, `StompBounce_Barry_FellTowardMinusX`, `StompBounce_Peaux_FellTowardPlusX`, `StompBounce_Peaux_FellTowardMinusX`, `StompBounce_GetUpRightAfter_ShowsTheCrouch`, `KnockoutWhileDown_HoldsLyingPose`, `StompKnockoutDuringGetUp_ReturnsToLyingPose` | Auto |
| C13.12 | The stomp bounce reads as the stomp knocking him off the ground (like the end of the bodyslam), lines up with the lying pose, and 150 ms (plus the stomp hitstop) feels right; the red flash shows on the bounce frame | D-047 | none (Play Mode captures of Barry and Peaux, 2026-11-17) | **Human** |

### C14. Match.unity end to end

| # | Criterion | Source | Test(s) | Type |
|---|---|---|---|---|
| C14.1 | Keyboard J throws Strike 1 through `PlayerInputSource` and lands on an adjacent CPU for Strike 1 damage | CONTROLS, D-019 | `CombatSceneTests.PlayerKeyboard_J_ThrowsStrike1_AndLandsOnTheCpu` | Auto |
| C14.2 | The CPU lands a strike on an idle player | 4.4 | `CombatSceneTests.CpuBrain_ApproachesIdlePlayer_AndLandsAStrike` | Auto |
| C14.3 | Banner for ~2 s with both wrestlers still; control and timer start when it ends | D-026 | none (UI step; Combat has no start gate yet, see the QA report) | Deferred |
| C14.4 | Gamepad X, A and B work like J, K and Space | CONTROLS | none | **Human** |

### Combat-Core Slice: human playtest checklist

1. Strikes with the keyboard (J) and gamepad (X): tap once, twice, three times. Does the 1-2-3 combo connect reliably, both when mashing and when pressing after each strike? Does a slow press drop back to Strike 1 when you expect it to? (C1, C14.4)
2. Buffered combo timing: press twice quickly, then wait a little before the third press. Today the third press is accepted up to 0.5 s after Strike 2 *starts* (the C1.4 failure). Which feels right: that, or 0.5 s from your second press, as D-030 says?
3. Strike reach and depth: do punches and the kick connect when they look like they should, and whiff when they look like they miss? Try slightly different depths. (C1.10)
4. Strike trades: both wrestlers swinging at once. Is it clear who won? (C2)
5. Struck: does the 0.4 s stagger read well, does it visibly restart on each combo hit, does Struck B on combo hit 1 switch cleanly to Struck C on hit 2, and does Struck B read well after a truck or pool crash? (C3, C13.2)
6. Knockdowns: low health gives noticeably longer knockdowns; mashing J/K visibly speeds getting up; the shortest knockdown (0.5 s) still feels like a knockdown. (C4.3, C5)
7. Stomp: stand over a downed CPU and press Strike. Is the stomp range (2 units) right? Does the 1.0 s cooldown feel right? (C6)
8. Recovering: below 30 health the walk is half speed, Run does nothing, and standing still heals slowly to 30. Are the slow walk and 1 health/s OK? (C7)
9. Knockout: the loser stays down, the fight freezes and the timer stops. A stomp KO holds the lying pose without replaying the fall. (C8, C13.3)
10. Runs: cancel with Space/B; Strike from a run; run into the truck or pool (Struck, damage, knockdown at low health); run into the CPU (both go down); run over a downed CPU. (C9)
11. Blocking: wrestlers can't walk through each other; walking into the CPU never pushes it; no snagging when walking around it. (C10)
12. CPU: does it approach, combo, stomp, mash and sometimes strike back while Recovering? Is it too easy, too hard or repetitive? Does it stomp too often? (C11.6)
13. Flipped art: when facing right, falls and knock-backs go the right way. (C13.4)
14. Edit `CombatTuning.asset` during Play Mode (damage, combo window, Struck duration) and confirm the change applies at once. (C12.3)
15. Strike 1's extended arm near the arena ends can pass the art edge by about 26 px (ARCHITECTURE 3.1). Is that acceptable?
16. Get-up (D-043): at the end of every knockdown (strike, run collision, bodyslam; both wrestlers, both sides) the crouch shows for 0.25 s where he is (at his feet, no slide), then he stands. Does the change from lying to the crouch read well, and does the crouch line up with the stand? Is 0.25 s long enough to read? Does a stomp during the crouch knock him back to the lying pose cleanly? (C4.7, C13.10)
17. Stomp bounce (D-047): stomp a downed CPU (both wrestlers, both fall sides, after a strike knockdown, a run collision and a bodyslam). Does he bounce off the ground like the end of the bodyslam and settle back on the same spot without a sideways jump? Is 150 ms right (tune `<Wrestler>_StompBounce` in the FrameTiming asset, then Rural Rumble/Rebuild Wrestler Animations)? Does the KO stomp bounce then stay down? (C13.11, C13.12)

---

## Lock-Up Slice

Step 1: the standing lock-up, the whiff and the break (COMBAT_SPEC Lock Up/Grappling/Irish Whip Rules, CONTROLS A button, D-028, D-031, ARCHITECTURE 6). Bodyslam (step 2) and Irish Whip (step 3) add their own sections. Tests: `Assets/Tests/EditMode/Combat/LockUpTests.cs`, `Assets/Tests/EditMode/AI/OpponentBrainLockUpTests.cs`.

### L1. Lock-up success (COMBAT_SPEC, D-028, ARCHITECTURE 6)

| # | Criterion | Source | Test(s) | Type |
|---|---|---|---|---|
| L1.1 | Lock Up from Standing, Walking or Recovering on an opponent who is Standing, Walking or Recovering, in reach and in front: A = Lock Up, B = Locked Up | Spec allowed list, D-028 | `LockUpTests.LockUp_FromStanding_OnStandingOpponent_*`, `LockUp_FromWalking_OnWalkingOpponent`, `LockUp_OnRecoveringOpponent`, `LockUp_FromRecovering`, `LockUp_PlayerAndCpuRoles_Swapped_SameRules` | Auto |
| L1.2 | Both snapped to the pair anchor (A stays, B `lockUpPairSpacing` in front at A's depth; A placed behind B if B's spot is off the arena), facing each other; `PairedMoveStarted` carries initiator, receiver, LockUp, anchor, facing and the timing (Active = lock-up timer) | ARCHITECTURE 6 | `LockUpTests.LockUp_FromStanding_OnStandingOpponent_SnapsAndRaisesPairedMoveStarted`, `Snap_ReceiverSpotOutsideArena_InitiatorIsPlacedInstead` | Auto |
| L1.3 | A strike still winding up (before its hit window opens) is cancelled by the lock-up and never lands; once its hit window is open the lock-up whiffs and the strike lands | Spec Striking (Wrestler B only) | `LockUpTests.LockUp_OnOpponentStrikeWindingUp_CancelsTheStrike`, `LockUp_SameTickOpponentStartsStrike_CancelsTheStrike`, `LockUp_PressedAsOpponentHitWindowOpens_Whiffs_AndTheStrikeLands` | Auto |
| L1.4 | Not on an opponent who is Running, Struck, Lock Up (whiffing), Knocked Down or Knocked Out (whiff instead); not out of reach or beyond the depth tolerance (~~facing away~~: superseded by D-037, a free wrestler always faces the opponent, so the grab reaches them); Lock Up does nothing while Running, Striking or Struck | Spec, D-029, D-037 | `LockUpTests.CanBeLockedUp_MatchesSpecList` (17 cases), `LockUp_OnRunningOpponent_Whiffs`, `LockUp_OnStruckOpponent_Whiffs`, `LockUp_OnKnockedDownOpponent_Whiffs`, `LockUp_OnWhiffingOpponent_Whiffs` (CPU now whiffs out of reach), `LockUp_OutOfReach_Whiffs`, `LockUp_BeyondDepthTolerance_Whiffs`, `LockUp_AfterStickAway_FocusStillFacesOpponent_LocksUp` (replaces `LockUp_FacingAway_Whiffs`), `LockUp_WhileStruck_DoesNothing`, `LockUp_WhileStriking_DoesNothing`, `RunRulesTests.LockUpWhileRunning_DoesNothing` | Auto |
| L1.5 | Both press Lock Up in reach on the same tick: 50/50 winner from the injected random source; same seed, same winner; if only one reaches, that one wins | D-028 | `LockUpTests.Simultaneous_InReach_WinnerFromRandomSource` (2), `Simultaneous_SeededRandom_IsFiftyFifty_AndRepeatable`, `Simultaneous_OnlyOneReaches_ThatOneWins_NoRandom` | Auto |

### L2. Whiff (D-031)

| # | Criterion | Source | Test(s) | Type |
|---|---|---|---|---|
| L2.1 | No valid target in reach: Lock Up state for the whiff time (0.4 s, read at use), rooted, `MoveStarted(LockUp)` and no `PairedMoveStarted`, then Standing (or Recovering at low health) | D-031 | `LockUpTests.Whiff_LastsWhiffTime_Rooted_ThenStanding`, `Whiff_PositionUnchangedThroughout`, `Whiff_ReturnsToRecovering_WhenLowHealth`, `Whiff_TimeIsReadAtUse` | Auto |
| L2.2 | A whiffing wrestler can be struck; the whiff is cut short | D-031, C1.9 | `LockUpTests.Whiff_CanBeStruck` | Auto |

### L3. During the lock-up and the break (D-031, COMBAT_SPEC)

| # | Criterion | Source | Test(s) | Type |
|---|---|---|---|---|
| L3.1 | Wrestler B has no control: no moves, no movement, no strikes | D-031 | `LockUpTests.DuringLockUp_LockedUpWrestler_HasNoControl` | Auto |
| L3.2 | Wrestler A's Strike and movement are ignored | D-031 | `LockUpTests.DuringLockUp_InitiatorStrikeAndMovement_AreIgnored` | Auto |
| L3.3 | ~~A's Irish Whip press does nothing yet (step 3).~~ Since step 3, A's Irish Whip press starts the whip and the lock-up ends without a break (see L7). (Step 1 also covered Grapple; since step 2 Grapple starts the bodyslam, see L5.) | Slice plan, step 3 | `LockUpTests.DuringLockUp_InitiatorWhipPress_StartsTheIrishWhip_NoBreak` | Auto |
| L3.4 | Timer (2.0 s, read at use) runs out: `PairedMoveStarted(BreakLockUp)`; when the break's timing ends both return to Standing or Recovering by health and have normal control | Spec | `LockUpTests.Timer_Expires_BreakLockUp_ThenBothStanding`, `Break_ReturnsLowHealthWrestlerToRecovering`, `AfterBreak_BothHaveNormalControl`, `LockUpTimer_IsReadAtUse` | Auto |
| L3.5 | New tuning carries lock-up timer 2.0 s and whiff time 0.4 s | Spec table | `LockUpTests.NewTuning_HasLockUpDefaults` | Auto |

### L4. CPU (COMBAT_SPEC CPU AI Lock Up/Grapple)

| # | Criterion | Source | Test(s) | Type |
|---|---|---|---|---|
| L4.1 | When it would strike a lockable player, the CPU goes for a lock-up at `cpuLockUpChance` (stepping into lock-up reach first if needed, never whiffing on purpose); at 0 it never does | Spec CPU AI | `OpponentBrainLockUpTests.LockUpChanceCertain_ApproachesAndLocksUpThePlayer`, `LockUpChanceZero_NeverLocksUp_Strikes` | Auto |
| L4.2 | In Lock Up with `cpuBodyslamChance` and `cpuWhipChance` 0 the CPU holds (no input) until the break, then decides again; Locked Up gives no input. (Step 2 adds the bodyslam choice, L6.) | Spec, D-031 | `OpponentBrainLockUpTests.InLockUp_CpuHoldsUntilTheBreak_ThenActsAgain`, `LockedUpCpu_GivesNoInput_UntilTheBreak` | Auto |
| L4.3 | Same seed, same choices | Spec CPU AI | `OpponentBrainLockUpTests.LockUpChoice_IsRepeatableWithTheSameSeed` | Auto |

### Lock-Up Slice step 1: human playtest checklist

Needs the presentation stand-ins (Lock Up, Locked Up, whiff and Break clips) before it can be judged visually.

1. Press K / A next to the CPU: does the lock-up range (feet about 1.7 apart or closer, same depth within 0.4) feel right? Too grabby or too fussy? (L1)
2. The snap: does the CPU visibly jump to 1.2 units in front of you? Is that spacing right for the art? (L1.2)
3. Lock up the CPU while it winds up a punch: is it clear the lock-up beat the punch? Try it a fraction later: the punch should win. (L1.3)
4. Whiff with nobody near: does 0.4 s of grabbing at air read as a mistake and feel punishable without being sluggish? (L2)
5. The 2.0 s hold with nothing to do (step 1): is the break (0.4 s) readable? (L3.4)
6. The CPU: how often does it go for a lock-up (25% of its strike choices)? Does stepping in for one look natural? (L4)
7. Both press K / A at once: does the coin flip feel fair? (L1.5)

## Lock-Up Slice step 2: Bodyslam

Grapple (A / K) during a lock-up performs a bodyslam (COMBAT_SPEC Lock Up/Grappling/Irish Whip Rules "Wrestler A presses the Grapple button", Grappling / Grappled states, Damage table, Knocked Down; ARCHITECTURE 6; D-033 art and timing). Tests: `Assets/Tests/EditMode/Combat/BodyslamTests.cs`, `Assets/Tests/EditMode/AI/OpponentBrainBodyslamTests.cs`.

Timeline (default tuning): Grapple press → A Grappling, B Grappled, `CurrentMove` Bodyslam, `PairedMoveStarted(Bodyslam)` → impact at the initiator's bodyslam Startup (Barry 1.208 s, Peaux 1.083 s, D-033; 1.15 s when the match has no wrestler definitions): 12 damage, `HitLanded`, `HealthChanged`, B still Grappled → 1.21 s later (Active 0.1 + Recovery 1.11, the rest of both clips) B Knocked Down (length from health), A Standing or Recovering. A knockout at the impact ends the match at once.

### L5. The bodyslam (COMBAT_SPEC, ARCHITECTURE 6, D-033)

| # | Criterion | Source | Test(s) | Type |
|---|---|---|---|---|
| L5.1 | Grapple pressed by A anywhere in the lock-up window (including the first tick after the lock-up and late in the window): A = Grappling, B = Grappled, `CurrentMove` = Bodyslam for both, `PairedMoveStarted(Bodyslam)` with initiator, receiver, facing, anchor and the bodyslam timing; no `MoveStarted`; no damage yet | Spec, ARCHITECTURE 6 | `BodyslamTests.GrappleInLockUp_StartsBodyslam_GrapplingAndGrappled_RaisesPairedMoveStarted`, `GrapplePressedLateInTheLockUpWindow_StillStartsBodyslam`, `CpuInitiator_SameRules` | Auto |
| L5.2 | Neither root moves at the start, during, or at the end of the bodyslam (the art assumes both stay `lockUpPairSpacing` apart). Since D-044 this is the no-throw path only (since D-045 only a disabled throw entry); a throwing slam is T1 | D-033, ARCHITECTURE 6 | `BodyslamTests.GrappleInLockUp_StartsBodyslam_*`, `MoveEnd_ReceiverKnockedDown_InitiatorStanding_RootsNeverMove` | Auto |
| L5.3 | Impact at the bodyslam Startup: Bodyslam damage (12) to B, `HitLanded(Bodyslam)` and `HealthChanged`; B stays Grappled (still on the clip) | Spec Damage table | `BodyslamTests.Impact_AtBodyslamStartup_AppliesDamage_ReceiverStaysGrappled` | Auto |
| L5.4 | At the end of the move (Startup + Active + Recovery): B Knocked Down with the normal health-based length (`KnockedDown` event), A Standing (or Recovering), both `CurrentMove` None; phase events Bodyslam Active → Recovery → None | Spec Grapple, Knocked Down, D-025 | `BodyslamTests.MoveEnd_ReceiverKnockedDown_InitiatorStanding_RootsNeverMove`, `Bodyslam_LowHealthReceiver_KnockedDownThenRecovering` | Auto |
| L5.5 | Bodyslam damage taking B to 0: Knocked Out at the impact, `MatchEnded` with A the winner | Spec Damage | `BodyslamTests.Bodyslam_ToZeroHealth_KnocksOutAtImpact_EndsTheMatch` | Auto |
| L5.6 | Neither wrestler has control during the bodyslam (no moves, movement, facing changes, second paired move) | Spec, D-031 | `BodyslamTests.DuringBodyslam_NeitherWrestlerHasControl` | Auto |
| L5.7 | After it, A has normal control (Strike over the downed B is a Stomp) | D-025 | `BodyslamTests.AfterBodyslam_InitiatorHasControl_AndCanStompTheDownedReceiver` | Auto |
| L5.8 | No bodyslam outside a lock-up: Grapple in range from Standing is a lock-up, out of range a whiff (presses during the whiff do nothing), Locked Up B's Grapple does nothing, Grapple during the break does nothing | Spec "A Grapple can only be performed when A is in Lock Up and B in Locked Up" | `BodyslamTests.GrapplePressInRange_OutsideALockUp_IsALockUp_NotABodyslam`, `GrapplePressOutOfRange_Whiffs_NoBodyslam`, `LockedUpWrestlerPressingGrapple_DoesNotBodyslam`, `GrappleDuringBreak_DoesNotBodyslam` | Auto |
| L5.9 | Bodyslam Startup comes from the initiator's `bodyslamStartupByInitiator` entry (Barry 0.525, Peaux 0.475 (D-036; were 1.208 / 1.083 under D-033) in the project asset; D-044 sets Barry to 0.62 with his v5 clip), else `bodyslamTiming`; Active and Recovery are shared (no-throw path; a throwing slam uses (Startup, 0, 0), T1.2) | D-033 | `BodyslamTests.PerInitiatorStartup_FromTheInitiatorsDefinition` | Auto (the project asset's entries are set; the Match scene passes the definitions only once MatchBootstrap does, see ARCHITECTURE 6) |
| L5.10 | Bodyslam damage and timing are read at use; new tuning carries damage 12 and Active + Recovery ≈ 1.209 s | Spec table, D-005 | `BodyslamTests.BodyslamDamageAndTiming_AreReadAtUse`, `NewTuning_HasBodyslamDefaults` | Auto |
| L5.11 | Strikes can't land on Grappling or Grappled | Spec allowed-state list | `StrikeAllowedStatesTests.CanBeStruck_MatchesSpecList` | Auto |

### L6. CPU bodyslam (COMBAT_SPEC CPU AI Lock Up/Grapple, demo steps 5-7)

| # | Criterion | Source | Test(s) | Type |
|---|---|---|---|---|
| L6.1 | Holding a lock-up it started, the CPU presses Grapple at `cpuBodyslamChance` per decision tick, the first roll one decision interval into the lock-up; the player is knocked down with bodyslam damage | Spec CPU AI, demo step 6 | `OpponentBrainBodyslamTests.BodyslamChanceCertain_LocksUp_ThenBodyslams_OneIntervalIn` | Auto |
| L6.2 | At bodyslam and whip chance 0 the CPU holds until the break | Spec CPU AI | `OpponentBrainBodyslamTests.BodyslamAndWhipChanceZero_HoldsTheLockUpUntilTheBreak` | Auto |
| L6.3 | No CPU input while Grappling; afterwards back to Idle / Evaluate | Demo step 7 | `OpponentBrainBodyslamTests.DuringItsBodyslam_CpuGivesNoInput_ThenReturnsToIdleEvaluate` | Auto |
| L6.4 | A Grappled CPU gives no input, then mashes once Knocked Down | D-031, D-025 | `OpponentBrainBodyslamTests.GrappledCpu_GivesNoInput_ThenIsKnockedDownAndMashes` | Auto |
| L6.5 | Same seed, same choices | Spec CPU AI | `OpponentBrainBodyslamTests.BodyslamChoice_IsRepeatableWithTheSameSeed` | Auto |

### Lock-Up Slice step 2: human playtest checklist

1. Lock up, then press K / A: does the slam start right away and feel responsive? Can you press too early (on the lock-up's first frame) and does that look abrupt? (L5.1)
2. Barry slams Peaux and Peaux slams Barry: does each clip play at its natural speed, with the health bar dropping exactly as the receiver hits the ground? (L5.3, L5.9; needs MatchBootstrap to pass the wrestler definitions, otherwise both use 1.15 s and play about 5% off)
3. Does the Knocked Down clip pick up cleanly where the Bodyslammed clip ends, or is there a jump? The receiver's root stays put while its lying body is drawn 1.1-1.5 units away from it; does the Knocked Down stand-in line up with that? (L5.2, L5.4)
4. Is 12 damage plus a knockdown the right reward compared with a 13-damage strike combo? (L5.3)
5. The CPU: with a 50% roll every 0.25 s it almost always slams within about half a second of locking up. Too predictable? Too punishing? (L6.1)
6. Bodyslam to knock out (low health): does the freeze on the impact frame read as a finish? (L5.5)

## Lock-Up Slice step 3: Irish Whip

Irish Whip (B / Space) during a lock-up whips the opponent (COMBAT_SPEC Lock Up/Grappling/Irish Whip Rules "Wrestler A presses Irish Whip button", Running, Tuning Values; CONTROLS B button; D-028; D-039 direction, choreography and art; ARCHITECTURE 6). Tests: `Assets/Tests/EditMode/Combat/IrishWhipTests.cs`, `Assets/Tests/EditMode/AI/OpponentBrainIrishWhipTests.cs`.

Timeline (Barry's staged choreography, also the fallback): B press → A Grappling (rooted, facing locked), B Running (whip run, faces the whip direction), both `CurrentMove` IrishWhip, `PairedMoveStarted(IrishWhip)` → runner root held on the f1 key (0–0.12 s), f2 key (0.12–0.22 s), f3 key (0.22–0.34 s) → release at 0.34 s (Active and Recovery phases start): runner at the f4 key, then runs at `runSpeed` → 0.67 s (Peaux whipping: 0.59 s) whip ends: A Standing or Recovering facing the whip direction; B keeps running (whip run, no control until 3.0 s after the press).

### L7. The Irish Whip (COMBAT_SPEC, D-028, D-039, ARCHITECTURE 6)

| # | Criterion | Source | Test(s) | Type |
|---|---|---|---|---|
| L7.1 | B pressed by A in the lock-up window: A = Grappling, B = Running (whip run, no control), `CurrentMove` IrishWhip for both, `PairedMoveStarted(IrishWhip)` with initiator, receiver, A's lock-up facing, anchor, `WhipDirection`, `WhipThrough` and the timing (Startup = f1 + f2 + f3, Active 0, Recovery = f4); no `MoveStarted`; no break | Spec, ARCHITECTURE 6 | `IrishWhipTests.WhipInLockUp_NoDirection_WhipsThrough_GrapplingAndRunning_RaisesPairedMoveStarted`, `CpuInitiator_SameRules`, `LockUpTests.DuringLockUp_InitiatorWhipPress_StartsTheIrishWhip_NoBreak` | Auto |
| L7.2 | Direction: the left/right part of the held stick outside the deadzone; with none (or up/down only) the way B faces, so B runs past A ("through") | D-039, CONTROLS | `IrishWhipTests.WhipDirection_FromHeldLeftRight_ElseReceiverFacing` (6 cases), `WhipDirectionFor_PureRule` | Auto |
| L7.3 | The runner faces the whip direction from the first tick; A's facing is locked during the whip and A has no control | D-039, D-028 | `IrishWhipTests.WhipDirection_*`, `DuringWhip_WhipperHasNoControl` | Auto |
| L7.4 | Runner path: root at whipper x + W x the per-frame keyed offset (held for each of f1, f2, f3, snapped on the frame change), then from the f4 key at `runSpeed`; same depth; whipper rooted. Keys and frame times per whipper (Barry / Peaux entries), else the shared fallback | D-039 | `IrishWhipTests.RunnerPath_Through_HoldsEachFrameKey_ThenRunsFromF4`, `RunnerPath_Away_HoldsEachFrameKey`, `PerWhipper_Choreography_FromTheWhippersDefinition` | Auto |
| L7.5 | The runner passes through the whipper: no wrestler blocking, no D-029 run-collision knockdown, no damage | D-039 | `IrishWhipTests.RunnerPassesTheWhipper_NoRunCollision_NoBlocking` | Auto |
| L7.6 | When f4 ends: A Standing (or Recovering), facing the whip direction, normal control; B still Running (whip run, `CurrentMove` None); phase events IrishWhip Active → Recovery → None for both | D-028, D-039 | `IrishWhipTests.WhipEnds_WhipperFree_FacingWhipDirection_RunnerKeepsRunning` | Auto |
| L7.7 | Whipped wrestler: no control at all (strikes, lock-ups, Run, movement) for `whipNoControlTime` (3.0 s, read at use); after it Run cancels the run and Strike ends it with Strike 1 | D-028, D-029 | `IrishWhipTests.WhippedWrestler_NoControlForNoControlTime_ThenRunCancels`, `AfterNoControlTime_StrikeEndsTheWhipRun_WithStrike1`, `NoControlTime_IsReadAtUse` | Auto |
| L7.8 | Whip run into the truck or pool: Irish Whip impact damage (8, not obstacle collision damage), `ObstacleHit`, Struck, or Knocked Down below 30; also when a frame key is stopped by the obstacle during the whip (the whipper's whip plays on) | Spec Tuning Values, D-027, D-030 | `IrishWhipTests.WhipRun_IntoObstacleAfterTheWhip_IrishWhipImpactDamage_Struck`, `WhipPath_KeyStoppedByObstacle_ImpactDuringTheWhip_WhipperPlaysOn`, `WhipImpact_BelowThreshold_KnocksDown` | Auto |
| L7.9 | Whip run into an arena end just ends the run (no damage), including a whip started near an arena end whose keyed path crosses the end (the runner stops at the end; the whipper's whip plays on) | D-027 | `IrishWhipTests.WhipRun_EndsAtTheArenaEnd_WithoutDamage`, `WhipThroughNearArenaEnd_RunEndsAtTheEnd_NoDamage_WhipperPlaysOn` | Auto |
| L7.10 | A strike on a whipped runner deals that strike's normal damage and puts it in Struck | D-028 | `IrishWhipTests.StrikeOnWhippedRunner_DealsNormalStrikeDamage` | Auto |
| L7.11 | No whip outside the lock-up window: Locked Up B's B press does nothing; B during the break does nothing | Spec, D-031 | `IrishWhipTests.LockedUpWrestlerPressingWhip_DoesNothing`, `WhipDuringBreak_DoesNothing` | Auto |
| L7.12 | New tuning: whip no-control time 3.0, Irish Whip impact damage 8, `cpuWhipChance` 0.5, fallback whip timing 0.34 / 0 / 0.33; whip timing read at use | Spec table, D-005 | `IrishWhipTests.NewTuning_HasIrishWhipDefaults`, `WhipTiming_IsReadAtUse` | Auto |

### L8. CPU Irish Whip (COMBAT_SPEC CPU AI "performs a grapple or Irish Whip")

| # | Criterion | Source | Test(s) | Type |
|---|---|---|---|---|
| L8.1 | Holding its own lock-up, on each decision tick the CPU rolls `cpuBodyslamChance` first, then `cpuWhipChance`; a whip press holds no direction (through); the first roll is one decision interval in | Spec CPU AI, D-039 | `OpponentBrainIrishWhipTests.WhipChanceCertain_LocksUp_ThenWhips_OneIntervalIn_NoDirection`, `BodyslamRollFirst_WhipOnlyWhenTheBodyslamRollFails` | Auto |
| L8.2 | No CPU input while it whips; afterwards back to Idle / Evaluate | Spec CPU AI | `OpponentBrainIrishWhipTests.DuringItsWhip_CpuGivesNoInput_ThenReturnsToIdleEvaluate` | Auto |
| L8.3 | Whipped, the CPU gives no input until its run ends (Stunned), then evaluates again | D-028 | `OpponentBrainIrishWhipTests.WhippedCpu_GivesNoInput_UntilTheRunEnds` | Auto |
| L8.4 | Same seed, same choices | Spec CPU AI | `OpponentBrainIrishWhipTests.WhipChoice_IsRepeatableWithTheSameSeed` | Auto |

### L9. Irish Whip presentation (ARCHITECTURE 6 presentation contract, D-039)

Tests: `Assets/Tests/PlayMode/IrishWhipPresentationTests.cs` (real `CombatMatch` ticked every frame before `WrestlerView`, project `CombatTuning`, real Barry / Peaux prefabs and definitions, fixed 60 fps step; four cases: Barry whips Peaux and Peaux whips Barry, through and away).

| # | Criterion | Source | Test(s) | Type |
|---|---|---|---|---|
| L9.1 | The whipper (Grappling + IrishWhip) plays its own 4-frame `IrishWhip` clip once, f4 held; the runner plays its normal Run clip | ARCHITECTURE 6, D-039 | `IrishWhipPresentationTests.*` | Auto |
| L9.2 | Clip holds equal the whipper's `irishWhipByWhipper` frame times (Barry 120/100/120/330 ms, Peaux 120/100/120/250 ms), the release (f4) is the HIT sprite, and the clip plays at 1x; on every rendered frame the whipper's sprite is the frame combat is on (never ahead of the runner's keyed spot) | ARCHITECTURE 6, D-039 | `IrishWhipPresentationTests.*` | Auto |
| L9.3 | f1 is drawn facing the lock-up facing, f2–f4 facing the whip direction: the whipper turns at f2 for a whip through only; combat facing is not changed by presentation | D-039 | `IrishWhipPresentationTests.*` | Auto |
| L9.4 | The runner is drawn in front of the whipper on every frame of the whip; both return to their own sorting order when the whip ends | D-039 | `IrishWhipPresentationTests.*` | Auto |
| L9.5 | The FrameTiming Inspector shows each whip clip with Hold (ms), HIT on f4, the whipper's four combat frame times and runner offsets (editable, Undo), a per-frame clip-vs-combat comparison, and "Match combat to this clip" (with confirmation) | D-039, ARCHITECTURE 4.2 | — | Manual |

### Lock-Up Slice step 3: human playtest checklist

The whipper's Irish Whip clips are in (L9).

1. Lock up, then Space / B with no direction: the CPU should run past you. Hold the other way: it runs away from you. Does each direction match what you expected to happen? (L7.2)
2. With the clips: is the pushing arm hidden behind the runner in f1–f3, and does the runner's per-frame stepping (no easing between keys) read as a push or as a jitter? (L7.4)
3. Does the whipper turn to the whip direction at the right moment (f2), and is control back at the right time after the follow-through (Barry 0.33 s, Peaux 0.25 s)? (L7.6)
4. Being whipped: do 3.0 s with no control feel fair? On most of the arena the run hits the end in about 1–2 s, so the no-control time rarely matters. (L7.7)
5. Whip into the truck or pool: is 8 damage plus Struck a good reward? Whip near an arena end: the runner stops at the end right next to you; does that look acceptable? (L7.8, L7.9)
6. Chase and strike the runner after your whip: is that possible and rewarding at the current run speed? (L7.10)
7. The CPU now whips about 1 in 3 of its lock-up moves (bodyslam 50%, then whip 50% each decision). Is the mix right? (L8.1)
8. Peaux's f2 sprite has a thin dark vertical line at the trimmed hand (visible above the runner's shoulder in the f2 frame of the capture): is it noticeable at game speed? (L9.1)
9. FrameTiming: change a whip hold, click "Match combat to this clip", rebuild, and play: does the whip speed change as expected with the arm still hidden? (L9.5)

---

## Bodyslam Throw (D-044)

Barry slams Peaux throws Peaux past Barry (COMBAT_SPEC Lock Up/Grappling rules "Bodyslam throw", Tuning Values; ARCHITECTURE 6 "Bodyslam throw (D-044): integration contract"; D-044). Since D-045 (2026-11-17) Peaux slams Barry throws Barry past Peaux by the same rules (Peaux's values 0.42 / 159 / 342 / 0.10; D-046 scaled the landing distances 1.25×, so the project asset is now Barry 477.5 px, Peaux 427.5 px); the no-throw path (L5) remains only as the fallback for a disabled entry. **Status: built**; every Auto row below names an existing test, all passing on 2026-11-16 (EditMode 521/522 with only the known ComboTiming failure, PlayMode 35/35). Human playtest checklist still open.

EditMode tests build the throw from their own `CombatTuning` fixture: a new instance has no `bodyslamThrowBySlammer` entries, so the existing `BodyslamTests` keep testing the no-throw path. Throw tests add a `BodyslamThrow` entry for the slammer's definition and inject `random01` (`() => 0f` = −10%, `() => 0.5f` = median, `() => 0.9999f` ≈ +10%). Values are read from the fixture, never hard-coded. Proposed files: `Assets/Tests/EditMode/Combat/BodyslamThrowTests.cs`, presentation cases in `CombatPresentationTests`.

Timeline (Barry's Starting points): Grapple press → A Grappling, B Grappled, `PairedMoveStarted(Bodyslam)` with `ThrowDirection` = −`Facing` and Timing (0.62, 0, 0) → 0–0.42 s neither root moves → 0.42 s release: B's root at 178 px from A's root along the throw → linear on x → 0.62 s landing at the drawn distance × 1.25 (D-046: 477.5 px ±10% root to root; D-044 set 382): 12 damage (+8 if the truck/pool stopped the flight), B Knocked Down (or Out), A Standing/Recovering facing the throw direction.

### T1. Combat (COMBAT_SPEC, ARCHITECTURE 6, D-044)

| # | Criterion | Source | Test(s) | Type |
|---|---|---|---|---|
| T1.1 | Per slammer: an enabled entry throws; a disabled entry, no entry, or no wrestler definitions gives the unchanged step 2 bodyslam (`ThrowDirection` 0, roots never move, B Knocked Down after Active + Recovery) | D-044 rollout | `BodyslamThrowTests.EnabledSlammer_Throws`, `DisabledOrMissingEntry_OldBodyslamUnchanged`, `NoDefinitions_NoThrow` | Auto |
| T1.2 | `PairedMoveStarted(Bodyslam)` carries `ThrowDirection` = −`Facing` (B's lock-up facing) and Timing (Startup = the slammer's `bodyslamStartupByInitiator`, Active 0, Recovery 0); both facings | D-044 throw direction | `BodyslamThrowTests.PairedMoveInfo_ThrowDirectionIsReceiversFacing_BothSides` | Auto |
| T1.3 | Before `releaseTime` neither root moves | D-044, ARCHITECTURE 6 | `BodyslamThrowTests.BeforeRelease_RootsDoNotMove` | Auto |
| T1.4 | From the release to the landing B's root x follows A.x + T × lerp(`releaseOffsetPx`, drawn distance, fraction) / 60 within one tick's step, y unchanged (lock-up depth); A's root never moves; B passes through A with no blocking or run collision | D-044 Starting point (linear) | `BodyslamThrowTests.Flight_IsLinearOnX_AtLockUpDepth_ThroughTheSlammer` | Auto |
| T1.5 | Landing at root-to-root distance `landingDistancePx` × (1 + `distanceVariance` × (2r − 1)) / 60 for r = 0, 0.5, ≈1 (−10%, median, +10%); `random01` is called exactly once per thrown slam and never for a slam without a throw | D-044 distance, variance | `BodyslamThrowTests.LandingDistance_FollowsTheInjectedRandom`, `RandomDrawnOncePerThrow_NeverWithoutThrow` | Auto |
| T1.6 | Landing at the impact time: one `HitLanded(Bodyslam)` with `bodyslamDamage`, `HealthChanged`; B Knocked Down on the same tick (health-based length, `KnockedDown` event, `FallSide` 0, no slide), then the D-043 get-up; A Standing (or Recovering) on the same tick, `HorizontalFacing` = T, `CurrentMove` None for both; phase events Active, Recovery, None in order | D-044 receiver, slammer free | `BodyslamThrowTests.Landing_DamageKnockdownAndSlammerFree_SameTick`, `Landing_LowHealthSlammer_Recovering` | Auto |
| T1.7 | The slammer can act on the tick after the landing (walk, strike; Strike in stomp range of B is a Stomp) | D-044 slammer free, D-025 | `BodyslamThrowTests.AfterLanding_SlammerHasControl` | Auto |
| T1.8 | Landing spot past an arena end: B stops at the end with normal clamping, lands there with 12 damage only, no `ObstacleHit` | D-044 blocked throw | `BodyslamThrowTests.BlockedByArenaEnd_StopsShort_NoExtraDamage` | Auto |
| T1.9 | Flight reaching the truck or the pool (at the lock-up depth): B stops at contact, `ObstacleHit` once on the contact tick, lands there at the landing time with `bodyslamDamage` + `obstacleCollisionDamage` in one `HitLanded`; a flight outside the obstacles' depth band takes no extra damage | D-044 blocked throw | `BodyslamThrowTests.BlockedByTruck_StopsShort_AddsObstacleDamage`, `BlockedByPool_*`, `FlightOutsideObstacleDepth_NoExtraDamage` | Auto |
| T1.10 | Knockout at the landing (to 0 health): B Knocked Out, `MatchEnded` with A the winner, A already Standing in the frozen match | D-044, spec Damage | `BodyslamThrowTests.LandingKnockout_EndsMatch_SlammerStanding` | Auto |
| T1.11 | Neither wrestler has control from the press to the landing (no movement, facing changes, moves) | Spec, D-031 | `BodyslamThrowTests.DuringThrow_NeitherWrestlerHasControl` | Auto |
| T1.12 | A blocked throw that leaves B overlapping A is separated by normal blocking afterwards (no stuck pair) | ARCHITECTURE 6 | `BodyslamThrowTests.BlockedNextToSlammer_BlockingSeparatesThem` | Auto |
| T1.13 | The throw entry is read at the press: edits during a slam apply to the next one; `releaseTime` above the Startup is clamped to it | D-005, ARCHITECTURE 6 | `BodyslamThrowTests.ThrowTuning_ReadAtPress_ReleaseClamped` | Auto |
| T1.14 | Project asset: Barry entry enabled (0.42 / 178 / 477.5 / 0.10), Peaux enabled (0.42 / 159 / 427.5 / 0.10) (landing distances 1.25 × the art-measured 382 / 342, D-046); both impacts 0.62. A copy with Peaux's entry disabled runs the old no-throw bodyslam | D-044, D-045, D-046 | `BodyslamThrowTests.ProjectAsset_BothSlammersThrow`, `ProjectAssetCopy_PeauxEntryDisabled_OldBodyslam` | Auto |
| T1.15 | CPU unchanged: a CPU Barry slams and throws through the same rules; a thrown CPU Peaux mashes once Knocked Down; the brain gives no input during the slam | Spec CPU AI, D-044 | existing `OpponentBrainBodyslamTests.*` plus `BodyslamThrowTests.CpuSlammer_SameRules` | Auto |

### T2. Presentation (ARCHITECTURE 6, D-044)

| # | Criterion | Source | Test(s) | Type |
|---|---|---|---|---|
| T2.1 | Barry_Bodyslam plays S1–S5 and Peaux_Bodyslammed R1–R7 then R6 held, with the default holds; R4 starts on the release tick and R6 on the landing tick (contact-scaled, 1x at the defaults) | D-044 timing | `BodyslamThrowPresentationTests.BarrySlamsPeaux_ThrowLeft` / `_ThrowRight` | Auto |
| T2.2 | Barry draws S1–S2 facing the lock-up facing and S3–S5 facing the throw direction, changing on the same rendered frame as S2 → S3; both throw directions | D-044, like D-039 | `BodyslamThrowPresentationTests.BarrySlamsPeaux_ThrowLeft` / `_ThrowRight` | Auto |
| T2.3 | R1–R3 drawn at the receiver root paired with S1–S3; R4–R7 drawn at the receiver root Combat moves (no child offset), oriented for the throw direction; R6 head toward Barry | D-044 | `BodyslamThrowPresentationTests.BarrySlamsPeaux_ThrowLeft` / `_ThrowRight` | Auto |
| T2.4 | The R6 → R7 → R6 tail plays after the receiver turns Knocked Down (not cut to the downed clip), then the downed pose is the same R6 with no jump; the crouch takes over at the get-up | D-044, D-043 | `BodyslamThrowPresentationTests.BarrySlamsPeaux_ThrowLeft` / `_ThrowRight` | Auto |
| T2.5 | No visible foot jump when Barry goes from S5 to the stand: his drawn feet stay within 1 px on that frame, both throw directions | D-044 | `BodyslamThrowPresentationTests.BarrySlamsPeaux_ThrowLeft` / `_ThrowRight` (root offset 0 and bottom-centre pivots for S3–S5 and the stand) | Auto + Human |
| T2.6 | Peaux's downed sprite is R6 for every knockdown and knockout (strike fall both sides, run collision, obstacle, bodyslam, stomp KO); fall3 → R6 lines up with the re-measured `downedMirrorShift`; since 2026-11-17 Barry's downed sprite is likewise his own R6 | D-044 replace everywhere, D-041 | `BodyslamThrowPresentationTests.DownedSprites_PeauxR6_BarryR6`, `PeauxStrikeKnockdown_PlaysHisFall` (updated) | Auto + Human |
| T2.7 | Peaux slams Barry throws (D-045): T2.1–T2.5 with the roles swapped on the project values; with Peaux's entry disabled in a tuning copy, the no-throw fallback keeps Barry's root still, plays no slam tail and ends on Barry's R6 | D-044 rollout, D-045 | `BodyslamThrowPresentationTests.PeauxSlamsBarry_ThrowLeft/Right`, `PeauxSlamsBarry_Throw*_EnabledInCopy`, `PeauxSlamsBarry_DisabledInCopy_NoThrow` | Auto |

### Bodyslam Throw: human playtest checklist

1. Barry slams Peaux, both directions and both sides of the arena: does the lift read, does Barry turn at the right moment (S3), and does Peaux fly over and land on Barry's far side? (T1.2, T2.2)
2. Release and flight: does R4 start where Barry lets go, and does the linear flight look right, or does Peaux seem to drift or hang before R5? (Linear motion puts R5 about 60 px short of the art's spot.) (T1.4, T2.3)
3. Distance: over ten or so slams, do landings vary noticeably but stay believable (±10% around 7.96 units root to root since D-046, about 7.2–8.8; Peaux's throw 7.13, about 6.4–7.8)? (T1.5)
4. Timing: S1–S5 120 / 120 / 180 / 100 / 100 ms, landing at 0.62 s. Too fast or too slow? Retune in the FrameTiming Inspector (Barry_Bodyslam and Peaux_Bodyslammed together) and keep release and impact matched. (T2.1)
5. Landing: does the R7 bounce read as force, and does Peaux then lie still in R6 with no pop when the downed clip takes over? Does the health bar drop on first contact? (T1.6, T2.4)
6. Slammer free at the landing: does Barry being able to act the moment Peaux lands feel right, or too strong? (T1.7)
7. Barry's feet when he returns to his stand after S5: any jump or slide? (T2.5)
8. Throws toward an arena end and into the truck and the pool: does stopping short look acceptable, and does the crash (sound, +8 damage) read? (T1.8, T1.9)
9. Peaux's new downed pose (R6) after a strike knockdown, run collision and obstacle crash, both fall sides: does the fall land into it cleanly? (T2.6)
10. Draw order during the lift and overhead (Barry in front): any frame where the wrong one covers the other? (ARCHITECTURE 6)
11. Peaux slams Barry (D-045): does Peaux's throw distance and timing feel right, does Barry's flight and landing read, and does Barry's new R6 downed pose look right? (T2.7)
12. The CPU as Barry: does being thrown about 8 units away (D-046) change the pace of the match in a good way? (T1.15)

## Focus (D-037)

Free wrestlers always face each other (COMBAT_SPEC "Focus (D-037)", CONTROLS Run and Focus, Tuning Values "Focus back-stance height"). Supersedes the input-driven facing rows M3.2, M3.3, M3.10, M4.1, M4.3, M4.4 (and the "facing away" parts of C1.10 and L1.4). Tests: `Assets/Tests/EditMode/Movement/FocusRulesTests.cs` (pure `FocusRules`), `Assets/Tests/EditMode/Movement/FocusTests.cs` (through `CombatMatch`), plus the rewritten rows above. The threshold is read from `CombatTuning.focusBackStanceHeightPx`; 60 px = 1 unit is the documented constant.

### F1. Facing the opponent (left/right)

| # | Criterion | Source | Test(s) | Type |
|---|---|---|---|---|
| F1.1 | A free wrestler (Standing, Walking, Recovering) faces the opponent left/right every tick, from either side | D-037 | `FocusRulesTests.FacingToward_OpponentRight_FacesRight_OpponentLeft_FacesLeft`; `FacingTests.Walk_AnyDirection_DoesNotTurn_KeepsFacingOpponent`, `Standing_AfterWalkingAnyDirection_FacesOpponent`; `RecoveringTests.Recovering_WalksAtReducedSpeed_StaysRecovering` | Auto |
| F1.2 | Walking away = backing up, still facing the opponent; movement input never turns a wrestler | D-037, CONTROLS | `FocusTests.WalkingAway_KeepsFacingOpponent_EveryTick`; `FacingTests.WalkDiagonally_AwayOrToward_HorizontalFacingStaysOnOpponent`; `CombatEventsTests.FacingChanged_StickNoiseAndSwings_DoNotFire`; PlayMode `PlayerInput_Keyboard_WalksAndRuns` (A held: facing and flip stay right) | Auto |
| F1.3 | Exactly vertically aligned: the last left/right facing is kept (both +1 and -1) | D-037 | `FocusRulesTests.FacingToward_EqualX_KeepsCurrentHorizontal` (2 cases); `FacingTests.VerticallyAligned_KeepsLastHorizontalFacing_WhileWalkingUpOrDown` | Auto |
| F1.4 | Crossing over flips both wrestlers, once each, at the crossing | D-037 | `FocusTests.CrossingOver_FlipsBoth_OnceEach` | Auto |
| F1.5 | Both face each other from the start, stance included | D-037 | `FocusTests.MatchStart_FacesEachOther_IncludingBackStance` (both sides), `FacingTests.MatchStart_WrestlersFaceEachOther` | Auto |
| F1.6 | A strike or lock-up pressed while backing away reaches toward the opponent (aimed this tick) | COMBAT_SPEC Focus "Input" | `FocusTests.Strike_PressedWhileWalkingAway_AimsAtOpponent_AndLands`, `LockUp_PressedWhileWalkingAway_AimsAtOpponent_AndLocksUp`; `LockUpTests.LockUp_AfterStickAway_FocusStillFacesOpponent_LocksUp` | Auto |

### F2. Stance (front / back)

| # | Criterion | Source | Test(s) | Type |
|---|---|---|---|---|
| F2.1 | Back stance only when the opponent is MORE than the threshold higher (larger world y); exactly the threshold, equal height or lower = front; holds on either side | D-037 | `FocusRulesTests.FacingToward_StanceThresholdBoundary` (both sides), `FacingToward_LowerOpponent_IsFront_AndHigherSeesLowerAsFront`, `FacingToward_UsesThePassedThreshold` | Auto |
| F2.2 | In a match: the opponent rises past the threshold -> this wrestler back, opponent front; back to front when they come down (checked every tick) | D-037 | `FocusTests.OpponentMovesHigher_BackStance_ThenFrontAgain`, `Cpu_PlayerMuchHigher_CpuBackStance` | Auto |
| F2.3 | Threshold = `focusBackStanceHeightPx` / 60 units; default 50 px | D-037, COMBAT_SPEC Tuning Values | `FocusRulesTests.BackStanceHeightUnits_IsPixelsOver60` (4 cases), `MatchCamera_PixelsPerUnit_Is60`, `NewTuning_FocusBackStanceHeight_Is100Px` | Auto |
| F2.4 | The threshold is read live: an edit mid-match changes the stance on the next tick | D-037 "live in Play Mode", D-005 | `FocusTests.BackStanceHeight_EditedMidMatch_AppliesNextTick` | Auto |

### F3. Locked facing

| # | Criterion | Source | Test(s) | Type |
|---|---|---|---|---|
| F3.1 | Striking: the opponent crosses behind during the wind-up; facing unchanged until the strike ends, then re-aims that tick; the strike reaches in its locked direction (whiff) | D-037 | `FocusTests.Striking_OpponentCrossesOver_FacingLockedUntilFree`, `StrikeTests.Strike_OpponentBehind_FacingLocked_Whiffs` | Auto |
| F3.2 | Struck: facing unchanged while Struck, re-aims when Struck ends | D-037 | `FocusTests.Struck_OpponentCrossesOver_FacingLockedUntilFree` | Auto |
| F3.3 | Knocked Down: facing unchanged while down; on getting up (Recovering, a free state) faces the opponent | D-037 | `FocusTests.KnockedDown_OpponentCrossesOver_FacingLockedUntilUp_ThenRecoveringFaces` | Auto |
| F3.4 | Lock-up whiff (a lock-up state, D-031): facing unchanged until the whiff ends | D-037 | `FocusTests.LockUpWhiff_OpponentCrossesOver_FacingLockedUntilFree` | Auto |
| F3.5 | Lock-up / bodyslam pair: facing held by the pair (receiver faces the initiator) | D-037, ARCHITECTURE 6 | `LockUpTests.LockUp_FromStanding_*`, `Simultaneous_AfterStickAway_BothStillReach_CoinFlipDecides`; `BodyslamTests.DuringBodyslam_NeitherWrestlerHasControl` (no facing changes) | Auto |
| F3.6 | Knocked Out: facing locked | D-037 | none directly (the match freezes at a knockout, C8) | **Gap** (low value) |

### F4. Running

| # | Criterion | Source | Test(s) | Type |
|---|---|---|---|---|
| F4.1 | Run direction = the left/right held on the press (beyond `moveDeadzone`), even away from the opponent | D-037, CONTROLS Run | `FocusRulesTests.RunDirection_HeldLeftOrRight_GoesThatWay_WhereverTheOpponentIs`; `RunningTests.Run_FromWalkingLeft_HoldingLeft_RunsLeft`, `Run_HoldingDiagonal_RunsAlongHeldHorizontal`, `Run_StartedAgainstEdge_EndsStandingSameTick`, `Run_AfterStopping_CanWalkAndRunAgain`; `StrikeTests.Strike_LandsOnRunningWrestler` (CPU); PlayMode `PlayerInput_Keyboard_WalksAndRuns` | Auto |
| F4.2 | No left/right held (nothing, up/down only, or inside the deadzone) -> toward the opponent; exactly aligned -> current facing | D-037 | `FocusRulesTests.RunDirection_NothingHeldOrWithinDeadzone_GoesTowardOpponent`, `RunDirection_NothingHeld_EqualX_KeepsCurrentFacing`; `RunningTests.Run_HoldingStraightUpOrDown_RunsTowardOpponent`, `Run_FromWalkingLeft_Released_RunsTowardOpponent`, `Run_LeftTiltInsideDeadzone_RunsTowardOpponent_OutsideRunsLeft` | Auto |
| F4.3 | The runner faces the run direction for the whole run (Focus off), then faces the opponent again the tick the run ends | D-037 | `FocusTests.RunningAway_FacesRunDirection_ThenFacesOpponentWhenRunEnds`, `RunnerPassesOpponent_OpponentTurnsToFollow_RunnerKeepsRunFacing`; `CombatEventsTests.FacingChanged_RunFromBackStance_*` | Auto |
| F4.4 | A non-running wrestler keeps facing a running opponent (turns as the runner passes) | D-037 | `FocusTests.RunnerPassesOpponent_OpponentTurnsToFollow_RunnerKeepsRunFacing`, `RunningAway_FacesRunDirection_*` | Auto |

### F5. Shared rules (CPU)

| # | Criterion | Source | Test(s) | Type |
|---|---|---|---|---|
| F5.1 | The CPU faces the player by the same rules: its own walk input doesn't turn it; back stance toward a much higher player; its Run with nothing held goes toward the player | D-037, CLAUDE.md shared rules | `FocusTests.Cpu_WalksAway_StillFacesPlayer_AndRunsTowardPlayerWithNothingHeld`, `Cpu_PlayerMuchHigher_CpuBackStance`; `SharedRulesTests.IdleCpu_NeverMovesOrChangesState_WhilePlayerActs`, `CpuAndPlayer_MirroredIntents_MirroredResults` | Auto |

### F6. Events

| # | Criterion | Source | Test(s) | Type |
|---|---|---|---|---|
| F6.1 | `FacingChanged` fires only on a real change (see M5.2) | 4.2, D-037 | `CombatEventsTests.FacingChanged_*`, `FocusTests.CrossingOver_FlipsBoth_OnceEach`, `OpponentMovesHigher_BackStance_ThenFrontAgain` (exactly 2 events) | Auto |

### F7. Feel (human)

| # | Criterion | Source | Test(s) | Type |
|---|---|---|---|---|
| F7.1 | Backing up while facing the opponent reads well (the walk clip played while moving away; no moonwalk look that confuses) | D-037 | none | **Human** |
| F7.2 | The 50 px back-stance height feels right: the back stance shows when the opponent is clearly "behind/above", not at small depth differences | D-037 | none | **Human** |
| F7.3 | No flip jitter when the wrestlers are nearly vertically aligned, and no front/back flicker when the height difference hovers around the threshold (there is no hysteresis by design) | D-037 | none | **Human** |
| F7.4 | Run direction feels right: held left/right on the press, else toward the opponent; tapping Run while backing away goes the expected way | D-037 | none | **Human** |
| F7.5 | The CPU looks engaged (always turned toward the player), and its runs and approaches read naturally | D-037 | none | **Human** |

### Focus: human playtest checklist

1. Walk away from the CPU in all 8 directions: you should back up while still facing it. Does that look and feel right? (F7.1)
2. Walk toward the trailer until you are well above the CPU (more than 50 px), then come back down: the CPU should switch to its back stance and back. Walk below it: you switch. Is 100 px a good height? (F7.2)
3. Stand almost exactly above or below the CPU and wiggle left/right; hover around the 50 px height difference. Any flip or stance flicker that looks bad? (F7.3)
4. Run with left, right, up/down and nothing held, on both sides of the CPU and while backing away. Does each run go where you expect? (F7.4)
5. Strike or lock up while the CPU crosses behind you: you stay turned until the move ends, then snap around. Does the snap read well? (F3, F7.3)
6. Watch the CPU (AI on) for a minute: does always facing you make it look engaged, and do its runs look sensible? (F7.5)

---

## Theatrics (D-046)

The "11 out of 10" theatrics pass (DECISION_LOG D-046): knockback and pushback (COMBAT_SPEC "Pushback on hits that don't knock down", "Falling down and knockback slide", Tuning Values), the bodyslam throw distance ×1.25, the match time hook for hitstop and slow motion (ARCHITECTURE 4.2 "Match time hook"), the Juice theatrics (ARCHITECTURE 4.7: red flash, blood, ground stains, impact stars, dust, screen shake, hitstop, KO slow-mo and punch-in), and the Match.unity lighting and post-processing (ARCHITECTURE 3.1). Values D-046 marks Starting point are read from `CombatTuning` or the `ImpactFeelTable` defaults in tests; only the default checks name numbers. **Status: built.** Last run 2026-11-17: EditMode 598/599 (only the known C1.4 `ComboTimingTests` failure), PlayMode 43/43.

Test files: `Assets/Tests/EditMode/Combat/PushbackTests.cs`, `Assets/Tests/EditMode/Combat/MatchClockTests.cs`, `Assets/Tests/EditMode/Juice/TheatricsRulesTests.cs`, `Assets/Tests/EditMode/Juice/TheatricsCombatCoverageTests.cs`, `Assets/Tests/EditMode/Juice/StruckClipTintTests.cs`, `Assets/Tests/PlayMode/MatchTimeHookSceneTests.cs`, `Assets/Tests/PlayMode/TheatricsSceneTests.cs`; updated rows C3.3, C4.6, C13.8, M3.5, T1.14.

### TH1. Knockback and pushback (Combat, COMBAT_SPEC, D-046)

| # | Criterion | Source | Test(s) | Type |
|---|---|---|---|---|
| TH1.1 | A Strike 1 or 2 that leaves the defender Struck pushes him `hitPushbackDistance` (0.2) on x away from the attacker, linearly over `pushbackDuration` (0.1 s), depth unchanged; the attacker does not move; nothing moves after the pushback; from either side | D-046, COMBAT_SPEC Pushback | `PushbackTests.Defaults_D046`, `Strike1_PushesStruckWrestlerAway_LinearOverDuration_DepthUnchanged`, `Strike1_FromTheRight_PushesTowardMinusX` | Auto |
| TH1.2 | Each hit restarts the pushback (combo hit 2 adds a second pushback) | COMBAT_SPEC Pushback | `PushbackTests.ComboHit2_RestartsThePushback` | Auto |
| TH1.3 | **The 3-hit combo still connects**: from feet touching to just inside the kick's reach (1.0, 1.6, 2.0, 2.2, 2.29 units) all three hits land and Strike 3 knocks down (slide, no pushback); the pushback is cut short at Strike 3 reach + hurt half width; the CPU's combo still knocks the player down | D-046 "small enough that the 3-hit combo still connects" | `PushbackTests.Combo_StillConnectsAllThreeHits` (5 cases), `Combo_PushbackIsCutShortAtTheKickReach`, `CpuCombo_StillKnocksThePlayerDown_WithPushback` | Auto |
| TH1.4 | A truck/pool crash that leaves the runner Struck pushes him `crashPushbackDistance` (0.4, 2× the hit pushback) away from the obstacle, never into it; a crash that knocks down slides the full knockdown slide instead | D-046 crash ×2, COMBAT_SPEC | `PushbackTests.TruckCrash_NotKnockedDown_PushesAwayFromTheTruck`, `TruckCrash_KnockedDown_SlidesInsteadOfPushback`; `RunningTests.Run_StopsAtTruck_StruckThenStanding`, `Run_StopsAtPool_StruckThenStanding` | Auto |
| TH1.5 | Pushback uses normal movement clamping (stops at an arena end); tuning edits apply to the next hit; 0 = no movement | D-046 "normal movement clamping", D-005 | `PushbackTests.Pushback_StopsAtArenaEnd`, `Pushback_TuningEdit_AppliesToTheNextHit`, `Pushback_Zero_DoesNotMove` | Auto |
| TH1.6 | Knockdown slide 1.0 unit over 0.45 s (was 0.5 / 0.35 under D-041), every other C4.6 rule unchanged | D-046 | `PushbackTests.Defaults_D046`, `KnockdownFallTests.Slide_MovesDistanceAwayOnX_LinearOverDuration_DepthUnchanged` (C4.6) | Auto |
| TH1.7 | Bodyslam throw landing distance 1.25×: project asset Barry 477.5 px, Peaux 427.5 px (all T1 rules unchanged) | D-046, D-044, D-045 | `BodyslamThrowTests.ProjectAsset_BothSlammersThrow` (T1.14) | Auto |
| TH1.8 | Pushback only while Struck: Struck ending early drops the rest; whip and bodyslam have no pushback | COMBAT_SPEC Pushback "Only while Struck" | none directly (the default Struck, 0.4 s, outlasts the 0.1 s pushback) | **Gap** (low value) |

### TH2. Match time hook: hitstop and slow motion (ARCHITECTURE 4.2, D-046)

| # | Criterion | Source | Test(s) | Type |
|---|---|---|---|---|
| TH2.1 | The idle hook passes real time through (scale 1); a hitstop freezes combat time for its real-time length, then runs normally; overlapping hitstops take the longest (no stacking) | ARCHITECTURE 4.2 | `MatchClockTests.Idle_ReturnsRealDtUnchanged_ScaleOne`, `Hitstop_FreezesForRequestedRealTime_ThenRunsNormally`, `Hitstop_Overlapping_TakesMax_NoStacking` | Auto |
| TH2.2 | Slow motion scales combat time for its real-time length; a frame crossing its end is split; a new request replaces the current one; a hitstop during slow motion freezes first, both on the real-time clock; invalid requests are ignored, the scale clamped | ARCHITECTURE 4.2 | `MatchClockTests.SlowMotion_*` (4), `HitstopDuringSlowMotion_FreezesFirst_BothCountRealTime`, `InvalidRequests_AreIgnored_ScaleClamped` | Auto |
| TH2.3 | Hitstop pauses the match timer and combat; every combat timing is unchanged in combat time (only the clock pauses) | D-046 "Combat rules and timings are unchanged" | `MatchClockTests.Hitstop_PausesMatchTimerAndCombat_TimingsUnchangedInCombatTime` | Auto |
| TH2.4 | Under the KO slow motion (0.25× for 1.0 s real after the KO hitstop) the knockout slide still finishes and `MatchEnded` fires once | D-046, ARCHITECTURE 4.2 | `MatchClockTests.SlowMotionKnockout_SlideStillFinishes_MatchEndedOnce` | Auto |
| TH2.5 | In Match.unity, `RequestHitstop` freezes the combat clock and both wrestler Animators, then resumes; `RequestSlowMotion` scales both; `Time.timeScale` stays 1 | D-046 "not `Time.timeScale` set by Juice" | `MatchTimeHookSceneTests.Hitstop_FreezesCombatClockAndAnimators_ThenResumes`, `SlowMotion_ScalesCombatClockAndAnimators`; `TheatricsSceneTests.*` (timeScale 1) | Auto |
| TH2.6 | The KO punch-in zooms in on the point and returns to the default size | D-046, ARCHITECTURE 3.1 | `MatchTimeHookSceneTests.PunchIn_ZoomsInOnPoint_ThenReturnsToDefault` | Auto |
| TH2.7 | Hitstop defaults: strike 1–2 50 ms, strike 3 / stomp 90 ms, crash / run collision 100 ms, slam 120 ms | D-046 Starting points | `TheatricsRulesTests.FeelDefaults_MatchD046Hitstops_AndScaleWithImpact` | Auto |
| TH2.8 | KO timing fits inside UI's 1.5 s real-time Victory hold: the KO hitstop is shorter than the 1.0 s slow motion it overlaps | D-046, ARCHITECTURE 4.2 "After the knockout" | `TheatricsRulesTests.KnockoutHitstop_FitsBeforeVictory` | Auto |

### TH3. Impacts, flash, blood, stains, shake (Juice, ARCHITECTURE 4.7, D-046)

| # | Criterion | Source | Test(s) | Type |
|---|---|---|---|---|
| TH3.1 | Impact classification: Strike 1/2 light, Strike 3 heavy, Stomp, Bodyslam slam; `ObstacleHit` is a crash (source = contact); both down with a runner and no hit is a run collision for both; a knockdown alone or damage alone still gives one impact; a hit's damage and knockdown ride on the hit (one impact) | ARCHITECTURE 4.7 | `TheatricsRulesTests.KindFor_MapsMoves` (5), `Hit_GivesDefenderOneImpact_FromAttacker`, `Strike3WithKnockdown_IsOneHeavyImpact`, `ObstacleHit_IsCrash_AwayFromContact`, `BothDownWithARunner_IsRunCollision_ForBoth`, `KnockdownAlone_IsKnockdown_SoItStillFlashes`, `DamageAlone_IsDamage`, `Empty_GivesNothing`, `Clear_EmptiesTheTick` | Auto |
| TH3.2 | **Every damage-dealing event and every knockdown / knockout gives its receiver an impact (so it flashes red), the same for both wrestlers**, checked against a real `CombatMatch`: combo hits 1–3 (player and CPU), stomp, bodyslam landing and its later knockdown, truck crash, pool crash, crash knockdown, run collision (0 and 10 damage), whip run into an obstacle, knockout blow | D-046 Red flash | `TheatricsCombatCoverageTests.*` (11) | Auto (see note) |
| TH3.3 | The knockout rides on the blow that caused it (exactly one knockout impact); a draw marks both | D-046 slow-mo KO | `TheatricsRulesTests.Knockout_RidesOnTheBlowThatCausedIt`, `Draw_KnocksOutBoth`; `TheatricsCombatCoverageTests.KnockoutBlow_IsOneKnockoutImpact` | Auto |
| TH3.4 | Sprays go away from the attacker / obstacle / other wrestler (a tie uses the fallback) | D-046 Blood | `TheatricsRulesTests.AwayFrom` (4), `SprayVelocity_GoesAwayFromSource_UnlessBackSplash` | Auto |
| TH3.5 | Feel scales with the impact: shake light < heavy < slam < knockout; blood light < heavy < slam < knockout; slams and crashes raise dust | D-046 Blood, Shake, Impact flashes | `TheatricsRulesTests.FeelDefaults_MatchD046Hitstops_AndScaleWithImpact`, `FeelTable_GetReturnsEachKind` | Auto |
| TH3.6 | The red flash holds then fades; a retrigger keeps the longer hold | D-046 Red flash | `TheatricsRulesTests.Flash_HoldsThenFades`, `Flash_RetriggerKeepsTheLongerHold` | Auto |
| TH3.7 | The baked red tint is gone from every `{Name}_Struck*` clip (SpriteRenderer colour keyed flat white), so the Juice flash is the only hit flash | D-046 "replaced", ARCHITECTURE 4.7 | `StruckClipTintTests.StruckClips_KeySpriteRendererColourFlatWhite` | Auto |
| TH3.8 | Drops arc and land on their ground line, inside the walkable band and below the launch point; particles expire and fade; a full particle list replaces the oldest; zero dt freezes them (hitstop) | D-046 Blood | `TheatricsRulesTests.Drop_ArcsAndLandsOnItsGroundLine`, `Particle_ExpiresAndFades`, `ParticleList_ReplacesOldestWhenFull`, `ZeroDt_FreezesParticles`, `GroundY_StaysInTheWalkableBand_AndBelowTheStart` | Auto |
| TH3.9 | Ground stains stay inside the walkable ground and never under the truck/pool; past the cap (80) the oldest fade and go (hard limit 2× the cap); effects of a wrestler behind a prop sort behind it | D-046 Blood (stains), ARCHITECTURE 4.7 | `TheatricsRulesTests.Stain_IsClampedInside_AndSkippedUnderObstacles`, `Stains_PastTheCap_OldestFadeAndGo`, `Stains_HardLimitIsTwiceTheCap`, `BehindObstacle_OnlyFartherBackThanItsFrontEdge_AndNearItsSides` | Auto |
| TH3.10 | Stains are cleared when the Match scene unloads | D-046 | none directly | **Human** (check on a rematch) |
| TH3.11 | Shake decays to zero, a weak kick never cuts a strong one, offsets snap to whole art pixels | D-046 Shake, ARCHITECTURE 3.1 | `TheatricsRulesTests.Shake_DecaysToZero`, `Shake_WeakKickDoesNotCutAStrongOne`, `Shake_SnapsToArtPixels` | Auto |
| TH3.12 | The impact star is symmetric pixel art made at runtime (no art file ships) | D-046 Impact flashes | `TheatricsRulesTests.PixelTextures_StarIsSymmetric` | Auto |
| TH3.13 | Match.unity has exactly one `CombatTheatrics`, at the scene root, still enabled after Start (it found a running match), with one runtime `JuiceFlash` SpriteRenderer under each wrestler; `Time.timeScale` stays 1 | ARCHITECTURE 4.7 "Wired" | `TheatricsSceneTests.CombatTheatrics_OnceAtSceneRoot_EnabledAfterStart_FlashUnderBothWrestlers` | Auto |

Note (TH3.2): the collector that fills `TickEvents` is private to the `CombatTheatrics` MonoBehaviour, so the test rebuilds it from the mapping in ARCHITECTURE 4.7. It proves the classifier covers every event Combat really raises, not that the MonoBehaviour subscribes correctly; TH3.13 and the playtest cover the wiring.

### TH4. Lighting and post-processing (Match.unity, ARCHITECTURE 3.1, D-046)

| # | Criterion | Source | Test(s) | Type |
|---|---|---|---|---|
| TH4.1 | The golden-hour look is kept and enhanced: warm global light, warm key light from the sky side, soft light pools, bloom, vignette, colour grading | D-046 Lighting, D-016 | none | **Human** |
| TH4.2 | Pixel-perfect rendering still works with the lights and post-processing on | D-046, D-013, D-017 | M8 rows cover the camera, not the rendered look | **Human** |
| TH4.3 | Wrestlers, blood and dust read clearly everywhere in the arena, including the far-right porch side | D-046 | none | **Human** |
| TH4.4 | Lighting is presentation only (no light reads or changes combat state) | ARCHITECTURE 3.1, CLAUDE.md | none (assembly rule: `RuralRumble.Lighting` references Core and URP only, nothing references it) | Review |

### Theatrics: human playtest checklist

1. Blood amount: small spray on strikes 1–2, bigger on strike 3 and stomps, big on slams, crashes and run collisions. Heavy but readable, or too much / too little? Do sprays fly away from the attacker or obstacle? (TH3.4, TH3.5)
2. Ground stains: do they build up over a match, stay on the dirt (never on the truck, pool, trailer or porch), draw under the wrestlers, and clear on a rematch? Does the 80-stain cap look right late in a long match? (TH3.9, TH3.10)
3. Screen shake: light on strikes, medium on strike 3 / stomps, heavy on slams, crashes and run collisions, heaviest on the KO. Too much anywhere? (TH3.11)
4. Hitstop feel (50 / 90 / 100 / 120 ms): do hits feel weightier, or does the game feel sticky or laggy, especially in a fast combo and while mashing? (TH2.7)
5. KO slow-mo and punch-in: 0.25× for about 1 s with the camera zooming in on the loser. Dramatic enough? Does the body stay framed while it slides, and does the Victory screen arrive at the right moment (not cut off, no long wait)? Try a KO by strike, stomp, slam, crash and run collision, and a draw. (TH2.4, TH2.6, TH2.8)
6. Red flash reads red on both wrestlers, on every hit, crash, run collision, knockdown and knockout, in the warm lighting and with the bloom. Does every hit look the same now that the clip tints are gone? Does any hit not flash? (TH3.2, TH3.6, TH3.7)
7. Impact stars and dust: white stars at the point of contact; dust on slam landings, knockdown landings and crashes. Do they line up with the art? (TH3.1)
8. Lighting mood and readability: golden hour kept and stronger; wrestlers readable everywhere, including the far-right porch side; nothing too dark or blown out by the bloom; the vignette does not hide the action at the arena ends. (TH4.1, TH4.3)
9. Lantern flicker: does it look like a lantern, not a strobe or a bug? Is it distracting in fights near it? (TH4.1)
10. Pixel-perfect: any shimmer, soft edges or sub-pixel crawl with the new lights and post-processing, at the default zoom and during the punch-in? (TH4.2)
11. Frame rate in a Windows build (not only the Editor): steady with lots of blood, stains and particles near the end of a long match?
12. Stomps after the longer slides: after a 1.0-unit knockdown slide, can you still walk over and stomp comfortably, and does the CPU still stomp? (TH1.6)
13. Pushback feel: does the 0.2-unit pushback make hits feel stronger without the combo whiffing? Does the 0.4-unit crash pushback off the truck and pool look right? (TH1.1, TH1.3, TH1.4)
14. CPU difficulty with pushback: does the CPU still land its combos and approach sensibly, or is it noticeably easier or harder? (TH1.3)
15. Bodyslam throw at 1.25×: do landings near the arena ends, truck and pool stop short more often, and does that look acceptable? (TH1.7, T1.8, T1.9)

## Footsteps (D-049): foot-contact signal

The presentation half of D-049 (ARCHITECTURE 4.8): each wrestler's walk and run clips raise one `FootContactEvents` contact on every frame where a foot meets the ground; Juice turns it into a sound (its rows are Juice's). Contact frames per clip are in ARCHITECTURE 4.8 "Contact frames (built)". **Status: signal built (Unity Animation & Tooling, 2026-11-18).** Last run 2026-11-18: EditMode 630/631 (only the known C1.4 `ComboTimingTests` failure; `SurfaceMapTests` 26/26, `FootContactEventsTests` 6/6), PlayMode 70/71 (`FootContactPresentationTests` 11/11; `CombatSceneTests.CpuBrain_ApproachesIdlePlayer_AndLandsAStrike` failed once and passed twice alone and in the run before, see report).

Test files: `Assets/Tests/PlayMode/FootContactPresentationTests.cs`, `Assets/Tests/EditMode/Footsteps/FootContactEventsTests.cs` (channel plumbing, Architect).

### FC1. Foot contacts (ARCHITECTURE 4.8, D-049)

| # | Criterion | Source | Test(s) | Type |
|---|---|---|---|---|
| FC1.1 | `{Name}_WalkFront`, `{Name}_WalkBack` and `{Name}_Run` (Barry and Peaux) carry one `OnFootContact` AnimationEvent per contact frame read from the art, at that sprite's start time from the FrameTiming holds, `intParameter` = foot; a rebuild keeps them | 4.8, D-049 | `FootContactPresentationTests.Walking_RaisesWalkContacts_AtContactFrames`, `Running_RaisesRunContacts` (check each clip's events against the 4.8 table) | Auto |
| FC1.2 | Walking N seconds (front and back, both wrestlers) raises exactly the contacts the clip owes for the clip time played, each on its contact frame's time (±1 frame), with Gait Walk, the foot from the event, the bound wrestler id and Position = the root feet point; the zero-weight clip of the Walking front/back blend raises nothing | 4.8 | `FootContactPresentationTests.Walking_RaisesWalkContacts_AtContactFrames` (4 cases) | Auto |
| FC1.3 | Running raises Run contacts on the run clip's contact frames (both wrestlers) | 4.8 | `FootContactPresentationTests.Running_RaisesRunContacts` | Auto |
| FC1.4 | Nothing while the Animator is paused (hitstop, `Animator.speed` 0); no repeat of the contact the pause landed on when playback resumes; under slow motion (0.25×) one contact per contact frame at the slowed rate | 4.8, D-046 | `FootContactPresentationTests.Hitstop_NoContactsWhilePaused_NoDuplicateOnResume` | Auto |
| FC1.5 | Nothing while Standing, Striking or in the Recovering walk; steps resume when Walking again | 4.8 | `FootContactPresentationTests.NoContacts_WhileStandingStrikingOrRecoveringWalk` | Auto |
| FC1.6 | Gait comes only from the layer-0 Walking / Running state that fired (any other state raises nothing); the loop an event belongs to is found even when the state info was read after the frame crossed the loop wrap | 4.8 | `FootContactPresentationTests.GaitFromState_And_EventLoop` | Auto |
| FC1.7 | Footsteps line up with the visible steps in game for both wrestlers, walking front and back and running, at walk and run speed. Uneven walk cadence in Barry's front and back walk and Peaux's front walk (from the art, see 4.8) is acceptable or needs retimed holds / new art | D-049 | none (contact sheets `footcontact_*.png` from the build) | **Human** |

## Footsteps (D-049): footstep player (Juice)

The Juice half of D-049 (ARCHITECTURE 4.8 "Footstep player"): `FootstepAudio` turns each foot contact into a step sound for the surface under the foot and the gait. **Status: built (Juice, 2026-11-18); wired into Match.unity by the Architect (2026-11-18): one `FootstepAudio` prefab instance at the scene root, no overrides, and `MatchBootstrap.surfaceMap` set to the Arena's `ArenaSurfaceMap`.** Architect run 2026-11-18 after wiring: EditMode 664/665 (only the known C1.4 `ComboTimingTests` failure), PlayMode 72/72 (including `CombatSceneTests.CpuBrain_ApproachesIdlePlayer_AndLandsAStrike`). Architect play check 2026-11-18 (saved Match.unity, Peaux as player vs Barry; scripted walk/run routes over grass, dirt and all three puddles for 16 s, then the player handed to a second `OpponentBrain` and fought brain vs brain to the knockout, 134 s): 209 contacts, 209 steps; all 12 wrestler × surface × gait sets heard; every step's set matched the surface map under its contact; no immediate variant repeats; step volumes 0.32–0.97 (none capped); 0 contacts or steps during hitstop (3086 frames at combat time scale 0, 47 hits) and none after the match ended; no Console errors or warnings. Last run 2026-11-18: EditMode 663/664 (only the known C1.4 `ComboTimingTests` failure; `FootstepRulesTests` 33/33), PlayMode 71/71. Play check 2026-11-18 (runtime instance of the prefab, unsaved scene, scripted walk/run routes for both wrestlers): 57 contacts, 57 steps, each on its contact's frame; all six sets heard from both wrestlers at the expected places; no variant repeats; none during three 0.4 s hitstops; no Console errors.

Test files: `Assets/Tests/EditMode/Juice/FootstepRulesTests.cs`, `Assets/Tests/EditMode/Footsteps/MatchFootstepWiringTests.cs`, `Assets/Tests/PlayMode/FootstepSceneTests.cs`.

### FS1. Footstep player (ARCHITECTURE 4.8, D-049)

| # | Criterion | Source | Test(s) | Type |
|---|---|---|---|---|
| FS1.1 | The set follows the surface under the planted foot and the gait: Dirt/Grass/Puddle × Walk/Run; any other surface value is Dirt | D-049 Surface map, 4.8 | `FootstepRulesTests.SetFor_SurfaceAndGait` (6 cases), `SetFor_UnknownSurface_IsDirt`, `Settings_SetFor_ReturnsEachField` | Auto |
| FS1.2 | A random variant with no immediate repeat per set; two-variant sets alternate strictly; one variant repeats | D-049 Sounds | `FootstepRulesTests.Picker_NeverRepeatsAndCoversAllVariants`, `Picker_TwoVariants_StrictlyAlternate`, `Picker_OneVariant_Repeats`, `Picker_RollEdges_StayInRange` | Auto |
| FS1.3 | Missing clips (git-ignored store audio absent) are skipped silently: only variants with a clip are picked, a set with none plays nothing, no errors | D-034 amendment, 4.6 | `FootstepRulesTests.Picker_SkipsMissingClips`, `Picker_OnlyOnePresent_PlaysIt_AndNoneMeansMinusOne`, `Picker_LastVariantGoneMissing_StillPicks`, `Set_IsPlayable_FalseForNullOrEmptyEntries` | Auto |
| FS1.4 | Level = clamp01(master × 10^((set trim + clip gain ± variation) / 20)); the project asset's clip gains equal the registry values; at the default master (0.6) and ±1 dB no step is capped | D-049 Mix, 4.8 | `FootstepRulesTests.DbToLinear_KnownValues`, `JitterDb_SpreadsEvenly`, `Volume_IsMasterTimesSummedDb`, `Volume_PositiveGainUnderHeadroom_IsNotClamped`, `Volume_ClampsToZeroOne`, `MaxRawVolume_FlagsClipping`, `ProjectSettings_MatchRegistryGains_AndNeverClamp`, `ProjectSettings_ClipsThatArePresent_AreInTheRightFolder` | Auto |
| FS1.5 | The prefab carries `FootstepAudio` with the settings asset assigned | 4.8 | `FootstepRulesTests.Prefab_HasFootstepAudio_WithSettingsAssigned` | Auto |
| FS1.6 | In a running match each contact plays its sound in the same frame, for both wrestlers, on the right set at each place (grass, dirt, each puddle), with overlapping steps not cutting each other off; nothing during hitstop or after the match ends | 4.8 | `FootstepSceneTests.Match_WalkingPlayer_RaisesContacts_AndPlaysWalkSteps` (PlayMode: one enabled FootstepAudio, SurfaceMap is the Arena's, a walking player raises Walk contacts and plays walk steps on the mapped set; the playback half is skipped with Ignore when the store audio is absent); play check 2026-11-18 (see status) for both wrestlers, every surface, hitstop and match end | Auto + Play check |
| FS1.7 | Steps sound right: each surface reads as itself (grass, gravelly dirt, splashy puddle), walk and run levels balanced against each other, steps well under hits and voices, no audible machine-gun effect from the two-clip sets' alternation | D-049 | none | **Human** |
| FS1.8 | The saved Match.unity has exactly one enabled `FootstepAudio` (prefab instance, at the root, settings assigned, separate from `CombatAudio`) and `MatchBootstrap.surfaceMap` set explicitly to the Arena's `ArenaSurfaceMap` | 4.6, 4.8 | `MatchFootstepWiringTests.MatchScene_HasOneEnabledFootstepAudioAtRoot_AndBootstrapSurfaceMapIsSet` (EditMode, preview scene) | Auto |

### Footsteps: human playtest checklist

1. Walk and run across the left grass, the yard dirt and each of the three puddles with each wrestler. Does each surface sound right where the art shows it (FS1.6, FS1.7)?
2. Level: are steps clearly under hits, grunts and the knockout groan, but still audible during a fight? Master 0.6 puts them about 4.4 dB under the D-049 starting levels (FS1.4).
3. Grass and puddle sets have only two clips each, so they alternate. Does that sound mechanical, especially when running (four steps a second)? If so, try pitch variation 0.02–0.03 in `FootstepSettings` (FS1.2).
4. Two wrestlers walking at once: does it get cluttered? (FS1.6)
5. Run levels: the running sets measure about 3 dB louder than walking by design. Does a run feel heavier without being too loud?

## Surface particles (D-050, Juice)

Steps and landings throw up particles from the surface under them (ARCHITECTURE 4.7 "Surface particles" and 4.8): water splashes with a ripple, dirt dust, grass blades; light when walking, heavier when running, a heavy burst along the body on a landing. `SurfaceParticles` is a second component on the `CombatTheatrics` prefab, so Match.unity needs no edit. **Status: built (Juice, 2026-11-18).** Last run 2026-11-18: EditMode 688/689 (only the known C1.4 `ComboTimingTests` failure; `SurfaceParticleRulesTests` 24/24), PlayMode 73/73 (including `SurfaceParticleSceneTests` and `CombatSceneTests.CpuBrain_ApproachesIdlePlayer_AndLandsAStrike`). After the water retune: EditMode 688/689 (same known failure), PlayMode 72/73 (`CombatSceneTests.CpuBrain_ApproachesIdlePlayer_AndLandsAStrike` failed once, the known flaky test, and passed alone straight after). Play check 2026-11-18 (saved Match.unity unchanged; both wrestlers on scripted input, placed by a scratch harness): walk and run on grass, dirt, the left and right puddles (walk also in the middle puddle), and a run collision (knockdown fall landing) on water, grass and dirt; every emission's surface matched the map under the foot; per-wrestler live step particles peaked at 18 (cap then 40). Water retune 2026-11-18 (designer: walk splash like the run splash, run bigger): walk and run through the left puddle with both wrestlers peaked at 54 live step particles each (cap now 120); frames `surfacefx2_walk_water.png`, `surfacefx2_run_water.png`; frames `surfacefx_*.png` in the Juice report.

### SP1. Surface particles (ARCHITECTURE 4.7 / 4.8, D-050)

| ID | Requirement | Source | Test | Type |
|---|---|---|---|---|
| SP1.1 | Surface × action picks the profile: Puddle → droplets + ripple, Dirt → dust puffs, Grass → blades; Walk / Run / Landing; a Dirt landing is the D-046 landing dust; any other surface value is Dirt | D-050, 4.7 | `SurfaceParticleRulesTests.Get_MapsSurfaceAndAction_ToItsProfile`, `UnknownSurface_IsDirt`, `Shapes_WaterDroplets_DirtPuffs_GrassBlades`, `ActionFor_Gait` | Auto |
| SP1.2 | Run is heavier than walk on every surface (more, faster, wider, kicked back opposite the facing); landings heavier than runs; dirt and grass walks stay at 7 particles or fewer, the water walk is a full splash (16, by designer request) and the water run is bigger (30 droplets, 4–7 px, 2 ripples), all under the landing; water has a ripple, grass blades are 1×3 to 1×5 px and tumble | D-050 | `SurfaceParticleRulesTests.Defaults_RunHeavierThanWalk_LandingHeaviest` (3), `Defaults_WaterHasRipples_GrassBladesAreThinStreaks`, `Launch_KickBackShare_GoesTowardKickDir_ElseOpposite`, `BladeOrientation_TumblesThroughFour_NoSpinHolds` | Auto |
| SP1.3 | Per-wrestler cap on live step particles (landings not counted); full list drops the oldest | D-050, 4.7 | `SurfaceParticleRulesTests.Allowed_RespectsCap` (5), `List_CountsStepParticlesPerWrestler_AndDropsOldestWhenFull`; `SurfaceParticleSceneTests` (21 run contacts at once stay within the cap) | Auto |
| SP1.4 | Landings spread along the body: the burst is split into parts along the lying sprite (80 % of its width, at most 1.3 units each side); each part uses the surface under it (dust only on dirt); shares sum to the total | D-050, 4.7 | `SurfaceParticleRulesTests.Segments_CoverTheSpan_SharesSumToTotal`, `BodyHalfSpan_FractionOfSprite_Capped`, `GroundDust_OnlyOnDirt`, `Scaled_RoundsAndNeverNegative` | Auto |
| SP1.5 | Water / grass particles never start on another surface (off-surface spawn points fall back to the foot); a ripple shrinks to stay on its puddle | D-050 | `SurfaceParticleRulesTests.KeepOnSurface_OffSurfaceFallsBackToFoot`, `FitHalfWidth_ShrinksRippleToStayOnWater` | Auto |
| SP1.6 | Combat time: particles freeze in hitstop (combat dt 0) and come back to their ground line; no step emission in hitstop | D-046, D-050 | `SurfaceParticleRulesTests.List_FreezesAtZeroDt_EndsOnGroundAndOnExpiry`; `SurfaceParticleSceneTests` (hitstop part) | Auto |
| SP1.7 | The CombatTheatrics prefab carries `SurfaceParticles` with both materials, CombatTheatrics references it, and sorting keeps ripples between the stains and the wrestlers, flying parts under the D-046 dust / stars / blood, behind batches under the props | 4.7 | `SurfaceParticleRulesTests.Prefab_CombatTheatrics_HasSurfaceParticles_Wired` | Auto |
| SP1.8 | In a running match real foot contacts emit on the surface the map gives under the foot, Walk while walking; a Run contact in the left puddle emits the full water-run splash and its ripple; nothing changes `Time.timeScale` | 4.8 | `SurfaceParticleSceneTests.Match_FootContacts_EmitOnTheSurfaceUnderTheFoot_WithinCap` (PlayMode) | Auto |
| SP1.9 | Both wrestlers walk and run on grass, dirt and each puddle, and land (slam, knockdown fall, KO fall) on each surface, with the right effect at the feet / along the body | D-050 | play check 2026-11-18 (see status; slam and KO landings use the same code path, not captured) | Play check |
| SP1.10 | Feel: walk subtle, run clearly heavier, landings heavy all around; water reads as water and grass as grass under the afternoon light; no clutter with two wrestlers | D-050 | none | **Human** |

### Surface particles: human playtest checklist

1. Walk and run both wrestlers through each puddle, over the grass strips and the dirt yard. Does each surface read as itself at a glance (SP1.10)?
2. Walk: subtle enough not to clutter, still noticeable? Run: clearly heavier, kicked back behind the runner?
3. Water colour (unlit pale blue-white with warm highlights) and grass colour (unlit green / yellow-green): right against the golden-hour yard, or too bright / too cool? Both use the unlit material on purpose (ARCHITECTURE 4.7).
4. Landings: bodyslam into a puddle, onto grass and onto dirt, plus knockdown and KO falls. Is the burst heavy and all around the body? Does a body lying half on water, half on dirt look right (each part on its own surface)?
5. Grass blades are 1 px wide streaks: readable at normal zoom, or should they be longer / more numerous?
6. Hitstop and KO slow motion: do the particles hang and drift with the rest of the effects?
7. Frame rate in a Windows build with both wrestlers running through puddles during a long match.

## Start screen intro: logo drop (UI & Match Flow; ARCHITECTURE 4.6 "Start screen intro", D-051)

The Start screen's root is transparent so the camera's live, drifting yard shows. The `title-block` (logo plus its dark 55 % panel) falls in from above the screen, slams down with a squash-and-recover bounce and a short UI jolt, then the blinking prompt appears. Juice owns the dim-to-full light reveal, camera shake, dust and playing the thud (see Juice's Start screen section). Timing lives in `StartIntroTimeline` / `StartIntroSequence` (`Assets/Scripts/UI/`), Starting points tuned on `StartScreenController` → `Intro`: start delay 0.3 s, fall 0.45 s (ease-in power 2), impact at 0.75 s, bounce 0.25 s (squash 0.18), jolt 0.2 s (10 px), prompt 0.6 s after impact (1.35 s). **Status: built (UI, 2026-11-24).** EditMode 728/729 (only the known C1.4 `ComboTimingTests` failure; `StartIntroTimelineTests` 25/25). Play check not run (see SI1.8).

### SI1. Logo drop and skip

| ID | Requirement | Source | Test | Type |
|---|---|---|---|---|
| SI1.1 | `.start-root` has no background colour or image (live backdrop visible); `title-block` keeps its 55 % dark panel and falls with the logo | Start screen upgrade | `Assets/UI/StartScreen.uss` (inspection) | Inspection |
| SI1.2 | Phases over time: Waiting (logo above the screen) → Falling (ease-in, accelerating) → Bouncing → Revealing → Ready (prompt) | 4.6 | `StartIntroTimelineTests.PhaseAt_FollowsTheTimeline` (10 cases), `FallProgress_StartsAbove_EasesIn_EndsAtRest`, `Pose_AboveScreenBeforeFall_AtRestAfterSettle`, `Defaults_AreTheStartingPoints` | Auto |
| SI1.3 | Landing: wider and shorter on impact, smaller opposite overshoot, settles to 1×1 by the end of the bounce; jolt only for the jolt time after impact | Start screen upgrade | `StartIntroTimelineTests.Squash_WiderShorterOnImpact_OvershootsThenSettles`, `Shake_OnlyForShakeDuration_AfterImpact`, `ZeroDurations_DoNotDivideByZero` | Auto |
| SI1.4 | Uninterrupted: `StartScreenEvents.RaiseLogoLanded(false)` and `UiSound.LogoSlam` exactly once, in the impact frame (not after the bounce); prompt exactly once at impact + prompt delay; UI is the only raiser of LogoSlam | 4.6 | `StartIntroTimelineTests.Uninterrupted_RaisesLandedOnceWithSlamAtImpact_ThenShowsPrompt`, `PromptNotVisible_UntilPromptTime` | Auto |
| SI1.5 | A press before the prompt skips: logo snaps to rest, `RaiseLogoLanded(true)` if not already raised, no LogoSlam, prompt shown at once, game not started; landed never raised twice | 4.6 | `StartIntroTimelineTests.PressDuringFall_Skips_RaisesLandedSkipped_NoSlam_ShowsPrompt_DoesNotStart`, `PressDuringBounce_SnapsToRest_DoesNotRaiseLandedAgain` | Auto |
| SI1.6 | The next press after the prompt starts the game once (UiSound.Start, `StartScreenFlow.NextScene`); presses inside the input delay (0.2 s) after the screen opens, or after a skip, are ignored | D-003 | `StartIntroTimelineTests.PressInsideInputDelay_IsIgnored`, `PressAfterSkip_StartsGame_OnlyOnce_AfterInputDelay`, `PressAfterPromptShownNaturally_StartsGame`; `StartScreenFlowTests` | Auto |
| SI1.7 | Keyboard and controller both skip and start (any button, `InputSystem.onAnyButtonPress`) | CONTROLS.md, D-019 | none | Play check |
| SI1.8 | In Play mode on Start.unity: logo falls, slams, bounces, prompt appears and blinks; skip works; lights and thud line up with the impact | 4.6 | not run 2026-11-24 (Editor busy with another agent's test run) | Play check |
| SI1.9 | Feel: the drop reads as a heavy arcade slam, the bounce is quick, the logo is readable over the lit porch at 16:9 | Start screen upgrade | none | **Human** |

### Start screen intro: human playtest checklist

1. Open the Start scene: does the logo fall from fully off-screen (no flash at its resting place on the first frame)?
2. Does the fall feel heavy (accelerating) and the squash-and-bounce quick, not rubbery? Tune `fallEasePower`, `squashAmount`, `bounceDuration` on `StartScreenController` → `Intro`.
3. Do the UI jolt, Juice's camera shake, the light ramp and the thud all land on the same frame?
4. Is the 0.6 s wait before the prompt right, or does it feel slow?
5. Press a key, then a controller button, during the fall: the logo snaps down, lights go straight to full, no thud, the prompt shows, and the game does not start until the next press.
6. Is the title readable over the lit porch with the 55 % panel at 1920×1080 and at other 16:9 sizes?

## Pipeline content import (D-052, Editor tooling)

`PipelineContentImporter` lands the Dynamic Content Pipeline's JSON (`Tools/DynamicContent/outputs/`) in the wrestler definitions with no hand copying (ARCHITECTURE 4.4). **Status: built (2026-11-29).** `PipelineContentTests` 4/4. End-to-end check on 2026-11-29: Barry's tagline was edited in `barry_character.json` with the Editor open, and `Barry.asset` changed to match within about 2 s, with no menu action. The Console logged the import and each file's provenance. Restoring the JSON with `git checkout` restored the asset the same way, leaving no diff.

### PC1. Pipeline content import (ARCHITECTURE 4.4, D-052)

| ID | Requirement | Source | Test | Type |
|---|---|---|---|---|
| PC1.1 | `<id>_character.json`: `display_name` → `fullName`, `tagline` → `tagline` (trimmed), matched to the WrestlerDefinition whose name is the id in lower case; `description` is not imported | D-052 | `PipelineContentTests.Character_MapsDisplayNameAndTagline_ById` | Auto |
| PC1.2 | `victory_messages.json`: lines grouped by `winner`, in file order, replace that wrestler's `victoryLines` | D-052 | `PipelineContentTests.Victory_GroupsLinesByWinner_InFileOrder` | Auto |
| PC1.3 | Unknown files are ignored; a file with no id, or a message with no winner or text, gives a warning and is skipped; nothing throws | D-052 | `PipelineContentTests.BadOrUnknownFiles_WarnOrAreIgnored_NeverThrow` | Auto |
| PC1.4 | The committed Barry and Peaux assets match the committed pipeline outputs (the game shows exactly the pipeline's text) | D-052 | `PipelineContentTests.ProjectWrestlers_MatchPipelineOutputs` | Auto |
| PC1.5 | Changing an output file with the Editor open updates the asset automatically. An unchanged file writes nothing | D-052 | end-to-end check (see status) | Play check |
