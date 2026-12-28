# Edit 3270 HOWTO

Recipes for getting things done. F1 inside the editor has the short list of
every command; this guide shows how to combine them. To see the editor in action,
[watch the video](https://youtu.be/zDTk3EEen0I).

**Contents**

1. [The idea in one minute](#1-the-idea-in-one-minute)
2. [Open, save and close](#2-open-save-and-close)
3. [ISPF style or XEDIT style?](#3-ispf-style-or-xedit-style)
4. [Add, delete and repeat lines](#4-add-delete-and-repeat-lines)
5. [Copy and move lines](#5-copy-and-move-lines)
6. [Find text](#6-find-text)
7. [Change text](#7-change-text)
8. [Work on only some of the lines](#8-work-on-only-some-of-the-lines)
9. [Columns, sorting and indenting](#9-columns-sorting-and-indenting)
10. [Split, join and reflow](#10-split-join-and-reflow)
11. [Move around](#11-move-around)
12. [Tabs](#12-tabs)
13. [Encodings and line endings](#13-encodings-and-line-endings)
14. [XEDIT recipes](#14-xedit-recipes)
15. [When something goes wrong](#15-when-something-goes-wrong)
16. [Practise on the samples](#16-practise-on-the-samples)
17. [Change the function keys](#17-change-the-function-keys)

Commands are shown in capitals, but you can type them in any case.

---

## 1. The idea in one minute

It works like a 3270 terminal, not like Notepad. You type anywhere on the
screen, and **nothing happens until you press Enter or a function key**.

There are three places to type:

    Command ===> find total          <- 1. commands about the whole file
    000001 first line of text
    d00002 second line               <- 2. line commands, typed over the number
    000003 third line, corrected     <- 3. the text itself

You can do all three before pressing Enter. The text is stored first, then the
line commands run, then the command line.

| To do this | Press |
|---|---|
| Send the screen | Enter |
| Go to the command line | Home |
| Go to the next / previous field, or [tab stop](#12-tabs) | Tab / Shift+Tab |
| Go to the start of the next line | Shift+Enter |
| Insert characters instead of typing over | Insert (`^` shows at the bottom) |
| Erase the rest of the field | Ctrl+Delete |
| Undo / redo | Ctrl+Z / Ctrl+Y |

**On a Mac** you can use Cmd wherever this guide says Ctrl. Apple keyboards
usually need the Fn key held down for F1 to F12, unless you turn on "Use F1, F2,
etc. keys as standard function keys" in System Settings. If macOS itself uses a
key, such as F11, click its name on the bottom lines of the screen instead.
There is no Insert key, so use Cmd+I. On a laptop, Home is Fn+Left and Delete is
Fn+Delete.

Enter does not split a line. See [section 10](#10-split-join-and-reflow).

**Change the look of the screen** with the buttons on the title bar, or with a
command. What you have typed is kept.

| Title bar | Command | Screen |
|---|---|---|
| Color, Green, Amber | `COLOR`, `COLOR GREEN`, `COLOR AMBER` | The kind of terminal |
| Model 2, 3, 4 | `MODEL 2`, `3`, `4` | 24, 32 or 43 lines of 80 characters |
| Model 5 | `MODEL 5` | 27 lines of 132 characters |
| | `MODEL 50 160` | Any other size: here 50 lines of 160 characters |

There is no button for the last one. Type `MODEL`, the number of lines and the
number of characters on the command line, and press Enter. `MODEL 50x160` works
too. The smallest size is 24 by 80 and the largest 100 by 250. To go back, click a
model on the title bar, or type `MODEL 3` for the size the editor starts with the
first time.

Your choices are remembered. The window changes size to fit the new screen, with
the text as large as before, or as large as your monitor has room for. Drag the
edges to make the text larger or smaller. The **(i)** shows the version and checks for updates.

## 2. Open, save and close

**Open a file from the file list.** Type a letter in the `S` column next to the
name and press Enter:

| Letter | Opens the file |
|---|---|
| `S` (or `E` or `/`) | for editing, in the default style |
| `X` | for editing, in XEDIT style |
| `V` (or `B`) | read only |

Pressing Enter with the cursor on a row does the same as `S`. Any of the
letters on a directory opens that directory.

Careful: `X` on the *command line* of the file list means exit, as in ISPF.

**Create a new file.** Type a new name in the `File name` field. Type your
lines, pressing Enter after each one.

**Open a second file while editing.** `EDIT other.txt`, then F9 to move between
the open files. F2 goes back to the file list.

**Save and close**

| To do this | ISPF style | XEDIT style |
|---|---|---|
| Save and stay | `SAVE` or Ctrl+S | `SAVE` or Ctrl+S |
| Save and close | `END` or F3 | `FILE` |
| Close, only if nothing changed | | `QUIT` or F3 |
| Close and lose the changes | `CANCEL`, then Enter again | `QQUIT` |
| Write a copy under another name | `SAVE copy.txt` | `SAVE copy.txt` |

Note that **F3 saves in ISPF style but not in XEDIT style**. After
`SAVE copy.txt` you are still editing the original file.

## 3. ISPF style or XEDIT style?

Both edit the same file in the same way underneath: undo, encodings and line
endings are identical. What differs is the screen and the commands.

| | ISPF | XEDIT |
|---|---|---|
| Command line | at the top | at the bottom |
| Commands start from | the cursor, or the whole file with `ALL` | the *current line*, highlighted in the middle |
| Find | `FIND abc` | `/abc/` |
| Change everywhere | `CHANGE abc xyz ALL` | `TOP`, then `CHANGE /abc/xyz/ * *` |
| Upper/lower case in a change | ignored, unless you write `C'abc'` | always significant |
| Show only matching lines | `X ALL`, then `F abc ALL` | `ALL /abc/` |
| Line command for "after" / "before" | `A` / `B` | `F` / `P` |
| Line command to add lines | `I` | `A` or `I` |
| F2 | file list | add a line |
| F3 | save and close | close if unchanged |
| F10 / F11 | scroll left / right | scroll sideways / split or join |

**Switch the open file:** type `XEDIT` or `ISPF` on the command line. You can
switch back and forth at any time without losing anything.

**Change what `S` opens:** type `XEDIT` or `ISPF` on the command line of the
file list, or start the program with `--xedit`.

New to both? Choose ISPF. Sections 4 to 11 use ISPF style.

## 4. Add, delete and repeat lines

Type these over the line number and press Enter.

| To do this | Type |
|---|---|
| Add a line below | `i` |
| Add 5 lines below | `i5` |
| Add a line at the very top | `i` on the `Top of Data` line |
| Add a screenful of lines | `te` |
| Delete a line | `d` |
| Delete 5 lines | `d5` |
| Delete from here to the end | `d*` |
| Repeat a line | `r` |
| Repeat a line 5 times | `r5` |

After `i`, each line you fill in gives you another one. Press Enter on an empty
one to stop. Unused lines disappear.

**Work on a block.** Double the letter on the first and last lines:

    dd0001 first line to delete
    000002 ...
    dd0003 last line to delete

The two ends can be on different screens: type the first `dd`, scroll, then type
the second. The same goes for `cc`, `mm`, `rr`, `xx`, `uc`/`ucc`, `lc`/`lcc`.

**Start every new line with the same text.** This is what the *mask* is for:

1. Type `mask` over a line number and press Enter. A `=MASK>` line appears.
2. Type the text that new lines should start with, for example `//*` for JCL
   comments, and press Enter.
3. Add lines with `i` as usual. Each one already holds the mask text, and the
   cursor is placed after it.

The mask can have text further to the right too, such as the closing `*` of a
comment box. Fill in the middle, but do not type past it. A new line that you
leave as it is disappears, just like an empty one.

The `=MASK>` line is not part of the file. `RESET` takes it off the screen, but
**the mask stays in use** until you type `MASK OFF` or blank out the line. The
command `MASK` shows it again. Each open file has its own mask, and it is not
remembered after you close the file.

**Change case:** `uc` for upper case, `lc` for lower case, `ucc`..`ucc` and
`lcc`..`lcc` for blocks.

## 5. Copy and move lines

You always give two things: what (`c` copy or `m` move) and where (`a` after or
`b` before).

    c00001 copy me
    000002
    a00003 the copy goes after this line

| To do this | Type |
|---|---|
| Copy a block | `cc` and `cc`, then `a` or `b` at the destination |
| Move a block | `mm` and `mm`, then `a` or `b` |
| Copy to the top of the file | `a` on the `Top of Data` line |
| Put in 3 copies | `a3` |

"MOVE/COPY is pending" only means that one half is missing. Scroll to the
destination and type the other half, or type `RESET` to give up.

**Copy to another file**

1. Mark the lines with `c` or `cc`..`cc` (`m` / `mm` to remove them).
2. Type `CUT` on the command line and press Enter.
3. Go to the other file (F9, or `EDIT name`).
4. Type `a` or `b` on a line *and* `PASTE` on the command line, then Enter.

`CUT` with nothing marked copies the whole file. It also puts the lines on the
system clipboard. `PASTE` uses the editor's own clipboard, though; to bring in
text copied in another program, put the cursor in the text and press Ctrl+V.

**Bring in a whole file:** `a` on a line, and `COPY other.txt` on the command line.

**Write some lines to a new file:** mark them with `cc`..`cc` and type
`CREATE new.txt`. Use `REPLACE new.txt` if the file already exists.

**Combine two columns of text.** `o` (overlay) fills the blanks in one line with
the text of another. Put `c` on the line to copy and `o` on the line to fill.
Text that is already there is never overwritten.

## 6. Find text

| To do this | Type |
|---|---|
| Find the next one | `F total` |
| Find the next one again | F5 |
| Text with blanks | `F 'grand total'` |
| Text with an apostrophe | `F 'it''s'` or `F "it's"` |
| Exact upper/lower case | `F C'Total'` |
| Whole words only | `F cat WORD` |
| Words that start with it | `F cat PREFIX` |
| The first / last / previous one | `F total FIRST`, `LAST`, `PREV` |
| Count them | `F total ALL` |
| Only in columns 1 to 10 | `F total 1 10` |
| Only when it starts in column 1 | `F total 1` |
| A word that is also an option | `F 'all'` |

At the end of the file you see "Bottom of data reached". Press F5 again to
continue from the top.

**Patterns.** `P'...'` matches kinds of characters:

| | |
|---|---|
| `#` a digit | `-` anything but a digit |
| `@` a letter | `=` any character |
| `<` a lower-case letter | `>` an upper-case letter |
| `$` a special character | `^` anything but a blank |

So `F P'####-##-##'` finds dates such as 2026-12-26. It also finds 2026/12/26,
because `-` stands for any character that is not a digit.

**Regular expressions** use `R'...'`: `F R'^ +'` finds indented lines, and
`F R'ERR[0-9]+'` finds ERR followed by a number. They are
always case-sensitive. An expression that matches no characters, such as `R'$'`,
is never found, so you cannot search for empty lines.

**Characters you cannot type** use their hexadecimal code: `F X'09'` finds a tab.

## 7. Change text

| To do this | Type |
|---|---|
| Change the next one | `C old new` |
| Change all | `C old new ALL` |
| Delete a string everywhere | `C 'x' '' ALL` |
| Whole words only | `C cat dog ALL WORD` |
| Only in columns 10 to 20 | `C old new ALL 10 20` |
| Make everything upper case | `C P'<' P'>' ALL` |
| Remove trailing blanks | `C R' +$' '' ALL` |

**Check each one before changing it**

1. `C old new` changes the first one.
2. F5 goes to the next one.
3. F6 changes it, or F5 skips it.

Changed lines are marked `==CHG>`. `RESET` removes the marks, and Ctrl+Z undoes
the change.

In a regular expression change, the new text is used exactly as written. There
is no `$1` for the matched part.

## 8. Work on only some of the lines

*Excluding* a line hides it. It stays in the file.

**Show only the lines containing a string**

1. `X ALL` hides everything.
2. `F error ALL` brings back the lines that match.
3. `RESET` shows everything again.

You can repeat step 2 with other strings to add more lines.

**Delete the lines that contain a string**

1. `RESET`
2. `X debug ALL` hides them.
3. `DELETE ALL X` deletes the hidden lines.

**Keep only the lines that contain a string**

1. `X ALL`
2. `F error ALL`
3. `DELETE ALL X`

**Change only the visible lines:** add `NX`, as in `C old new ALL NX`. Use `X`
for only the hidden ones.

**Swap hidden and visible:** `FLIP`.

**Hide lines by hand:** `x`, `x5` or `xx`..`xx` over the line numbers. On a
"not Displayed" row, `s` shows them all, `f2` the first two and `l2` the last
two. A `d` on that row deletes *every* line it stands for.

**Get one hidden group back and leave the others hidden.** Say you have hidden
two blocks with `xx`..`xx`. Each is now a single row:

    000001 first line
    - - -  - - - - - - - - - - - - - - - -   12 Line(s) not Displayed
    000014 a line in between
    s - -  - - - - - - - - - - - - - - - -   30 Line(s) not Displayed
    000045 last line

Type `s` over the dashes at the left of the group you want, and press Enter.
Only that group comes back.

| Type on the row | Shows |
|---|---|
| `s` | the whole group |
| `f` or `f5` | its first line, or first 5 |
| `l` or `l5` | its last line, or last 5 |
| `s3` | the 3 least indented lines, often the headings |

`RESET` brings back *all* the groups. `F word` brings back the one hidden line it
finds, and leaves the rest of that group hidden. Two hidden groups with no
visible line between them become one group, so they come back together.

`s` and `l` work the same in XEDIT style. `f` does not: there it means
"following", the destination of a copy or move. Use `s` instead.

**Limit a command to part of the file.** Type a label over the first and last
line numbers, for instance `.a` and `.b`, and press Enter. Then:

    C old new ALL .a .b
    SORT .a .b
    DELETE .a .b
    CUT .a .b
    LOCATE .a

`RESET LABEL` removes the labels. `.ZFIRST` and `.ZLAST` always exist.

## 9. Columns, sorting and indenting

| To do this | Type |
|---|---|
| Show a ruler | `COLS` on the command line, or over a line number |
| Remove the ruler | `RESET` |
| Sort the file | `SORT` |
| Sort descending | `SORT D` |
| Sort by columns 10 to 15 | `SORT 10 15` |
| Keep finds and changes within columns 10 to 20 | `BOUNDS 10 20` |
| Remove that limit | `BOUNDS` |
| Indent a line by 4 | `>4` |
| Indent a block by 4 | `>>4` on the first line, `>>` on the last |
| Move back by 4 | `<4`, or `<<4` and `<<` |

Without a number, shifts move two columns. `<` stops at the first character and
marks the line `==ERR>` if it could not go all the way. `(` and `)` shift by
column instead, and `(` *will* cut off text at the left.

Sorting compares characters, not numbers: `a10` comes before `a9`. Upper case
comes before lower case.

## 10. Split, join and reflow

**Split a line:** type `ts` over the line number, move the cursor to where the
line should break, press Enter. To do it with one key, type `KEYS 12 :TS` once:
from then on, point at the place and press F12. See
[section 17](#17-change-the-function-keys).

**Reflow a paragraph:** `tf` on its first line wraps it at column 72. `tf60`
wraps at column 60. A blank line or a different indent ends the paragraph.

**Join lines:** use a large width, such as `tf200`. This joins the whole
paragraph. To join just two lines, switch to XEDIT style, put the cursor after
the end of the first and press F11.

## 11. Move around

| To do this | Press or type |
|---|---|
| Down / up a page | F8 / F7, or Page Down / Page Up |
| To the end / start of the file | `BOTTOM` / `TOP` |
| To line 120 | `L 120` |
| To a label | `L .a` |
| Down 50 lines | `50` on the command line, then F8 |
| Right / left | F11 / F10 |
| Make this the top line | `/` over the line number |

The `Scroll ===>` field decides how far F7 and F8 go. `CSR` scrolls the line with
the cursor to the edge of the screen; `PAGE`, `HALF` or a number are the others.

F12 brings back your previous commands, one at a time.

These are the built-in keys. You can [change them](#17-change-the-function-keys).
Page Up and Page Down always scroll.

## 12. Tabs

**Make the Tab key stop at columns.** Normally Tab moves to the next field. With
tab stops set, it first moves along the line from stop to stop, and leaves the
line after the last one. Shift+Tab goes back.

| To do this | Type |
|---|---|
| Stop every 4 columns (5, 9, 13...) | `TABS 4` |
| Stop at columns 8, 12 and 40 | `TABS 8 12 40` |
| Show the stops and type over them | `TABS`, or `tabs` over a line number |
| Take the `=TABS>` line off the screen | `RESET` (the stops stay) |
| Remove the stops | `TABS OFF` |

For COBOL, `TABS 8 12` is a good start. On the `=TABS>` line, `-` makes a stop in
its own column. `*` makes one in the column *after* it, as in ISPF.

The stops belong to the open file and are not remembered after you close it.

**Work on a file that has tab characters in it.** Such a file is shown with a `»`
for each tab, one column wide, so the text does not line up. Type:

    TABS ON X'09'

Now the tabs are shown as blanks up to the next stop (every 8 columns, unless you
have set other stops). You edit as usual, and the tabs are written back as tabs
when you save:

- **Lines you do not change** are saved exactly as they were.
- **Lines you change** keep each tab that still has blanks in front of its stop.
  If you insert text so that things move, the tabs in the moved part become
  blanks. What you see on the screen is always what the saved file shows.
- **New lines** are indented with tabs.

`TABS OFF` shows the `»` characters again. The file is the same either way.

| To do this | Type |
|---|---|
| Find a tab | `F X'09'` (after `TABS OFF`) |
| Turn all tabs into blanks for good | `EXPAND` after `TABS ON X'09'`, or `EXPAND 4` for every 4 columns |
| Turn 4 blanks into a tab | `C '    ' X'09' ALL` |
| Turn tabs into commas | `C X'09' ',' ALL` (after `TABS OFF`) |
| Put in one tab | type a character you do not use elsewhere, such as `~`, then `C '~' X'09' ALL` |

`EXPAND` changes the file. If it must keep its tabs, as a makefile must, use
`TABS ON X'09'` instead. The "4 blanks" recipe replaces *every* run of four
blanks, not only indents.

## 13. Encodings and line endings

The editor works out the encoding when it opens a file, and saves it the same way.

| File | Opened as | Saved as |
|---|---|---|
| Plain ASCII | UTF-8 (ASCII is part of it) | the same bytes |
| UTF-8, with or without a byte order mark | UTF-8 | unchanged, mark kept |
| UTF-16, with a byte order mark | UTF-16 | unchanged, mark kept |
| Anything that is not valid UTF-8 | Latin-1 (ISO-8859-1) | Latin-1 |
| New file | UTF-8 without a mark | |

To see the encoding, type `PROFILE`. It also shows the line endings. `RESET`
removes the lines again.

- **You cannot choose the encoding.** There is no command for it.
- **Latin-1 files turn into UTF-8** if you add a character Latin-1 does not have,
  such as `€`. The message is "Saved as UTF-8".
- **Windows-1252 files** are opened as Latin-1. Letters such as æ ø å are right,
  but `€`, curly quotes and long dashes show as `.`. They are saved correctly
  *unless* the file is turned into UTF-8 as above; then they are damaged.
- **Not supported:** EBCDIC, DOS code pages such as 850, UTF-32, and UTF-16
  without a byte order mark. They open, but as the wrong characters. Do not
  edit them.
- **Emoji** are kept, but show as two dots.
- **Line endings** (Windows CRLF or Unix LF) are kept line by line, even when a
  file mixes them. The old Mac CR alone is not recognised.

## 14. XEDIT recipes

Commands work **from the current line**, the highlighted one in the middle. So
first move to the right line, then give the command.

**Move the current line**

| To do this | Type |
|---|---|
| To the next line containing a string | `/abc/` |
| To the previous one | `-/abc/` |
| To line 20 | `:20` |
| Down 5 / up 5 | `+5` / `-5`, or `N 5` / `U 5` |
| To the top / bottom | `TOP` / `BOT` |

`L 20` moves *down* 20 lines here; it does not go to line 20 as in ISPF style.

**Change text.** The form is `C/old/new/ lines times`:

| To do this | Type |
|---|---|
| Once, in the current line | `C/old/new/` |
| Every time, in the current line | `C/old/new/ 1 *` |
| Once per line, to the end of the file | `C/old/new/ *` |
| Every time, to the end of the file | `C/old/new/ * *` |
| In the whole file | `TOP`, then `C/old/new/ * *` |

If the text contains a `/`, use another delimiter: `C,a/b,c/d,`.

**Lines**

| To do this | Type |
|---|---|
| Add one line with this text | `I some text` |
| Open 5 empty lines | `A 5` |
| Replace the current line | `R new text` |
| Repeat the current line 3 times | `DUP 3` |
| Delete 5 lines | `DEL 5` |
| Delete up to, not including, a string | `DEL /abc/` |
| Delete to the end of the file | `DEL *` |
| Show only matching lines | `ALL /abc/`, then `ALL` to show everything |
| Split or join at the cursor | F11 |

**Move lines with commands**

1. Go to the first line and type `PUTD 5`. This takes 5 lines out.
2. Go to the line they should follow and type `PASTE`.

`PUT 5` copies instead. `PUT 5 part.txt` writes to a new file, and
`GET part.txt` brings a file in after the current line.

**Move lines in the prefix area:** `m` on the line, and `f` (following) or `p`
(preceding) at the destination. `"` repeats a line, and `/` makes it the current
line.

`=` repeats the last command and `?` brings it back so you can edit it.

## 15. When something goes wrong

| You see | It means | Do this |
|---|---|---|
| `X <-o->` at the bottom | You typed where typing is not allowed | Esc, or move the cursor |
| `X o>` at the bottom | Insert mode, and the field is full | Press Insert to turn it off, or scroll right with F11 to add at the end of the line |
| `Block command incomplete` | Only one `dd`, `cc`... was found | Type the other one, or `RESET` |
| `MOVE/COPY is pending` | Source or destination is missing | Type the other one, or `RESET` |
| `Mark the place with A or B` | `PASTE` or `COPY` needs a place | Type `a` or `b` over a line number |
| `Copy or move line was deleted` | Another line command removed one end of it | Ctrl+Z, then do one at a time |
| `Invalid operand ... - use quotes` | The text has blanks in it | Put it in quotes |
| `Changed on disk - repeat SAVE` | Another program changed the file | Enter to overwrite, or `CANCEL` |
| `File has tabs - see TABS and EXPAND` | Only for your information | See [Tabs](#12-tabs) |
| Lines seem to be missing | They are hidden | `RESET` (ISPF) or `ALL` (XEDIT) |
| Changes stop at some column | `BOUNDS` is on | `BOUNDS` alone removes it |
| New lines already have text in them | A mask is in use | `MASK OFF` |
| A long file name does not fit | The ISPF command line holds 48 characters | Use a name relative to the open file's folder, or `MODEL 5` for a wider screen |
| What you type turns into capitals | `CAPS` is on | `CAPS OFF` |

Ctrl+Z goes back up to 200 steps, and `RESET` clears hidden lines, marks and
half-finished line commands. Between them they get you out of most trouble.

## 16. Practise on the samples

Start the editor without a file name and you are looking at the samples. Typing
`SAMPLES` on the command line brings you back to them from anywhere. To start in
another folder, name it: `Edit3270 C:\work`, or `Edit3270 .` for the current one.

They are copies in `Edit3270 samples` in your Documents folder, and yours to
spoil. Files you have changed are never overwritten, not even by an update.
Delete one, and you get a fresh copy the next time.

They all print the same report, sales with a total per region:

| File | Language | To run it |
|---|---|---|
| `SALESRPT.cbl` | COBOL | z/OS, with the job below |
| `SALESRPT.jcl` | JCL | Sorts the sales, then compiles and runs the COBOL program |
| `SALESRPT.bal` | Assembler (BAL) | z/OS: assemble, link and add a `SALESOUT` DD |
| `SALESRPT.rexx` | REXX | TSO/E, z/VM, ooRexx or Regina |
| `SALESRPT.c` | C | Any C compiler |
| `SalesReport.java` | Java | `java SalesReport.java`, version 16 or later |

**In SALESRPT.cbl**

| Try this | Type |
|---|---|
| See only the paragraph names | `X ALL`, then `F R'^ {7}[0-9]{4}-' ALL` |
| See every line that uses the total | `X ALL`, then `F WS-REGION-TOTAL ALL` |
| Rename a field everywhere | `C WS-AMOUNT WS-LINE-AMOUNT ALL WORD` |
| Remove the debug lines | `X DEBUG ALL`, then `DELETE ALL X` |
| Hide two divisions, then show one | `xx`..`xx` twice, then `s` on one of them |
| Move between the COBOL areas | `TABS 8 12`, then press Tab on a line |
| Check the columns | `COLS`. Code belongs in columns 8 to 72 |

Type `RESET` between the exercises.

**In the others**

| Try this | Type |
|---|---|
| Find a label in the BAL program, not its uses | `F PRINTAMT 1` |
| See only the BAL comment lines | `X ALL`, then `F '*' 1 ALL` |
| Add a line to the BAL sales table | `r` on a `DC` line, then type over the copy |
| Rename a REXX variable everywhere | `C region_total reg_total ALL WORD` |
| Indent a C or Java block by 4 | `))4` on its first and last line |

**In SALESRPT.jcl**

| Try this | Type |
|---|---|
| Add comment lines | `mask`, with `//*` on the mask line, then `i` below a line |
| Sort the sales by item | `.a` and `.b` on the first and last sales line, Enter, then `SORT 11 30 .a .b` |
| Repeat a line of sales 3 times | `r3` |
| Change the price of every hammer | `X ALL`, `F HAMMER ALL`, then `C 0001995 0002195 ALL NX` |
| Split a long line | `ts` over the number, cursor at the split, Enter |

## 17. Change the function keys

There are 24 function keys, PF1 to PF24, and you can give each one a command.

**Press PF13 to PF24** in one of these ways:

| To do this | Press |
|---|---|
| Use one of them | Shift+F1 to Shift+F12 |
| Use one of them without holding Shift | Alt+K, then F1 to F12 |
| Keep using them | Ctrl+Alt+K. Press it again to stop |
| The same with the mouse | The arrow button on the title bar: once for the next key, twice to lock, and again to stop |

The bottom of the screen shows the keys that F1 to F12 are now. While they are
locked to PF13 to PF24, Shift gives you PF1 to PF12.

**Change the keys:** type `KEYS` on the command line. Type over the commands,
then press F3 to save and go back. F12 goes back without saving. You can also change
one key from the command line:

| To do this | Type |
|---|---|
| Split the line at the cursor with F12 | `KEYS 12 :TS` |
| Insert a line below the cursor with F13 | `KEYS 13 :I` |
| Save with F14 | `KEYS 14 SAVE` |
| Turn F4 off | `KEYS 4 NOP` |
| See what F12 does | `KEYS 12` |
| Get the built-in F12 back | `KEYS RESET 12` |
| Get all the built-in keys back | `KEYS RESET` |

**The colon makes it a line command.** It works on the line with the cursor, as if
you had typed it over the line number. Any of them will do: `:D` deletes, `:R`
repeats, and `:CC` marks one end of a block.

- PF13 to PF24 start out the same as PF1 to PF12. If you put `:TS` on F12, Shift+F12
  still brings back commands.
- ISPF and XEDIT style have their own keys. `KEYS` changes those of the style you
  are in.
- The keys of the file list and the `KEYS` panel can't be changed.
- Your keys are remembered.
