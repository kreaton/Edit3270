#!/bin/bash
mkdir -p shots; pkill -x Edit3270; sleep 1
brew install cliclick >/dev/null 2>&1
APP="$RUNNER_TEMP/app/Edit 3270.app"; D=~/Documents/Edit3270\ samples
size(){ G=$(osascript -e 'tell application "System Events" to tell process "Edit3270" to get {position, size} of window 1' 2>&1); IFS=', ' read X Y W H <<<"$G"; }
shot(){ sleep 3; screencapture -x shots/$1.png; size; echo "$1: $G"; }
at(){ size; cliclick m:$((X+$1)),$((Y+$2)) w:200 c:$((X+$1)),$((Y+$2)); }
key(){ osascript -e "tell application \"System Events\" to key code $1 $2"; }
full(){ osascript -e "tell application \"System Events\" to tell process \"Edit3270\" to set value of attribute \"AXFullScreen\" of window 1 to $1"; }
running(){ sleep 2; pgrep -x Edit3270 >/dev/null && echo "$1: running" || echo "$1: closed"; }
rm -f ~/Library/Application\ Support/Edit3270/settings.json
open "$APP"; sleep 6; shot 01start
at 100 500; key 122; shot 02F1; key 99; shot 03F3
at 427 14; shot 04model5; at 371 14; shot 05model2
at 190 14; shot 06green; at 132 14
full true; shot 07full; full false; shot 08back
at 399 14; shot 09model3; full true; sleep 3; full false; shot 10back
size; cliclick dd:$((X+500)),$((Y+14)) w:100 dm:$((X+530)),$((Y+30)) w:100 dm:$((X+560)),$((Y+40)) w:100 du:$((X+560)),$((Y+40)); shot 11dragged
size; cliclick dc:$((X+500)),$((Y+14)); shot 12zoom; size; cliclick dc:$((X+500)),$((Y+14)); shot 13again
at $((W-22)) 14; shot 14about; key 53
key 12 'using command down'; running "Cmd+Q unchanged"
try(){ open -n "$APP" --args "$D/SALESRPT.cbl"; sleep 5; at 200 200; osascript -e 'tell application "System Events" to keystroke "zz"'; sleep 1; }
try; key 12 'using command down'; shot 15quit; running "Cmd+Q unsaved"; key 12 'using command down'; running "Cmd+Q again"
try; at 14 14; shot 16close; running "close unsaved"; at 14 14; running "close again"
grep -c zz "$D/SALESRPT.cbl"
try; key 1 'using command down'; shot 17save; grep -c zz "$D/SALESRPT.cbl"; key 12 'using command down'; running "after save"
exit 0
