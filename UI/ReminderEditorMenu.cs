using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewValley;
using StardewValley.BellsAndWhistles;
using StardewValley.Menus;

namespace RemindersAndTodos.UI
{
    /// <summary>A form menu used to create a new reminder entry.</summary>
    internal sealed class ReminderEditorMenu : OptionsMenu
    {
        private const int Width = 720;
        private const int Height = 618;

        // Layout offsets from the menu's top-left corner.
        private const int ContentX = 72;
        private const int ContentTop = 108;
        private const int RowStep = 64;
        private const int ErrorY = 470;
        private const int ButtonY = 504;

        private readonly ITranslationHelper _i18n;
        private readonly Action<ReminderEntry?> _onResult;

        private OptionsTextEntry _messageEntry = null!;
        private OptionsTextEntry _yearEntry = null!;
        private OptionsPlusMinus _seasonPicker = null!;
        private OptionsTextEntry _dayEntry = null!;
        private OptionsCheckbox _recurringCheckbox = null!;
        private OptionsTextEntry _intervalEntry = null!;

        private ClickableTextureComponent _okButton = null!;
        private ClickableTextureComponent _cancelButton = null!;

        private string? _error;
        private bool _completed;

        public ReminderEditorMenu(ITranslationHelper i18n, Action<ReminderEntry?> onResult)
            : base(Width, Height)
        {
            _i18n = i18n;
            _onResult = onResult;

            // Closing via ESC or the close button cancels the form.
            exitFunction = () => Complete(null);

            BuildForm();
        }

        private void BuildForm()
        {
            int year = Clamp(Game1.year, 1, 9999);
            int seasonIndex = SeasonIndex(Game1.currentSeason);
            int day = Clamp(Game1.dayOfMonth, 1, 28);
            int interval = 1;

            int y = ContentTop;

            _messageEntry = MakeTextEntry("editor.message", 420, numbersOnly: false, ReminderStore.MaxMessageLength, "");
            Add(_messageEntry, new Point(xPositionOnScreen + ContentX, yPositionOnScreen + y));

            y += RowStep;
            _yearEntry = MakeTextEntry("editor.year", 120, numbersOnly: true, 4, year.ToString());
            Add(_yearEntry, new Point(xPositionOnScreen + ContentX, yPositionOnScreen + y));

            y += RowStep;
            List<string> seasonKeys = new(DateUtil.Seasons);
            List<string> seasonNames = DateUtil.Seasons.Select(season => _i18n.Get($"date.season.{season}").ToString()).ToList();
            _seasonPicker = new OptionsPlusMinus(_i18n.Get("editor.season").ToString(), OptionId, seasonKeys, seasonNames, 0, 16) { selected = seasonIndex };
            // OptionsPlusMinus draws its +/- buttons at slotY + 16, so shift the row up to align them.
            Add(_seasonPicker, new Point(xPositionOnScreen + ContentX, yPositionOnScreen + y - 16));

            y += RowStep;
            _dayEntry = MakeTextEntry("editor.day", 120, numbersOnly: true, 2, day.ToString());
            Add(_dayEntry, new Point(xPositionOnScreen + ContentX, yPositionOnScreen + y));

            y += RowStep;
            _recurringCheckbox = new OptionsCheckbox(_i18n.Get("editor.interval-checkbox").ToString(), OptionId, 0, 0);
            Add(_recurringCheckbox, new Point(xPositionOnScreen + ContentX, yPositionOnScreen + y));

            y += RowStep;
            _intervalEntry = MakeTextEntry("editor.interval-days", 120, numbersOnly: true, 3, interval.ToString());
            Add(_intervalEntry, new Point(xPositionOnScreen + ContentX, yPositionOnScreen + y));

            // Use the game's own OK/cancel sprites (Cursors.png tiles 46 and 47), laid out like the
            // vanilla confirmation dialog: OK on the left, cancel on the right.
            _cancelButton = MakeSpriteButton("editor.cancel", 47);
            _okButton = MakeSpriteButton("editor.ok", 46);
            LayoutActionButtons();
        }

        /// <summary>Keep the OK/cancel sprites anchored to the bottom-right corner of the form.</summary>
        private void LayoutActionButtons()
        {
            int contentRight = xPositionOnScreen + Width - ContentX;
            _cancelButton.bounds = new Rectangle(contentRight - _cancelButton.bounds.Width, yPositionOnScreen + ButtonY, _cancelButton.bounds.Width, _cancelButton.bounds.Height);
            _okButton.bounds = new Rectangle(_cancelButton.bounds.X - _okButton.bounds.Width - 8, yPositionOnScreen + ButtonY, _okButton.bounds.Width, _okButton.bounds.Height);
        }

        protected override void OnWindowSizeChanged()
        {
            // The shared rows are moved by the base menu. Do not rebuild the form here: that would
            // discard the text already entered and detach the focused text box.
            LayoutActionButtons();
        }

        private OptionsTextEntry MakeTextEntry(string labelKey, int width, bool numbersOnly, int maxLength, string initial)
        {
            OptionsTextEntry entry = new(_i18n.Get(labelKey).ToString(), OptionId, 0, 0);
            entry.bounds.Width = width;
            entry.textBox.Width = width;
            entry.textBox.numbersOnly = numbersOnly;
            entry.textBox.limitWidth = false;
            entry.textBox.textLimit = maxLength;
            entry.textBox.Text = initial;
            return entry;
        }

        /// <summary>Create a 64x64 button drawn from one of the game's standard cursor-sheet tiles.</summary>
        private ClickableTextureComponent MakeSpriteButton(string labelKey, int tileIndex)
        {
            return new ClickableTextureComponent(
                _i18n.Get(labelKey).ToString(),
                new Rectangle(0, 0, 64, 64),
                "",
                _i18n.Get(labelKey).ToString(),
                Game1.mouseCursors,
                Game1.getSourceRectForStandardTileSheet(Game1.mouseCursors, tileIndex),
                1f);
        }

        private void Confirm()
        {
            string message = ReminderStore.NormalizeMessage(_messageEntry.textBox.Text);
            if (message.Length == 0)
            {
                ShowError("editor.error-empty");
                return;
            }

            if (!TryParse(_yearEntry.textBox.Text, 1, 9999, out int year))
            {
                ShowError("editor.error-year");
                return;
            }

            if (!TryParse(_dayEntry.textBox.Text, 1, 28, out int day))
            {
                ShowError("editor.error-day");
                return;
            }

            int? intervalDays = null;
            if (_recurringCheckbox.isChecked)
            {
                if (!TryParse(_intervalEntry.textBox.Text, 1, 112, out int interval))
                {
                    ShowError("editor.error-interval");
                    return;
                }

                intervalDays = interval;
            }

            ReminderEntry entry = new()
            {
                Id = Guid.NewGuid().ToString("N"),
                Year = year,
                Season = _seasonPicker.options[_seasonPicker.selected],
                Day = day,
                IntervalDays = intervalDays,
                Message = message
            };

            Complete(entry);
        }

        private void Complete(ReminderEntry? result)
        {
            if (_completed)
                return;

            _completed = true;
            UnfocusTextboxes();
            _onResult(result);
        }

        private void ShowError(string key) => _error = _i18n.Get(key).ToString();

        private static bool TryParse(string text, int min, int max, out int value)
        {
            if (int.TryParse(text, out int parsed) && parsed >= min && parsed <= max)
            {
                value = parsed;
                return true;
            }

            value = 0;
            return false;
        }

        private static int Clamp(int value, int min, int max) => Math.Clamp(value, min, max);

        private static int SeasonIndex(string? season)
        {
            int index = Array.IndexOf(DateUtil.Seasons, season);
            return index >= 0 ? index : 0;
        }

        public override void performHoverAction(int x, int y)
        {
            base.performHoverAction(x, y);

            _okButton.tryHover(x, y, 0.2f);
            _cancelButton.tryHover(x, y, 0.2f);
        }

        public override void receiveLeftClick(int x, int y, bool playSound = true)
        {
            base.receiveLeftClick(x, y, playSound);

            if (_okButton.containsPoint(x, y))
            {
                Game1.playSound("smallSelect");
                Confirm();
            }
            else if (_cancelButton.containsPoint(x, y))
            {
                Game1.playSound("bigDeSelect");
                Complete(null);
            }
        }

        public override void draw(SpriteBatch b)
        {
            b.Draw(Game1.fadeToBlackRect, Game1.graphics.GraphicsDevice.Viewport.Bounds, Color.Black * 0.75f);
            Game1.drawDialogueBox(xPositionOnScreen, yPositionOnScreen, width, height, false, true);

            string title = _i18n.Get("editor.title-new").ToString();
            SpriteText.drawStringWithScrollCenteredAt(b, title, xPositionOnScreen + width / 2, yPositionOnScreen + 16);

            if (_error != null)
                Utility.drawTextWithShadow(b, _error, Game1.smallFont, new Vector2(xPositionOnScreen + ContentX, yPositionOnScreen + ErrorY), Color.Red);

            // Keep the interval field's visual state in sync with the recurring checkbox (it has no change callback).
            _intervalEntry.greyedOut = !_recurringCheckbox.isChecked;

            _okButton.draw(b);
            _cancelButton.draw(b);

            base.draw(b);
        }
    }
}
