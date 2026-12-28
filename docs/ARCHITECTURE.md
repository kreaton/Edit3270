# How Edit 3270 is built

This describes the design, the components and every class. For what the app does and how to install it, see the [README](../README.md). For how to use it, see the [HOWTO guide](../HOWTO.md).

## Design in short

Edit 3270 is a single [Avalonia](https://avaloniaui.net/) program on .NET 10, the same code for Windows, Mac and Linux. [Velopack](https://velopack.io/) installs and updates it. There is no database, service or network traffic, apart from the update check on GitHub.

The ideas behind it:

- **It works like a real terminal and host.** Typing only changes the screen buffer (`Screen`). Nothing happens to the file until Enter or a function key sends the screen to the "host", which reads the fields that were changed, does the work and writes a new screen.
- **The editor knows nothing about windows.** Everything in `Core` works on a grid of characters. The tests therefore drive the whole editor through its screen, like a terminal user, without opening a window.
- **ISPF and XEDIT are two faces of one editor.** `EditorSession` holds the file, and both styles share the line commands and most other commands. They differ in the frame, the function keys and the commands of their own.
- **Lines never change; they are replaced.** `Line` is an immutable record, so an undo step is only a copy of the list, and shares the lines that stayed the same.
- **A file keeps its form.** Encoding, byte order mark, line endings and tab characters are saved as they were read.
- **The user interface is written in C#, without XAML.** There is one control that draws the terminal, a title bar and an About box.

## Components

```mermaid
flowchart TD
    Program["Program<br/>start and exit"] --> Updater
    Program --> App
    App --> MainWindow
    MainWindow --> Settings
    MainWindow --> HeaderBar
    MainWindow --> TerminalView
    MainWindow --> AboutWindow
    AboutWindow --> Updater
    AboutWindow --> BuildInfo
    MainWindow --> Host
    HeaderBar --> Host
    TerminalView --> Host
    subgraph Core
        Host --> Screen
        Host --> FileListPanel
        Host --> EditorSession
        FileListPanel --> Screen
        EditorSession --> Screen
        EditorSession --> FileFormat
        EditorSession --> Highlighter
        EditorSession --> FindSpec
        EditorSession --> HelpText
        FileFormat --> Line
    end
```

The two panels, `FileListPanel` and `EditorSession`, also call back to `Host`, to open, close and switch files.

| Folder | Holds | May use |
|---|---|---|
| `Edit3270/Core` | The editor: screen, files, commands and help | Nothing else in the app, except `BuildInfo` for the version in the help text |
| `Edit3270` | Start-up, the window, settings and updates | Everything |
| `Edit3270.Tests` | The tests | Everything |
| `samples` | The sample files, installed with the app | |

## How it works

### Start and exit

1. `Program.Main` lets Velopack handle its install and update steps. This must come first, and may end the process.
2. If the app was started in its install folder, or in the root folder of a Mac, it moves to the user's own folder.
3. The command line is read, and `Updater` starts looking for a newer version in the background.
4. `App` opens `MainWindow`, which loads the settings and creates the `Host`.
5. `Host.Start` opens the files that were named, or lists the folder. With neither, it copies the samples to Documents and lists them.
6. When the app has closed, `Updater` installs a version that was downloaded.

Closing the window with unsaved changes shows a warning first. Closing it again discards them.

### From key to screen

`TerminalView` turns keys into two kinds of action:

- **Local**: typing, the arrow keys, Tab, Delete and so on. They only change `Screen`, which marks the field as modified and each typed character as touched.
- **To the host**: Enter and PF1 to PF24, sent as an `Aid` to `Host.Send`. The active panel processes the screen, then `Host.Refresh` clears it and has the panel draw it again.

F1 to F12 become PF13 to PF24 with the Shift key or with `Host.PfShift`, which `Host.PfKey` combines. `PfShift.Once` ends at the next function key.

Shortcuts such as Ctrl+S, and clicks on the menu words, go through `Host.Run`. It runs a command as if it was typed, and keeps what is on the screen.

`EditorSession.Process` handles one Enter or function key, in this order:

1. Take a snapshot for undo, and note where the cursor is.
2. Find the command: what was typed after Enter, or else what the function key stands for in the `KeyMap` of the style.
3. `Commit` moves everything that was typed from the screen into the lines. A function key with a line command, such as `:TS`, then puts it on the line with the cursor.
4. `LineCommands` runs the line commands. A wrong one stays on the screen and stops the primary command. One that waits for its partner stays too, but only holds back commands such as `CUT`, `PASTE` and `END`.
5. `Execute` runs the primary command, in ISPF or XEDIT style.
6. If the file was changed, the snapshot becomes an undo step.

Any code in between can throw a `CommandError`. Its text is shown as the message on the screen.

### The screen

`Screen` is a grid of `Cell`s with a list of `Field`s on top of it. A cell that belongs to no field is protected, and typing there locks the keyboard with `X <-o->`, as on a 3270.

An empty position is a *null*, not a blank. Nulls give way when text is inserted, and those at the end of a field are left out when it is read. In the line number area only the touched characters count, so `d5` typed over `000100` is `D5`.

Every field has a tag, which for the editor is the index of the line it shows. That is how `Commit` finds its way back to the file.

### Which lines are shown

The list of lines also holds rows that aren't part of the file: new empty lines, `=COLS>`, `=MASK>`, `=TABS>` and `=NOTE=`. `LineKind` tells them apart, and only `Data` lines are saved.

`_top` is the position in that list. It is the first row in ISPF style, and the current line in the middle of the screen in XEDIT style. `RowMap` works out from it what each screen row shows. A group of excluded lines takes one row.

### Line commands

Each command is first read into an `Op`, with the ids of its first and last line. Ids are used because positions move while commands run. Block commands such as `DD` are paired, and an unpaired one is kept until its partner is entered, also across screens.

A copy or move needs a source (`C`, `M`) and a destination (`A`, `B`, `O`). With only one of them, `CUT`, `CREATE` or `PASTE` on the command line can be the other half.

### Files

`FileFormat` recognises UTF-8 and UTF-16 by their byte order mark. Without one, a file is read as UTF-8, or as Latin-1 if it isn't valid UTF-8. A Latin-1 file is saved as UTF-8 once it has a character that Latin-1 lacks, and the user is told.

The most common line ending is the file's own. A line with another ending remembers it, and so does a file without an ending on its last line.

With `TABS ON X'09'` the lines hold blanks where the file has tabs, and each remembers its original text. A line that wasn't changed is saved exactly as it was. `Stored` puts the tabs back into the changed ones.

If the file was changed on disk since it was read, `SAVE` has to be repeated to overwrite it.

### Undo

Undo keeps up to 200 snapshots per file. Each has the list of lines and a state number. The file counts as changed when its state number differs from the one that was saved, so undoing back to the saved version makes it unchanged again.

### Drawing

`TerminalView` draws the grid with the IBM 3270 font, in runs of cells that look the same. It chooses the largest text size at which the screen fits, so the text scales with the window. The colors are only chosen here: `Core` uses the eight 3270 colors (`Hue`), and `Look` decides how they appear on a color, green or amber screen.

When the screen size changes, `MainWindow` resizes the window and keeps the text size, unless the monitor has no room for it.

`HeaderBar` replaces the system's title bar. Nothing on it takes the keyboard focus, so typing always goes to the terminal.

### Settings file

`settings.json` holds the colors, the screen size and the function keys the user assigned:

| System | Folder |
|---|---|
| Windows | `%APPDATA%\Edit3270` |
| Mac | `~/Library/Application Support/Edit3270` |
| Linux | `~/.config/Edit3270` |

A save is written in full to a new file, which then replaces the old one. It reads the file first and changes only what the user changed, because another open copy may have saved something else. An option on the command line counts for that run only. If the file can't be read, the defaults are used.

### Updates

Every push to `main` publishes a release, unless the commit message says `[skip ci]` (see [Releases](../README.md#releases)). The app downloads it in the background and installs it after closing.

Velopack's installer closes every running copy of the app without asking. Nothing is therefore installed while another copy is open: the last one to close does it, or else the next start.

## Classes

### Project root

| Class | Responsibility |
|---|---|
| `Program` | Entry point: Velopack, the starting folder, the command line, updates and the app |
| `App` | The Avalonia application: the theme, and the About menu of a Mac |
| `MainWindow` | Connects the host, the terminal and the title bar. Fits the window to the screen size, saves the settings and warns about unsaved changes |
| `TerminalView` | Draws the screen, and handles the keyboard, the mouse and the system clipboard |
| `HeaderBar` | The title bar: colors, screen sizes, the open file, About and the window buttons |
| `AboutWindow` | The version and links, with a check for updates |
| `Settings` | The settings file: loading and saving |
| `Updater` | The only place that checks for, downloads and installs updates |
| `BuildInfo` | The version, commit and build time, stamped in by `Directory.Build.props` |

### Core: screen and host

| Class | Responsibility |
|---|---|
| `Host` | Owns the screen and the ring of open files, and sends each key to the active panel. Also the screen sizes, the samples and the `CUT` clipboard |
| `IPanel` | What fills the screen: draws it and processes it. `FileListPanel`, `KeysPanel` and `EditorSession` |
| `FileListPanel` | The entry panel with the list of files |
| `KeysPanel` | The `KEYS` panel, where the user changes the function keys |
| `KeyMap` | What PF1 to PF24 do in one style: the built-in commands and the user's own |
| `Screen` | The 3270 display: the cells, the fields, the cursor and the local keys |
| `Field` | An area where the user can type, and whether it was modified |
| `Cell` | One character position: its character, color, and whether the user typed it |
| `Aid` | The keys that send the screen: Enter and PF1 to PF24 |
| `FieldKind`, `Hue`, `Look` | What a field is for, the eight 3270 colors, and a color, green or amber screen |

### Core: the editor

| Class | Responsibility |
|---|---|
| `EditorSession` | One open file, in five files, see below |
| `EditorSession.Snap` | An undo step: the lines and their state number |
| `EditorSession.RowInfo`, `EditorSession.RowKind` | What a screen row shows: a line, a group of excluded lines, or the top or bottom of the data |
| `EditorSession.Op` | A line command with its count and the lines it is for |
| `Line` | One line with its text, id, label, flag, waiting line command, and whether it is excluded |
| `LineKind` | A line of the file, or one of the rows that only the editor shows |
| `FileFormat` | Reads and writes text, and keeps the encoding and line endings |
| `FindSpec` | The operands of `FIND`, `CHANGE`, `EXCLUDE` and others, and the search within a line |
| `Token` | One word or quoted string of those operands |
| `Highlighter` | Chooses the language from the file name or first line, and colors a line |
| `HelpText` | The text of the help screen |
| `CommandError` | A mistake to show as a message |

| File | Part of `EditorSession` |
|---|---|
| `EditorSession.cs` | The state, the layout and drawing of the screen, `Process`, undo and pasting |
| `EditorSession.Commands.cs` | Primary commands: the ISPF ones, and those both styles share (`Common`) |
| `EditorSession.Line.cs` | Line commands |
| `EditorSession.Tabs.cs` | Tab stops and tab characters |
| `EditorSession.Xedit.cs` | The XEDIT frame and commands |

### Tests

| Class | Responsibility |
|---|---|
| `EditorTests` | All tests. Most type on the screen and check the resulting text or screen |
| `EditorTests.Term` | A small terminal user: types in lines and line numbers, and enters commands |

## Where to make common changes

New commands also belong in `HelpText` and the [HOWTO guide](../HOWTO.md).

| To add | Change |
|---|---|
| A command for both styles | `Common` in `EditorSession.Commands.cs`. For an abbreviation in XEDIT, also `XeditNames` |
| An ISPF command | `Execute` in `EditorSession.Commands.cs` |
| An XEDIT command | `XeditNames` and `ExecuteXedit` in `EditorSession.Xedit.cs` |
| A built-in function key | `KeyMap.Ispf` or `KeyMap.Xedit` |
| A line command | `Singles`, `Blocks` if it has a block form, and `Simple`, all in `EditorSession.Line.cs` |
| Highlighting for a language | `Highlighter.For` |
| A color scheme | `Look`, `ParseLook` in `EditorSession.Commands.cs`, `Brush` in `TerminalView`, a button in `HeaderBar` and an option in `Program` |
| A screen size with a number | `Host.SetModel` and a button in `HeaderBar` |
| A setting | A property with a default in `Settings`; `MainWindow` applies and saves it |
| A sample file | A file in `samples`. It is installed and listed without further changes |
