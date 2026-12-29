using StardewModdingAPI;

namespace RemindersAndTodos
{
    /// <summary>Config values persisted to <c>config.json</c>.</summary>
    public class ModConfig
    {
        /// <summary>The button that opens the mod window.</summary>
        public SButton OpenMenuButton { get; set; } = SButton.F6;
    }
}
