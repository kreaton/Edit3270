#!/bin/bash
mkdir -p shots; pkill -x Edit3270; sleep 1
brew install cliclick >/dev/null 2>&1
APP="$RUNNER_TEMP/app/Edit 3270.app"; D=~/Documents/Edit3270\ samples
size(){ G=$(osascript -e 'tell application "System Events" to tell process "Edit3270" to get {position, size} of window 1' 2>&1); IFS=', ' read X Y W H <<<"$G"; }
now(){ perl -MTime::HiRes=time -e 'printf "%.1f", time-'$T0; }
start(){ T0=$(perl -MTime::HiRes=time -e 'printf "%.2f", time'); }
snap(){ local t=$(now); screencapture -x shots/$1.png; echo "$1: taken at $t - $(now) cpu $(ps -o %cpu= -p $(pgrep -x Edit3270))"; }
at(){ size; cliclick m:$((X+$1)),$((Y+$2)) w:200 c:$((X+$1)),$((Y+$2)); }
key(){ osascript -e "tell application \"System Events\" to key code $1 $2"; }
full(){ osascript -e "tell application \"System Events\" to tell process \"Edit3270\" to set value of attribute \"AXFullScreen\" of window 1 to $1"; }
rm -f ~/Library/Application\ Support/Edit3270/settings.json
open "$APP"; sleep 6
echo 01start; at 100 500; sleep 1
start; key 122; echo "key sent $(now)"; for i in 1 2 3 4 5; do snap a$i; sleep 1; done; sleep 4; snap a6
start; key 121; echo "key sent $(now)"; for i in 1 2 3; do snap b$i; sleep 1; done
start; key 99; echo "key sent $(now)"; for i in 1 2 3; do snap c$i; sleep 1; done
size; echo "before $G"; at 399 14; sleep 3; size; echo "model 4 $G"; full true; sleep 4; full false; sleep 5; size; echo "back $G"
at 343 14; sleep 3; size; echo "model 2 $G"; full true; sleep 4; full false; sleep 5; size; echo "back $G"
size; cliclick dd:$((X+500)),$((Y+14)) w:100 dm:$((X+510)),$((Y+20)) w:100 du:$((X+510)),$((Y+20)); at 399 14; sleep 3; size; echo "model 4 $G"
cliclick dc:$((X+500)),$((Y+14)); sleep 3; size; echo "zoom $G"; cliclick dc:$((X+500)),$((Y+14)); sleep 3; size; echo "back $G"
pkill -x Edit3270; sleep 1; open -n "$APP" --args "$D/SALESRPT.cbl"; sleep 5; at 200 200; osascript -e 'tell application "System Events" to keystroke "zz"'; sleep 1
start; key 12 'using command down'; echo "quit sent $(now)"; for i in 1 2 3 4 5; do snap q$i; sleep 1; done; sleep 4; snap q6; cliclick m:$((X+300)),$((Y+300)); sleep 1; snap q7
pkill -x Edit3270; exit 0
