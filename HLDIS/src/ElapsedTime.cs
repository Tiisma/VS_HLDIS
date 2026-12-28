using System;

namespace HLDIS
{
    public enum EnumElapsedUnit
    {
        Days,
        Weeks,
        Months,
        Years
    }

    /// <summary>
    /// Elapsed time broken down into the unit shown to the player.
    /// </summary>
    public readonly struct ElapsedAmount
    {
        public readonly EnumElapsedUnit Unit;
        /// <summary>Whole days, weeks, months or years. 0 with <see cref="Half"/> means half a month.</summary>
        public readonly int Count;
        /// <summary>Adds "and a half" (weeks and months only).</summary>
        public readonly bool Half;
        /// <summary>Remaining whole months (years only).</summary>
        public readonly int ExtraMonths;

        public ElapsedAmount(EnumElapsedUnit unit, int count, bool half = false, int extraMonths = 0)
        {
            Unit = unit;
            Count = count;
            Half = half;
            ExtraMonths = extraMonths;
        }
    }

    /// <summary>
    /// Picks the unit and rounds the elapsed time: days, then weeks, months and years, depending on the enabled units.
    /// Months and years follow the world's calendar.
    /// </summary>
    public static class ElapsedTime
    {
        public const double DaysPerWeek = 7;
        // GameCalendar.DaysPerYear is 12 * DaysPerMonth in VintagestoryLib.
        public const int MonthsPerYear = 12;

        public static bool IsLessThanADay(double days) => days < 1;

        public static ElapsedAmount Measure(double days, int daysPerMonth, DisplaySettings settings)
        {
            daysPerMonth = Math.Max(1, daysPerMonth);
            int daysPerYear = daysPerMonth * MonthsPerYear;

            if (settings.ShowMonths && days >= daysPerMonth)
            {
                double months = days / daysPerMonth;
                int halfMonths = ToHalves(months, settings.ShowHalves);
                if (!settings.ShowYears || halfMonths < MonthsPerYear * 2)
                {
                    return new ElapsedAmount(EnumElapsedUnit.Months, halfMonths / 2, halfMonths % 2 == 1);
                }

                int totalMonths = Math.Max(MonthsPerYear, RoundToInt(months));
                int extraMonths = settings.ShowMonthsWithYears ? totalMonths % MonthsPerYear : 0;
                return new ElapsedAmount(EnumElapsedUnit.Years, totalMonths / MonthsPerYear, extraMonths: extraMonths);
            }

            if (settings.ShowYears && days >= daysPerYear)
            {
                return new ElapsedAmount(EnumElapsedUnit.Years, (int)Math.Floor(days / daysPerYear));
            }

            // Nearest half month: "half a month" from 1/2 to 3/4 of a month, then "1 month".
            if (settings.ShowMonths && settings.ShowHalfMonth && days >= 1 && days >= daysPerMonth / 2.0)
            {
                bool half = days < daysPerMonth * 0.75;
                return new ElapsedAmount(EnumElapsedUnit.Months, half ? 0 : 1, half);
            }

            if (settings.ShowWeeks && days >= DaysPerWeek)
            {
                // 7 d -> 1 week, 10 d -> a week and a half.
                int halfWeeks = ToHalves(days / DaysPerWeek, settings.ShowHalves);
                return new ElapsedAmount(EnumElapsedUnit.Weeks, halfWeeks / 2, halfWeeks % 2 == 1);
            }

            return new ElapsedAmount(EnumElapsedUnit.Days, (int)Math.Floor(days));
        }

        /// <summary>Number of halves, at least 2 (one whole unit). Always even when halves are not shown.</summary>
        static int ToHalves(double units, bool showHalves)
        {
            return Math.Max(2, showHalves ? RoundToInt(units * 2) : RoundToInt(units) * 2);
        }

        static int RoundToInt(double value) => (int)Math.Round(value, MidpointRounding.AwayFromZero);
    }
}
