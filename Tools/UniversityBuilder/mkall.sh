#!/bin/bash
# 방 코드(w_A~w_H 의 2*.cs)와 건물 코드(w_main/*.cs)를 한 폴더(w_all)에 모은다. ub.py --dir w_all 로 쓴다.
D="$(cd "$(dirname "$0")" && pwd)"
[ -n "$D" ] && [ -d "$D/w_main" ] || { echo "w_main 폴더를 찾지 못함"; exit 1; }
rm -rf "$D/w_all"; mkdir -p "$D/w_all"
for x in A B C D E F G H; do cp "$D"/w_$x/2*.cs "$D/w_all/" 2>/dev/null; done
cp "$D"/w_main/*.cs "$D/w_all/"; ls "$D/w_all" | wc -l
