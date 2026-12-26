#!/bin/sh
# Runs the build against a throwaway settings folder ($1), so testing never touches the real one.
cd "$(dirname "$0")/.."; X=src/Breakwater/bin/Release/net10.0-windows10.0.22621.0/win-x64/Breakwater.exe; D="$1"; shift
$X --exit; ($X --data "$D" "$@" &) ; sleep 5; cut -c1-500 "$D/breakwater.log" 2>/dev/null | tail -20
