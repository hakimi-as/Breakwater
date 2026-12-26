#!/bin/sh
# Live check: $1 scratch folder, $2 pointer steps (see drive.ps1). Kills our app and reports if DWM faults.
cd "$(dirname "$0")/.."; X=src/Breakwater/bin/Release/net10.0-windows10.0.22621.0/win-x64/Breakwater.exe
dwm() { tasklist //FI "IMAGENAME eq dwm.exe" //NH | awk '{print $2}' | sort | tr '\n' ' '; }
A=$(dwm); rm -f "$1/data/breakwater.log"; ($X --data "$1/data" &) ; i=0
while [ $i -lt 5 ]; do sleep 1; i=$((i+1)); [ "$(dwm)" = "$A" ] || { taskkill //IM Breakwater.exe //F; echo "DWM RESTARTED at ${i}s"; exit 9; }; done
[ -n "$2" ] && sh tools/drive.sh "$2"
sleep 1; [ "$(dwm)" = "$A" ] && echo "dwm unchanged: $A" || { taskkill //IM Breakwater.exe //F; echo "DWM RESTARTED during steps"; }
tasklist //FI "IMAGENAME eq Breakwater.exe" //NH; [ "$3" = keep ] || { $X --exit; sleep 2; echo "after exit: $(tasklist | grep -ic breakwater) running"; }
cut -c1-420 "$1/data/breakwater.log" 2>/dev/null | tail -15
