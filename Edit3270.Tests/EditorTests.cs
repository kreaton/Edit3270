using System.Text;
using Edit3270;
using Edit3270.Core;
using Xunit;

public class EditorTests
{
    /// <summary>Drives the editor only through its screen, like a terminal user.</summary>
    sealed class Term
    {
        public Host Host = new(Path.GetTempPath());
        public EditorSession E;
        public Screen S => Host.Screen;
        public Term(string text, string? path = null, bool xedit = false)
        {
            E = path is null ? EditorSession.FromText(Host, text) : Host.Open(path);
            if (path is null) { Host.Ring.Add(E); Host.Swap(); }
            E.Xedit = xedit; Host.Refresh();
        }
        public Term Line(int n, string cmd)
        {
            int idx = n == 0 ? -1 : E.Lines.Select((l, i) => (l, i)).Where(x => x.l.Kind == LineKind.Data).ElementAt(n - 1).i;
            var f = S.Fields.First(f => f.Kind == FieldKind.Prefix && f.Tag == idx);
            S.Row = f.Row; S.Col = f.Col; S.TypeText(cmd); return this;
        }
        public Term Data(int n, int col, string text)
        {
            int idx = E.Lines.Select((l, i) => (l, i)).Where(x => x.l.Kind == LineKind.Data).ElementAt(n - 1).i;
            var f = S.Fields.First(f => f.Kind == FieldKind.Data && f.Tag == idx);
            S.Row = f.Row; S.Col = f.Col + col; S.TypeText(text); return this;
        }
        public Term Enter() { Host.Send(Aid.Enter); return this; }
        public Term Key(Aid a) { Host.Send(a); return this; }
        public Term Cmd(string c) { S.Home(); S.EraseEof(); S.TypeText(c); return Enter(); }
        public string Screen => string.Join("\n", Enumerable.Range(0, S.Rows).Select(S.RowText));
        public string Text => E.Text;
    }

    static string N(int n) => string.Join("\n", Enumerable.Range(1, n).Select(i => $"line {i}"));

    [Theory]
    [InlineData("d", 2, "a\nc\nd\ne")]
    [InlineData("d2", 2, "a\nd\ne")]
    [InlineData("r2", 1, "a\na\na\nb\nc\nd\ne")]
    [InlineData("uc", 3, "a\nb\nC\nd\ne")]
    [InlineData(">3", 1, "   a\nb\nc\nd\ne")]
    public void SingleLineCommands(string cmd, int line, string want) => Assert.Equal(want, new Term("a\nb\nc\nd\ne").Line(line, cmd).Enter().Text);

    [Fact] public void BlockDelete() => Assert.Equal("a\ne", new Term("a\nb\nc\nd\ne").Line(2, "dd").Line(4, "dd").Enter().Text);
    [Fact] public void BlockRepeat() => Assert.Equal("a\nb\na\nb\na\nb\nc", new Term("a\nb\nc").Line(1, "rr2").Line(2, "rr").Enter().Text);
    [Fact] public void MoveAfter() => Assert.Equal("c\na\nb\nd", new Term("a\nb\nc\nd").Line(1, "mm").Line(2, "mm").Line(3, "a").Enter().Text);
    [Fact] public void CopyBefore() => Assert.Equal("c\na\nb\nc", new Term("a\nb\nc").Line(3, "c").Line(1, "b").Enter().Text);
    [Fact] public void CopyToTop() => Assert.Equal("c\na\nb\nc", new Term("a\nb\nc").Line(3, "c").Line(0, "a").Enter().Text);
    [Fact] public void Overlay() => Assert.Equal("a1c\n 1", new Term("a c\n 1").Line(2, "c").Line(1, "o").Enter().Text);
    [Fact] public void MoveOverlayRemovesSource() => Assert.Equal("a1c", new Term("a c\n 1").Line(2, "m").Line(1, "o").Enter().Text);

    [Fact]
    public void PendingMoveSurvivesScrollingThenCompletes()
    {
        var t = new Term(N(60)).Line(1, "m").Enter();
        Assert.Contains("MOVE/COPY is pending", t.Screen);
        t.Cmd("DOWN MAX").Line(60, "a").Enter();
        Assert.StartsWith("line 2", t.Text); Assert.EndsWith("line 60\nline 1", t.Text);
    }

    [Fact]
    public void HalfMarkedBlockStillLetsYouScroll()
    {
        var t = new Term(N(100)).Line(2, "dd").Key(Aid.PF8).Cmd("L 90").Line(90, "dd").Enter();
        Assert.Equal(11, t.E.Data.Count());
    }

    [Fact]
    public void CommandsCanBeTypedOneAfterAnother()
    {
        var t = new Term("a\nb"); t.S.TypeText("caps on"); t.Enter(); t.S.TypeText("c a z all"); t.S.Home(); t.Enter();
        Assert.Equal("z\nb", t.Text);
    }

    [Fact]
    public void MenuWordsAndKeyLabelsWork()
    {
        var t = new Term("a\nb").Line(1, "d").Enter(); Assert.Equal("b", t.Text);
        t.S.Row = 0; t.S.Col = t.S.RowText(0).IndexOf("Undo") + 1; t.Enter(); Assert.Equal("a\nb", t.Text);
        int r = t.S.Rows - 2; Assert.Equal(Aid.PF3, t.Host.HotspotAt(r, t.S.RowText(r).IndexOf("F3=") + 1).Key);
        r++; Assert.Equal(Aid.PF12, t.Host.HotspotAt(r, t.S.RowText(r).IndexOf("F12=") + 1).Key);
    }

    [Fact]
    public void MoveIntoItselfIsRefusedAndNothingLost()
    {
        var t = new Term("a\nb\nc\nd").Line(1, "mm").Line(3, "mm").Line(2, "a").Enter();
        Assert.Equal("a\nb\nc\nd", t.Text); Assert.Contains("inside", t.Screen);
        t.Cmd("RESET"); Assert.DoesNotContain("MM", t.Screen);
    }

    [Theory]
    [InlineData("m", "a")] [InlineData("a", "c")]
    public void DeletingOneEndOfACopyOrMoveIsReported(string deleted, string kept)
    {
        var t = new Term("a\nb\nc\nd\ne").Line(1, "dd").Line(2, deleted).Line(3, "dd").Line(5, kept).Enter();
        Assert.Equal("d\ne", t.Text); Assert.Contains("was deleted", t.Screen);
        Assert.Equal("a\nb\nc\nd\ne", t.Cmd("UNDO").Text);
    }

    [Fact]
    public void BadLineCommandReportsAndKeepsText()
    {
        var t = new Term("a\nb").Line(1, "zz").Enter();
        Assert.Contains("Invalid line command ZZ", t.Screen); Assert.Equal("a\nb", t.Text);
        Assert.DoesNotContain("Invalid", t.Cmd("RESET").Screen);
    }

    [Fact]
    public void InsertGivesAnotherLineUntilUnused()
    {
        var t = new Term("a\n  b\nc").Line(2, "i").Enter();
        t.S.TypeText("x"); t.Enter(); t.S.TypeText("y"); t.Enter(); t.Enter();
        Assert.Equal("a\n  b\n  x\n  y\nc", t.Text);
        Assert.DoesNotContain(t.E.Lines, l => l.Kind == LineKind.Insert);
    }

    [Fact]
    public void TypingOverAndUndo()
    {
        var t = new Term("hello\nworld").Data(1, 0, "J").Enter();
        Assert.Equal("Jello\nworld", t.Text); Assert.True(t.E.Dirty);
        t.Data(2, 0, "W").Cmd("UNDO"); Assert.Equal("Jello\nworld", t.Text);
        t.Cmd("UNDO"); Assert.Equal("hello\nworld", t.Text); Assert.False(t.E.Dirty);
        t.Cmd("REDO"); t.Cmd("REDO"); Assert.Equal("Jello\nWorld", t.Text);
        Assert.Contains("Nothing to redo", t.Cmd("REDO").Screen);
    }

    [Fact]
    public void LongLinesKeepTheirHiddenTail()
    {
        string s = new string('x', 100) + "END";
        var t = new Term(s).Data(1, 0, "A").Enter();
        Assert.Equal("A" + s[1..], t.Text);
        t.Cmd("RIGHT 72"); t.Data(1, 0, "B").Enter();
        Assert.Equal(103, t.Text.Length); Assert.Equal('B', t.Text[72]);
        var u = new Term(s); u.S.Row = 5; u.S.Col = 8; u.S.EraseEof(); u.Enter();
        Assert.Equal(new string(' ', 72) + s[72..], u.Text);
    }

    [Fact]
    public void ScrolledPastShortLineDoesNotPadIt()
    {
        var t = new Term("ab\n" + new string('x', 200)).Key(Aid.PF11);
        t.S.Row = 5; t.S.Col = 8; t.S.EraseEof(); t.Enter();
        Assert.StartsWith("ab\n", t.Text);
    }

    [Theory]
    [InlineData("C a Q ALL", "Q bQ\nQ", "a ba\nA")]
    [InlineData("C C'a' Q ALL", "Q bQ\nA", "a ba\nA")]
    [InlineData("C a Q ALL WORD", "Q ba\nQ", "a ba\nA")]
    [InlineData("C a '' ALL 1", " ba\n", "a ba\nA")]
    [InlineData("C P'<' P'>' ALL", "A BA\nA", "a ba\nA")]
    [InlineData("C R'^a' zz ALL", "zz ba\nA", "a ba\nA")]
    [InlineData("C 'it''s' ok ALL", "ok", "it's")]
    [InlineData("C X'61' Q ALL", "Q bQ\nA", "a ba\nA")]
    public void Change(string cmd, string want, string from) => Assert.Equal(want, new Term(from).Cmd(cmd).Text);

    [Fact]
    public void FindWalksHitsWrapsAndRchangeChangesTheHit()
    {
        var t = new Term("cat cat\ndog\ncat").Cmd("F cat");
        Assert.Equal((5, 8), (t.S.Row, t.S.Col)); Assert.Contains("found", t.Screen);
        t.Key(Aid.PF5); Assert.Equal((5, 12), (t.S.Row, t.S.Col));
        t.Key(Aid.PF5); Assert.Equal((7, 8), (t.S.Row, t.S.Col));
        t.Key(Aid.PF5); Assert.Contains("Bottom of data reached", t.Screen);
        t.Key(Aid.PF5); Assert.Equal((5, 8), (t.S.Row, t.S.Col));
        t.Cmd("C cat ox"); Assert.Equal("ox cat\ndog\ncat", t.Text);
        t.Key(Aid.PF5); t.Key(Aid.PF6); Assert.Equal("ox ox\ndog\ncat", t.Text);
        Assert.Contains("No CHARS 'zebra' found", t.Cmd("F zebra").Screen);
    }

    [Fact]
    public void ExcludeFindDeleteFlow()
    {
        var t = new Term("a1\nb\na2\nc\nd").Cmd("X ALL");
        Assert.Contains("5 Line(s) not Displayed", t.Screen);
        t.Cmd("F a ALL"); Assert.Contains("a2", t.Screen); Assert.Contains("2 Line(s) not Displayed", t.Screen);
        t.Cmd("DELETE ALL X"); Assert.Equal("a1\na2", t.Text);
    }

    [Fact]
    public void DeletingAnExcludedGroupTakesAllOfIt()
    {
        var t = new Term("a\nb\nc\nd").Line(2, "x2").Enter();
        t.S.Row = 6; t.S.Col = 1; t.S.Type('d'); t.Enter();
        Assert.Equal("a\nd", t.Text);
    }

    [Fact]
    public void LabelsLimitCommands()
    {
        var t = new Term("a\na\na\na").Line(2, ".aa").Line(3, ".bb").Enter().Cmd("C a z ALL .aa .bb");
        Assert.Equal("a\nz\nz\na", t.Text);
        Assert.Contains("Label .QQ not found", t.Cmd("L .qq").Screen);
    }

    [Fact] public void SortColumnsDescending() => Assert.Equal("a3\nb2\nc1", new Term("c1\na3\nb2").Cmd("SORT 2 2 D").Text);
    [Fact] public void DataShiftNeverLosesText() { var t = new Term(" abc").Line(1, "<4").Enter(); Assert.Equal("abc", t.Text); Assert.Contains("==ERR>", t.Screen); }
    [Fact] public void Flow() => Assert.Equal("aa bb cc\ndd ee\n\nx", new Term("aa bb\ncc dd\nee\n\nx").Line(1, "tf9").Enter().Text);

    [Fact]
    public void SplitAtCursor()
    {
        var t = new Term("  hello world").Line(1, "ts"); t.S.Row = 5; t.S.Col = 8 + 7; t.Enter();
        Assert.Equal("  hello\n  world", t.Text);
    }

    [Fact]
    public void CutPasteBetweenFiles()
    {
        var t = new Term("a\nb\nc").Line(1, "mm").Line(2, "mm").Cmd("CUT");
        Assert.Equal("c", t.Text);
        t.Line(1, "a").Cmd("PASTE"); Assert.Equal("c\na\nb", t.Text);
    }

    [Theory]
    [InlineData("a\r\nb\r\n")] [InlineData("a\nb")] [InlineData("a\r\nb\nc\r\n")] [InlineData("æøå\n")] [InlineData("\uFEFFx\n")] [InlineData("\n\n")]
    public void UntouchedPartsRoundTrip(string content)
    {
        var bytes = Encoding.UTF8.GetBytes(content);
        var (lines, fmt) = FileFormat.Parse(bytes); fmt.Encode(lines, out var back);
        Assert.Equal(bytes, back);
        var latin = new byte[] { 0xE6, 0xF8, 0xE5, 10 };
        (lines, fmt) = FileFormat.Parse(latin); Assert.Equal("æøå", lines[0].Text); fmt.Encode(lines, out back); Assert.Equal(latin, back);
    }

    static string Temp(string? text = null)
    {
        var p = Path.Combine(Directory.CreateTempSubdirectory("e3270").FullName, "t.txt");
        if (text is not null) File.WriteAllText(p, text);
        return p;
    }

    [Fact]
    public void NewFileTypeEndSaves()
    {
        var p = Temp(); var t = new Term("", p);
        t.S.TypeText("first"); t.Enter(); t.S.TypeText("second"); t.Key(Aid.PF3);
        Assert.Equal("first" + Environment.NewLine + "second" + Environment.NewLine, File.ReadAllText(p));
        Assert.Same(t.Host.Files, t.Host.Active);
    }

    [Fact]
    public void CancelNeedsConfirmingAndLeavesFileAlone()
    {
        var p = Temp("x\n"); var t = new Term("", p).Data(1, 0, "y").Cmd("CANCEL");
        Assert.Same(t.E, t.Host.Active);
        t.Enter(); Assert.NotSame(t.E, t.Host.Active); Assert.Equal("x\n", File.ReadAllText(p));
    }

    [Fact]
    public void SaveWarnsWhenFileChangedOnDisk()
    {
        var p = Temp("x\n"); var t = new Term("", p).Data(1, 0, "y");
        File.WriteAllText(p, "other\n"); File.SetLastWriteTimeUtc(p, DateTime.UtcNow.AddMinutes(5));
        t.Key(Aid.PF3); Assert.Contains("Changed on disk", t.Screen); Assert.Equal("other\n", File.ReadAllText(p));
        t.Enter(); Assert.Equal("y\n", File.ReadAllText(p));
    }

    [Fact]
    public void CreateWritesMarkedLines()
    {
        string Short(string path) => Path.GetRelativePath(Path.GetTempPath(), path);      // the command field holds 48 characters
        var p = Temp("x\n"); var q = p + ".2";
        var t = new Term("a\nb\nc").Line(1, "cc").Line(2, "cc").Cmd("CREATE " + Short(q));
        Assert.Equal(["a", "b"], File.ReadAllLines(q)); Assert.Equal("a\nb\nc", t.Text);
        t.Line(3, "a").Cmd("COPY " + Short(p)); Assert.Equal("a\nb\nc\nx", t.Text);
    }

    [Fact]
    public void ScrollingPagesAndLimits()
    {
        var t = new Term(N(100)).Cmd("DOWN 10"); Assert.Contains("000010", t.S.RowText(4));
        t.Cmd("DOWN MAX"); Assert.Contains("Bottom of Data", t.Screen); Assert.Contains("line 100", t.Screen);
        t.Cmd("UP MAX"); Assert.Contains("Top of Data", t.S.RowText(4));
        t.Cmd("L 50"); Assert.Contains("000050", t.S.RowText(4));
        t.S.Row = 10; t.Key(Aid.PF8); Assert.Contains("000056", t.S.RowText(4));   // CSR
    }

    [Fact]
    public void PasteManyLinesAtCursor()
    {
        var t = new Term("abcd\nz"); t.S.Row = 5; t.S.Col = 10; t.E.PasteAtCursor(t.S, "1\r\n2\r\n3"); t.Host.Refresh();
        Assert.Equal("ab1\n2\n3cd\nz", t.Text); t.Cmd("UNDO"); Assert.Equal("abcd\nz", t.Text);
    }

    [Fact]
    public void InsertModeAndLockedKeyboard()
    {
        var t = new Term("abc"); t.S.InsertMode = true; t.Data(1, 1, "XY").Enter(); Assert.Equal("aXYbc", t.Text);
        t.S.Row = 0; t.S.Col = 0; t.S.Type('q'); Assert.StartsWith("X", t.S.Inhibit);
    }

    // ---- MASK ----

    static Term Masked(string text, string mask, bool xedit = false)
    {
        var t = new Term(text, null, xedit).Line(1, "mask").Enter();
        t.S.TypeText(mask); return t.Enter();
    }

    [Fact]
    public void MaskFillsNewLinesAndIsNotPartOfTheFile()
    {
        var t = Masked("a\nb", "//*");
        Assert.Contains("=MASK> //*", t.Screen); Assert.Equal("a\nb", t.Text); Assert.False(t.E.Dirty);
        t.Line(1, "i").Enter(); t.S.TypeText("one"); t.Enter(); t.S.TypeText("two"); t.Enter(); t.Enter();
        Assert.Equal("a\n//* one\n//* two\nb", t.Text);      // the unused third line is gone
    }

    [Fact]
    public void MaskSurvivesResetUntilTurnedOff()
    {
        var t = Masked("a", "      *                  *").Cmd("RESET");
        Assert.DoesNotContain("=MASK>", t.Screen);
        t.Line(1, "i").Enter(); t.S.TypeText("hi"); t.Enter(); t.Enter();
        Assert.Equal("a\n      * hi               *", t.Text);
        t.Cmd("MASK OFF").Line(1, "i").Enter(); t.S.TypeText("x"); t.Enter(); t.Enter();
        Assert.StartsWith("a\nx\n", t.Text);
    }

    [Fact]
    public void MaskLineIsShownOnceAndCanBeRetyped()
    {
        var t = Masked("a\nb", "one").Line(2, "mask").Enter();
        Assert.Single(t.E.Lines, l => l.Kind == LineKind.Mask); Assert.Contains("=MASK> one", t.Screen);
        t.S.EraseEof(); t.Enter();
        t.Line(1, "i").Enter(); t.S.TypeText("x"); t.Enter(); t.Enter(); Assert.Equal("a\nx\nb", t.Text);
    }

    [Fact]
    public void MaskWorksInXedit()
    {
        var t = Masked("a\nb", "--", true).Cmd(":1").Cmd("add");
        t.S.TypeText("new"); t.Enter(); t.Enter(); Assert.Equal("a\n-- new\nb", t.Text);
    }

    [Fact]
    public void JoinOnTheMaskLineLosesNothing()
    {
        var t = Masked("a\nb", "--", true);
        var row = Enumerable.Range(0, t.S.Rows).First(r => t.S.RowText(r).Contains("=MASK")); t.S.Row = row; t.S.Col = 20;
        t.Key(Aid.PF11); Assert.Equal("a\nb", t.Text);
    }

    // ---- TABS ----

    static Term At(Term t, int line, int col) => t.Data(line, col, "");

    [Fact]
    public void TabKeyFollowsTheStopsThenLeavesTheLine()
    {
        var t = At(new Term("a\nb").Cmd("TABS 8 12"), 1, 0);
        t.S.Tab(); Assert.Equal(8 + 7, t.S.Col); t.S.Tab(); Assert.Equal(8 + 11, t.S.Col);
        t.S.BackTab(); Assert.Equal(8 + 7, t.S.Col); t.S.BackTab(); Assert.Equal(8, t.S.Col);
        t.S.Tab(); t.S.Tab(); int row = t.S.Row; t.S.Tab(); Assert.Equal((row + 1, 1), (t.S.Row, t.S.Col));
        At(t.Cmd("TABS OFF"), 1, 0).S.Tab(); Assert.Equal(1, t.S.Col);
    }

    [Fact]
    public void TabsLineIsTypedOverAndIsNotPartOfTheFile()
    {
        var t = new Term("a\nb").Line(1, "tabs").Enter(); t.S.TypeText("  -  *"); t.Enter();
        Assert.Contains("=TABS>   -  *", t.Screen); Assert.Equal("a\nb", t.Text); Assert.False(t.E.Dirty);
        At(t, 1, 0).S.Tab(); Assert.Equal(8 + 2, t.S.Col); t.S.Tab(); Assert.Equal(8 + 6, t.S.Col);      // - stops here, * one further
        t.Cmd("RESET"); Assert.DoesNotContain("=TABS>", t.Screen);
        At(t, 1, 0).S.Tab(); Assert.Equal(8 + 2, t.S.Col);
    }

    [Fact] public void TabStopsFollowSidewaysScrolling() { var t = At(new Term(new string('x', 200)).Cmd("TABS 8 50").Cmd("RIGHT 40"), 1, 0); t.S.Tab(); Assert.Equal(8 + 9, t.S.Col); }

    /// <summary>Opens a file holding the text, runs the steps, saves, and returns what is on disk.</summary>
    static string OnDisk(string text, Action<Term> steps)
    {
        var p = Temp(text); var t = new Term("", p); steps(t); t.Cmd("SAVE"); return File.ReadAllText(p);
    }
    const string OnTab = "TABS ON X'09'";

    [Fact]
    public void TabCharactersLineUpAndAreSavedUnchanged()
    {
        string raw = "a\tb\n\t\tc\n    \td\n        e\n \t \tf\t\n";
        var t = new Term("", Temp(raw)).Cmd(OnTab);
        Assert.Equal("a       b", t.E.Data.First().Text); Assert.False(t.E.Dirty);
        Assert.Equal(raw, OnDisk(raw, x => x.Cmd(OnTab)));
        Assert.Equal(raw, OnDisk(raw, x => x.Cmd(OnTab).Cmd("TABS 4").Cmd("TABS 3 9")));
        Assert.Equal(raw.TrimEnd('\n'), t.Cmd("TABS OFF").Text);
    }

    [Theory]
    [InlineData("a\tb\n", "z\tb\n", 0)] [InlineData("\ta\tb\n", "\tz\tb\n", 8)] [InlineData("        a\n", "        z\n", 8)] [InlineData("a\tb\tc\n", "a  z\tb\tc\n", 3)]
    public void EditedLinesKeepTheirOtherTabs(string raw, string want, int col)
    {
        // the last case types into the blanks a tab made: what is left of them is a tab again
        Assert.Equal(want, OnDisk(raw, t => t.Cmd(OnTab).Data(1, col, "z").Enter()));
    }

    [Fact] public void NewLinesAreIndentedWithTabs() => Assert.Equal("\ta\n\t\tnew x\n", OnDisk("\ta\n", t => { t.Cmd(OnTab).Line(1, "i").Enter(); t.S.Tab(); t.S.TypeText("new x"); t.Enter(); t.Enter(); }));

    [Fact]
    public void UndoAcrossSwitchingTabsKeepsTheTabs()
    {
        string raw = "\ta\n        b\n";
        Assert.Equal(raw, OnDisk(raw, t => t.Data(1, 3, "q").Enter().Cmd(OnTab).Cmd("UNDO")));
        Assert.Equal(raw, OnDisk(raw, t => t.Cmd(OnTab).Data(1, 9, "q").Enter().Cmd("TABS OFF").Cmd("UNDO")));
        Assert.Equal(raw, OnDisk(raw, t => t.Cmd(OnTab).Cmd("EXPAND").Cmd("UNDO")));
        Assert.Equal("        a\n        b\n", OnDisk(raw, t => t.Cmd(OnTab).Cmd("EXPAND")));
    }

    [Fact]
    public void CutAndPasteKeepTabs()
    {
        Assert.Equal("a\tb\na\tb\n", OnDisk("a\tb\n", t => t.Cmd(OnTab).Line(1, "c").Cmd("CUT").Line(1, "a").Cmd("PASTE")));
        Assert.Equal("a\tb\na\tb\n", OnDisk("a\tb\n", t => t.Cmd(OnTab).Line(1, "r").Enter()));
    }

    /// <summary>Whatever is typed over a tabbed file, the saved bytes must show exactly what was on the screen.</summary>
    [Fact]
    public void SavedTabsAlwaysShowWhatWasOnTheScreen()
    {
        for (int seed = 0; seed < 60; seed++)
        {
            var rnd = new Random(seed);
            string raw = string.Concat(Enumerable.Range(0, 8).Select(_ => string.Concat(Enumerable.Range(0, 12).Select(_ => "\t  ab"[rnd.Next(5)])).TrimEnd() + "x\n"));
            string set = new[] { "TABS 8", "TABS 4", "TABS 3 9 20" }[seed % 3], seen = "";
            string disk = OnDisk(raw, t =>
            {
                t.Cmd(set).Cmd(OnTab);
                for (int k = 0; k < 6; k++) { t.S.InsertMode = rnd.Next(2) == 0; t.Data(rnd.Next(1, 9), rnd.Next(30), new[] { "q", "  ", "zz " }[rnd.Next(3)]).Enter(); }
                t.S.InsertMode = false; seen = t.Text;
            });
            Assert.Equal(seen, new Term("", Temp(disk)).Cmd(set).Cmd(OnTab).Text);
        }
    }

    // ---- hidden groups and samples ----

    [Fact]
    public void OneHiddenGroupComesBackAlone()
    {
        var t = new Term("a\nb\nc\nd\ne").Line(1, "xx").Line(2, "xx").Enter().Line(4, "xx").Line(5, "xx").Enter();
        t.Line(4, "s").Enter();
        Assert.Equal([true, true, false, false, false], t.E.Data.Select(l => l.Excluded));
    }

    [Fact]
    public void SamplesAreCopiedOnceAndListed()
    {
        var h = new Host(Path.GetTempPath()) { SamplesParent = Directory.CreateTempSubdirectory("e3270").FullName };
        h.ShowSamples();
        var cobol = Path.Combine(h.Files.DirectoryPath, "SALESRPT.cbl");
        Assert.True(File.Exists(cobol)); Assert.True(File.Exists(Path.ChangeExtension(cobol, ".jcl")));
        File.WriteAllText(cobol, "mine"); h.ShowSamples(); Assert.Equal("mine", File.ReadAllText(cobol));
        Assert.Same(h.Files, h.Active);
    }

    [Fact]
    public void StartsOnTheSamplesUnlessAFolderOrFileIsNamed()
    {
        var parent = Directory.CreateTempSubdirectory("e3270").FullName;
        var h = new Host(Path.GetTempPath()) { SamplesParent = parent };
        h.Start([], false);
        Assert.Same(h.Files, h.Active);
        Assert.Equal(["SALESRPT.bal", "SALESRPT.c", "SALESRPT.cbl", "SALESRPT.jcl", "SALESRPT.rexx", "SalesReport.java"],
            Directory.GetFiles(h.Files.DirectoryPath).Select(f => Path.GetFileName(f)!).Order(StringComparer.Ordinal));
        Assert.Contains("SALESRPT.bal", string.Join("\n", Enumerable.Range(0, h.Screen.Rows).Select(h.Screen.RowText)));

        var other = Directory.CreateTempSubdirectory("e3270").FullName;
        h = new Host(Path.GetTempPath()) { SamplesParent = other };
        h.Start([parent], false);
        Assert.Equal(parent, h.Files.DirectoryPath);
        Assert.Empty(Directory.GetFileSystemEntries(other));

        h.Start([Path.Combine(parent, "Edit3270 samples", "SALESRPT.c")], false);
        Assert.IsType<EditorSession>(h.Active);
        Assert.Empty(Directory.GetFileSystemEntries(other));
    }

    [Fact]
    public void AssemblerIsColoredByColumnOfTheStatement()
    {
        var x = Highlighter.For("a.bal", "");
        Assert.Equal("BAL", x.Name);
        var s = "SAMEREG  MVC   LINE(L'SITEM),=C'A B'  IT'S MOVED";
        var h = x.Paint(s, false);
        Hue At(string part) => h[s.IndexOf(part, StringComparison.Ordinal)];
        Assert.Equal(default, At("SAMEREG")); Assert.Equal(Hue.Red, At("MVC")); Assert.Equal(default, At("SITEM"));
        Assert.Equal(Hue.White, At("B'")); Assert.Equal(Hue.Turquoise, At("IT'S")); Assert.Equal(Hue.Turquoise, At("MOVED"));
        Assert.All(x.Paint("* COMMENT 'X'", false), c => Assert.Equal(Hue.Turquoise, c));
    }

    [Fact]
    public void SamplesFitTheirColumns()
    {
        var dir = Path.Combine(AppContext.BaseDirectory, "samples");
        Assert.All(File.ReadAllLines(Path.Combine(dir, "SALESRPT.cbl")), l => Assert.True(l.Length <= 72, l));
        foreach (var f in new[] { "SALESRPT.jcl", "SALESRPT.bal", "SALESRPT.rexx" })
            Assert.All(File.ReadAllLines(Path.Combine(dir, f)), l => Assert.True(l.Length <= 71, l));
    }

    [Fact]
    public void SwitchingModelKeepsWhatIsTyped()
    {
        var t = new Term("aaa\nbbb").Data(2, 0, "ZZ");
        t.Host.SwitchModel("5");
        Assert.Equal((27, 132), (t.S.Rows, t.S.Cols));
        Assert.Equal("aaa\nZZb", t.Text); Assert.True(t.E.Dirty);
        t.Host.ShowFiles(); t.Host.SwitchModel("2");
        Assert.Equal((24, 80), (t.S.Rows, t.S.Cols)); Assert.Contains("Edit Entry Panel", t.Screen);
    }

    [Fact]
    public void SettingsAreRememberedOneByOne()
    {
        var path = Path.Combine(Directory.CreateTempSubdirectory("e3270").FullName, "new", "settings.json");
        Assert.Equal((Look.Color, "32x80"), (Settings.Load(path).Look, Settings.Load(path).Model));
        Settings.Update(path, s => s.Look = Look.Amber);
        Settings.Update(path, s => s.Model = "27x132");
        var saved = Settings.Load(path);
        Assert.Equal((Look.Amber, "27x132"), (saved.Look, saved.Model));
        Assert.Single(Directory.GetFiles(Path.GetDirectoryName(path)!));
        var h = new Host(Path.GetTempPath()); h.SetModel(saved.Model);
        Assert.Equal((27, 132), (h.Screen.Rows, h.Screen.Cols));

        foreach (var bad in new[] { "", "not json", "null", "{\"Look\":\"Pink\"}", "{\"Look\":77}" })
        {
            File.WriteAllText(path, bad);
            Assert.Equal(Look.Color, Settings.Load(path).Look);
        }
    }

    // ---- function keys ----

    [Fact]
    public void LineCommandOnAKeyWorksOnTheCursorLine()
    {
        var t = new Term("a\n  hello world\nb").Cmd("KEYS 12 :ts");
        Assert.Contains("F12=:TS", t.Screen);
        t.S.Row = 6; t.S.Col = 8 + 7; t.Key(Aid.PF12);
        Assert.Equal("a\n  hello\n  world\nb", t.Text);
        Assert.Equal((7, 10), (t.S.Row, t.S.Col));
        t.Host.Run("UNDO"); Assert.Equal("a\n  hello world\nb", t.Text);
    }

    [Fact]
    public void LineCommandKeyKeepsWhatWasTyped()
    {
        var t = new Term("one two\nb").Cmd("KEYS F12 :TS").Cmd("KEYS PF24 :D");
        t.S.Home(); t.S.TypeText("find x"); t.Data(1, 0, "ONE"); t.S.Col = 8 + 4; t.Key(Aid.PF12);
        Assert.Equal("ONE\ntwo\nb", t.Text); Assert.Contains("find x", t.S.RowText(3));
        t.S.Row = 6; t.Key(Aid.PF24); Assert.Equal("ONE\nb", t.Text);
    }

    [Fact]
    public void LineCommandKeyMarksBlocksAndRefusesOtherPlaces()
    {
        var t = new Term("a\nb\nc\nd").Cmd("KEYS 13 :DD").Cmd("KEYS 14 :TS");
        t.S.Row = 6; t.S.Col = 8; t.Key(Aid.PF13); Assert.Contains("Block command incomplete", t.Screen);
        t.S.Row = 7; t.Key(Aid.PF13); Assert.Equal("a\nd", t.Text);
        t.S.Home(); t.Key(Aid.PF14); Assert.Contains("Put the cursor on a line", t.Screen);
        t.S.Row = 5; t.S.Col = 1; t.Key(Aid.PF14); Assert.Contains("where the line should split", t.Screen);
        Assert.Equal("a\nd", t.Text);
        t.Host.ShowHelp(); t.Host.Refresh(); t.S.Row = 8; t.Key(Aid.PF14); Assert.Contains("Not allowed in VIEW", t.Screen);
    }

    [Fact]
    public void InsertKeyWorksOnTopOfData()
    {
        var t = new Term("a").Cmd("KEYS 13 :I"); t.S.Row = 4; t.S.Col = 8; t.Key(Aid.PF13);
        t.S.TypeText("new"); t.Enter(); Assert.Equal("new\na", t.Text);
    }

    [Fact]
    public void KeysAreAssignedAndReset()
    {
        var t = new Term("a\nb\nb").Cmd("KEYS 24"); Assert.Contains("PF24 is RETRIEVE", t.Screen);
        t.Cmd("KEYS 5 c 'a' 'Xy' ALL").Key(Aid.PF5); Assert.Equal("Xy\nb\nb", t.Text);
        t.Cmd("F b FIRST").Key(Aid.PF17); Assert.Equal((7, 8), (t.S.Row, t.S.Col));      // PF17 is still RFIND
        t.Cmd("KEYS 25 END"); Assert.Contains("Use PF1 to PF24", t.Screen);
        t.Cmd("KEYS 5 " + new string('x', 33)); Assert.Contains("32 characters", t.Screen);
        t.Cmd("KEYS 6 NOP").Cmd("KEYS RESET 5"); Assert.Equal(("RFIND", "NOP"), (t.Host.IspfKeys[5], t.Host.IspfKeys[6]));
        t.Cmd("KEYS RESET"); Assert.Equal("RCHANGE", t.Host.IspfKeys[6]);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void KeysPanelChangesTheKeysOfItsStyle(bool xedit)
    {
        var t = new Term("a b", null, xedit).Cmd("KEYS"); Assert.Contains("PF KEY ASSIGNMENTS - " + (xedit ? "XEDIT" : "ISPF"), t.Screen);
        void Put(int n, string c) { var f = t.S.Fields.First(f => f.Tag == n); t.S.Row = f.Row; t.S.Col = f.Col; t.S.EraseEof(); t.S.TypeText(c); }
        Put(24, ":ts"); Put(1, ""); t.Enter(); Assert.Contains("Saved", t.Screen);
        Put(2, "UNDO"); t.Key(Aid.PF12); Assert.Same(t.E, t.Host.Active);           // F12 cancels
        var (mine, other) = xedit ? (t.Host.XeditKeys, t.Host.IspfKeys) : (t.Host.IspfKeys, t.Host.XeditKeys);
        Assert.Equal((":TS", "HELP"), (mine[24], mine[1])); Assert.NotEqual("UNDO", mine[2]); Assert.False(other.IsOwn(24));
        t.Data(1, 0, "a"); t.S.Col = 10; t.Key(Aid.PF24); Assert.Equal("a\nb", t.Text);
    }

    [Fact]
    public void PfShiftIsForOneKeyOrLocked()
    {
        var t = new Term(N(9)); var h = t.Host;
        Assert.Equal((Aid.PF1, Aid.PF13), (h.PfKey(1, false), h.PfKey(1, true)));
        t.S.Home(); t.S.TypeText("abc"); h.SetPfShift(PfShift.Once);
        Assert.Contains("abc", t.S.RowText(3)); Assert.Contains("F24=Retrieve", t.Screen);      // nothing typed is lost
        int r = t.S.Rows - 1; Assert.Equal(Aid.PF20, h.HotspotAt(r, t.S.RowText(r).IndexOf("F20=") + 1).Key);
        t.Enter(); Assert.Equal(PfShift.Once, h.PfShift);
        h.Page(false); Assert.Equal(PfShift.Once, h.PfShift);
        t.Key(h.PfKey(7, false)); Assert.Equal(PfShift.Off, h.PfShift); Assert.Contains("F12=Retrieve", t.Screen);
        h.SetPfShift(PfShift.Lock); t.Key(h.PfKey(7, false)); Assert.Equal(PfShift.Lock, h.PfShift);
        Assert.Equal((Aid.PF24, Aid.PF12), (h.PfKey(12, false), h.PfKey(12, true)));
    }

    [Fact]
    public void KeyRowsFitAndAreClickable()
    {
        var t = new Term("a").Cmd("KEYS 5 C 'a b' 'c' ALL").Cmd("MODEL 2");
        int r = t.S.Rows - 2; string row = t.S.RowText(r);
        for (int n = 1; n <= 6; n++) Assert.Equal((Aid)n, t.Host.HotspotAt(r, row.IndexOf($"F{n}=")).Key);
        Assert.Equal(Aid.PF5, t.Host.HotspotAt(r, row.IndexOf("F5=") + 6).Key);
        var x = X("a").Cmd("KEYS 12 :TS"); string last = x.S.RowText(x.S.Rows - 1);
        Assert.Contains("12=:TS", last); Assert.Contains("X E D I T  1 File", last);
        x = X("a"); Assert.Contains("1=Help 2=Add 3=Quit 5=Find 6=Chg 7=Bk 8=Fw 11=Splt/Join", x.Screen);
        x.Host.SetPfShift(PfShift.Lock); Assert.Contains("13=Help", x.Screen); Assert.Contains("X E D I T  1 File", x.Screen);
    }

    [Fact]
    public void PageKeysAndXeditTargetsAreNotAffected()
    {
        var t = new Term(N(100)).Cmd("KEYS 8 END"); t.Host.Page(false); Assert.Same(t.E, t.Host.Active); Assert.DoesNotContain("000001", t.Screen);
        var x = X(N(100)).Cmd("KEYS 13 :20").Key(Aid.PF13); Assert.Contains("Line=20", x.Screen);
    }

    [Fact]
    public void AssignedKeysAreRemembered()
    {
        var path = Path.Combine(Directory.CreateTempSubdirectory("e3270").FullName, "settings.json");
        KeyMap Open() { var k = KeyMap.Ispf(); Settings.Connect(path, k, s => s.IspfKeys); return k; }
        var a = Open(); a.Set(12, ":TS"); a.Set(5, "SAVE"); a.Set(5, "");
        var b = Open(); Assert.Equal((":TS", false), (b[12], b.IsOwn(5))); Assert.Empty(Settings.Load(path).XeditKeys);
        File.WriteAllText(path, "{\"IspfKeys\":{\"99\":\"END\",\"3\":null,\"4\":\"SAVE\"},\"XeditKeys\":null}");
        b = Open(); Assert.Equal(("END", "SAVE"), (b[3], b[4]));
    }

    // ---- XEDIT ----

    static Term X(string s) => new(s, null, true);

    [Fact]
    public void XeditTargets()
    {
        var t = X(N(50)).Cmd(":20"); int mid = Enumerable.Range(0, t.S.Rows).First(r => t.S.RowText(r).Contains("|...+")) - 1;
        Assert.Contains("line 20", t.S.RowText(mid));
        t.Cmd("/line 3/"); Assert.Contains("line 30", t.S.RowText(mid));
        t.Cmd("-/line 1/"); Assert.Contains("line 19", t.S.RowText(mid));
        t.Cmd("n 5"); Assert.Contains("line 24", t.S.RowText(mid));
        t.Cmd("top"); Assert.Contains("Top of File", t.S.RowText(mid));
        t.Cmd("bot"); Assert.Contains("line 50", t.S.RowText(mid));
    }

    [Theory]
    [InlineData("C/a/z/", "za\naa\naa")]
    [InlineData("C/a/z/ 2 *", "zz\nzz\naa")]
    [InlineData("change /a/z/ * *", "zz\nzz\nzz")]
    [InlineData("del 2", "aa")]
    [InlineData("i new text", "aa\nnew text\naa\naa")]
    [InlineData("dup 2", "aa\naa\naa\naa\naa")]
    [InlineData("r zz", "zz\naa\naa")]
    [InlineData("upp *", "AA\nAA\nAA")]
    public void XeditCommands(string cmd, string want) => Assert.Equal(want, X("aa\naa\naa").Cmd(cmd).Text);

    [Fact] public void XeditPrefix() => Assert.Equal("b\nc\na", X("a\nb\nc").Line(1, "m").Line(3, "f").Enter().Text);
    [Fact] public void XeditPrefixDup() => Assert.Equal("a\na\na\nb", X("a\nb").Line(1, "\"2").Enter().Text);
    [Fact] public void XeditAll() { var t = X("ax\nb\nax\nc").Cmd("ALL /x/"); Assert.Contains("1 line(s) not displayed", t.Screen); t.Cmd("ALL"); Assert.DoesNotContain("not displayed", t.Screen); }
    [Fact] public void XeditQuitRefusesWhenChanged() { var t = X("a").Cmd("r b").Cmd("quit"); Assert.Contains("type QQUIT", t.Screen); Assert.NotSame(t.E, t.Cmd("qq").Host.Active); }
    [Fact] public void SplitJoinToggles() { var t = X("one two"); t.Data(1, 3, ""); t.Key(Aid.PF11); Assert.Equal("one\ntwo", t.Text); }

    // ---- robustness ----

    [Fact]
    public void RandomUseNeverCrashesAndUndoReturnsToStart()
    {
        string[] prim = ["", "F e", "RFIND", "C e E ALL", "C line L", "EXCLUDE 3 ALL", "RESET", "SORT", "DOWN 5", "UP MAX", "DOWN MAX", "FLIP", "UNDO", "REDO", "COLS", "MASK", "MASK OFF", "TABS", "TABS 4", "TABS 3 9", "TABS ON X'09'", "TABS OFF", "C n X'09' ALL", "EXPAND", "XEDIT", "ISPF", "CUT", "PASTE", "L 5", "BOUNDS 2 6", "BOUNDS", "PROFILE", "MODEL 2", "MODEL 5", "LEFT", "RIGHT", "?", "=", "n 3", "del 2", "i foo", "C/l/x/ * *", "ALL /1/", "ALL", "top", "zz", "'", "F", "DELETE ALL X", "F R'(' ALL"];
        string[] pre = ["d", "dd", "i", "i3", "c", "cc", "m", "mm", "a", "b", "r2", "x", "xx", "s", "f1", "l2", "ts", "tf20", ">", "<<", "o", "oo", "cols", ".a", "/", "mask", "tabs", "9d", "\"\"", "d*", "((", "p", "?"];
        for (int seed = 0; seed < 150; seed++)
        {
            var rnd = new Random(seed); var t = new Term(N(rnd.Next(0, 60))); string start = t.Text;
            string[] onKeys = [":TS", ":I", ":DD", ":M", ":A"];
            for (int k = 0; k < onKeys.Length; k++) { t.Host.IspfKeys.Set(13 + k, onKeys[k]); t.Host.XeditKeys.Set(13 + k, onKeys[k]); }
            for (int k = 0; k < 80; k++)
            {
                for (int j = rnd.Next(4); j > 0; j--)
                {
                    var fields = t.S.Fields.Where(f => f.Kind is FieldKind.Prefix or FieldKind.Data).ToList();
                    if (fields.Count == 0) break;
                    var f = fields[rnd.Next(fields.Count)]; t.S.Row = f.Row; t.S.Col = f.Col + (f.Kind == FieldKind.Data ? rnd.Next(f.Length) : 0);
                    t.S.InsertMode = rnd.Next(4) == 0;
                    if (rnd.Next(6) == 0) t.S.EraseEof(); else t.S.TypeText(f.Kind == FieldKind.Prefix ? pre[rnd.Next(pre.Length)] : "typed");
                }
                if (rnd.Next(4) == 0) t.Key((Aid)new[] { 5, 6, 7, 8, 10, 11, 12, 13, 14, 15, 16, 17 }[rnd.Next(12)]); else t.Cmd(prim[rnd.Next(prim.Length)]);
                if (t.Host.Active == t.Host.Files) t.Key(Aid.PF9);      // XEDIT alone steps round the ring
                Assert.Same(t.E, t.Host.Active);
            }
            t.Cmd("ISPF"); t.Cmd("RESET ALL");
            for (int k = 0; k < 300 && t.E.Dirty; k++) t.Host.Run("UNDO");
            Assert.True(start == t.Text, $"seed {seed} dirty={t.E.Dirty} msg={t.S.RowText(2)}\n{t.Screen}");
        }
    }
}
