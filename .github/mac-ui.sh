#!/bin/bash
mkdir -p shots; pkill -x Edit3270; sleep 1
brew install cliclick >/dev/null 2>&1
APP="$RUNNER_TEMP/app/Edit 3270.app"
size(){ G=$(osascript -e 'tell application "System Events" to tell process "Edit3270" to get {position, size} of (first window whose subrole is "AXStandardWindow")' 2>&1); IFS=', ' read X Y W H <<<"$G"; echo "$1: $G"; }
at(){ size "click $1"; cliclick m:$((X+$1)),$((Y+$2)) w:200 c:$((X+$1)),$((Y+$2)) w:200 m:$((X+$1)),$((Y+300)); sleep 3; }
full(){ osascript -e "tell application \"System Events\" to tell process \"Edit3270\" to set value of attribute \"AXFullScreen\" of (first window whose subrole is \"AXStandardWindow\") to $1"; sleep 5; }
rm -f ~/Library/Application\ Support/Edit3270/settings.json
open "$APP"; sleep 6
echo 01start; at 399 14; size "model 4"; full true; size full; full false; size "back, same as model 4?"; screencapture -x shots/a.png
at 371 14; size "model 3"; full true; full false; size "back, same as model 3?"; screencapture -x shots/b.png
full true; at 319 14; full false; size "model 4 chosen in full screen"; screencapture -x shots/c.png
exit 0
