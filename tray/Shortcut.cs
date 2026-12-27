readonly record struct Shortcut(uint Modifiers, uint Key) {
    public static Shortcut Parse(string value) {
        var parts = (value ?? "").ToUpperInvariant().Split('+', StringSplitOptions.TrimEntries);
        uint mods = 0;
        foreach (string part in parts[..^1]) {
            uint bit = part switch { "CTRL" => 2, "ALT" => 1, "SHIFT" => 4, _ => 0 };
            if (bit == 0 || (mods & bit) != 0) throw Invalid();
            mods |= bit;
        }
        string name = parts[^1];
        if (mods == 0 || name.Length != 1 || !char.IsAsciiLetterOrDigit(name[0])) throw Invalid();
        return new Shortcut(mods, name[0]);
    }

    static Exception Invalid() => new FormatException("V settings.json použi Ctrl, Alt alebo Shift a jedno písmeno A-Z alebo číslicu 0-9, napr. Ctrl+Alt+B.");
}
