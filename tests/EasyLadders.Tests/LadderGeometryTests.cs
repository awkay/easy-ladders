using EasyLadders.Core.Climb;
using Xunit;

namespace EasyLadders.Tests
{
    public class LadderGeometryTests
    {
        [Theory]
        [InlineData(0f, 0f, 0f)]
        [InlineData(3f, 4f, 5f)]
        [InlineData(-3f, -4f, 5f)]
        [InlineData(0f, 0.6f, 0.6f)]
        public void HorizontalDistanceIsPlanar(float x, float z, float expected)
        {
            Assert.Equal(expected, LadderGeometry.HorizontalDistance(x, z), 4);
        }

        [Theory]
        [InlineData(0f, 1f, 0f)]      // straight ahead
        [InlineData(1f, 0f, 90f)]     // right
        [InlineData(-1f, 0f, 90f)]    // left
        [InlineData(0f, -1f, 180f)]   // behind
        [InlineData(1f, 1f, 45f)]
        [InlineData(-1f, 1f, 45f)]
        [InlineData(1f, -1f, 135f)]
        public void FacingAngleIsUnsignedDegreesFromForward(float x, float z, float expected)
        {
            Assert.Equal(expected, LadderGeometry.FacingAngle(x, z), 3);
        }

        [Fact]
        public void PointAtTheFeetCountsAsAhead()
        {
            Assert.Equal(0f, LadderGeometry.FacingAngle(0f, 0f));
        }
    }
}
