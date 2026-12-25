#!/bin/bash
# Blender'ı pencere açmadan çalıştırır. Aynı anda en çok iki çizim (4'er çekirdek): bilgisayar kilitlenmesin.
# Kullanım: ciz.sh <sahne> [--kisa] [katman ...]      (sahne.py -> ham/<sahne>/)
cd "$(dirname "$0")" || exit 1
sahne=$1; shift
kilit=ham/.kilit; mkdir -p "$kilit" "ham/$sahne"
while :; do
  for n in 1 2; do
    if mkdir "$kilit/$n" 2>/dev/null; then echo $$ > "$kilit/$n/pid"; yer=$n; break 2; fi
    # Ölen bir çizimin bıraktığı kilit açılır.
    p=$(cat "$kilit/$n/pid" 2>/dev/null); if [ -n "$p" ] && [ -n "$(find "$kilit/$n" -maxdepth 0 -mmin +20 2>/dev/null)" ]; then rm -rf "$kilit/$n"; fi
  done
  sleep 1
done
trap 'rm -rf "$kilit/$yer"' EXIT
/Applications/Blender.app/Contents/MacOS/Blender -b --factory-startup -t 4 -P "$sahne.py" -- "$PWD/ham/$sahne" "$@" 2>&1 | grep -vE "^(Fra:|Blender |Read |Saved|Time|$)|Warning.*color" | tail -25
