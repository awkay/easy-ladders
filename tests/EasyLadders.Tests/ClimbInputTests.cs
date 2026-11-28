using EasyLadders.Core.Climb;
using Xunit;

namespace EasyLadders.Tests
{
    public class ClimbInputTests
    {
        // W = +1, S = -1 on the "Vertical Movement" axis. Result: +1 on toward the link's end (the way the
        // player entered), -1 back toward its start, 0 hold.
        [Theory]
        // traversal-relative (default)
        [InlineData(1f, true, false, 1f)]    // up ladder, W: on up
        [InlineData(-1f, true, false, -1f)]  // up ladder, S: back down to the bottom
        [InlineData(0f, true, false, 0f)]    // up ladder, nothing: hold
        [InlineData(1f, false, false, 1f)]   // down ladder (entered at the top), W: keep descending
        [InlineData(-1f, false, false, -1f)] // down ladder, S: climb back out to the top
        [InlineData(0f, false, false, 0f)]   // down ladder, nothing: hold
        // classic keys (the game's world mapping: W up, S down)
        [InlineData(1f, true, true, 1f)]     // up ladder, W: up = on
        [InlineData(-1f, true, true, -1f)]   // up ladder, S: down = back
        [InlineData(0f, true, true, 0f)]
        [InlineData(1f, false, true, -1f)]   // down ladder, W: up = back out to the top
        [InlineData(-1f, false, true, 1f)]   // down ladder, S: down = on
        [InlineData(0f, false, true, 0f)]
        public void KeyMappingForBothModes(float axis, bool leadsUp, bool classicKeys, float expected)
        {
            Assert.Equal(expected, ClimbInput.DesiredProgress(axis, leadsUp, classicKeys));
        }

        /// <summary>The rung-stop direction and the playback value come from the same progress value.</summary>
        [Theory]
        [InlineData(1f, true, false)]
        [InlineData(-1f, true, false)]
        [InlineData(0f, true, false)]
        [InlineData(1f, false, false)]
        [InlineData(-1f, false, false)]
        [InlineData(0f, false, false)]
        [InlineData(1f, false, true)]
        [InlineData(-1f, false, true)]
        [InlineData(0f, false, true)]
        public void RungDirectionAndPlaybackAgree(float axis, bool leadsUp, bool classicKeys)
        {
            float progress = ClimbInput.DesiredProgress(axis, leadsUp, classicKeys);
            float playback = ClimbInput.PlaybackValue(progress, false);
            int rung = ClimbInput.RungDirection(progress);
            if (playback == 0f)
                Assert.Equal(0, rung);   // holding still also parks at a rung
            else
                Assert.Equal(1, rung);   // moving either way never asks the ladder for its reverse animation
            Assert.Equal(progress, playback);
        }

        [Theory]
        [InlineData(0.19f)]
        [InlineData(-0.19f)]
        [InlineData(0.05f)]
        public void StickDriftIsIgnored(float axis)
        {
            Assert.Equal(0f, ClimbInput.DesiredProgress(axis, true, false));
        }

        [Fact]
        public void AnalogueInputIsProportionalAndClamped()
        {
            Assert.Equal(0.6f, ClimbInput.DesiredProgress(0.6f, true, false), 4);
            Assert.Equal(1f, ClimbInput.DesiredProgress(3f, true, false));
            Assert.Equal(-1f, ClimbInput.DesiredProgress(-3f, true, false));
        }

        [Fact]
        public void ReverseAnimationFlipsThePlaybackSign()
        {
            Assert.Equal(1f, ClimbInput.PlaybackValue(1f, false));
            Assert.Equal(-1f, ClimbInput.PlaybackValue(-1f, false));
            Assert.Equal(-1f, ClimbInput.PlaybackValue(1f, true));
            Assert.Equal(1f, ClimbInput.PlaybackValue(-1f, true));
            Assert.Equal(0f, ClimbInput.PlaybackValue(0f, true), 6);
        }

        [Theory]
        [InlineData(1f, 1)]
        [InlineData(-1f, 1)]  // backing off still runs through rungs (played backwards); never the reverse animation
        [InlineData(0.3f, 1)]
        [InlineData(0f, 0)]   // no key: park at the next rung
        public void RungDirectionIsCarryOnOrPark(float progress, int expected)
        {
            Assert.Equal(expected, ClimbInput.RungDirection(progress));
        }
    }
}
