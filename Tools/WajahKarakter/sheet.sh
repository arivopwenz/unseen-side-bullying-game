#!/bin/bash
# bash sheet.sh keluaran.jpg nama...  (gabungan pratinjau)
cd "$(dirname "$0")/try"; o=$1; shift; magick "${@/%/.jpg}" -append -resize 1500x $o
