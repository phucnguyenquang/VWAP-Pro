using System;

namespace cAlgo.Indicators
{
    public enum VwapAnchorPeriod
    {
        Session,
        Week,
        Month,
        Quarter,
        Year,
        Decade,
        Century
    }

    public enum VwapAnchorTimeZone
    {
        UTC,
        NewYork,
        London,
        Tokyo
    }

    public enum VwapBandCalculationMode
    {
        StandardDeviation,
        Percentage
    }

    internal readonly struct VwapState
    {
        public VwapState(double weight, double mean, double weightedSquaredDeviation)
        {
            Weight = weight;
            Mean = mean;
            WeightedSquaredDeviation = weightedSquaredDeviation;
        }

        public double Weight { get; }
        public double Mean { get; }
        public double WeightedSquaredDeviation { get; }
        public bool HasValue => Weight > 0.0;

        public double StandardDeviation
        {
            get
            {
                if (!HasValue)
                    return double.NaN;

                double variance = WeightedSquaredDeviation / Weight;
                return Math.Sqrt(Math.Max(0.0, variance));
            }
        }
    }

    internal readonly struct VwapBands
    {
        public VwapBands(double upper, double lower)
        {
            Upper = upper;
            Lower = lower;
        }

        public double Upper { get; }
        public double Lower { get; }
    }

    internal static class VwapMath
    {
        public static VwapState Advance(
            VwapState previous,
            double price,
            double volume,
            bool reset)
        {
            if (!double.IsFinite(price))
                throw new ArgumentOutOfRangeException(nameof(price), "Price must be finite.");
            if (!double.IsFinite(volume) || volume < 0.0)
                throw new ArgumentOutOfRangeException(nameof(volume), "Volume must be finite and non-negative.");

            VwapState state = reset ? default : previous;
            if (volume == 0.0)
                return state;

            double combinedWeight = state.Weight + volume;
            double delta = price - state.Mean;
            double combinedMean = state.Mean + volume / combinedWeight * delta;
            double combinedSquaredDeviation = state.WeightedSquaredDeviation
                + volume * delta * (price - combinedMean);

            return new VwapState(combinedWeight, combinedMean, combinedSquaredDeviation);
        }

        public static VwapBands CalculateBands(
            VwapState state,
            VwapBandCalculationMode mode,
            double multiplier)
        {
            if (!double.IsFinite(multiplier) || multiplier < 0.0)
                throw new ArgumentOutOfRangeException(nameof(multiplier), "Band multiplier must be finite and non-negative.");
            if (!state.HasValue)
                return new VwapBands(double.NaN, double.NaN);

            double basis = mode == VwapBandCalculationMode.StandardDeviation
                ? state.StandardDeviation
                : state.Mean * 0.01;
            double distance = basis * multiplier;

            return new VwapBands(state.Mean + distance, state.Mean - distance);
        }
    }

    internal static class VwapAnchorClock
    {
        public static long GetAnchorKey(
            DateTime utcBarOpen,
            VwapAnchorPeriod period,
            TimeZoneInfo timeZone,
            int resetHour)
        {
            DateTime tradingDate = GetTradingDate(utcBarOpen, timeZone, resetHour);

            switch (period)
            {
                case VwapAnchorPeriod.Session:
                    return DateKey(tradingDate);
                case VwapAnchorPeriod.Week:
                    int daysSinceMonday = ((int)tradingDate.DayOfWeek + 6) % 7;
                    return DateKey(tradingDate.AddDays(-daysSinceMonday));
                case VwapAnchorPeriod.Month:
                    return tradingDate.Year * 100L + tradingDate.Month;
                case VwapAnchorPeriod.Quarter:
                    return tradingDate.Year * 10L + (tradingDate.Month - 1) / 3 + 1;
                case VwapAnchorPeriod.Year:
                    return tradingDate.Year;
                case VwapAnchorPeriod.Decade:
                    return tradingDate.Year / 10;
                case VwapAnchorPeriod.Century:
                    return tradingDate.Year / 100;
                default:
                    throw new ArgumentOutOfRangeException(nameof(period), period, "Unsupported VWAP anchor period.");
            }
        }

        public static DateTime GetTradingDate(DateTime utcBarOpen, TimeZoneInfo timeZone, int resetHour)
        {
            if (timeZone == null)
                throw new ArgumentNullException(nameof(timeZone));
            if (resetHour < 0 || resetHour > 23)
                throw new ArgumentOutOfRangeException(nameof(resetHour), "Reset hour must be between 0 and 23.");

            DateTime utc = utcBarOpen.Kind == DateTimeKind.Utc
                ? utcBarOpen
                : DateTime.SpecifyKind(utcBarOpen, DateTimeKind.Utc);
            DateTime local = TimeZoneInfo.ConvertTimeFromUtc(utc, timeZone);

            // Shifting forward labels an evening-start session by its ending date.
            int hoursUntilTradingMidnight = (24 - resetHour) % 24;
            return local.AddHours(hoursUntilTradingMidnight).Date;
        }

        public static TimeZoneInfo ResolveTimeZone(VwapAnchorTimeZone timeZone)
        {
            switch (timeZone)
            {
                case VwapAnchorTimeZone.UTC:
                    return TimeZoneInfo.Utc;
                case VwapAnchorTimeZone.NewYork:
                    return FindTimeZone("Eastern Standard Time", "America/New_York");
                case VwapAnchorTimeZone.London:
                    return FindTimeZone("GMT Standard Time", "Europe/London");
                case VwapAnchorTimeZone.Tokyo:
                    return FindTimeZone("Tokyo Standard Time", "Asia/Tokyo");
                default:
                    throw new ArgumentOutOfRangeException(nameof(timeZone), timeZone, "Unsupported anchor time zone.");
            }
        }

        private static TimeZoneInfo FindTimeZone(string windowsId, string ianaId)
        {
            try
            {
                return TimeZoneInfo.FindSystemTimeZoneById(windowsId);
            }
            catch (TimeZoneNotFoundException)
            {
                try
                {
                    return TimeZoneInfo.FindSystemTimeZoneById(ianaId);
                }
                catch (TimeZoneNotFoundException exception)
                {
                    throw new InvalidOperationException(
                        $"Neither time zone '{windowsId}' nor '{ianaId}' is available on this system.",
                        exception);
                }
            }
        }

        private static long DateKey(DateTime date)
        {
            return date.Year * 10000L + date.Month * 100L + date.Day;
        }
    }

    internal readonly struct VwapOutputMapping
    {
        public VwapOutputMapping(bool isValid, int outputIndex, int valueIndex)
        {
            IsValid = isValid;
            OutputIndex = outputIndex;
            ValueIndex = valueIndex;
        }

        public bool IsValid { get; }
        public int OutputIndex { get; }
        public int ValueIndex { get; }
    }

    internal static class VwapOutputPolicy
    {
        public static VwapOutputMapping ResolveMapping(int calculatedIndex, int offset, int barsCount)
        {
            if (calculatedIndex < 0 || calculatedIndex >= barsCount || barsCount <= 0)
                return default;

            long outputIndex;
            long valueIndex;

            if (offset >= 0)
            {
                outputIndex = calculatedIndex;
                valueIndex = (long)calculatedIndex - offset;
            }
            else
            {
                outputIndex = (long)calculatedIndex + offset;
                valueIndex = calculatedIndex;
            }

            bool isValid = outputIndex >= 0
                && outputIndex < barsCount
                && valueIndex >= 0
                && valueIndex < barsCount;

            return isValid
                ? new VwapOutputMapping(true, (int)outputIndex, (int)valueIndex)
                : default;
        }

        public static bool ShouldSuppress(bool hideOnDailyOrAbove, bool isDailyOrAbove)
        {
            return hideOnDailyOrAbove && isDailyOrAbove;
        }

        public static double ValueOrNaN(bool isVisible, double value)
        {
            return isVisible ? value : double.NaN;
        }
    }
}
