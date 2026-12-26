#!/bin/bash
# run.sh <tfm> <device id or ""> <log>: starts `dotnet watch`, applies six edits, writes the app's "@@" lines and stops what it started.
cd "$(dirname "$0")/app" || exit 1; L="$3"; : > "$L"
export ProofFramework="$1" DOTNET_WATCH_SUPPRESS_EMOJIS=1 DOTNET_CLI_TELEMETRY_OPTOUT=1
cp ../original/*.cs .
device=(); [ -n "$2" ] && device=(--device "$2")
waitfor(){ for _ in $(seq 1 "$2"); do grep -qE "$1" "$L" && return 0; kill -0 "$W" 2>/dev/null || { echo "WATCH EXITED" >> "$L"; return 1; }; sleep 0.25; done; echo "TIMEOUT waiting for $1" >> "$L"; return 1; }
edit(){ echo "## EDIT $1: $2" >> "$L"; perl -0pi -e "$4" "$3"; waitfor "@@ DONE $1\$" "${5:-80}"; }
if [ -n "$WINDIR" ]; then F="$(cygpath "$TEMP")/hot-reload-proof.log"; : > "$F"; tail -f "$F" >> "$L" & fi
dotnet watch --non-interactive --verbose --project HotReloadProof.csproj -f "$1" ${device[@]+"${device[@]}"} >> "$L" 2>&1 & W=$!
stop(){ [ -n "$CI" ] && return; children(){ local c; for c in $(pgrep -P "$1"); do children "$c"; echo "$c"; done; }; all="$(children $W) $W"; kill $all 2>/dev/null; sleep 1; kill -9 $all 2>/dev/null; cp ../original/*.cs .; }
trap stop EXIT
waitfor '@@ START' 1200 || exit 1
# An edit before the app is connected to dotnet watch proves nothing
waitfor 'Waiting for changes' 240 || exit 1
edit 1 "a label in the page's Build()" RootPage.cs 's/root version 1/root version 2/'
edit 2 "only a helper class" Texts.cs 's/helper version 1/helper version 2/'
edit 3 "only a view and a cell" Views.cs 's/card version 1/card version 2/; s/cell version 1/cell version 2/'
edit 4 "Build() of the page throws" RootPage.cs 's/\t\tbuilds\+\+;/\t\tbuilds++;\n\t\tthrow new InvalidOperationException("broken edit");/'
edit 5 "repaired" RootPage.cs 's/\t\tthrow new InvalidOperationException\("broken edit"\);\r?\n//; s/root version 2/root version 3/'
edit 6 "two closed pages" ClosedPages.cs 's/early version 1/early version 2/; s/later version 1/later version 2/g'
edit 7 "a cell on a page without the interface" Views.cs 's/cell version 2/cell version 3/'
grep -E '^## |@@|threw an exception|WATCH EXITED|TIMEOUT|rude|ENC[0-9]+|error' "$L" | cut -c1-260
