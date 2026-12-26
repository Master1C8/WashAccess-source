#!/bin/bash
# Create the two English Ryan deliveries with a strict decimal byte limit.
set -euo pipefail
cd "$(dirname "$0")"
folder="Видео/Первая смена с Райаном"
out="$folder/Discord"
mkdir -p "$out" .wash-runs
run=$(mktemp -d "$PWD/.wash-runs/discord-XXXXXXXX")
echo "$run"
compress() {
    local source="$folder/$1" file="$out/$1" tag="$2" width="$3"
    local size rate duration
    [[ -s "$source" && ! -e "$file" && ! -L "$file" ]] || { echo "Check source and destination for $1" >&2; return 1; }
    duration=$(ffprobe -v error -show_entries format=duration -of csv=p=0 "$source")
    # Allow for captions, timestamps, chapters and small rate-control variation.
    rate=$(awk -v seconds="$duration" 'BEGIN {print int(96000*8/seconds)-128}')
    (( rate > 0 ))
    local video=(-map 0:v:0 -vf "scale=$width:-2:flags=lanczos,setsar=1" -c:v libx264 -preset veryfast
        -threads:v 5 -pix_fmt yuv420p -b:v "${rate}k" -g 192 -passlogfile "$run/$tag")
    echo "$tag: $width px, $rate kb/s"
    ffmpeg -nostdin -v error -xerror -n -threads 3 -i "$source" "${video[@]}" -pass 1 \
        -an -sn -map_chapters -1 -progress "$run/$tag-1.log" -f null -
    ffmpeg -nostdin -v error -xerror -n -threads 3 -i "$source" "${video[@]}" -pass 2 \
        -map 0:a:0 -map 0:s:0 -map_metadata 0 -map_chapters 0 -c:s copy -disposition:s:0 0 \
        -c:a aac_at -aac_at_mode cbr -aac_at_quality 2 -b:a 128k -ar 48000 -ac 2 -disposition:a:0 default \
        -movie_timescale 1000 -movflags +faststart -progress "$run/$tag-2.log" "$run/$tag.mp4"
    size=$(stat -f %z "$run/$tag.mp4")
    (( size > 0 && size < 100000000 )) || { echo "Unexpected size $size" >&2; return 1; }
    # Link only completed files, without overwriting any existing delivery.
    ln "$run/$tag.mp4" "$file"
    echo "$file ($size bytes)"
}
compress '01 — Assisted — F1 to F4.mp4' 01 1920
compress '02 — Manual — F2 and F3.mp4' 02 1600
