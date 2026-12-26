#!/bin/bash
mkdir -p shots; chmod +x "$1"; echo "libfuse2:"; ldconfig -p | grep -i fuse; dpkg -l | grep -i fuse; which fusermount fusermount3
Xvfb :7 -screen 0 1920x1080x24 >/dev/null 2>&1 & sleep 2; export DISPLAY=:7
if [ $2 = mutter ]; then dbus-run-session -- mutter --x11 --replace >wm.log 2>&1 & else xfwm4 --compositor=off >wm.log 2>&1 & fi; sleep 4; tail -3 wm.log
size(){ eval $(xdotool getwindowgeometry --shell $W | sed 's/^/G_/'); }
shot(){ sleep 1; import -window root shots/$1.png; size; echo "$1: $G_X,$G_Y ${G_WIDTH}x$G_HEIGHT focus=$(xdotool getwindowfocus getwindowname 2>&1)"; }
find1(){ W=; for i in $(seq 40); do W=$(xdotool search --onlyvisible --name 'Edit 3270' | tail -1); [ -n "$W" ] && break; sleep .5; done; sleep 2; }
at(){ xdotool mousemove --window $W $1 $2; sleep .3; }
APP=$PWD/$1; "$APP" >app.log 2>&1 & P=$!; find1; [ -z "$W" ] && { cat app.log; echo NO WINDOW; exit 1; }
shot 01start
xdotool key F1; shot 02help; xdotool key F3; sleep .5
at 389 28; xdotool click 1; shot 03model5
at 331 28; xdotool click 1; shot 04model3; xdotool key F1; shot 05help; xdotool key F3; sleep .5
size; at $((G_WIDTH-78)) 28; xdotool click 1; shot 06max; at $((G_WIDTH-78)) 28
size; at $((G_WIDTH-70)) 20; xdotool click 1; shot 07restored
size; at 550 28; xdotool mousedown 1; for i in 1 2 3 4 5; do xdotool mousemove_relative -- 20 12; sleep .1; done; xdotool mouseup 1; xdotool key F1; shot 08draggedhelp; xdotool key F3; sleep .5
size; at $((G_WIDTH-7)) $((G_HEIGHT-7)); xdotool mousedown 1; for i in 1 2 3 4 5; do xdotool mousemove_relative -- -20 -16; sleep .1; done; xdotool mouseup 1; shot 09resized; xdotool key F1; shot 10help; xdotool key F3; sleep .5
at 300 300; xdotool click 1; sleep .3; xdotool key F1; shot 11clickhelp; xdotool key F3; sleep .5
size; at $((G_WIDTH-170)) 28; xdotool click 1; shot 12about; xdotool key Escape; sleep .5; xdotool key F1; shot 13help; xdotool key F3; sleep .5
size; at $((G_WIDTH-124)) 28; xdotool click 1; shot 14minimized; xdotool windowmap $W windowactivate $W; sleep 1
size; at $((G_WIDTH-32)) 28; xdotool click 1; sleep 3; kill -0 $P 2>/dev/null && echo STILL RUNNING || echo closed
cat ~/.config/Edit3270/settings.json; D=~/Documents/Edit3270\ samples; ls -la "$D"; chmod 755 "$D/SALESRPT.rexx"; ln -s "$D/SALESRPT.rexx" ~/link.rexx
( cd "$D"; exec "$APP" ~/link.rexx ) >app2.log 2>&1 & find1; shot 15file
xdotool type --delay 40 'change SALES Sales all'; xdotool key Return; sleep .5; xdotool key Home; xdotool type --delay 40 'save'; xdotool key Return; shot 16saved
ls -la "$D" ~/link.rexx; grep -c Sales "$D/SALESRPT.rexx"; cat app.log app2.log; pkill Edit3270 || true
