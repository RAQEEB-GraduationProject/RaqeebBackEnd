using RAQEEB.Common;

namespace RAQEEB.Services.Patients
{
    // Pure date maths for the treatment cycle (no database): easy to read and to test.
    public static class TreatmentCalculator
    {
        // Today's date in Cairo.
        public static DateOnly Today => DateOnly.FromDateTime(CairoClock.Today);

        // Day 1 = the cycle start date. Null when the cycle has not started yet.
        public static int? GetDayInCycle(DateOnly cycleStartDate, DateOnly today)
        {
            var day = today.DayNumber - cycleStartDate.DayNumber + 1;

            return day >= 1 ? day : null;
        }

        public static bool IsInNadirWindow(int? day, int? nadirStartDay, int? nadirEndDay)
        {
            return day.HasValue
                && nadirStartDay.HasValue
                && nadirEndDay.HasValue
                && day.Value >= nadirStartDay.Value
                && day.Value <= nadirEndDay.Value;
        }
    }
}
