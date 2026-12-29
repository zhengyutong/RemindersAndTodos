using StardewModdingAPI.Utilities;

namespace RemindersAndTodos
{
    /// <summary>Date helpers shared by the reminder store and the UI.</summary>
    internal static class DateUtil
    {
        /// <summary>The season keys in calendar order.</summary>
        public static readonly string[] Seasons = { "spring", "summer", "fall", "winter" };

        /// <summary>Whether a reminder is due on the given date.</summary>
        /// <param name="reminder">The reminder to test.</param>
        /// <param name="date">The date to test against.</param>
        public static bool IsDueOn(ReminderEntry reminder, SDate date)
        {
            SDate start = new(reminder.Day, reminder.Season, reminder.Year);

            // The reminder hasn't started yet.
            if (date.DaysSinceStart < start.DaysSinceStart)
                return false;

            // Recurring: due on the start day and every N days after it.
            if (reminder.IntervalDays is int interval)
            {
                if (interval <= 0)
                    return false;
                return (date.DaysSinceStart - start.DaysSinceStart) % interval == 0;
            }

            // One-time: due only on the start day.
            return date.DaysSinceStart == start.DaysSinceStart;
        }
    }
}
