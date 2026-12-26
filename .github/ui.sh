#!/bin/bash
# Drives the AppImage on a virtual X screen; pictures go to shots/
mkdir -p shots; chmod +x "$1"; ldconfig -p | grep fuse; ls -l "$(which fusermount fusermount3)" 2>/dev/null
export DISPLAY=:7; Xvfb :7 -screen 0 1920x1080x24 >/dev/null 2>&1 & sleep 2
export DISPLAY=:7; xfwm4 --compositor=off >/dev/null 2>&1 & sleep 2
shot(){ sleep 1; import -window root shots/$1.png; echo "$1: $(xdotool getwindowgeometry $W | tr '\n' ' ')"; }
start(){ "$APP" >app.log 2>&1 & P=$!; for i in $(seq 40); do W=$(xdotool search --onlyvisible --name 'Edit 3270' | tail -1); [ -n "$W" ] && break; sleep .5; done; sleep 2; }
at(){ xdotool mousemove --window $W $1 $2; sleep .3; }
APP=$PWD/$1; start; [ -z "$W" ] && { cat app.log; echo NO WINDOW; exit 1; }
shot 01start; cat app.log
at 176 21; xdotool click 1; shot 02amber
at 361 21; xdotool click 1; shot 03model5
at 305 21; xdotool click 1; shot 04model3
WI=$(xdotool getwindowgeometry --shell $W | sed -n 's/WIDTH=//p'); HE=$(xdotool getwindowgeometry --shell $W | sed -n 's/HEIGHT=//p')
at $((WI-69)) 20; xdotool click 1; shot 05max
WM=$(xdotool getwindowgeometry --shell $W | sed -n 's/WIDTH=//p'); at $((WM-69)) 20; xdotool click 1; shot 06restored
at 500 20; xdotool mousedown 1; for i in 1 2 3 4 5; do xdotool mousemove_relative -- 20 12; sleep .1; done; xdotool mouseup 1; shot 07dragged
at $((WI-1)) $((HE-1)); xdotool mousedown 1; for i in 1 2 3 4 5; do xdotool mousemove_relative -- -20 -16; sleep .1; done; xdotool mouseup 1; shot 08resized
at 300 300; xdotool click 1; xdotool key F1; shot 09help; xdotool key F3; sleep .5
WI=$(xdotool getwindowgeometry --shell $W | sed -n 's/WIDTH=//p'); at $((WI-160)) 20; xdotool click 1; shot 10about; xdotool key Escape; sleep .5
at $((WI-115)) 20; xdotool click 1; sleep 1; echo "minimized: $(xprop -id $W WM_STATE | tr '\n' ' ')"; xdotool windowmap $W; xdotool windowactivate $W; sleep 1
at $((WI-23)) 20; xdotool click 1; sleep 3; kill -0 $P 2>/dev/null && echo STILL RUNNING || echo closed
cat ~/.config/Edit3270/settings.json; ls -la ~/Documents ~/Documents/*samples
W=; ( cd ~/Documents/*samples; exec "$APP" SALESRPT.cbl ) >app2.log 2>&1 & P=$!; for i in $(seq 40); do W=$(xdotool search --onlyvisible --name 'Edit 3270' | tail -1); [ -n "$W" ] && break; sleep .5; done; sleep 2; shot 11file
xdotool type --delay 40 'change SALES Sales all'; xdotool key Return; sleep .5; xdotool type --delay 40 'save'; xdotool key Return; shot 12saved
ls -la ~/Documents/*samples; grep -c Sales ~/Documents/*samples/SALESRPT.cbl; cat app.log app2.log; pkill Edit3270 || true
