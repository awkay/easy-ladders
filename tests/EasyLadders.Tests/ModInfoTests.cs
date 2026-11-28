using EasyLadders.Core.Common;
using Xunit;

namespace EasyLadders.Tests
{
    public class ModInfoTests
    {
        [Fact]
        public void DescribeIncludesNameAndVersion()
        {
            Assert.Equal("Easy Ladders 0.2.0", ModInfo.Describe());
        }

        [Fact]
        public void LogPrefixNamesTheMod()
        {
            Assert.Equal("[Easy Ladders] ", ModInfo.LogPrefix);
        }

        [Fact]
        public void SettingsFileHasAPlainName()
        {
            Assert.Equal("EasyLadders.cfg", ModInfo.SettingsFileName);
        }
    }
}
