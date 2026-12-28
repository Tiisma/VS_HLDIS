using System;
using Vintagestory.API.Common;
using Xunit;

namespace HLDIS.Tests
{
    /// <summary>
    /// Pure logic, no server boot.
    /// </summary>
    public class FormattingTests
    {
        static DisplaySettings Settings(Action<HldisConfig> change = null)
        {
            HldisConfig config = new HldisConfig();
            change?.Invoke(config);
            return config.ToDisplaySettings();
        }

        static void AssertAmount(ElapsedAmount amount, EnumElapsedUnit unit, int count, bool half, int extraMonths)
        {
            Assert.Equal((unit, count, half, extraMonths), (amount.Unit, amount.Count, amount.Half, amount.ExtraMonths));
        }

        [Theory]
        [InlineData(0.5, 9, EnumElapsedUnit.Days, 0, false, 0)]
        [InlineData(8.75, 9, EnumElapsedUnit.Days, 8, false, 0)]
        [InlineData(20, 30, EnumElapsedUnit.Days, 20, false, 0)]
        [InlineData(10, 9, EnumElapsedUnit.Months, 1, false, 0)]
        [InlineData(12.3, 9, EnumElapsedUnit.Months, 1, true, 0)]
        [InlineData(105, 9, EnumElapsedUnit.Months, 11, true, 0)]
        [InlineData(107, 9, EnumElapsedUnit.Years, 1, false, 0)]
        [InlineData(140, 9, EnumElapsedUnit.Years, 1, false, 4)]
        [InlineData(400, 30, EnumElapsedUnit.Years, 1, false, 1)]
        [InlineData(7, 3, EnumElapsedUnit.Months, 2, true, 0)]
        public void Measure_Should_UseDaysThenMonthsThenYears_ByDefault(double days, int daysPerMonth, EnumElapsedUnit unit, int count, bool half, int extraMonths)
        {
            AssertAmount(ElapsedTime.Measure(days, daysPerMonth, Settings()), unit, count, half, extraMonths);
        }

        [Theory]
        [InlineData(6.99, 9, EnumElapsedUnit.Days, 6, false)]
        [InlineData(7, 9, EnumElapsedUnit.Weeks, 1, false)]
        [InlineData(8.75, 9, EnumElapsedUnit.Weeks, 1, true)]
        [InlineData(20, 30, EnumElapsedUnit.Weeks, 3, false)]
        [InlineData(7, 3, EnumElapsedUnit.Months, 2, true)]
        public void Measure_Should_MatchVersion100_When_WeeksAreShown(double days, int daysPerMonth, EnumElapsedUnit unit, int count, bool half)
        {
            AssertAmount(ElapsedTime.Measure(days, daysPerMonth, Settings(c => c.ShowWeeks = true)), unit, count, half, 0);
        }

        [Theory]
        [InlineData(4.4, 9, EnumElapsedUnit.Days, 4, false)]
        [InlineData(4.5, 9, EnumElapsedUnit.Months, 0, true)]
        [InlineData(6.8, 9, EnumElapsedUnit.Months, 1, false)]
        [InlineData(0.6, 1, EnumElapsedUnit.Days, 0, false)]
        public void Measure_Should_UseHalfMonth_When_Enabled(double days, int daysPerMonth, EnumElapsedUnit unit, int count, bool half)
        {
            AssertAmount(ElapsedTime.Measure(days, daysPerMonth, Settings(c => c.ShowHalfMonth = true)), unit, count, half, 0);
        }

        [Fact]
        public void Measure_Should_RespectDisabledUnits()
        {
            AssertAmount(ElapsedTime.Measure(100, 9, Settings(c => c.ShowMonths = false)), EnumElapsedUnit.Days, 100, false, 0);
            AssertAmount(ElapsedTime.Measure(230, 9, Settings(c => c.ShowMonths = false)), EnumElapsedUnit.Years, 2, false, 0);
            AssertAmount(ElapsedTime.Measure(140, 9, Settings(c => c.ShowYears = false)), EnumElapsedUnit.Months, 15, true, 0);
            AssertAmount(ElapsedTime.Measure(140, 9, Settings(c => c.ShowMonthsWithYears = false)), EnumElapsedUnit.Years, 1, false, 0);
            AssertAmount(ElapsedTime.Measure(12.3, 9, Settings(c => c.ShowHalves = false)), EnumElapsedUnit.Months, 1, false, 0);
            AssertAmount(ElapsedTime.Measure(500, 9, Settings(c => c.ShowMonths = c.ShowYears = false)), EnumElapsedUnit.Days, 500, false, 0);
        }

        [Theory]
        [InlineData(0.00f, EnumSeason.Winter, EnumSeasonPart.Early)]
        [InlineData(0.10f, EnumSeason.Winter, EnumSeasonPart.Mid)]
        [InlineData(0.20f, EnumSeason.Winter, EnumSeasonPart.Late)]
        [InlineData(0.22f, EnumSeason.Spring, EnumSeasonPart.Early)]
        [InlineData(0.40f, EnumSeason.Spring, EnumSeasonPart.Late)]
        [InlineData(0.60f, EnumSeason.Summer, EnumSeasonPart.Mid)]
        [InlineData(0.73f, EnumSeason.Fall, EnumSeasonPart.Early)]
        [InlineData(0.97f, EnumSeason.Fall, EnumSeasonPart.Late)]
        [InlineData(0.98f, EnumSeason.Winter, EnumSeasonPart.Early)]
        public void SeasonPhase_Should_SplitSeasonsIntoThirds(float seasonRel, EnumSeason season, EnumSeasonPart part)
        {
            SeasonPhase.Resolve(seasonRel, out EnumSeason actualSeason, out EnumSeasonPart actualPart);

            Assert.Equal(season, actualSeason);
            Assert.Equal(part, actualPart);
        }
    }
}
