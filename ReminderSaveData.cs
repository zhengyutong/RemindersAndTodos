namespace RemindersAndTodos
{
    /// <summary>The JSON document persisted per save folder.</summary>
    public class ReminderSaveData
    {
        /// <summary>The reminder entries for this save.</summary>
        public List<ReminderEntry> Reminders { get; set; } = new();
    }
}
