namespace RemindersAndTodos
{
    /// <summary>A todo generated from a reminder for the current day. Its data is kept in memory only.</summary>
    public class TodoItem
    {
        /// <summary>The reminder this todo was generated from.</summary>
        public ReminderEntry Reminder { get; }

        /// <summary>Whether the player has marked this todo as done.</summary>
        public bool Done { get; set; }

        public TodoItem(ReminderEntry reminder)
        {
            Reminder = reminder;
        }
    }
}
