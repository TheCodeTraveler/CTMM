"""check.py <framework> <build log> <with errors>: compares the reported lines with the letters in Calls.cs."""
import re, sys, pathlib
framework, log, with_errors = sys.argv[1], pathlib.Path(sys.argv[2]).read_text(), sys.argv[3] == "true"
letter = next((letter for name, letter in (("-android", "A"), ("-ios", "I"), ("-maccatalyst", "M"), ("-windows", "W")) if name in framework), "L")
source = pathlib.Path(__file__).with_name("Calls").joinpath("Calls.cs").read_text().splitlines()
start, end = source.index("#if WITH_ERRORS"), source.index("#endif")
expected = {number + 1: ("error MCTM019" if start < number < end else "warning MCTM022" if match[2] else "warning MCTM020") for number, line in enumerate(source) if (match := re.search(r"// ([LAIMW]+)( MCTM022)?$", line)) and letter in match[1] and (with_errors or not start < number < end)}
actual = {int(m[1]): m[2] for m in re.finditer(r"Calls\.cs\((\d+),\d+\): ((?:error|warning) MCTM\d+)", log)}
print(framework, "OK" if expected == actual else f"DIFFERENT expected {expected} actual {actual}", len(actual), "reported")
for text in sorted(set(re.findall(r"Calls\.cs\((\d+),\d+\): (?:error|warning) (MCTM\d+: .*?) \[?(?:\(https|\[)", log))): print("   ", text[0], text[1][:230])
others = sorted(set(re.findall(r"(?:error|warning) (?!MCTM)[A-Z]+\d+[^\n]{0,120}", log)))
print("    other:", others[:3]) if others else None
sys.exit(expected != actual)
