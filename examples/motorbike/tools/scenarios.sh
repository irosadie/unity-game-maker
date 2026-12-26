#!/bin/zsh
# Four bot scenarios at once. tools/scenarios.sh <folder> <seconds> <time scale>
cd "$(dirname "$0")/.."; S="$1"; T="${2:-62}"; K="${3:-5}"; mkdir -p "$S"; export LINES_MAX=400
tools/bot.sh $S/a $T -scale $K -every 22 -big FlatTire -kit -view eye -slot 1 -seed 11 > $S/a.txt &
tools/bot.sh $S/b $T -scale $K -every 22 -storm -slot 3 -seed 5 > $S/b.txt &
tools/bot.sh $S/c $T -scale $K -every 22 -big Landslide -slot 2 -seed 23 -bike maxi > $S/c.txt &
tools/bot.sh $S/d $T -scale $K -every 22 -fuel 26 -big Accident -slot 0 -seed 9 > $S/d.txt &
wait
python3 - "$S" <<'P'
import sys
for x in 'abcd':
    print('==',x); L=open(f'{sys.argv[1]}/{x}/log.txt').read().split('\n')
    for l in L:
        if any(k in l for k in('SHIFT','STUCK','ERROR','action','FINISHED')): print('  ',l[:330])
    print('   end:',[l for l in L if l.startswith('t ')][-1:][0][:200] if any(l.startswith('t ') for l in L) else '-')
P
