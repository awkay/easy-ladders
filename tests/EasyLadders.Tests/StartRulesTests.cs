using System;
using System.Collections.Generic;
using EasyLadders.Core.Climb;
using EasyLadders.Core.Settings;
using Xunit;

namespace EasyLadders.Tests
{
    /// <summary>
    /// Ladder selection by gaze. The geometry is the Type VIIC interior as shipped with the game (2026.1): link
    /// start/end positions and link forward vectors read from the interiors bundle. Type VIIB and VIIC/41 use the
    /// same conning-tower ladders.
    /// </summary>
    public class StartRulesTests
    {
        private static readonly LadderSettings Defaults = new LadderSettings();

        // ------------------------------------------------------------------ Type VIIC ladders (one per direction)

        /// <summary>Control room -> conning tower (foot in the control room).</summary>
        internal static LadderCandidate ControlRoomUp => Link(1, true, V(-0.37f, 100.03f, 3.36f), V(-0.18f, 102.69f, 3.36f), V(1, 0, 0));

        /// <summary>Conning tower -> control room (top in the conning tower).</summary>
        internal static LadderCandidate TowerDownToControlRoom => Link(2, false, V(-0.18f, 102.69f, 3.36f), V(-0.37f, 100.03f, 3.36f), V(1, 0, 0));

        /// <summary>Conning tower -> bridge ("Observation"; foot in the conning tower).</summary>
        internal static LadderCandidate TowerUpToBridge => Link(3, true, V(-0.62f, 102.51f, 3.34f), V(0.29f, 105.07f, 3.09f), V(1, 0, 0));

        /// <summary>Bridge -> conning tower (the tower hatch, on the exterior deck).</summary>
        internal static LadderCandidate BridgeDownToTower => Link(4, false, V(0.29f, 105.07f, 3.09f), V(-0.62f, 102.51f, 3.34f), V(1, 0, 0));

        /// <summary>Bridge -> main deck (outside ladder).</summary>
        internal static LadderCandidate BridgeDownToDeck => Link(5, false, V(0.28f, 105.06f, 1.62f), V(1.34f, 103.15f, 1.28f), V(-1, 0, 0));

        /// <summary>Main deck -> bridge.</summary>
        internal static LadderCandidate DeckUpToBridge => Link(6, true, V(1.34f, 103.15f, 1.28f), V(0.28f, 105.06f, 1.62f), V(-1, 0, 0));

        internal static List<LadderCandidate> AllLadders => new List<LadderCandidate>
        {
            ControlRoomUp, TowerDownToControlRoom, TowerUpToBridge, BridgeDownToTower, BridgeDownToDeck, DeckUpToBridge,
        };

        /// <summary>Where the game puts you after climbing from the control room: the start of the way back down.</summary>
        internal static readonly Vec3 JunctionFeet = V(-0.18f, 102.69f, 3.36f);

        // ------------------------------------------------------------------ the stacked-ladder junction

        [Fact]
        public void AtTheJunctionLookingUpPicksTheLadderUp()
        {
            Assert.Equal(3, Pick(Standing(JunctionFeet, Gaze(45f, 1, 0))));
            Assert.Equal(3, Pick(Standing(JunctionFeet, Gaze(70f, 1, 0))));
        }

        [Fact]
        public void AtTheJunctionLookingDownPicksTheLadderDown()
        {
            Assert.Equal(2, Pick(Standing(JunctionFeet, Gaze(-45f, 1, 0))));
            Assert.Equal(2, Pick(Standing(JunctionFeet, Gaze(-60f, 1, 0))));
            Assert.Equal(2, Pick(Standing(JunctionFeet, Gaze(-85f, 1, 0))));
        }

        [Fact]
        public void AtTheJunctionLookingLevelAtTheLadderPicksTheLadderUp()
        {
            // Level gaze counts as "up or ahead": the way down needs a look down into the hatch.
            Assert.Equal(3, Pick(Standing(JunctionFeet, Gaze(0f, 1, 0))));
        }

        [Fact]
        public void AtTheJunctionTheOldNearestStartRuleWouldHavePickedTheWayDown()
        {
            // 0.1.0 ranked by distance to the start point: after climbing up you stand on the start of the way
            // back down (0 m), while the foot of the next ladder is 0.44 m away. That is why it went back down.
            PlayerState p = Standing(JunctionFeet, Gaze(45f, 1, 0));
            Assert.True(StartRules.Look(p, TowerDownToControlRoom).Reach < 0.01f);
            Assert.InRange(StartRules.Look(p, TowerUpToBridge).Reach, 0.4f, 0.5f);
        }

        [Fact]
        public void AtTheJunctionLookingAwayFromBothPicksNothing()
        {
            PlayerState p = Standing(JunctionFeet, Gaze(0f, -1, 0));
            Assert.Equal(-1, Pick(p));
            Assert.Equal(StartVerdict.NotLookedAt, StartRules.EvaluateInteract(Defaults, p, TowerUpToBridge));
            Assert.Equal(StartVerdict.LookDown, StartRules.EvaluateInteract(Defaults, p, TowerDownToControlRoom));
        }

        // ------------------------------------------------------------------ single ladders

        [Fact]
        public void FootOfALadderLevelGazeFromAStepBackPicksIt()
        {
            PlayerState p = Standing(V(-1.17f, 100.03f, 3.36f), Gaze(0f, 1, 0));
            Assert.Equal(1, Pick(p));
            Assert.True(StartRules.Look(p, ControlRoomUp).GazeAngle < 5f);
        }

        [Fact]
        public void FootOfALadderStandingRightAgainstItPicksIt()
        {
            // 0.1.0's failure: standing between the link start and the rungs, the start point was behind you.
            PlayerState p = Standing(V(-0.15f, 100.03f, 3.36f), Gaze(10f, 1, 0));
            Assert.Equal(1, Pick(p));
        }

        [Fact]
        public void FootOfALadderLookingAtTheFloorDoesNotClimb()
        {
            PlayerState p = Standing(V(-1.17f, 100.03f, 3.36f), Gaze(-40f, 1, 0));
            Assert.Equal(StartVerdict.LookUpOrAhead, StartRules.EvaluateInteract(Defaults, p, ControlRoomUp));
        }

        [Fact]
        public void LaddersOnOtherDecksAreIgnored()
        {
            PlayerState p = Standing(V(-1.17f, 100.03f, 3.36f), Gaze(0f, 1, 0));
            Assert.Equal(StartVerdict.WrongLevel, StartRules.EvaluateInteract(Defaults, p, TowerDownToControlRoom));
            Assert.Equal(StartVerdict.WrongLevel, StartRules.EvaluateInteract(Defaults, p, TowerUpToBridge));
        }

        [Fact]
        public void BridgeHatchNeedsALookDown()
        {
            Vec3 feet = V(0.29f, 105.07f, 2.35f);
            Assert.Equal(StartVerdict.LookDown, StartRules.EvaluateInteract(Defaults, Standing(feet, Gaze(0f, 0, 1)), BridgeDownToTower));
            Assert.Equal(4, Pick(Standing(feet, Gaze(-60f, 0, 1))));
        }

        [Fact]
        public void BetweenTwoDownLaddersTheOneLookedAtWins()
        {
            Vec3 feet = V(0.3f, 105.07f, 2.35f);
            Assert.Equal(4, Pick(Standing(feet, Gaze(-60f, 0, 1))));  // toward the tower hatch
            Assert.Equal(5, Pick(Standing(feet, Gaze(-60f, 0, -1)))); // toward the outside ladder
        }

        [Fact]
        public void ReachIsMeasuredFromTheEyesToTheStartAndIsInclusive()
        {
            var c = ControlRoomUp;
            PlayerState at = Standing(V(-1.87f, 100.03f, 3.36f), Gaze(0f, 1, 0));
            PlayerState beyond = Standing(V(-1.88f, 100.03f, 3.36f), Gaze(0f, 1, 0));
            Assert.Equal(1.5f, StartRules.Look(at, c).Reach, 3);
            Assert.Equal(StartVerdict.Start, StartRules.EvaluateInteract(Defaults, at, c));
            Assert.Equal(StartVerdict.TooFar, StartRules.EvaluateInteract(Defaults, beyond, c));
            Assert.Equal(StartVerdict.Start, StartRules.EvaluateInteract(new LadderSettings { InteractDistance = 2f }, beyond, c));
        }

        [Fact]
        public void MaxGazeAngleIsASetting()
        {
            // Looking 50 degrees to the side of the ladder.
            PlayerState p = Standing(V(-1.17f, 100.03f, 3.36f), Gaze(0f, (float)Math.Cos(0.87), (float)Math.Sin(0.87)));
            Assert.Equal(StartVerdict.NotLookedAt, StartRules.EvaluateInteract(Defaults, p, ControlRoomUp));
            Assert.Equal(StartVerdict.Start, StartRules.EvaluateInteract(new LadderSettings { MaxGazeAngle = 60f }, p, ControlRoomUp));
        }

        [Fact]
        public void DownGazePitchIsASetting()
        {
            PlayerState p = Standing(JunctionFeet, Gaze(-50f, 1, 0));
            Assert.Equal(2, Pick(p));
            Assert.Equal(StartVerdict.LookDown, StartRules.EvaluateInteract(new LadderSettings { DownGazePitch = 55f }, p, TowerDownToControlRoom));
        }

        [Fact]
        public void AimSegmentSkipsTheFootOfLaddersUpAndStartsJustBelowTheTopOfLaddersDown()
        {
            Vec3 from;
            Vec3 to;
            StartRules.AimSegment(TowerUpToBridge, out from, out to);
            Assert.Equal(102.51f + StartRules.UpClearance, from.Y, 3);
            Assert.Equal(105.07f, to.Y, 3);
            StartRules.AimSegment(TowerDownToControlRoom, out from, out to);
            Assert.Equal(102.69f - StartRules.DownClearance, from.Y, 3);
            Assert.Equal(-0.37f + StartRules.FaceOffset, to.X, 3); // moved toward the rungs
        }

        // ------------------------------------------------------------------ interact key gates

        [Fact]
        public void InteractKeyIgnoresInputArmingCooldownAndQueue()
        {
            var c = TowerUpToBridge;
            c.Armed = false;
            c.Occupied = true;
            PlayerState p = Standing(JunctionFeet, Gaze(45f, 1, 0));
            p.ForwardInput = 0f;
            p.SecondsSinceLastLink = 0f;
            Assert.Equal(StartVerdict.Start, StartRules.EvaluateInteract(Defaults, p, c));
        }

        [Fact]
        public void InteractKeyNeedsFreeInputAnIdlePlayerAndTheFeature()
        {
            PlayerState p = Standing(JunctionFeet, Gaze(45f, 1, 0));
            var blocked = p;
            blocked.InputBlocked = true;
            var busy = p;
            busy.Busy = true;
            Assert.Equal(StartVerdict.InputBlocked, StartRules.EvaluateInteract(Defaults, blocked, TowerUpToBridge));
            Assert.Equal(StartVerdict.Busy, StartRules.EvaluateInteract(Defaults, busy, TowerUpToBridge));
            Assert.Equal(StartVerdict.FeatureOff, StartRules.EvaluateInteract(new LadderSettings { InteractKeyEnabled = false }, p, TowerUpToBridge));
            Assert.Equal(StartVerdict.FeatureOff, StartRules.EvaluateInteract(new LadderSettings { Enabled = false }, p, TowerUpToBridge));
        }

        // ------------------------------------------------------------------ walk-into (opt-in)

        private static readonly LadderSettings WalkIn = new LadderSettings { AutoClimb = true };

        [Fact]
        public void WalkIntoIsOffByDefault()
        {
            Assert.False(Defaults.AutoClimb);
            Assert.Equal(StartVerdict.FeatureOff, StartRules.EvaluateAuto(Defaults, Walking(V(-0.8f, 100.03f, 3.36f), Gaze(0f, 1, 0)), ControlRoomUp));
        }

        [Fact]
        public void WalkIntoUsesTheSameGazeSelectionWithTheShorterReach()
        {
            Assert.Equal(StartVerdict.Start, StartRules.EvaluateAuto(WalkIn, Walking(V(-0.8f, 100.03f, 3.36f), Gaze(0f, 1, 0)), ControlRoomUp));
            Assert.Equal(StartVerdict.TooFar, StartRules.EvaluateAuto(WalkIn, Walking(V(-1.1f, 100.03f, 3.36f), Gaze(0f, 1, 0)), ControlRoomUp));
            Assert.Equal(StartVerdict.NotLookedAt, StartRules.EvaluateAuto(WalkIn, Walking(V(-0.8f, 100.03f, 3.36f), Gaze(0f, 0, 1)), ControlRoomUp));
        }

        [Fact]
        public void WalkIntoStandingRightAgainstTheLadderStillStarts()
        {
            Assert.Equal(StartVerdict.Start, StartRules.EvaluateAuto(WalkIn, Walking(V(-0.15f, 100.03f, 3.36f), Gaze(10f, 1, 0)), ControlRoomUp));
        }

        [Fact]
        public void WalkIntoWithClassicKeysNeverStartsADescent()
        {
            PlayerState p = Walking(JunctionFeet, Gaze(-60f, 1, 0));
            Assert.Equal(StartVerdict.ClassicKeysDownLadder, StartRules.EvaluateAuto(WalkIn, p, TowerDownToControlRoom));
            var traversal = new LadderSettings { AutoClimb = true, ClassicKeys = false };
            Assert.Equal(StartVerdict.Start, StartRules.EvaluateAuto(traversal, p, TowerDownToControlRoom));
        }

        [Fact]
        public void WalkIntoNeedsForwardInputAndRespectsTheCooldown()
        {
            PlayerState p = Walking(V(-0.8f, 100.03f, 3.36f), Gaze(0f, 1, 0));
            var idle = p;
            idle.ForwardInput = 0.4f;
            var justOff = p;
            justOff.SecondsSinceLastLink = 0.2f;
            Assert.Equal(StartVerdict.NoForwardInput, StartRules.EvaluateAuto(WalkIn, idle, ControlRoomUp));
            Assert.Equal(StartVerdict.CoolingDown, StartRules.EvaluateAuto(WalkIn, justOff, ControlRoomUp));
        }

        [Fact]
        public void WalkIntoSkipsDisarmedAndOccupiedLadders()
        {
            PlayerState p = Walking(V(-0.8f, 100.03f, 3.36f), Gaze(0f, 1, 0));
            var disarmed = ControlRoomUp;
            disarmed.Armed = false;
            var occupied = ControlRoomUp;
            occupied.Occupied = true;
            Assert.Equal(StartVerdict.Disarmed, StartRules.EvaluateAuto(WalkIn, p, disarmed));
            Assert.Equal(StartVerdict.Occupied, StartRules.EvaluateAuto(WalkIn, p, occupied));
        }

        // ------------------------------------------------------------------ ranking

        [Fact]
        public void RankPutsTheLadderLookedAtFirst()
        {
            List<LadderCandidate> all = AllLadders;
            List<int> ranked = StartRules.Rank(Defaults, Standing(JunctionFeet, Gaze(-60f, 1, 0)), all, true);
            Assert.Equal(new List<int> { 1 }, ranked);
            Assert.Empty(StartRules.Rank(Defaults, Standing(JunctionFeet, Gaze(0f, -1, 0)), all, true));
        }

        [Fact]
        public void BestLookedAtIsForDiagnostics()
        {
            Assert.Equal(1, StartRules.BestLookedAt(Defaults, Standing(JunctionFeet, Gaze(-60f, 1, 0)), AllLadders, 1.5f));
            Assert.Equal(2, StartRules.BestLookedAt(Defaults, Standing(JunctionFeet, Gaze(45f, 1, 0)), AllLadders, 1.5f));
            // looking away: still reports the closest match in the direction looked, for the log
            Assert.Equal(2, StartRules.BestLookedAt(Defaults, Standing(JunctionFeet, Gaze(0f, -1, 0)), AllLadders, 1.5f));
            Assert.Equal(-1, StartRules.BestLookedAt(Defaults, Standing(V(5f, 100f, 3f), Gaze(0f, 1, 0)), AllLadders, 1.5f));
        }

        [Fact]
        public void RearmDistanceAddsAMarginToTheWalkIntoDistance()
        {
            Assert.Equal(0.6f + StartRules.RearmMargin, StartRules.RearmDistance(Defaults), 4);
        }

        // ------------------------------------------------------------------ helpers

        private static int Pick(PlayerState p)
        {
            List<LadderCandidate> all = AllLadders;
            List<int> ranked = StartRules.Rank(Defaults, p, all, true);
            return ranked.Count == 0 ? -1 : all[ranked[0]].Id;
        }

        internal static Vec3 V(float x, float y, float z) => new Vec3(x, y, z);

        internal static LadderCandidate Link(int id, bool up, Vec3 start, Vec3 end, Vec3 facing) => new LadderCandidate
        {
            Id = id,
            LeadsUp = up,
            Start = start,
            End = end,
            Facing = facing,
            Armed = true,
        };

        /// <summary>A look direction: <paramref name="pitch"/> degrees above the horizontal, toward (x, z).</summary>
        internal static Vec3 Gaze(float pitch, float x, float z)
        {
            double r = pitch * Math.PI / 180.0;
            Vec3 h = new Vec3(x, 0f, z).Normalized;
            return new Vec3(h.X * (float)Math.Cos(r), (float)Math.Sin(r), h.Z * (float)Math.Cos(r));
        }

        internal static PlayerState Standing(Vec3 feet, Vec3 gaze) => new PlayerState
        {
            Eye = feet + new Vec3(0f, StartRules.EyeHeight, 0f),
            Gaze = gaze,
            SecondsSinceLastLink = 100f,
        };

        internal static PlayerState Walking(Vec3 feet, Vec3 gaze)
        {
            PlayerState p = Standing(feet, gaze);
            p.ForwardInput = 1f;
            return p;
        }
    }
}
