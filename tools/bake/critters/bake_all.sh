#!/bin/bash
# Build and bake every critter into www/models (Silly Tide). Run from the repository root:
#   bash tools/bake/critters/bake_all.sh [names...]
# Needs: pip install bpy scikit-image   (Blender's Python module; numpy and Pillow come with it)
set -e
OUT=${OUT:-www/models}; TMP=${TMP:-/tmp/critters}; mkdir -p "$TMP"
WALKERS="hen monkey chick rooster gorilla"
BOSSES="bananaking turbochick captaincoconut generalcluck motherhen roborooster greatape kingcluck"
NAMES=${@:-$WALKERS $BOSSES}
for n in $NAMES; do
  if [[ " $BOSSES " == *" $n "* ]]; then TRIS=9000; TEX=1024; else TRIS=3600; TEX=512; fi
  python3 tools/bake/critters/build.py -- $n "$TMP/$n.blend" $TRIS $TEX | grep -E 'SAVED|Error'
  PACK=1 FMT=webp MAX_TRIS=99999 TEX=$TEX python3 tools/bake/bake_mixamo.py -- "$TMP/$n.blend" "$OUT/$n" \
    walk=@walk run=@run punch=@punch hit=@hit:once death=@death:once roar=@roar:once | grep -E 'BAKED|Error'
  rm -f "$OUT/$n-gibs.json"  # nothing in Silly Tide comes apart
done
