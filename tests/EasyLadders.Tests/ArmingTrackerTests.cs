using EasyLadders.Core.Climb;
using EasyLadders.Core.Settings;
using Xunit;

namespace EasyLadders.Tests
{
    public class ArmingTrackerTests
    {
        private const float Rearm = 0.95f;

        [Fact]
        public void LaddersStartArmed()
        {
            var t = new ArmingTracker();
            Assert.True(t.IsArmed(7));
            Assert.Equal(0, t.DisarmedCount);
        }

        [Fact]
        public void DisarmedLadderStaysDisarmedWhileThePlayerIsClose()
        {
            var t = new ArmingTracker();
            t.Disarm(7);
            t.Observe(7, 0f, 0f, Rearm);
            t.Observe(7, 0.9f, 0f, Rearm);
            Assert.False(t.IsArmed(7));
        }

        [Fact]
        public void WalkingAwayRearms()
        {
            var t = new ArmingTracker();
            t.Disarm(7);
            t.Observe(7, 0.96f, 0f, Rearm);
            Assert.True(t.IsArmed(7));
            Assert.Equal(0, t.DisarmedCount);
        }

        [Fact]
        public void ChangingDeckRearms()
        {
            var t = new ArmingTracker();
            t.Disarm(7);
            t.Observe(7, 0.1f, -2.5f, Rearm);
            Assert.True(t.IsArmed(7));
        }

        [Fact]
        public void ObservingOneLadderLeavesOthersAlone()
        {
            var t = new ArmingTracker();
            t.Disarm(1);
            t.Disarm(2);
            t.Observe(1, 5f, 0f, Rearm);
            Assert.True(t.IsArmed(1));
            Assert.False(t.IsArmed(2));
        }

        [Fact]
        public void RetainOnlyDropsLaddersThatAreGone()
        {
            var t = new ArmingTracker();
            t.Disarm(1);
            t.Disarm(2);
            t.RetainOnly(new System.Collections.Generic.HashSet<int> { 2, 3 });
            Assert.True(t.IsArmed(1));
            Assert.False(t.IsArmed(2));
            Assert.Equal(1, t.DisarmedCount);
        }

        [Fact]
        public void ForgetAndClear()
        {
            var t = new ArmingTracker();
            t.Disarm(1);
            t.Disarm(2);
            t.Forget(1);
            Assert.True(t.IsArmed(1));
            t.Clear();
            Assert.True(t.IsArmed(2));
        }

        /// <summary>
        /// Arriving at the top of a ladder puts the player on the start point of the way back down, still holding W.
        /// The way down must not start until they have walked away and come back.
        /// </summary>
        [Fact]
        public void GettingOffDoesNotRestartUntilThePlayerWalksAwayAndBack()
        {
            var s = new LadderSettings();
            var t = new ArmingTracker();
            const int wayDown = 42;
            t.Disarm(wayDown);
            var player = new PlayerState { ForwardInput = 1f, SecondsSinceLastLink = 5f };

            LadderCandidate At(float d)
            {
                t.Observe(wayDown, d, 0f, StartRules.RearmDistance(s));
                return new LadderCandidate { Id = wayDown, HorizontalDistance = d, FacingAngle = 0f, Armed = t.IsArmed(wayDown) };
            }

            Assert.Equal(StartVerdict.Disarmed, StartRules.EvaluateAuto(s, player, At(0f)));
            Assert.Equal(StartVerdict.Disarmed, StartRules.EvaluateAuto(s, player, At(0.5f)));
            Assert.Equal(StartVerdict.TooFar, StartRules.EvaluateAuto(s, player, At(1.2f)));
            Assert.Equal(StartVerdict.Start, StartRules.EvaluateAuto(s, player, At(0.5f)));
        }
    }
}
