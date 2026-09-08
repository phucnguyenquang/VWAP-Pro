using cAlgo.Indicators;
using Xunit;

namespace VWAPPro.Tests
{
    public class OutputPolicyTests
    {
        [Theory]
        [InlineData(-2)]
        [InlineData(0)]
        [InlineData(2)]
        public void OffsetMappingPreservesValuesAcrossGrowingHistory(int offset)
        {
            for (int barsCount = 1; barsCount <= 6; barsCount++)
            {
                double[] outputs = new double[barsCount];
                System.Array.Fill(outputs, double.NaN);
                for (int index = 0; index < barsCount; index++)
                {
                    VwapOutputMapping mapping = VwapOutputPolicy.ResolveMapping(index, offset, barsCount);
                    if (mapping.IsValid)
                        outputs[mapping.OutputIndex] = 100.0 + mapping.ValueIndex;
                }

                for (int outputIndex = 0; outputIndex < barsCount; outputIndex++)
                {
                    int sourceIndex = outputIndex - offset;
                    if (sourceIndex >= 0 && sourceIndex < barsCount)
                        Assert.Equal(100.0 + sourceIndex, outputs[outputIndex]);
                    else
                        Assert.True(double.IsNaN(outputs[outputIndex]));
                }
            }
        }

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
