using System;
using cAlgo.Indicators;
using Xunit;

namespace VWAPPro.Tests
{
    public class AnchorClockTests
    {
        [Theory]
        [InlineData(VwapAnchorPeriod.Session, "2026-01-31T23:59:00Z", "2026-02-01T00:00:00Z")]
        [InlineData(VwapAnchorPeriod.Week, "2026-01-04T23:59:00Z", "2026-01-05T00:00:00Z")]
        [InlineData(VwapAnchorPeriod.Month, "2026-01-31T23:59:00Z", "2026-02-01T00:00:00Z")]
        [InlineData(VwapAnchorPeriod.Quarter, "2026-03-31T23:59:00Z", "2026-04-01T00:00:00Z")]
        [InlineData(VwapAnchorPeriod.Year, "2026-12-31T23:59:00Z", "2027-01-01T00:00:00Z")]
        [InlineData(VwapAnchorPeriod.Decade, "2029-12-31T23:59:00Z", "2030-01-01T00:00:00Z")]
        [InlineData(VwapAnchorPeriod.Century, "2099-12-31T23:59:00Z", "2100-01-01T00:00:00Z")]
        public void CalendarBoundaryChangesEverySupportedAnchor(
            VwapAnchorPeriod period,
            string beforeText,
            string afterText)
        {
            DateTime before = DateTime.Parse(beforeText).ToUniversalTime();
            DateTime after = DateTime.Parse(afterText).ToUniversalTime();

            long beforeKey = VwapAnchorClock.GetAnchorKey(before, period, TimeZoneInfo.Utc, 0);
            long afterKey = VwapAnchorClock.GetAnchorKey(after, period, TimeZoneInfo.Utc, 0);

            Assert.NotEqual(beforeKey, afterKey);
        }

        [Fact]
        public void ResetHourLabelsAnEveningSessionByItsEndingDate()
        {
            DateTime beforeReset = new DateTime(2026, 1, 4, 16, 59, 0, DateTimeKind.Utc);
            DateTime atReset = new DateTime(2026, 1, 4, 17, 0, 0, DateTimeKind.Utc);

            DateTime beforeTradingDate = VwapAnchorClock.GetTradingDate(beforeReset, TimeZoneInfo.Utc, 17);
            DateTime afterTradingDate = VwapAnchorClock.GetTradingDate(atReset, TimeZoneInfo.Utc, 17);

            Assert.Equal(new DateTime(2026, 1, 4), beforeTradingDate);
            Assert.Equal(new DateTime(2026, 1, 5), afterTradingDate);
        }

        [Fact]
        public void NewYorkSundayEveningStartsTheNextWeeklyAnchor()
        {
            TimeZoneInfo newYork = VwapAnchorClock.ResolveTimeZone(VwapAnchorTimeZone.NewYork);
            DateTime beforeReset = new DateTime(2026, 1, 4, 21, 59, 0, DateTimeKind.Utc);
            DateTime atReset = new DateTime(2026, 1, 4, 22, 0, 0, DateTimeKind.Utc);

            long beforeKey = VwapAnchorClock.GetAnchorKey(
                beforeReset,
                VwapAnchorPeriod.Week,
                newYork,
                17);
            long afterKey = VwapAnchorClock.GetAnchorKey(
                atReset,
                VwapAnchorPeriod.Week,
                newYork,
                17);

            Assert.NotEqual(beforeKey, afterKey);
            Assert.Equal(20260105L, afterKey);
        }

        [Fact]
        public void NewYorkResetTracksDaylightSavingTime()
        {
            TimeZoneInfo newYork = VwapAnchorClock.ResolveTimeZone(VwapAnchorTimeZone.NewYork);
            DateTime beforeReset = new DateTime(2026, 3, 8, 20, 59, 0, DateTimeKind.Utc);
            DateTime atReset = new DateTime(2026, 3, 8, 21, 0, 0, DateTimeKind.Utc);

            long beforeKey = VwapAnchorClock.GetAnchorKey(
                beforeReset,
                VwapAnchorPeriod.Session,
                newYork,
                17);
            long afterKey = VwapAnchorClock.GetAnchorKey(
                atReset,
                VwapAnchorPeriod.Session,
                newYork,
                17);

            Assert.Equal(20260308L, beforeKey);
            Assert.Equal(20260309L, afterKey);
        }

        [Fact]
        public void ResetHourMustBeWithinOneDay()
        {
            DateTime now = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

            Assert.Throws<ArgumentOutOfRangeException>(
                () => VwapAnchorClock.GetTradingDate(now, TimeZoneInfo.Utc, 24));
        }
    }
}
