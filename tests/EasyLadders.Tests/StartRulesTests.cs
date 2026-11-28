using System.Collections.Generic;
using EasyLadders.Core.Climb;
using EasyLadders.Core.Settings;
using Xunit;

namespace EasyLadders.Tests
{
    public class StartRulesTests
    {
        private static readonly LadderSettings Defaults = new LadderSettings();

        private static PlayerState Walking(float forward = 1f) => new PlayerState
        {
            ForwardInput = forward,
            InputBlocked = false,
            Busy = false,
            SecondsSinceLastLink = 100f,
        };

        private static LadderCandidate Ladder(float distance = 0.4f, float angle = 10f, float dy = 0f, int id = 1) => new LadderCandidate
        {
            Id = id,
            HorizontalDistance = distance,
            FacingAngle = angle,
            VerticalOffset = dy,
            Occupied = false,
            Armed = true,
        };

        // ------------------------------------------------------------------ walk-into

        [Fact]
        public void WalkingIntoAFacedLadderStartsIt()
        {
            Assert.Equal(StartVerdict.Start, StartRules.EvaluateAuto(Defaults, Walking(), Ladder()));
        }

        [Fact]
        public void MasterSwitchOrAutoClimbOffDisablesWalkInto()
        {
            Assert.Equal(StartVerdict.FeatureOff, StartRules.EvaluateAuto(new LadderSettings { Enabled = false }, Walking(), Ladder()));
            Assert.Equal(StartVerdict.FeatureOff, StartRules.EvaluateAuto(new LadderSettings { AutoClimb = false }, Walking(), Ladder()));
        }

        [Fact]
        public void BlockedInputOrBusyPlayerDoesNotStart()
        {
            var blocked = Walking();
            blocked.InputBlocked = true;
            var busy = Walking();
            busy.Busy = true;
            Assert.Equal(StartVerdict.InputBlocked, StartRules.EvaluateAuto(Defaults, blocked, Ladder()));
            Assert.Equal(StartVerdict.Busy, StartRules.EvaluateAuto(Defaults, busy, Ladder()));
        }

        [Theory]
        [InlineData(0f)]
        [InlineData(0.49f)]
        [InlineData(-1f)]
        public void WithoutForwardInputNothingStarts(float forward)
        {
            Assert.Equal(StartVerdict.NoForwardInput, StartRules.EvaluateAuto(Defaults, Walking(forward), Ladder()));
        }

        [Fact]
        public void HalfStickForwardCounts()
        {
            Assert.Equal(StartVerdict.Start, StartRules.EvaluateAuto(Defaults, Walking(0.5f), Ladder()));
        }

        [Fact]
        public void RecentlyOffALinkCoolsDown()
        {
            var p = Walking();
            p.SecondsSinceLastLink = 0.2f;
            Assert.Equal(StartVerdict.CoolingDown, StartRules.EvaluateAuto(Defaults, p, Ladder()));
            p.SecondsSinceLastLink = 0.5f;
            Assert.Equal(StartVerdict.Start, StartRules.EvaluateAuto(Defaults, p, Ladder()));
        }

        [Fact]
        public void ZeroRetriggerDelayNeverCoolsDown()
        {
            var p = Walking();
            p.SecondsSinceLastLink = 0f;
            Assert.Equal(StartVerdict.Start, StartRules.EvaluateAuto(new LadderSettings { RetriggerDelay = 0f }, p, Ladder()));
        }

        [Theory]
        [InlineData(1.3f)]
        [InlineData(-1.3f)]
        [InlineData(2.5f)]
        public void StartPointOnAnotherDeckIsIgnored(float dy)
        {
            Assert.Equal(StartVerdict.WrongLevel, StartRules.EvaluateAuto(Defaults, Walking(), Ladder(dy: dy)));
        }

        [Theory]
        [InlineData(1.2f)]
        [InlineData(-1.2f)]
        [InlineData(0.3f)]
        public void SmallHeightDifferencesAreTheSameLevel(float dy)
        {
            Assert.Equal(StartVerdict.Start, StartRules.EvaluateAuto(Defaults, Walking(), Ladder(dy: dy)));
        }

        [Fact]
        public void DistanceThresholdIsInclusive()
        {
            Assert.Equal(StartVerdict.Start, StartRules.EvaluateAuto(Defaults, Walking(), Ladder(distance: 0.6f)));
            Assert.Equal(StartVerdict.TooFar, StartRules.EvaluateAuto(Defaults, Walking(), Ladder(distance: 0.61f)));
        }

        [Fact]
        public void DistanceFollowsTheSetting()
        {
            var s = new LadderSettings { AutoClimbDistance = 1f };
            Assert.Equal(StartVerdict.Start, StartRules.EvaluateAuto(s, Walking(), Ladder(distance: 0.9f)));
        }

        [Fact]
        public void AngleThresholdIsInclusive()
        {
            Assert.Equal(StartVerdict.Start, StartRules.EvaluateAuto(Defaults, Walking(), Ladder(angle: 35f)));
            Assert.Equal(StartVerdict.NotFacing, StartRules.EvaluateAuto(Defaults, Walking(), Ladder(angle: 36f)));
            Assert.Equal(StartVerdict.NotFacing, StartRules.EvaluateAuto(Defaults, Walking(), Ladder(angle: 180f)));
        }

        [Fact]
        public void RightOnTopOfTheStartPointAnyFacingCounts()
        {
            Assert.Equal(StartVerdict.Start, StartRules.EvaluateAuto(Defaults, Walking(), Ladder(distance: 0.1f, angle: 170f)));
            Assert.Equal(StartVerdict.NotFacing, StartRules.EvaluateAuto(Defaults, Walking(), Ladder(distance: 0.2f, angle: 170f)));
        }

        [Fact]
        public void DisarmedLadderDoesNotStart()
        {
            var c = Ladder();
            c.Armed = false;
            Assert.Equal(StartVerdict.Disarmed, StartRules.EvaluateAuto(Defaults, Walking(), c));
        }

        [Fact]
        public void OccupiedLadderDoesNotStartByWalkingInto()
        {
            var c = Ladder();
            c.Occupied = true;
            Assert.Equal(StartVerdict.Occupied, StartRules.EvaluateAuto(Defaults, Walking(), c));
        }

        [Fact]
        public void WalkingIntoTheTopOfADownLadderStartsTheDescentByDefault()
        {
            var c = Ladder();
            c.LeadsUp = false;
            Assert.Equal(StartVerdict.Start, StartRules.EvaluateAuto(Defaults, Walking(), c));
        }

        [Fact]
        public void ClassicKeysWalkIntoOnlyStartsClimbsUp()
        {
            var classic = new LadderSettings { ClassicKeys = true };
            var up = Ladder();
            up.LeadsUp = true;
            var down = Ladder();
            down.LeadsUp = false;
            Assert.Equal(StartVerdict.Start, StartRules.EvaluateAuto(classic, Walking(), up));
            Assert.Equal(StartVerdict.ClassicKeysDownLadder, StartRules.EvaluateAuto(classic, Walking(), down));
        }

        [Fact]
        public void ClassicKeysInteractKeyStillStartsTheWayDown()
        {
            var down = Ladder();
            down.LeadsUp = false;
            Assert.Equal(StartVerdict.Start, StartRules.EvaluateInteract(new LadderSettings { ClassicKeys = true }, Walking(0f), down));
        }

        [Fact]
        public void ClassicKeysRankSkipsDownLaddersForWalkInto()
        {
            var down = Ladder(distance: 0.2f, id: 1);
            var up = Ladder(distance: 0.5f, id: 2);
            up.LeadsUp = true;
            var list = new List<LadderCandidate> { down, up };
            Assert.Equal(new List<int> { 1 }, StartRules.Rank(new LadderSettings { ClassicKeys = true }, Walking(), list, false));
            Assert.Equal(new List<int> { 0, 1 }, StartRules.Rank(new LadderSettings { ClassicKeys = true }, Walking(), list, true));
        }

        // ------------------------------------------------------------------ interact key

        [Fact]
        public void InteractKeyIgnoresFacingInputArmingCooldownAndQueue()
        {
            var c = Ladder(distance: 1.4f, angle: 179f);
            c.Armed = false;
            c.Occupied = true;
            var p = Walking(0f);
            p.SecondsSinceLastLink = 0f;
            Assert.Equal(StartVerdict.Start, StartRules.EvaluateInteract(Defaults, p, c));
        }

        [Fact]
        public void InteractKeyReachIsInclusiveAndConfigurable()
        {
            Assert.Equal(StartVerdict.Start, StartRules.EvaluateInteract(Defaults, Walking(), Ladder(distance: 1.5f)));
            Assert.Equal(StartVerdict.TooFar, StartRules.EvaluateInteract(Defaults, Walking(), Ladder(distance: 1.51f)));
            Assert.Equal(StartVerdict.Start, StartRules.EvaluateInteract(new LadderSettings { InteractDistance = 2f }, Walking(), Ladder(distance: 1.9f)));
        }

        [Fact]
        public void InteractKeyStillNeedsSameLevelFreeInputAndIdlePlayer()
        {
            var blocked = Walking();
            blocked.InputBlocked = true;
            var busy = Walking();
            busy.Busy = true;
            Assert.Equal(StartVerdict.WrongLevel, StartRules.EvaluateInteract(Defaults, Walking(), Ladder(dy: 2f)));
            Assert.Equal(StartVerdict.InputBlocked, StartRules.EvaluateInteract(Defaults, blocked, Ladder()));
            Assert.Equal(StartVerdict.Busy, StartRules.EvaluateInteract(Defaults, busy, Ladder()));
        }

        [Fact]
        public void InteractKeyCanBeSwitchedOff()
        {
            Assert.Equal(StartVerdict.FeatureOff, StartRules.EvaluateInteract(new LadderSettings { InteractKeyEnabled = false }, Walking(), Ladder()));
            Assert.Equal(StartVerdict.FeatureOff, StartRules.EvaluateInteract(new LadderSettings { Enabled = false }, Walking(), Ladder()));
        }

        // ------------------------------------------------------------------ ranking

        [Fact]
        public void RankKeepsOnlyStartableLaddersNearestFirst()
        {
            var list = new List<LadderCandidate>
            {
                Ladder(distance: 0.5f, id: 1),
                Ladder(distance: 0.2f, id: 2),
                Ladder(distance: 0.4f, angle: 90f, id: 3), // not faced
                Ladder(distance: 0.3f, dy: 2.4f, id: 4),   // other deck
            };
            Assert.Equal(new List<int> { 1, 0 }, StartRules.Rank(Defaults, Walking(), list, false));
        }

        [Fact]
        public void RankBreaksDistanceTiesByFacing()
        {
            var list = new List<LadderCandidate>
            {
                Ladder(distance: 0.4f, angle: 30f, id: 1),
                Ladder(distance: 0.4f, angle: 5f, id: 2),
            };
            Assert.Equal(new List<int> { 1, 0 }, StartRules.Rank(Defaults, Walking(), list, false));
        }

        [Fact]
        public void RankForTheInteractKeyIncludesLaddersBehindThePlayer()
        {
            var list = new List<LadderCandidate>
            {
                Ladder(distance: 1.2f, angle: 10f, id: 1),
                Ladder(distance: 0.9f, angle: 170f, id: 2),
                Ladder(distance: 2.0f, angle: 0f, id: 3),
            };
            Assert.Equal(new List<int> { 1, 0 }, StartRules.Rank(Defaults, Walking(0f), list, true));
        }

        [Fact]
        public void RankOfNothingIsEmpty()
        {
            Assert.Empty(StartRules.Rank(Defaults, Walking(), new List<LadderCandidate>(), false));
        }

        [Fact]
        public void NearestSkipsOtherDecks()
        {
            var list = new List<LadderCandidate>
            {
                Ladder(distance: 0.1f, dy: 2.4f),
                Ladder(distance: 0.9f),
                Ladder(distance: 0.7f),
            };
            Assert.Equal(2, StartRules.Nearest(list));
            Assert.Equal(-1, StartRules.Nearest(new List<LadderCandidate> { Ladder(dy: -3f) }));
        }

        [Fact]
        public void RearmDistanceAddsAMarginToTheWalkIntoDistance()
        {
            Assert.Equal(0.6f + StartRules.RearmMargin, StartRules.RearmDistance(Defaults), 4);
        }
    }
}
