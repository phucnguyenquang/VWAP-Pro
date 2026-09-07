using System;
using cAlgo.Indicators;
using Xunit;

namespace VWAPPro.Tests
{
    public class VwapMathTests
    {
        [Fact]
        public void AdvanceReturnsSinglePriceWithZeroDeviation()
        {
            VwapState state = VwapMath.Advance(default, 2000.25, 12.0, true);

            Assert.Equal(12.0, state.Weight);
            Assert.Equal(2000.25, state.Mean, 12);
            Assert.Equal(0.0, state.StandardDeviation, 12);
        }

        [Fact]
        public void AdvanceCalculatesUnequalVolumeWeightedMeanAndVariance()
        {
            VwapState first = VwapMath.Advance(default, 100.0, 1.0, true);
            VwapState second = VwapMath.Advance(first, 110.0, 3.0, false);

            Assert.Equal(4.0, second.Weight);
            Assert.Equal(107.5, second.Mean, 12);
            Assert.Equal(Math.Sqrt(18.75), second.StandardDeviation, 12);
        }

        [Fact]
        public void AdvanceIsIdempotentWhenRecalculatedFromSamePreviousBar()
        {
            VwapState previous = VwapMath.Advance(default, 2000.0, 10.0, true);

            VwapState firstCalculation = VwapMath.Advance(previous, 2001.0, 7.0, false);
            VwapState repeatedCalculation = VwapMath.Advance(previous, 2001.0, 7.0, false);

            Assert.Equal(firstCalculation.Weight, repeatedCalculation.Weight);
            Assert.Equal(firstCalculation.Mean, repeatedCalculation.Mean, 12);
            Assert.Equal(
                firstCalculation.WeightedSquaredDeviation,
                repeatedCalculation.WeightedSquaredDeviation,
                12);
        }

        [Fact]
        public void ResetDiscardsThePreviousAnchor()
        {
            VwapState previous = VwapMath.Advance(default, 100.0, 5.0, true);

            VwapState reset = VwapMath.Advance(previous, 250.0, 2.0, true);

            Assert.Equal(2.0, reset.Weight);
            Assert.Equal(250.0, reset.Mean, 12);
            Assert.Equal(0.0, reset.StandardDeviation, 12);
        }

        [Fact]
        public void ZeroVolumeCarriesStateUnlessItStartsANewAnchor()
        {
            VwapState previous = VwapMath.Advance(default, 100.0, 5.0, true);

            VwapState carried = VwapMath.Advance(previous, 999.0, 0.0, false);
            VwapState reset = VwapMath.Advance(previous, 999.0, 0.0, true);

            Assert.Equal(previous.Mean, carried.Mean);
            Assert.Equal(previous.Weight, carried.Weight);
            Assert.False(reset.HasValue);
            Assert.True(double.IsNaN(reset.StandardDeviation));
        }

        [Fact]
        public void StandardDeviationBandsUseWeightedPopulationDeviation()
        {
            VwapState first = VwapMath.Advance(default, 100.0, 1.0, true);
            VwapState state = VwapMath.Advance(first, 110.0, 3.0, false);

            VwapBands bands = VwapMath.CalculateBands(
                state,
                VwapBandCalculationMode.StandardDeviation,
                2.0);

            double distance = Math.Sqrt(18.75) * 2.0;
            Assert.Equal(107.5 + distance, bands.Upper, 12);
            Assert.Equal(107.5 - distance, bands.Lower, 12);
        }

        [Fact]
        public void PercentageBandsTreatOneAsOnePercent()
        {
            VwapState state = VwapMath.Advance(default, 2000.0, 10.0, true);

            VwapBands bands = VwapMath.CalculateBands(
                state,
                VwapBandCalculationMode.Percentage,
                1.5);

            Assert.Equal(2030.0, bands.Upper, 12);
            Assert.Equal(1970.0, bands.Lower, 12);
        }

        [Fact]
        public void AdvanceRejectsNegativeVolume()
        {
            Assert.Throws<ArgumentOutOfRangeException>(
                () => VwapMath.Advance(default, 100.0, -1.0, true));
        }
    }
}
