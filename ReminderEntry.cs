namespace RemindersAndTodos
{
    /// <summary>A single reminder entry created and maintained by the player.</summary>
    public class ReminderEntry
    {
        /// <summary>A stable identifier used to edit or delete the entry.</summary>
        public string Id { get; set; } = Guid.NewGuid().ToString("N");

        /// <summary>The starting year (1-based).</summary>
        public int Year { get; set; } = 1;

        /// <summary>The starting season key: <c>spring</c>, <c>summer</c>, <c>fall</c> or <c>winter</c>.</summary>
        public string Season { get; set; } = "spring";

        /// <summary>The starting day of month (1-28).</summary>
        public int Day { get; set; } = 1;

        /// <summary>How often the reminder repeats, in days; <c>null</c> means it fires only once.</summary>
        public int? IntervalDays { get; set; }

        /// <summary>The reminder content shown to the player (max 50 characters).</summary>
        public string Message { get; set; } = "";
    }
}
