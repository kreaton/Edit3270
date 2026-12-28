namespace Edit3270.Core;

public static class HelpText
{
    public static string Text => Body + "\n\nABOUT\n  Edit 3270 " + BuildInfo.Display + "\n  " + BuildInfo.Copyright + ", MIT License. Made with Claude (Anthropic).\n  " + BuildInfo.RepoUrl;

    const string Body = """
HOW IT WORKS
  This behaves like a 3270 terminal: you type over the screen freely, and
  nothing reaches the file until you press Enter or a function key.
  Enter does not split a line. Use the TS line command for that.
  The message "X <-o->" at the bottom means that spot cannot be typed in.

KEYBOARD
  Enter             Send the screen
  Tab / Shift+Tab   Next / previous tab stop or field
  Shift+Enter       First field on the next line (New Line)
  Home / End        Command line / end of text in the field
  Insert            Insert mode on or off (^ shows in the status row)
  Ctrl+Delete       Erase to end of field
  Esc               Clear a locked keyboard
  F1-F12            As shown on screen, or click them. Page Up/Down = F7/F8
  Shift+F1-F12      PF13 to PF24
  Alt+K             The next function key is PF13 to PF24
  Ctrl+Alt+K        The same until you press it again (or use the title bar)
  Ctrl+S  Ctrl+Z  Ctrl+Y       Save, undo, redo
  Ctrl+C  Ctrl+V               Copy a mouse-dragged block, paste at cursor
  Ctrl+O                       Open a file with the system dialog

FUNCTION KEYS - ISPF and XEDIT style each have their own
  KEYS              Show the panel to change PF1 to PF24
  KEYS 12 :TS       PF12 splits the line at the cursor. With a colon in front
                    any line command works on the line with the cursor
  KEYS 13 SAVE      PF13 runs a command. NOP turns a key off
  KEYS RESET 12     Built-in command back on PF12. KEYS RESET for all keys

LINE COMMANDS - type over the line number, then press Enter
  I  I5             Insert lines. A used line gives you another one
  D  D5  DD..DD     Delete
  R  R5  RR..RR     Repeat
  C  CC..CC         Copy, with a destination:
  M  MM..MM         Move, with a destination:
     A  B  O  OO         after, before, overlay blanks
  X  X5  XX..XX     Exclude from view
  S  F2  L2         Show again: all / first 2 / last 2
  UC  LC  (UCC LCC) Upper case, lower case
  >4  <4  (>> <<)   Shift data, never losing text
  )4  (4  ()) (()   Shift columns, text can drop off the left
  TS                Split the line at the cursor
  TF  TF60          Reflow the paragraph (column 72, or 60)
  COLS              Column ruler        /  Make this the top line
  MASK              Show the mask: what new lines start with
  TABS              Show the tab stops: - stops here, * stops one further
  .ABC              Give the line a label

ISPF COMMANDS
  FIND str          F 'two words'  F abc ALL  F abc WORD  F abc 1 10
  CHANGE a b        C old new ALL  C 'x' '' ALL  C P'<' P'>' ALL
     options        NEXT PREV FIRST LAST ALL, CHARS WORD PREFIX SUFFIX,
                    X NX, columns, .label1 .label2
     string types   C'Exact Case'  X'0D'  P'###' picture  R'reg.*ex'
  RFIND  RCHANGE    Repeat (F5, F6)
  EXCLUDE str ALL   X ALL hides everything, then F str ALL shows the hits
  DELETE ALL X      Delete hidden lines. ALL NX deletes the visible ones
  FLIP              Swap hidden and visible
  RESET             Clear hidden lines, flags and pending commands
                    RESET LABEL clears labels
  MASK              Show the mask line and type over it. MASK OFF clears it
  TABS              Show the tabs line. TABS 4 stops every 4 columns,
                    TABS 8 12 40 at those columns. TABS OFF clears them
  TABS ON X'09'     Line up tab characters, and save them as tabs
  LOCATE 120        or LOCATE .ABC
  SORT 1 10 D       Columns, A or D, X or NX, labels
  CUT  PASTE        With C/CC or M/MM lines, and A or B
  COPY file         Bring in a file at A or B
  CREATE file       Write C/CC or M/MM lines to a new file
  REPLACE file      The same, overwriting
  SAVE [file]       SAVE with a name writes a copy
  END (F3)          Save and close
  CANCEL            Close without saving
  UNDO REDO PROFILE CAPS HILITE BOUNDS EXPAND PRESERVE COLS TOP BOTTOM
  EDIT file         Open another file. SWAP (F9) moves between them
  SAMPLES           List the samples: COBOL, JCL, BAL, REXX, C and Java
  XEDIT             Switch this file to XEDIT style

  Trailing blanks are dropped from lines you retype, unless PRESERVE ON.

XEDIT COMMANDS - they start at the current line, in the middle
  /str/  -/str/     Locate forward, back.   :20  +5  -5  *  also work
  CHANGE /a/b/      C/a/b/ * *  is the whole rest of the file
  ALL /str/         Show only matching lines. ALL alone shows everything
  UP n  NEXT n  TOP  BOTTOM  FORWARD  BACKWARD  LEFT n  RIGHT n
  INPUT text  ADD n  REPLACE text  DUPLICATE n  DELETE target
  UPPERCASE target  LOWERCASE target
  GET file          PUT target [file]    PUTD also deletes
  FILE  SAVE        Save and close, save
  QUIT  QQUIT       Close, close and lose changes
  SET NUMBER ON     SET SCALE OFF    ?  recalls    =  repeats
  ISPF              Switch this file to ISPF style
  In the prefix area: A or I add, D, " or R repeat, C, M, X, S, / current
     with F (following) and P (preceding) as destinations

DISPLAY
  MODEL 2           24 x 80      MODEL 3  32 x 80     MODEL 4  43 x 80
  MODEL 5           27 x 132     MODEL 50 160 for any other size
  COLOR GREEN       or AMBER, or COLOR
  PFSHOW OFF        Hide the function key rows
  The title bar has buttons for these, and (i) for the version and updates.
  Text size follows the window size.
""";
}
