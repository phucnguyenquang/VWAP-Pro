using cAlgo.Indicators;
using Xunit;

namespace VWAPPro.Tests
{
    public class OutputPolicyTests
    {
        [Fact]
        public void PositiveOffsetReadsAnEarlierValueAtTheCurrentBar()
        {
            VwapOutputMapping mapping = VwapOutputPolicy.ResolveMapping(5, 2, 10);

            Assert.True(mapping.IsValid);
            Assert.Equal(5, mapping.OutputIndex);
            Assert.Equal(3, mapping.ValueIndex);
        }

        [Fact]
        public void NegativeOffsetWritesTheCurrentValueToAnEarlierBar()
        {
            VwapOutputMapping mapping = VwapOutputPolicy.ResolveMapping(5, -2, 10);

            Assert.True(mapping.IsValid);
            Assert.Equal(3, mapping.OutputIndex);
            Assert.Equal(5, mapping.ValueIndex);
        }

        [Theory]
        [InlineData(1, 2)]
        [InlineData(1, -2)]
        [InlineData(9, 10)]
        public void OffsetMappingRejectsUnavailableBars(int calculatedIndex, int offset)
        {
            VwapOutputMapping mapping = VwapOutputPolicy.ResolveMapping(calculatedIndex, offset, 10);

            Assert.False(mapping.IsValid);
        }

        [Fact]
        public void VisibilityPolicyReturnsNaNForHiddenBands()
        {
            Assert.True(double.IsNaN(VwapOutputPolicy.ValueOrNaN(false, 123.45)));
            Assert.Equal(123.45, VwapOutputPolicy.ValueOrNaN(true, 123.45));
        }

        [Theory]
        [InlineData(false, false, false)]
        [InlineData(false, true, false)]
        [InlineData(true, false, false)]
        [InlineData(true, true, true)]
        public void DailyVisibilityRequiresBothHideSettingAndDailyTimeframe(
            bool hideSetting,
            bool isDailyOrAbove,
            bool expected)
        {
            Assert.Equal(
                expected,
                VwapOutputPolicy.ShouldSuppress(hideSetting, isDailyOrAbove));
        }
    }
}
