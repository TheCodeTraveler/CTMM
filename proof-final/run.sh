#!/bin/bash
# run.sh <tfm> <device id or ""> <log>: starts `dotnet watch`, applies the edits, writes the app's "@@" lines and stops what it started.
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
edit 1 "a label in the page's constructor" RootPage.cs 's/root version 1/root version 2/'
edit 2 "only a helper class" Texts.cs 's/helper version 1/helper version 2/'
edit 3 "only a view and a cell" Views.cs 's/card version 1/card version 2/; s/cell version 1/cell version 2/'
edit 4 "the constructor's Content throws" RootPage.cs 's/Text\(\$"root version 2/Text(int.Parse("broken edit") + \$"root version 2/'
edit 5 "repaired" RootPage.cs 's/int\.Parse\("broken edit"\) \+ //; s/root version 2/root version 3/'
edit 6 "two closed pages" ClosedPages.cs 's/early version 1/early version 2/; s/later version 1/later version 2/g'
edit 7 "a cell on a page without the attribute" Views.cs 's/cell version 2/cell version 3/'
edit 8 "a page on top of another one" FilledPages.cs 's/name\} version 1/name} version 2/'
edit 9 "two tabs" FilledPages.cs 's/name\} version 2/name} version 3/'
edit 10 "a closed flyout, and pages that turn one of the two methods off" FilledPages.cs 's/name\} version 3/name} version 4/'
PAGE='\n\n[RebuildOnHotReload]\npublic sealed partial class NewPage : ContentPage\n{\n\tpublic NewPage() => Content = CreateLabel();\n\n\tstatic Label CreateLabel()\n\t{\n\t\treturn new Label().Text("new version 1");\n\t}\n}\n'
edit 11 "a page added while the app runs" Texts.cs 's/CreatePage\(\) => new\(\)/CreatePage() => new NewPage()/; s/\z/'"${PAGE//\//\\/}"'/'
edit 12 "the new page" Texts.cs 's/new version 1/new version 2/'
edit 13 "a call that stops the rebuild of the new page (MCTM024)" Texts.cs 's/\t\treturn new Label/\t\tLoader.Load();\n\t\treturn new Label/'
edit 14 "another class while the new page has a warning" Texts.cs 's/helper version 2/helper version 3/'
edit 15 "the new page repaired" Texts.cs 's/\t\tLoader\.Load\(\);\n//; s/new version 2/new version 3/'
edit 16 "bound inputs, and views that other code filled" OtherCode.cs 's/order version 1/order version 2/'
edit 17 "a page that builds its UI in OnHandlerChanging" OtherCode.cs 's/handler version 1/handler version 2/'
edit 18 "a splash page that adds a handler for good" OtherCode.cs 's/splash version 1/splash version 2/'
edit 19 "the first value of a text that other code replaced" OtherCode.cs 's/order version 2/order version 3/; s/status version 1/status version 2/'
edit 20 "an exception after the grid was created" TablePage.cs 's/Text\("table version 1/Text(int.Parse("broken edit") + "table version 1/'
edit 21 "the table page repaired" TablePage.cs 's/int\.Parse\("broken edit"\) \+ //; s/table version 1/table version 2/'
edit 22 "the first column of a label that other code moved" TablePage.cs 's/Column\(0\)/Column(2)/'
"$(command -v python3 || command -v python)" ../check.py "$L"
