using StardewModdingAPI;
using StardewModdingAPI.Utilities;

namespace RemindersAndTodos
{
    /// <summary>Loads, saves and queries the player's reminder entries, and generates today's todos.</summary>
    internal class ReminderStore
    {
        /// <summary>The maximum number of reminder entries a player may have.</summary>
        public const int MaxReminders = 50;

        /// <summary>The maximum length of a reminder message.</summary>
        public const int MaxMessageLength = 50;

        private readonly IModHelper helper;
        private readonly IMonitor monitor;

        /// <summary>The reminder entries for the current save.</summary>
        public List<ReminderEntry> Reminders { get; private set; } = new();

        /// <summary>The todos generated for the current day (in memory only).</summary>
        public List<TodoItem> TodayTodos { get; private set; } = new();

        public ReminderStore(IModHelper helper, IMonitor monitor)
        {
            this.helper = helper;
            this.monitor = monitor;
        }

        /// <summary>The JSON file path relative to the mod folder, keyed by save name.</summary>
        private string DataPath => $"data/{Constants.SaveFolderName}/reminders.json";

        /// <summary>Load reminders from the per-save JSON file.</summary>
        public void Load()
        {
            Reminders = new List<ReminderEntry>();

            ReminderSaveData? data = helper.Data.ReadJsonFile<ReminderSaveData>(DataPath);
            if (data?.Reminders != null)
                Reminders = data.Reminders.Where(entry => entry != null).ToList();

            if (Reminders.Count > MaxReminders)
                Reminders = Reminders.Take(MaxReminders).ToList();

            monitor.Log($"Loaded {Reminders.Count} reminder(s) for save '{Constants.SaveFolderName}'.", LogLevel.Trace);
        }

        /// <summary>Save reminders to the per-save JSON file. Called when the player goes to bed.</summary>
        public void Save()
        {
            helper.Data.WriteJsonFile(DataPath, new ReminderSaveData { Reminders = Reminders });
            monitor.Log($"Saved {Reminders.Count} reminder(s) for save '{Constants.SaveFolderName}'.", LogLevel.Trace);
        }

        /// <summary>Whether another reminder can be added.</summary>
        public bool CanAdd()
        {
            return Reminders.Count < MaxReminders;
        }

        /// <summary>Add a new entry, or replace an existing one with the same id.</summary>
        public void AddOrUpdate(ReminderEntry entry)
        {
            entry.Message = NormalizeMessage(entry.Message);

            int index = Reminders.FindIndex(r => r.Id == entry.Id);
            if (index >= 0)
                Reminders[index] = entry;
            else
                Reminders.Insert(0, entry);
        }

        /// <summary>Remove the entry with the given id.</summary>
        public void Remove(string id)
        {
            Reminders.RemoveAll(r => r.Id == id);
        }

        /// <summary>Trim whitespace and cap a message at the maximum length.</summary>
        public static string NormalizeMessage(string message)
        {
            message = message?.Trim() ?? "";
            if (message.Length > MaxMessageLength)
                message = message.Substring(0, MaxMessageLength);
            return message;
        }

        /// <summary>Rebuild the in-memory todo list for the current day.</summary>
        public void RebuildTodayTodos()
        {
            TodayTodos = new List<TodoItem>();
            SDate today = SDate.Now();

            foreach (ReminderEntry reminder in Reminders)
            {
                try
                {
                    if (DateUtil.IsDueOn(reminder, today))
                        TodayTodos.Add(new TodoItem(reminder));
                }
                catch (Exception ex)
                {
                    monitor.Log($"Skipped an invalid reminder ({reminder.Message}): {ex.Message}", LogLevel.Warn);
                }
            }

            monitor.Log($"Built {TodayTodos.Count} todo(s) for {today}.", LogLevel.Trace);
        }
    }
}
