using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewValley;
using StardewValley.BellsAndWhistles;
using StardewValley.Menus;

namespace RemindersAndTodos.UI
{
    /// <summary>The main mod window: a "Reminders" tab and a "Todos" tab, with a button to open the editor.</summary>
    internal sealed class MainMenu : OptionsMenu
    {
        private const int Width = 800;
        private const int Height = 620;

        // Layout offsets from the menu's top-left corner.
        private const int ContentX = 72;
        private const int TabY = 108;
        private const int ListTop = 176;
        private const int ListBottom = 576;
        private const int RowHeight = 76;

        // The delete icon is an 8x8 pixel-art texture rendered at 5x (40px), which fits comfortably in a row.
        private const int DeleteIconSize = 40;
        private const float DeleteIconScale = 5f;

        private readonly ReminderStore _store;
        private readonly ITranslationHelper _i18n;
        private readonly Texture2D _deleteTexture;
        private readonly Action _openEditor;

        private bool _remindersTab = true;

        /// <summary>The items shown by the active tab: <see cref="ReminderEntry"/> or <see cref="TodoItem"/>.</summary>
        private readonly List<object> _items = new();

        /// <summary>The per-row delete buttons on the reminders tab, paired with their reminder entry.</summary>
        private readonly List<(ReminderEntry Entry, ClickableTextureComponent Button)> _deleteButtons = new();

        public MainMenu(ReminderStore store, ITranslationHelper i18n, Texture2D deleteTexture, Action openEditor, bool startOnTodos = false)
            : base(Width, Height)
        {
            _store = store;
            _i18n = i18n;
            _deleteTexture = deleteTexture;
            _openEditor = openEditor;
            _remindersTab = !startOnTodos;

            Rebuild();
        }

        /// <summary>Rebuild the controls after the active tab or the underlying data changes.</summary>
        private void Rebuild()
        {
            ClearRows();
            _items.Clear();
            _deleteButtons.Clear();

            AddTabs();

            if (_remindersTab)
            {
                foreach (ReminderEntry entry in _store.Reminders)
                    AddReminderRow(entry);
            }
            else
            {
                foreach (TodoItem todo in _store.TodayTodos)
                    AddTodoRow(todo);
            }
        }

        private void AddTabs()
        {
            ActionButton reminders = MakeButton("tab.reminders", () => SwitchTab(true));
            reminders.greyedOut = !_remindersTab;
            Add(reminders, new Point(xPositionOnScreen - reminders.bounds.Width, yPositionOnScreen + TabY));

            ActionButton todos = MakeButton("tab.todos", () => SwitchTab(false));
            todos.greyedOut = _remindersTab;
            Add(todos, new Point(xPositionOnScreen - todos.bounds.Width, yPositionOnScreen + TabY + reminders.bounds.Height + 16));

            if (_remindersTab)
            {
                ActionButton add = MakeButton("reminders.add", _openEditor);
                add.greyedOut = !_store.CanAdd();
                Add(add, new Point(xPositionOnScreen + width - ContentX - add.bounds.Width, yPositionOnScreen + TabY));
            }
        }

        private void AddReminderRow(ReminderEntry entry)
        {
            _items.Add(entry);
            int rowY = yPositionOnScreen + ListTop + (_items.Count - 1) * RowHeight;
            int contentRight = xPositionOnScreen + width - ContentX;

            ClickableTextureComponent delete = new(
                new Rectangle(contentRight - DeleteIconSize, rowY + (RowHeight - DeleteIconSize) / 2, DeleteIconSize, DeleteIconSize),
                _deleteTexture,
                new Rectangle(0, 0, _deleteTexture.Width, _deleteTexture.Height),
                DeleteIconScale);
            _deleteButtons.Add((entry, delete));
        }

        private void AddTodoRow(TodoItem todo)
        {
            _items.Add(todo);
            int rowY = yPositionOnScreen + ListTop + (_items.Count - 1) * RowHeight;
            Add(new TodoCheckbox(todo), new Point(xPositionOnScreen + ContentX, rowY + 24));
        }

        private ActionButton MakeButton(string labelKey, Action onClick)
        {
            ActionButton button = new(_i18n.Get(labelKey).ToString(), onClick);
            button.bounds = new Rectangle(0, 0, button.bounds.Width, button.bounds.Height);
            return button;
        }

        private void SwitchTab(bool reminders)
        {
            if (_remindersTab == reminders)
                return;

            _remindersTab = reminders;
            Rebuild();
        }

        private void DeleteReminder(ReminderEntry entry)
        {
            _store.Remove(entry.Id);
            Game1.playSound("trashcan");
            Rebuild();
        }

        public override void receiveLeftClick(int x, int y, bool playSound = true)
        {
            base.receiveLeftClick(x, y, playSound);

            foreach ((ReminderEntry entry, ClickableTextureComponent button) in _deleteButtons)
            {
                if (button.containsPoint(x, y))
                {
                    DeleteReminder(entry);
                    break;
                }
            }
        }

        public override void draw(SpriteBatch b)
        {
            b.Draw(Game1.fadeToBlackRect, Game1.graphics.GraphicsDevice.Viewport.Bounds, Color.Black * 0.75f);
            Game1.drawDialogueBox(xPositionOnScreen, yPositionOnScreen, width, height, false, true);

            string title = _i18n.Get("menu.title").ToString();
            SpriteText.drawStringWithScrollCenteredAt(b, title, xPositionOnScreen + width / 2, yPositionOnScreen + 16);

            DrawListText(b);
            DrawDeleteButtons(b);

            base.draw(b);
        }

        private void DrawDeleteButtons(SpriteBatch b)
        {
            foreach ((_, ClickableTextureComponent button) in _deleteButtons)
                button.draw(b);
        }

        private void DrawListText(SpriteBatch b)
        {
            if (_items.Count == 0)
            {
                string empty = _i18n.Get(_remindersTab ? "reminders.empty" : "todos.empty").ToString();
                Vector2 size = Game1.smallFont.MeasureString(empty);
                Utility.drawTextWithShadow(b, empty, Game1.smallFont, new Vector2(xPositionOnScreen + width / 2 - size.X / 2f, yPositionOnScreen + (ListTop + ListBottom) / 2), Game1.textColor * 0.6f);
                return;
            }

            for (int i = 0; i < _items.Count; i++)
            {
                int rowY = yPositionOnScreen + ListTop + i * RowHeight;

                if (_items[i] is ReminderEntry reminder)
                    DrawReminderText(b, reminder, rowY);
                else if (_items[i] is TodoItem todo)
                    DrawTodoText(b, todo, rowY);
            }
        }

        private void DrawReminderText(SpriteBatch b, ReminderEntry reminder, int rowY)
        {
            int textX = xPositionOnScreen + ContentX + 8;
            Utility.drawTextWithShadow(b, reminder.Message, Game1.dialogueFont, new Vector2(textX, rowY + 10), Game1.textColor);
            Utility.drawTextWithShadow(b, BuildSummary(reminder), Game1.smallFont, new Vector2(textX, rowY + 44), Game1.textColor * 0.6f);
        }

        private void DrawTodoText(SpriteBatch b, TodoItem todo, int rowY)
        {
            int textX = xPositionOnScreen + ContentX + 48;
            Color color = todo.Done ? Game1.textColor * 0.5f : Game1.textColor;
            Utility.drawTextWithShadow(b, todo.Reminder.Message, Game1.dialogueFont, new Vector2(textX, rowY + 18), color);
            Utility.drawTextWithShadow(b, BuildSummary(todo.Reminder), Game1.smallFont, new Vector2(textX, rowY + 52), Game1.textColor * 0.6f);
        }

        /// <summary>Build the localized "date · interval" summary shown under a reminder's content.</summary>
        private string BuildSummary(ReminderEntry entry)
        {
            string seasonName = _i18n.Get($"date.season.{entry.Season}").ToString();
            string date = _i18n.Get("date.format", new { year = entry.Year, season = seasonName, day = entry.Day }).ToString();
            string interval = entry.IntervalDays is int days
                ? _i18n.Get("interval.every", new { interval = days }).ToString()
                : _i18n.Get("interval.once").ToString();

            return $"{date} · {interval}";
        }

        /// <summary>A checkbox that writes its "done" state through to the underlying todo.</summary>
        private sealed class TodoCheckbox : OptionsCheckbox
        {
            public TodoItem Todo { get; }

            public TodoCheckbox(TodoItem todo)
                : base("", OptionId, 0, 0)
            {
                Todo = todo;
                isChecked = todo.Done;
            }

            public override void receiveLeftClick(int x, int y)
            {
                base.receiveLeftClick(x, y);
                Todo.Done = isChecked;
            }
        }
    }
}
