using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using RemindersAndTodos.Integrations;
using RemindersAndTodos.UI;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.Menus;

namespace RemindersAndTodos
{
    /// <summary>The mod entry point.</summary>
    public class ModEntry : Mod
    {
        /// <summary>The unique ID of the optional Generic Mod Config Menu mod.</summary>
        private const string GenericModConfigMenuId = "spacechase0.GenericModConfigMenu";

        /// <summary>The HUD icon width</summary>
        private const int HudIconWidth = 13 * 4;

        /// <summary>The HUD icon height</summary>
        private const int HudIconHeight = 12 * 4;

        /// <summary>Right margin between the icon and the right edge of the screen.</summary>
        private const int HudIconMargin = 272;

        private ModConfig config = null!;
        private ReminderStore store = null!;
        private Texture2D deleteIcon = null!;
        private Texture2D hudIcon = null!;
        private ClickableTextureComponent hudIconButton = null!;

        public override void Entry(IModHelper helper)
        {
            config = Helper.ReadConfig<ModConfig>();
            store = new ReminderStore(Helper, Monitor);

            helper.Events.Input.ButtonPressed += OnButtonPressed;
            helper.Events.GameLoop.SaveLoaded += OnSaveLoaded;
            helper.Events.GameLoop.DayStarted += OnDayStarted;
            helper.Events.GameLoop.Saving += OnSaving;
            helper.Events.Display.RenderingHud += OnRenderingHud;
            helper.Events.Display.RenderedHud += OnRenderedHud;
            helper.Events.GameLoop.GameLaunched += OnGameLaunched;
        }

        /// <summary>Register the config UI with Generic Mod Config Menu when it is installed.</summary>
        private void OnGameLaunched(object? sender, GameLaunchedEventArgs e)
        {
            if (!Helper.ModRegistry.IsLoaded(GenericModConfigMenuId))
                return;

            IGenericModConfigMenuApi? configMenu = Helper.ModRegistry.GetApi<IGenericModConfigMenuApi>(GenericModConfigMenuId);
            if (configMenu == null)
                return;

            configMenu.Register(
                mod: ModManifest,
                reset: () => this.config = new ModConfig(),
                save: () => this.Helper.WriteConfig(this.config));
            configMenu.AddKeybind(
                mod: ModManifest,
                getValue: () => this.config.OpenMenuButton,
                setValue: value => this.config.OpenMenuButton = value,
                name: () => this.Helper.Translation.Get("config.open-menu-button").ToString(),
                tooltip: () => this.Helper.Translation.Get("config.open-menu-button-tooltip").ToString());
        }

        /// <summary>Open the mod window when the configured key is pressed.</summary>
        private void OnButtonPressed(object? sender, ButtonPressedEventArgs e)
        {
            if (!Context.IsWorldReady)
                return;
            if (Game1.activeClickableMenu != null || !Context.IsPlayerFree)
                return;

            // Clicking the HUD icon opens the mod window on the "Today's Todos" tab.
            if (e.Button == SButton.MouseLeft && ShouldShowTodoIcon() && hudIconButton != null 
                && hudIconButton.containsPoint(Game1.getMouseX(true), Game1.getMouseY(true)))
            {
                OpenMainMenu(startOnTodos: true);
                this.Helper.Input.Suppress(e.Button);
                return;
            }

            if (e.Button != config.OpenMenuButton)
                return;

            OpenMainMenu();
        }

        /// <summary>Open the main menu (reminders and todos), optionally starting on the todos tab.</summary>
        private void OpenMainMenu(bool startOnTodos = false)
        {
            deleteIcon ??= Helper.ModContent.Load<Texture2D>("assets/delete.png");
            Game1.activeClickableMenu = new MainMenu(store, Helper.Translation, deleteIcon, OpenEditor, startOnTodos);
        }

        /// <summary>Draw the HUD icon in the top-right corner when today has an incomplete todo.</summary>
        private void OnRenderingHud(object? sender, RenderingHudEventArgs e)
        {
            if (!ShouldShowTodoIcon())
                return;

            hudIcon ??= Helper.ModContent.Load<Texture2D>("assets/todo.png");
            hudIconButton ??= new ClickableTextureComponent(
                new Rectangle(0, 0, HudIconWidth, HudIconHeight),
                hudIcon,
                new Rectangle(0, 0, hudIcon.Width, hudIcon.Height),
                4f);

            hudIconButton.bounds = GetTodoIconBounds();
            hudIconButton.draw(e.SpriteBatch);
        }

        /// <summary>Show a hint when the mouse hovers over the HUD icon.</summary>
        private void OnRenderedHud(object? sender, RenderedHudEventArgs e)
        {
            if (!ShouldShowTodoIcon() || hudIconButton == null)
                return;

            if (hudIconButton.containsPoint(Game1.getMouseX(), Game1.getMouseY()))
                IClickableMenu.drawHoverText(e.SpriteBatch, Helper.Translation.Get("hud.todo-icon").ToString(), Game1.dialogueFont);
        }

        /// <summary>Whether the HUD icon should be visible right now.</summary>
        private bool ShouldShowTodoIcon()
        {
            if (!Context.IsWorldReady)
                return false;
            if (Game1.activeClickableMenu != null)
                return false;
            if (Game1.eventUp || Game1.viewportFreeze || Game1.freezeControls)
                return false;
            if (!Game1.displayHUD)
                return false;

            return HasIncompleteTodos();
        }

        /// <summary>Whether today's todos contain at least one entry that isn't done yet.</summary>
        private bool HasIncompleteTodos()
        {
            return store.TodayTodos.Any(todo => !todo.Done);
        }

        /// <summary>The screen-space rectangle the HUD icon occupies, in the top-right corner.</summary>
        private Rectangle GetTodoIconBounds()
        {
            int x = Game1.uiViewport.Width - HudIconWidth - HudIconMargin;
            int y = 194;
            return new Rectangle(x, y, HudIconWidth, HudIconHeight);
        }

        /// <summary>Open the reminder editor for a new entry.</summary>
        private void OpenEditor()
        {
            if (!store.CanAdd())
            {
                Game1.addHUDMessage(new HUDMessage(Helper.Translation.Get("reminders.limit-reached").ToString(), 3));
                return;
            }

            Game1.activeClickableMenu = new ReminderEditorMenu(Helper.Translation, OnEditorClosed);
        }

        /// <summary>Persist the new entry (when one was confirmed) and return to the main menu.</summary>
        private void OnEditorClosed(ReminderEntry? result)
        {
            if (result != null)
                store.AddOrUpdate(result);

            OpenMainMenu();
        }

        /// <summary>Load the reminder entries when a save is loaded.</summary>
        private void OnSaveLoaded(object? sender, SaveLoadedEventArgs e)
        {
            store.Load();
        }

        /// <summary>Generate today's todos and notify the player when a new day begins.</summary>
        private void OnDayStarted(object? sender, DayStartedEventArgs e)
        {
            store.RebuildTodayTodos();

            foreach (TodoItem todo in store.TodayTodos)
                Game1.addHUDMessage(new HUDMessage(todo.Reminder.Message, 2));

            if (store.TodayTodos.Count > 0)
                Game1.playSound("questcomplete");
        }

        /// <summary>Persist reminder entries when the player goes to bed.</summary>
        private void OnSaving(object? sender, SavingEventArgs e)
        {
            store.Save();
        }
    }
}
