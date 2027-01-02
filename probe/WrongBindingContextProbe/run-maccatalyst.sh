#!/bin/bash
# Runs the built probe once. Usage: run-maccatalyst.sh [output folder]
# Exits non-zero when a scenario failed (the control fails when Markup doesn't throw) or the app died.
set -u
project=$(cd "$(dirname "$0")" && pwd)
mkdir -p "${1:-$project/results}/default"
output=$(cd "${1:-$project/results}/default" && pwd)
app="$project/bin/Release/net11.0-maccatalyst/maccatalyst-arm64/WrongBindingContextProbe.app/Contents/MacOS/WrongBindingContextProbe"
rm -f "$output/done" "$output/log.txt" "$output/attempted.txt" "$output/verdict.json"

PROBE_OUTPUT="$output" "$app" > "$output/stdout.txt" 2> "$output/stderr.txt" &
pid=$!
echo "Started PID $pid"

deadline=$((SECONDS + 600))
while [ ! -f "$output/done" ] && kill -0 "$pid" 2>/dev/null && [ "$SECONDS" -lt "$deadline" ]; do
	sleep 1
done

exit_deadline=$((SECONDS + 30))
while kill -0 "$pid" 2>/dev/null && [ "$SECONDS" -lt "$exit_deadline" ]; do
	sleep 1
done
if kill -0 "$pid" 2>/dev/null; then
	kill -9 "$pid"
	echo "Killed PID $pid"
fi
wait "$pid"
exit_code=$?

cat "$output/log.txt" 2>/dev/null
verdict=$(cat "$output/done" 2>/dev/null || echo 'no done file')
echo "$verdict, exit code $exit_code"
[ "$verdict" = passed ] && [ "$exit_code" -eq 0 ]
