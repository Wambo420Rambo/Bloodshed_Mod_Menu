namespace mod_menu
{
    /// <summary>
    /// One game value the menu changes relative to the game's own: remembers the game's value, writes the
    /// changed one, and notices when the game sets a new value of its own (a level-up, an item) so the
    /// change goes on top of that instead of piling up.
    /// </summary>
    internal sealed class Scaled
    {
        private float _base;
        private float _written;
        private bool _active;

        /// <summary>
        /// The value to write now, or null when nothing needs writing. <paramref name="change"/> null means
        /// "leave the game's value alone": the first call after that hands back the game's own value once.
        /// </summary>
        public float? Next(float current, System.Func<float, float> change)
        {
            if (change == null)
            {
                if (!_active) return null;
                _active = false;
                return Near(current, _written) ? _base : null;
            }

            if (!_active || !Near(current, _written)) _base = current;
            _active = true;
            _written = change(_base);
            return Near(current, _written) ? null : _written;
        }

        /// <summary>The game's own value, to put back when everything turns off; null when untouched.</summary>
        public float? Restore()
        {
            if (!_active) return null;
            _active = false;
            return _base;
        }

        /// <summary>Drops what was remembered (a new run, a new player object).</summary>
        public void Forget() => _active = false;

        private static bool Near(float a, float b) => System.Math.Abs(a - b) < 0.0001f;
    }
}
