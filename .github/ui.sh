#!/bin/bash
mkdir -p shots; chmod +x "$1"; lsb_release -ds; ldconfig -p | grep -i 'fuse'
Xvfb :7 -screen 0 1920x1080x24 >/dev/null 2>&1 & sleep 2; export DISPLAY=:7
if [ $2 = mutter ]; then dbus-run-session -- mutter --x11 --replace >wm.log 2>&1 & else xfwm4 --compositor=off >wm.log 2>&1 & fi; sleep 4; tail -3 wm.log
size(){ eval $(xdotool getwindowgeometry --shell $W | sed 's/^/G_/'); }
shot(){ sleep 1; import -window root shots/$1.png; size; echo "$1: $G_X,$G_Y ${G_WIDTH}x$G_HEIGHT focus=$(xdotool getwindowfocus getwindowname 2>&1 | head -1)"; }
find1(){ W=; for i in $(seq 40); do W=$(xdotool search --onlyvisible --name 'Edit 3270' | tail -1); [ -n "$W" ] && break; sleep .5; done; sleep 2; }
at(){ xdotool mousemove --window $W $1 $2; sleep .3; }
key(){ xdotool keydown $1; sleep .1; xdotool keyup $1; sleep .7; }
APP=$PWD/$1; "$APP" >app.log 2>&1 & P=$!; find1; [ -z "$W" ] && { cat app.log; echo NO WINDOW; exit 1; }
timeout 4 xinput test-xi2 --root > keys.log 2>&1 & sleep 1
shot 01start; at 300 400; xdotool click 1; key F1; shot 02F1; cat keys.log | grep -A4 -iE 'KeyPress|KeyRelease' | head -30
key F3; shot 03F3; kill -0 $P 2>/dev/null && echo running || echo exited
kill -0 $P 2>/dev/null || { "$APP" >>app.log 2>&1 & P=$!; find1; }
at 389 28; xdotool click 1; shot 04model5; at 331 28; xdotool click 1; shot 05model3
size; at $((G_WIDTH-78)) 28; xdotool click 1; shot 06max
size; at $((G_WIDTH-70)) 20; xdotool click 1; shot 07restored
size; at 550 28; xdotool mousedown 1; for i in 1 2 3 4 5; do xdotool mousemove_relative -- 20 12; sleep .1; done; xdotool mouseup 1; shot 08dragged
size; at $((G_WIDTH-7)) $((G_HEIGHT-7)); xdotool mousedown 1; for i in 1 2 3 4 5; do xdotool mousemove_relative -- -20 -16; sleep .1; done; xdotool mouseup 1; shot 09resized
size; at $((G_WIDTH-170)) 28; xdotool click 1; shot 10about; key Escape
at 300 300; xdotool click 1; key Next; shot 11pagedown; key F1; shot 12F1
size; at $((G_WIDTH-32)) 28; xdotool click 1; sleep 3; kill -0 $P 2>/dev/null && echo STILL RUNNING || echo closed
D=~/Documents/Edit3270\ samples
"$APP" "$D/SALESRPT.cbl" >app2.log 2>&1 & find1; key F8; shot 13F8; key F1; shot 14F1; key F3; shot 15F3
cat app.log app2.log; pkill Edit3270 || true
