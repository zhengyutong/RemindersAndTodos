using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using StardewValley;
using StardewValley.Menus;

namespace RemindersAndTodos.UI
{
    /// <summary>
    /// Base menu that hosts a list of vanilla <see cref="OptionsElement"/> controls
    /// (<see cref="OptionsCheckbox"/>, <see cref="OptionsPlusMinus"/>, <see cref="OptionsTextEntry"/>,
    /// <see cref="OptionsDropDown"/> and <see cref="OptionsButton"/>) and routes mouse and keyboard input to them.
    /// </summary>
    internal abstract class OptionsMenu : IClickableMenu
    {
        /// <summary>
        /// An option id that matches none of the vanilla game options (the game's own generic options menu uses -999
        /// for the same reason). Interacting with these controls therefore never changes the game's settings.
        /// </summary>
        protected const int OptionId = -999;

        private sealed class Row
        {
            public OptionsElement Element { get; init; } = null!;
            public Point Origin { get; set; }
        }

        private readonly List<Row> _rows = new();

        protected OptionsMenu(int width, int height)
            : base(
                (int)Utility.getTopLeftPositionForCenteringOnScreen(width, height).X,
                (int)Utility.getTopLeftPositionForCenteringOnScreen(width, height).Y,
                width,
                height,
                showUpperRightCloseButton: true)
        {
        }

        /// <summary>Remove every registered control.</summary>
        protected void ClearRows() => _rows.Clear();

        /// <summary>Re-center the window and move its controls when the game window is resized.</summary>
        public override void gameWindowSizeChanged(Rectangle oldBounds, Rectangle newBounds)
        {
            Vector2 topLeft = Utility.getTopLeftPositionForCenteringOnScreen(width, height);
            int offsetX = (int)topLeft.X - xPositionOnScreen;
            int offsetY = (int)topLeft.Y - yPositionOnScreen;

            base.gameWindowSizeChanged(oldBounds, newBounds);
            xPositionOnScreen = (int)topLeft.X;
            yPositionOnScreen = (int)topLeft.Y;

            // Row origins are screen coordinates captured when the control was added. Shift them with the
            // window so drawing and mouse hit-testing stay aligned after a resize.
            foreach (Row row in _rows)
                row.Origin = new Point(row.Origin.X + offsetX, row.Origin.Y + offsetY);

            initializeUpperRightCloseButton();
            OnWindowSizeChanged();
        }

        /// <summary>Update any layout state a derived menu keeps outside of <see cref="Add"/>.</summary>
        protected virtual void OnWindowSizeChanged()
        {
        }

        /// <summary>
        /// Register a control. <paramref name="origin"/> is the screen-space top-left of the control's slot; the
        /// control's own <see cref="OptionsElement.bounds"/> is treated as an offset from that point.
        /// </summary>
        protected void Add(OptionsElement element, Point origin) => _rows.Add(new Row { Element = element, Origin = origin });

        /// <summary>The screen-space rectangle occupied by a row's widget.</summary>
        private Rectangle ScreenBounds(Row row)
        {
            Rectangle bounds = row.Element.bounds;
            return new Rectangle(row.Origin.X + bounds.X, row.Origin.Y + bounds.Y, bounds.Width, bounds.Height);
        }

        /// <summary>The top-most control whose widget contains the given screen point, if any.</summary>
        private Row? RowAt(int x, int y)
        {
            for (int i = _rows.Count - 1; i >= 0; i--)
                if (ScreenBounds(_rows[i]).Contains(x, y))
                    return _rows[i];
            return null;
        }

        /// <summary>Deselect every focused text box, so typing stops when the player clicks elsewhere.</summary>
        protected void UnfocusTextboxes()
        {
            foreach (Row row in _rows)
            {
                if (row.Element is not OptionsTextEntry entry)
                    continue;

                if (entry.textBox.Selected)
                    entry.textBox.Selected = false;

                // TextBox.Selected normally clears this itself, but make sure keyboard input
                // never remains routed to a text box after it loses focus.
                if (Game1.keyboardDispatcher.Subscriber == entry.textBox)
                    Game1.keyboardDispatcher.Subscriber = null;
            }
        }

        /// <summary>Whether one of this menu's text boxes currently owns keyboard text input.</summary>
        private bool HasFocusedTextbox()
        {
            foreach (Row row in _rows)
            {
                if (row.Element is OptionsTextEntry entry
                    && (entry.textBox.Selected || Game1.keyboardDispatcher.Subscriber == entry.textBox))
                {
                    return true;
                }
            }

            return false;
        }

        protected override void cleanupBeforeExit()
        {
            base.cleanupBeforeExit();
            UnfocusTextboxes();
        }

        public override void receiveLeftClick(int x, int y, bool playSound = true)
        {
            base.receiveLeftClick(x, y, playSound);

            Row? hit = RowAt(x, y);
            UnfocusTextboxes();
            if (hit != null)
                hit.Element.receiveLeftClick(x - hit.Origin.X, y - hit.Origin.Y);
        }

        public override void leftClickHeld(int x, int y)
        {
            base.leftClickHeld(x, y);

            Row? hit = RowAt(x, y);
            if (hit != null)
                hit.Element.leftClickHeld(x - hit.Origin.X, y - hit.Origin.Y);
        }

        public override void releaseLeftClick(int x, int y)
        {
            base.releaseLeftClick(x, y);

            Row? hit = RowAt(x, y);
            if (hit != null)
                hit.Element.leftClickReleased(x - hit.Origin.X, y - hit.Origin.Y);
        }

        public override void receiveKeyPress(Keys key)
        {
            // The game always sends key presses to the open menu, even while a text box is capturing
            // text input. Its default menu button includes E, so calling base while the player types
            // would close the menu as soon as they type "e". While a text box is focused, treat keys
            // (except Escape, which still cancels the menu) as text input only.
            if (HasFocusedTextbox())
            {
                if (key == Keys.Escape)
                    base.receiveKeyPress(key);
                return;
            }

            base.receiveKeyPress(key);

            foreach (Row row in _rows)
                row.Element.receiveKeyPress(key);
        }

        public override void draw(SpriteBatch b)
        {
            // Draw the vanilla options controls in submission order, like the game's own options menu. The text
            // box caret and its background are both drawn at layerDepth 0 by TextBox.Draw, so sorting them by
            // depth (FrontToBack) can reorder them and let the background cover the caret.
            b.End();
            b.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp);
            foreach (Row row in _rows)
                row.Element.draw(b, row.Origin.X, row.Origin.Y, this);
            b.End();
            b.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp);

            base.draw(b);
            drawMouse(b);
        }

        /// <summary>
        /// An <see cref="OptionsButton"/> whose action always runs on click, even when greyed out
        /// (<see cref="OptionsElement.greyedOut"/> is then used only for visual dimming).
        /// </summary>
        protected sealed class ActionButton : OptionsButton
        {
            private readonly Action _onClick;

            public ActionButton(string label, Action onClick)
                : base(label, onClick)
            {
                _onClick = onClick;
            }

            public override void receiveLeftClick(int x, int y)
            {
                if (bounds.Contains(x, y))
                    _onClick();
            }
        }
    }
}
