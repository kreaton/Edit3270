namespace Edit3270.Core;

/// <summary>The KEYS panel: shows PF1 to PF24 and lets the user type other commands over them.</summary>
public sealed class KeysPanel(Host host, KeyMap keys, string style, IPanel back) : IPanel
{
    const int First = 8;
    string _msg = "";
    bool _home = true;

    public bool Dirty => false;

    public void Render(Screen s)
    {
        s.Put(0, 1, $"PF KEY ASSIGNMENTS - {style}", Hue.White);
        if (_msg != "") s.Put(0, s.Cols - _msg.Length - 1, _msg, Hue.Yellow);
        s.Put(1, 0, new string('─', s.Cols), Hue.Blue);
        s.Put(2, 1, "Type a command over the one a key has now. A line command has a colon in", Hue.Green);
        s.Put(3, 1, "front and works on the line with the cursor: :TS splits it there.", Hue.Green);
        s.Put(4, 1, "NOP turns a key off. Erase a command to get the built-in one back.", Hue.Green);
        s.Put(5, 1, "PF13 to PF24 are Shift+F1 to F12, or Alt+K and then F1 to F12.", Hue.Green);
        s.Put(First - 1, 1, "Key   Command", Hue.White); s.Put(First - 1, 41, "Key   Command", Hue.White);
        for (int n = 1; n <= KeyMap.Count; n++)
        {
            int row = First + (n - 1) % 12, col = n <= 12 ? 1 : 41;
            s.Put(row, col, "PF" + n, keys.IsOwn(n) ? Hue.Yellow : Hue.Green);
            s.AddField(FieldKind.Key, row, col + 6, KeyMap.MaxLength, keys[n], Hue.Turquoise, n, true);
        }
        s.Put(s.Rows - 1, 1, "Enter=Save  F3=Save and go back  F12=Cancel", Hue.Blue);
        if (_home) { s.Home(); _home = false; }
        _msg = "";
    }

    public void Process(Screen s, Aid aid)
    {
        switch (aid.Unshifted())
        {
            case Aid.PF12: host.Leave(back); return;
            case Aid.Enter or Aid.PF3: break;
            default: _msg = "Key not active here"; return;
        }
        foreach (var f in s.Fields.Where(f => f.Modified).ToList()) keys.Set(f.Tag, s.Read(f));
        if (aid == Aid.Enter) _msg = "Saved"; else host.Leave(back);
    }
}
