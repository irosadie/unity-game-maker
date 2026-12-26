#!/bin/bash
# usage: run.sh script.py [args]   -> filtered Blender output
s=$1; shift
/Applications/Blender.app/Contents/MacOS/Blender -b --python "$s" -- "$@" 2>&1 | python3 -I -u -c "
import sys,re
for l in sys.stdin:
    if re.search(r'Time:|\| Saved|\| Read|^Fra|Blender 5|Blender quit|^\s*$|Info: Saved|FBX export|export finished|io_scene_fbx',l): continue
    print(l.rstrip()[:260])" | tail -${TAILN:-40}
