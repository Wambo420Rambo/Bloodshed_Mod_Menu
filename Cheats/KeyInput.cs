using System.Collections.Generic;
using System.Runtime.InteropServices;
using Laniakea.Bridge;

namespace mod_menu
{
    /// <summary>
    /// Reads a key the way the menu names it ("Mouse4", "F", "F5", "LeftShift") straight from Windows, so binds
    /// work whatever input system the game uses. The names are Laniakea UI's Key names; their values are the
    /// Windows virtual-key codes.
    /// </summary>
    internal static class KeyInput
    {
        [DllImport("user32.dll")]
        private static extern short GetAsyncKeyState(int virtualKey);

        private static readonly Dictionary<string, int> Named = new(System.StringComparer.OrdinalIgnoreCase)
        {
            ["Mouse1"] = 0x01, ["Mouse2"] = 0x02, ["Mouse3"] = 0x04, ["Mouse4"] = 0x05, ["Mouse5"] = 0x06,
            ["Backspace"] = 0x08, ["Tab"] = 0x09, ["Enter"] = 0x0D, ["Shift"] = 0x10, ["Control"] = 0x11, ["Ctrl"] = 0x11,
            ["Alt"] = 0x12, ["CapsLock"] = 0x14, ["Escape"] = 0x1B, ["Space"] = 0x20,
            ["PageUp"] = 0x21, ["PageDown"] = 0x22, ["End"] = 0x23, ["Home"] = 0x24,
            ["Left"] = 0x25, ["Up"] = 0x26, ["Right"] = 0x27, ["Down"] = 0x28, ["Insert"] = 0x2D, ["Delete"] = 0x2E,
            ["LeftShift"] = 0xA0, ["RightShift"] = 0xA1, ["LeftControl"] = 0xA2, ["RightControl"] = 0xA3,
            ["LeftAlt"] = 0xA4, ["RightAlt"] = 0xA5,
        };

        /// <summary>The virtual-key code for a key name, or 0 for "None" and names it doesn't know.</summary>
        public static int Code(string name)
        {
            if (string.IsNullOrEmpty(name)) return 0;
            if (Named.TryGetValue(name, out var code)) return code;
            if (name.Length == 1 && char.IsLetterOrDigit(name[0])) return char.ToUpperInvariant(name[0]);
            if (name.Length == 2 && name[0] == 'D' && char.IsDigit(name[1])) return name[1];
            if (name.Length is 2 or 3 && (name[0] == 'F' || name[0] == 'f') && int.TryParse(name.Substring(1), out var f) && f is >= 1 and <= 24)
                return 0x6F + f;
            if (name.StartsWith("NumPad", System.StringComparison.OrdinalIgnoreCase) && name.Length == 7 && char.IsDigit(name[6]))
                return 0x60 + (name[6] - '0');
            return 0;
        }

        public static bool IsDown(string name)
        {
            var code = Code(name);
            return code != 0 && (GetAsyncKeyState(code) & 0x8000) != 0;
        }
    }

    /// <summary>A bind's state over frames: held for Hold, flipped on each press for Toggle.</summary>
    internal sealed class KeyState
    {
        private bool _wasDown;
        private bool _toggled;

        public bool Active(LinkBind bind)
        {
            var down = KeyInput.IsDown(bind.Key);
            var pressed = down && !_wasDown;
            _wasDown = down;
            if (pressed) _toggled = !_toggled;

            return bind.Mode switch
            {
                LinkBindMode.Always => true,
                LinkBindMode.Off => false,
                LinkBindMode.Toggle => _toggled,
                _ => down,
            };
        }
    }
}
