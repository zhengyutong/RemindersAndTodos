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
        private const int PageSize = 5;

        // The delete icon is an 8x8 pixel-art texture rendered at 5x (40px), which fits comfortably in a row.
        private const int DeleteIconSize = 40;
        private const float DeleteIconScale = 5f;

        private readonly ReminderStore _store;
        private readonly ITranslationHelper _i18n;
        private readonly Texture2D _deleteTexture;
        private readonly Action _openEditor;
        private readonly ClickableTextureComponent _upArrow;
        private readonly ClickableTextureComponent _downArrow;

        private bool _remindersTab = true;

        /// <summary>The zero-based index of the page currently shown.</summary>
        private int _currentPage;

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

            // Page arrows sit just outside the right edge of the window, like the game's own list arrows.
            _upArrow = new ClickableTextureComponent(
                new Rectangle(xPositionOnScreen + width + 16, yPositionOnScreen + 64, 44, 48),
                Game1.mouseCursors,
                new Rectangle(421, 459, 11, 12),
                4f);
            _downArrow = new ClickableTextureComponent(
                new Rectangle(xPositionOnScreen + width + 16, yPositionOnScreen + height - 64, 44, 48),
                Game1.mouseCursors,
                new Rectangle(421, 472, 11, 12),
                4f);

            Rebuild();
        }

        /// <summary>The total number of pages; an empty list still has one (empty) page.</summary>
        private int PageCount => Math.Max(1, (_items.Count + PageSize - 1) / PageSize);

        /// <summary>The index in <see cref="_items"/> of the first item on the current page.</summary>
        private int FirstItemIndex => _currentPage * PageSize;

        /// <summary>Rebuild the controls after the active tab or the underlying data changes.</summary>
        private void Rebuild()
        {
            ClearRows();
            _items.Clear();
            _deleteButtons.Clear();

            if (_remindersTab)
                _items.AddRange(_store.Reminders);
            else
                _items.AddRange(_store.TodayTodos);

            // Keep the current page valid, e.g. after deleting the last item on the final page.
            _currentPage = Math.Clamp(_currentPage, 0, PageCount - 1);

            AddTabs();

            int first = FirstItemIndex;
            int last = Math.Min(_items.Count, first + PageSize);
            for (int i = first; i < last; i++)
            {
                int rowY = yPositionOnScreen + ListTop + (i - first) * RowHeight;

                if (_items[i] is ReminderEntry entry)
                    AddReminderRow(entry, rowY);
                else if (_items[i] is TodoItem todo)
                    AddTodoRow(todo, rowY);
            }

            UpdateArrows();
        }

        /// <summary>Show the arrows that lead to another page; hide both when there is only one page.</summary>
        private void UpdateArrows()
        {
            _upArrow.visible = _currentPage > 0;
            _downArrow.visible = _currentPage < PageCount - 1;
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

        private void AddReminderRow(ReminderEntry entry, int rowY)
        {
            int contentRight = xPositionOnScreen + width - ContentX;

            ClickableTextureComponent delete = new(
                new Rectangle(contentRight - DeleteIconSize, rowY + (RowHeight - DeleteIconSize) / 2, DeleteIconSize, DeleteIconSize),
                _deleteTexture,
                new Rectangle(0, 0, _deleteTexture.Width, _deleteTexture.Height),
                DeleteIconScale);
            _deleteButtons.Add((entry, delete));
        }

        private void AddTodoRow(TodoItem todo, int rowY)
        {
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
            _currentPage = 0;
            Rebuild();
        }

        private void ChangePage(int delta)
        {
            int page = _currentPage + delta;
            if (page < 0 || page >= PageCount)
                return;

            _currentPage = page;
            Game1.playSound("smallSelect");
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

            if (_upArrow.visible && _upArrow.containsPoint(x, y))
            {
                ChangePage(-1);
                return;
            }

            if (_downArrow.visible && _downArrow.containsPoint(x, y))
            {
                ChangePage(1);
                return;
            }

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

            if (!_remindersTab)
                DrawTodoSummary(b);

            DrawListText(b);
            DrawDeleteButtons(b);
            DrawPageArrows(b);

            base.draw(b);
        }

        /// <summary>Draw the done, incomplete and total todo counts at the top-right of the todos tab.</summary>
        private void DrawTodoSummary(SpriteBatch b)
        {
            int done = _store.TodayTodos.Count(todo => todo.Done);
            int total = _store.TodayTodos.Count;
            string summary = _i18n.Get("todos.summary", new { done, undone = total - done, total }).ToString();
            Vector2 size = Game1.smallFont.MeasureString(summary);
            Utility.drawTextWithShadow(
                b,
                summary,
                Game1.smallFont,
                new Vector2(xPositionOnScreen + width - ContentX - size.X, yPositionOnScreen + TabY),
                Game1.textColor);
        }

        private void DrawPageArrows(SpriteBatch b)
        {
            if (_upArrow.visible)
                _upArrow.draw(b);
            if (_downArrow.visible)
                _downArrow.draw(b);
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

            int first = FirstItemIndex;
            int last = Math.Min(_items.Count, first + PageSize);
            for (int i = first; i < last; i++)
            {
                int rowY = yPositionOnScreen + ListTop + (i - first) * RowHeight;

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
            string since = _i18n.Get("date.since").ToString();
            string seasonName = _i18n.Get($"date.season.{entry.Season}").ToString();
            string date = _i18n.Get("date.format", new { year = entry.Year, season = seasonName, day = entry.Day }).ToString();
            string interval = BuildIntervalText(entry.IntervalDays);

            return $"{since} {date} · {interval}";
        }

        /// <summary>Build the localized interval text: "Once" when null, "Everyday" for 1 day, otherwise "Every N days".</summary>
        private string BuildIntervalText(int? days)
        {
            if (days is not int intervalDays)
                return _i18n.Get("interval.once").ToString();

            if (intervalDays == 1)
                return _i18n.Get("interval.daily").ToString();

            return _i18n.Get("interval.every", new { interval = intervalDays }).ToString();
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
