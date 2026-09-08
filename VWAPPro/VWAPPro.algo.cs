using System;
using cAlgo.API;

namespace cAlgo.Indicators
{
    [Cloud("Upper Band #1", "Lower Band #1", Opacity = 0.05)]
    [Cloud("Upper Band #2", "Lower Band #2", Opacity = 0.05)]
    [Cloud("Upper Band #3", "Lower Band #3", Opacity = 0.05)]
    [Indicator(IsOverlay = true, TimeZone = TimeZones.UTC, AccessRights = AccessRights.None)]
    public class VWAPPro : Indicator
    {
        private const string VwapSettingsGroup = "VWAP Settings";
        private const string BandsSettingsGroup = "Bands Settings";

        [Parameter("Hide VWAP on 1D or Above", DefaultValue = false, Group = VwapSettingsGroup)]
        public bool HideOnDailyOrAbove { get; set; }

        [Parameter("Anchor Period", DefaultValue = VwapAnchorPeriod.Session, Group = VwapSettingsGroup)]
        public VwapAnchorPeriod AnchorPeriod { get; set; }

        [Parameter("Anchor Time Zone", DefaultValue = VwapAnchorTimeZone.UTC, Group = VwapSettingsGroup)]
        public VwapAnchorTimeZone AnchorTimeZone { get; set; }

        [Parameter("Anchor Reset Hour", DefaultValue = 0, MinValue = 0, MaxValue = 23, Group = VwapSettingsGroup)]
        public int AnchorResetHour { get; set; }

        [Parameter("Source", DefaultValue = PriceType.Typical, Group = VwapSettingsGroup)]
        public PriceType SourceType { get; set; }

        [Parameter("Offset", DefaultValue = 0, Group = VwapSettingsGroup)]
        public int Offset { get; set; }

        [Parameter("Bands Calculation Mode", DefaultValue = VwapBandCalculationMode.StandardDeviation, Group = BandsSettingsGroup)]
        public VwapBandCalculationMode BandCalculationMode { get; set; }

        [Parameter("Show Band #1", DefaultValue = true, Group = BandsSettingsGroup)]
        public bool ShowBand1 { get; set; }

        [Parameter("Bands Multiplier #1", DefaultValue = 1.0, MinValue = 0.0, Step = 0.5, Group = BandsSettingsGroup)]
        public double BandMultiplier1 { get; set; }

        [Parameter("Show Band #2", DefaultValue = false, Group = BandsSettingsGroup)]
        public bool ShowBand2 { get; set; }

        [Parameter("Bands Multiplier #2", DefaultValue = 2.0, MinValue = 0.0, Step = 0.5, Group = BandsSettingsGroup)]
        public double BandMultiplier2 { get; set; }

        [Parameter("Show Band #3", DefaultValue = false, Group = BandsSettingsGroup)]
        public bool ShowBand3 { get; set; }

        [Parameter("Bands Multiplier #3", DefaultValue = 3.0, MinValue = 0.0, Step = 0.5, Group = BandsSettingsGroup)]
        public double BandMultiplier3 { get; set; }

        [Output("VWAP", LineColor = "#2962FF", PlotType = PlotType.Line, Thickness = 1)]
        public IndicatorDataSeries Vwap { get; set; }

        [Output("Upper Band #1", LineColor = "#4CAF50", PlotType = PlotType.Line, Thickness = 1)]
        public IndicatorDataSeries UpperBand1 { get; set; }

        [Output("Lower Band #1", LineColor = "#4CAF50", PlotType = PlotType.Line, Thickness = 1)]
        public IndicatorDataSeries LowerBand1 { get; set; }

        [Output("Upper Band #2", LineColor = "#808000", PlotType = PlotType.Line, Thickness = 1)]
        public IndicatorDataSeries UpperBand2 { get; set; }

        [Output("Lower Band #2", LineColor = "#808000", PlotType = PlotType.Line, Thickness = 1)]
        public IndicatorDataSeries LowerBand2 { get; set; }

        [Output("Upper Band #3", LineColor = "#089981", PlotType = PlotType.Line, Thickness = 1)]
        public IndicatorDataSeries UpperBand3 { get; set; }

        [Output("Lower Band #3", LineColor = "#089981", PlotType = PlotType.Line, Thickness = 1)]
        public IndicatorDataSeries LowerBand3 { get; set; }

        private DataSeries _source;
        private IndicatorDataSeries _weights;
        private IndicatorDataSeries _means;
        private IndicatorDataSeries _weightedSquaredDeviations;
        private IndicatorDataSeries _allVolume;
        private TimeZoneInfo _anchorTimeZoneInfo;

        protected override void Initialize()
        {
            _source = Bars.GetPrices(SourceType);
            _weights = CreateDataSeries();
            _means = CreateDataSeries();
            _weightedSquaredDeviations = CreateDataSeries();
            _allVolume = CreateDataSeries();
            _anchorTimeZoneInfo = VwapAnchorClock.ResolveTimeZone(AnchorTimeZone);
        }

        public override void Calculate(int index)
        {
            double volume = Bars.TickVolumes[index];
            double totalLoadedVolume = (index == 0 ? 0.0 : _allVolume[index - 1]) + volume;
            _allVolume[index] = totalLoadedVolume;

            if (index == Bars.Count - 1 && totalLoadedVolume == 0.0)
                throw new InvalidOperationException("No tick volume is provided by the cTrader data feed.");

            VwapOutputMapping mapping = VwapOutputPolicy.ResolveMapping(index, Offset, Bars.Count);
            bool isDailyOrAbove = TimeFrame >= TimeFrame.Daily;
            if (VwapOutputPolicy.ShouldSuppress(HideOnDailyOrAbove, isDailyOrAbove))
            {
                if (mapping.IsValid)
                    ClearOutputs(mapping.OutputIndex);
                return;
            }

            bool startsNewAnchor = IsNewAnchor(index);
            VwapState previous = startsNewAnchor || index == 0
                ? default
                : ReadState(index - 1);
            VwapState current = VwapMath.Advance(previous, _source[index], volume, startsNewAnchor);
            StoreState(index, current);

            if (!mapping.IsValid)
                return;

            RenderOutputs(mapping.OutputIndex,
                mapping.ValueIndex == index ? current : ReadState(mapping.ValueIndex));
        }

        private bool IsNewAnchor(int index)
        {
            if (index == 0)
                return true;

            long currentKey = VwapAnchorClock.GetAnchorKey(
                Bars.OpenTimes[index],
                AnchorPeriod,
                _anchorTimeZoneInfo,
                AnchorResetHour);
            long previousKey = VwapAnchorClock.GetAnchorKey(
                Bars.OpenTimes[index - 1],
                AnchorPeriod,
                _anchorTimeZoneInfo,
                AnchorResetHour);

            return currentKey != previousKey;
        }

        private VwapState ReadState(int index)
        {
            return new VwapState(
                _weights[index],
                _means[index],
                _weightedSquaredDeviations[index]);
        }

        private void StoreState(int index, VwapState state)
        {
            _weights[index] = state.Weight;
            _means[index] = state.Mean;
            _weightedSquaredDeviations[index] = state.WeightedSquaredDeviation;
        }

        private void RenderOutputs(int outputIndex, VwapState state)
        {
            if (!state.HasValue)
            {
                ClearOutputs(outputIndex);
                return;
            }

            Vwap[outputIndex] = state.Mean;
            RenderBand(outputIndex, ShowBand1, BandMultiplier1, UpperBand1, LowerBand1, state);
            RenderBand(outputIndex, ShowBand2, BandMultiplier2, UpperBand2, LowerBand2, state);
            RenderBand(outputIndex, ShowBand3, BandMultiplier3, UpperBand3, LowerBand3, state);
        }

        private void RenderBand(
            int outputIndex,
            bool isVisible,
            double multiplier,
            IndicatorDataSeries upperOutput,
            IndicatorDataSeries lowerOutput,
            VwapState state)
        {
            if (!isVisible)
            {
                upperOutput[outputIndex] = double.NaN;
                lowerOutput[outputIndex] = double.NaN;
                return;
            }

            VwapBands bands = VwapMath.CalculateBands(state, BandCalculationMode, multiplier);
            upperOutput[outputIndex] = bands.Upper;
            lowerOutput[outputIndex] = bands.Lower;
        }

        private void ClearOutputs(int index)
        {
            Vwap[index] = double.NaN;
            UpperBand1[index] = double.NaN;
            LowerBand1[index] = double.NaN;
            UpperBand2[index] = double.NaN;
            LowerBand2[index] = double.NaN;
            UpperBand3[index] = double.NaN;
            LowerBand3[index] = double.NaN;
        }
    }
}
