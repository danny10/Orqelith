#!/usr/bin/env python3
"""Report raw Cobertura metrics and unique source lines excluding migrations/generated files.
Pass an evidence directory with Auth, Clientes and Cobros subdirectories. No network or DB.
"""
import argparse
import csv
import hashlib
from pathlib import Path
import re
import xml.etree.ElementTree as ET


def summarize(root):
    rows = []
    for service in ("Auth", "Clientes", "Cobros"):
        files = sorted((root / service).rglob("coverage.cobertura.xml"))
        hashes = {hashlib.sha256(path.read_bytes()).hexdigest() for path in files}
        if not files or len(hashes) != 1:
            raise ValueError(f"{service}: expected identical coverage attachments from one run")
        report = ET.parse(files[0]).getroot()
        if report.tag != "coverage":
            raise ValueError(f"{service}: not a Cobertura report")
        counts = [int(report.attrib[key]) for key in ("lines-covered", "lines-valid", "branches-covered", "branches-valid")]
        if not (0 <= counts[0] <= counts[1] and 0 <= counts[2] <= counts[3]):
            raise ValueError(f"{service}: invalid raw totals")
        source = {}
        excluded = set()
        for package in report.findall("./packages/package"):
            for cls in package.findall("./classes/class"):
                filename = cls.attrib["filename"].replace("\\", "/")
                if "/migrations/" in ("/" + filename.lower()) or re.search(r"(?:\.designer|\.g|\.generated|\.g\.i)\.cs$", filename, re.I):
                    excluded.add(filename)
                    continue
                for line in cls.findall("./lines/line"):
                    key = (package.attrib["name"], filename, int(line.attrib["number"]))
                    hits = int(line.attrib["hits"])
                    source[key] = max(source.get(key, 0), hits)
        if not source:
            raise ValueError(f"{service}: no functional source lines")
        covered = sum(hits > 0 for hits in source.values())
        rows.append({"service": service, "raw_lines_covered": counts[0], "raw_lines_valid": counts[1],
            "raw_branches_covered": counts[2], "raw_branches_valid": counts[3],
            "functional_unique_lines_covered": covered, "functional_unique_lines_valid": len(source),
            "functional_line_pct": round(100 * covered / len(source), 2),
            "excluded_source_files": len(excluded), "identical_attachments": len(files), "xml_sha256": next(iter(hashes))})
    return rows


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("evidence", type=Path)
    parser.add_argument("--output", type=Path, required=True)
    args = parser.parse_args()
    rows = summarize(args.evidence)
    with args.output.open("x", newline="", encoding="utf-8") as target:
        writer = csv.DictWriter(target, fieldnames=list(rows[0]))
        writer.writeheader()
        writer.writerows(rows)
    print(f"Saved {len(rows)} reports to {args.output}")


if __name__ == "__main__":
    main()
