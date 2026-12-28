#!/bin/bash
# Makes every model, picture and sound of the mod again, into GameData/FiveNightsAtJeb.
#   Tools/make-all.sh [quick] [models] [sounds]    without a word: everything, in full quality
# Needs Mono (mcs), ImageMagick, Python 3, Firefox (draws the picture sheet), espeak-ng and ffmpeg.
# FIREFOX and RUN can hold wrappers that start those programs.
set -euo pipefail; cd "$(dirname "$(readlink -f "$0")")/.."; M=GameData/FiveNightsAtJeb; W="${WORK:-$(mktemp -d)}"; mkdir -p "$W/pictures" "$W/out" "$W/firefox" "$M/Models" "$M/Data" "$M/Sounds"
want() { [ -z "$parts" ] || [[ " $parts " == *" $1 "* ]]; }; quick=; parts=; for a in "$@"; do [ "$a" = quick ] && quick=quick || parts="$parts $a"; done
if want models; then
	python3 Tools/Pictures/pictures.py "$W/pictures"
	${FIREFOX:-firefox} --headless --no-remote --profile "$W/firefox" --window-size=2048,2048 --screenshot "$W/pictures/sheet.png" "file://$W/pictures/sheet.html" >/dev/null 2>&1
	convert "$W/pictures/sheet.png" -depth 8 "$W/pictures/sheet.ppm"
	mcs -unsafe -optimize+ -nowarn:0219,0168,0162,0414 -out:"$W/maker.exe" Tools/Maker/*.cs
	mono -O=all "$W/maker.exe" "$W/pictures" "$W/out" none $quick threads "${THREADS:-4}"
	cp "$W"/out/{diner,diner-inside,jebs}.mu "$M/Models/"; cp "$W"/out/Data/* "$M/Data/"
	# KSP reads .dds files from the bottom up, and only with every smaller size down to 1x1 in them
	for f in "$W"/out/*.ppm; do big=$(identify -format %w "$f"); n=0; while [ $((big >>= 1)) -gt 0 ]; do n=$((n + 1)); done; convert "$f" -flip -define dds:compression=dxt1 -define dds:mipmaps=$n "$M/Models/$(basename "$f" .ppm).dds"; done
	convert -size 32x32 xc:'rgba(200,225,235,0.35)' -define dds:compression=dxt5 -define dds:mipmaps=5 "$M/Models/glass.dds"
fi
want sounds && Tools/Sounds/make-sounds.sh "$M/Sounds"
rm -f Tools/Sounds/Synth.exe; du -sh "$M"/*
