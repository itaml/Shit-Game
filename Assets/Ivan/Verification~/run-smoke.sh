#!/bin/bash
set -u
base="$PWD"
player="$base/project/Build/Recovery.app/Contents/MacOS/Shit Game"
pids=()
touch host.log client{1,2,3}.log
cleanup(){ for n in "${pids[@]}"; do kill "$n" 2>/dev/null || true; done; }
trap cleanup EXIT
graphics=(-batchmode -nographics)
if [[ "${1:-}" == render ]]; then graphics=(-screen-fullscreen 0 -screen-width 1280 -screen-height 720); fi
"$player" "${graphics[@]}" -job-worker-count 3 -farmSmoke -farmHost -logFile "$base/host.log" >host.stdout 2>&1 &
pids+=($!)
for i in {1..120}; do
 if grep -Eq 'CHECK host waiting' host.log; then break; fi
 if grep -Eq 'CHECK FAILED|Exception:' host.log; then tail -20 host.log;exit 1;fi
 sleep 0.5
done
grep -Eq 'CHECK host waiting' host.log || exit 2
for i in 1 2 3; do
 "$player" -batchmode -nographics -job-worker-count 2 -farmSmoke -logFile "$base/client$i.log" >"client$i.stdout" 2>&1 &
 pids+=($!)
done
for i in {1..180}; do
 if [[ $(grep -l 'CHECK PASS' host.log client{1,2,3}.log | wc -l) -eq 4 ]]; then grep -E 'CHECK PASS|four-player profile' host.log client{1,2,3}.log;exit 0;fi
 if grep -Eq 'CHECK FAILED|Exception:' host.log client{1,2,3}.log; then grep -EA3 'CHECK FAILED|Exception:' host.log client{1,2,3}.log;exit 3;fi
 sleep 1
done
exit 4
