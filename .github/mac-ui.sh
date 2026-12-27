#!/bin/bash
mkdir -p shots; sw_vers; pkill -x Edit3270; sleep 1
brew install cliclick >/dev/null 2>&1; which cliclick
APP="$RUNNER_TEMP/app/Edit 3270.app"; plutil -p "$APP/Contents/Info.plist"
size(){ G=$(osascript -e 'tell application "System Events" to tell process "Edit3270" to get {position, size} of window 1' 2>&1); IFS=', ' read X Y W H <<<"$G"; }
shot(){ sleep 1; screencapture -x shots/$1.png; size; echo "$1: $G"; }
at(){ cliclick m:$((X+$1)),$((Y+$2)) w:200 c:$((X+$1)),$((Y+$2)); }
key(){ osascript -e "tell application \"System Events\" to key code $1 $2"; }
open "$APP"; sleep 6; shot 01start
at 500 400; key 122; shot 02F1; key 99; shot 03F3
size; at 469 20; shot 04model5; size; at 411 20; shot 05model3
size; cliclick dd:$((X+650)),$((Y+20)) w:100 dm:$((X+680)),$((Y+40)) w:100 dm:$((X+710)),$((Y+60)) w:100 du:$((X+710)),$((Y+60)); shot 06dragged
size; cliclick dc:$((X+650)),$((Y+20)); shot 07doubleclick; size; cliclick dc:$((X+650)),$((Y+20)); shot 08again
osascript -e 'tell application "System Events" to tell process "Edit3270" to get name of menu items of menu 1 of menu bar item 2 of menu bar 1'
osascript -e 'tell application "System Events" to tell process "Edit3270" to get name of menu bar items of menu bar 1'
osascript -e 'tell application "System Events" to tell process "Edit3270" to click menu item 1 of menu 1 of menu bar item 2 of menu bar 1'; shot 09about; key 53
size; at 400 400; key 34 'using command down'; shot 10insert; key 34 'using command down'
osascript -e 'tell application "System Events" to tell process "Edit3270" to set value of attribute "AXFullScreen" of window 1 to true'; sleep 2; shot 11fullscreen
osascript -e 'tell application "System Events" to tell process "Edit3270" to set value of attribute "AXFullScreen" of window 1 to false'; sleep 2; shot 12back
key 12 'using command down'; sleep 3; pgrep -x Edit3270 && echo STILL RUNNING || echo quit
D=~/Documents/Edit3270\ samples; ls -l "$D"; cat ~/Library/Application\ Support/Edit3270/settings.json
"$APP/Contents/MacOS/Edit3270" "$D/SALESRPT.cbl" >app.log 2>&1 & sleep 5
size; at 200 200; osascript -e 'tell application "System Events" to keystroke "zz"'; shot 13typed; key 12 'using command down'; shot 14unsaved; pgrep -x Edit3270 && echo kept open
size; at 14 20; sleep 2; pgrep -x Edit3270 && echo STILL RUNNING || echo closed; cat app.log
ls ~/Library/Logs/DiagnosticReports 2>/dev/null; exit 0
