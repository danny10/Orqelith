"""Summarize actual TRX counters, never claim success from a missing report."""
import argparse
from pathlib import Path
from xml.etree import ElementTree as ET

parser = argparse.ArgumentParser()
parser.add_argument("directory", type=Path)
parser.add_argument("--require-sql", action="store_true")
args = parser.parse_args()
paths = sorted(args.directory.rglob("*.trx"))
print("## Test evidence (TRX)")
if not paths:
    print("No TRX files were generated; no test results are available.")
    raise SystemExit(1)
print("| Report | Total | Passed | Failed | Not executed |")
print("|---|---:|---:|---:|---:|")
failed = skipped = passed = other = 0
for path in paths:
    root = ET.parse(path).getroot()
    counter = root.find(".//{*}Counters")
    if counter is None:
        raise SystemExit("Invalid TRX: missing counters")
    counts = [int(counter.get(k, "0")) for k in ("total", "passed", "failed", "notExecuted")]
    print(f"| {path.parent.name} | {' | '.join(map(str, counts))} |")
    passed += counts[1]; failed += counts[2]; skipped += counts[3]
    other += max(0, counts[0] - sum(counts[1:]))
    other += sum(int(counter.get(k, "0")) for k in ("error", "timeout", "aborted", "inconclusive", "passedButRunAborted"))
print(f"\nPassed: {passed}; failed: {failed}; not executed: {skipped}.")
if failed or other or not passed or (args.require_sql and skipped):
    raise SystemExit(1)
if not args.require_sql:
    print("SQL category was excluded by the CI command. This is not SQL integration evidence.")
