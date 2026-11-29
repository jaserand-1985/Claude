#!/bin/bash
# Build and bake everything Silly Tide's characters are made of into www/models. Run from the repository root:
#   bash tools/bake/critters/bake_all.sh [names...]
# Names: toys (the kids' toy blasters, tools/bake/critters/toys.json, which the kids hold), kid and kidhero (the squad and
# its hero), the walkers and the bosses. With none given it bakes them all, in that order.
# Needs: pip install bpy scikit-image   (Blender's Python module; numpy and Pillow come with it)
set -e
OUT=${OUT:-www/models}; TMP=${TMP:-/tmp/critters}; mkdir -p "$TMP"
KIDS="kid kidhero"
WALKERS="hen monkey chick rooster gorilla"
BOSSES="bananaking turbochick captaincoconut generalcluck motherhen roborooster greatape kingcluck bosshog billygruff woollybully moozilla bulldozer gobbler"
NAMES=${@:-toys $KIDS $WALKERS $BOSSES}
for n in $NAMES; do
  if [ "$n" = toys ]; then python3 tools/bake/critters/toys.py | grep -E 'toy|SAVED|Error'; continue; fi
  if [[ " $KIDS " == *" $n "* ]]; then # the kids hold their toys (GUN_UNITS=m: toys.json is in the kid's own metres)
    if [ "$n" = kid ]; then TRIS=3600; else TRIS=3800; fi
    python3 tools/bake/critters/build.py -- $n "$TMP/$n.blend" $TRIS 512 | grep -E 'SAVED|Error'
    GUNS=tools/bake/critters/toys.json GUN_UNITS=m GUN_SCALE=1 PACK=1 FMT=webp MAX_TRIS=99999 TEX=512 python3 tools/bake/bake_mixamo.py -- "$TMP/$n.blend" "$OUT/$n" \
      walk=@walk run=@run victory=@victory death=@death:once | grep -E 'BAKED|Error'
    rm -f "$OUT/$n-gibs.json"; continue
  fi
  if [[ " $BOSSES " == *" $n "* ]]; then TRIS=9000; TEX=1024; else TRIS=3600; TEX=512; fi
  python3 tools/bake/critters/build.py -- $n "$TMP/$n.blend" $TRIS $TEX | grep -E 'SAVED|Error'
  PACK=1 FMT=webp MAX_TRIS=99999 TEX=$TEX python3 tools/bake/bake_mixamo.py -- "$TMP/$n.blend" "$OUT/$n" \
    walk=@walk run=@run punch=@punch hit=@hit:once death=@death:once roar=@roar:once | grep -E 'BAKED|Error'
  rm -f "$OUT/$n-gibs.json"  # nothing in Silly Tide comes apart
done
