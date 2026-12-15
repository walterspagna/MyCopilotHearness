"""Line coverage of the files of one folder, from the Cobertura reports written by coverlet (dotnet test --collect "XPlat Code Coverage").

Usage: python coverage_by_folder.py <folder of the test results> <path fragment, e.g. Capabilities/GestioneSolleciti> [threshold, default 80]
Prints the coverage of every file under the fragment and the total; exit code 1 if the total is under the threshold.
"""
from __future__ import annotations

import sys
import xml.etree.ElementTree as ET
from pathlib import Path


def main() -> int:
    if len(sys.argv) < 3:
        print(__doc__)
        return 2
    results, fragment = Path(sys.argv[1]), sys.argv[2].replace("\\", "/").lower()
    threshold = float(sys.argv[3]) if len(sys.argv) > 3 else 80.0

    lines: dict[str, dict[int, int]] = {}
    reports = list(results.rglob("coverage.cobertura.xml"))
    if not reports:
        print(f"No coverage.cobertura.xml under {results}.")
        return 2
    for report in reports:
        root = ET.parse(report).getroot()
        sources = [s.text or "" for s in root.iter("source")]
        for cls in root.iter("class"):
            name = cls.get("filename", "")
            full = next((str(Path(s) / name) for s in sources if (Path(s) / name).exists()), name).replace("\\", "/")
            if fragment not in full.lower():
                continue
            per_file = lines.setdefault(full, {})
            for line in cls.iter("line"):
                number, hits = int(line.get("number", "0")), int(line.get("hits", "0"))
                per_file[number] = max(per_file.get(number, 0), hits)

    if not lines:
        print(f"No file of the reports matches '{fragment}'.")
        return 1
    covered = total = 0
    for file, hits in sorted(lines.items()):
        c, t = sum(1 for h in hits.values() if h > 0), len(hits)
        covered, total = covered + c, total + t
        print(f"{100.0 * c / t:6.1f}%  {c:5}/{t:<5} {file.split(fragment, 1)[-1] if fragment in file.lower() else file}")
    rate = 100.0 * covered / total
    print(f"TOTAL {rate:.1f}% ({covered}/{total} lines), threshold {threshold:.0f}%")
    return 0 if rate >= threshold else 1


if __name__ == "__main__":
    sys.exit(main())
