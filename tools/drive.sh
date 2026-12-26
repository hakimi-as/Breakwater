#!/bin/sh
powershell -NoProfile -ExecutionPolicy Bypass -File "$(dirname "$0")/drive.ps1" -Steps "$1" 2>&1 | head -8 | cut -c1-200
